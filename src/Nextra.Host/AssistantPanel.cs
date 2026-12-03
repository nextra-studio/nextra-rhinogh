using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Eto.Drawing;
using Eto.Forms;
using Rhino;

namespace Nextra.Host
{
    /// The decision-API assistant: a borderless Nexiy window that is the assistant page and nothing else (header, close and
    /// resize grip are drawn by the page, so the whole window is one glass surface). The page is assistant/assistant.html,
    /// built from the closed-source nextra-assistant-rhino project, in an Eto WebView (WebView2 on Windows, WKWebView on Mac).
    /// Opened from Nexiy's menu once NextraDecisionApi is set up.
    /// See-through: Windows 11 acrylic behind a transparent WebView2 (WindowsQuirks.Backdrop), Mac window alpha.
    /// Moving / resizing: the page asks; Windows hands the drag to the system's own move / size loop (PlatformQuirks.SystemDrag),
    /// Mac moves the window by the pointer deltas the page sends.
    /// The page has no network access of its own. It queues messages; this window drains the queue every 50 ms
    /// (window.__nxDrain, URL-encoded) and answers each one (window.__nxReply):
    ///   ai → AiProxy (adds the person's key; the key never reaches the page) · tool → Dispatcher.Call (the MCP clients' queue)
    ///   settings / savePrefs / state / close / drag / resize / moveBy
    /// Threading: the WebView calls back on the UI thread, and Dispatcher.Call waits for the UI thread, so every ai / tool
    /// message runs on a background task and only the reply is marshalled back (otherwise Rhino would deadlock).
    class AssistantPanel : Form
    {
        static AssistantPanel _instance;
        readonly WebView _web = new WebView();
        readonly UITimer _poll = new UITimer { Interval = 0.05 };
        readonly bool _dark;
        string _backdrop = "none";   // acrylic (Windows 11) | alpha (Mac) | none: how see-through the window is
        bool _draining, _loaded;
        DateTime _drainStart;

        /// open = in use on screen (a panel that was closed is only hidden: the page keeps the chat; see Toggle)
        public static bool IsOpen => _instance != null && !_instance._closing && _instance.Visible;

        /// open and in sight: visible, not closing, not minimised (an open panel behind another program counts as not shown
        /// by the caller, which knows whether Rhino was in front)
        public static new bool Shown => _instance != null && !_instance._closing && _instance.Visible && _instance.WindowState != WindowState.Minimized;

        /// bring an open panel to the front (or open it)
        public static void Front()
        {
            var p = _instance;
            if (p == null || p._closing || !p.Visible) { Toggle(); return; }
            try
            {
                if (p.WindowState == WindowState.Minimized) p.WindowState = WindowState.Normal;
                if (!p.Visible) p.Visible = true;
                p.BringToFront(); p.Focus(); p._web.Focus();
            }
            catch { }
        }

        public static void Toggle()
        {
            // a close that never finished (its animation failed) must not swallow every later click
            if (_instance != null && _instance._closing && (DateTime.Now - _instance._closeStart).TotalSeconds > 1) { _instance._closing = false; try { _instance.Visible = false; } catch { } }
            if (_instance != null && _instance.Visible && !_instance._closing) { _instance.AnimatedClose(); return; }
            // closed before: the same page again (the chat, the session memory and a pending question are still there; only
            // the page's + starts over), grown out of Nexiy to where it was
            if (_instance != null && !_instance._closing)
            {
                var q = _instance;
                var to = q._lastBounds ?? q.Target();
                var nx0 = StatusDot.ScreenBounds;
                if (nx0 is Rectangle a0) { q.MinimumSize = new Size(1, 1); q.Bounds = a0; } else q.Bounds = to;
                q.Visible = true;
                try { q.BringToFront(); q.Focus(); } catch { }
                if (nx0 is Rectangle a1) q.Animate(a1, to, 0.2, () => q.MinimumSize = new Size(320, 380));
                try { _ = q._web.ExecuteScriptAsync("window.__nxShown && window.__nxShown(); return '';"); } catch { }   // settings may have changed meanwhile
                return;
            }
            var html = FindPage();
            if (html == null)
            {
                RhinoApp.WriteLine("NextraRhinoGh: the assistant page is missing (assistant/assistant.html next to the plug-in). Reinstall NextraRhinoGh.");
                return;
            }
            _instance = new AssistantPanel(html);
            var p = _instance;
            var target = p.Target();
            var from = StatusDot.ScreenBounds;
            if (from is Rectangle nx)
            {
                // grow out of Nexiy: start at Nexiy's spot and size, open to the panel's place
                p.MinimumSize = new Size(1, 1);
                p.Bounds = nx;
            }
            else p.Bounds = target;
            p.Show();
            PlatformQuirks.RoundCorners(p);
            p._backdrop = PlatformQuirks.Backdrop(p, p._web, p._dark);
            PlatformQuirks.KeepEditKeys(p._web);     // Ctrl+C / V / X / A / Z in the page are the page's, not Rhino's
            PlatformQuirks.AllowMicrophone(p._web);  // the microphone button (speech to text)
            if (from is Rectangle nx2) p.Animate(nx2, target, 0.2, () => p.MinimumSize = new Size(320, 380));
        }

