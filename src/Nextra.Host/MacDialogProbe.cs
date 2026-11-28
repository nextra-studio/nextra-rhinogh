#if NEXTRA_MAC
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Threading;

namespace Nextra.Host
{
    /// The dialog blocking Rhino on a Mac (backlog B6, 2026-11-28): the same three calls as Windows' DialogProbe.cs —
    /// Describe, AutoDismiss, Dismiss — through the Objective-C runtime (P/Invoke to libobjc, so the plug-in references
    /// nothing new at build time). Rhino's own windows only (no Accessibility permission is needed for that).
    /// - Blocking = the app's modal window ([NSApp modalWindow]) and a sheet attached to any visible window.
    /// - The dialog's text = its title, its labels (NSTextField) and its buttons (NSButton), read from the view tree.
    /// - Closing = the button whose key is Esc, else one called Cancel / Close / No / OK; else the modal session is aborted
    ///   or the window closed. Then a re-check, as on Windows. No keystrokes (Esc would also stop a running GH solution).
    /// AppKit is used on the main thread only: a small Objective-C class is registered once and asked to run there with
    /// performSelectorOnMainThread, in the run-loop modes a modal dialog runs in. The caller (the server thread) waits at
    /// most 1.5 s, like the Windows UI Automation helper; a busy Rhino without a dialog then reports nothing.
    /// Written and compiled on Windows; not yet run on a Mac (no Mac here): the first Mac test (L7 / B8) checks it.
    static class DialogProbe
    {
        public static IntPtr MainHandle;    // set at start for Windows; unused here (kept so the shared code compiles)

        sealed class Dialog { public IntPtr Window; public bool Sheet; public string Title = ""; public List<string> Labels = new(); public List<(string title, IntPtr button, string key)> Buttons = new(); }

        public static string Describe()
        {
            try
            {
                var d = OnMain(Scan, out var timedOut);
                if (timedOut || d == null || d.Count == 0) return null;
                return "Modal dialog open: " + string.Join(" ; ", d.Select(Words));
            }
            catch (Exception e) { return "dialog probe failed: " + e.Message; }
        }

