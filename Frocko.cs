using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Reflection;
[assembly:AssemblyTitle("Frocko")]
[assembly:AssemblyProduct("Frocko")]
[assembly:AssemblyVersion("0.17.0.0")]

static class Frocko {
    const string AppId="Frocko.Browser.Desktop";
    [StructLayout(LayoutKind.Sequential,Pack=4)]
    struct Key {
        public Guid fmt;
        public uint pid;
        public Key(uint n){fmt=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");pid=n;}
    }
    [StructLayout(LayoutKind.Explicit,Size=24)]
    struct Value {
        [FieldOffset(0)] public ushort type;
        [FieldOffset(8)] public IntPtr data;
    }
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Store {
        void GetCount(out uint count);
        void GetAt(uint index,out Key key);
        void GetValue(ref Key key,out Value value);
        void SetValue(ref Key key,ref Value value);
        void Commit();
    }
    [DllImport("shell32.dll",PreserveSig=false)]
    static extern void SHGetPropertyStoreForWindow(IntPtr h,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out Store store);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    internal static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("ole32.dll")]static extern int PropVariantClear(ref Value v);
    [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
    static readonly string exe=Application.ExecutablePath;
    static readonly string dir=Path.GetDirectoryName(exe);
    static readonly Icon large=new Icon(Path.Combine(dir,"frog.ico"),48,48);
    static readonly Icon small=new Icon(Path.Combine(dir,"frog.ico"),16,16);
    static readonly Dictionary<IntPtr,DateTime> applied=new Dictionary<IntPtr,DateTime>();
    static string Read(Store store,uint n){
        Key key=new Key(n);Value v;
        store.GetValue(ref key,out v);
        try{return v.type==31?Marshal.PtrToStringUni(v.data):"";}
        finally{PropVariantClear(ref v);}
    }
    static void Set(Store store,uint n,string s){
        Key key=new Key(n);
        Value v=new Value{type=31,data=Marshal.StringToCoTaskMemUni(s)};
        try{store.SetValue(ref key,ref v);}finally{PropVariantClear(ref v);}
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetWindowText(IntPtr h,System.Text.StringBuilder text,int count);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,string text,uint flags,uint timeout,out IntPtr result);
    internal static void Brand(IntPtr h){
        var caption=new System.Text.StringBuilder(2048);
        int length=GetWindowText(h,caption,caption.Capacity);
        string title=caption.ToString();
        const string suffix=" — Mozilla Firefox";
        if(length<2047 && (title=="Mozilla Firefox" || title.EndsWith(suffix,StringComparison.Ordinal))){
            IntPtr ignored;
            string brand=Privacy.Esr?"Frocko ESR":"Frocko";
            string branded=title=="Mozilla Firefox"?brand:title.Substring(0,title.Length-suffix.Length)+" — "+brand;
            SendMessageTimeout(h,12,IntPtr.Zero,branded,2,100,out ignored);
        }
        DateTime last;
        if(applied.TryGetValue(h,out last) && (DateTime.UtcNow-last).TotalSeconds<3)return;
        applied[h]=DateTime.UtcNow;
        IntPtr result;
        for(int i=0;i<2;i++){
            var handle=i==0?small.Handle:large.Handle;
            SendMessageTimeout(h,0x7f,(IntPtr)i,IntPtr.Zero,2,200,out result);
            if(result!=handle)SendMessageTimeout(h,0x80,(IntPtr)i,handle,2,200,out result);
        }
        var iid=typeof(Store).GUID;Store store=null;
        try{
            SHGetPropertyStoreForWindow(h,ref iid,out store);
            if(Read(store,5)!=AppId || Read(store,2)!="\""+exe+"\""){
                Set(store,2,"\""+exe+"\"");
                Set(store,3,exe+",0");
                Set(store,4,"Frocko");
                Set(store,5,AppId);
                store.Commit();
            }
            if(Environment.GetEnvironmentVariable("FROCKO_VERIFY")=="1"){
                SendMessageTimeout(h,0x7f,(IntPtr)1,IntPtr.Zero,2,200,out result);
                File.WriteAllText(Path.Combine(dir,"runtime","identity.txt"),Read(store,5)+"\n"+Read(store,2)+"\n"+Read(store,3)+"\n"+Read(store,4)+"\nIcon match: "+(result==large.Handle));
            }
        }catch(COMException e){
            if(Environment.GetEnvironmentVariable("FROCKO_VERIFY")=="1")File.WriteAllText(Path.Combine(dir,"runtime","identity.txt"),e.ToString());
        }finally{if(store!=null)Marshal.ReleaseComObject(store);}
    }
    static void Local(string path){
        if((File.Exists(path)||Directory.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Unexpected linked path: "+path);
    }
    static string EngineBinary(string root){
        Local(root);
        string binary=null;Version latest=new Version();
        foreach(string path in Directory.GetDirectories(root,"engine-*")){
            Version v;
            if(!Version.TryParse(Path.GetFileName(path).Substring(7),out v))continue;
            Local(path);
            var ready=Path.Combine(path,".ready");
            if(v<=latest || !File.Exists(ready))continue;
            Local(ready);
            var marker=File.ReadAllText(ready).Trim();
            var native=marker=="frocko-native";
            var candidate=Path.Combine(path,native?"frocko.exe":"firefox.exe");
            if(File.Exists(candidate)){
                latest=v;binary=candidate;
                Privacy.Channel=marker=="mozilla-esr"?"esr":marker=="mozilla-release"?"release":"";
            }
        }
        if(binary==null)throw new IOException("Missing Frocko engine. Keep Frocko.exe with its runtime folder.");
        Privacy.Native=Path.GetFileName(binary)=="frocko.exe";
        Local(binary);
        return binary;
    }
    internal static void About(){
        SetCurrentProcessExplicitAppUserModelID(AppId);
        try{
            var path=EngineBinary(Path.Combine(dir,"runtime"));
            Privacy.Engine=FileVersionInfo.GetVersionInfo(path).ProductVersion;
        }catch(IOException){Privacy.Engine="Unavailable";}
        using(var window=new Identity())Application.Run(window);
    }
    internal static string Policy;
    internal static string Prepare(string link){
        SetCurrentProcessExplicitAppUserModelID(AppId);
        string root=Privacy.Root,profile=Path.Combine(root,"profile");
        Local(root);Local(profile);
        string binary=EngineBinary(Privacy.Base);
        string engine=Path.GetDirectoryName(binary);
        foreach(string key in new[]{"APPDATA","LOCALAPPDATA","TEMP","TMP"}){
            string path=Path.Combine(root,key=="APPDATA"?"roaming":key=="LOCALAPPDATA"?"local":"temp");
            Local(path);Directory.CreateDirectory(path);Environment.SetEnvironmentVariable(key,path);
        }
        foreach(var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(binary))){
            using(proc)try{
                var h=proc.MainWindowHandle;
                if(h!=IntPtr.Zero && String.Equals(proc.MainModule.FileName,binary,StringComparison.OrdinalIgnoreCase)){
                    var active=Path.Combine(Privacy.Base,"running-profile.txt");
                    if(File.Exists(active) && File.ReadAllText(active)!=Privacy.Active)throw new IOException("Close all Frocko windows before switching profiles.");
                    if(IsIconic(h))ShowWindowAsync(h,9);
                    if(link!=null)Process.Start(new ProcessStartInfo(binary,"-profile \""+profile+"\" -new-tab \""+link+"\""){UseShellExecute=false});
                    SetForegroundWindow(h);return null;
                }
            }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
        }
        var marker=Path.Combine(Privacy.Base,"running-profile.txt");
        Local(marker);
        File.WriteAllText(marker,Privacy.Active);
        string chrome=Path.Combine(profile,"chrome"),dist=Path.Combine(engine,"distribution");
        foreach(string path in new[]{chrome,dist,Path.Combine(root,"scientist")}){Local(path);Directory.CreateDirectory(path);}
        string locker=Path.Combine(profile,"parent.lock");
        if(File.Exists(locker))File.Open(locker,FileMode.Open,FileAccess.ReadWrite,FileShare.None).Dispose();
        try{Recovery.Save(root,false);}catch(Exception){Recovery.Status="Snapshot failed · check disk space or profile size";}
        foreach(string file in new[]{@"chrome\userChrome.css",@"chrome\userContent.css",@"chrome\frog.svg","user.js"}){
            string target=Path.Combine(profile,file);Local(target);
        }
        Privacy.Engine=System.Net.WebUtility.HtmlEncode(FileVersionInfo.GetVersionInfo(binary).ProductVersion);
        Appearance.Apply(profile);
        string resume=Path.Combine(root,"resume-next");
        if(File.Exists(resume)){
            File.AppendAllText(Path.Combine(profile,"user.js"),"\nuser_pref(\"browser.sessionstore.resume_session_once\", true);\n");
            File.Delete(resume);
        }
        string choice=Path.Combine(root,"addon-choice.txt");
        string pick=File.Exists(choice)?File.ReadAllText(choice).Trim():"NN";
        if(!System.Text.RegularExpressions.Regex.IsMatch(pick,"^[YN]{2}$"))throw new IOException("Invalid extension choices.");
        var json=new JavaScriptSerializer();
        var cfg=json.Deserialize<Dictionary<string,Dictionary<string,object>>>(File.ReadAllText(Path.Combine(dir,"addons",pick+".json")));
        if(Privacy.Channel!="")cfg["policies"]["AppAutoUpdate"]=true;
        Power.Load();
        var autoplay=Power.Current.Audio(Appearance.YoutubeAutoplay);
        cfg["policies"]["Permissions"]=new{Autoplay=autoplay};
        cfg["policies"]["Bookmarks"]=new[]{new{Title="Frocko Settings",Placement="toolbar",URL="CONFIG_URL"},new{Title="Commands",Placement="toolbar",URL="CONFIG_URL#commands"},new{Title="Check download",Placement="toolbar",URL="CONFIG_URL#files"},new{Title="About Frocko",Placement="menu",URL="CONFIG_URL#about"}};
        string policy=Path.Combine(dist,"policies.json");Local(policy);
        Policy=json.Serialize(cfg);
        return binary;
    }
}
