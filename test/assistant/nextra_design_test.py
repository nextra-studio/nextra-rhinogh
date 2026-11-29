"""Nextra Design in the assistant (backlog item 19): with the Nextra Design switch on, an LLM-mode request that needs Nextra
Design calls its tools (the connector starts) and answers from them. Sends one LLM request with your keys. Settings are put back.
usage: python test/assistant/nextra_design_test.py"""
import json, os, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var Cfg = asm.GetType("Nextra.Host.Config"); var P = asm.GetType("Nextra.Host.AssistantPanel");
string Get(string k) { var v = Cfg.GetMethod("GetString", BF).Invoke(null, new object[]{ k, null }); return v as string; }
void Set(string k, string v) => Cfg.GetMethod("Set", BF).Invoke(null, new object[]{ k, System.Text.Json.Nodes.JsonValue.Create(v) });
object Inst() => P.GetField("_instance", BF).GetValue(null);
string Js(string code) { var i = Inst(); if (i == null) return "no panel"; var web = (Eto.Forms.WebView)P.GetField("_web", BF).GetValue(i); return web.ExecuteScript(code) ?? "null"; }
'''
ASK = "Using Nextra Design: which timber strength classes does its library have? List a few."
fails = []


def cs(code, timeout=120):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, timeout=timeout, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        if t.startswith("ok"): return ""
        raise RuntimeError(t[:600])
    out = t.split("stdout:\n", 1)[1].strip().splitlines()
    return out[0] if out else ""


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));').replace('\\"', '"')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { p = Get("assistant_prefs"), mode = Get("assistant_mode") }));'))
try:
    p = json.loads(saved.get("p") or "{}"); p["mode"] = "llm"
    cs(f'Set("assistant_mode", "api"); Set("assistant_prefs", {json.dumps(json.dumps(p))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    n0 = int(js("return String(document.querySelectorAll('#log .msg').length);"))
    js("var q=document.getElementById('q'); q.value=" + json.dumps(ASK) + "; q.dispatchEvent(new Event('input')); document.getElementById('ask').requestSubmit(); return 'ok';")
    t0 = time.time(); reply = ""
    while time.time() - t0 < 150:
        time.sleep(2)
        reply = js(f"var ms=[...document.querySelectorAll('#log .msg.bot, #log .msg.err')].slice(0); var m=ms.pop(); return m && document.querySelectorAll('#log .msg').length > {n0 + 1} ? m.innerText.replace(/\\\\s+/g,' ') + ' [steps] ' + [...m.querySelectorAll('details li')].map(li => li.textContent).join(' | ') : '';")
        if reply and "Working" not in reply: break
    print(f"  after {time.time() - t0:.0f} s: {reply[:700]}")
    check("the answer used Nextra Design's tools", "nextra-design" in reply.lower() or "nextra_" in reply.lower(), reply[-200:])
    check("not 'unavailable'", "unavailable" not in reply.lower() and "not available" not in reply.lower(), reply[:200])
finally:
    pp, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {pp}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
