"""Model names in the panel's settings (user 2026-11-28): any model name can be typed; a wrong one is refused with a clear message
and not saved; a right one says "works"; the header says who does which job (the models in its tooltips). Live Rhino, the real page, API-key mode.
usage: python test/assistant/model_names_test.py"""
import json, os, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var P = asm.GetType("Nextra.Host.AssistantPanel"); var Cfg = asm.GetType("Nextra.Host.Config");
object Inst() => P.GetField("_instance", BF).GetValue(null);
string Get(string k) { var v = Cfg.GetMethod("GetString", BF).Invoke(null, new object[]{ k, null }); return v as string; }
string Js(string code) { var i = Inst(); if (i == null) return "no panel"; var web = (Eto.Forms.WebView)P.GetField("_web", BF).GetValue(i); return web.ExecuteScript(code) ?? "null"; }
'''
fails = []


def cs(code):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:500])
    return t.split("stdout:\n", 1)[1].splitlines()[0].strip()


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


def set_model(value, wait=25):
    js("var s=document.getElementById('settings'); if (s.hidden) { var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); } return 'ok';")
    js("var t=document.querySelector('.stabs [data-tab=models]'); if (t) t.click(); return 'ok';")   # U7: the model fields are on the Models tab
    time.sleep(0.4)
    time.sleep(1.2)
    js("var i=document.querySelector('[data-model=decision]'); i.value=" + json.dumps(value) + "; i.dispatchEvent(new Event('change')); return 'ok';")
    t0 = time.time()
    while time.time() - t0 < wait:
        time.sleep(1.5)
        st = js("var e=document.querySelector('[data-state=decision]'); return e ? e.textContent : 'none';")
        if st and st not in ("checking…", "", "none"):
            return st
    return st


before = cs('Console.WriteLine(Get("assistant_prefs") ?? "");')
try:
    cs('if (Inst() == null || !((Eto.Forms.Form)Inst()).Visible) P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    bad = set_model("gpt-6-lunaa")
    check("a misspelt model is refused with a clear message", "does not know the model" in bad and "gpt-6-lunaa" in bad, bad[:160])
    saved = cs('Console.WriteLine(Get("assistant_prefs") ?? "");')
    check("... and not saved", "gpt-6-lunaa" not in saved, saved[:120])
    good = set_model("gpt-6-luna")
    check("a right model name says works", good == "works", good)
    # U8: the header says who does which job; the exact model is in each chip's tooltip
    who = js("return document.getElementById('who').textContent + ' | ' + [...document.querySelectorAll('#who .rolechip')].map(function(c){return c.title;}).join(' / ');")
    check("the header shows who decides and the model in use", "decides" in who and "gpt-6-luna" in who, who)
finally:
    # the page saves its settings while it lives: close it, then put back the settings it found
    cs('var i = Inst(); if (i != null) ((Eto.Forms.Form)i).Close(); Cfg.GetMethod("Set", BF).Invoke(null, new object[]{ "assistant_prefs", System.Text.Json.Nodes.JsonValue.Create(' + json.dumps(before) + ') }); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
