using System;
using System.IO;
using System.Reflection;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Rudder;
class FakeHandler : HttpMessageHandler {
 public Func<HttpRequestMessage,HttpResponseMessage> F;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken t) {
  return Task.FromResult(F(req));
 }
}
class UnknownLength : MemoryStream {
 public UnknownLength(int n):base(new byte[n]) {}
 public override bool CanSeek { get {return false;} }
}
class Blocking : UnknownLength {
 public Blocking():base(10) {}
 TaskCompletionSource<int> wait = new TaskCompletionSource<int>();
 public override Task<int> ReadAsync(byte[] b, int i, int n, CancellationToken c) { return wait.Task; }
 protected override void Dispose(bool disposing) { if(disposing) wait.TrySetResult(0); base.Dispose(disposing); }
}
class Test {
 static void Assert(bool b,string what){ if(!b)throw new Exception(what); Console.WriteLine("OK "+what); }
 static void Throws<T>(Action a,string s) where T:Exception {
  try {a();} catch (T) {Console.WriteLine("OK "+s);return;}
  throw new Exception(s);
 }
 static HttpResponseMessage Result(Stream stream){
  return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(stream) };
 }
 static HttpResponseMessage Redirect(string loc){
  var r=new HttpResponseMessage(HttpStatusCode.Redirect);
  r.Headers.Location=new Uri(loc);
  return r;
 }
 public static void RunHttp(){
  var f = new FakeHandler();
  using(var r=new ReleaseHttp()) {
   var field = typeof(ReleaseHttp).GetField("http",BindingFlags.NonPublic|BindingFlags.Instance);
   ((HttpClient)field.GetValue(r)).Dispose();
   field.SetValue(r, new HttpClient(f));
   var url = new Uri("https://github.com/Salvehn/t-rudder-control/releases/download/v1.1.0/TRudderControl-1.1.0-x64-setup.exe");
   var file=Guid.NewGuid().ToString("N")+".bin";
   Action load = ()=>r.DownloadAsync(url,100,file,null,CancellationToken.None).GetAwaiter().GetResult();
   Action read = ()=>r.ManifestAsync(CancellationToken.None).GetAwaiter().GetResult();
   f.F=x=>Result(new UnknownLength(65536));
   Assert(r.ManifestAsync(CancellationToken.None).Result.Length==65536,"feed limit correct");
   f.F=x=>Result(new UnknownLength(65537));
   Throws<InvalidDataException>(read,"unknown-length oversized feed");
   f.F=x=>Result(new MemoryStream(new byte[65537]));
   Throws<InvalidDataException>(read,"known-length oversized feed");
   f.F=x=>Result(new UnknownLength(101));
   Throws<InvalidDataException>(load,"oversized download");
   Assert(!File.Exists(file),"oversized partial removed");
   f.F=x=>Result(new UnknownLength(99));
   Throws<InvalidDataException>(load,"truncated download");
   Assert(!File.Exists(file),"truncated partial removed");
   f.F=x=>new HttpResponseMessage(HttpStatusCode.PartialContent);
   Throws<HttpRequestException>(load,"206 refused");
   f.F=x=>new HttpResponseMessage(HttpStatusCode.NotFound);
   Throws<HttpRequestException>(read,"404 refused");
   foreach (string addr in new[]{"http://release-assets.githubusercontent.com/github-production-release-asset/1/abcd","https://release-assets.githubusercontent.com.bad.example/github-production-release-asset/1/abcd","https://release-assets.githubusercontent.com:8443/github-production-release-asset/1/abcd","https://release-assets.githubusercontent.com/other/1/abcd","https://github.com/Other/repo/releases/download/v1.1.0/trudder-update.json","https://github.com/Salvehn/t-rudder-control/releases/download/v1.1.0/bad.json"}) {
    int tries=0;
    f.F=x=>++tries==1?Redirect(addr):Result(new UnknownLength(100));
    Throws<InvalidDataException>(read,"unexpected redirect "+addr);
    Assert(tries==1,"untrusted location not contacted");
   }
   f.F=x=>Result(new UnknownLength(100));
   File.WriteAllText(file,"existing");
   Throws<IOException>(load,"create new only");
   Assert(File.ReadAllText(file)=="existing","original preserved");
   File.Delete(file);
   using(var c=new CancellationTokenSource()){
    Throws<OperationCanceledException>(()=>r.DownloadAsync(url,100,file,(n,b)=>c.Cancel(),c.Token).GetAwaiter().GetResult(),"cancel from callback");
    Assert(!File.Exists(file),"cancelled partial removed");
   }
   f.F=x=>Result(new Blocking());
   using(var c=new CancellationTokenSource(100)) {
    Throws<OperationCanceledException>(()=>r.DownloadAsync(url,100,file,null,c.Token).GetAwaiter().GetResult(),"cancel stalled body");
    Assert(!File.Exists(file),"stalled partial removed");
   }
   f.F=x=>Result(new UnknownLength(100));
   load();
   Assert(new FileInfo(file).Length==100,"exact-size written");
   File.Delete(file);
  }
 }
}