        /// Close dialogs whose title or text matches config "auto_dismiss" (default: Karamba's EPPlus compatibility notice).
        public static string AutoDismiss()
        {
            var list = new List<string>();
            try
            {
                var p = System.IO.Path.Combine(Server.AppDir, "config.json");
                var cfg = System.IO.File.Exists(p) ? JsonNode.Parse(System.IO.File.ReadAllText(p)) as JsonObject : null;
                if (cfg?["auto_dismiss"] is JsonArray arr) foreach (var x in arr) list.Add((string)x);
                else list.Add("Karamba3D compatibility problem");
            }
            catch { list.Add("Karamba3D compatibility problem"); }
            try
            {
                var closed = OnMain(() =>
                {
                    var done = new List<string>();
                    foreach (var d in Scan())
                    {
                        var t = Words(d);
                        if (!list.Any(x => t.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                        Close(d); done.Add(d.Title.Length > 0 ? d.Title : t);
                    }
                    return done;
                }, out var timedOut);
                return timedOut || closed == null || closed.Count == 0 ? null : "auto-dismissed: " + string.Join(", ", closed);
            }
            catch { return null; }
        }

        /// Cancel / close every blocking dialog, then check it is really gone; one that stays is reported.
        public static string Dismiss()
        {
            try
            {
                var names = OnMain(() => { var all = Scan(); foreach (var d in all) Close(d); return all.Select(d => d.Title.Length > 0 ? d.Title : Words(d)).ToList(); }, out var timedOut);
                if (timedOut) return "Rhino did not answer in time (busy, not a dialog?) — ask the user to look at Rhino";
                if (names == null || names.Count == 0) return "nothing dismissed";
                var stuck = new List<string>();
                for (int i = 0; i < 10; i++)
                {
                    Thread.Sleep(150);
                    stuck = OnMain(() => Scan().Select(d => d.Title.Length > 0 ? d.Title : Words(d)).ToList(), out _) ?? new List<string>();
                    if (stuck.Count == 0) break;
                }
                return stuck.Count == 0 ? $"closed {names.Count} dialog(s): " + string.Join(", ", names)
                    : $"asked {names.Count} dialog(s) to close; still open: " + string.Join(", ", stuck) + " — ask the user to answer it in Rhino";
            }
            catch (Exception e) { return "dialog probe failed: " + e.Message + " — ask the user to answer the dialog in Rhino"; }
        }

        static string Words(Dialog d)
        {
            var parts = new List<string>();
            if (d.Title.Length > 0) parts.Add($"'{d.Title}'");
            if (d.Labels.Count > 0) parts.Add(string.Join(" ", d.Labels.Take(6)).Replace('\n', ' '));
            if (d.Buttons.Count > 0) parts.Add("buttons: " + string.Join(", ", d.Buttons.Select(b => b.title)));
            if (d.Sheet) parts.Add("(sheet)");
            var s = string.Join(" ", parts);
            return s.Length > 300 ? s.Substring(0, 300) + "…" : s;
        }

        // ---- on the main thread ----------------------------------------------------------------------------------------------
        static List<Dialog> Scan()
        {
            var found = new List<Dialog>();
            var app = ObjC.Send(ObjC.Class("NSApplication"), ObjC.Sel("sharedApplication"));
            if (app == IntPtr.Zero) return found;
            var modal = ObjC.Send(app, ObjC.Sel("modalWindow"));
            if (modal != IntPtr.Zero) found.Add(Read(modal, false));
            var windows = ObjC.Send(app, ObjC.Sel("windows"));
            long n = windows == IntPtr.Zero ? 0 : ObjC.SendLong(windows, ObjC.Sel("count"));
            for (long i = 0; i < n && i < 200; i++)
            {
                var w = ObjC.SendIdx(windows, ObjC.Sel("objectAtIndex:"), i);
                if (w == IntPtr.Zero || !ObjC.SendBool(w, ObjC.Sel("isVisible"))) continue;
                var sheet = ObjC.Send(w, ObjC.Sel("attachedSheet"));
                if (sheet != IntPtr.Zero && sheet != modal && !found.Any(f => f.Window == sheet)) found.Add(Read(sheet, true));
            }
            return found;
        }

        static Dialog Read(IntPtr window, bool sheet)
        {
            var d = new Dialog { Window = window, Sheet = sheet, Title = ObjC.Str(ObjC.Send(window, ObjC.Sel("title"))) };
            Walk(ObjC.Send(window, ObjC.Sel("contentView")), d, 0);
            return d;
        }

        static void Walk(IntPtr view, Dialog d, int depth)
        {
            if (view == IntPtr.Zero || depth > 8 || d.Labels.Count + d.Buttons.Count > 60) return;
            if (ObjC.IsKind(view, "NSButton"))
            {
                var t = ObjC.Str(ObjC.Send(view, ObjC.Sel("title")));
                if (t.Length > 0) d.Buttons.Add((t, view, ObjC.Str(ObjC.Send(view, ObjC.Sel("keyEquivalent")))));
            }
            else if (ObjC.IsKind(view, "NSTextField"))
            {
                var t = ObjC.Str(ObjC.Send(view, ObjC.Sel("stringValue")));
                if (t.Trim().Length > 0) d.Labels.Add(t.Trim());
            }
            var subs = ObjC.Send(view, ObjC.Sel("subviews"));
            long n = subs == IntPtr.Zero ? 0 : ObjC.SendLong(subs, ObjC.Sel("count"));
            for (long i = 0; i < n; i++) Walk(ObjC.SendIdx(subs, ObjC.Sel("objectAtIndex:"), i), d, depth + 1);
        }

        static void Close(Dialog d)
        {
            // the dialog's own way out first: the Esc button (Cancel), then a button named like one
            var esc = d.Buttons.FirstOrDefault(b => b.key == "\u001b");
            var named = d.Buttons.FirstOrDefault(b => new[] { "Cancel", "Close", "No", "OK" }.Contains(b.title, StringComparer.OrdinalIgnoreCase));
            var button = esc.button != IntPtr.Zero ? esc.button : named.button;
            if (button != IntPtr.Zero) { ObjC.Send(button, ObjC.Sel("performClick:"), IntPtr.Zero); return; }
            var app = ObjC.Send(ObjC.Class("NSApplication"), ObjC.Sel("sharedApplication"));
            if (!d.Sheet && ObjC.Send(app, ObjC.Sel("modalWindow")) == d.Window) { ObjC.Send(app, ObjC.Sel("abortModal")); return; }
            ObjC.Send(d.Window, ObjC.Sel("performClose:"), IntPtr.Zero);
        }

        // ---- running on the main thread, with a time limit ----------------------------------------------------------------
        static readonly object Gate = new object();
        static Action _job;
        static readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
        static ObjC.Callback _callback;     // kept alive: the runtime holds a pointer to it
        static IntPtr _runner;

        static T OnMain<T>(Func<T> f, out bool timedOut) where T : class
        {
            lock (Gate)
            {
                T result = null;
                Exception error = null;
                _job = () => { try { result = f(); } catch (Exception e) { error = e; } };
                Done.Reset();
                ObjC.PerformOnMain(Runner(), ObjC.Sel("nxRun:"));
                timedOut = !Done.Wait(1500);
                Interlocked.Exchange(ref _job, null);
                if (error != null) throw error;
                return timedOut ? null : result;
            }
        }

        /// the registered Objective-C class whose nxRun: runs the waiting job (once per session)
        static IntPtr Runner()
        {
            if (_runner != IntPtr.Zero) return _runner;
            var cls = ObjC.Class("NxDialogRunner");
            if (cls == IntPtr.Zero)
            {
                cls = ObjC.objc_allocateClassPair(ObjC.Class("NSObject"), "NxDialogRunner", IntPtr.Zero);
                // the job is taken, not read: a late callback from a call that timed out runs the next call's job once, and
                // that call's own callback then finds nothing to do (a Dismiss never acts twice)
                _callback = (self, cmd, arg) => { try { Interlocked.Exchange(ref _job, null)?.Invoke(); } finally { Done.Set(); } };
                ObjC.class_addMethod(cls, ObjC.Sel("nxRun:"), Marshal.GetFunctionPointerForDelegate(_callback), "v@:@");
                ObjC.objc_registerClassPair(cls);
            }
            _runner = ObjC.Send(ObjC.Send(cls, ObjC.Sel("alloc")), ObjC.Sel("init"));
            return _runner;
        }
    }

    /// the few Objective-C runtime calls the probe needs
    static class ObjC
    {
        const string L = "/usr/lib/libobjc.dylib";
        [DllImport(L)] static extern IntPtr objc_getClass(string name);
        [DllImport(L)] static extern IntPtr sel_registerName(string name);
        [DllImport(L)] public static extern IntPtr objc_allocateClassPair(IntPtr super, string name, IntPtr extra);
        [DllImport(L)] public static extern void objc_registerClassPair(IntPtr cls);
        [DllImport(L)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool class_addMethod(IntPtr cls, IntPtr sel, IntPtr imp, string types);
        [DllImport(L, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s);
        [DllImport(L, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s, IntPtr a);
        [DllImport(L, EntryPoint = "objc_msgSend")] public static extern IntPtr SendIdx(IntPtr r, IntPtr s, long i);
        [DllImport(L, EntryPoint = "objc_msgSend")] public static extern long SendLong(IntPtr r, IntPtr s);
        [DllImport(L, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SendBool(IntPtr r, IntPtr s);
        [DllImport(L, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] static extern bool SendBoolA(IntPtr r, IntPtr s, IntPtr a);
        [DllImport(L, EntryPoint = "objc_msgSend")] static extern IntPtr SendStrUtf8(IntPtr r, IntPtr s, [MarshalAs(UnmanagedType.LPUTF8Str)] string a);
        [DllImport(L, EntryPoint = "objc_msgSend")] static extern IntPtr SendArray(IntPtr r, IntPtr s, IntPtr[] objs, long n);
        [DllImport(L, EntryPoint = "objc_msgSend")] static extern void SendPerform(IntPtr r, IntPtr s, IntPtr sel, IntPtr obj, [MarshalAs(UnmanagedType.I1)] bool wait, IntPtr modes);

        public delegate void Callback(IntPtr self, IntPtr cmd, IntPtr arg);

        static readonly Dictionary<string, IntPtr> Sels = new(), Classes = new();
        public static IntPtr Sel(string n) { lock (Sels) { if (!Sels.TryGetValue(n, out var s)) Sels[n] = s = sel_registerName(n); return s; } }
        public static IntPtr Class(string n) { lock (Classes) { if (!Classes.TryGetValue(n, out var c) || c == IntPtr.Zero) Classes[n] = c = objc_getClass(n); return c; } }

        public static string Str(IntPtr ns) => ns == IntPtr.Zero ? "" : Marshal.PtrToStringUTF8(Send(ns, Sel("UTF8String"))) ?? "";
        static IntPtr NSString(string s) => SendStrUtf8(Class("NSString"), Sel("stringWithUTF8String:"), s);
        public static bool IsKind(IntPtr obj, string cls) => Class(cls) != IntPtr.Zero && SendBoolA(obj, Sel("isKindOfClass:"), Class(cls));

        /// [target performSelectorOnMainThread:sel withObject:nil waitUntilDone:NO modes:@[default, modal panel, event tracking]]
        public static void PerformOnMain(IntPtr target, IntPtr sel)
        {
            var modes = new[] { NSString("kCFRunLoopDefaultMode"), NSString("NSModalPanelRunLoopMode"), NSString("NSEventTrackingRunLoopMode") };
            var arr = SendArray(Class("NSArray"), Sel("arrayWithObjects:count:"), modes, modes.Length);
            SendPerform(target, Sel("performSelectorOnMainThread:withObject:waitUntilDone:modes:"), sel, IntPtr.Zero, false, arr);
        }
    }
}
#endif
