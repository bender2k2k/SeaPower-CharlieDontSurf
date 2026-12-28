using System;

namespace Napalm
{
    /// <summary>Shape of the burning strip: no game types, shared with the bench.</summary>
    internal static class Strip
    {
        public struct Point { public float Along, Side, Delay; }

        /// <summary>
        /// Points of the strip in metres ahead of the burst and to the right. The can bursts and its load is thrown on along the flight path:
        /// flat and fast makes it long and narrow, steep makes it short and round. slope: degrees below the horizon; kg: weight of the can.
        /// </summary>
        public static Point[] Lay(float slope, float knots, float kg, bool water, Random rnd)
        {
            float flat = (float)Math.Cos(Math.Min(85f, Math.Max(0f, slope)) * Math.PI / 180.0), size = (float)Math.Pow(kg / 340f, 1.0 / 3.0);
            float length = size * (30f + 75f * flat * Math.Min(1f, knots / 400f)), width = size * (14f + 10f * (1f - flat));
            int n = Math.Max(3, (int)Math.Round(length / 17f)); var p = new Point[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                p[i].Along = -0.06f * length + length * u + 4f * (float)(rnd.NextDouble() - 0.5);
                p[i].Side = width * 0.5f * (float)(2 * rnd.NextDouble() - 1) * (0.35f + 0.65f * u);
                p[i].Delay = 0.55f * (float)Math.Pow(u, 1.4);
            }
            return p;
        }

        /// <summary>Share of the fire still burning: full for two thirds of the time, then it dies out point by point.</summary>
        public static bool Burning(float t, float seconds, int i, int n) => t < seconds * (0.66f + 0.34f * (((i * 5) % n) + 1f) / n);
    }
}
