using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;

public class Power {
    public class Space {public string name {get;set;} public string[] urls {get;set;}}
    public Space[] spaces {get;set;}
    public string[] keys {get;set;}
    public bool gestures {get;set;}
    public string[] allow {get;set;}
    public string[] block {get;set;}
    public Power(){
        spaces=new Space[0];keys=new[]{"","","",""};allow=block=new string[0];
    }
    static readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","power.bin");
    static readonly byte[] purpose=Encoding.UTF8.GetBytes("Frocko power preferences v1");
    internal static readonly string[] youtube={"https://www.youtube.com","https://youtube.com","https://m.youtube.com"};
    internal static Power Current=new Power();
    internal static string Error="";
    internal static string Url(string input,bool site){
        if(string.IsNullOrWhiteSpace(input)||input.Length>1500||input.Any(char.IsControl))throw new InvalidDataException();
        var uri=new Uri(Distribution.Link(new[]{"--url",input.Trim()}));
        if(site && (uri.PathAndQuery!="/" || uri.Fragment!="" ||
            youtube.Contains(uri.GetLeftPart(UriPartial.Authority))))throw new InvalidDataException();
        return site?uri.GetLeftPart(UriPartial.Authority):uri.AbsoluteUri;
    }
    internal static Power Parse(string text){
        var p=new JavaScriptSerializer().Deserialize<Power>(text);
        if(p.spaces.Length>12||p.keys.Length!=4||p.allow.Length+p.block.Length>80)throw new InvalidDataException();
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var space in p.spaces){
            space.name=space.name.Trim();
            if(space.name.Length<1||space.name.Length>40||space.name.Any(char.IsControl)||!names.Add(space.name)||
                space.urls.Length<1||space.urls.Length>16)throw new InvalidDataException();
            space.urls=space.urls.Select(s=>Url(s,false)).ToArray();
            if(space.urls.Sum(s=>s.Length)>24000)throw new InvalidDataException();
        }
        foreach(var key in p.keys){
            if(!new[]{"","commands","settings","unloads","processes","addons","files"}.Contains(key))
                throw new InvalidDataException();
        }
        p.allow=p.allow.Select(s=>Url(s,true)).ToArray();
        p.block=p.block.Select(s=>Url(s,true)).ToArray();
        if(p.allow.Intersect(p.block).Any())throw new InvalidDataException();
        return p;
    }
    internal static void Load(){
        if(!File.Exists(file))return;
        try{
            Current=Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),purpose,DataProtectionScope.CurrentUser)));
        }catch(Exception){Error="Power preferences could not be opened. Saving will replace them.";}
    }
    internal static void Save(string text){
        var next=Parse(text);
        var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(next)),purpose,DataProtectionScope.CurrentUser);
        var temp=file+"."+Guid.NewGuid().ToString("N");
        File.WriteAllBytes(temp,data);
        if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
        Current=next;Error="";
    }
    internal Dictionary<string,string[]> Audio(bool autoplay){
        var result=new Dictionary<string,string[]>();
        var yes=allow.Concat(autoplay?youtube:new string[0]).Distinct().ToArray();
        var no=block.Concat(autoplay?new string[0]:youtube).Distinct().ToArray();
        if(yes.Length>0)result["Allow"]=yes;
        if(no.Length>0)result["Block"]=no;
        return result;
    }
    internal string Tabs(int index){
        return string.Join(" ",spaces[index].urls.Select(s=>"-new-tab \""+s+"\""));
    }
    internal static int Direction(Point from,Point to){
        int x=to.X-from.X,y=to.Y-from.Y;
        if(Math.Abs(x)>=100 && Math.Abs(x)>2*Math.Abs(y))return x<0?1:2;
        if(Math.Abs(y)>=100 && Math.Abs(y)>2*Math.Abs(x))return y<0?3:5;
        return 0;
    }
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    static bool Down(int key){return GetAsyncKeyState(key)<0;}
    static IntPtr window;
    static Point start;
    static bool held,pressed;
    internal static void Poll(Func<IntPtr,bool> owned,Action<string> open){
        var h=GetForegroundWindow();
        if(h!=window || !owned(h)){
            window=h;held=pressed=false;return;
        }
        bool modifier=Down(0x11)&&Down(0x10);
        if(!modifier){
            if(held && Current.gestures){
                int command=Direction(start,Cursor.Position);
                IntPtr ignored;
                if(command!=0 && GetForegroundWindow()==h)
                    SendMessageTimeout(h,0x319,h,new IntPtr(command<<16),2,100,out ignored);
            }
            pressed=held=false;return;
        }
        if(pressed)return;
        for(int i=0;i<4;i++){
            if(Current.keys[i]!="" && Down(0x31+i)){
                pressed=true;held=false;open(Current.keys[i]);return;
            }
        }
        if(!held && Current.gestures){start=Cursor.Position;held=true;}
    }
}
