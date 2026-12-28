using System;
using Napalm;

static class Program
{
    static int _bad;

    static void Check(string what, bool ok) { Console.WriteLine((ok ? "ok    " : "WRONG ") + what); if (!ok) _bad++; }

    /// <summary>Average length and width of the strip over many drops, in metres.</summary>
    static (float Length, float Width) Mean(float slope, float knots, float kg)
    {
        var r = new Random(1); float length = 0f, width = 0f;
        for (int k = 0; k < 200; k++)
        {
            float a = 1e9f, b = -1e9f, l = 1e9f, m = -1e9f;
            foreach (Strip.Point p in Strip.Lay(slope, knots, kg, false, r)) { a = Math.Min(a, p.Along); b = Math.Max(b, p.Along); l = Math.Min(l, p.Side); m = Math.Max(m, p.Side); }
            length += (b - a) / 200f; width += (m - l) / 200f;
        }
        return (length, width);
    }

    static int Alight(float t) { int n = 0; for (int i = 0; i < 6; i++) if (Strip.Burning(t, 80f, i, 6)) n++; return n; }

    static int Main()
    {
        var low = Mean(8f, 450f, 340f); var steep = Mean(60f, 400f, 340f); var small = Mean(8f, 450f, 230f); var slow = Mean(8f, 200f, 340f);
        Console.WriteLine($"      low and fast {low.Length:0} x {low.Width:0} m, steep {steep.Length:0} x {steep.Width:0} m, 500 lb {small.Length:0} m, slow {slow.Length:0} m");
        Check("low and fast: about 100 m", low.Length > 90f && low.Length < 120f);
        Check("steep: shorter", steep.Length < low.Length * 0.75f);
        Check("a smaller can burns less ground", small.Length < low.Length);
        Check("slow: shorter", slow.Length < low.Length);

        bool order = true; Strip.Point[] s = Strip.Lay(8f, 450f, 340f, false, new Random(1));
        for (int i = 1; i < s.Length; i++) order &= s[i].Delay > s[i - 1].Delay;
        Check("the fireballs run forward", order && s[0].Delay == 0f);
        Check("all alight for half the time", Alight(40f) == 6);
        Check("dies out little by little", Alight(65f) > 0 && Alight(65f) < 6);
        Check("out at the end", Alight(80f) == 0);
        Console.WriteLine(_bad == 0 ? "All right." : _bad + " wrong."); return _bad;
    }
}
