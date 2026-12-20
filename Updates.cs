using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text.RegularExpressions;

static class Updates {
    internal static volatile string Engine="Not checked";
    internal static volatile string App="Not checked";
    static volatile string release;
    static int active;
    internal static bool Busy {get{return Volatile.Read(ref active)!=0;}}
    internal static bool Available {get{return release!=null;}}
    static readonly string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime");
    internal static bool Automatic {get{return !File.Exists(Path.Combine(root,"updates-off"));}}
    internal static void Toggle(bool enabled){
        var path=Path.Combine(root,"updates-off");
        if(enabled){if(File.Exists(path))File.Delete(path);}
        else using(File.Open(path,FileMode.OpenOrCreate,FileAccess.Write)){}
    }
    static void Fetch(string url,Stream output,long limit){
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.UserAgent="Frocko-Update";req.Timeout=15000;req.ReadWriteTimeout=15000;
        req.AllowAutoRedirect=false;
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(response.StatusCode==HttpStatusCode.Found && url.StartsWith("https://github.com/mooshs/Frocko/releases/download/",StringComparison.Ordinal)){
                Uri target;
                if(!Uri.TryCreate(response.Headers["Location"],UriKind.Absolute,out target)||target.Scheme!="https"||
                    !target.IsDefaultPort||target.Host!="release-assets.githubusercontent.com")throw new InvalidDataException();
                Fetch(target.AbsoluteUri,output,limit);return;
            }
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException();
            using(var input=response.GetResponseStream()){
                var bytes=new byte[65536];int n;
                while((n=input.Read(bytes,0,bytes.Length))>0){
                    if(output.Position+n>limit)throw new InvalidDataException();
                    output.Write(bytes,0,n);
                }
            }
        }
    }
    static string Field(string url,string key){
        using(var b=new MemoryStream()){
            Fetch(url,b,262144);
            var obj=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(b.ToArray()));
            return (string)obj[key];
        }
    }
    internal static string MozillaVersion(string value){
        return Privacy.Esr && value.EndsWith("esr",StringComparison.OrdinalIgnoreCase)?value.Substring(0,value.Length-3):value;
    }
    internal static Version Parse(string s){
        if(!Regex.IsMatch(s,@"\A[0-9]{1,5}\.[0-9]{1,5}(\.[0-9]{1,5})?\z"))throw new InvalidDataException();
        return new Version(s.Split('.').Length==2?s+".0":s);
    }
    internal static string Asset(string tag){
        if(!Regex.IsMatch(tag,@"\Av\d{1,5}\.\d{1,5}\.\d{1,5}\z") || Parse(tag.Substring(1))<=Parse(Distribution.Version))
            throw new InvalidDataException();
        return "Frocko-Setup-"+tag.Substring(1)+"-x64.exe";
    }
    internal static string Checked {
        get{
            var file=Path.Combine(root,"engine-check.txt");
            return File.Exists(file)?File.GetLastWriteTimeUtc(file).ToString("yyyy-MM-dd HH:mm 'UTC'"):"Never";
        }
    }
    internal static string Describe(Version latest){
        if(Privacy.Native){
            var current=Parse(Privacy.Engine);
            string status=current<latest?"Newer upstream version available":current==latest?"Upstream version matches":"Local version ahead of stable";
            return status+" · Mozilla stable "+latest+" · review source patches and rebuild manually";
        }
        return (latest>Parse(MozillaVersion(Privacy.Engine))?"Update available · open Help → About Firefox · ":"Checked today · ")+(Privacy.Esr?"Mozilla ESR ":"Mozilla stable ")+latest;
    }
    static string opt {get{return Path.Combine(root,"auto-install");}}
    internal static bool Auto {get{return Privacy.Native && File.Exists(opt);}}
    internal static void SetAuto(bool value){
        if(value && Privacy.Native){if(!File.Exists(opt))using(File.Open(opt,FileMode.CreateNew)){}}
        else if(File.Exists(opt)){File.Delete(opt);ready=null;}
    }
    static volatile string ready;
    internal static void Finish(){
        string path=ready;
        if(path==null || !Auto)return;
        using(var file=File.OpenRead(path)){
            Distribution.Verify(path);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});
        }
    }
    internal static bool Due(bool enabled,bool staged,DateTime last,DateTime now){
        return enabled && !staged && (last.Date!=now.Date || last>now);
    }
    internal static void Check(bool manual,bool engineOnly=false){
        if(!manual && ready!=null)return;
        string cache=Path.Combine(root,"engine-check.txt");
        bool auto=!manual && Auto;
        if(!manual && !Automatic && !auto){Engine="Automatic checks off";return;}
        if(Interlocked.CompareExchange(ref active,1,0)!=0)return;
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                if(auto && new FileInfo(opt).Length>0)auto=Due(auto,ready!=null,File.GetLastWriteTimeUtc(opt),DateTime.UtcNow);
                if(manual || Automatic){
                if(!manual && File.Exists(cache) && File.GetLastWriteTimeUtc(cache).Date==DateTime.UtcNow.Date &&
                   new FileInfo(cache).Length<100){
                    try{Engine=Describe(Parse(File.ReadAllText(cache)));if(!auto)return;}catch(Exception){}
                }
                Engine="Checking Mozilla…";
                try{
                    string version=MozillaVersion(Field("https://product-details.mozilla.org/1.0/firefox_versions.json",Privacy.Esr?"FIREFOX_ESR":"LATEST_FIREFOX_VERSION"));
                    var latest=Parse(version);
                    Engine=Describe(latest);
                    try{
                        if(File.Exists(cache))File.Delete(cache);
                        using(var f=new FileStream(cache,FileMode.CreateNew,FileAccess.Write)) {
                        var data=Encoding.ASCII.GetBytes(version);f.Write(data,0,data.Length);
                    }}catch(IOException){}
                }catch(Exception){Engine="Mozilla check failed. "+Privacy.EngineHelp;}
                }
                if((!manual && !auto) || engineOnly)return;
                App="Checking GitHub…";release=null;
                try{
                    string tag=Field("https://api.github.com/repos/mooshs/Frocko/releases/latest","tag_name");
                    if(!Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\.[0-9]+\z"))throw new InvalidDataException();
                    if(auto && Auto && Parse(tag.Substring(1))<=Parse(Distribution.Version))File.WriteAllText(opt,"checked");
                    if(Parse(tag.Substring(1))<=Parse(Distribution.Version)){App="No newer public release";return;}
                    Asset(tag);release=tag;App="Available · "+tag;
                }catch(Exception){App="Public release unavailable · repository may be private or offline";}
            }catch(Exception){Engine="Update status unavailable";}finally{Interlocked.Exchange(ref active,0);if(auto && Auto && release!=null)Download();}
        });
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    internal static void MarkInternet(string file){
        using(var handle=CreateFile(file+":Zone.Identifier",0x40000000,0,IntPtr.Zero,2,0,IntPtr.Zero)){
            if(handle.IsInvalid)throw new IOException("Cannot mark Internet download");
            using(var stream=new FileStream(handle,FileAccess.Write)){
                byte[] data=Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                stream.Write(data,0,data.Length);
            }
        }
    }
    internal static void Download(){
        string tag=release;
        if(tag==null){App="Check for a public release first";return;}
        if(Interlocked.CompareExchange(ref active,1,0)!=0)return;
        App="Downloading and verifying…";
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                string name=Asset(tag);
                string url="https://github.com/mooshs/Frocko/releases/download/"+tag+"/"+name;
                string folder=Path.Combine(root,"update-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                var staged=Path.Combine(folder,"pending.part");
                var path=Path.Combine(folder,name);
                using(var sig=File.Open(path+".sig",FileMode.CreateNew,FileAccess.Write))Fetch(url+".sig",sig,384);
                using(var file=File.Open(staged,FileMode.CreateNew,FileAccess.Write))Fetch(url,file,400L*1024*1024);
                MarkInternet(staged);
                Distribution.VerifyAs(staged,name,path+".sig");
                File.Move(staged,path);
                release=null;
                if(Auto){ready=path;App="Verified · setup opens after closing Frocko";return;}
                App="Verified · runtime/"+Path.GetFileName(folder)+"/"+name+" · run manually";
            }catch(Exception){App="Download or signature check failed. Do not run partial files.";}
            finally{Interlocked.Exchange(ref active,0);}
        });
    }
}
