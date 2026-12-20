using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Linq;

class TestReliability {
    static void Check(bool ok){if(!ok)throw new Exception("Regression");}
    static void Reject(Action action){
        try{action();}catch(InvalidDataException){return;}catch(CryptographicException){return;}
        throw new Exception("Unexpected acceptance");
    }
    static void Main(){
        string dir=AppDomain.CurrentDomain.BaseDirectory;
        if(!dir.Contains(@"\preview\"))throw new Exception("Use a disposable lab");
        string root=Directory.CreateDirectory(Path.Combine(dir,"runtime")).FullName;
        string profile=Directory.CreateDirectory(Path.Combine(root,"profile")).FullName;
        string bookmarks=Directory.CreateDirectory(Path.Combine(profile,"bookmarkbackups")).FullName;
        File.WriteAllText(Path.Combine(bookmarks,"bookmarks-test.jsonlz4"),"testbookmarks");
        File.WriteAllText(Path.Combine(profile,"sessionstore.jsonlz4"),"testsession");
        var backups=Directory.CreateDirectory(Path.Combine(profile,"sessionstore-backups")).FullName;
        var empty=Path.Combine(backups,"recovery.jsonlz4");
        File.WriteAllText(empty,"");
        File.SetLastWriteTimeUtc(empty,DateTime.UtcNow.AddMinutes(1));
        var day=DateTime.UtcNow.Date;
        Check(Updates.Due(true,false,day.AddDays(-1),day));
        Check(!Updates.Due(true,false,day,day) && !Updates.Due(true,true,day.AddDays(-1),day));
        Check(!Updates.Due(false,false,day.AddDays(-1),day));
        File.WriteAllText(Path.Combine(profile,"logins.json"),"exclude");
        File.WriteAllText(Path.Combine(root,"appearance.txt"),"testpalette");
        Recovery.Save(root,false);Recovery.Save(root,false);
        var folder=Path.Combine(root,"recovery");
        string slot=Directory.GetFiles(folder).Single();
        var data=Recovery.Read(slot);
        Check(data.Length==5 && Encoding.UTF8.GetString(data[3])=="testsession" &&
            Encoding.UTF8.GetString(data[4])=="testbookmarks" && !Encoding.UTF8.GetString(data.SelectMany(x=>x).ToArray()).Contains("exclude"));
        byte[] changed=File.ReadAllBytes(slot);
        Check(!Encoding.UTF8.GetString(changed).Contains("testpalette"));
        changed[changed.Length-1]^=1;File.WriteAllBytes(slot,changed);
        Reject(()=>Recovery.Read(slot));
        for(int i=0;i<9;i++)Recovery.Save(root,true);
        Check(Directory.GetFiles(folder).Length==7);
        Recovery.Toggle(root,false);
        Check(!Recovery.Enabled(root));
        File.WriteAllText(Path.Combine(root,"appearance.txt"),"changed");
        File.WriteAllText(Path.Combine(profile,"sessionstore.jsonlz4"),"changed tabs");
        using(var guard=File.Open(Path.Combine(profile,"parent.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            try{Recovery.Apply(root,data,true,true);throw new Exception("Lock ignored");}catch(IOException){}
        }
        Recovery.Apply(root,data,true,true);
        Check(File.ReadAllText(Path.Combine(root,"appearance.txt"))=="testpalette" &&
            File.ReadAllText(Path.Combine(profile,"sessionstore.jsonlz4"))=="testsession" && File.Exists(Path.Combine(root,"resume-next")));
        Recovery.Toggle(root,true);Check(Recovery.Enabled(root));
        var pref=new Power{gestures=true,keys=new[]{"commands","tools","layout","import"},
            spaces=new[]{new Power.Space{name="Research",urls=new[]{"https://example.org/a b","http://localhost:1234"}}},
            allow=new[]{"https://music.example.org/"},block=new[]{"https://news.example.org"}};
        var json=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(pref);
        Power.Save(json);Power.Current=new Power();Power.Load();
        var live=Power.Current;
        Check(live.keys[0]=="commands" && live.keys[1]=="tools" && live.keys[2]=="layout" && live.keys[3]=="import" && live.gestures && live.spaces[0].name=="Research");
        Check(live.Tabs(0)=="-new-tab \"https://example.org/a%20b\" -new-tab \"http://localhost:1234/\"");
        Check(live.Audio(true)["Allow"].Length==4 && live.Audio(false)["Block"].Length==4);
        Reject(()=>Power.Parse(json.Replace("commands","other")));
        Reject(()=>Power.Parse(json.Replace("music.example.org/","news.example.org")));
        Reject(()=>Power.Parse(json.Replace("music.example.org/","youtube.com")));
        Reject(()=>Power.Parse(json.Replace("music.example.org/","music.example.org/path")));
        foreach(var url in new[]{"javascript:alert(1)","file:///C:/","https://user:pass@example.org","https://example.org/\" -P"}){
            try{Power.Url(url,false);throw new Exception("Accepted invalid link");}catch(ArgumentException){}
        }
        var origin=new System.Drawing.Point(0,0);
        foreach(var d in new[]{new[]{-120,3,1},new[]{119,2,2},new[]{0,-150,3},new[]{0,130,5},new[]{15,10,0},new[]{150,155,0}})
            Check(Power.Direction(origin,new System.Drawing.Point(d[0],d[1]))==d[2]);
        Console.WriteLine("Workspace links, encrypted storage, shortcut actions, audio rules and gestures passed");
        Updates.Toggle(false);Check(!Updates.Automatic);Updates.Toggle(true);Check(Updates.Automatic);
        Check(Updates.Parse("162.0")==Updates.Parse("162.0.0"));
        Privacy.Native=true;
        Updates.SetAuto(true);Check(Updates.Auto);Updates.SetAuto(false);Check(!Updates.Auto);
        Privacy.Manage("new","Study","");
        Privacy.Manage("rename","Study","Work");
        Privacy.Manage("switch","Work","");
        Check(Privacy.Next=="Work" && Privacy.Active=="Default");
        Reject(()=>Privacy.Manage("archive","Work",""));
        Privacy.Manage("switch","Default","");
        Privacy.Manage("archive","Work","");
        Reject(()=>Privacy.Manage("new","../outside",""));
        Check(Privacy.People().Length==1);
        Console.WriteLine("Profile creation, selection, archive, traversal and auto-update opt-in passed");
        Privacy.Engine="162.0.1";
        Check(Updates.Describe(new Version(162,0,2)).Contains("Newer upstream"));
        Check(Updates.Describe(new Version(162,0,1)).Contains("matches"));
        Check(Updates.Describe(new Version(162,0,0)).Contains("ahead"));
        Privacy.Native=false;
        Privacy.Channel="esr";
        Privacy.Engine="153.8.0esr";
        Check(Updates.Describe(Updates.Parse(Updates.MozillaVersion("153.9.0esr"))).Contains("Mozilla ESR"));
        Privacy.Channel="";
        Check(Updates.MozillaVersion("153.9.0esr")=="153.9.0esr");
        Reject(()=>Updates.Asset("v0.10.0"));Reject(()=>Updates.Asset("v0.19.0"));Reject(()=>Updates.Asset("v0.20.0/../x"));
        string name=Updates.Asset("v0.20.0"),part=Path.Combine(dir,"test.part");
        File.WriteAllText(part,"test");
        Updates.MarkInternet(part);
        using(var rsa=new RSACng()){
            rsa.FromXmlString(File.ReadAllText(Path.Combine(dir,"test-key.xml")));
            string hash=BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(part))).Replace("-","").ToLowerInvariant();
            File.WriteAllBytes(part+".sig",rsa.SignData(Encoding.UTF8.GetBytes(name+"\n"+hash),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
            Check(Distribution.VerifyAs(part,name,part+".sig")==hash);
            Reject(()=>Distribution.VerifyAs(part,Updates.Asset("v0.21.0"),part+".sig"));
            string fixture=Path.Combine(Directory.CreateDirectory(Path.Combine(dir,"fixture")).FullName,name);
            File.Copy(part,fixture);File.Copy(part+".sig",fixture+".sig");
            File.AppendAllText(part,"!");Reject(()=>Distribution.VerifyAs(part,name,part+".sig"));
            File.WriteAllBytes(part+".sig",new byte[2]);Reject(()=>Distribution.VerifyAs(part,name,part+".sig"));
        }
        Console.WriteLine("Encrypted snapshot round trip, exclusions, tampering, rotation, version, signed staging and downgrade checks passed");
    }
}
