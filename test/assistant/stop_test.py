"""Stop while working (backlog item 20): during a request the send button is a Stop button; pressing it ends the request,
the panel says "Stopped", and the button is Send again. Sends one LLM request with your keys. Settings are put back.
usage: python test/assistant/stop_test.py"""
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
    p = json.loads(saved.get("p") or "{}"); p["mode"] = "llm"; p["apply"] = "manual"
    cs(f'Set("assistant_mode", "api"); Set("assistant_prefs", {json.dumps(json.dumps(p))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    js("var q=document.getElementById('q'); q.value='Build a twisted tower of 40 floors with slabs, columns and a core, then describe it in detail'; q.dispatchEvent(new Event('input')); document.getElementById('ask').requestSubmit(); return 'ok';")
    time.sleep(3)
    lab = js("return document.getElementById('go').getAttribute('aria-label');")
    check("while working the send button is Stop", lab == "Stop", lab)
    t0 = time.time()
    js("document.getElementById('ask').requestSubmit(); return 'ok';")
    last = ""
    while time.time() - t0 < 40:
        time.sleep(1)
        if js("return document.getElementById('go').getAttribute('aria-label');") == "Send": break
    dt = time.time() - t0
    last = js("var m=[...document.querySelectorAll('#log .msg')].pop(); return m.innerText.replace(/\\\\s+/g,' ');")
    print(f"  stopped after {dt:.1f} s: {last[:200]}")
    check("pressing Stop ends the request, says so, and the button is Send again", dt < 40 and "Stopped" in last, last[:120])
finally:
    pp, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {pp}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
