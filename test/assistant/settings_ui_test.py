"""The settings page (backlog U7, user 2026-11-28: "not sure what's used, CLI or API, where they are now, how to go back to the
chat"), live Rhino with the real page:
  1 the gear opens settings as its own page: the header says Settings, "← Chat" is there, the chat and the text box are gone
  2 the "In use now" card names the connection and who decides / chats / transcribes, with the model
  3 every tab can be opened and shows it is the one open; a card row's "change" opens the tab where it is set
  4 the Connection tab's CLI view (API keys in use) only shows: a "Use CLI" button, and the connection stays API keys
  5 "← Chat" and Esc both go back to the chat (the text box is there again)
  6 with nothing usable (desktop-app mode) the page is the setup view: no way back to a chat that cannot work
Settings are put back afterwards. usage: python test/assistant/settings_ui_test.py"""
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


def shown(sel):
    return js(f"var e=document.querySelector('{sel}'); return e && getComputedStyle(e).display !== 'none' && !e.hidden ? 'yes' : 'no';") == "yes"


def press(sel):
    js(f"document.querySelector('{sel}').dispatchEvent(new PointerEvent('pointerdown',{{button:0,bubbles:true}})); return 'ok';")
    time.sleep(0.6)


def reopen():
    cs('if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("open");')
    time.sleep(4)


saved = json.loads(cs('Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { mode = Get("assistant_mode"), t = Get("assistant_transcribe"), prefs = Get("assistant_prefs") }));'))
try:
    cs('Set("assistant_mode", "api"); Set("assistant_transcribe", "openai"); Console.WriteLine("set");')
    reopen()
    check("0 the chat is shown at first", shown("#ask") and not shown("#back"))
    # 1
    press("#gear")
    title = js("return document.getElementById('htitle').textContent;")
    check("1 settings is its own page: title, back button, no chat", title == "Settings" and shown("#back") and not shown("#ask") and not shown("#log") and not shown(".modes"), f"title '{title}'")
    # 2
    card = js("var c=document.getElementById('inuse'); return c ? c.innerText.replace(/\\s+/g,' ') : '';")
    check("2 the In use now card: connection and who does what with the model", all(w.lower() in card.lower() for w in ("In use now", "Connection", "API keys", "Quick decides", "LLM chats", "Speech", "OpenAI", "gpt-")), card)
    # 3
    seen = []
    for tab in ("models", "connection", "voice", "nexiy", "skills"):
        js(f"document.querySelector('.stabs [data-tab={tab}]').click(); return 'ok';"); time.sleep(0.4)
        sel = js("var b=document.querySelector('.stabs [aria-selected=true]'); return (b?b.dataset.tab:'') + '/' + document.getElementById('tabbody').dataset.tab;")
        seen.append(sel)
    check("3 every tab opens and shows it is open", seen == [f"{t}/{t}" for t in ("models", "connection", "voice", "nexiy", "skills")], seen)
    js("document.querySelector('.stabs [data-tab=models]').click(); return 'ok';"); time.sleep(0.4)
    js("var k=[...document.querySelectorAll('#inuse .k')].find(function(x){return x.textContent==='Speech';}); k.nextElementSibling.nextElementSibling.click(); return 'ok';"); time.sleep(0.5)
    check("3b a card row's change opens the tab where it is set", js("return document.getElementById('tabbody').dataset.tab;") == "voice")
    # 4
    js("document.querySelector('.stabs [data-tab=connection]').click(); return 'ok';"); time.sleep(0.4)
    js("document.querySelector('.subtabs [data-view=cli]').click(); return 'ok';"); time.sleep(0.6)
    use = js("var u=document.getElementById('useconn'); return u ? u.textContent : '';")
    mode = cs('Console.WriteLine(Get("assistant_mode"));')
    check("4 the CLI view only shows: a Use CLI button, the connection stays API keys", use == "Use CLI" and mode == "api", f"button '{use}', mode {mode}")
    # 5
    press("#back")
    check("5a ← Chat goes back to the chat", shown("#ask") and not shown("#back") and js("return document.getElementById('htitle').textContent;") == "Nextra assistant")
    press("#gear")
    js("document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',bubbles:true})); return 'ok';"); time.sleep(0.5)
    check("5b Esc goes back to the chat", shown("#ask") and not shown("#back"))
    # 6
    cs('Set("assistant_mode", "desktop"); Console.WriteLine("desktop");')
    reopen()
    check("6 nothing usable: the setup view, no way back to a chat", js("return document.getElementById('app').classList.contains('in-settings') ? 'yes' : 'no';") == "yes" and not shown("#back") and not shown("#ask"),
          js("return document.getElementById('htitle').textContent;"))
finally:
    m, t, p = (json.dumps(saved.get(k) or d) for k, d in (("mode", "api"), ("t", "off"), ("prefs", "")))
    cs(f'if (Inst() != null) ((Eto.Forms.Form)Inst()).Close(); Set("assistant_mode", {m}); Set("assistant_transcribe", {t}); Set("assistant_prefs", {p}); Console.WriteLine("restored");')
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
