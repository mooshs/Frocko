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
        Updates.Toggle(false);Check(!Updates.Automatic);Updates.Toggle(true);Check(Updates.Automatic);
        Check(Updates.Parse("162.0")==Updates.Parse("162.0.0"));
        Reject(()=>Updates.Asset("v0.10.0"));Reject(()=>Updates.Asset("v0.12.0"));Reject(()=>Updates.Asset("v0.13.0/../x"));
        string name=Updates.Asset("v0.13.0"),part=Path.Combine(dir,"test.part");
        File.WriteAllText(part,"test");
        Updates.MarkInternet(part);
        using(var rsa=new RSACng()){
            rsa.FromXmlString(File.ReadAllText(Path.Combine(dir,"test-key.xml")));
            string hash=BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(part))).Replace("-","").ToLowerInvariant();
            File.WriteAllBytes(part+".sig",rsa.SignData(Encoding.UTF8.GetBytes(name+"\n"+hash),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
            Check(Distribution.VerifyAs(part,name,part+".sig")==hash);
            Reject(()=>Distribution.VerifyAs(part,Updates.Asset("v0.14.0"),part+".sig"));
            File.AppendAllText(part,"!");Reject(()=>Distribution.VerifyAs(part,name,part+".sig"));
            File.WriteAllBytes(part+".sig",new byte[2]);Reject(()=>Distribution.VerifyAs(part,name,part+".sig"));
        }
        Console.WriteLine("Encrypted snapshot round trip, exclusions, tampering, rotation, version, signed staging and downgrade checks passed");
    }
}
