"""Nexiy keeps moving while Rhino is busy (backlog B7), live Rhino: a Python script holds Rhino's UI thread for 5 s; Nexiy's own
timer must keep ticking (longest gap between ticks well under a second; before B7 it was 5.16 s). Also: Nexiy's window is on
screen with its bounds known to the panel, and it is on a thread of its own (Windows).
usage: python test/assistant/nexiy_busy_test.py"""
import os, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import nx  # noqa: E402

H = r'''var asm = System.AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Nextra.Host");
var BF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var SD = asm.GetType("Nextra.Host.StatusDot"); var PQ = asm.GetType("Nextra.Host.PlatformQuirks");
'''
fails = []


def cs(code, timeout=60):
    t = nx.call("run", {"lang": "cs", "code": H + code, "quiet": True}, timeout=timeout, log=False)[0].get("text", "")
    if "stdout:\n" not in t:
        raise RuntimeError(t[:600])
    return t.split("stdout:\n", 1)[1].strip().splitlines()[0]


def check(name, cond, detail=""):
    print(("PASS " if cond else "FAIL ") + name + (f"  ({detail})" if detail else ""))
    if not cond: fails.append(name)


# Nexiy's window and thread
info = cs('''var inst = SD.GetField("_instance", BF).GetValue(null);
var b = SD.GetProperty("ScreenBounds", BF).GetValue(null);
var th = PQ.GetField("_nexiyThread", BF)?.GetValue(null) as System.Threading.Thread;
Console.WriteLine($"{(inst != null ? "nexiy" : "none")}|{b}|{(th != null ? th.Name + ":" + th.IsAlive : "main")}|{System.Threading.Thread.CurrentThread.ManagedThreadId}");''')
inst, bounds, thread, _ = info.split("|")
check("0 Nexiy is there and the panel knows where", inst == "nexiy" and bounds not in ("", "None"), bounds)
check("0b Nexiy runs on its own thread (Windows)", thread.startswith("Nexiy:True"), thread)
# count its ticks (the handler is added on Nexiy's own thread)
cs('''var ticks = new System.Collections.Concurrent.ConcurrentQueue<long>();
System.AppDomain.CurrentDomain.SetData("nx_busy_ticks", ticks);
Action add = () => { var inst = SD.GetField("_instance", BF).GetValue(null); var tm = (Eto.Forms.UITimer)SD.GetField("_timer", BF).GetValue(inst); tm.Elapsed += (s, e) => ticks.Enqueue(System.Diagnostics.Stopwatch.GetTimestamp()); };
PQ.GetMethod("OnNexiy", BF).Invoke(null, new object[]{ add });
Console.WriteLine("counting");''')
time.sleep(2)
nx.call("run", {"code": "import time\ntime.sleep(5)\nprint('slept')", "quiet": True}, timeout=60, log=False)
time.sleep(1.5)
res = cs('''var tq = (System.Collections.Concurrent.ConcurrentQueue<long>)System.AppDomain.CurrentDomain.GetData("nx_busy_ticks");
var a = tq.ToArray(); double f = System.Diagnostics.Stopwatch.Frequency; double maxGap = 0;
for (int i = 1; i < a.Length; i++) maxGap = Math.Max(maxGap, (a[i] - a[i-1]) / f);
Console.WriteLine($"{a.Length}|{maxGap:F2}");''')
n, gap = res.split("|")
check("1 Nexiy keeps ticking while a script holds Rhino for 5 s", float(gap) < 1.0 and int(n) >= 20, f"{n} ticks, longest gap {gap} s (before B7: 5.16 s)")
print("ALL PASS" if not fails else f"{len(fails)} FAIL: {fails}")
