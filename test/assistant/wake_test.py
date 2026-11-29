"""Hands-free: the silence cut-off and the wake word "Nexiy" (backlog item 18), with WebView2's fake microphone playing a WAV:
10 s of silence, then "Nexy, make a box one hundred by one hundred by one hundred.", then silence (looped by WebView2).
Start Rhino like this (PowerShell), then run the test:
    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--use-fake-device-for-media-stream --use-file-for-fake-audio-capture="<wav>"'
    Start-Process "C:\\Program Files\\Rhino 8\\System\\Rhino.exe"
1. wake on: after 6 s without speech (idleMin 0.1, set in the saved settings) hands-free sleeps and says so; the spoken name
   wakes it and the request after the name lands as your message.
2. wake off: after 6 s without speech hands-free stops and says so.
Settings are put back afterwards. usage: python test/assistant/wake_test.py"""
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
msgs = "return [...document.querySelectorAll('#log .msg')].slice(__N__).map(function(m){ return m.className.replace('msg ','') + ': ' + m.innerText.replace(/\\\\s+/g,' ').slice(0,140); }).join(' || ');"


def open_with(prefs):
    cs(f'Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); Set("assistant_prefs", {json.dumps(json.dumps(prefs))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    return int(js("return String(document.querySelectorAll('#log .msg').length);"))


def wait_for(n0, pattern, secs):
    t0 = time.time(); seen = ""
    while time.time() - t0 < secs:
        time.sleep(1)
        seen = js(msgs.replace("__N__", str(n0)))
        if pattern(seen): break
    return seen, time.time() - t0


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { p = Get("assistant_prefs"), t = Get("assistant_transcribe"), mode = Get("assistant_mode") }));'))
base = json.loads(saved.get("p") or "{}")
try:
    # 1 wake on
    p = dict(base); p["voice"] = "auto"; p["apply"] = "manual"; p["mode"] = "quick"; p["voiceOpts"] = {**(base.get("voiceOpts") or {}), "idleMin": 0.1, "wake": True}
    n0 = open_with(p)
    js(press + " press(document.getElementById('mic')); return 'ok';")
    seen, t = wait_for(n0, lambda s: "is asleep" in s, 25)
    state = js("return document.getElementById('mic').dataset.hf || '';")
    print(f"  after {t:.0f} s: {seen[:300]} (button: {state})")
    check("wake on: asleep after the silence, and said", "is asleep" in seen and state == "asleep", state)
    seen, t = wait_for(n0, lambda s: "you: make a box" in s.lower() or "you: make a box" in s, 45)
    print(f"  after {t:.0f} s more: {seen[:500]}")
    check("the name wakes it and the request after the name lands", "Awake" in seen and "you: make a box" in seen.lower().replace("you: make", "you: make"), seen[-200:])
    js(press + " var b=document.getElementById('mic'); if (b.classList.contains('hf')) press(b); return 'ok';")
    time.sleep(2)
    # 2 wake off: stop after the silence
    p["voiceOpts"]["wake"] = False
    n0 = open_with(p)
    js(press + " press(document.getElementById('mic')); return 'ok';")
    seen, t = wait_for(n0, lambda s: "stopped after" in s, 45)
    state = js("return document.getElementById('mic').dataset.hf || '';")
    print(f"  after {t:.0f} s: {seen[-300:]} (button: {state})")
    check("wake off: stops after the silence, and said", "stopped after" in seen and state == "off", state)
finally:
    js(press + " var b=document.getElementById('mic'); if (b && b.classList.contains('hf')) press(b); return 'ok';")
    pp, tt, mode = (json.dumps(saved.get(k) or d) for k, d in (("p", ""), ("t", "off"), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_prefs", {pp}); Set("assistant_transcribe", {tt}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
