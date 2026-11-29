"""Hands-free with a microphone that Windows has muted (backlog U16, the user's screenshot 2026-11-29): the chat names Windows'
mute switch and offers Unmute it, instead of pointing at the volume. Needs the default microphone muted in Windows (it is not
unmuted here). Settings are put back afterwards. usage: python test/assistant/mic_handsfree_test.py"""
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


press = "function press(el){ el.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); el.dispatchEvent(new PointerEvent('pointerup',{button:0,bubbles:true})); }"
saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { p = Get("assistant_prefs"), t = Get("assistant_transcribe"), mode = Get("assistant_mode") }));'))
try:
    prefs = json.loads(saved.get("p") or "{}"); prefs["voice"] = "auto"
    cs(f'Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); Set("assistant_prefs", {json.dumps(json.dumps(prefs))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    n0 = int(js("return String(document.querySelectorAll('#log .msg').length);"))
    js(press + " press(document.getElementById('mic')); return 'ok';")
    t0 = time.time(); msg = ""
    while time.time() - t0 < 30:
        time.sleep(1)
        if int(js("return String(document.querySelectorAll('#log .msg').length);")) > n0:
            time.sleep(2)
            msg = js("var m=[...document.querySelectorAll('#log .msg')].pop(); return m.innerText.replace(/\\s+/g,' ');")
            break
    btn = js("var m=[...document.querySelectorAll('#log .msg')].pop(); var b=m && m.querySelector('button'); return b ? b.textContent : 'none';")
    print(f"  message: {msg[:300]}  (button: {btn})")
    check("hands-free names Windows' mute switch", "switched to mute" in msg and "volume above 0" not in msg, msg[:200])
    check("with an Unmute it button in the chat", btn == "Unmute it", btn)
finally:
    js(press + " var b=document.getElementById('mic'); if (b && b.classList.contains('hf')) press(b); return 'ok';")
    p, t, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("t", "off"), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {p}); Set("assistant_transcribe", {t}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
