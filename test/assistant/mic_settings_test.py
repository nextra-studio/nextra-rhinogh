"""Settings > Voice: the microphone list and the Test button (backlog U16). Runs against the open Rhino; with the real microphone
it listens 3 s (nothing is recorded or sent anywhere), with WebView2's fake microphone (see mic_real_test.py) it hears the WAV.
Checks: the list has Windows default plus at least one microphone; Test ends with a sentence that names the microphone and says
whether sound was heard (never a bare "muted" with no device). Settings are put back afterwards.
usage: python test/assistant/mic_settings_test.py"""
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
NS = "System.Runtime.InteropServices"
# Windows' mute switch of the default microphone (read, or set), to check the Unmute button and to put the PC back as it was
MIC = (f'[{NS}.Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), {NS}.InterfaceType({NS}.ComInterfaceType.InterfaceIsIUnknown)] interface IAudioEndpointVolume {{ int f(); int g(); int GetChannelCount(out int c); int SetMasterVolumeLevel(float l, System.Guid g); int SetMasterVolumeLevelScalar(float l, System.Guid g); int GetMasterVolumeLevel(out float l); int GetMasterVolumeLevelScalar(out float l); int a(); int b(); int c(); int d(); int SetMute([{NS}.MarshalAs({NS}.UnmanagedType.Bool)] bool m, System.Guid g); int GetMute([{NS}.MarshalAs({NS}.UnmanagedType.Bool)] out bool m); }}\n'
       f'[{NS}.Guid("D666063F-1587-4E43-81F1-B948E807363F"), {NS}.InterfaceType({NS}.ComInterfaceType.InterfaceIsIUnknown)] interface IMMDevice {{ int Activate(ref System.Guid id, int ctx, System.IntPtr p, [{NS}.MarshalAs({NS}.UnmanagedType.IUnknown)] out object o); }}\n'
       f'[{NS}.Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), {NS}.InterfaceType({NS}.ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceEnumerator {{ int f(); int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }}\n'
       'var e = (IMMDeviceEnumerator)System.Activator.CreateInstance(System.Type.GetTypeFromCLSID(new System.Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); IMMDevice d; e.GetDefaultAudioEndpoint(1, 0, out d);\n'
       'var iid = typeof(IAudioEndpointVolume).GUID; object o; d.Activate(ref iid, 23, System.IntPtr.Zero, out o); var v = (IAudioEndpointVolume)o;\n')


def win_muted(set_to=None):
    code = MIC + (f"v.SetMute({'true' if set_to else 'false'}, System.Guid.Empty);\n" if set_to is not None else "") + "bool m; v.GetMute(out m); Console.WriteLine(m);"
    t = nx.call("run", {"lang": "cs", "code": code, "quiet": True}, timeout=60, log=False)[0].get("text", "")
    return "True" in t.split("stdout:", 1)[-1]


def cs(code, timeout=120):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, timeout=timeout, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        if t.startswith("ok"): return ""
        raise RuntimeError(t[:600])
    out = t.split("stdout:\n", 1)[1].strip().splitlines()
    return out[0] if out else ""


def js(code):
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


was_muted = win_muted()
print(f"  Windows mute switch at the start: {'on' if was_muted else 'off'}")
saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { t = Get("assistant_transcribe"), mode = Get("assistant_mode") }));'))
try:
    cs('Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    js("window.__errs=[]; window.addEventListener('unhandledrejection', function(e){ window.__errs.push(String(e.reason && (e.reason.message || e.reason))); }); return 'ok';")
    js("document.getElementById('gear').dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); document.getElementById('gear').dispatchEvent(new PointerEvent('pointerup',{button:0,bubbles:true})); document.getElementById('gear').click(); return 'ok';")
    time.sleep(1)
    js("var t=document.querySelector('[data-tab=voice]'); if(t) t.click(); return String(!!t);")
    time.sleep(1.5)
    opts = js("var s=document.querySelector('select[data-mic]'); return s ? [...s.options].map(function(o){return o.text;}).join(' | ') : 'no list';")
    print(f"  microphones: {opts}")
    check("the list has Windows default and a microphone", opts.startswith("Windows default") and opts.count("|") >= 1, opts)
    js("document.querySelector('[data-mictest]').click(); return 'ok';")
    t0 = time.time(); res = ""; peak_bar = 0
    while time.time() - t0 < 15:
        time.sleep(0.5)
        w = js("return document.querySelector('.miclevel i').style.width || '0';")
        try: peak_bar = max(peak_bar, int(w.rstrip('%') or 0))
        except ValueError: pass
        res = js("return document.querySelector('[data-micres]').textContent;")
        if not res.startswith("Listening") and not res.startswith("Speak for"): break
    errs = js("return (window.__errs||[]).join(' | ');")
    print(f"  result after {time.time() - t0:.1f} s: {res}  (level bar peaked at {peak_bar} %; page errors: '{errs}')")
    res = res.replace('\\"', '"')      # the page's text comes back with its quotes escaped
    check("Test ends with a sentence that names the microphone, or Windows' mute switch", res.startswith('"') or "could not start" in res or "switched to mute" in res, res)
    check("no page errors", not errs, errs)
    if was_muted:
        time.sleep(2)
        res = js("return document.querySelector('[data-micres]').textContent;")
        has_btn = js("return String(!!document.querySelector('[data-micres] button'));")
        print(f"  muted in Windows: {res} (Unmute button: {has_btn})")
        check("Windows' mute switch is named, with an Unmute button", "switched to mute" in res and has_btn == "true", res)
        js("document.querySelector('[data-micres] button').click(); return 'ok';")
        t0 = time.time()
        while time.time() - t0 < 20:
            time.sleep(0.5)
            res = js("return document.querySelector('[data-micres]').textContent;")
            if res.startswith('"') or "kept it muted" in res or "could not start" in res: break
        res = res.replace('\\"', '"')
        print(f"  after Unmute: {res}")
        check("after Unmute the microphone gives sound", res.startswith('"') and "silence" not in res and not win_muted(), res)
finally:
    if was_muted and not win_muted(): win_muted(True); print("  Windows mute switch put back on")
    t, mode = (json.dumps(saved.get(k) or d) for k, d in (("t", "off"), ("mode", "api")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_transcribe", {t}); Set("assistant_mode", {mode}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
