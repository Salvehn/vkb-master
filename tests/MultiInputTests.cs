using System;
using System.IO;

namespace Rudder
{
    // Synthetic input only. Never start the HID worker or acquire vJoy.
    internal static class MultiInputTests
    {
        static readonly PedalDevice Tiny = new PedalDevice("tiny", "VKBSim Tiny BOX", 0x011D, new[] { "Rx", "X" });
        static readonly PedalDevice Rudder = new PedalDevice("pedals", "VKBsim T-Rudder", 0x011F, new[] { "Rx", "Ry" });
        static readonly PedalDevice A = Stick("left");
        static readonly PedalDevice B = Stick("right");

        static PedalDevice Stick(string path)
        {
            return new PedalDevice(path, "VKB Gunfighter", 0x0125, new[] { "Y", "X", "Rz" });
        }

        static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException("Multi-input: " + description);
        }

        static Limits Range(int centre)
        {
            return new Limits { Low=0, High=2047, Left=100, Mid=centre, Right=1900, Date="29.12.2026 10:11" };
        }

        static AxisSample Sample(string id, int value)
        {
            return new AxisSample(id, id, 0, 2047, value);
        }

        static PedalFrame Report(PedalDevice device, int seq, params AxisSample[] axes)
        {
            return new PedalFrame(true, device.Name, "", seq, axes, 0, 100, device);
        }

        static Config Read(string path)
        {
            string notice;
            var cfg = Config.Read(path, out notice);
            Check(String.IsNullOrEmpty(notice), "settings must load without fallback: " + notice);
            return cfg;
        }

        static void LegacyMigration(string path)
        {
            // Deliberately omit the new fields instead of serializing a current Config.
            File.WriteAllText(path, @"{""Axis"":""Ry"",""OutId"":9,""OutAxis"":""Ry"",
                ""Profiles"":[{""Name"":""Legacy"",""Dead"":8}],
                ""Cal"":{""Ry"":{""Low"":0,""High"":2047,""Left"":1900,
                                ""Mid"":1010,""Right"":100,""Date"":""old""}}}");
            var cfg = Read(path);
            Check(!cfg.Bind(A) && !cfg.Bind(A, true), "automatic selection excludes shared controllers");
            Check(cfg.Bind(Tiny) && cfg.Axis == "X" && cfg.Cal.Count == 0, "TinyBox must not inherit 011F settings");
            cfg.Cal["X"] = Range(920);
            cfg.Write(path);
            cfg = Read(path);
            Check(cfg.Bind(Rudder) && cfg.Axis == "Ry", "restore legacy axis after first using TinyBox");
            var restored = cfg.GetLimits(Sample("Ry", 1010));
            Check(restored.Mid == 1010 && restored.Left == 1900 && restored.Date == "old",
                  "restore reversed calibration, including its timestamp");
            Check(cfg.OutId == 9 && cfg.OutAxis == "Ry" && cfg.Selected.Name == "Legacy" && cfg.Response.Dead == 8,
                  "migration preserves output routing and pedal tuning");
            Check(!cfg.Bind(Rudder), "repeat report does not rebind the same device");
            var second = new PedalDevice("other-pedals", Rudder.Name, 0x011F, Rudder.Axes);
            Check(cfg.Bind(second) && cfg.Axis == "Rx" && cfg.Cal.Count == 0, "consume legacy settings only once");
            cfg.Write(path);
            cfg = Read(path);
            Check(cfg.Bind(Tiny) && cfg.Axis == "X" && cfg.Cal["X"].Mid == 920, "independent TinyBox calibration");
            Check(cfg.Bind(Rudder) && cfg.Axis == "Ry" && cfg.Cal["Ry"].Mid == 1010, "independent 011F calibration");
        }

