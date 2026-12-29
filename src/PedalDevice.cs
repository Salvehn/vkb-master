using System;
using System.Security.Cryptography;
using System.Text;

namespace Rudder
{
    public sealed class PedalDevice
    {
        internal readonly string Path;
        internal readonly ushort Product;
        public readonly string Key, UsbId, Name;
        public readonly bool Dedicated;
        public readonly string[] Axes;
        private readonly bool tiny, rudder;

        public PedalDevice(string path, string name, ushort product, string[] axes)
        {
            Path = path;
            Product = product;
            using (var sha = SHA256.Create())
                Key = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant()))).Replace("-", "");
            UsbId = "231D:" + product.ToString("X4");
            Name = String.IsNullOrWhiteSpace(name) ? (product == 0x011F ? "VKBsim T-Rudder" :
                   product == 0x011D ? "VKB TinyBox" : "VKB " + UsbId) : name.Trim();
            Axes = axes == null ? new string[0] : (string[])axes.Clone();
            string id = Name.ToUpperInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");
            tiny = product == 0x011D || (product != 0x011F && id.Contains("TINYBOX"));
            rudder = product == 0x011F || id.Contains("TRUDDER");
            // A common BlackBox can retain a pedal PID after a profile change.
            // Prefer a manual choice if the name or layout also suggests a stick.
            bool combo = id.Contains("GUNFIGHTER") || id.Contains("GLADIATOR") || id.Contains("STICK") ||
                         id.Contains("STECS") || id.Contains("THROTTLE") || id.Contains("COMBO") ||
                         id.Contains("COMBINED") || id.Contains("MAMBA") || id.Contains("COBRA") ||
                         id.Contains("GRIP") || id.Contains("KOSMOSIMA") || id.Contains("MCG") ||
                         id.Contains("SCG") || id.Contains("KG12") || id.Contains("F14") || id.Contains("GF") ||
                         id.Contains("GNX") || id.Contains("NXT") || id.Contains("+") || Axes.Length > 3 ||
                         (Array.IndexOf(Axes, "X") >= 0 && Array.IndexOf(Axes, "Y") >= 0);
            Dedicated = Axes.Length != 0 && !Bootloader && !combo && (tiny || rudder || id.Contains("PEDALS"));
        }

        internal bool Bootloader { get { return Name.IndexOf("boot", StringComparison.OrdinalIgnoreCase) >= 0; } }
        internal int Priority { get { return Product == 0x011F ? 0 : Product == 0x011D ? 1 : 2; } }

        public string SuggestedAxis
        {
            get
            {
                if (!Dedicated || Axes.Length == 0) return "";
                if (Array.IndexOf(Axes, "Rudder") >= 0) return "Rudder";
                if (tiny && Array.IndexOf(Axes, "X") >= 0) return "X";
                if (rudder && Array.IndexOf(Axes, "Rx") >= 0) return "Rx";
                if (Array.IndexOf(Axes, "Rz") >= 0) return "Rz";
                if (Array.IndexOf(Axes, "Z") >= 0) return "Z";
                return Axes[0];
            }
        }
    }
}
