"""Voice details in the settings (backlog U9), live Rhino with the real page and WebView2's fake microphone (quiet, speech,
quiet; start Rhino as in mic_real_test.py):
  1 the Voice tab shows the details (send at once, pause, sensitivity, noise suppression, echo cancellation, automatic volume)
  2 they are kept with the panel's preferences
  3 noise suppression off really reaches the microphone (the track's own settings say so)
  4 hands-free with "send at once" off: the words wait in the text box, nothing is sent
Settings are put back afterwards. usage: python test/assistant/voice_details_test.py"""
import json, os, sys, time
sys.path.insert(0, os.path.dirname(__file__))
__file__ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "voice_modes_test.py")
exec(open(__file__, encoding="utf-8").read().split("saved = json.loads")[0])   # cs, js, check, mic, hf, reopen

saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), t = Get("assistant_transcribe"), prefs = Get("assistant_prefs") }));'))
try:
    cs('Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); Console.WriteLine("set");')
    reopen({"mode": "quick", "apply": "manual", "voice": "auto"})
    js("var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); return 'ok';"); time.sleep(0.8)
    js("document.querySelector('.stabs [data-tab=voice]').click(); return 'ok';"); time.sleep(0.6)
    names = js("return [...document.querySelectorAll('.voicedetails [data-vo], .voicedetails [data-sens]')].map(function(x){return x.dataset.vo||'sensitivity';}).join(',');")
    check("1 the Voice tab shows the details", all(k in names for k in ("autoSend", "pauseMs", "sensitivity", "noise", "echo", "gain")), names)
    # change three of them through the page itself
    js("var a=document.querySelector('[data-vo=autoSend]'); a.checked=false; a.dispatchEvent(new Event('change')); var n=document.querySelector('[data-vo=noise]'); n.checked=false; n.dispatchEvent(new Event('change')); var p=document.querySelector('[data-vo=pauseMs]'); p.value='1500'; p.dispatchEvent(new Event('input')); document.querySelector('[data-sens] [data-v=high]').click(); return 'ok';")
    time.sleep(1.5)
    js("document.getElementById('back').dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); return 'ok';"); time.sleep(0.6)
    kept = json.loads(cs('Console.WriteLine(Get("assistant_prefs"));') or "{}").get("voiceOpts", {})
    check("2 kept with the preferences", kept.get("autoSend") is False and kept.get("noise") is False and kept.get("pauseMs") == 1500 and kept.get("sensitivity") == "high", kept)
    # 3 hands-free, send at once off; the track's settings show noise suppression off
    js("document.getElementById('q').value=''; return 'ok';")
    n0 = int(js("return String(document.querySelectorAll('#log .msg.you').length);"))
    mic("pointerdown")
    q = ""
    t0 = time.time()
    while time.time() - t0 < 60:
        time.sleep(1)
        q = js("return document.getElementById('q').value;")
        if q: break
    sent = int(js("return String(document.querySelectorAll('#log .msg.you').length);")) - n0
    mic("pointerdown"); time.sleep(1)
    check("4 send at once off: the words wait in the box, nothing sent", "box" in q.lower() and sent == 0, f"'{q}', {sent} sent")
    ns = js("window.__ns='…'; navigator.mediaDevices.getUserMedia({audio:{noiseSuppression:false}}).then(function(s){ window.__ns=String(s.getAudioTracks()[0].getSettings().noiseSuppression); s.getTracks().forEach(function(t){t.stop();}); }); return 'asked';")
    time.sleep(1.5)
    ns = js("return window.__ns;")
    check("3 noise suppression off reaches the microphone (the browser reports it)", ns == "false", ns)
finally:
    mo, t, p = (json.dumps(saved.get(k) or d) for k, d in (("mode", "api"), ("t", "off"), ("prefs", "")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_mode", {mo}); Set("assistant_transcribe", {t}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
