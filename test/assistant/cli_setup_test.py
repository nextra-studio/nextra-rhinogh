"""Settings > Connection > CLI (backlog item 17): the install / sign-in steps for each CLI are there, and Test sends a one-word
request through the picked CLI and says that it works or what to do. Sends ONE short request with your CLI's sign-in.
Settings are put back afterwards. usage: python test/assistant/cli_setup_test.py [claude|codex|gemini]"""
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
CLI = sys.argv[1] if len(sys.argv) > 1 else "codex"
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


press = "function press(el){ el.dispatchEvent(new PointerEvent('pointerdown',{button:0,bubbles:true})); el.dispatchEvent(new PointerEvent('pointerup',{button:0,bubbles:true})); el.click(); }"
saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), cli = Get("assistant_cli") }));'))
try:
    cs(f'Set("assistant_mode", "cli"); Set("assistant_cli", "{CLI}"); if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)
    js(press + " press(document.getElementById('gear')); return 'ok';")
    time.sleep(1)
    js(press + " var t=document.querySelector('[data-tab=connection]'); if(t) t.click(); return String(!!t);")
    time.sleep(1.5)
    steps = js("var d=document.querySelector('details.clisetup'); return d ? [...d.querySelectorAll('.clistep')].map(function(x){ return x.querySelector('b').textContent + ': ' + [...x.querySelectorAll('code')].map(function(c){return c.textContent;}).join(' / '); }).join(' | ') : 'none';")
    print(f"  setup steps: {steps}")
    check("install and sign-in steps for the three CLIs", steps.count("npm install -g") == 3 and "codex login" in steps, steps[:200])
    tb = js("var b=[...document.querySelectorAll('.mictest button')].find(function(x){ return x.textContent.indexOf('Test ') === 0; }); return b ? b.textContent : 'none';")
    check("a Test button for the picked CLI", tb.startswith("Test "), tb)
    js("var b=[...document.querySelectorAll('.mictest button')].find(function(x){ return x.textContent.indexOf('Test ') === 0; }); b.click(); return 'ok';")
    t0 = time.time(); res = ""
    while time.time() - t0 < 100:
        time.sleep(1)
        res = js("var b=[...document.querySelectorAll('.mictest button')].find(function(x){ return x.textContent.indexOf('Test ') === 0; }); return b.parentElement.querySelector('small').textContent;")
        if not res.startswith("Asking") and not res.startswith("Sends"): break
    print(f"  after {time.time() - t0:.1f} s: {res}")
    check("Test says it works, or what to do", " works: " in res or "is not signed in" in res or "not installed" in res or "limit" in res, res[:300])
finally:
    mode, cli = (json.dumps(saved.get(k) or d) for k, d in (("mode", "api"), ("cli", "")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_mode", {mode}); Set("assistant_cli", {cli}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
