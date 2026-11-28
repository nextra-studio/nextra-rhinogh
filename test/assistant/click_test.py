"""Nexiy click test on a live Rhino (Windows): REAL mouse clicks (SendInput) on Nexiy while another program is in front.
One click must always end with the panel in sight:
  A  panel closed, another program in front       -> one click opens it
  B  panel open, another program in front          -> one click brings it to the front (does not close it)
  C  panel open, Rhino in front                    -> one click closes it
  D  a click that wobbles 3 px                     -> still a click (not a drag)
Nexiy is set to Calm during the test (no roaming) and put back afterwards.
usage: python test/assistant/click_test.py          real clicks (needs Nexiy's corner uncovered; SKIP otherwise)
       python test/assistant/click_test.py --post   clicks posted to Nexiy's window instead (diagnostic only: WPF handles posted
                                                    mouse messages only while Rhino is the active program, so this mode cannot
                                                    test A / B; use real clicks with Nexiy's corner uncovered)"""
import ctypes, json, os, subprocess, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

HEAD = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var T = asm.GetType("Nextra.Host.StatusDot");
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
var inst = T.GetField("_instance", BF).GetValue(null);
var win = (Eto.Forms.Window)inst;
object F(string n) => T.GetField(n, BF).GetValue(inst);
// Nexiy runs on its own thread (B7): its window is read through ScreenBounds (kept for other threads) or on its thread
Eto.Drawing.Rectangle NB() => (Eto.Drawing.Rectangle)(T.GetProperty("ScreenBounds", BF).GetValue(null) ?? new Eto.Drawing.Rectangle());
long NexiyHandle() { long h = 0; var done = new System.Threading.ManualResetEventSlim(); Action a = () => { h = win.NativeHandle.ToInt64(); done.Set(); }; asm.GetType("Nextra.Host.PlatformQuirks").GetMethod("OnNexiy", BF).Invoke(null, new object[]{ a }); done.Wait(2000); return h; }
'''


class N:
    @staticmethod
    def cs(code):
        res = nx.call("run", {"lang": "cs", "code": HEAD + code, "label": "click test", "quiet": True}, log=False)[0]
        if not res.get("ok"):
            raise RuntimeError(res.get("text", "")[:400])
        body = res.get("text", "").split("stdout:\n", 1)[-1]
        return "\n".join(l for l in body.splitlines() if not l.startswith(("rhino", "gh"))).strip()

u32 = ctypes.windll.user32
try: ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception: pass

PANEL = r'''var P = asm.GetType("Nextra.Host.AssistantPanel");
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { open = (bool)P.GetProperty("IsOpen").GetValue(null), shown = (bool)P.GetProperty("Shown").GetValue(null),
  x = NB().X, y = NB().Y, w = NB().Width, h = NB().Height, level = (int)F("_level"),
  scale = (double)Rhino.UI.RhinoEtoApp.MainWindow.Screen.LogicalPixelSize }));'''


def panel():
    return json.loads(N.cs(PANEL).strip().splitlines()[-1])


POST = "--post" in sys.argv
HWND = None


def post_click(wobble=0):
    """WM_LBUTTONDOWN / (MOUSEMOVE) / WM_LBUTTONUP straight into Nexiy's window, at its centre (client pixels)"""
    r = ctypes.wintypes.RECT(); u32.GetClientRect(HWND, ctypes.byref(r))
    x, y = (r.right - r.left) // 2, int((r.bottom - r.top) * 0.6)
    lp = lambda a, b: (b << 16) | (a & 0xFFFF)
    # a real mouse always moves onto the window first; WPF drops a button press that comes without one
    u32.PostMessageW(HWND, 0x0200, 0, lp(x - 1, y)); time.sleep(0.05); u32.PostMessageW(HWND, 0x0200, 0, lp(x, y)); time.sleep(0.05)
    u32.PostMessageW(HWND, 0x0201, 1, lp(x, y)); time.sleep(0.05)
    if wobble: u32.PostMessageW(HWND, 0x0200, 1, lp(x + wobble, y + wobble)); time.sleep(0.05)
    u32.PostMessageW(HWND, 0x0202, 0, lp(x + wobble, y + wobble))


def click(x, y, wobble=0):
    if POST: return post_click(wobble)
    u32.SetCursorPos(x, y); time.sleep(0.05)
    u32.mouse_event(0x0002, 0, 0, 0, 0)          # left down
    if wobble: time.sleep(0.03); u32.SetCursorPos(x + wobble, y + wobble); time.sleep(0.03)
    u32.mouse_event(0x0004, 0, 0, 0, 0)          # left up


import ctypes.wintypes as wt
RHINO_PID = None


def rhino_pid():
    out = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Rhino.exe", "/FO", "CSV", "/NH"], capture_output=True, text=True).stdout
    return int(out.split('","')[1]) if "Rhino.exe" in out else None


def pid_of(hwnd):
    pid = wt.DWORD(); u32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid)); return pid.value


def rhino_front():
    """Rhino's main window to the front first, so the other program opens above Rhino but not over its corner"""
    found = []
    @ctypes.WINFUNCTYPE(ctypes.c_bool, wt.HWND, wt.LPARAM)
    def each(h, _):
        if pid_of(h) == RHINO_PID and u32.IsWindowVisible(h) and u32.GetWindowTextLengthW(h) > 0 and not u32.GetWindow(h, 4):
            found.append(h)
        return True
    u32.EnumWindows(each, 0)
    for h in found:
        u32.keybd_event(0x12, 0, 0, 0); u32.SetForegroundWindow(h); u32.keybd_event(0x12, 0, 2, 0)   # Alt lets a foreground change through
        break
    time.sleep(0.8)


def covered(x, y):
    """the window under the point is not Rhino's (another program lies over Nexiy's corner): the click cannot reach Nexiy"""
    h = u32.WindowFromPoint(wt.POINT(x, y))
    if pid_of(h) == RHINO_PID: return None
    buf = ctypes.create_unicode_buffer(128); u32.GetWindowTextW(u32.GetAncestor(h, 2), buf, 128)
    return buf.value or "another window"


def other_in_front():
    # (rhino_front() first was tried and dropped: Windows limits a background script's foreground changes, so it made the
    # test flaky; the covered() check below says when another window lies over Nexiy instead)
    p = subprocess.Popen(["notepad.exe"]); time.sleep(1.5)
    return p


def set_level(n):
    N.cs(f'T.GetMethod("SetLevel", BF).Invoke(null, new object[] {{ {n} }}); Console.WriteLine("ok");')


fails = []
def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


RHINO_PID = rhino_pid()
s = panel()
old_level = s["level"]
set_level(0)
time.sleep(1)
s = panel()
sc = s["scale"]
cx, cy = int((s["x"] + s["w"] / 2) * sc), int((s["y"] + s["h"] * 0.6) * sc)
if s["open"]:
    click(cx, cy); time.sleep(1.2)

import ctypes.wintypes
if POST:
    HWND = int(N.cs('Console.WriteLine(NexiyHandle());').strip().splitlines()[-1])
np = other_in_front()
try:
    c0 = None if POST else covered(cx, cy)
    if c0:
        print(f"SKIP: Nexiy's corner is covered by '{c0}' (move that window off Rhino's bottom-right corner and run again)")
        raise SystemExit(2)
    click(cx, cy); time.sleep(1.5)
    a = panel(); check("A closed + other program in front: one click opens", a["open"] and a["shown"], a)
    np2 = other_in_front()
    click(cx, cy); time.sleep(1.5)
    b = panel(); check("B open + other program in front: one click shows it (not closed)", b["open"] and b["shown"], b)
    np2.kill()
    time.sleep(0.8)
    if not POST:
        click(cx, cy); time.sleep(1.5)
        c = panel(); check("C open + Rhino in front: one click closes", not c["open"], c)
    else:
        N.cs('var P = asm.GetType("Nextra.Host.AssistantPanel"); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("closed");'); time.sleep(1)
    click(cx, cy, wobble=3); time.sleep(1.5)
    d = panel(); check("D a click that wobbles 3 px is a click", d["open"], d)
    if d["open"]: N.cs('var P = asm.GetType("Nextra.Host.AssistantPanel"); P.GetMethod("Toggle", BF).Invoke(null, null); Console.WriteLine("closed");'); time.sleep(1.2)
finally:
    np.kill()
    set_level(old_level)
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
