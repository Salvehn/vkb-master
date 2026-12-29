using System;
using System.Collections.Generic;

namespace Rudder
{
    // One instance per detection attempt. Observations never change the profile.
    internal sealed class AxisMotion
    {
        const double Threshold = .35;
        const double SecondaryTravel = .10;
        readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();
        public string Candidate { get; private set; }
        public bool Ambiguous { get; private set; }
        public double Progress { get; private set; }

        public AxisMotion() { Candidate = ""; }

        sealed class Track
        {
            public readonly string Id;
            public readonly int Min, Max;
            public bool Seen;
            public double Position;
            int low, high;
            public readonly Dictionary<Track, Pair> Pairs = new Dictionary<Track, Pair>();
            public Track(AxisSample s)
            {
                Id = s.Id; Min = s.Minimum; Max = s.Maximum; low = high = s.Value;
            }
            public double Travel { get { return (high - (double)low) / (Max - (double)Min); } }
            public void Add(int raw)
            {
                Seen = true;
                low = Math.Min(low, raw); high = Math.Max(high, raw);
                Position = (raw - (double)Min) / (Max - (double)Min);
            }
        }

        // Online Pearson correlation for paired reports. Mirrored and inverted
        // axes are equally ambiguous. Small movements are ignored as jitter.
        sealed class Pair
        {
            long count;
            double meanX, meanY, xx, yy, xy;
            public void Add(double x, double y)
            {
                double dx = x - meanX, dy = y - meanY;
                ++count;
                meanX += dx / count; meanY += dy / count;
                xx += dx * (x - meanX); yy += dy * (y - meanY); xy += dx * (y - meanY);
            }
            public bool Correlated { get { return xx > 0 && yy > 0 && xy * xy >= .90 * .90 * xx * yy; } }
        }

        public void Observe(AxisSample[] samples)
        {
            Candidate = "";
            Progress = 0;
            Ambiguous = false;
            if (samples == null || samples.Length == 0) { tracks.Clear(); return; }
            foreach (var t in tracks.Values) t.Seen = false;
            foreach (var s in samples)
            {
                if (s == null || String.IsNullOrEmpty(s.Id) || s.Maximum <= s.Minimum ||
                    s.Value < s.Minimum || s.Value > s.Maximum) continue;
                Track t;
                if (tracks.TryGetValue(s.Id, out t) && (t.Min != s.Minimum || t.Max != s.Maximum))
                {
                    // A changed HID range invalidates all comparisons from the old descriptor.
                    tracks.Clear();
                    return;
                }
                if (t == null) tracks.Add(s.Id, t = new Track(s));
                if (!t.Seen) t.Add(s.Value);
            }
            Track best = null;
            foreach (var a in tracks.Values)
            {
                if (!a.Seen) continue;
                if (best == null || best.Travel < a.Travel) best = a;
                foreach (var b in tracks.Values)
                {
                    if (!b.Seen || String.CompareOrdinal(a.Id, b.Id) >= 0) continue;
                    Pair pair;
                    if (!a.Pairs.TryGetValue(b, out pair))
                        a.Pairs[b] = b.Pairs[a] = pair = new Pair();
                    pair.Add(a.Position, b.Position);
                }
            }
            if (best == null) return;
            Progress = Math.Min(1, best.Travel / Threshold);
            if (best.Travel < Threshold) return;
            foreach (var other in tracks.Values)
            {
                if (other == best || other.Travel < SecondaryTravel) continue;
                Pair pair;
                if (other.Travel >= Threshold || (best.Pairs.TryGetValue(other, out pair) && pair.Correlated))
                {
                    Ambiguous = true;
                    return;
                }
            }
            Candidate = best.Id;
        }
    }
}
