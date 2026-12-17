using System;
using System.IO;

class TestDistribution {
    static void Reject(Action test){
        try {test();}
        catch(InvalidDataException){return;}
        catch(ArgumentException){return;}
        throw new Exception("Unexpected acceptance");
    }
    static void Main(string[] args){
        foreach(string s in new[]{"file:///C:/", "javascript:void(0)", "https://a:b@example.org", "https://example.org/\" -P", "about:config", "https://example.org/\n"})
            Reject(()=>Distribution.Link(new[]{"--url",s}));
        Reject(()=>Distribution.Link(new[]{"--url","https://example.org/","-P"}));
        if(Distribution.Link(new[]{"--url","https://example.org/a b"})!="https://example.org/a%20b")throw new Exception();
        string original=args[0], path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Path.GetFileName(original));
        Console.WriteLine(Distribution.Verify(original));
        Reject(()=>Distribution.Verify("Frocko-Setup-0.8.0-x64.exe"));
        File.Copy(original+".sig",path+".sig");
        File.WriteAllText(path,"altered");
        Reject(()=>Distribution.Verify(path));
        File.WriteAllBytes(path+".sig",new byte[1]);
        Reject(()=>Distribution.Verify(path));
        Console.WriteLine("URL, signature, tamper, truncation and downgrade tests passed");
    }
}
