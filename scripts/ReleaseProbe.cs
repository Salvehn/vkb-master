using System;
using System.IO;
using System.Threading;
using Rudder;

// Headless check of the update feed with the production assembly and embedded public key.
// Accept a local artifact directory, or --live and an empty destination directory.
static class Probe
{
    static int Main(string[] args)
    {
        if(args.Length<1) return 2;
        bool live=args[0]=="--live";
        string dir=Path.GetFullPath(args[live?1:0]);
        Directory.CreateDirectory(dir);
        using(var client=new ReleaseHttp())
        {
            var raw=live ? client.ManifestAsync(CancellationToken.None).GetAwaiter().GetResult() :
                File.ReadAllBytes(Path.Combine(dir,"trudder-update.json"));
            var plan=ReleasePlan.Parse(raw);
            Console.WriteLine("Signed manifest "+plan.Version+"; client "+ReleasePlan.Current);
            if(plan.Version!=ReleasePlan.Current) throw new InvalidDataException("Release version mismatch");
            foreach(var file in new[]{plan.Installer,plan.Portable})
            {
                string dest=Path.Combine(dir,file.name);
                if(live)client.DownloadAsync(new Uri(file.url),file.size,dest,null,CancellationToken.None).GetAwaiter().GetResult();
                using(var fs=file.OpenVerified(dest)) Console.WriteLine("Verified "+file.name+" "+fs.Length+" bytes, SHA-256 "+file.sha256);
            }
            if(live)File.WriteAllBytes(Path.Combine(dir,"trudder-update.json"),raw);
        }
        return 0;
    }
}
