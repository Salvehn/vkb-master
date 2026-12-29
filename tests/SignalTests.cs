using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Rudder
{
    // Headless. All samples are synthetic and Engine is constructed with start=false.
    // No calls to Start/Connect, no use of application settings or real device state.
    public static class SignalTests
    {
        [ThreadStatic] private static int passed;
        public static int Run()
        {
            passed = 0;
            Calibration(false);
            Calibration(true);
            InterruptedHold();
            Ranges();
            Curves();
            Settings();
            Persistence();
            Smoothing();
            Pipeline();
            return passed;
        }

        private static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException("SignalTests: " + description);
            ++passed;
        }
        private static void Near(double actual, double expected, string description)
        {
            Check(Math.Abs(actual - expected) < 1e-9, description + " (expected " + expected + ", got " + actual + ")");
        }
        private static AxisSample Rx(int value) { return new AxisSample("Rx", "Rx", 0, 2047, value); }
        private static AxisSample Ry(int value) { return new AxisSample("Ry", "Ry", 0, 1023, value); }
        private static Limits Reversed()
        {
            return new Limits { Low=0, High=2047, Left=1900, Mid=1000, Right=200, Date="29.12.2026 10:11" };
        }

        private static void Calibration(bool reversed)
        {
            var wizard = new Wizard(Rx(1024));
            int seq = 0, left = reversed ? 1900 : 200, right = reversed ? 200 : 1900;
            Action<int> feed = n => wizard.Feed(Rx(n), ++seq, seq * 80L);
            // 12.5 reports/s at rest. Test median filtering with zero-mean jitter.
            int[] jitter = { 0, -2, 1, 0, 2, -1, 0 };
            for (int i = 0; i < 13; ++i) feed(1000 + jitter[i % 7]);
            Check(wizard.Step == 0 && wizard.Progress > .9, "center requires a full second");
            feed(1000);
            Check(wizard.Step == 1 && wizard.Result.Mid == 1000, "neutral median");
            for (int i = 0; i < 12; ++i) feed(1010);
            Check(wizard.Step == 1 && wizard.Progress == 0 && wizard.Hint.Length > 0, "insufficient left travel");
            for (int i = 0; i < 10; ++i) feed(left + jitter[i % 7]);
            Check(wizard.Step == 2 && wizard.Result.Left == left, "left median");
            for (int i = 0; i < 12; ++i) feed(left);
            Check(wizard.Step == 2 && wizard.Progress == 0 && wizard.Hint.Length > 0, "reject same side twice");
            for (int i = 0; i < 10; ++i) feed(right + jitter[i % 7]);
            Check(wizard.Step == 3 && wizard.Result.Right == right, "right median");
            for (int i = 0; i < 12; ++i) feed(1060);
            Check(wizard.Step == 3 && wizard.Progress == 0, "require return to center");
            for (int i = 0; i < 10; ++i) feed(1002);
            Check(wizard.Step == 4 && wizard.Result.Valid(Rx(1000)) && !String.IsNullOrEmpty(wizard.Result.Date),
                  "complete valid calibration");
            for (int i = 0; i < 20; ++i) feed(1500);
            Check(wizard.Step == 4 && wizard.Result.Mid == 1000, "review is immutable");
            Near(wizard.Result.Normalize(left), -1, "left sign");
            Near(wizard.Result.Normalize(right), 1, "right sign");
        }

        private static void InterruptedHold()
        {
            var w = new Wizard(Rx(0));
            for (int i = 0; i < 15; ++i) w.Feed(Rx(0), i, i * 100);
            Check(w.Step == 0 && w.Progress == 0 && w.Hint.Length > 0, "reject center near limit");
            for (int i = 15; i < 40; ++i) w.Feed(Rx(995 + i % 2 * 20), i, i * 100);
            Check(w.Step == 0 && w.Progress == 0, "reject unstable center");
            for (int i = 40; i < 48; ++i) w.Feed(Rx(1024), i, i * 100);
            Near(w.Progress, .7, "hold in progress");
            for (int i = 48; i < 75; ++i) w.Feed(Rx(1024), 47, i * 100);
            Near(w.Progress, .7, "duplicate reports do not count as samples");
            w.Feed(Rx(1024), 75, 7500);
            Near(w.Progress, 0, "long pause restarts hold");
            for (int i = 76; i < 90; ++i) w.Feed(Ry(512), i, i * 100);
            Check(w.Step == 0 && w.Progress == 0, "ignore another axis");
            for (int i = 90; i < 95; ++i) w.Feed(Rx(1024), i, i * 100);
            w.Feed(Rx(1024), 95, 10);
            Near(w.Progress, 0, "clock rollback restarts hold");
            for (int i = 1; i <= 10; ++i) w.Feed(Rx(1024), 95 + i, 10 + i * 100);
            Check(w.Step == 1 && w.Result.Mid == 1024, "recover after noisy and stale samples");
        }

        private static void Ranges()
        {
            Limits defaults = Limits.Defaults(Rx(0));
            Check(defaults.Valid(Rx(0)) && defaults.Mid == 1024, "11-bit center");
            Near(defaults.Normalize(0), -1, "USB minimum");
            Near(defaults.Normalize(1024), 0, "USB neutral");
            Near(defaults.Normalize(2047), 1, "USB maximum");
            var r = Reversed();
            Near(r.Normalize(1450), -.5, "asymmetric left");
            Near(r.Normalize(600), .5, "asymmetric right");
            Near(r.Normalize(0), 1, "clamp below stop");
            Near(r.Normalize(2047), -1, "clamp above stop");
            Check(!r.Valid(Ry(0)), "different descriptor");
            r.Left = 2048;
            Check(!r.Valid(Rx(0)), "stop out of range");
            r.Left = 1200;
            Check(!r.Valid(Rx(0)), "stop too close");
            r.Left = 100;
            Check(!r.Valid(Rx(0)), "stops on same side");
            r.Right = r.Mid;
            Check(!r.Valid(Rx(0)), "zero span rejected");
            Near(r.Normalize(1200), 0, "zero division guard");
        }

        private static void Curves()
        {
            var p = new Profile { Dead=10, Edge=20, Expo=0 };
            Near(p.Response(-.1), 0, "center dead zone");
            Near(p.Response(.45), .5, "linear rescale");
            Near(p.Response(.8), 1, "edge threshold");
            Near(p.Response(-3), -1, "clamp input");
            p.Expo = 100;
            Near(p.Response(.45), .125, "cubic");
            p.Expo = -75;
            Near(p.Response(.45), .78125, "negative bend");
            var copy = p.Copy();
            copy.Inverted = true;
            Near(copy.Response(.45), -.78125, "inversion");
            Check(!p.Inverted, "profiles copied independently");
            foreach (int bend in new[] { -75, -10, 0, 25, 100 })
            {
                p.Expo = bend;
                bool monotone = true, odd = true;
                double previous = 0;
                for (int i = 0; i <= 2000; ++i)
                {
                    double x = i / 2000.0, y = p.Response(x);
                    monotone &= previous <= y && y <= 1;
                    odd &= Math.Abs(y + p.Response(-x)) < 1e-12;
                    previous = y;
                }
                Check(monotone && odd && previous == 1, "odd bounded monotone response, bend " + bend);
            }
        }

        private static void Settings()
        {
            var c = new Config { Current=99, Axis="", OutAxis="invalid", OutId=17, Cal=null };
            var p = new Profile { Name="Мой профиль", Dead=99, Edge=-1, Expo=120, Smooth=999 };
            c.Profiles.Clear();
            c.Profiles.Add(null);
            c.Profiles.Add(new Profile { Name=" " });
            c.Profiles.Add(new Profile { Name=new string('x', 27) });
            c.Profiles.Add(p);
            c.Profiles.Add(new Profile { Name="МОЙ ПРОФИЛЬ" });
            c.Validate();
            Check(c.Profiles.Count == 1 && c.Selected == p, "bad and duplicate names");
            Check(c.Axis == "Rx" && c.OutAxis == "Rz" && c.OutId == 1 && c.Cal != null, "safe defaults");
            Check(p.Dead == 25 && p.Edge == 0 && p.Expo == 100 && p.Smooth == 150, "upper clamps");
            p.Dead = Double.NaN; p.Edge = Double.PositiveInfinity; p.Expo = -100; p.Smooth = -10;
            p.Validate();
            Check(p.Dead == 0 && p.Edge == 25 && p.Expo == -75 && p.Smooth == 0, "lower and nonfinite clamps");
            c.Cal["Rx"] = null;
            Check(c.GetLimits(Rx(0)).Mid == 1024, "null calibration fallback");
            c.Cal["Rx"] = Limits.Defaults(Ry(0));
            Check(c.GetLimits(Rx(0)).Mid == 1024, "wrong range fallback");
            c.Profiles.Clear();
            bool invalid = false;
            try { c.Validate(); } catch (InvalidDataException) { invalid = true; }
            Check(invalid, "reject empty profiles");
        }

        private static void Persistence()
        {
            // Run from the project root or any folder within work/. Keep scratch
            // data isolated from both %APPDATA% and any user's real profiles.
            var root = new DirectoryInfo(Environment.CurrentDirectory);
            while (root != null && !root.Name.Equals("work", StringComparison.OrdinalIgnoreCase) &&
                   !Directory.Exists(Path.Combine(root.FullName, "work"))) root = root.Parent;
            if (root == null) throw new InvalidOperationException("Run tests from the project or its work directory.");
            string work = root.Name.Equals("work", StringComparison.OrdinalIgnoreCase) ?
                root.FullName : Path.Combine(root.FullName, "work");
            string scratch = Path.Combine(work, "signal-tests-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(scratch, "profiles.json"), backup = path + ".bak", notice;
            try
            {
                var c = Config.Read(path, out notice);
                Check(c.Selected != null && String.IsNullOrEmpty(notice), "first run");
                c.Current = 2;
                c.Selected.Name = "Симулятор 01";
                c.OutId = 16;
                c.OutAxis = "Ry";
                c.Cal["Rx"] = Reversed();
                c.Write(path);
                var saved = Config.Read(path, out notice);
                Check(saved.Current == 2 && saved.Selected.Name == "Симулятор 01" && notice == "", "UTF-8 round trip");
                Check(saved.OutAxis == "Ry" && saved.OutId == 16 && saved.GetLimits(Rx(0)).Left == 1900, "routing and calibration");
                string[] csv = saved.CurveCsv(Rx(0)).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                Check(csv.Length >= 102 && csv.All(row => row.Split(';').Length == 4), "four-column CSV");
                foreach (var point in new[] { new[] { 200, 100 }, new[] { 1000, 0 }, new[] { 1900, -100 } })
                {
                    var fields = csv.Skip(1).Select(line => line.Split(';')).Single(row => row[1] == point[0].ToString());
                    Near(Double.Parse(fields[3], CultureInfo.GetCultureInfo("ru-RU")), point[1], "CSV exact calibration point");
                }
                c.Selected.Name = "Симулятор 02";
                c.Write(path);
                Check(File.Exists(backup) && Config.Read(path, out notice).Selected.Name == "Симулятор 02", "atomic update");
                Check(Directory.GetFiles(scratch, "*.tmp").Length == 0, "no temporary files after write");
                File.WriteAllText(path, "{broken");
                saved = Config.Read(path, out notice);
                Check(saved.Selected.Name == "Симулятор 01" && !String.IsNullOrEmpty(notice), "recover corrupt JSON from backup");
                File.WriteAllText(path, "{\"OutId\":4}" + new string(' ', 1048576));
                Check(Config.Read(path, out notice).OutId == 16 && notice.Length > 0, "oversize guard");
                File.WriteAllText(path, "{\"Profiles\":[]}");
                File.WriteAllText(backup, "null");
                saved = Config.Read(path, out notice);
                Check(saved.Selected != null && saved.OutId == 1 && notice.Length > 0, "invalid main and backup fallback");
            }
            finally
            {
                File.Delete(path);
                File.Delete(backup);
                if (Directory.Exists(scratch)) Directory.Delete(scratch, false);
            }
        }

        private static void Smoothing()
        {
            var f = new SignalFilter();
            Near(f.Advance(1, 100, 100), 1 - Math.Exp(-1), "one time constant");
            var g = new SignalFilter();
            for (int i = 0; i < 10; ++i) g.Advance(1, 10, 100);
            Near(g.State, f.State, "independent of tick frequency");
            Near(g.Advance(-1, -3, 100), f.State, "clock reversal");
            Near(g.Advance(-1, 0, 0), -1, "smoothing disabled");
            Near(g.Advance(.4, 600, 150), .4, "resync after long pause");
            Near(g.Advance(.400001, 1, 150), .400001, "settle small residual");
        }

        private static void Pipeline()
        {
            var c = new Config { Current=2 };
            c.Cal["Rx"] = Reversed();
            var frame = new PedalFrame(true, "Synthetic", "", 1, new[] { Ry(512), Rx(600) }, 0, 12.5);
            frame.Axes[1] = null;
            Check(frame.Axes[1].Value == 600, "published snapshot protected");
            using (var e = new Engine(c, false))
            {
                Check(!e.Active && e.Last.Axis == null, "offline at startup");
                Check(!e.Process(frame, 10, 10) && e.Last.Axis.Id == "Rx", "selected axis independent of order");
                Near(e.Last.Input, .5, "pipeline calibration");
                Near(e.Last.Output, .5, "pipeline linear");
                c.Selected.Inverted = true;
                e.Process(frame, 20, 10);
                Near(e.Last.Output, .5, "configuration snapshot");
                e.Configure(c);
                e.Process(frame, 30, 10);
                Near(e.Last.Output, -.5, "apply edited profile");
                c.Selected.Inverted = false;
                c.Selected.Smooth = 50;
                e.Configure(c);
                Check(e.Process(frame, 80, 50), "request smoothing ticks");
                Near(e.Last.Output, .5 - Math.Exp(-1), "smoothed reversal");
                Check(!e.Process(new PedalFrame(false, "", "", 2, null, -1, 0), 90, 10) &&
                      e.Last.Axis == null && e.Last.Output == 0, "disconnect releases previous sample");
                e.Process(frame, 140, 50);
                Near(e.Last.Output, .5 * (1 - Math.Exp(-1)), "reconnect starts at neutral");
                e.Process(new PedalFrame(true, "", "", 3, new[] { Ry(512) }, 0, 12.5), 150, 10);
                Check(e.Last.Axis == null && e.Last.Output == 0, "missing axis fails closed");
                e.Process(frame, 750, 600);
                Near(e.Last.Output, .5, "old axis deflected before switch");
                c.Axis = "Ry";
                c.Cal["Ry"] = Reversed();
                e.Configure(c);
                e.Process(frame, 755, 5);
                Check(e.Last.Axis.Id == "Ry" && e.Last.Range.Mid == 512, "ignore outdated calibration");
                Near(e.Last.Output, 0, "switching axis discards old smoothing state");
                Check(!e.Active, "synthetic input never enables output");
            }
        }
    }
}
