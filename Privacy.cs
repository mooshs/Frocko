using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static class Privacy {
    // Tracking protection, link cleanup, global privacy control, container picker, WebRTC.
    internal const string Defaults="11100";
    internal static bool Valid(string value){return Regex.IsMatch(value,@"\A[01]{4}[012]\z");}
    internal static readonly string Base=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime");
    static string selected {get{return Path.Combine(Base,"next-profile.txt");}}
    static bool ValidName(string name){return Regex.IsMatch(name,@"\A[A-Za-z0-9][A-Za-z0-9 _-]{0,31}\z") && name==name.Trim();}
    static string Folder(string name){
        if(!ValidName(name))throw new InvalidDataException("Use a short profile name");
        string path=name=="Default"?Base:Path.Combine(Base,"person-"+name);
        if(Directory.Exists(path) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked profile");
        return path;
    }
    internal static string Next {get{return File.Exists(selected)?File.ReadAllText(selected):"Default";}}
    internal static readonly string Active=Next;
    internal static readonly string Root=Folder(Active);
    internal static string[] People(){
        var names=new System.Collections.Generic.List<string>{"Default"};
        foreach(var dir in Directory.GetDirectories(Base,"person-*")){
            var name=Path.GetFileName(dir).Substring(7);
            if(ValidName(name))names.Add(name);
        }
        return names.ToArray();
    }
    internal static void Manage(string verb,string name,string target){
        string path=Folder(name);
        if(verb=="switch" && Directory.Exists(path)){File.WriteAllText(selected,name);return;}
        if(string.Equals(name,"Default",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        if(verb=="new" && !Directory.Exists(path)){Directory.CreateDirectory(path);return;}
        if(string.Equals(name,Active,StringComparison.OrdinalIgnoreCase)||string.Equals(name,Next,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        if(verb=="rename" && !target.Equals("Default",StringComparison.OrdinalIgnoreCase)){Directory.Move(path,Folder(target));return;}
        if(verb=="archive"){Directory.Move(path,Path.Combine(Base,"archived-"+Guid.NewGuid().ToString("N")));return;}
        throw new InvalidDataException();
    }
    internal static bool Native {get;set;}
    internal static string Channel="";
    internal static bool Esr {get{return Channel=="esr";}}
    internal static string EngineName {get{return Native?"Frocko Gecko":Esr?"Mozilla Firefox ESR":"Mozilla Firefox";}}
    internal static string EngineHelp {get{return Native?"This local source build requires a rebuild for engine security updates.":"For engine updates, use Help → About Firefox in Frocko.";}}
    internal static string Engine="Unknown";
    internal static string Preferences(string bits){
        if(!Valid(bits))throw new ArgumentException("Invalid privacy options");
        var text=new StringBuilder();
        Action<string,bool> flag=(key,on)=>text.AppendLine("user_pref(\""+key+"\", "+(on?"true":"false")+");");
        flag("privacy.trackingprotection.enabled",bits[0]=='1');
        flag("privacy.trackingprotection.pbmode.enabled",true);
        flag("privacy.query_stripping.enabled",bits[1]=='1');
        flag("privacy.query_stripping.enabled.pbmode",bits[1]=='1');
        text.AppendLine("user_pref(\"privacy.query_stripping.strip_list\", \"utm_source utm_medium utm_campaign utm_term utm_content utm_id fbclid gclid dclid msclkid mc_cid mc_eid\");");
        flag("privacy.globalprivacycontrol.enabled",bits[2]=='1');
        flag("privacy.userContext.enabled",true);
        flag("privacy.userContext.ui.enabled",true);
        flag("privacy.userContext.newTabContainerOnLeftClick",bits[3]=='1');
        flag("media.peerconnection.enabled",bits[4]!='2');
        flag("media.peerconnection.ice.default_address_only",bits[4]!='0');
        flag("app.update.notifyDuringDownload",true);
        return Environment.NewLine+text;
    }

    // Read daily counts only. Never open places, cookies or extension storage.
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db,string sql,int size,out IntPtr stmt,IntPtr tail);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern long sqlite3_column_int64(IntPtr stmt,int column);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);
    internal static string Counts(string profile,int span=7,bool categories=false){
        if(span!=7 && span!=14)throw new ArgumentException();
        string path=Path.Combine(profile,"protections.sqlite");
        if(!File.Exists(path))return "null";
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        try{
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(path+"\0"),out db,1,IntPtr.Zero)!=0)return "null";
            string query="SELECT CAST(julianday(date('now'))-julianday(timestamp) AS INTEGER),sum(count) FROM events WHERE timestamp BETWEEN date('now','-"+(span-1)+" days') AND date('now') GROUP BY timestamp";
            // Gecko nsITrackingDBService IDs 0..7. Preserve new categories in Other.
            if(categories)query="SELECT CASE WHEN type BETWEEN 0 AND 7 THEN type ELSE 8 END,sum(count) FROM events WHERE timestamp BETWEEN date('now','-"+(span-1)+" days') AND date('now') GROUP BY 1";
            if(sqlite3_prepare_v2(db,query,-1,out stmt,IntPtr.Zero)!=0)return "null";
            long[] days=new long[categories?9:span];int rc;
            while((rc=sqlite3_step(stmt))==100){
                long age=sqlite3_column_int64(stmt,0);
                if(age>=0&&age<days.Length)days[categories?age:span-1-age]=sqlite3_column_int64(stmt,1);
            }
            return rc==101?"["+string.Join(",",days)+"]":"null";
        }catch(DllNotFoundException){return "null";}
        catch(EntryPointNotFoundException){return "null";}
        finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);if(db!=IntPtr.Zero)sqlite3_close(db);}
    }
}
