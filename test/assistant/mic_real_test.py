"""The microphone button end to end with a real recording (backlog U6): Rhino started with WebView2's fake microphone
playing a spoken WAV (no person needed). Start Rhino like this (PowerShell), then run the test:
    $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--use-fake-device-for-media-stream --use-file-for-fake-audio-capture="<wav>"'
    Start-Process "C:\\Program Files\\Rhino 8\\System\\Rhino.exe"
The WAV says "Make a box one hundred by one hundred by one hundred." For each provider (OpenAI, Gemini): press the
microphone button, wait, press it again; the words must land in the text box (no error message).
With a silent WAV instead (--expect-silence) the page must say that nothing was heard, and send nothing.
Settings are put back afterwards. usage: python test/assistant/mic_real_test.py [openai,gemini] [--expect-silence]"""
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
        if t.startswith("ok"): return ""      # the script printed nothing (an empty string from the page)
        raise RuntimeError(t[:600])
    out = t.split("stdout:\n", 1)[1].strip().splitlines()
    return out[0] if out else ""


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


silence = "--expect-silence" in sys.argv    # Rhino started with a silent WAV: the page must SAY that nothing was heard
args = [x for x in sys.argv[1:] if not x.startswith("--")]
provs = (args[0] if args else "openai,gemini").split(",")
saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { t = Get("assistant_transcribe"), m = Get("assistant_transcribe_model"), mode = Get("assistant_mode"), prefs = Get("assistant_prefs") }));'))
try:
    for prov in provs:
        cs(f'Set("assistant_mode", "api"); Set("assistant_transcribe", "{prov}"); Set("assistant_transcribe_model", ""); Set("assistant_prefs", "{{\\"mode\\":\\"quick\\",\\"apply\\":\\"manual\\",\\"voice\\":\\"push\\"}}"); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
        time.sleep(4)
        js("window.__errs=[]; window.addEventListener('error', function(e){ window.__errs.push(String(e.message)); }); window.addEventListener('unhandledrejection', function(e){ window.__errs.push('rejection: ' + String(e.reason && (e.reason.message || e.reason))); }); document.getElementById('q').value=''; return 'ok';")
        n0 = int(js("return String(document.querySelectorAll('#log .msg').length);"))
        hidden = js("return String(document.getElementById('mic').hidden);")
        # click to start, click to stop (the button acts on the press since U6: press + release quickly = a click)
        tap = "var m=document.getElementById('mic'); m.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); m.dispatchEvent(new PointerEvent('pointerup',{button:0,bubbles:true})); return 'pressed';"
        js(tap)
        time.sleep(8)
        state = js("return document.getElementById('mic').className;")
        js(tap)
        t0 = time.time(); q = ""; seen = []
        while time.time() - t0 < 60:      # until the words land or a message (an error) appears
            time.sleep(1)
            q = js("return document.getElementById('q').value;")
            cls = js("return document.getElementById('mic').className;").replace("icon", "").strip() or "idle"
            if not seen or seen[-1][1] != cls: seen.append((round(time.time() - t0, 1), cls))
            if q or int(js("return String(document.querySelectorAll('#log .msg').length);")) > n0: break
        print(f"  {prov}: button states after stop: {seen}")
        new_msgs = js(f"return [...document.querySelectorAll('#log .msg')].slice({n0}).map(function(m){{return m.innerText.replace(/\\s+/g,' ').slice(0,200);}}).join(' || ');")
        errs = js("return (window.__errs||[]).join(' | ');")
        print(f"  {prov}: mic hidden={hidden}, while recording class='{state}', text box='{q}', new messages='{new_msgs}', page errors='{errs}' ({time.time() - t0:.1f} s after stop)")
        if silence:
            check(f"{prov}: silence is said, not sent", not q and "nothing was heard" in new_msgs.lower(), new_msgs or q or errs)
        else:
            check(f"{prov}: the words land in the text box", "box" in q.lower() and ("100" in q or "hundred" in q.lower()), q or new_msgs or errs)
finally:
    t, m, mode, p = (json.dumps(saved.get(k) or d) for k, d in (("t", "off"), ("m", ""), ("mode", "api"), ("prefs", "")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_transcribe", {t}); Set("assistant_transcribe_model", {m}); Set("assistant_mode", {mode}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
