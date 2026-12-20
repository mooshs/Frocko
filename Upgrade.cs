using System;
using System.IO;
using System.Diagnostics;

class Upgrade {
    static void Check(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked path");
    }
    static void Copy(string source,string dest,bool top){
        Check(source);
        Directory.CreateDirectory(dest);
        foreach(string path in Directory.GetFileSystemEntries(source)){
            string name=Path.GetFileName(path);
            if(top && (name.StartsWith("engine-")||name.StartsWith("update-")||name=="auto-install"))continue;
            Check(path);
            var target=Path.Combine(dest,name);
            if(Directory.Exists(path))Copy(path,target,false);
            else File.Copy(path,target);
        }
    }
    static int Main(string[] args){
        try{
            string root=Path.GetFullPath(args[0]),runtime=Path.Combine(root,"runtime");
            if(!File.Exists(Path.Combine(root,"Frocko.exe")))return 0;
            Check(root);Check(runtime);
            var ver=FileVersionInfo.GetVersionInfo(Path.Combine(root,"Frocko.exe")).FileVersion;
            if(new Version(ver)>new Version("0.17.0.0"))return 2;
            if(!File.Exists(Path.Combine(runtime,"engine-162.0.1",".ready")))return 3;
            foreach(var p in Process.GetProcessesByName("frocko")){
                using(p)if(p.MainModule.FileName.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))return 4;
            }
            var suffix=Guid.NewGuid().ToString("N");
            string temp=root+".staging-"+suffix,backup=root+".previous-"+suffix;
            Copy(runtime,Path.Combine(temp,"runtime"),true);
            if(File.Exists(Path.Combine(root,"desktop.marker")))
                File.WriteAllText(Path.Combine(temp,"desktop.marker"),"");
            Directory.Move(root,backup);
            try{Directory.Move(temp,root);}
            catch{Directory.Move(backup,root);throw;}
            return 0;
        }catch(Exception){return 1;}
    }
}