        /// the page shipped next to the .rhp (Yak package), or config assistant_html (development)
        static string FindPage()
        {
            var dir = Path.GetDirectoryName(typeof(AssistantPanel).Assembly.Location) ?? "";
            var p = Path.Combine(dir, "assistant", "assistant.html");
            if (File.Exists(p)) return p;
            var dev = Config.GetString("assistant_html", null);
            return dev != null && File.Exists(dev) ? dev : null;
        }

        static bool RhinoDark()
        {
            try { return (bool)(typeof(Rhino.Runtime.HostUtils).GetProperty("RunningInDarkMode")?.GetValue(null) ?? false); } catch { return false; }
        }

        AssistantPanel(string page)
        {
            _dark = RhinoDark();
            Title = "Nexiy";
            WindowStyle = WindowStyle.None;
            ClientSize = new Size(420, 640);
            MinimumSize = new Size(320, 380);
            Resizable = true;
            Minimizable = false;
            Maximizable = false;
            ShowInTaskbar = false;
            BackgroundColor = _dark ? Color.FromArgb(0x1b, 0x21, 0x1e) : Color.FromArgb(0xf1, 0xf4, 0xee);   // only seen before the page draws
            try { Owner = Rhino.UI.RhinoEtoApp.MainWindow; } catch { }
            Content = _web;

            _web.DocumentLoading += (s, e) =>
            {
                // after the page has loaded nothing else is navigated to: a link opens in the browser instead. (Eto may serve
                // LoadHtml from a local address, so loads before that are never touched.)
                if (!_loaded) return;
                var u = e.Uri;
                if (u == null || u.IsLoopback || u.Scheme == "about" || u.Scheme == "data" || u.Host == "nexiy.assistant") { _loaded = false; return; }
                e.Cancel = true;
                if (u.Scheme == "https" || u.Scheme == "http") { try { Application.Instance.Open(u.ToString()); } catch { } }
            };
            _web.DocumentLoaded += (s, e) => { _loaded = true; _draining = false; };
            // a secure address where the platform allows it (the microphone needs a secure context); else the page as a string
            if (!PlatformQuirks.ServeSecure(_web, Path.GetDirectoryName(page), Path.GetFileName(page)))
                _web.LoadHtml(File.ReadAllText(page).Replace("<html lang=\"en\">", $"<html lang=\"en\" data-theme=\"{(_dark ? "dark" : "light")}\">"));
            _poll.Elapsed += async (s, e) => await Drain();
            _poll.Start();
        }

        // ---- open out of Nexiy, close back into it ------------------------------------------------------------------------
        UITimer _anim;
        bool _closing;
        DateTime _closeStart;

