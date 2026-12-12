using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

public partial class Taskbar {
    public static List<string> Test() {
        var r = new List<string>();
        Action<bool, string> check = (good, text) => r.Add((good ? "ok " : "ERROR ") + text);
        Func<string, int, int> width = (shape, h) => shape == "extended" ? h * 164 / 10 : shape == "collected" ? h * 145 / 10 : h + h / 3;
        Func<int, int, int, Rectangle> button = (left, right, top) => Rectangle.FromLTRB(left, top, right, top + 60);
        var normal = new[] { "extended", "collected" };

        var gaps = Gaps(0, 1000, new[] { button(100, 200, 0), button(150, 260, 0), button(600, 700, 0) }, 5);
        check(gaps.Count == 3 && gaps[0] == new Point(5, 95) && gaps[1] == new Point(265, 595) && gaps[2] == new Point(705, 995),
              "free stretches: overlapping buttons are merged, margins kept: " + string.Join(" ", gaps.Select(g => g.X + "-" + g.Y)));
        gaps = Gaps(0, 1000, new[] { button(0, 900, 0), button(300, 400, 0) }, 5);
        check(gaps.Count == 2 && gaps[0] == new Point(5, 295), "a rectangle as wide as the taskbar is not a button: " + string.Join(" ", gaps.Select(g => g.X + "-" + g.Y)));
        check(Gaps(0, 1000, new Rectangle[0], 5).Single() == new Point(5, 995), "empty taskbar: one stretch from edge to edge");

        var big = new List<Rectangle> { button(9, 237, 2088), button(1322, 1390, 2088), button(1393, 1723, 2088), button(1726, 1792, 2088),
                                        button(1792, 2518, 2088), button(3525, 3840, 2088) };
        gaps = Gaps(0, 3840, big, 7);
        var c = Fit(gaps, normal, 48, 36, gaps.Count - 1, width);
        check(c != null && c.Shape == "extended" && c.Height == 48 && c.Gap == gaps.Count - 1, "3840x2160 at 150%: extended, full height, next to the tray");

        var hd = new List<Rectangle> { button(6, 198, 0), button(560, 617, 0), button(620, 895, 0), button(898, 953, 0), button(953, 1393, 0), button(1600, 1920, 0) };
        gaps = Gaps(0, 1920, hd, 6);
        c = Fit(gaps, normal, 40, 30, gaps.Count - 1, width);
        check(c == null, "1920x1080 at 125% with eight apps: no room, the bar floats above the taskbar"
              + (c == null ? "" : " (it chose " + c.Shape + " " + c.Height + ")"));
        c = Fit(gaps, new[] { "compact" }, 40, 30, gaps.Count - 1, width);
        check(c != null && c.Shape == "compact" && c.Height == 40, "same screen, compact chosen in the settings: it stays in the taskbar");

        hd = new List<Rectangle> { button(6, 198, 0), button(810, 867, 0), button(870, 1145, 0), button(1148, 1203, 0), button(1203, 1368, 0), button(1600, 1920, 0) };
        gaps = Gaps(0, 1920, hd, 6);
        c = Fit(gaps, normal, 40, 30, gaps.Count - 1, width);
        check(c != null && c.Shape == "extended" && c.Height < 40 && c.Height >= 30 && c.Width <= gaps[c.Gap].Y - gaps[c.Gap].X
              && width("extended", c.Height + 1) > gaps[c.Gap].Y - gaps[c.Gap].X,
              "1920x1080 at 125% with three apps: " + (c == null ? "nothing" : c.Shape + " height " + c.Height + " of 40, the tallest that fits"));

        hd = new List<Rectangle> { button(0, 48, 0), button(48, 448, 0), button(1650, 1920, 0) };
        gaps = Gaps(0, 1920, hd, 4);
        c = Fit(gaps, normal, 32, 24, gaps.Count - 1, width);
        check(c != null && c.Shape == "extended" && c.Height == 32 && gaps[c.Gap].Y == 1646, "1920x1080 at 100%, taskbar on the left: extended next to the tray");

        hd = new List<Rectangle> { button(0, 48, 0), button(48, 600, 0), button(1000, 1366, 0) };
        gaps = Gaps(0, 1366, hd, 4);
        c = Fit(gaps, normal, 32, 24, gaps.Count - 1, width);
        check(c != null && c.Shape == "collected", "1366x768 with many apps: the collected look" + (c == null ? ", found nothing" : ", height " + c.Height));

        gaps = new List<Point> { new Point(0, 900), new Point(1000, 1900) };
        check(Fit(gaps, normal, 40, 30, 0, width).Gap == 0 && Fit(gaps, normal, 40, 30, 1, width).Gap == 1, "same room on both sides: the usual side is kept");
        return r;
    }
}
