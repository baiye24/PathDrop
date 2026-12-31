using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

// The plugin package, portable binary and sign-in copy are stable entry points.
// All three delegate to the same verified, per-user release.
internal sealed class Release
{
    internal const string Repo = "https://github.com/baiye24/PathDrop/releases/";
    internal static readonly Version Current = new Version(
        Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
    private const string Settings = @"Software\PathDrop";
    private readonly string signed;
    private readonly string digest;
    internal readonly Version Version;
    internal readonly string FileName;

    private static object Read(string key) {
        using (var settings=Registry.CurrentUser.OpenSubKey(Settings))
            return settings==null ? null : settings.GetValue(key,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
    }
    private static void Save(string key,object value) {
        using (var settings=Registry.CurrentUser.CreateSubKey(Settings))
            settings.SetValue(key,value);
    }
    internal static bool Automatic {
        get { try { return !Object.Equals(Read("AutoUpdate"),0); } catch { return false; } }
        set { Save("AutoUpdate",value ? 1 : 0); }
    }
    internal static DateTime LastCheck {
        get {
            try { return DateTime.FromBinary(Convert.ToInt64(Read("LastCheckUtc"))); }
            catch { return DateTime.MinValue; }
        }
    }
    internal static void MarkChecked() {
        Save("LastCheckUtc",DateTime.UtcNow.ToBinary().ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
    internal static Release Active() {
        try {
            var data=Read("ActiveRelease") as string;
            if(String.IsNullOrEmpty(data)) return null;
            var next=new Release(data);
            return next.Version>Current ? next : null;
        } catch { return null; }
    }
    internal void Select() { Save("ActiveRelease",signed); }

    internal Release(string text) {
        var m=Regex.Match(text,@"\APathDrop-windows-x64\|([0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5})\|([0-9a-f]{64})\n([A-Za-z0-9+/=]{512})\n?\z",RegexOptions.CultureInvariant);
        if(!m.Success) throw new InvalidDataException("Invalid release metadata");
        using(var rsa=new RSACryptoServiceProvider())
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("PathDrop.UpdateKey.xml"))) {
            rsa.PersistKeyInCsp=false;
            rsa.FromXmlString(reader.ReadToEnd());
            if(rsa.KeySize!=3072 || !rsa.VerifyData(Encoding.ASCII.GetBytes(text.Substring(0,text.IndexOf('\n'))),
                CryptoConfig.MapNameToOID("SHA256"),Convert.FromBase64String(m.Groups[3].Value)))
                throw new CryptographicException("Invalid release signature");
        }
        signed=text;
        Version=new Version(m.Groups[1].Value);
        digest=m.Groups[2].Value;
        if(Version.ToString(3)!=m.Groups[1].Value) throw new InvalidDataException();
        FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PathDrop","updates",Version.ToString(3),"PathDrop.exe");
    }
    private void Verify(Stream data) {
        using(var hash=SHA256.Create()) {
            if(!String.Equals(BitConverter.ToString(hash.ComputeHash(data)).Replace("-",""),digest,
                StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Release hash mismatch");
        }
    }
    private static byte[] Fetch(string url,int limit) {
        var address=new Uri(url);
        for(int redirects=0;redirects<6;redirects++) {
            if(address.Scheme!="https" || !address.IsDefaultPort || address.UserInfo.Length!=0 ||
               !(address.Host=="github.com" || address.Host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Unexpected release host");
            var req=(HttpWebRequest)WebRequest.Create(address);
            req.UserAgent="PathDrop/"+Current.ToString(3);
            req.AllowAutoRedirect=false;
            req.UseDefaultCredentials=false;
            req.Timeout=20000;
            req.ReadWriteTimeout=20000;
            using(var response=(HttpWebResponse)req.GetResponse()) {
                int code=(int)response.StatusCode;
                if(code>=300 && code<400) {
                    address=new Uri(address,response.Headers["Location"]);
                    continue;
                }
                if(code!=200 || response.ContentLength>limit) throw new InvalidDataException();
                using(var input=response.GetResponseStream())
                using(var output=new MemoryStream()) {
                    byte[] buf=new byte[16384];
                    int n;
                    while((n=input.Read(buf,0,buf.Length))>0) {
                        if(output.Length+n>limit) throw new InvalidDataException();
                        output.Write(buf,0,n);
                    }
                    return output.ToArray();
                }
            }
        }
        throw new InvalidDataException("Too many redirects");
    }
    internal static Release Latest() {
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        return new Release(Encoding.ASCII.GetString(Fetch(Repo+"latest/download/PathDrop.update",4096)));
    }
    internal void Stage() {
        if(Version<=Current) throw new InvalidDataException("Not an upgrade");
        if(File.Exists(FileName)) {
            try { using(var existing=OpenVerified()) return; }
            catch(InvalidDataException) { }
        }
        byte[] data=Fetch(Repo+"download/v"+Version.ToString(3)+"/PathDrop.exe",16*1024*1024);
        using(var input=new MemoryStream(data)) Verify(input);
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                f.Write(data,0,data.Length);
                f.Flush(true);
            }
            if(File.Exists(FileName)) File.Replace(tmp,FileName,null);
            else File.Move(tmp,FileName);
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
    }
    private FileStream OpenVerified() {
        var stream=File.Open(FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        try {
            if(stream.Length>16*1024*1024) throw new InvalidDataException();
            Verify(stream);
            var info=FileVersionInfo.GetVersionInfo(FileName);
            if(info.ProductName!="PathDrop" || info.FileVersion!=Version.ToString(3)+".0")
                throw new InvalidDataException("Product/version mismatch");
            return stream;
        } catch { stream.Dispose(); throw; }
    }

    // Keep the current receiver alive while the next process initializes. Only
    // commit after the replacement owns a mutex handle and has initialized WPF.
    private const string EventPrefix=@"Local\PathDrop.Upgrade.";
    internal bool Transfer(bool quiet,bool paused,bool persist,Func<Action,bool> commit) {
        string id=Guid.NewGuid().ToString("N");
        try {
            using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,EventPrefix+id+".ready"))
            using(var go=new EventWaitHandle(false,EventResetMode.AutoReset,EventPrefix+id+".go"))
            using(var running=new EventWaitHandle(false,EventResetMode.AutoReset,EventPrefix+id+".running"))
            using(var finish=new EventWaitHandle(false,EventResetMode.AutoReset,EventPrefix+id+".finish"))
            using(var cancel=new EventWaitHandle(false,EventResetMode.ManualReset,EventPrefix+id+".cancel"))
            using(var locked=OpenVerified())
            using(var child=Process.Start(new ProcessStartInfo(FileName,"--handoff="+id+
                    (quiet?" --session":"")+(paused?" --paused":"")) {
                    UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(FileName) })) {
                bool handedOff=false;
                try {
                    if(!ready.WaitOne(12000) || child.HasExited) return false;
                    return commit(delegate {
                        if(child.HasExited || !go.Set() || !running.WaitOne(1500) || child.HasExited)
                            throw new InvalidOperationException();
                        if(persist) Select();
                        handedOff=finish.Set();
                    });
                } finally {
                    if(!handedOff) cancel.Set();
                }
            }
        } catch { return false; }
    }
    internal static bool Acknowledge(string id) {
        try {
            Guid unique;
            if(!Guid.TryParseExact(id,"N",out unique)) return false;
            using(var ready=EventWaitHandle.OpenExisting(EventPrefix+id+".ready"))
            using(var go=EventWaitHandle.OpenExisting(EventPrefix+id+".go"))
            using(var running=EventWaitHandle.OpenExisting(EventPrefix+id+".running"))
            using(var finish=EventWaitHandle.OpenExisting(EventPrefix+id+".finish"))
            using(var cancel=EventWaitHandle.OpenExisting(EventPrefix+id+".cancel")) {
                ready.Set();
                if(WaitHandle.WaitAny(new WaitHandle[]{cancel,go},20000)!=1) return false;
                running.Set();
                return WaitHandle.WaitAny(new WaitHandle[]{cancel,finish},10000)==1;
            }
        } catch { return false; }
    }
}
