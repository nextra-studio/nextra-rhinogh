using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Nextra.Host
{
    /// The person's MCP connectors for the assistant's API mode (LLM mode with their own keys): a small MCP client in the
    /// plug-in, so a connector's tools work without a CLI. CLI mode keeps handing the connectors to the CLI instead (never
    /// both: these clients start only on a request from the page in API mode).
    /// Stdio servers only ({name, command, args, env} from Connectors; remote URL servers are not supported yet).
    /// One process per connector, started on first use and kept; restarted when it has exited; the whole process tree is
    /// stopped when a connector changes and when Rhino closes. JSON-RPC 2.0, one message per line, UTF-8 without BOM:
    /// initialize → notifications/initialized → tools/list, tools/call. Replies are matched by id (servers may send
    /// notifications or their own requests in between: ping is answered, other requests get "method not found").
    /// stderr is read all the time (a full pipe would block the server). A connector's env never leaves the plug-in.
    /// Always called off the UI thread.
    static class McpClients
    {
        const int StartSeconds = 90;     // the first `npx -y …` downloads the package
        const int CallSeconds = 60;

        sealed class Client
        {
            public string Name, Signature;
            public Process P;
            public readonly ConcurrentDictionary<int, TaskCompletionSource<JsonNode>> Pending = new ConcurrentDictionary<int, TaskCompletionSource<JsonNode>>();
            public int NextId;
            public JsonArray Tools;
            public readonly SemaphoreSlim WriteLock = new SemaphoreSlim(1, 1);
            public readonly StringBuilder Err = new StringBuilder();
            public bool Alive => P != null && !P.HasExited;
        }

        static readonly ConcurrentDictionary<string, Client> Clients = new ConcurrentDictionary<string, Client>();
        static readonly SemaphoreSlim StartLock = new SemaphoreSlim(1, 1);

        static string Sig(Connectors.Item c) => c.Command + "\n" + string.Join("\n", c.Args) + "\n" + string.Join("\n", c.Env.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value));

        /// every enabled connector's tools: [{server, name, description, inputSchema}]; a connector that fails to start is
        /// listed with its error instead ({server, error})
        public static async Task<JsonArray> ToolsAsync()
        {
            var outp = new JsonArray();
            var items = Connectors.Enabled().ToList();
            var results = await Task.WhenAll(items.Select(async c =>
            {
                try { var cl = await GetAsync(c).ConfigureAwait(false); return (c.Name, cl.Tools, (string)null); }
                catch (Exception e) { return (c.Name, (JsonArray)null, e.Message); }
            })).ConfigureAwait(false);
            foreach (var (name, tools, err) in results)
            {
                if (err != null) { outp.Add(new JsonObject { ["server"] = name, ["error"] = err }); continue; }
                foreach (var t in tools)
                    outp.Add(new JsonObject { ["server"] = name, ["name"] = (string)t["name"], ["description"] = (string)t["description"] ?? "", ["inputSchema"] = Clone(t["inputSchema"]) ?? new JsonObject { ["type"] = "object" } });
            }
            return outp;
        }

        /// one tool call: {ok, text, isError}; text = the result's text blocks joined (images are named, not sent)
        public static async Task<JsonObject> CallAsync(string server, string tool, JsonObject args)
        {
            var c = Connectors.Enabled().FirstOrDefault(x => x.Name == server);
            if (c == null) return new JsonObject { ["ok"] = false, ["text"] = $"no connector '{server}' (or it is switched off)" };
            Client cl;
            try { cl = await GetAsync(c).ConfigureAwait(false); }
            catch (Exception e) { return new JsonObject { ["ok"] = false, ["text"] = $"{server} did not start: {e.Message}" }; }
            JsonNode res;
            try { res = await RequestAsync(cl, "tools/call", new JsonObject { ["name"] = tool, ["arguments"] = args ?? new JsonObject() }, CallSeconds).ConfigureAwait(false); }
            catch (Exception e) { return new JsonObject { ["ok"] = false, ["text"] = $"{server}/{tool}: {e.Message}" }; }
            var sb = new StringBuilder();
            foreach (var b in res?["content"]?.AsArray() ?? new JsonArray())
            {
                var type = (string)b?["type"];
                if (type == "text") sb.AppendLine((string)b["text"]);
                else if (type == "image") sb.AppendLine($"[an image ({(string)b["mimeType"]}) the connector returned: not shown]");
                else if (type == "resource") sb.AppendLine((string)b["resource"]?["text"] ?? $"[a resource: {(string)b["resource"]?["uri"]}]");
                else sb.AppendLine($"[{type} block]");
            }
            if (res?["structuredContent"] is JsonNode sc && sb.Length == 0) sb.Append(sc.ToJsonString());
            bool isErr = (bool?)res?["isError"] ?? false;
            return new JsonObject { ["ok"] = !isErr, ["isError"] = isErr, ["text"] = sb.ToString().TrimEnd() };
        }

        /// stop every client (a connector was added, removed or switched; Rhino closes)
        public static void StopAll()
        {
            foreach (var kv in Clients.ToArray()) { Clients.TryRemove(kv.Key, out _); Stop(kv.Value); }
        }

        static void Stop(Client c)
        {
            foreach (var p in c.Pending.Values) p.TrySetException(new IOException("the connector was stopped"));
            try { if (c.Alive) c.P.Kill(true); } catch { }
            try { c.P?.Dispose(); } catch { }
        }

        static async Task<Client> GetAsync(Connectors.Item item)
        {
            if (Clients.TryGetValue(item.Name, out var c) && c.Alive && c.Signature == Sig(item) && c.Tools != null) return c;
            await StartLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (Clients.TryGetValue(item.Name, out c) && c.Alive && c.Signature == Sig(item) && c.Tools != null) return c;
                if (c != null) { Clients.TryRemove(item.Name, out _); Stop(c); }
                c = Start(item);
                try
                {
                    await RequestAsync(c, "initialize", new JsonObject
                    {
                        ["protocolVersion"] = "2025-06-18",
                        ["capabilities"] = new JsonObject(),
                        ["clientInfo"] = new JsonObject { ["name"] = "nexiy-assistant", ["version"] = "1" },
                    }, StartSeconds).ConfigureAwait(false);
                    await NotifyAsync(c, "notifications/initialized").ConfigureAwait(false);
                    var tools = new JsonArray();
                    string cursor = null;
                    for (int page = 0; page < 20; page++)
                    {
                        var r = await RequestAsync(c, "tools/list", cursor == null ? new JsonObject() : new JsonObject { ["cursor"] = cursor }, CallSeconds).ConfigureAwait(false);
                        foreach (var t in r?["tools"]?.AsArray() ?? new JsonArray()) tools.Add(Clone(t));
                        cursor = (string)r?["nextCursor"];
                        if (string.IsNullOrEmpty(cursor)) break;
                    }
                    c.Tools = tools;
                }
                catch (Exception e)
                {
                    var err = c.Err.ToString().Trim();
                    Stop(c);
                    throw new InvalidOperationException(e.Message + (err.Length > 0 ? " — " + Tail(err, 300) : ""));
                }
                Clients[item.Name] = c;
                return c;
            }
            finally { StartLock.Release(); }
        }

        /// a copy of a node (JsonNode.DeepClone is missing on the Mac build's .NET 7)
        static JsonNode Clone(JsonNode n) => n == null ? null : JsonNode.Parse(n.ToJsonString());

        static string Tail(string s, int n) => s.Length <= n ? s : "…" + s.Substring(s.Length - n);

        static Client Start(Connectors.Item item)
        {
            // the same resolution as CLI mode: a bare name found on the PATH, an npm .cmd shim run as `node <script>`
            var cmd = item.Command;
            var path = Path.IsPathRooted(cmd) ? cmd : CliRunner.Which(cmd) ?? cmd;
            var (file, pre) = CliRunner.Launcher(path);
            var utf8 = new UTF8Encoding(false);
            var psi = new ProcessStartInfo(file)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = utf8, StandardOutputEncoding = utf8, StandardErrorEncoding = utf8,
                WorkingDirectory = Path.GetTempPath(),
            };
            foreach (var a in pre) psi.ArgumentList.Add(a);
            foreach (var a in item.Args) psi.ArgumentList.Add(a);
            psi.Environment["PATH"] = CliRunner.NodeAndPathEnv();
            foreach (var kv in item.Env) psi.Environment[kv.Key] = kv.Value;
            var p = Process.Start(psi) ?? throw new InvalidOperationException("could not start " + cmd);
            var c = new Client { Name = item.Name, Signature = Sig(item), P = p };
            _ = Task.Run(() => ReadLoop(c));
            _ = Task.Run(async () =>
            {
                try
                {
                    var buf = new char[4096];
                    int n;
                    while ((n = await p.StandardError.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false)) > 0)
                        lock (c.Err) { c.Err.Append(buf, 0, n); if (c.Err.Length > 8000) c.Err.Remove(0, c.Err.Length - 4000); }
                }
                catch { }
            });
            return c;
        }

        static async Task ReadLoop(Client c)
        {
            try
            {
                string line;
                while ((line = await c.P.StandardOutput.ReadLineAsync().ConfigureAwait(false)) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0 || line[0] != '{') continue;    // a server that prints a banner on stdout
                    JsonObject m;
                    try { m = JsonNode.Parse(line) as JsonObject; } catch { continue; }
                    if (m == null) continue;
                    var method = (string)m["method"];
                    var idNode = m["id"];
                    if (method != null)
                    {
                        // the server's own request: ping is answered; anything else is not offered by this client
                        if (idNode != null)
                        {
                            var reply = method == "ping"
                                ? new JsonObject { ["jsonrpc"] = "2.0", ["id"] = Clone(idNode), ["result"] = new JsonObject() }
                                : new JsonObject { ["jsonrpc"] = "2.0", ["id"] = Clone(idNode), ["error"] = new JsonObject { ["code"] = -32601, ["message"] = "method not found" } };
                            await WriteAsync(c, reply).ConfigureAwait(false);
                        }
                        continue;    // a notification (log, progress, list changed): nothing to do
                    }
                    if (idNode is JsonValue v && v.TryGetValue<int>(out var id) && c.Pending.TryRemove(id, out var tcs))
                    {
                        if (m["error"] is JsonObject err) tcs.TrySetException(new InvalidOperationException((string)err["message"] ?? "error"));
                        else tcs.TrySetResult(Clone(m["result"]));
                    }
                }
            }
            catch { }
            foreach (var p in c.Pending.Values) p.TrySetException(new IOException("the connector stopped" + (c.Err.Length > 0 ? ": " + Tail(c.Err.ToString().Trim(), 300) : "")));
        }

        static async Task WriteAsync(Client c, JsonObject msg)
        {
            await c.WriteLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await c.P.StandardInput.WriteAsync(msg.ToJsonString() + "\n").ConfigureAwait(false);
                await c.P.StandardInput.FlushAsync().ConfigureAwait(false);
            }
            finally { c.WriteLock.Release(); }
        }

        static Task NotifyAsync(Client c, string method) => WriteAsync(c, new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method });

        static async Task<JsonNode> RequestAsync(Client c, string method, JsonObject prms, int seconds)
        {
            if (!c.Alive) throw new IOException("the connector is not running" + (c.Err.Length > 0 ? ": " + Tail(c.Err.ToString().Trim(), 300) : ""));
            int id = Interlocked.Increment(ref c.NextId);
            var tcs = new TaskCompletionSource<JsonNode>(TaskCreationOptions.RunContinuationsAsynchronously);
            c.Pending[id] = tcs;
            await WriteAsync(c, new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = prms }).ConfigureAwait(false);
            var done = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(seconds))).ConfigureAwait(false);
            if (done != tcs.Task) { c.Pending.TryRemove(id, out _); throw new TimeoutException($"no answer to {method} in {seconds} s"); }
            return await tcs.Task.ConfigureAwait(false);
        }
    }
}
