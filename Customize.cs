using System;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

static class Customize {
    // Vertical tabs, shortcuts, clock, bookmarks, right menu, custom colors, weather, light, panel and accent.
    internal const string Default="000000002b2a339ce582";
    internal static bool Valid(string s){return Regex.IsMatch(s,@"\A[01]{6}[0-5][0-4][a-f0-9]{12}([01]{2}[0-3][0-4]?)?\z");}
    static double Light(string panel){
        double l=0;
        for(int i=0;i<3;i++){
            double c=Convert.ToInt32(panel.Substring(2*i,2),16)/255.0;
            l+=new[]{0.2126,0.7152,0.0722}[i]*(c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4));
        }
        return l+.05;
    }
    internal static string[] Palette(string o){
        string panel=o.Substring(8,6),accent=o.Substring(14,6);
        double l=Light(panel),ratio=l/Light(accent);
        string text=l>Math.Sqrt(1.05*.05)?"000000":"ffffff";
        if(Math.Max(ratio,1/ratio)<4.5)accent=text;
        return new[]{"Custom",panel,panel,panel,panel,text,accent,"9"};
    }
    static string Pref(string key,bool enabled){
        return "\nuser_pref(\""+key+"\", "+(enabled?"true":"false")+");";
    }
    internal static string Layout(string o){
        const string at="browser.newtabpage.activity-stream.";
        var prefs=Pref("sidebar.verticalTabs",o[0]=='1');
        // Legacy configurations retain the engine defaults.
        string power=o.Length==20?"111":o.Substring(20);
        int minutes=new[]{5,10,30,60}[power[2]-'0'];
        prefs+=Pref("browser.tabs.splitView.enabled",power[0]=='1')
            +Pref("browser.tabs.unloadOnLowMemory",power[1]=='1')
            +Pref("browser.tabs.unloadTabInContextMenu",true)
            +"\nuser_pref(\"browser.tabs.min_inactive_duration_before_unload\", "+(minutes*60000)+");";
        if(o[0]=='1')prefs+=Pref("sidebar.revamp",true)+"\nuser_pref(\"sidebar.visibility\", \"expand-on-hover\");";
        prefs+=Pref(at+"feeds.topsites",o[1]=='1')+Pref(at+"feeds.section.highlights",o[3]=='1');
        if(o[3]=='1')prefs+=Pref(at+"section.highlights.includeBookmarks",true)+Pref(at+"section.highlights.includeVisited",false)+Pref(at+"section.highlights.includeDownloads",false);
        prefs+=Pref(at+"widgets.clocks.enabled",o[2]=='1');
        if(o[2]=='1')prefs+=Pref(at+"widgets.system.enabled",true)+Pref(at+"widgets.enabled",true)+Pref(at+"widgets.system.clocks.enabled",true);
        return prefs+"\n";
    }
    internal static void Wallpaper(string dir,string profile,string o,bool motion){
        var path=Path.Combine(profile,"chrome","userContent.css");
        var content=File.ReadAllText(Path.Combine(dir,"chrome","userContent.css"));
        var svg=File.ReadAllText(Path.Combine(dir,"chrome","Moonlit-Pond.svg")).Replace("\r\n","\n");
        int start=svg.IndexOf("<style>"),end=svg.IndexOf("</style>");
        if(!motion && start>=0 && end>start)svg=svg.Remove(start,end+8-start);
        int hat=o.Length>23?o[23]-'0':0;
        if(hat>=2 || (hat==0 && o[6]=='3'))
            svg=svg.Replace("</svg>",Costume(hat==0?DateTime.Now.Month:hat==4?12:hat==3?10:1)+"</svg>");
        svg=svg.Replace("</svg>",DynamicScene(o[6],o[7],DateTime.Now.Hour,motion)+"</svg>");
        const string marker="background-image: url(\"data:image/svg+xml;base64,";
        int pos=content.IndexOf(marker);
        if(pos<0){Appearance.WriteChanged(path,content);return;}
        pos+=marker.Length;
        Appearance.WriteChanged(path,content.Substring(0,pos)+Convert.ToBase64String(Encoding.UTF8.GetBytes(svg))+content.Substring(content.IndexOf('"',pos)));
    }
    internal static string Costume(int month){
        string hat=month==12?"<path fill='#c54b51' d='M-15 0 Q-2 -24 18 -8 Q9 -9 14 0Z'/><circle fill='white' cx='18' cy='-8' r='3'/><rect x='-16' y='-2' width='32' height='5' rx='2' fill='white'/>":
            month==10?"<path fill='#534376' d='M-18 1 H18 L10 -3 L0 -23 L-11 -3Z'/><path stroke='#ffa849' stroke-width='3' d='M-10 -4 H10'/>":
            "<path fill='#88b958' d='M0 0 Q-18 -1 -15 -13 Q0 -12 0 0 Q1 -14 14 -12 Q14 -2 0 0'/>";
        return "<g transform='translate(1077 795)'>"+hat+"</g>";
    }
    internal static string DynamicScene(char weather,char light,int hour,bool motion){
        string result="";
        if(light=='4'){
            if(motion){
                result="<rect width='1600' height='960' fill='#92dfed' opacity='0'><animate attributeName='opacity' values='0;.24;.24;0;0' dur='600s' repeatCount='indefinite'/><animate attributeName='fill' values='#92dfed;#92dfed;#ff955a;#ff955a;#92dfed' dur='600s' repeatCount='indefinite'/></rect>";
                light='0';
            }else light='3';
        }
        if(weather=='4'||weather=='5'){
            bool snow=weather=='5';
            var trees=new StringBuilder("<g fill='#102e34'>");
            for(int i=0;i<24;i++){
                int x=i<12?i*30:1600-(i-12)*30;
                trees.Append("<g transform='translate("+x+" 650) scale(1."+(i*7%10)+")'><path d='M-5 0v-27h-42l29-45h-20l38-82 38 82H18l29 45H5V0Z'/>");
                if(snow)trees.Append("<path fill='#c2e3ee' d='M0 -154l20 44-20-9-20 9Z'/>");
                trees.Append("</g>");
            }
            return result+trees.Append("</g>").ToString()+Scene(snow?'2':'1',light,hour);
        }
        if(weather!='3')return result+Scene(weather,light,hour);
        result+=Scene('0',light,hour);
        if(!motion)return result;
        foreach(char kind in "12"){
            string opacity=kind=='1'?"0;0;1;1;0;0;0":"0;0;0;0;0;1;0";
            result+="<g><animate attributeName='opacity' values='"+opacity+"' dur='180s' repeatCount='indefinite'/>"+Scene(kind,'0',hour)+"</g>";
        }
        return result;
    }
    internal static string Scene(char weather,char light,int hour){
        if(light=='3')light=hour>=7 && hour<17?'1':hour>=5 && hour<20?'2':'0';
        var scene=new StringBuilder();
        if(light!='0')scene.Append("<rect width='1600' height='960' fill='"+(light=='1'?"#92dfed":"#ff955a")+"' opacity='.24'/>");
        if(weather=='0')return scene.ToString();
        bool rain=weather=='1';
        var rnd=new Random(27);
        scene.Append("<g class='fall' style='--fall:"+(rain?"0.8s":"5s")+"' fill='#e1f7ff' opacity='.56'>");
        for(int i=0;i<220;i++){
            int x=rnd.Next(1650),y=rnd.Next(-120,960);
            scene.Append(rain?"<path stroke='#b4def9' d='M"+x+" "+y+"l-5 17'/>":"<circle cx='"+x+"' cy='"+y+"' r='"+rnd.Next(1,5)+"'/>");
        }
        return scene.Append("</g>").ToString();
    }
}
