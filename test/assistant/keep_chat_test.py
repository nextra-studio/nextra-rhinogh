"""The panel keeps its conversation when it is closed (user 2026-11-28): live Rhino, the real page, Quick + Auto.
  1 open the panel, ask "make a 100 x 100 x 100 box"
  2 close the panel (it hides), reopen it: the messages are still there
  3 ask "make another same size box next to it": the session memory survived (two boxes, side by side)
  4 press + : the chat is cleared
The connection settings are put back afterwards. usage: python test/assistant/keep_chat_test.py"""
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


def cs(code):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:500])
    return t.split("stdout:\n", 1)[1].splitlines()[0].strip()


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


def ask(text, wait=90):
    js = json.dumps(text).replace('"', '\\"')
    cs('Console.WriteLine(Js("var q=document.getElementById(\'q\'); q.value=' + js + '; document.getElementById(\'ask\').requestSubmit(); return \'sent\';"));')
    t0 = time.time()
    while time.time() - t0 < wait:
        time.sleep(2)
        if cs('Console.WriteLine(Js("return document.querySelector(\'.msg.wait\') ? \'wait\' : \'done\';"));') == "done":
            return
    raise RuntimeError("no answer in time")


def log_text():
    return cs('Console.WriteLine(Js("return document.getElementById(\'log\').innerText.replace(/\\\\s+/g,\' \').slice(-600);"));')


def boxes():
    e = nx.call("ops", {"action": "elements"}, log=False)[0]["text"]
    els = json.loads(e[e.index("{"):])["elements"]
    return [x for x in els if x.get("size") == [100, 100, 100]]


saved = cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), prefs = Get("assistant_prefs") }));')
saved = json.loads(saved)
nx.call("run", {"code": "import Rhino\nRhino.RhinoDoc.ActiveDoc.Objects.Clear()\nprint('clear')", "quiet": True}, log=False)
try:
    cs('Set("assistant_mode", "api"); Set("assistant_prefs", "{\\"mode\\":\\"quick\\",\\"apply\\":\\"auto\\"}"); if (Inst() != null) { var f = (Eto.Forms.Form)Inst(); f.Close(); } P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    ask("make a 100 x 100 x 100 box")
    first = log_text()
    check("1 the box request answered", "100" in first, first[-120:])
    cs('P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("closed");'); time.sleep(1.2)
    hidden = cs('Console.WriteLine($"{Inst() != null} {((Eto.Forms.Form)Inst())?.Visible} {P.GetProperty("IsOpen", BF).GetValue(null)}");')
    check("2a closing hides the panel (page kept, not open)", hidden == "True False False", hidden)
    cs('P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("reopened");'); time.sleep(1.5)
    again = log_text()
    check("2b reopened: the conversation is still there", "make a 100 x 100 x 100 box" in again, again[-160:])
    ask("make another same size box next to it")
    b = boxes()
    mins = sorted(x["min"][0] for x in b)
    check("3 the memory survived: two boxes side by side", len(b) == 2 and abs(mins[1] - mins[0] - 100) < 1e-6, f"{len(b)} boxes, x {mins}")
    cs('Console.WriteLine(Js("var e=document.getElementById(\'new\'); e.dispatchEvent(new PointerEvent(\'pointerdown\',{button:0,bubbles:true})); return \'ok\';"));'); time.sleep(1)
    after = log_text()
    check("4 + starts over: the chat is cleared", "make a 100 x 100 x 100 box" not in after, after[-120:])
finally:
    m, p = json.dumps(saved.get("mode") or "api"), json.dumps(saved.get("prefs") or "")
    # close the page first (it saves its settings while it lives), then put back what was there
    cs(f'if (Inst() != null) {{ var f = (Eto.Forms.Form)Inst(); f.Close(); }} Set("assistant_mode", {m}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
