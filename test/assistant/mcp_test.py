"""MCP connectors in API mode (backlog B4): the plug-in's own MCP client (McpClients.cs) against test/assistant/fake_mcp.js,
live Rhino. The fake server logs ~400 kB to stderr, prints a banner on stdout, sends a notification before every reply and
a ping request to the client, answers calls out of order and can crash.
  1 the tools are listed (5) despite all that
  2 a call returns its text (add 2 + 3 = 5); non-ASCII survives both ways (echo)
  3 two calls at once: the quick one answers first (replies matched by id)
  4 an error result is reported as an error
  5 the server crashes: the next call starts it again and works
  6 a switched-off connector is not listed; StopAll leaves no server process behind
The connectors setting is put back afterwards. usage: python test/assistant/mcp_test.py"""
import json, os, subprocess, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

FAKE = os.path.abspath(os.path.join(os.path.dirname(__file__), "fake_mcp.js")).replace("\\", "/")
H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var Cfg = asm.GetType("Nextra.Host.Config"); var M = asm.GetType("Nextra.Host.McpClients");
string Get(string k) { var v = Cfg.GetMethod("GetString", BF).Invoke(null, new object[]{ k, null }); return v as string; }
void Set(string k, string v) => Cfg.GetMethod("Set", BF).Invoke(null, new object[]{ k, System.Text.Json.Nodes.JsonValue.Create(v) });
string Tools() => ((System.Threading.Tasks.Task<System.Text.Json.Nodes.JsonArray>)M.GetMethod("ToolsAsync", BF).Invoke(null, null)).GetAwaiter().GetResult().ToJsonString();
System.Threading.Tasks.Task<System.Text.Json.Nodes.JsonObject> Call(string s, string t, string args) => (System.Threading.Tasks.Task<System.Text.Json.Nodes.JsonObject>)M.GetMethod("CallAsync", BF).Invoke(null, new object[]{ s, t, System.Text.Json.Nodes.JsonNode.Parse(args) as System.Text.Json.Nodes.JsonObject });
void StopAll() => M.GetMethod("StopAll", BF).Invoke(null, null);
'''
fails = []


def cs(code, timeout=150):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, timeout=timeout, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:800])
    return t.split("stdout:\n", 1)[1].strip().splitlines()[0]


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


def fake_procs():
    out = subprocess.run(["powershell", "-NoProfile", "-Command", "(Get-CimInstance Win32_Process -Filter \"Name='node.exe'\" | ? { $_.CommandLine -like '*fake_mcp.js*' } | Measure-Object).Count"], capture_output=True, text=True).stdout.strip()
    return int(out or 0)


def conns(enabled=True):
    return json.dumps(json.dumps([{"name": "fake", "command": "node", "args": [FAKE], "env": {"FAKE_SECRET": "not-shown"}, "enabled": enabled}]))


saved = cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(Get("assistant_connectors") ?? "[]"));')
try:
    cs(f'StopAll(); Set("assistant_connectors", {conns()}); Console.WriteLine("set");')
    # 1
    t0 = time.time()
    tools = json.loads(cs('Console.WriteLine(Tools());'))
    names = sorted(t.get("name", "") for t in tools if t.get("server") == "fake")
    check("1 tools listed despite stderr, banner, notifications, ping", names == ["add", "crash", "echo", "fail", "slow"], f"{names} in {time.time() - t0:.1f} s")
    check("1b the connector's env is not in the tool list", "not-shown" not in json.dumps(tools))
    # 2
    r = json.loads(cs('Console.WriteLine(Call("fake", "add", "{\\"a\\":2,\\"b\\":3}").GetAwaiter().GetResult().ToJsonString());'))
    check("2 add 2 + 3", r.get("ok") and r.get("text") == "5", r)
    r = json.loads(cs('Console.WriteLine(Call("fake", "echo", "{\\"text\\":\\"café 日本 ✓\\"}").GetAwaiter().GetResult().ToJsonString());'))
    check("2b non-ASCII both ways", r.get("text") == "echo: café 日本 ✓", r.get("text"))
    # 3
    r = cs('var sw = System.Diagnostics.Stopwatch.StartNew(); var slow = Call("fake", "slow", "{\\"ms\\":2000}"); var quick = Call("fake", "add", "{\\"a\\":1,\\"b\\":1}"); '
           'var first = System.Threading.Tasks.Task.WhenAny(slow, quick).GetAwaiter().GetResult(); var qq = quick.GetAwaiter().GetResult(); long tq = sw.ElapsedMilliseconds; var ss = slow.GetAwaiter().GetResult(); '
           'Console.WriteLine($"{(first == quick ? "quick" : "slow")}|{qq["text"]}|{ss["text"]}|{tq}");')
    first, qt, st, tq = r.split("|")
    check("3 two calls at once: the quick one first, both right", first == "quick" and qt == "2" and st == "slept 2000 ms" and int(tq) < 1500, r)
    # 4
    r = json.loads(cs('Console.WriteLine(Call("fake", "fail", "{}").GetAwaiter().GetResult().ToJsonString());'))
    check("4 an error result is an error", r.get("ok") is False and r.get("isError") is True and "always fails" in r.get("text", ""), r)
    # 5
    cs('Console.WriteLine(Call("fake", "crash", "{}").GetAwaiter().GetResult().ToJsonString());')
    time.sleep(1)
    r = json.loads(cs('Console.WriteLine(Call("fake", "add", "{\\"a\\":40,\\"b\\":2}").GetAwaiter().GetResult().ToJsonString());'))
    check("5 after a crash the next call starts it again", r.get("text") == "42", r)
    # 6
    cs(f'Set("assistant_connectors", {conns(False)}); Console.WriteLine("off");')
    tools = json.loads(cs('Console.WriteLine(Tools());'))
    check("6 a switched-off connector is not listed", not any(t.get("server") == "fake" for t in tools), tools)
    r = json.loads(cs('Console.WriteLine(Call("fake", "add", "{\\"a\\":1,\\"b\\":2}").GetAwaiter().GetResult().ToJsonString());'))
    check("6b a call to a switched-off connector is refused", r.get("ok") is False and "switched off" in r.get("text", ""), r)
    n_before = fake_procs()
    cs('StopAll(); Console.WriteLine("stopped");')
    time.sleep(1.5)
    n_after = fake_procs()
    check("6c StopAll leaves no server process", n_after == 0, f"{n_before} running before, {n_after} after")
finally:
    cs(f'StopAll(); Set("assistant_connectors", {saved}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