        static void StickProfiles(string path)
        {
            var cfg = new Config { PreferredDevice=A.Key };
            cfg.Selected.Dead = 12;
            Check(cfg.Bind(A, true) && cfg.Stick && cfg.Axis == "X", "stick defaults to X regardless of descriptor order");
            cfg.ResetResponse(); // Fresh profile, no axis dictionary allocated yet.
            Check(cfg.Response.Response(.5) == .5, "new stick axis starts linear");
            cfg.Response.Expo = 80;
            cfg.Response.Inverted = true;
            cfg.Cal["X"] = Range(970);
            cfg.Axis = "Y";
            Check(cfg.Response.Expo == 0 && !cfg.Response.Inverted, "X does not affect Y");
            cfg.Response.Expo = -30;
            cfg.Cal["Y"] = Range(1100);
            cfg.PreferredDevice = B.Key;
            Check(cfg.Bind(B, true) && cfg.Cal.Count == 0 && cfg.Response.Expo == 0,
                  "same product at another path has independent tuning");
            cfg.Response.Expo = 35;
            cfg.Cal["X"] = Range(1170);
            cfg.Write(path);
            cfg = Read(path);
            Check(cfg.Stick && cfg.PreferredDevice == B.Key && cfg.BoundDevice == B.Key &&
                  cfg.Response.Expo == 35 && cfg.Cal["X"].Mid == 1170, "restore selected stick and tuning");

            var copy = cfg.Selected.Copy();
            copy.Name = "Independent copy";
            cfg.Profiles.Add(copy);
            cfg.Current = cfg.Profiles.Count - 1;
            Check(cfg.Response.Expo == 35, "copy includes second stick");
            cfg.Response.Expo = 91;
            cfg.PreferredDevice = A.Key;
            Check(cfg.Bind(A, true) && cfg.Axis == "Y" && cfg.Response.Expo == -30 && cfg.Cal["Y"].Mid == 1100,
                  "copy includes other stick while calibration stays shared");
            cfg.ResetResponse();
            Check(cfg.Response.Response(.5) == .5 && cfg.Cal["Y"].Mid == 1100, "reset only selected tuning");
            cfg.Axis = "X";
            Check(cfg.Response.Expo == 80 && cfg.Response.Inverted, "reset leaves sibling axis intact");
            cfg.Response.Inverted = false;
            cfg.Current = 0;
            Check(cfg.Response.Inverted && cfg.Cal["X"].Mid == 970, "copy has no shared tuning objects");
            cfg.Axis = "Y";
            Check(cfg.Response.Expo == -30, "reset in copy leaves original Y unchanged");
            cfg.PreferredDevice = B.Key;
            Check(cfg.Bind(B, true) && cfg.Response.Expo == 35, "copy leaves original second stick unchanged");

            Check(cfg.Bind(B, false) && !cfg.Stick && cfg.Cal.Count == 0 && cfg.Response.Dead == 12,
                  "same controller in pedal mode gets separate input and pedal tuning");
            cfg.Axis = "X";
            cfg.Cal["X"] = Range(910);
            cfg.ResetResponse();
            Check(cfg.Response.Dead == new Profile().Dead && cfg.Cal["X"].Mid == 910,
                  "pedal reset preserves calibration");
            cfg.Write(path);
            cfg = Read(path);
            Check(cfg.Bind(B, true) && cfg.Axis == "X" && cfg.Cal["X"].Mid == 1170 && cfg.Response.Expo == 35,
                  "pedal reset preserves saved stick tuning and range");
            Check(cfg.Bind(B, false) && cfg.Axis == "X" && cfg.Cal["X"].Mid == 910, "restore same-device pedal range");
        }

        static void Routing()
        {
            var cfg = new Config { PreferredDevice=A.Key };
            Check(cfg.Bind(A, false), "bind shared device as pedals");
            cfg.Axis = "X";
            cfg.Cal["X"] = Range(1000);
            cfg.Response.Dead = cfg.Response.Edge = cfg.Response.Expo = 0;
            var report = Report(A, 1, Sample("Y", 700), Sample("X", 1450));
            using (var engine = new Engine(cfg, false))
            {
                engine.Process(report, 10, 10);
                Check(engine.Last.Axis.Id == "X" && engine.Last.Output == .5, "calibrated pedal signal");
                Check(cfg.Bind(A, true) && cfg.Axis == "X", "switch role without changing axis or device");
                cfg.Cal["X"] = Range(1000);
                cfg.Response.Smooth = 100;
                cfg.Response.Inverted = true;
                engine.Configure(cfg);
                Check(engine.Last.Axis == null && engine.Last.Output == 0, "role change drops old reading immediately");
                engine.Process(Report(A, 2, Sample("X", 1450)), 110, 100);
                Check(Math.Abs(engine.Last.Output + .5 * (1 - Math.Exp(-1))) < 1e-9,
                      "new role starts smoothing from neutral");
                cfg.Response.Inverted = false;
                engine.Process(Report(A, 3, Sample("X", 1450)), 710, 600);
                Check(engine.Last.Output == -.5, "engine uses the configured tuning snapshot");

                cfg.PreferredDevice = B.Key;
                engine.Configure(cfg);
                Check(PedalInput.Choose(new[] { A, Rudder, Tiny }, B.Key) == null &&
                      !cfg.Bind(A, true) && !cfg.Bind(Rudder), "missing pin cannot select another device");
                engine.Process(report, 720, 10);
                Check(engine.Last.Axis == null && engine.Last.Output == 0, "old frame rejected while waiting for pin");
                var next = Report(B, 4, Sample("X", 2047));
                engine.Process(next, 730, 10);
                Check(engine.Last.Frame.DeviceKey == B.Key && engine.Last.Axis == null,
                      "new device visible before binding but old calibration not applied");
                Check(cfg.Bind(B, true), "bind newly arrived device");
                engine.Configure(cfg);
                engine.Process(next, 740, 10);
                Check(engine.Last.Input == 1 && engine.Last.Output == 1, "new device uses its own linear settings");
                engine.Process(Report(A, 5, Sample("X", 0)), 750, 10);
                Check(engine.Last.Axis == null && engine.Last.Output == 0, "late same-PID sample fails closed");
                engine.Process(Report(B, 6, Sample("Y", 0)), 760, 10);
                Check(engine.Last.Axis == null && !engine.Active, "missing selected axis has no fallback");
            }
        }

        internal static void Verify()
        {
            var root = new DirectoryInfo(Environment.CurrentDirectory);
            while (root != null && !root.Name.Equals("work", StringComparison.OrdinalIgnoreCase) &&
                   !Directory.Exists(Path.Combine(root.FullName, "work"))) root = root.Parent;
            if (root == null) throw new InvalidOperationException("Run tests from the project or its work directory.");
            string work = root.Name.Equals("work", StringComparison.OrdinalIgnoreCase) ?
                root.FullName : Path.Combine(root.FullName, "work");
            string dir = Path.Combine(work, "multi-input-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "profiles.json");
            Directory.CreateDirectory(dir);
            try
            {
                LegacyMigration(path);
                StickProfiles(path);
                Routing();
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                Directory.Delete(dir, false);
            }
            Console.WriteLine("PASS input migration, isolation, role switches and stale report rejection");
        }
    }
}
