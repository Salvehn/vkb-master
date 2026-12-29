using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Rudder
{
    internal static class DeviceTests
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("VKB device test: " + message);
        }

        public static void Verify()
        {
            var rudder = new PedalDevice("instance-A", "VKBsim T-Rudder", 0x011F, new[] { "Ry", "Rx", "Rz" });
            var tiny = new PedalDevice("instance-B", "TinyBox", 0x011D, new[] { "Rx", "X" });
            var other = new PedalDevice("instance-C", "VKB T-Rudder Mk.V", 0x2222, new[] { "Rx", "Rudder" });
            var stick = new PedalDevice("instance-D", "VKB Gladiator", 0x3333, new[] { "X", "Y", "Rx", "Rz" });
            var combo = new PedalDevice("instance-E", "BlackBox Gunfighter + T-Rudder", 0x4444, new[] { "Rudder" });
            var old = new PedalDevice("instance-F", "VKB Pedals", 0x5555, new[] { "Y", "Z", "Rz" });
            var devices = new[] { stick, combo, other, tiny, rudder };
            Check(rudder.Key.Length == 64 && rudder.UsbId == "231D:011F" &&
                  rudder.Key == new PedalDevice("INSTANCE-A", null, 0x011F, rudder.Axes).Key &&
                  rudder.Key != new PedalDevice("instance-X", rudder.Name, 0x011F, rudder.Axes).Key, "stable keys");
            Check(PedalInput.Choose(devices, "") == rudder &&
                  PedalInput.Choose(new[] { stick, tiny }, null) == tiny, "dedicated priority");
            Check(PedalInput.Choose(new[] { stick, combo }, "") == null &&
                  stick.SuggestedAxis == "" && combo.SuggestedAxis == "", "no automatic stick or combo");
            Check(PedalInput.Choose(devices, combo.Key) == combo && PedalInput.Choose(devices, "absent") == null,
                  "pinned device without fallback");
            var commonBox = new PedalDevice("instance-combo", "VKB Gunfighter + T-Rudder", 0x011F, rudder.Axes);
            var commonTiny = new PedalDevice("instance-tiny", "Gladiator TinyBox", 0x011D, tiny.Axes);
            var stickAxes = new PedalDevice("instance-xy", "VKB Pedals", 0x011F, new[] { "X", "Y", "Rx" });
            Check(PedalInput.Choose(new[] { commonBox, commonTiny, stickAxes }, "") == null &&
                  PedalInput.Choose(new[] { commonBox, commonTiny }, commonBox.Key) == commonBox,
                  "combo clues override known pedal PIDs without hiding manual choices");
            var panel = new PedalDevice("instance-G", "VKB GNX", 0x6666, new string[0]);
            var secondary = new PedalDevice("instance-H", "T-Rudder", 0x011F, new string[0]);
            var loader = new PedalDevice("instance-I", "zBoot NJoy32", 0x011F, new[] { "X" });
            Check(PedalInput.GameCollection(1, 4) && PedalInput.GameCollection(1, 5) && PedalInput.GameCollection(1, 8)
                  && !PedalInput.GameCollection(1, 2) && !PedalInput.GameCollection(1, 6)
                  && !PedalInput.GameCollection(0xFF00, 4), "only game collections");
            Check(PedalInput.Choose(new[] { panel, secondary, loader }, "") == null &&
                  PedalInput.Choose(new[] { loader }, loader.Key) == null, "never auto-pick panels or open bootloader");
            Check(PedalInput.Choose(new[] { panel, rudder }, panel.Key) == panel &&
                  panel.SuggestedAxis == "" && !secondary.Dedicated, "manual selection of axis-free collection");
            var panelFrame = new PedalFrame(true, panel.Name, "", 3, null, -1, 0, panel, new[] { 15 }, "Ю");
            Check(panelFrame.Connected && panelFrame.Axes.Length == 0 && panelFrame.DefaultAxis == -1 &&
                  panelFrame.Buttons.Single() == 15 && panelFrame.Hat == "Ю", "buttons and POV without fabricated axes");
            Check(rudder.SuggestedAxis == "Rx" && tiny.SuggestedAxis == "X" && other.SuggestedAxis == "Rudder" &&
                  old.SuggestedAxis == "Rz", "axis suggestions");
            Check(new PedalDevice("z", "VKB Pedals", 1, new[] { "Y", "Z" }).SuggestedAxis == "Z" &&
                  new PedalDevice("y", "VKB TinyBox", 2, new[] { "Y" }).SuggestedAxis == "Y", "fallback axes");
            int value;
            Check(PedalInput.Decode(0xFFF, 12, -2048, 2047, out value) && value == -1 &&
                  PedalInput.Decode(0x800, 12, -2048, 2047, out value) && value == -2048 &&
                  !PedalInput.Decode(2048, 16, 0, 2047, out value), "sign extension and range");
            var buttonType = typeof(PedalInput).GetNestedType("ButtonCaps", BindingFlags.NonPublic);
            Check(Marshal.SizeOf(buttonType) == 72 && Marshal.OffsetOf(buttonType, "Range").ToInt32() == 12 &&
                  Marshal.OffsetOf(buttonType, "Usage").ToInt32() == 56 &&
                  Marshal.OffsetOf(buttonType, "UsageMax").ToInt32() == 58, "HIDP_BUTTON_CAPS layout");
            var packed = new byte[] { 0xBC, 0x3A, 0x12, 0x80 };
            Check(PedalInput.Unpack(packed, 12, 0) == 0xABC && PedalInput.Unpack(packed, 12, 1) == 0x123 &&
                  PedalInput.Unpack(packed, 16, 1) == 0x8012 && PedalInput.Unpack(packed, 32, 0) == 0x80123ABC,
                  "independent repeated HID fields and full 32-bit values");
            var samples = stick.Axes.Select((a,i) => new AxisSample(a, a, 0, 2047, i * 100)).ToArray();
            var seen = new long[] { 0, 1100, 1200, 1200 };
            var frame = new PedalFrame(true, stick.Name, "", 1, PedalInput.Present(samples, seen, 1200), -1, 0, stick);
            Check(frame.DeviceKey == stick.Key && frame.UsbId == stick.UsbId &&
                  frame.Axes.Select(a => a.Id).SequenceEqual(stick.Axes), "all channels");
            Check(PedalInput.Present(samples, seen, 1201).Length == 3 && samples[0] == null &&
                  frame.Axes[0].Id == "X", "sparse reports and immutable prior frame");
            Check(frame.Buttons.Length == 0 && frame.Hat == "", "optional controls absent");
            var buttons = new PedalInput.ButtonReports();
            buttons.Update(1, new ushort[] { 4, 0, 1, 4, 32 }, 4);
            buttons.Update(3, new ushort[] { 8, 128 }, 2);
            Check(buttons.Pressed.SequenceEqual(new[] { 1, 4, 8, 128 }), "one-based buttons, sorted and merged");
            var held = new PedalFrame(true, stick.Name, "", 2, frame.Axes, -1, 0, stick, buttons.Pressed, "СВ");
            held.Buttons[0] = 77;
            buttons.Update(1, new ushort[0], 0);
            Check(buttons.Pressed.SequenceEqual(new[] { 8, 128 }) && held.Buttons[0] == 1 && held.Hat == "СВ",
                  "separate releases and immutable snapshots");
            buttons.Update(3, new ushort[0], 0);
            Check(buttons.Pressed.Length == 0, "button release");
            var grid=new ButtonGrid();
            var shortTap=new PedalFrame(true,panel.Name,"",22,null,-1,125,panel){Recent=buttons.Recent};
            grid.Read(shortTap);
            Check(grid.SeenCount==4 && grid.DownCount==0 && grid.Last==128,"short pulses between two UI ticks");
            grid.Reset(shortTap.Recent);grid.Read(shortTap);
            Check(grid.SeenCount==0,"clear does not resurrect pulses");
            Check(PedalInput.HatDirection(1, 0, 7) == "СВ" && PedalInput.HatDirection(5, 1, 8) == "Ю" &&
                  PedalInput.HatDirection(3, 0, 3) == "З" && PedalInput.HatDirection(8, 0, 8) == "" &&
                  PedalInput.HatDirection(0, 1, 8) == "" && PedalInput.HatDirection(15, 0, 7) == "", "first hat and neutral");
            using (var input = new PedalInput())
            {
                input.SelectDevice(stick.Key);
                Check(!input.Latest.Connected && input.Latest.DeviceKey == "" && input.Latest.UsbId == "",
                      "switch goes offline immediately");
            }
            Console.WriteLine("PASS VKB device identification, selection, signed channels and sparse reports");
        }
    }
}
