using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

static class Distribution {
    internal const string Version="0.16.0";
    internal static string Link(string[] args){
        if(args.Length==0 || (args.Length==1 && args[0]=="addons"))return null;
        Uri u;
        if(args.Length!=2 || args[0]!="--url" || args[1].Length>8192 ||
           args[1].IndexOfAny(new[]{'"','\r','\n','\t','\\'})>=0 ||
           !Uri.TryCreate(args[1],UriKind.Absolute,out u) || (u.Scheme!="https" && u.Scheme!="http") ||
           u.Host.Length==0 || u.UserInfo.Length!=0)throw new ArgumentException("Expected one HTTP or HTTPS link.");
        return u.AbsoluteUri;
    }
    internal static string Verify(string path){
        return VerifyAs(path,Path.GetFileName(path),path+".sig");
    }
    internal static string VerifyAs(string path,string name,string signature){
        var match=System.Text.RegularExpressions.Regex.Match(name,@"\AFrocko-Setup-([0-9]+\.[0-9]+\.[0-9]+)-x64\.exe\z");
        if(!match.Success || new System.Version(match.Groups[1].Value)<new System.Version(Version))
            throw new InvalidDataException("Unexpected setup name or older version.");
        if(new FileInfo(signature).Length!=384)throw new InvalidDataException("Invalid signature length.");
        using(var stream=File.OpenRead(path))
        using(var sha=SHA256.Create())
        using(var rsa=new RSACng())
        using(var key=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("FrockoKey"))){
            string hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
            rsa.FromXmlString(key.ReadToEnd());
            if(!rsa.VerifyData(Encoding.UTF8.GetBytes(name+"\n"+hash),File.ReadAllBytes(signature),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))
                throw new InvalidDataException("Frocko signature verification failed. Do not run this installer.");
            return hash;
        }
    }
    internal static void VerifyDialog(){
        using(var dlg=new OpenFileDialog{Title="Verify Frocko installer with adjacent .sig",Filter="Frocko setup|Frocko-Setup-*-x64.exe"}){
            if(dlg.ShowDialog()==DialogResult.OK)
                MessageBox.Show("Frocko signature verified. SHA-256:\n"+Verify(dlg.FileName)+"\nNo installer was launched.","Frocko");
        }
    }
}