        /// where the panel opens: above Nexiy's corner of the Rhino window
        Rectangle Target()
        {
            var size = new Size(420, 640);
            try
            {
                var b = Owner?.Bounds ?? Rectangle.Empty;
                if (b.Width > 0) return new Rectangle(new Point(b.X + b.Width - size.Width - 60, Math.Max(b.Y + 80, b.Y + b.Height - size.Height - 90)), size);
            }
            catch { }
            return new Rectangle(new Point(200, 200), size);
        }

        /// the window's bounds from `a` to `b` over `sec` seconds (eased), then `done`
        void Animate(Rectangle a, Rectangle b, double sec, Action done)
        {
            _anim?.Stop();
            var t0 = DateTime.Now;
            _anim = new UITimer { Interval = 0.015 };
            _anim.Elapsed += (s, e) =>
            {
                double t = Math.Min(1, (DateTime.Now - t0).TotalSeconds / sec);
                double k = 1 - Math.Pow(1 - t, 3);      // ease out
                int L(int x, int y) => (int)Math.Round(x + (y - x) * k);
                try { Bounds = new Rectangle(L(a.X, b.X), L(a.Y, b.Y), Math.Max(1, L(a.Width, b.Width)), Math.Max(1, L(a.Height, b.Height))); } catch { }
                if (t >= 1) { _anim.Stop(); _anim = null; done?.Invoke(); }
            };
            _anim.Start();
        }

        Rectangle? _lastBounds;

        /// shrink back into Nexiy, then HIDE (not close): the page and its chat stay for the next open (user 2026-11-28: "when I
        /// close the chat panel the conversation is gone; keep it, and only + resets")
        public void AnimatedClose()
        {
            if (_closing || !Visible) return;
            _closing = true;
            _closeStart = DateTime.Now;
            _lastBounds = Bounds;
            // hidden, not closed: the page stops listening (hands-free voice) and recording, so nothing hears behind it
            try { _ = _web.ExecuteScriptAsync("window.__nxHidden && window.__nxHidden(); return '';"); } catch { }
            void hide() { try { Visible = false; } catch { } _closing = false; }   // a request still running in the page keeps Nexiy thinking
            if (StatusDot.ScreenBounds is Rectangle nx)
            {
                MinimumSize = new Size(1, 1);
                Animate(Bounds, nx, 0.16, hide);
            }
            else hide();
        }

        /// the setup guide on the website (the panel's "How to set up" button)
        public const string GuideUrl = "https://nextra.studio/journal/nexiy-assistant-in-rhino";

        static JsonObject KeyHints()
        {
            var o = new JsonObject();
            foreach (var p in KeyStore.Providers) o[p] = KeyStore.Hint(p);
            return o;
        }

        void Place()
        {
            try
            {
                var b = Owner?.Bounds ?? Rectangle.Empty;
                if (b.Width > 0) Location = new Point(b.X + b.Width - Width - 60, Math.Max(b.Y + 80, b.Y + b.Height - Height - 90));
            }
            catch { }
        }

        protected override void OnClosed(EventArgs e)
        {
            _poll.Stop();
            StatusDot.Thinking = false;
            _instance = null;
            base.OnClosed(e);
        }

        async Task Drain()
        {
            // a script call made while the page navigates may never return: give up on it after 3 s instead of waiting forever
            if (_draining && (DateTime.Now - _drainStart).TotalSeconds > 3) _draining = false;
            if (_draining || !_loaded) return;
            _draining = true;
            _drainStart = DateTime.Now;
            try
            {
                // the page returns its queue URL-encoded (no quotes or backslashes): WebView2 hands script results back still
                // JSON-escaped, WKWebView does not; an encoded string reads the same on both
                var task = _web.ExecuteScriptAsync("return window.__nxDrain ? window.__nxDrain() : '';");
                if (await Task.WhenAny(task, Task.Delay(3000)) != task) return;
                var raw = (task.Result ?? "").Trim('"');
                if (raw.Length == 0 || raw == "null") return;
                if (!(JsonNode.Parse(Uri.UnescapeDataString(raw)) is JsonArray list)) return;
                foreach (var item in list)
                {
                    JsonObject msg;
                    try { msg = JsonNode.Parse((string)item) as JsonObject; } catch { continue; }
                    if (msg == null) continue;
                    // a message the plug-in cannot handle is answered with the error, never dropped (the page would wait forever)
                    try { Handle(msg); }
                    catch (Exception e)
                    {
                        if (msg["id"] is JsonValue v && v.TryGetValue<int>(out var mid)) Reply(mid, Dispatcher.Reply(false, "the plug-in could not handle " + (string)msg["kind"] + ": " + e.Message));
                    }
                }
            }
            catch { /* the page is (re)loading */ }
            finally { _draining = false; }
        }

