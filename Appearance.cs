using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

static class Appearance {
    static readonly string dir=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string file=Path.Combine(Privacy.Root,"appearance.txt");
    // Name, tab strip, toolbar, field, selection, text, accent, corner radius
    static readonly string[][] themes={
        new[]{"Modern Dark","1c1b22","2b2a33","1c1b22","41414c","dcdde5","9ce582","9"},
        new[]{"Modern Light","e4e9ed","f9fafb","e9eef1","d4e6df","142c26","17694b","9"},
        new[]{"Classic IE","b6c8de","e5e3d9","ffffff","fff6cf","102249","134e99","2"},
        new[]{"Windows 98","92999c","c0c0c0","ffffff","e5e5e5","101010","000080","0"},
        new[]{"Windows XP","154ea8","ece9d8","ffffff","fff9df","132d56","2456a6","5"},
        new[]{"Half-Life","1a1916","35332c","23221e","504939","ebd9b7","ffae38","1"},
        new[]{"Black Mesa","12171a","222b32","111820","344553","d2e1ec","ffa450","3"},
        new[]{"Midnight","0d1021","191e38","101329","333657","dcdcef","bbabff","10"},
        new[]{"Portal","092c42","103b52","092c42","205574","dcecf2","74e6ff","12"}
    };
    static string[] Read(){
        var a=File.Exists(file)?File.ReadAllText(file).Split('|'):new string[0];
        if(a.Length==5)a=a.Concat(new[]{"1"}).ToArray();
        if(a.Length==6)a=a.Concat(new[]{Privacy.Defaults}).ToArray();
        if(a.Length==7)a=a.Concat(new[]{Customize.Default}).ToArray();
        if(a.Length==8)a=a.Concat(new[]{"0"}).ToArray();
        if(a.Length==9)a=a.Concat(new[]{"00"}).ToArray();
        return Valid(a)?a:new[]{"0","1","1","Frocko","0","1",Privacy.Defaults,Customize.Default,"0","00"};
    }
    static bool Valid(string[] a){
        int i,n;
        return a.Length==10 && a[9].Length==2 && a[9].All(c=>c=='0'||c=='1') && (a[8]=="0"||a[8]=="1") && Customize.Valid(a[7]) && Privacy.Valid(a[6]) && (a[5]=="1"||a[5]=="0") && int.TryParse(a[0],out i) && i>=0 && i<themes.Length &&
            (a[1]=="0"||a[1]=="1") && (a[2]=="0"||a[2]=="1") &&
            a[3].Length>0 && a[3].Length<=24 && !a[3].Any(char.IsControl) &&
            int.TryParse(a[4],out n) && n>=0 && n<=9999;
    }
    internal static bool Save(string text){
        var fields=Uri.UnescapeDataString(text).Split('|');
        if(fields.Length==5)fields=fields.Concat(new[]{Read()[5]}).ToArray();
        if(fields.Length==6)fields=fields.Concat(new[]{Read()[6]}).ToArray();
        if(fields.Length==7)fields=fields.Concat(new[]{Read()[7]}).ToArray();
        if(fields.Length==8)fields=fields.Concat(new[]{Read()[8]}).ToArray();
        if(fields.Length==9)fields=fields.Concat(new[]{Read()[9]}).ToArray();
        if(!Valid(fields))return false;
        if(Encoding.UTF8.GetByteCount(text)>1024)return false;
        File.WriteAllText(file,string.Join("|",fields));
        return true;
    }
    internal static string Page(string nonce){
        var json=new JavaScriptSerializer();
        var pond=File.ReadAllText(Path.Combine(dir,"chrome","Moonlit-Pond.svg"));
        return File.ReadAllText(Path.Combine(dir,"Settings.html")).Replace("NONCE",nonce)
            .Replace("EVENT_CATEGORIES",Privacy.Counts(Path.Combine(Privacy.Root,"profile"),7,true))
            .Replace("DAILY_COUNTS",Privacy.Counts(Path.Combine(Privacy.Root,"profile"),14))
            .Replace("NATIVE_ONLY",Privacy.Native?"":"hidden").Replace("MOZ_CHANNEL",Privacy.Esr?"ESR":"stable")
            .Replace("ENGINE_VERSION",Privacy.Engine).Replace("ENGINE_NAME",Privacy.EngineName).Replace("ENGINE_HELP",Privacy.EngineHelp)
            .Replace("FROG_ICON","data:image/svg+xml;base64,"+Convert.ToBase64String(File.ReadAllBytes(Path.Combine(dir,"chrome","frog.svg"))))
            .Replace("POND_SCENE",pond).Replace("PALETTES",json.Serialize(themes))
            .Replace("CURRENT_STATE",json.Serialize(Read()).Replace("<",@"\u003c"));
    }
    internal static bool Welcome(string input){
        var m=System.Text.RegularExpressions.Regex.Match(input,@"\Atheme=([k0134])&privacy=([kdp])(?:&dark=Y)?(?:&badger=Y)?\z");
        if(!m.Success)return false;
        var a=Read();
        if(m.Groups[1].Value!="k"){
            a[0]=m.Groups[1].Value;
            a[7]=a[7].Remove(5,1).Insert(5,"0");
        }
        if(m.Groups[2].Value!="k")a[6]=m.Groups[2].Value=="d"?Privacy.Defaults:"11111";
        return Save(Uri.EscapeDataString(string.Join("|",a)));
    }
    internal static bool Eco {get{return Read()[9][1]=='1';}}
    internal static bool YoutubeAutoplay {get{return Read()[5]=="1";}}
    internal static void WriteChanged(string path,string content){
        var bytes=Encoding.UTF8.GetBytes(content);
        if(File.Exists(path) && new FileInfo(path).Length==bytes.Length && File.ReadAllBytes(path).SequenceEqual(bytes))return;
        File.WriteAllBytes(path,bytes);
    }
    internal static void Apply(string profile){
        WriteChanged(Path.Combine(profile,"chrome","frog.svg"),File.ReadAllText(Path.Combine(dir,"chrome","frog.svg")));
        var a=Read();var t=themes[int.Parse(a[0])];
        var o=a[7];
        if(o[5]=='1')t=Customize.Palette(o);
        var css=Path.Combine(profile,"chrome","userChrome.css");
        var baseCss=File.ReadAllText(Path.Combine(dir,"chrome","userChrome.css"));
        var props=new[]{"base","panel","field","hover","text","accent"};
        for(int i=0;i<props.Length;i++){
            string key="--fg-"+props[i]+": #";
            baseCss=baseCss.Replace(key+themes[0][i+1],key+t[i+1]);
        }
        if(o[0]=='1')baseCss=baseCss.Replace("#sidebar-button, ","");
        if(o[4]=='1')baseCss=baseCss.Replace("order: -10","order: 10");
        if(o[5]=='1')baseCss+="\n@-moz-document url(\"chrome://browser/content/browser.xhtml\"){.tabbrowser-tab[selected] .tab-background {outline:2px solid var(--fg-text)!important;} }";
        bool light=o[5]=='1'?t[5]=="000000":int.Parse(a[0])>=1 && int.Parse(a[0])<=4;
        string prefs=Path.Combine(profile,"user.js");
        var defaults=File.ReadAllText(Path.Combine(dir,"user.js"));
        if(light)defaults=defaults.Replace("browser.theme.toolbar-theme\", 0","browser.theme.toolbar-theme\", 1");
        baseCss=baseCss.Replace("/*SCHEME*/",light?"light":"dark")
            .Replace("/*STRIP*/",t[0]=="Windows XP"?"#f2f6ff":"var(--fg-text)")
            .Replace("/*MUTED*/",o[5]=='1'?"var(--fg-text)":light?"#414956":"#bdc6d0" );
        string saver=a[8]=="1" ? "true" : "false";
        bool eco=a[9][1]=='1';
        defaults+="\nuser_pref(\"frocko.sleep\", "+(a[9][0]=='1'?"true":"false")+");\n";
        WriteChanged(prefs,defaults+Privacy.Preferences(a[6])+Customize.Layout(o)
            +"\nuser_pref(\"browser.sessionstore.restore_pinned_tabs_on_demand\", "+saver+");\n");
        var radius=t[7];
        baseCss=baseCss.Replace("9px !important",radius+"px !important");
        if(int.Parse(radius)<6)baseCss=baseCss.Replace("16px !important",radius+"px !important").Replace("8px !important",radius+"px !important");
        if(t[0]=="Windows XP")baseCss+="\n#TabsToolbar {color:white!important;} .tabbrowser-tab[selected]{color:#132d56!important;}";
        if(t[0]=="Windows 98"||t[0]=="Classic IE")baseCss+="\n#nav-bar {border-block:2px outset #ddd!important;} #urlbar-background{border:2px inset #ccc!important;}";
        if(a[1]=="0")baseCss+="\n:root{--tab-min-height:40px!important;--toolbarbutton-inner-padding:10px!important;}";
        WriteChanged(css,baseCss);
        Customize.Wallpaper(dir,profile,o,!eco && a[2]=="1");
    }
}
