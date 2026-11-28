"""Screenshots of the settings panel (connection in use, who does what, speech) and the microphone button, for the docs.
usage: python test/assistant/shots_settings.py <out dir>     (settings are put back afterwards)"""
import os, sys, time
sys.path.insert(0, os.path.dirname(__file__))
import shots as S  # noqa: E402

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
# a fresh page (the panel keeps its page when closed; a new build needs a new page)
S.cs('var i0 = P.GetField("_instance", BF).GetValue(null); if (i0 != null) ((Eto.Forms.Form)i0).Close(); Console.WriteLine("closed");')
S.config(assistant_transcribe="openai")
S.panel(False); S.panel()
time.sleep(1.5)
S.js("var st=document.getElementById('settings'); if (!st.hidden) { var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); } return 'ok';"); time.sleep(0.8)
S.shot_panel(os.path.join(out, "panel-mic.png"))
S.js("var st=document.getElementById('settings'); if (st.hidden) { var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); } return 'ok';")   # open only when closed (the panel keeps its page now)
time.sleep(1.2); S.mask_keys(); time.sleep(0.3)
S.js("var s=document.getElementById('settings'); var p=s.querySelector('.pick'); if (p) s.scrollTop = p.offsetTop - 80; return 'ok';")
time.sleep(0.6)
S.shot_panel(os.path.join(out, "settings-roles-speech.png"))
S.js("document.getElementById('settings').scrollTop = 0; return 'ok';"); time.sleep(0.5); S.mask_keys(); time.sleep(0.3)
S.shot_panel(os.path.join(out, "settings-connection.png"))
S.config(assistant_transcribe="off")
S.panel(False)
print("saved to", out)
