"""MCP connectors in API mode, end to end (backlog B4): live Rhino, the real page, LLM mode with the person's keys.
  1 with the fake connector (test/assistant/fake_mcp.js) on, LLM mode is asked to add 17 and 25 with it: the answer says 42
    and the steps show the connector call
  2 Quick mode does not start connectors (no fake server process after a Quick request)
Settings (mode, prefs, connectors) are put back afterwards. usage: python test/assistant/connector_llm_test.py"""
import json, os, subprocess, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

FAKE = os.path.abspath(os.path.join(os.path.dirname(__file__), "fake_mcp.js")).replace("\\", "/")
H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var Cfg = asm.GetType("Nextra.Host.Config"); var P = asm.GetType("Nextra.Host.AssistantPanel"); var M = asm.GetType("Nextra.Host.McpClients");
string Get(string k) { var v = Cfg.GetMethod("GetString", BF).Invoke(null, new object[]{ k, null }); return v as string; }
void Set(string k, string v) => Cfg.GetMethod("Set", BF).Invoke(null, new object[]{ k, System.Text.Json.Nodes.JsonValue.Create(v) });
object Inst() => P.GetField("_instance", BF).GetValue(null);
string Js(string code) { var i = Inst(); if (i == null) return "no panel"; var web = (Eto.Forms.WebView)P.GetField("_web", BF).GetValue(i); return web.ExecuteScript(code) ?? "null"; }
void StopAll() => M.GetMethod("StopAll", BF).Invoke(null, null);
'''
fails = []


def cs(code, timeout=120):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, timeout=timeout, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:600])
    return t.split("stdout:\n", 1)[1].strip().splitlines()[0]


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


def ask(text, wait=150):
    js("var q=document.getElementById('q'); q.value=" + json.dumps(text) + "; document.getElementById('ask').requestSubmit(); return 'sent';")
    t0 = time.time()
    while time.time() - t0 < wait:
        time.sleep(2)
        if js("return document.querySelector('.msg.wait') ? 'wait' : 'done';") == "done":
            return round(time.time() - t0, 1)
    raise RuntimeError("no answer in time")


def fake_procs():
    out = subprocess.run(["powershell", "-NoProfile", "-Command", "(Get-CimInstance Win32_Process -Filter \"Name='node.exe'\" | ? { $_.CommandLine -like '*fake_mcp.js*' } | Measure-Object).Count"], capture_output=True, text=True).stdout.strip()
    return int(out or 0)


def reopen(prefs):
    cs(f'Set("assistant_prefs", {json.dumps(json.dumps(prefs))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), prefs = Get("assistant_prefs"), conns = Get("assistant_connectors") }));'))
conns = json.dumps([{"name": "fake", "command": "node", "args": [FAKE], "env": {}, "enabled": True}])
try:
    cs(f'StopAll(); Set("assistant_mode", "api"); Set("assistant_connectors", {json.dumps(conns)}); Console.WriteLine("set");')
    # 1 LLM mode uses the connector
    reopen({"mode": "llm", "apply": "auto"})
    took = ask("Use my fake connector's add tool to add 17 and 25, and tell me the result.")
    last = js("var m=[...document.querySelectorAll('#log .msg')].pop(); return m ? m.innerText.replace(/\\s+/g,' ').slice(0,600) : '';")
    steps = js("var d=[...document.querySelectorAll('#log details')].pop(); return d ? d.textContent.replace(/\\s+/g,' ').slice(0,400) : '';")
    check("1 LLM mode used the connector: the answer says 42", "42" in last, f"{took} s: {last[:200]}")
    check("1b the steps show the connector call", "fake/add" in steps or "connector" in steps, steps[:200])
    # 2 Quick mode never starts a connector
    cs('StopAll(); Console.WriteLine("stopped");')
    time.sleep(1.5)
    reopen({"mode": "quick", "apply": "auto"})
    ask("make a 100 x 100 x 100 box")
    time.sleep(1)
    check("2 Quick mode starts no connector", fake_procs() == 0, f"{fake_procs()} fake server processes")
finally:
    m, p, c = (json.dumps(saved.get(k) or d) for k, d in (("mode", "api"), ("prefs", ""), ("conns", "[]")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); StopAll(); Set("assistant_mode", {m}); Set("assistant_prefs", {p}); Set("assistant_connectors", {c}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
