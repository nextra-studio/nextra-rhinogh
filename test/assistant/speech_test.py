"""Speech to text and the settings' roles (user 2026-11-28), live Rhino with the real page:
  1 the host's transcription (AiProxy.Transcribe) with a WAV spoken by Windows speech, OpenAI and Gemini
  2 the microphone button: hidden with speech off, shown with speech on (OpenAI)
  3 the page may use the microphone (WebView2 permission granted by the host; no device = NotFoundError, still not "not allowed")
  4 the settings say which connection is in use and who decides / chats / transcribes
Settings are put back afterwards. usage: python test/assistant/speech_test.py [speech.wav]"""
import json, os, subprocess, sys, tempfile, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var P = asm.GetType("Nextra.Host.AssistantPanel"); var Cfg = asm.GetType("Nextra.Host.Config"); var AI = asm.GetType("Nextra.Host.AiProxy");
object Inst() => P.GetField("_instance", BF).GetValue(null);
string Get(string k) { var v = Cfg.GetMethod("GetString", BF).Invoke(null, new object[]{ k, null }); return v as string; }
void Set(string k, string v) => Cfg.GetMethod("Set", BF).Invoke(null, new object[]{ k, System.Text.Json.Nodes.JsonValue.Create(v) });
string Js(string code) { var i = Inst(); if (i == null) return "no panel"; var web = (Eto.Forms.WebView)P.GetField("_web", BF).GetValue(i); return web.ExecuteScript(code) ?? "null"; }
'''
fails = []


def cs(code):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:600])
    return t.split("stdout:\n", 1)[1].splitlines()[0].strip()


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


wav = sys.argv[1] if len(sys.argv) > 1 else os.path.join(tempfile.gettempdir(), "nexiy_speech.wav")
if not os.path.exists(wav):
    subprocess.run(["powershell", "-NoProfile", "-Command", f"Add-Type -AssemblyName System.Speech; $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.SetOutputToWaveFile('{wav}'); $s.Speak('Make a box one hundred by one hundred by one hundred.'); $s.Dispose()"], check=True)

saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { t = Get("assistant_transcribe"), m = Get("assistant_transcribe_model"), prefs = Get("assistant_prefs") }));'))
try:
    # 1 the host's transcription
    for prov in ("openai", "gemini"):
        out = cs(f'var b = System.IO.File.ReadAllBytes({json.dumps(wav)}); var t = (System.Threading.Tasks.Task<string>)AI.GetMethod("Transcribe", BF).Invoke(null, new object[]{{ "{prov}", "", b, "audio/wav", default(System.Threading.CancellationToken) }}); Console.WriteLine(t.GetAwaiter().GetResult());')
        check(f"1 host transcription with {prov}", "box" in out.lower() and ("100" in out or "hundred" in out.lower()), out)
    # 2 the microphone button follows the setting
    cs('Set("assistant_transcribe", "off"); var i = Inst(); if (i != null) ((Eto.Forms.Form)i).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    off = js("var m=document.getElementById('mic'); return m ? String(m.hidden) : 'missing';")
    check("2a speech off: no microphone button", off == "true", off)
    cs('Set("assistant_transcribe", "openai"); var i = Inst(); if (i != null) ((Eto.Forms.Form)i).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("reopened");')
    time.sleep(4)
    on = js("var m=document.getElementById('mic'); return m ? String(m.hidden) : 'missing';")
    check("2b speech on (OpenAI): the microphone button shows", on == "false", on)
    # 3 the page may use the microphone
    js("window.__mic='…'; navigator.mediaDevices.getUserMedia({audio:true}).then(function(s){ s.getTracks().forEach(function(t){t.stop();}); window.__mic='ok'; }).catch(function(e){ window.__mic=e.name; }); return 'asked';")
    time.sleep(3)
    mic = js("return window.__mic;")
    check("3 the page may use the microphone (not refused)", mic in ("ok", "NotFoundError"), mic)
    # 4 the settings: connection in use, who does what
    js("var s=document.getElementById('settings'); if (s.hidden) { var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); } return 'ok';")
    time.sleep(1.5)
    roles = js("var c=document.getElementById('inuse'); return c ? c.innerText.replace(/\s+/g,' ') : 'no card';")   # U7: the "In use now" card
    check("4 settings: connection in use and who does what", all(w.lower() in roles.lower() for w in ("In use now", "Connection", "Quick decides", "LLM chats", "Speech", "OpenAI")), roles)
finally:
    t, m, p = (json.dumps(saved.get(k) or d) for k, d in (("t", "off"), ("m", ""), ("prefs", "")))
    cs(f'var i = Inst(); if (i != null) ((Eto.Forms.Form)i).Close(); Set("assistant_transcribe", {t}); Set("assistant_transcribe_model", {m}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
