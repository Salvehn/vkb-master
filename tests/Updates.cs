using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace Rudder
{
    static class UpdateTests
    {
        static void ExpectFailure(Action test)
        {
            try { test(); }
            catch(Exception e)
            {
                if(e is InvalidDataException || e is FormatException || e is CryptographicException ||
                    e is ArgumentException || e is InvalidOperationException) return;
                throw;
            }
            throw new Exception("Invalid update accepted");
        }
        public static void Run()
        {
            string file=Path.GetFullPath("test-"+Guid.NewGuid().ToString("N")+".bin");
            var data=Encoding.ASCII.GetBytes("T-Rudder test artifact");
            using(var signer=new RSACryptoServiceProvider(2048,new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey}))
            using(var sha=SHA256.Create())
            {
                signer.PersistKeyInCsp=false;
                string hash=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
                string key=signer.ToXmlString(false);
                var json=new JavaScriptSerializer();
                Func<string,string,ReleaseFile> item=(version,kind)=>{
                    string name="VKB-Master-x64-"+kind+".exe";
                    return new ReleaseFile {name=name,url="https://github.com/Salvehn/vkb-master/releases/download/v"+version+"/"+name,sha256=hash,size=data.Length};
                };
                Func<string,string> body=v=>json.Serialize(new{schema=1,version=v,installer=item(v,"setup"),portable=item(v,"portable")});
                Func<string,byte[]> sign=s=>{
                    byte[] src=Encoding.UTF8.GetBytes(s);
                    var signature=signer.SignData(src,"SHA256");
                    return Encoding.UTF8.GetBytes(json.Serialize(new {payload=Convert.ToBase64String(src),signature=Convert.ToBase64String(signature)}));
                };
                Func<string,ReleasePlan> parse=s=>ReleasePlan.ParseSigned(sign(s),key);
                string good=body("10.2.3");
                var release=parse(good);
                if(!release.Newer || parse(body("0.9.9")).Newer || parse(body(ReleasePlan.Current)).Newer) throw new Exception("version order");
                // Re-sign each malformed target with a valid test key. The other
                // asset stays correct so each independent check is exercised.
                foreach(string kind in new[]{"setup","portable"})
                foreach(Action<ReleaseFile> change in new Action<ReleaseFile>[] {
                    a=>a.url=a.url.Replace("vkb-master","t-rudder-control"),
                    a=>a.url=a.url.Replace("vkb-master","vkb-master-fork"),
                    a=>a.url=a.url.Replace("/v10.2.3/","/v10.2.2/"),
                    a=>a.url=a.url.Replace("/download/v10.2.3/","/latest/download/"),
                    a=>a.url+="?download=1",
                    a=>a.url=a.url.Replace("-x64-","-10.2.3-x64-"),
                    a=>a.name=a.name.Replace("-x64-","-10.2.3-x64-")
                })
                {
                    var setup=item("10.2.3","setup");
                    var portable=item("10.2.3","portable");
                    change(kind=="setup"?setup:portable);
                    try { parse(json.Serialize(new {schema=1,version="10.2.3",installer=setup,portable=portable})); }
                    catch(InvalidDataException) { continue; }
                    throw new Exception("Accepted mismatched signed "+kind+" target");
                }
                ExpectFailure(delegate{ReleasePlan.Parse(sign(good));});
                ExpectFailure(delegate{parse(body("1.2"));});
                ExpectFailure(delegate{parse(body("01.02.03"));});
                ExpectFailure(delegate{parse(good.Replace("Salvehn","Elsewhere"));});
                ExpectFailure(delegate{parse(good.Replace("https://","http://"));});
                ExpectFailure(delegate{parse(good.Replace("-setup.exe","-portable.exe"));});
                ExpectFailure(delegate{parse(good.Replace(hash,"abc"));});
                ExpectFailure(delegate{parse(good.Replace("\"size\":"+data.Length,"\"size\":-1"));});
                ExpectFailure(delegate{ReleasePlan.Parse(new byte[65537]);});
                ExpectFailure(delegate{ReleasePlan.Parse(Encoding.ASCII.GetBytes("{}"));});
                try
                {
                    File.WriteAllBytes(file,data);
                    using(var fs=release.Portable.OpenVerified(file))if(fs.Position!=0)throw new Exception("read position");
                    data[0]^=1;File.WriteAllBytes(file,data);
                    ExpectFailure(delegate{release.Portable.OpenVerified(file).Dispose();});
                    File.WriteAllBytes(file,new byte[0]);
                    ExpectFailure(delegate{release.Installer.OpenVerified(file).Dispose();});
                }
                finally{File.Delete(file);}
            }
            Console.WriteLine("PASS manifest signature, versions, size, names, origin, checksum and tampering");
        }
    }
}
