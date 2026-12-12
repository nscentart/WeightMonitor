using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

public partial class Taskbar {
    static readonly object gate = new object();
    static readonly AutoResetEvent wake = new AutoResetEvent(false);
    static Thread worker;
    static IntPtr watched = IntPtr.Zero;
    static List<Rectangle> blocks;
    static DateTime readAt = DateTime.MinValue;
    static bool failureLogged;
    static readonly int myPid = System.Diagnostics.Process.GetCurrentProcess().Id;

    public static List<Rectangle> Buttons(IntPtr bar) {
        lock (gate) {
            if (watched != bar) { watched = bar; blocks = null; wake.Set(); }
            if (worker == null) {
                worker = new Thread(Loop) { IsBackground = true, Name = "taskbar", Priority = ThreadPriority.BelowNormal };
                worker.SetApartmentState(ApartmentState.MTA);
                worker.Start();
            }
            return blocks != null && (DateTime.UtcNow - readAt).TotalSeconds < 10 ? blocks : null;
        }
    }

    public static void Again() { wake.Set(); }

    static void Loop() {
        while (true) {
            IntPtr bar; lock (gate) bar = watched;
            List<Rectangle> found = null;
            try { if (bar != IntPtr.Zero) found = Read(bar); }
            catch (Exception e) {
                if (!failureLogged) { failureLogged = true; Program.Log("taskbar buttons not readable: " + e.GetType().Name + " " + e.Message); }
            }
            lock (gate) { if (watched == bar) { blocks = found; if (found != null) readAt = DateTime.UtcNow; } }
            wake.WaitOne(2000);
        }
    }

    static List<Rectangle> Read(IntPtr bar) {
        var request = new CacheRequest();
        request.Add(AutomationElement.BoundingRectangleProperty);
        request.Add(AutomationElement.ProcessIdProperty);
        request.AutomationElementMode = AutomationElementMode.None;
        var buttons = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
        var list = new List<Rectangle>();
        var root = AutomationElement.FromHandle(bar);
        using (request.Activate()) {
            foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, buttons)) {
                if ((int)e.Cached.ProcessId == myPid) continue;
                var r = e.Cached.BoundingRectangle;
                if (r.IsEmpty || double.IsInfinity(r.Width) || r.Width <= 0 || r.Height <= 0) continue;
                list.Add(new Rectangle((int)r.Left, (int)r.Top, (int)Math.Ceiling(r.Width), (int)Math.Ceiling(r.Height)));
            }
        }
        return list.Count == 0 ? null : list;
    }

    public static List<Point> Gaps(int left, int right, IEnumerable<Rectangle> taken, int margin) {
        var spans = taken.Where(r => r.Right > left && r.Left < right && r.Width < (right - left) * 3 / 5)
                         .Select(r => new Point(Math.Max(left, r.Left), Math.Min(right, r.Right))).OrderBy(p => p.X).ToList();
        var gaps = new List<Point>();
        int from = left + margin;
        foreach (var s in spans) {
            if (s.X - margin - from > 0) gaps.Add(new Point(from, s.X - margin));
            from = Math.Max(from, s.Y + margin);
        }
        if (right - margin - from > 0) gaps.Add(new Point(from, right - margin));
        return gaps;
    }

    public class Choice { public string Shape; public int Height, Width, Gap; }

    public static Choice Fit(List<Point> gaps, string[] shapes, int full, int lowest, int preferred, Func<string, int, int> width) {
        foreach (var shape in shapes) {
            Choice best = null;
            for (int i = 0; i < gaps.Count; i++) {
                int room = gaps[i].Y - gaps[i].X;
                int h = Tallest(shape, room, full, lowest, width);
                if (h == 0) continue;
                bool better = best == null || h > best.Height || (h == best.Height && best.Gap != preferred);
                if (better) best = new Choice { Shape = shape, Height = h, Width = width(shape, h), Gap = i };
            }
            if (best != null) return best;
        }
        return null;
    }

    static int Tallest(string shape, int room, int full, int lowest, Func<string, int, int> width) {
        if (width(shape, full) <= room) return full;
        if (lowest >= full || width(shape, lowest) > room) return 0;
        int fits = lowest, fails = full;
        while (fails - fits > 1) { int mid = (fits + fails) / 2; if (width(shape, mid) <= room) fits = mid; else fails = mid; }
        return fits;
    }
}
