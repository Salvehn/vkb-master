using System;

namespace Rudder
{
    internal static class AxisMotionTests
    {
        static void Check(bool valid, string message)
        {
            if (!valid) throw new Exception("AxisMotion: " + message);
        }
        static AxisSample Sample(string id, int value, int min = 0, int max = 1000)
        {
            return new AxisSample(id, id, min, max, value);
        }
        public static void Verify()
        {
            var m = new AxisMotion();
            Check(m.Candidate == "" && !m.Ambiguous && m.Progress == 0, "initial");
            m.Observe(new[] { Sample("X", 500) });
            m.Observe(new[] { Sample("X", 325) });
            Check(m.Candidate == "" && Math.Abs(m.Progress - .5) < 1e-10, "half threshold");
            m.Observe(new[] { Sample("X", 674) });
            Check(m.Candidate == "" && m.Progress < 1, "just below threshold");
            m.Observe(new[] { Sample("X", 675) });
            Check(m.Candidate == "X" && m.Progress == 1, "exact threshold across center");
            m.Observe(new[] { Sample("X", 500) });
            Check(m.Candidate == "X", "return to center");
            m.Observe(new AxisSample[0]);
            Check(m.Candidate == "" && m.Progress == 0, "disconnect");

            for (int i = 0; i <= 20; ++i)
            {
                var stick = Sample("X", i % 2 == 0 ? 610 : -610, -32768, 32767);
                var pedal = Sample("Ry", 90 - i * 9, -100, 100);
                m.Observe(i % 2 == 0 ? new[] { stick, pedal } : new[] { pedal, stick });
            }
            Check(m.Candidate == "Ry" && m.Progress == 1 && !m.Ambiguous, "signed ranges, reordering and jitter");
            m.Observe(new[] { Sample("Ry", 450) });
            Check(m.Progress == 0 && m.Candidate == "", "descriptor changed");

            foreach (int direction in new[] { -1, 1 })
            {
                m = new AxisMotion();
                for (int i = 0; i <= 10; ++i)
                    m.Observe(new[] { Sample("Rx", i * 100), Sample("Z", 500 + direction * i * 20) });
                Check(m.Candidate == "" && m.Ambiguous && m.Progress == 1, "correlated secondary axis");
            }
            m = new AxisMotion();
            m.Observe(new[] { Sample("X", 0), Sample("Y", 500) });
            m.Observe(new[] { Sample("X", 900), Sample("Y", 500) });
            Check(m.Candidate == "X", "single winner");
            m.Observe(new[] { Sample("X", 900), Sample("Y", 0) });
            Check(m.Candidate == "" && m.Ambiguous, "two qualifying axes revoke previous suggestion");
            m.Observe(null);
            m.Observe(new[] { null, Sample("A", 0, 0, 0), Sample("B", -5), Sample("Z", Int32.MinValue, Int32.MinValue, Int32.MaxValue) });
            m.Observe(new[] { Sample("Z", Int32.MaxValue, Int32.MinValue, Int32.MaxValue) });
            Check(!m.Ambiguous && m.Progress == 1 && m.Candidate == "Z", "overflow and invalid samples");
            Console.WriteLine("PASS axis motion, threshold, signed spans, noise, correlated and ambiguous axes");
        }
    }
}
