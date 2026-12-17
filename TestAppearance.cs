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
        if(Privacy.Counts(profile)!="[1,0,0,0,0,0,5]")throw new Exception("Daily totals");
        Console.WriteLine("48 privacy combinations, migration, invalid input and seven-day totals passed");
        Console.WriteLine("Contrast checks and autoplay migration, off, invalid, on passed");
        Console.WriteLine("Nine unique themes, invalid inputs and name persistence passed");
    }
}

