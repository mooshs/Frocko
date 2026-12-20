using System;
using System.IO;
using System.Collections.Generic;
class TestAppearance {
    static double Light(string color){
        double sum=0.05;
        for(int i=0;i<3;i++){
            double v=Convert.ToInt32(color.Substring(i*2,2),16)/255.0;
            sum+=new[]{0.2126,0.7152,0.0722}[i]*(v<=0.04045?v/12.92:Math.Pow((v+0.055)/1.055,2.4));
        }
        return sum;
    }
    static void Check(string text,string bg){
        double r=Light(text)/Light(bg);
        if(Math.Max(r,1/r)<4.5)throw new Exception("Poor contrast "+text+" on "+bg);
    }
    static void Main(){
        string path=AppDomain.CurrentDomain.BaseDirectory;
        if(!path.Contains(@"\preview\"))throw new Exception("Run in a disposable preview copy only.");
        string profile=Path.Combine(path,"runtime","test");
        Directory.CreateDirectory(Path.Combine(profile,"chrome"));
        string settings=Appearance.Page("identity-test");
        if(settings.Contains("FROG_ICON") || !settings.Contains("data:image/svg+xml;base64,") ||
            !settings.Contains("data-tool=\"about\""))throw new Exception("Missing Frocko identity");
        Privacy.Native=true;
        string forkPage=Appearance.Page("identity-test");
        if(!forkPage.Contains("Based on Mozilla Firefox") || !forkPage.Contains("Frocko Gecko") || forkPage.Contains("ENGINE_HELP") ||
           !forkPage.Contains("rebuild for engine security updates") || forkPage.Contains("Help → About Firefox"))
            throw new Exception("Invalid fork update instructions");
        Privacy.Native=false;
        var themes=new HashSet<string>();
        for(int i=0;i<9;i++){
            if(!Appearance.Save(i+"%7C1%7C1%7CPip%7C3"))throw new Exception("Save failed");
            foreach(var file in new[]{"userChrome.css","userContent.css"})
                File.Copy(Path.Combine(path,"chrome",file),Path.Combine(profile,"chrome",file),true);
            Appearance.Apply(profile);
            string css=File.ReadAllText(Path.Combine(profile,"chrome","userChrome.css"));
            themes.Add(css);
            var v=new Dictionary<string,string>();
            foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(css,@"--fg-([a-z]+): #([a-f0-9]{6})"))
                v[m.Groups[1].Value]=m.Groups[2].Value;
            foreach(string bg in new[]{"field","panel","hover"})Check(v["text"],v[bg]);
            Check(i==4?v["strip"]:v["text"],v["base"]);
            Check(v["accent"],v["hover"]);Check(v["accent"],v["panel"]);Check(v["muted"],v["field"]);
        }
        if(themes.Count!=9 || Appearance.Save("9|1|0|Pip|0") || Appearance.Save("2|1|1|Pip|-1"))
            throw new Exception("Palette or validation failed");
        if(!Appearance.Page("abc").Contains("Pip"))throw new Exception("Missing saved name");
        File.WriteAllText(Path.Combine(path,"runtime","appearance.txt"),"3|1|1|Pip|3");
        if(!Appearance.YoutubeAutoplay || !Appearance.Save("3|1|1|Pip|3|0") || Appearance.YoutubeAutoplay ||
          Appearance.Save("3|1|1|Pip|3|2") || !Appearance.Save("3|1|1|Pip|3|1") || !Appearance.YoutubeAutoplay)
            throw new Exception("Autoplay setting failure");
        if(!Appearance.Page("abc").Contains("11100"))throw new Exception("Privacy defaults lost");
        if(!Appearance.Save("3|1|1|Pip|3|1|11111") || Appearance.Save("3|1|1|Pip|3|1|11113") ||
            !Appearance.Save("2|1|1|Pip|4|0") || !Appearance.Page("abc").Contains("11111"))
            throw new Exception("Privacy settings persistence");
        for(int mask=0;mask<16;mask++)for(int rtc=0;rtc<3;rtc++){
            string bits=Convert.ToString(mask,2).PadLeft(4,'0')+rtc;
            var flags=Privacy.Preferences(bits);
            string[] names={"privacy.trackingprotection.enabled","privacy.query_stripping.enabled","privacy.globalprivacycontrol.enabled","privacy.userContext.newTabContainerOnLeftClick","media.peerconnection.enabled","media.peerconnection.ice.default_address_only"};
            for(int k=0;k<names.Length;k++){
                bool on=k<4?bits[k]=='1':k==4?rtc!=2:rtc!=0;
                if(!flags.Contains(names[k]+(char)34+", "+(on?"true":"false")))throw new Exception(bits+" "+names[k]);
            }
        }
        if(Privacy.Counts(profile,7,true)!="[1,0,0,0,0,0,0,2,3]")throw new Exception("Protection categories");
        if(Privacy.Counts(profile)!="[1,0,0,0,0,0,5]")throw new Exception("Daily totals");
        string option="11111113213431acf095";
        if(!Appearance.Save("0|1|1|Frocko|0|1|11100|"+option) ||
            Appearance.Save("0|1|1|Frocko|0|1|11100|"+option+";") ||
            !Appearance.Save("0|1|1|Frocko|0") || !Appearance.Page("abc").Contains(option))throw new Exception("Layout migration");
        File.WriteAllText(Path.Combine(profile,"user.js"),"");
        File.Copy(Path.Combine(path,"chrome","userChrome.css"),Path.Combine(profile,"chrome","userChrome.css"),true);
        Appearance.Apply(profile);
        string layout=File.ReadAllText(Path.Combine(profile,"user.js"));
        foreach(string pref in new[]{"sidebar.verticalTabs","feeds.topsites","widgets.clocks.enabled","section.highlights.includeBookmarks"})
            if(!layout.Contains(pref+"\", true"))throw new Exception(pref);
        if(!File.ReadAllText(Path.Combine(profile,"chrome","userChrome.css")).Contains("order: 10"))throw new Exception("Menu");
        foreach(var color in new[]{"ffffff","000000","777777","757575","aaaaaa"}){
            var palette=Customize.Palette("11111113"+color+color);
            Check(palette[5],color);Check(palette[6],color);
        }
        if(Customize.Scene('0','3',1)!="" || !Customize.Scene('1','3',12).Contains("92dfed") ||
            !Customize.Scene('2','3',18).Contains("<circle"))throw new Exception("Pond");
        if(settings.Contains("EVENT_CATEGORIES")||settings.Contains("DAILY_COUNTS")||
           !settings.Contains("Refresh totals"))throw new Exception("Unresolved dashboard markup");
        foreach(char sceneKind in "45")foreach(char hat in "01234"){
            string config019=option.Substring(0,6)+sceneKind+option.Substring(7)+"111"+hat;
            if(!Appearance.Save("0|1|1|Pip|0|1|11100|"+config019) || !Appearance.Page("abc").Contains(config019))
                throw new Exception("Weather/accessory persistence");
        }
        Console.WriteLine("Dashboard markup and ten weather/accessory combinations passed");
        if(!Customize.Layout(option).Contains("unload\", 600000"))throw new Exception("Legacy idle threshold");
        for(int i=0;i<4;i++){
            string power=option+"00"+i;
            if(!Appearance.Save("0|1|1|Pip|0|1|11100|"+power) || !Appearance.Page("abc").Contains(power))
                throw new Exception("Power settings persistence");
            string config=Customize.Layout(power);
            if(!config.Contains("splitView.enabled\", false") || !config.Contains("unloadOnLowMemory\", false") ||
               !config.Contains("unload\", "+new[]{300000,600000,1800000,3600000}[i]+");") ||
               Customize.Palette(power)[6]!=Customize.Palette(option)[6])throw new Exception("Power options");
        }
        if(Customize.Valid(option+"114")||Customize.Valid(option+"11"))throw new Exception("Invalid power settings");
        Console.WriteLine("Split view, tab memory, preference migration and palette isolation passed");
        var saverSettings="0|1|1|Frocko|0|1|11100|"+option;
        if(Appearance.Save(saverSettings+"|2") || !Appearance.Save(saverSettings+"|1") || !Appearance.Save(saverSettings))throw new Exception("Saver migration");
        foreach(var flag in new[]{"1","0"}){
            if(flag=="0" && !Appearance.Save(saverSettings+"|0"))throw new Exception("Saver reset");
            Appearance.Apply(profile);
            string prefs=File.ReadAllText(Path.Combine(profile,"user.js"));
            if(prefs.Contains("processPrelaunch") ||
               !prefs.Contains("restore_pinned_tabs_on_demand\", "+(flag=="1"?"true":"false")))throw new Exception("Saver prefs");
        }
        if(Privacy.Counts(profile,14)!="[0,0,0,0,0,0,99,1,0,0,0,0,0,5]")throw new Exception("Previous week");
        if(!Customize.Valid("000000342b2a339ce582") || Customize.Valid("000000352b2a339ce582"))throw new Exception("Weather flags");
        var scene=Customize.DynamicScene('3','4',10,true);
        var doc=new System.Xml.XmlDocument();
        foreach(var month in new[]{1,10,12})doc.LoadXml("<svg>"+Customize.Costume(month)+"</svg>");
        if(Customize.Costume(10)==Customize.Costume(12))throw new Exception("Seasonal costumes");
        foreach(char kind in "45")doc.LoadXml("<svg>"+Customize.DynamicScene(kind,'0',12,true)+"</svg>");
        if(!Customize.Valid(Customize.Default+"1114")||Customize.Valid(Customize.Default+"1115"))throw new Exception("Accessory bounds");
        doc.LoadXml("<svg>"+scene+"</svg>");
        if(!scene.Contains("600s")||!scene.Contains("180s")||Customize.DynamicScene('3','4',10,false).Contains("animate"))throw new Exception("Animation");
        if(Appearance.Save(saverSettings+"|1|12") || !Appearance.Save(saverSettings+"|0|11") || !Appearance.Save(saverSettings))throw new Exception("Migration");
        Appearance.Apply(profile);
        if(!Appearance.Eco || !File.ReadAllText(Path.Combine(profile,"user.js")).Contains("frocko.sleep\", true"))throw new Exception("Intelligence flags");
        Console.WriteLine("Privacy comparison, wallpaper XML, battery and sleeping tab settings passed");
        if(!Appearance.Welcome("theme=4&privacy=p&dark=Y") || Appearance.Welcome("theme=9&privacy=p") || !File.ReadAllText(Path.Combine(path,"runtime","appearance.txt")).StartsWith("4|"))throw new Exception("Welcome");
        var stamp=new DateTime(2020,1,1,0,0,0,DateTimeKind.Utc);
        Appearance.Apply(profile);
        var files=new[]{"user.js",@"chrome\userChrome.css",@"chrome\userContent.css",@"chrome\frog.svg"};
        foreach(var f in files)File.SetLastWriteTimeUtc(Path.Combine(profile,f),stamp);
        Appearance.Apply(profile);
        foreach(var f in files)if(File.GetLastWriteTimeUtc(Path.Combine(profile,f))!=stamp)throw new Exception("Redundant write "+f);
        File.WriteAllText(Path.Combine(profile,"user.js"),"stale");
        Appearance.Apply(profile);
        if(File.ReadAllText(Path.Combine(profile,"user.js"))=="stale")throw new Exception("Stale prefs");
        string sample=Path.Combine(profile,"scream01.wav");
        File.WriteAllBytes(sample,Convert.FromBase64String("UklGRiYAAABXQVZFZm10IBAAAAABAAEAQB8AAEAfAAABAAgAZGF0YQIAAACAgA=="));
        if(SoundPack.TrackTabs(0,82,false) || SoundPack.TrackTabs(1,0,false)
            || !SoundPack.TrackTabs(1,82,false) || !SoundPack.TrackTabs(2,82,false)
            || !SoundPack.TrackTabs(0,0,true))throw new Exception("Unexpected tab monitoring policy");
        SoundPack.Import(profile,new[]{sample});
        string pack=SoundPack.Active(profile);
        if(!File.Exists(Path.Combine(pack,"scream01.wav")))throw new Exception("Import");
        File.WriteAllText(sample,"bad");
        try{SoundPack.Import(profile,new[]{sample});throw new Exception("Accepted invalid WAV");}catch(InvalidDataException){}
        if(SoundPack.Active(profile)!=pack)throw new Exception("Lost pack");
        Console.WriteLine("Layout migration, widgets, custom contrast, pond and sound pack tests passed");
        Console.WriteLine("48 privacy combinations, migration, invalid input and seven-day totals passed");
        Console.WriteLine("Contrast checks and autoplay migration, off, invalid, on passed");
        Console.WriteLine("Nine unique themes, invalid inputs and name persistence passed");
    }
}

