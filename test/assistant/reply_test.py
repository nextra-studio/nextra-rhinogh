"""Apply / discard / undo by text (backlog item 21; spoken words arrive the same way): Quick, Manual. "make a box ..." gives a
proposal; "yes, do it" applies it (a box in Rhino); "undo that" takes it back (no box); a second proposal and "no, cancel"
discards it. Each checked in Rhino. Settings are put back. usage: python test/assistant/reply_test.py"""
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


def boxes():
    t = nx.call("run", {"lang": "py", "code": "import scriptcontext as sc, Rhino\nprint(len([o for o in sc.doc.Objects if o.Geometry.GetBoundingBox(True).Diagonal.Length > 170 and o.Geometry.GetBoundingBox(True).Diagonal.Length < 175]))", "quiet": True}, timeout=60, log=False)[0].get("text", "")
    return int(t.split("stdout:")[-1].strip().split()[0])


def say_(text, secs=30):
    n0 = int(js("return String(document.querySelectorAll('#log .msg').length);"))
    js("var q=document.getElementById('q'); q.value=" + json.dumps(text) + "; q.dispatchEvent(new Event('input')); document.getElementById('ask').requestSubmit(); return 'ok';")
    t0 = time.time()
    while time.time() - t0 < secs:
        time.sleep(1)
        if js("return document.getElementById('go').getAttribute('aria-label');") == "Send" and int(js("return String(document.querySelectorAll('#log .msg').length);")) > n0 + 1: break
    time.sleep(1)
    return js(f"return [...document.querySelectorAll('#log .msg')].slice({n0 + 1}).map(m => m.innerText.replace(/\\\\s+/g,' ')).join(' || ');")


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { p = Get("assistant_prefs"), mode = Get("assistant_mode") }));'))
try:
    nx.call("run", {"lang": "py", "code": "import scriptcontext as sc\nfor o in list(sc.doc.Objects): sc.doc.Objects.Delete(o, True)\nprint('clear')", "quiet": True}, timeout=60, log=False)
    p = json.loads(saved.get("p") or "{}"); p["mode"] = "quick"; p["apply"] = "manual"
    cs(f'Set("assistant_mode", "api"); Set("assistant_prefs", {json.dumps(json.dumps(p))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    r = say_("make a box 100 by 100 by 100")
    check("a proposal", "Proposal" in r or "PROPOSAL" in r, r[:120])
    r = say_("yes, do it"); n = boxes()
    print(f"  'yes, do it': {r[:160]} | boxes {n}")
    check("'yes, do it' applies it", n == 1, r[:120])
    r = say_("undo that"); n = boxes()
    print(f"  'undo that': {r[:160]} | boxes {n}")
    check("'undo that' takes it back", n == 0 and "Undone" in r, r[:120])
    r = say_("make a box 100 by 100 by 100")
    r = say_("no, cancel"); n = boxes()
    print(f"  'no, cancel': {r[:160]} | boxes {n}")
    check("'no, cancel' discards it", n == 0 and "Discarded" in r, r[:120])
finally:
    pp, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {pp}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