        void Handle(JsonObject m)
        {
            int id = (int?)m["id"] ?? 0;
            switch ((string)m["kind"])
            {
                case "settings":
                    Reply(id, new JsonObject
                    {
                        ["decider"] = AssistantSettings.Decider,
                        ["chat"] = AssistantSettings.Chat,
                        ["transcribe"] = AssistantSettings.Transcribe,
                        ["transcribeModel"] = AssistantSettings.TranscribeModel,
                        ["keys"] = new JsonArray(Array.ConvertAll(KeyStore.Saved(), x => (JsonNode)x)),
                        ["prefs"] = Config.GetString("assistant_prefs", null),
                        ["dark"] = _dark,
                        ["backdrop"] = _backdrop,
                        ["nexiyLevel"] = StatusDot.Level,
                        ["nexiySpeed"] = StatusDot.SpeedIndex,
                        ["nexiySize"] = StatusDot.CurrentSize,
                        ["mode"] = AssistantSettings.Mode,
                        ["cli"] = AssistantSettings.Cli,
                        ["cliModel"] = AssistantSettings.CliModel,
                        ["clis"] = new JsonArray(CliRunner.Detect().Keys.Select(k => (JsonNode)k).ToArray()),
                        ["hints"] = KeyHints(),
                        ["guide"] = GuideUrl,
                        ["mac"] = !OperatingSystem.IsWindows(),
                    }.ToJsonString());
                    break;
                case "assistantSet":
                    foreach (var k in new[] { "mode", "decider", "chat", "cli", "cli_model", "transcribe", "transcribe_model" })
                        if (m[k] != null) Config.Set("assistant_" + k, (string)m[k]);
                    if (m["mode"] != null && (string)m["mode"] != "api") McpClients.StopAll();   // CLI mode hands the connectors to the CLI
                    Config.Set("assistant_enabled", true);
                    Reply(id, "{}");
                    break;
                case "keySet":
                {
                    string provider = (string)m["provider"], key = (string)m["key"];
                    Task.Run(async () =>
                    {
                        JsonObject r;
                        try { KeyStore.Set(provider, key); var check = await AiProxy.Check(provider).ConfigureAwait(false); r = new JsonObject { ["ok"] = check == "works", ["text"] = check, ["hint"] = KeyStore.Hint(provider) }; }
                        catch (Exception e) { r = new JsonObject { ["ok"] = false, ["text"] = e.Message }; }
                        Reply(id, r.ToJsonString());
                    });
                    break;
                }
                case "keyRemove":
                    KeyStore.Clear((string)m["provider"]);
                    Reply(id, new JsonObject { ["hints"] = KeyHints() }.ToJsonString());
                    break;
                case "cliStart":
                    try
                    {
                        var pics = (m["images"] as JsonArray)?.Select(x => (string)x).Where(x => !string.IsNullOrEmpty(x)).ToList() ?? new List<string>();
                        // the other files the person attached: { name, data } with a data: URL each
                        var files = (m["files"] as JsonArray)?.OfType<JsonObject>().Select(f => ((string)f["name"] ?? "", (string)f["data"] ?? ""))
                            .Where(f => f.Item2.Length > 0).ToList() ?? new List<(string, string)>();
                        // pictures and files of earlier turns of this chat (read by the CLI only when the person refers to them)
                        var earlier = (m["earlier"] as JsonArray)?.OfType<JsonObject>().Select(f => ((string)f["name"] ?? "", (string)f["data"] ?? ""))
                            .Where(f => f.Item2.Length > 0).ToList() ?? new List<(string, string)>();
                        Reply(id, new JsonObject { ["id"] = CliRunner.Start((string)m["cli"], (string)m["prompt"], (string)m["model"], pics, files, earlier) }.ToJsonString());
                    }
                    catch (Exception e) { Reply(id, new JsonObject { ["error"] = e.Message }.ToJsonString()); }
                    break;
                case "snip":
                {
                    // the panel steps aside, the person snips a part of the screen, the panel comes back with the picture and
                    // (Windows) the Rhino objects in it
                    var form = this;
                    form.Visible = false;
                    var t = new UITimer { Interval = 0.22 };
                    t.Elapsed += (s, e) =>
                    {
                        t.Stop();
                        Snip.Start(res =>
                        {
                            form.Visible = true;
                            try { form.BringToFront(); } catch { }
                            if (res?.Png == null) { Reply(id, new JsonObject { ["ok"] = false, ["cancelled"] = true }.ToJsonString()); return; }
                            var data = "data:image/png;base64," + Convert.ToBase64String(res.Png);
                            if (res.Screen == null) { Reply(id, new JsonObject { ["ok"] = true, ["data"] = data }.ToJsonString()); return; }
                            var r = res.Screen.Value;
                            Task.Run(() =>
                            {
                                string map = "";
                                try
                                {
                                    var args = new JsonObject { ["screenmap"] = new JsonArray(r.X, r.Y, r.Width, r.Height), ["quiet"] = true };
                                    var j = JsonNode.Parse(Dispatcher.Call("view", args.ToJsonString(), 15000)) as JsonObject;
                                    if ((bool?)j?["ok"] == true) map = (string)j["text"] ?? "";
                                }
                                catch { }
                                Reply(id, new JsonObject { ["ok"] = true, ["data"] = data, ["map"] = map }.ToJsonString());
                            });
                        });
                    };
                    t.Start();
                    break;
                }
                case "ghOpen":
                {
                    // is the Grasshopper window open (the panel shows its capture button only then); never loads Grasshopper
                    bool open = false;
                    try { open = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Grasshopper") && GhWindowOpen(); } catch { }
                    Reply(id, new JsonObject { ["open"] = open }.ToJsonString());
                    break;
                }
                case "capture":
                {
                    // a clean picture of the Rhino view or the Grasshopper canvas (no handle tags, no grid) for the chat: the
                    // view tool renders it, the page gets it as a data URL to draw on and send
                    var target = (string)m["target"] == "gh" ? "gh" : "rhino";
                    Task.Run(() =>
                    {
                        JsonObject r;
                        try
                        {
                            // tags "on": each object tagged with its handle (Quick's step-by-step loop looks at the view; 2026-12-02)
                            // look (LLM mode): "auto" tags only an uncrowded picture, with the grid, and the view / zoom / display
                            // mode the model asks for; its text (handles, per-cell counts) goes back too (2026-12-03)
                            var tm = (string)m["tags"];
                            var tags = tm == "on" ? "on" : tm == "auto" ? "auto" : "none";
                            var args = new JsonObject { ["target"] = target, ["tags"] = tags, ["grid"] = (bool?)m["grid"] ?? false, ["size"] = tags != "none" ? new JsonArray(1200, 800) : new JsonArray(1600, 1000), ["quiet"] = true };
                            foreach (var k in new[] { "view", "focus", "mode" }) if (!string.IsNullOrEmpty((string)m[k])) args[k] = (string)m[k];
                            var res = JsonNode.Parse(Dispatcher.Call("view", args.ToJsonString(), 60000)) as JsonObject;
                            var path = (res?["images"] as JsonArray)?.FirstOrDefault()?.GetValue<string>();
                            if (path == null || !File.Exists(path)) r = new JsonObject { ["ok"] = false, ["text"] = (string)res?["text"] ?? "no picture" };
                            else
                            {
                                var mime = path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png";
                                r = new JsonObject { ["ok"] = true, ["data"] = $"data:{mime};base64," + Convert.ToBase64String(File.ReadAllBytes(path)), ["text"] = (string)res?["text"] ?? "" };
                            }
                        }
                        catch (Exception e) { r = new JsonObject { ["ok"] = false, ["text"] = e.Message }; }
                        Reply(id, r.ToJsonString());
                    });
                    break;
                }
                case "cliPoll":
                    Reply(id, CliRunner.Poll((string)m["run"]).ToJsonString());
                    break;
                case "cliCancel":
                    CliRunner.Cancel((string)m["run"]);
                    Reply(id, "{}");
                    break;
                case "cliModels":
                {
                    string cli = (string)m["cli"]; bool refresh = (bool?)m["refresh"] == true;
                    System.Threading.Tasks.Task.Run(() => Reply(id, CliRunner.Models(cli, refresh).ToJsonString()));
                    break;
                }
                case "cliDetect":
                    Reply(id, new JsonObject { ["clis"] = new JsonArray(CliRunner.Detect(true).Keys.Select(k => (JsonNode)k).ToArray()) }.ToJsonString());
                    break;
                case "connectors":
                    Reply(id, new JsonObject { ["connectors"] = Connectors.ListJson() }.ToJsonString());
                    break;
                case "connectorAdd":
                    try
                    {
                        var cargs = (m["args"] as JsonArray)?.Select(x => (string)x).ToList() ?? new System.Collections.Generic.List<string>();
                        Connectors.Add((string)m["name"], (string)m["command"], cargs, null);
                        McpClients.StopAll();
                        Reply(id, "{\"ok\":true}");
                    }
                    catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["text"] = e.Message }.ToJsonString()); }
                    break;
                case "connectorRemove":
                    Connectors.Remove((string)m["name"]);
                    McpClients.StopAll();
                    Reply(id, "{}");
                    break;
                case "connectorToggle":
                    Connectors.Toggle((string)m["name"], (bool?)m["enabled"] ?? true);
                    McpClients.StopAll();
                    Reply(id, "{}");
                    break;
                case "openUrl":
                {
                    var u = (string)m["url"];
                    if (u != null && (u.StartsWith("https://nextra.studio/") || u.StartsWith("https://github.com/") || u.StartsWith("https://console.anthropic.com") || u.StartsWith("https://platform.openai.com") || u.StartsWith("https://aistudio.google.com") || u.StartsWith("https://typesafe.ai")))
                        try { Application.Instance.Open(u); } catch { }
                    Reply(id, "{}");
                    break;
                }
                case "nexiySpeed":
                    StatusDot.SetSpeed((int?)m["speed"] ?? 1);
                    Reply(id, "{}");
                    break;
                case "nexiySize":
                    StatusDot.SetSize((int?)m["size"] ?? 24);
                    Reply(id, "{}");
                    break;
                case "nexiyLevel":
                    StatusDot.SetLevel((int?)m["level"] ?? 1);
                    Reply(id, "{}");
                    break;
                case "savePrefs":
                    Config.Set("assistant_prefs", (string)m["prefs"]);
                    Reply(id, "{}");
                    break;
                case "state":
                    if (m["thinking"] != null) StatusDot.Thinking = (bool)m["thinking"];
                    if (m["done"] != null) StatusDot.Celebrate();
                    if (m["failed"] != null) StatusDot.Fail();
                    Reply(id, "{}");
                    break;
                case "openUserFolder":
                    // Settings > Skills > Memory and vision: the user folder (preferences.md, workflows, scripts), as the Rhino command
                    Reply(id, "{}");
                    RhinoApp.InvokeOnUiThread(new Action(() => RhinoApp.RunScript("_NextraRhinoGhFolder", false)));
                    break;
                case "notify":
                    // the request finished or asks something: a system notification, only when another program is in front
                    Reply(id, new JsonObject { ["shown"] = Notifier.Show((string)m["title"] ?? "Nexiy", (string)m["text"] ?? "") }.ToJsonString());
                    break;
                case "activate":
                    // the pointer is on a button of the inactive panel: activate it so the first click reaches the page
                    try { if (!HasFocus) { BringToFront(); Focus(); _web.Focus(); } } catch { }
                    Reply(id, "{}");
                    break;
                case "close":
                    Reply(id, "{}");
                    Application.Instance.AsyncInvoke(AnimatedClose);
                    break;
                case "drag":
                case "resize":
                {
                    // Windows: the system's own move / size loop (smooth, snaps); elsewhere the page moves the window by deltas
                    bool native = PlatformQuirks.SystemDrag(this, (string)m["kind"] == "resize", (string)m["edge"] ?? "br");
                    Reply(id, native ? "{\"native\":true}" : "{\"native\":false}");
                    break;
                }
                case "moveBy":
                {
                    int dx = (int?)m["dx"] ?? 0, dy = (int?)m["dy"] ?? 0;
                    if ((bool?)m["resize"] == true)
                    {
                        // one edge or a corner (Mac, where the page drives the size): left / top edges move the window too
                        var edge = (string)m["edge"] ?? "br";
                        int w = Width, hgt = Height, x = Location.X, y = Location.Y;
                        if (edge.Contains('r')) w = Math.Max(MinimumSize.Width, Width + dx);
                        if (edge.Contains('b')) hgt = Math.Max(MinimumSize.Height, Height + dy);
                        if (edge.Contains('l')) { w = Math.Max(MinimumSize.Width, Width - dx); x = Location.X + (Width - w); }
                        if (edge.Contains('t')) { hgt = Math.Max(MinimumSize.Height, Height - dy); y = Location.Y + (Height - hgt); }
                        Location = new Point(x, y);
                        Size = new Size(w, hgt);
                    }
                    else Location = new Point(Location.X + dx, Location.Y + dy);
                    Reply(id, "{}");
                    break;
                }
                case "integrations":
                    Reply(id, SkillStore.Integrations().ToJsonString());
                    break;
                case "integrationSet":
                {
                    bool on = (bool?)m["on"] ?? false;
                    Task.Run(() =>      // downloads: never on the UI thread
                    {
                        try { Reply(id, new JsonObject { ["ok"] = true, ["text"] = SkillStore.SetNextraDesign(on), ["state"] = SkillStore.Integrations() }.ToJsonString()); }
                        catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["text"] = (e.InnerException ?? e).Message, ["state"] = SkillStore.Integrations() }.ToJsonString()); }
                    });
                    break;
                }
                case "skillsUpdate":
                {
                    bool force = (bool?)m["force"] ?? false;
                    Task.Run(async () =>
                    {
                        string t;
                        try { t = await SkillStore.UpdateAll(force).ConfigureAwait(false); } catch (Exception e) { t = "could not check: " + e.Message; }
                        Reply(id, new JsonObject { ["text"] = t }.ToJsonString());
                    });
                    break;
                }
                case "skills":
                    Reply(id, new JsonObject { ["skills"] = SkillStore.List(), ["folder"] = SkillStore.Dir }.ToJsonString());
                    break;
                case "skillToggle":
                    SkillStore.SetEnabled((string)m["skill"], (bool?)m["enabled"] ?? true);
                    Reply(id, "{}");
                    break;
                case "skillRemove":
                    try { SkillStore.Remove((string)m["skill"]); Reply(id, "{\"ok\":true}"); }
                    catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["error"] = e.Message }.ToJsonString()); }
                    break;
                case "skillRead":
                    try { Reply(id, new JsonObject { ["ok"] = true, ["text"] = SkillStore.Read((string)m["skill"], (string)m["file"]) }.ToJsonString()); }
                    catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["text"] = e.Message }.ToJsonString()); }
                    break;
                case "skillAdd":
                {
                    string url = (string)m["url"], name = (string)m["name"], b64 = (string)m["data"];
                    Task.Run(async () =>
                    {
                        JsonObject r;
                        try
                        {
                            var msg = url != null ? await SkillStore.AddUrl(url).ConfigureAwait(false) : SkillStore.AddFile(name, Convert.FromBase64String(b64 ?? ""), name);
                            r = new JsonObject { ["ok"] = true, ["text"] = msg };
                        }
                        catch (Exception e) { r = new JsonObject { ["ok"] = false, ["text"] = e.Message }; }
                        Reply(id, r.ToJsonString());
                    });
                    break;
                }
                case "transcribe":
                {
                    // the microphone's recording (base64) to text, with the provider chosen in the settings
                    string provider = (string)m["provider"] ?? AssistantSettings.Transcribe, model = (string)m["model"] ?? AssistantSettings.TranscribeModel, mime = (string)m["mime"];
                    var b64 = (string)m["audio"] ?? "";
                    Task.Run(async () =>
                    {
                        JsonObject r;
                        try { var text = await AiProxy.Transcribe(provider, model, Convert.FromBase64String(b64), mime).ConfigureAwait(false); r = new JsonObject { ["ok"] = true, ["text"] = text }; }
                        catch (Exception e) { r = new JsonObject { ["ok"] = false, ["text"] = e.Message }; }
                        Reply(id, r.ToJsonString());
                    });
                    break;
                }
                case "mcpTools":
                    // the connectors' tools for API mode (LLM mode with the person's keys); off the UI thread: a start can take a while
                    Task.Run(async () =>
                    {
                        try { Reply(id, new JsonObject { ["ok"] = true, ["tools"] = await McpClients.ToolsAsync().ConfigureAwait(false) }.ToJsonString()); }
                        catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["text"] = e.Message }.ToJsonString()); }
                    });
                    break;
                case "mcpCall":
                {
                    string server = (string)m["server"], ctool = (string)m["tool"];
                    var cargs = m["args"] is JsonObject ao ? JsonNode.Parse(ao.ToJsonString()) as JsonObject : new JsonObject();
                    Task.Run(async () =>
                    {
                        try { Reply(id, (await McpClients.CallAsync(server, ctool, cargs).ConfigureAwait(false)).ToJsonString()); }
                        catch (Exception e) { Reply(id, new JsonObject { ["ok"] = false, ["text"] = e.Message }.ToJsonString()); }
                    });
                    break;
                }
                case "ai":
                {
                    string provider = (string)m["provider"], method = (string)m["method"], path = (string)m["path"], body = (string)m["body"], beta = (string)m["beta"];
                    Task.Run(async () =>
                    {
                        var r = await AiProxy.Forward(provider, method, path, body, default, beta).ConfigureAwait(false);
                        Reply(id, new JsonObject { ["status"] = r.Status, ["body"] = r.Body, ["contentType"] = r.ContentType, ["retryAfter"] = r.RetryAfter }.ToJsonString());
                    });
                    break;
                }
                case "tool":
                {
                    var tool = (string)m["tool"];
                    var args = m["args"]?.ToJsonString() ?? "{}";
                    if (!(tool == "ops" || tool == "query" || tool == "run" || tool == "gh_edit" || tool == "undo" || tool == "view" || tool == "memory"))
                    {
                        Reply(id, Dispatcher.Reply(false, "not an assistant tool: " + tool));
                        break;
                    }
                    Task.Run(() =>
                    {
                        string res;
                        try { res = Dispatcher.Call(tool, args, 120000); }
                        catch (Exception e) { res = Dispatcher.Reply(false, "tool failed: " + e.Message); }
                        Reply(id, res);
                    });
                    break;
                }
                default:
                    Reply(id, Dispatcher.Reply(false, "unknown message"));
                    break;
            }
        }

        /// the answer to message `id` (any thread): runs window.__nxReply on the UI thread
        /// in its own method so the Grasshopper types are only touched once Grasshopper is loaded
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static bool GhWindowOpen()
        {
            var ed = Grasshopper.Instances.DocumentEditor;
            return ed != null && ed.Visible && ed.WindowState != System.Windows.Forms.FormWindowState.Minimized;
        }

        void Reply(int id, string json)
        {
            Application.Instance.AsyncInvoke(() =>
            {
                if (_instance != this) return;
                try { _ = _web.ExecuteScriptAsync($"window.__nxReply({id}, {json}); return '';"); } catch { }
            });
        }
    }
}
