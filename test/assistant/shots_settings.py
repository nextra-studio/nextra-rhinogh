"""Screenshots of the settings page (U7: its own page with "← Chat", the "In use now" card, tabs) and the microphone button,
for the docs and for checking the layout. One picture per tab, plus the Connection tab's CLI view while API keys are in use
(it shows the "Use CLI" switch). usage: python test/assistant/shots_settings.py <out dir>   (settings are put back afterwards)"""
import os, sys, time
sys.path.insert(0, os.path.dirname(__file__))
import shots as S  # noqa: E402

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
GEAR = "var g=document.getElementById('gear'); g.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true}));"
# a fresh page (the panel keeps its page when closed; a new build needs a new page)
S.cs('var i0 = P.GetField("_instance", BF).GetValue(null); if (i0 != null) ((Eto.Forms.Form)i0).Close(); Console.WriteLine("closed");')
S.config(assistant_transcribe="openai")
S.panel(False); S.panel()
time.sleep(1.5)
S.js("if (document.getElementById('app').classList.contains('in-settings')) { " + GEAR + " } return 'ok';"); time.sleep(0.8)
S.shot_panel(os.path.join(out, "panel-mic.png"))
S.js("if (!document.getElementById('app').classList.contains('in-settings')) { " + GEAR + " } return 'ok';")
time.sleep(1.0)
for tab in ("models", "connection", "voice", "nexiy", "skills"):
    S.js(f"document.querySelector('.stabs [data-tab={tab}]').click(); document.getElementById('settings').scrollTop = 0; return 'ok';")
    time.sleep(0.9); S.mask_keys(); time.sleep(0.3)
    S.shot_panel(os.path.join(out, f"settings-{tab}.png"))
S.js("document.querySelector('.stabs [data-tab=connection]').click(); return 'ok';"); time.sleep(0.6)
S.js("document.querySelector('.subtabs [data-view=cli]').click(); return 'ok';"); time.sleep(0.8)
S.shot_panel(os.path.join(out, "settings-connection-cli-view.png"))
S.js("document.querySelector('.stabs [data-tab=models]').click(); return 'ok';")
S.config(assistant_transcribe="off")
S.panel(False)
print("saved to", out)
