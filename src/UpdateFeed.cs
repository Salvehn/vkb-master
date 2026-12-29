using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Rudder
{
    // Sign the exact UTF-8 bytes, not a reconstruction of their JSON representation.
    public sealed class ReleasePlan
    {
        public const string Releases="https://github.com/Salvehn/vkb-master/releases";
        public static string Current { get {return typeof(ReleasePlan).Assembly.GetName().Version.ToString(3);} }
        public string Version { get; private set; }
        public bool Newer {get{return new System.Version(Version)>new System.Version(Current);}}
        public ReleaseFile Installer { get; private set; }
        public ReleaseFile Portable { get; private set; }
        sealed class Envelope
        {
            public string payload {get;set;}
            public string signature {get;set;}
        }
        sealed class Body
        {
            public int schema {get;set;}
            public string version {get;set;}
            public ReleaseFile installer {get;set;}
            public ReleaseFile portable {get;set;}
        }
        public static ReleasePlan Parse(byte[] data)
        {
            using(var sr=new StreamReader(typeof(ReleasePlan).Assembly.GetManifestResourceStream("updates.xml")))
                return ParseSigned(data,sr.ReadToEnd());
        }
        internal static ReleasePlan ParseSigned(byte[] data,string publicKey)
        {
            var json=new JavaScriptSerializer {MaxJsonLength=65536,RecursionLimit=6};
            if(data==null || data.Length>65536)throw new InvalidDataException();
            var utf=new UTF8Encoding(false,true);
            var wrapper=json.Deserialize<Envelope>(utf.GetString(data));
            if(wrapper==null || String.IsNullOrEmpty(wrapper.payload) || String.IsNullOrEmpty(wrapper.signature))
                throw new InvalidDataException();
            var signed=Convert.FromBase64String(wrapper.payload);
            var signature=Convert.FromBase64String(wrapper.signature);
            using(var rsa=new RSACryptoServiceProvider(new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey}))
            {
                rsa.PersistKeyInCsp=false;
                rsa.FromXmlString(publicKey);
                if(signature.Length!=rsa.KeySize/8 || !rsa.VerifyData(signed,"SHA256",signature))
                    throw new CryptographicException(L.T("Недействительная подпись обновления.","Invalid update signature."));
            }
            var body=json.Deserialize<Body>(utf.GetString(signed));
            if(body==null || body.schema!=1 || body.version==null ||
               !Regex.IsMatch(body.version,@"\A(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z") ||
               body.installer==null || body.portable==null) throw new InvalidDataException();
            body.installer.Validate(body.version,"setup");
            body.portable.Validate(body.version,"portable");
            return new ReleasePlan{Version=body.version,Installer=body.installer,Portable=body.portable};
        }
        public static bool Installed()
        {
            try
            {
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","TRudderControl");
                string current=typeof(ReleasePlan).Assembly.Location;
                if(!String.Equals(Path.Combine(dir,"TRudderControl.exe"),current,StringComparison.OrdinalIgnoreCase))return false;
                using(var reg=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\TRudderControl"))
                    return reg!=null && String.Equals(dir,reg.GetValue("InstallLocation") as string,StringComparison.OrdinalIgnoreCase);
            }
            catch(Exception) {return false;}
        }
    }

    public sealed class ReleaseFile
    {
        public string name {get;set;}
        public string url {get;set;}
        public long size {get;set;}
        public string sha256 {get;set;}
        internal void Validate(string version,string format)
        {
            string expected="VKB-Master-x64-"+format+".exe";
            if(name!=expected || url!=ReleasePlan.Releases+"/download/v"+version+"/"+expected ||
               size<1 || size>256L*1024*1024 || sha256==null || !Regex.IsMatch(sha256,@"\A[a-f0-9]{64}\z"))
                throw new InvalidDataException(L.T("Проверьте описание файла.","Check the file details."));
        }
        // Keep this handle open across process creation so another writer cannot
        // change the installer between the final hash check and launch.
        public FileStream OpenVerified(string file)
        {
            var fs=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
            try
            {
                using(var hash=SHA256.Create())
                {
                    if(fs.Length!=size || !String.Equals(BitConverter.ToString(hash.ComputeHash(fs)).Replace("-",""),
                        sha256,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(L.T("Неверный размер или SHA-256.","Size or SHA-256 mismatch."));
                }
                fs.Position=0;return fs;
            }
            catch {fs.Dispose();throw;}
        }
    }
}
