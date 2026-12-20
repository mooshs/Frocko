using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Media;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using Timer=System.Windows.Forms.Timer;
using Color=System.Drawing.Color;

class Scientist : Form {
    static readonly string root=Privacy.Root;
    static readonly string project=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string clips=SoundPack.Active(root);
    static readonly string choices=Path.Combine(root,"addon-choice.txt");
    static readonly string prefs=Path.Combine(root,"scientist.ini");
    readonly string[] names=Directory.GetFiles(clips,"*.wav").Select(Path.GetFileNameWithoutExtension).OrderBy(x=>x).ToArray();
    readonly Random rng=new Random();
    readonly MediaPlayer[] voices=new MediaPlayer[8];
    int next=0,last=-1;
    readonly string[] screams=Directory.GetFiles(clips,"*.wav").Select(Path.GetFileNameWithoutExtension)
        .Where(n=>System.Text.RegularExpressions.Regex.IsMatch(n,@"\Ascream(0[1-9]|1[0-9]|2[0-5])\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToArray();
    int mode,volume,frequency;
    string Settings {get{return mode+","+volume+","+frequency;}}
    readonly Timer timer=new Timer();
    readonly string engine;
    DateTime ready=DateTime.Now.AddSeconds(30),cooldown;
    static readonly Stopwatch startup=Stopwatch.StartNew();
    static long prepared,launched;
    static volatile string diagnosis="Waiting for a browser window";
    static void RecordStartup(bool found){
        if(!startup.IsRunning || launched==0 || (!found && startup.ElapsedMilliseconds<30000))return;
        startup.Stop();
        if(!audit){
            Updates.Check(false);
            nextCheck=Stopwatch.StartNew();
        }
        var line=DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")+" UTC | prepare "+prepared+" ms | services "+(launched-prepared)+" ms | "+(found?"tab strip detected":"timeout")+" at "+startup.ElapsedMilliseconds+" ms";
        diagnosis=line;
        try{
            string path=Path.Combine(root,"startup.log");
            if(File.Exists(path) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return;
            var previous=File.Exists(path)&&new FileInfo(path).Length<8192?File.ReadAllLines(path):new string[0];
            var rows=new[]{line}.Concat(previous.Take(9)).ToArray();
            File.WriteAllLines(path,rows);
            diagnosis=string.Join("\n",rows);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static string triggerFile=Path.Combine(root,"triggers.txt");
    static volatile string triggers=File.Exists(triggerFile)?(File.ReadAllText(triggerFile)+"111").Substring(0,3):"111";
    bool scanning;
    readonly bool eco=Appearance.Eco;
    Dictionary<IntPtr,int> counts=new Dictionary<IntPtr,int>();
    static readonly bool audibleTest=Environment.GetEnvironmentVariable("FROGGO_SOUND_TEST")=="audio";
    static readonly bool audit=audibleTest || Environment.GetEnvironmentVariable("FROGGO_SOUND_TEST")=="1";
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowProc callback, IntPtr data);
    delegate bool WindowProc(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);

    void Play(string name) {
        if(!File.Exists(Path.Combine(clips,name+".wav")))return;
        if(audit){File.AppendAllText(Path.Combine(root,"events.txt"),name+Environment.NewLine);if(!audibleTest)return;}
        var slot=next++%voices.Length;
        var v=voices[slot] ?? (voices[slot]=new MediaPlayer());
        v.Stop(); v.Volume=volume/100.0;
        v.Open(new Uri(Path.Combine(clips,name+".wav"))); v.Play();
    }
    void Scream() {
        if(screams.Length==0)return;
        int n;
        do {n=rng.Next(screams.Length);} while(screams.Length>1 && n==last);
        last=n;Play(screams[n]);
    }
    void React(params string[] group) {
        if(mode==0 || DateTime.Now<cooldown || rng.Next(100)>=frequency)return;
        cooldown=DateTime.Now.AddSeconds(mode==2?1:6);
        Play(group[rng.Next(group.Length)]);
    }
    string settingsUrl;
    readonly Timer powerTimer=new Timer();
    void Forward(string args){
        Process.Start(new ProcessStartInfo(engine,"-profile \""+Path.Combine(root,"profile")+"\" "+args){UseShellExecute=false});
    }
    string Tools(string action){
        if(action=="dashboard"){
            var profile=Path.Combine(root,"profile");
            return "["+Privacy.Counts(profile,14)+","+Privacy.Counts(profile,7,true)+"]";
        }
        if(action=="performance"){
            var rows=new List<object>();
            long bytes=0;
            int processes=0;
            foreach(var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(engine))){
                using(proc)try{
                    if(!String.Equals(proc.MainModule.FileName,engine,StringComparison.OrdinalIgnoreCase))continue;
                    long size=proc.PrivateMemorySize64;
                    rows.Add(new{pid=proc.Id,mib=size/1048576,cpu=Math.Round(proc.TotalProcessorTime.TotalSeconds,1)});
                    bytes+=size;
                    processes++;
                }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
            }
            return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{processes,mib=bytes/1048576,rows,eco});
        }
        if(action.StartsWith("profile:")){
            var parts=action.Split(':');
            try{
                if(parts.Length!=4)return "Invalid request";
                Privacy.Manage(parts[1],Uri.UnescapeDataString(parts[2]),Uri.UnescapeDataString(parts[3]));
                return "Saved. Restart to switch profiles.";
            }catch(Exception){return "Choose an unused name or an inactive profile. Default cannot be renamed or archived.";}
        }
        if(action.StartsWith("triggers:")){
            var bits=action.Substring(9);
            if(bits.Length!=3||bits.Any(c=>c!='0'&&c!='1'))return null;
            File.WriteAllText(triggerFile,bits);
            triggers=bits;return "OK";
        }
        if(action=="about"){
            Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--about"){UseShellExecute=false});
            return "OK";
        }
        if(action=="power")return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{config=Power.Current,error=Power.Error});
        if(action.StartsWith("savepower:")){
            try{Power.Save(Uri.UnescapeDataString(action.Substring(10)));return "OK";}
            catch(Exception){return "Check workspace names, web addresses, limits and duplicate audio rules.";}
        }
        if(action.StartsWith("space:")){
            int index;
            if(!int.TryParse(action.Substring(6),out index)||index<0||index>=Power.Current.spaces.Length)return null;
            Forward(Power.Current.Tabs(index));if(mode==2 && triggers[1]=='1')React("letsgo","alright");return "OK";
        }
        if(action=="status"){
            var installed=new System.Collections.Generic.Dictionary<string,string>();
            try{
                var json=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=8388608};
                string ext=Path.Combine(root,"profile","extensions.json");
                if(new FileInfo(ext).Length>8388608)throw new InvalidDataException();
                var db=json.Deserialize<ExtensionData>(File.ReadAllText(ext));
                foreach(var item in db.addons){
                    if(item.type=="extension" && !item.hidden && !item.isSystem && item.id!=null)
                        installed[item.id]=(item.active?"Enabled":"Disabled")+" · "+item.version;
                }
            }catch(Exception){installed["error"]="Extension inventory unavailable";}
            return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{
                triggers=triggers,people=Privacy.People(),currentProfile=Privacy.Active,nextProfile=Privacy.Next,startupLog=diagnosis,engine=Updates.Engine,@checked=Updates.Checked,app=Updates.App,autoInstall=Updates.Auto,automatic=Updates.Automatic,backup=Recovery.Status,backups=Recovery.Enabled(root),
                extensions=installed,version=Distribution.Version,engineVersion=Privacy.Engine});
        }
        if(action=="default-apps"){
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps"){UseShellExecute=true});
        }
        else if(action=="engine-only")Updates.Check(true,true);
        else if(action=="check")Updates.Check(true);
        else if(action=="download")Updates.Download();
        else if(action=="backup-on"||action=="backup-off")Recovery.Toggle(root,action=="backup-on");
        else if(action=="install-on"||action=="install-off"){Updates.SetAuto(action=="install-on");if(Updates.Auto)Updates.Check(false);}
        else if(action=="on"||action=="off")Updates.Toggle(action=="on");
        else {
            string page=action=="privacy-settings"?"about:preferences#privacy":action=="search-settings"?"about:preferences#search":action=="general-settings"?"about:preferences#general":action=="addons"?"about:addons":action=="import"?"about:preferences#general-migrate":
                action=="downloads"?"about:downloads":action=="protections"?"about:protections":action=="support"?"about:support":action=="unloads"?"about:unloads":action=="processes"?"about:processes":null;
            if(action=="settings"||action=="commands"||action=="files"||action=="tools"||action=="layout")page=settingsUrl+"#"+action;
            if(page==null)return null;
            Process.Start(new ProcessStartInfo(engine,"-profile \""+Path.Combine(root,"profile")+"\" -new-tab "+page){UseShellExecute=false});
        }
        return "OK";
    }
    public class ExtensionData {public Addon[] addons {get;set;}}
    public class Addon {
        public string id {get;set;} public string version {get;set;} public string type {get;set;}
        public bool hidden {get;set;} public bool active {get;set;} public bool isSystem {get;set;}
    }
    bool Command(string action) {
        int id;
        if(action=="import"){
            using(var dialog=new OpenFileDialog{Multiselect=true,Filter="WAV audio|*.wav",InitialDirectory=clips,RestoreDirectory=true,Title="Choose Frocko sound pack clips"}){
                if(dialog.ShowDialog()!=DialogResult.OK)return false;
                try{SoundPack.Import(root,dialog.FileNames);}
                catch(Exception e){MessageBox.Show(e.Message,"Could not import WAVs");return false;}
            }
        }else if(action=="original")File.WriteAllText(Path.Combine(root,"soundpack.txt"),"");
        else if(action=="stop"){foreach(var v in voices)if(v!=null)v.Stop();}
        else if(action=="random")Scream();
        else if(action.StartsWith("clip:") && int.TryParse(action.Substring(5),out id) && id>=0 && id<names.Length)Play(names[id]);
        else if(action.StartsWith("set:")){
            var parts=action.Substring(4).Split(',');
            int m,v,f;
            if(parts.Length!=3 || !int.TryParse(parts[0],out m) || !int.TryParse(parts[1],out v) ||
               !int.TryParse(parts[2],out f) || m<0 || m>2 || v<0 || v>100 || f<0 || f>100)return false;
            File.WriteAllText(prefs,m+","+v+","+f);
            mode=m;volume=v;frequency=f;
            foreach(var voice in voices)if(voice!=null)voice.Volume=v/100.0;
        }else return false;
        return true;
    }
    public Scientist(string exe) {
        engine=exe;
        int[] settings={1,35,40};
        if(File.Exists(prefs)){
            var fields=File.ReadAllText(prefs).Split(',');
            for(int i=0;i<Math.Min(3,fields.Length);i++){
                int n;if(int.TryParse(fields[i],out n)&&n>=0&&n<=(i==0?2:100))settings[i]=n;
            }
        }
        mode=settings[0];volume=settings[1];frequency=settings[2];
        Application.ApplicationExit+=delegate{foreach(var v in voices)if(v!=null)v.Close();};
        powerTimer.Interval=eco?80:40;
        powerTimer.Tick+=delegate{
            if(!Power.Current.gestures && Power.Current.keys.All(k=>k==""))return;
            try{Power.Poll(h=>counts.ContainsKey(h),key=>Tools(key));}catch(System.ComponentModel.Win32Exception){}
        };
        powerTimer.Start();
        timer.Interval=300;timer.Tick+=delegate{Scan();};timer.Start();
        if(audibleTest)for(int i=0;i<voices.Length;i++){
            var player=voices[i]=new MediaPlayer();
            player.MediaEnded+=delegate{File.AppendAllText(Path.Combine(root,"events.txt"),"ended "+player.Source.Segments.Last()+Environment.NewLine);};
            player.MediaFailed+=delegate{File.AppendAllText(Path.Combine(root,"events.txt"),"audio failure"+Environment.NewLine);};
        }
        var handle=Handle;
    }
    static Stopwatch nextCheck;
    void Scan(){
        if(nextCheck!=null && nextCheck.Elapsed>=TimeSpan.FromHours(1)){
            nextCheck.Restart();
            Updates.Check(false);
        }
        if(scanning)return;
        // Only the UI thread owns counts. Zero means the tab count is unknown.
        bool trackTabs=SoundPack.TrackTabs(mode,names.Length,audit);
        timer.Interval=trackTabs || counts.Count==0 ? 300 : eco?3000:1200;
        var known=trackTabs ? null : new HashSet<IntPtr>(counts.Keys);
        scanning=true;
        ThreadPool.QueueUserWorkItem(delegate {
            var current=new Dictionary<IntPtr,int>();
            bool running=false;
            try{
                var ids=new HashSet<int>();
                foreach(var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(engine))){
                    using(proc)try{
                        if(proc.MainWindowHandle!=IntPtr.Zero && string.Equals(proc.MainModule.FileName,engine,StringComparison.OrdinalIgnoreCase))
                            ids.Add(proc.Id);
                    }catch(Exception){}
                }
                running=ids.Count>0;
                EnumWindows(delegate(IntPtr h,IntPtr data){
                    uint pid;GetWindowThreadProcessId(h,out pid);
                    if(!ids.Contains((int)pid)||!IsWindowVisible(h))return true;
                    try{
                        if(!trackTabs && known.Contains(h)){if(!Privacy.Native)Frocko.Brand(h);current[h]=0;return true;}
                        var window=AutomationElement.FromHandle(h);
                        var tabs=window.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"tabbrowser-tabs"));
                        if(tabs!=null){
                            Frocko.Brand(h);
                            if(!trackTabs){current[h]=0;return true;}
                            int n=tabs.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem)).Count;
                            if(n>0)current[h]=n;
                        }
                    }catch(Exception){}
                    return true;
                },IntPtr.Zero);
            }finally{
                if(!IsDisposed)BeginInvoke((Action)delegate{
                    scanning=false;
                    RecordStartup(current.Count>0);
                    if(running)ready=DateTime.Now.AddSeconds(8);
                    if(!running&&DateTime.Now>ready){Application.Exit();return;}
                    foreach(var entry in current){
                        int old;
                        if(counts.TryGetValue(entry.Key,out old)){
                            if(old==0 || entry.Value==0)continue;
                            if(mode>0 && triggers[2]=='1')for(int i=entry.Value;i<old;i++)Scream();
                            if(entry.Value>old && mode==2 && triggers[1]=='1')React("letsgo","yesletsgo","whatnext","alright");
                        }else if(counts.Count==0 && triggers[0]=='1')React("hello","greetings","goodtoseeyou");
                    }
                    if(audit && !counts.Values.SequenceEqual(current.Values)) File.AppendAllText(Path.Combine(root,"events.txt"),"tabs="+string.Join(",",current.Values)+Environment.NewLine);
                    counts=current;
                });
            }
        });
    }
    string Serve(bool board){
        string endpoint=Path.Combine(root,"sound-port.txt");
        int port=0;
        if(board && File.Exists(endpoint))int.TryParse(File.ReadAllText(endpoint),out port);
        var listener=new TcpListener(IPAddress.Loopback,port>=49152 && port<=65535?port:0);
        listener.ExclusiveAddressUse=true;
        try{listener.Start();}catch(SocketException){listener=new TcpListener(IPAddress.Loopback,0);}
        if(!listener.Server.IsBound)listener.Start();
        if(board)File.WriteAllText(endpoint,((IPEndPoint)listener.LocalEndpoint).Port.ToString());
        string host="127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port;
        string path=board?"/scientist":"/"+Guid.NewGuid().ToString("N");
        string nonce=Guid.NewGuid().ToString("N");
        string html=File.ReadAllText(Path.Combine(project,board?"Soundboard.html":"Welcome.html")).Replace("FROG_ICON","data:image/svg+xml;base64,"+Convert.ToBase64String(File.ReadAllBytes(Path.Combine(project,"chrome","frog.svg"))));
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                if(board){
                    var safe=names.Select(n=>"\""+System.Text.RegularExpressions.Regex.Replace(n,"[^a-zA-Z0-9_-]","")+"\"");
                    html=html.Replace("CLIP_LIST","["+string.Join(",",safe)+"]").Replace("NONCE",nonce);
                }
                html=html.Replace("FROCKO_VERSION",Distribution.Version).Replace("FROCKO_EDITION",Privacy.Native?"Native":Privacy.Esr?"ESR":"Release");
                bool saved=false;
                while(!saved){
                    try{
                        using(var client=listener.AcceptTcpClient()){
                            client.ReceiveTimeout=2000;client.SendTimeout=2000;
                            var stream=client.GetStream();
                            var headers=new StringBuilder();
                            while(headers.Length<8192){
                                int value=stream.ReadByte();if(value<0)break;
                                headers.Append((char)value);
                                if(value==10 && headers.ToString().EndsWith("\r\n\r\n"))break;
                            }
                            var lines=headers.ToString().Split(new[]{"\r\n"},StringSplitOptions.None);
                            if(!lines.Contains("Host: "+host)||!headers.ToString().EndsWith("\r\n\r\n"))continue;
                            bool settings=board && (lines[0]=="GET /settings HTTP/1.1" || lines[0]=="POST /settings HTTP/1.1");
                            string route=settings?"/settings":path;
                            string body=lines[0].StartsWith("POST ")?null:settings?Appearance.Page(nonce):board?html.Replace("SETTINGS",(string)Invoke((Func<string>)(()=>Settings))):html;
                            if(lines[0]=="POST "+route+" HTTP/1.1"){
                                if(!lines.Contains("Origin: http://"+host))continue;
                                string len=lines.FirstOrDefault(x=>x.StartsWith("Content-Length: "));
                                int n;if(len==null||!int.TryParse(len.Substring(16),out n)||n<0||n>(settings?131072:96))continue;
                                var bytes=new byte[n];int pos=0;
                                while(pos<n){int read=stream.Read(bytes,pos,n-pos);if(read==0)break;pos+=read;}
                                if(pos!=n)continue;
                                var form=Encoding.ASCII.GetString(bytes);
                                if(board){
                                    if(!lines.Any(line=>string.Equals(line,"X-Froggo: "+nonce,StringComparison.OrdinalIgnoreCase)))continue;
                                    if(settings && form.StartsWith("tool:")){
                                        try{body=Tools(form.Substring(5));}catch(Exception){continue;}
                                        if(body==null)continue;
                                    }else{
                                    if(settings ? !Appearance.Save(form) : !(bool)Invoke((Func<bool>)(()=>Command(form))))continue;
                                    body="OK";
                                    }
                                }else{
                                if(!Appearance.Welcome(form))continue;
                                var code=(form.Contains("dark=Y")?"Y":"N")+(form.Contains("badger=Y")?"Y":"N");
                                File.WriteAllText(choices,code+"\r\n",Encoding.ASCII);
                                saved=true;
                                body=html.Substring(0,html.IndexOf("<h1>"))+"<h1>Choices saved</h1><p>"+(code=="NN"?"uBlock Origin is included.":"Close Frocko and reopen it from its launcher to install your selections.")+"</p><p>You can close this tab.</p></main>";
                                }
                            }else if(lines[0]!="GET "+route+" HTTP/1.1")continue;
                            string type=lines[0].StartsWith("POST ") && board?"text/plain":"text/html";
                            var output=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nX-Content-Type-Options: nosniff\r\nContent-Type: "+type+"; charset=utf-8\r\nCache-Control: no-store\r\nContent-Security-Policy: default-src 'none'; script-src 'nonce-"+nonce+"'; connect-src 'self'; style-src 'unsafe-inline'; img-src data:; form-action 'self'; frame-ancestors 'none'\r\nReferrer-Policy: same-origin\r\nConnection: close\r\n\r\n"+body);
                            stream.Write(output,0,output.Length);
                        }
                    }catch(IOException){}catch(SocketException){}catch(InvalidOperationException){return;}catch(System.Reflection.TargetInvocationException){}
                }
            }finally{listener.Stop();}
        });
        return "http://"+host+path;
    }
    [STAThread] static void Main(string[] args){
        startup.Restart();
        Application.EnableVisualStyles();
        try {
        if(args.Length==1 && args[0]=="--about"){Frocko.About();return;}
        if(args.Length==1 && args[0]=="--recover"){Recovery.Restore(root);return;}
        if(args.Length==1 && args[0]=="--verify"){Distribution.VerifyDialog();return;}
        string link=Distribution.Link(args);
        string engine=Frocko.Prepare(link);
        if(engine==null)return;
        prepared=startup.ElapsedMilliseconds;
        var panel=new Scientist(engine);
        string boardUrl=panel.Serve(true);
        panel.settingsUrl=boardUrl.Replace("/scientist","/settings");
        string policy=Path.Combine(Path.GetDirectoryName(engine),"distribution","policies.json");
        Appearance.WriteChanged(policy,Frocko.Policy.Replace("BOARD_URL",boardUrl).Replace("CONFIG_URL",boardUrl.Replace("/scientist","/settings")));
        var page=audit?boardUrl:File.Exists(choices) && Array.IndexOf(args,"addons")<0?"about:newtab":panel.Serve(false);
        launched=startup.ElapsedMilliseconds;
        if(link!=null)page=(page=="about:newtab"?"":page+" ")+"\""+link+"\"";
        Process.Start(new ProcessStartInfo(engine,"-profile \""+Path.Combine(root,"profile")+"\" "+page+(audibleTest?" about:blank about:blank about:blank about:blank":audit?" about:blank":"")){UseShellExecute=false});


        Application.Run();
        Updates.Finish();
        }catch(Exception ex){MessageBox.Show(ex.Message,"Frocko startup",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}

