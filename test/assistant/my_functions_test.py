"""Settings > Skills > Your own functions (backlog item 16): off by default; with a folder and the switch on, the folder's
functions are listed with how heavy each is, and the setting is saved. The panel's settings are put back afterwards.
usage: python test/assistant/my_functions_test.py [folder]"""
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
DIR = sys.argv[1] if len(sys.argv) > 1 else r"C:/Users/tatsu/OneDrive/Digitalization/nextra.zero/rhino_python_util/functions"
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
    prefs = json.loads(saved.get("p") or "{}")
    prefs.pop("myFns", None)
    cs(f'Set("assistant_mode", "api"); Set("assistant_prefs", {json.dumps(json.dumps(prefs))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    js("var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); g.dispatchEvent(new PointerEvent('pointerup',{button:0,bubbles:true})); return 'ok';")
    time.sleep(1)
    js("var t=document.querySelector('[data-tab=skills]'); if(t) t.click(); return String(!!t);")
    time.sleep(1.5)
    on = js("var s=document.getElementById('fnsw'); return s ? String(s.checked) : 'none';")
    st = js("return document.getElementById('fnst').textContent;")
    check("off by default", on == "false" and "off" in st, f"{on}: {st}")
    js("var d=document.getElementById('fndir'); d.value=" + json.dumps(DIR) + "; d.dispatchEvent(new Event('change')); var s=document.getElementById('fnsw'); s.checked=true; s.dispatchEvent(new Event('change')); return 'ok';")
    time.sleep(3)
    rows = js("return [...document.querySelectorAll('#fnl .skrow')].map(function(r){ return r.querySelector('b').textContent + ' ' + r.querySelector('.cost').textContent; }).join(' | ');")
    st = js("return document.getElementById('fnst').textContent;")
    print(f"  listed: {rows}")
    check("on: the folder's functions with how heavy each is", "structural_model heavy" in rows.replace(".py", "") and "mid_surfaces medium" in rows.replace(".py", "") and "on:" in st, st)
    sp = json.loads(cs('Console.WriteLine(Get("assistant_prefs"));') or "{}")
    check("the setting is saved", (sp.get("myFns") or {}).get("on") is True and sp["myFns"].get("dir") == DIR, str(sp.get("myFns")))
finally:
    p, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {p}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
