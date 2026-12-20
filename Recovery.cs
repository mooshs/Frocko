using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Forms;

static class Recovery {
    static readonly byte[] context=Encoding.UTF8.GetBytes("Frocko recovery v1");
    static readonly string[] names={"appearance.txt","scientist.ini","addon-choice.txt","sessionstore.jsonlz4","bookmarks.jsonlz4"};
    const int limit=32*1024*1024;
    internal static string Status="No snapshot yet";
    static string Safe(string path){
        if((File.Exists(path)||Directory.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Linked recovery path");
        return path;
    }
    static string[] Slots(string root){
        string folder=Safe(Path.Combine(Safe(root),"recovery"));
        Directory.CreateDirectory(folder);
        return Enumerable.Range(0,7).Select(i=>Safe(Path.Combine(folder,"daily-"+i+".bin")))
            .OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    }
    static string[] Sources(string root){
        var profile=Safe(Path.Combine(root,"profile"));
        var sessions=Safe(Path.Combine(profile,"sessionstore-backups"));
        var bookmarks=Safe(Path.Combine(profile,"bookmarkbackups"));
        var session=new[]{Path.Combine(profile,names[3]),Path.Combine(sessions,"recovery.jsonlz4"),
            Path.Combine(sessions,"recovery.baklz4"),Path.Combine(sessions,"previous.jsonlz4")}
            .Where(path=>File.Exists(path) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0)
            .Where(path=>{long size=new FileInfo(path).Length;return size>0 && size<=limit;})
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        var bookmark=Directory.Exists(bookmarks)?Directory.GetFiles(bookmarks,"bookmarks-*.jsonlz4")
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault():null;
        return names.Take(3).Select(n=>Path.Combine(root,n)).Concat(new[]{session,bookmark}).ToArray();
    }
    static void Atomic(string path,byte[] data){
        string temp=path+"."+Guid.NewGuid().ToString("N");
        using(var f=File.Open(temp,FileMode.CreateNew,FileAccess.Write))f.Write(data,0,data.Length);
        if(File.Exists(Safe(path)))File.Replace(temp,path,null);
        else File.Move(temp,path);
    }
    internal static bool Enabled(string root){return !File.Exists(Path.Combine(root,"backup-off"));}
    internal static void Toggle(string root,bool enabled){
        string path=Safe(Path.Combine(root,"backup-off"));
        if(enabled)File.Delete(path);
        else using(File.Open(path,FileMode.OpenOrCreate,FileAccess.Write)){}
        Status=enabled?"Automatic snapshots enabled for next launch":"Automatic snapshots disabled · previous copies retained";
    }
    internal static void Save(string root,bool force){
        if(!force && !Enabled(root)){Status="Automatic snapshots disabled";return;}
        var slots=Slots(root);
        if(!force && File.Exists(slots[0]) && File.GetLastWriteTimeUtc(slots[0]).Date==DateTime.UtcNow.Date){
            Status="Daily snapshot saved today (UTC)";return;
        }
        using(var buffer=new MemoryStream())
        using(var writer=new BinaryWriter(buffer)){
            int count=0;
            foreach(var path in Sources(root)){
                if(!File.Exists(path)){writer.Write(0);continue;}
                var info=new FileInfo(Safe(path));
                if(info.Length+buffer.Length+24>limit)throw new IOException("Snapshot too large");
                byte[] bytes=File.ReadAllBytes(path);
                writer.Write(bytes.Length);writer.Write(bytes);
                if(bytes.Length>0)count++;
            }
            if(count==0){Status="New profile · nothing to save yet";return;}
            writer.Flush();
            Atomic(slots.Last(),ProtectedData.Protect(buffer.ToArray(),context,DataProtectionScope.CurrentUser));
            Status="Encrypted snapshot saved · "+count+" items";
        }
    }
    internal static byte[][] Read(string path){
        if(new FileInfo(Safe(path)).Length>limit+65536)throw new InvalidDataException();
        var data=ProtectedData.Unprotect(File.ReadAllBytes(path),context,DataProtectionScope.CurrentUser);
        using(var reader=new BinaryReader(new MemoryStream(data))){
            var result=new List<byte[]>();
            foreach(var name in names){
                int size=reader.ReadInt32();
                if(size<0||size>reader.BaseStream.Length-reader.BaseStream.Position)throw new InvalidDataException();
                result.Add(reader.ReadBytes(size));
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException();
            return result.ToArray();
        }
    }
    internal static void Apply(string root,byte[][] data,bool settings,bool tabs){
        string profile=Safe(Path.Combine(root,"profile"));
        using(var guard=File.Open(Safe(Path.Combine(profile,"parent.lock")),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            if(tabs && data[3].Length==0)throw new InvalidDataException("No saved tabs.");
            Save(root,true);
            if(settings)for(int i=0;i<3;i++){
                if(data[i].Length>0)Atomic(Path.Combine(root,names[i]),data[i]);
            }
            if(tabs){
                Atomic(Path.Combine(profile,names[3]),data[3]);
                Atomic(Path.Combine(root,"resume-next"),new byte[]{1});
            }
        }
    }
    internal static void Restore(string root){
        var slots=Slots(root).Where(File.Exists).ToArray();
        if(slots.Length==0)throw new IOException("No Frocko snapshots yet.");
        var profile=Safe(Path.Combine(root,"profile"));
        using(var form=new Form{Text="Frocko recovery",Width=490,Height=250,StartPosition=FormStartPosition.CenterScreen}){
            var list=new ComboBox{Left=20,Top=20,Width=430,DropDownStyle=ComboBoxStyle.DropDownList};
            foreach(string s in slots)list.Items.Add(File.GetLastWriteTime(s).ToString("F")+"  ·  "+Path.GetFileName(s));
            list.SelectedIndex=0;
            var settings=new CheckBox{Left=20,Top=58,Width=420,Text="Replace appearance, sound settings and extension choices"};
            var tabs=new CheckBox{Left=20,Top=88,Width=420,Text="Restore saved tabs on the next launch"};
            var marks=new CheckBox{Left=20,Top=118,Width=420,Text="Export bookmark backup to a local file (unencrypted)"};
            var ok=new Button{Left=300,Top=155,Width=150,Text="Review recovery",DialogResult=DialogResult.OK};
            form.Controls.AddRange(new Control[]{list,settings,tabs,marks,ok});
            if(form.ShowDialog()!=DialogResult.OK)return;
            var data=Read(slots[list.SelectedIndex]);
            var indices=Enumerable.Range(0,5).Where(i=>(i<3?settings.Checked:i==3?tabs.Checked:marks.Checked)).ToArray();
            if(indices.Length==0||indices.Any(i=>data[i].Length==0 && i>=3) || indices.All(i=>data[i].Length==0))
                throw new IOException("Select available items. This snapshot may lack tabs or bookmarks.");
            if(MessageBox.Show("A safety snapshot will be made before restoring settings or tabs, even if automatic backups are off.\nRecover these files?\n"+string.Join("\n",indices.Where(i=>data[i].Length>0).Select(i=>names[i]))+
                "\nClose all Frocko windows before continuing.","Frocko",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            if(settings.Checked||tabs.Checked)Apply(root,data,settings.Checked,tabs.Checked);
            if(marks.Checked){
                using(var dialog=new SaveFileDialog{InitialDirectory=root,FileName="bookmarks-"+DateTime.Today.ToString("yyyy-MM-dd")+".jsonlz4",Filter="Firefox bookmark backup|*.jsonlz4",OverwritePrompt=true}){
                    if(dialog.ShowDialog()!=DialogResult.OK)return;
                    Atomic(dialog.FileName,data[4]);
                }
            }
            MessageBox.Show("Recovery finished. Start Frocko to load restored settings. Import exported bookmarks through Library → Import and Backup → Restore.","Frocko");
        }
    }
}
