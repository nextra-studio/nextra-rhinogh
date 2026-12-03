using System;
using Eto.Drawing;
using Eto.Forms;

namespace Nextra.Host
{
    /// a system notification when the assistant finishes or asks you something while you are in another program (user
    /// 2026-12-03, STATUS bug list: "once finish user knows or if ask back then user knows"; on / off in Settings).
    /// One implementation for Windows and Mac: Eto's Notification (Windows: the tray balloon / toast of a Nexiy tray icon
    /// shown for the moment; Mac: the Notification Centre). Nothing is shown while Rhino is the program in front.
    static class Notifier
    {
        static TrayIndicator _tray;
        static UITimer _hide;

        public static bool Show(string title, string text)
        {
            if (PlatformQuirks.AppInFront()) return false;
            try
            {
                if (_tray == null)
                {
                    using var ms = new System.IO.MemoryStream(NexiyArt.Png(32, new NexiyLook { Sparks = true }));
                    _tray = new TrayIndicator { Image = new Bitmap(ms), Title = "Nexiy" };
                    _tray.Activated += (s, e) => Bring();
                }
                _tray.Show();
                var n = new Notification { Title = Clip(title, 60), Message = Clip(text, 200), ContentImage = _tray.Image };
                n.Show(_tray);
                // the tray icon is only the notification's carrier: it goes again after a while
                _hide?.Stop();
                _hide = new UITimer { Interval = 15 };
                _hide.Elapsed += (s, e) => { _hide.Stop(); try { _tray?.Hide(); } catch { } };
                _hide.Start();
                return true;
            }
            catch (Exception e) { Rhino.RhinoApp.WriteLine($"Nextra: notification not shown ({e.Message})"); return false; }
        }

        static void Bring()
        {
            try { Rhino.RhinoApp.InvokeOnUiThread(new Action(() => AssistantPanel.Front())); } catch { }
        }

        static string Clip(string s, int n) { s = (s ?? "").Replace('\n', ' ').Trim(); return s.Length <= n ? s : s.Substring(0, n - 1) + "…"; }
    }
}
