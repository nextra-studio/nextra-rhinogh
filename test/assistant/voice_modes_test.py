"""Voice modes (backlog U6, user 2026-11-28: push to talk or automatic; Silero VAD; "show text and automatically send"), live Rhino
with the real page and WebView2's fake microphone playing a WAV of silence, "Make a box one hundred by one hundred by one
hundred.", silence (start Rhino as in mic_real_test.py, with that WAV). Quick mode, Auto apply, OpenAI transcribes.
  1 push to talk: hold the microphone button ~5 s, let go: the words land in the text box (not sent)
  2 hands-free: one press starts listening (the speech detector loads and listens); the spoken request is shown as your
    message and sent by itself; Nexiy makes the box; a press stops listening
  3 hiding the panel stops hands-free listening
Settings are put back afterwards. usage: python test/assistant/voice_modes_test.py"""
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
    return cs('Console.WriteLine(Js(' + json.dumps(code) + '));')


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


def mic(ev):
    js(f"document.getElementById('mic').dispatchEvent(new PointerEvent('{ev}',{{button:0,bubbles:true}})); return 'ok';")


def hf():
    return js("var m=document.getElementById('mic'); return (m.dataset.hf||'off') + (m.classList.contains('hf') ? '' : '/no-hf');")


def reopen(prefs):
    cs(f'Set("assistant_prefs", {json.dumps(json.dumps(prefs))}); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)


def boxes():
    e = nx.call("ops", {"action": "elements"}, log=False)[0]["text"]
    els = json.loads(e[e.index("{"):])["elements"]
    return [x for x in els if x.get("size") == [100, 100, 100]]


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), t = Get("assistant_transcribe"), m = Get("assistant_transcribe_model"), prefs = Get("assistant_prefs") }));'))
try:
    cs('Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); Set("assistant_transcribe_model", ""); Console.WriteLine("set");')
    nx.call("run", {"code": "import Rhino\nRhino.RhinoDoc.ActiveDoc.Objects.Clear()\nprint('clear')", "quiet": True}, log=False)
    # 1 push to talk
    reopen({"mode": "quick", "apply": "auto", "voice": "push"})
    js("document.getElementById('q').value=''; return 'ok';")
    mic("pointerdown"); time.sleep(9.5); mic("pointerup")          # one loop of the WAV (2 s quiet, 4 s words, 3 s quiet)
    q = ""
    for _ in range(40):
        time.sleep(1)
        q = js("return document.getElementById('q').value;")
        if q: break
    n_msgs = int(js("return String(document.querySelectorAll('#log .msg.you').length);"))
    check("1 push to talk: held, let go, the words in the box (not sent)", "box" in q.lower() and n_msgs == 0, f"'{q}', {n_msgs} sent")
    # 2 hands-free
    reopen({"mode": "quick", "apply": "auto", "voice": "auto"})
    js("document.getElementById('q').value=''; return 'ok';")
    mic("pointerdown")
    states = []
    you = ""
    t0 = time.time()
    while time.time() - t0 < 60:
        time.sleep(1)
        st = hf()
        if not states or states[-1] != st: states.append(st)
        you = js("var m=[...document.querySelectorAll('#log .msg.you')].pop(); return m ? m.innerText.replace(/\\s+/g,' ') : '';")
        if you: break
    print(f"  hands-free states: {states}; first request after {time.time() - t0:.1f} s")
    check("2a hands-free listens (the speech detector loaded)", any(s.startswith("listening") for s in states), states)
    check("2b the spoken request is shown as your message and sent", "box" in you.lower(), you)
    for _ in range(40):
        time.sleep(1)
        if js("return document.querySelector('.msg.wait') ? 'wait' : 'done';") == "done" and boxes(): break
    check("2c Nexiy made the box", len(boxes()) >= 1, f"{len(boxes())} boxes")
    mic("pointerdown"); time.sleep(1.5)
    check("2d a press stops listening", hf().startswith("off"), hf())
    # 3 hiding the panel stops listening
    mic("pointerdown"); time.sleep(6)
    before = hf()
    cs('P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("hidden");'); time.sleep(2)
    after = hf()
    check("3 hiding the panel stops hands-free", before.split("/")[0] in ("listening", "hearing", "working", "loading") and after.startswith("off"), f"{before} -> {after}")
finally:
    mo, t, m, p = (json.dumps(saved.get(k) or d) for k, d in (("mode", "api"), ("t", "off"), ("m", ""), ("prefs", "")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_mode", {mo}); Set("assistant_transcribe", {t}); Set("assistant_transcribe_model", {m}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
