using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class SoundPack {
    internal static bool TrackTabs(int mode,int clips,bool audit){
        return audit || (mode>0 && clips>0);
    }

    internal static string Active(string root){
        var marker=Path.Combine(root,"soundpack.txt");
        string name=File.Exists(marker)?File.ReadAllText(marker):"";
        if(Regex.IsMatch(name,@"\Apack-[a-f0-9]{32}\z") && Directory.Exists(Path.Combine(root,name)))
            return Path.Combine(root,name);
        return Path.Combine(root,"scientist");
    }
    internal static void Import(string root,string[] paths){
        if(paths.Length<1 || paths.Length>150)throw new InvalidDataException("Select 1 to 150 WAVs.");
        long total=0;
        var names=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string path in paths){
            var f=new FileInfo(path);
            if(!Regex.IsMatch(f.Name,@"\A[a-zA-Z0-9_-]{1,64}\.[wW][aA][vV]\z") ||
               !names.Add(f.Name) || (f.Attributes & FileAttributes.ReparsePoint)!=0 ||
               f.Length<44 || f.Length>8388608 || (total+=f.Length)>104857600)
                throw new InvalidDataException("Invalid name, duplicate, link or size.");
            using(var reader=new BinaryReader(File.OpenRead(path))){
                if(reader.ReadUInt32()!=0x46464952 || reader.ReadUInt32()!=f.Length-8 || reader.ReadUInt32()!=0x45564157)
                    throw new InvalidDataException("Expected RIFF/WAVE audio.");
            }
        }
        string id="pack-"+Guid.NewGuid().ToString("N");
        var folder=Directory.CreateDirectory(Path.Combine(root,id));
        foreach(string path in paths)File.Copy(path,Path.Combine(folder.FullName,Path.GetFileName(path)));
        File.WriteAllText(Path.Combine(root,"soundpack.txt"),id);
    }
}
