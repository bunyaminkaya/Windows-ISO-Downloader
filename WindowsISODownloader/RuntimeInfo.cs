using System.Reflection;
using System.IO;
using System.Security.Cryptography;
namespace WindowsISODownloader;
internal static class RuntimeInfo
{
    internal static string Version => typeof(RuntimeInfo).Assembly.GetName().Version?.ToString(3) ?? "unknown";
    private static Stream Resource(string name) => typeof(RuntimeInfo).Assembly.GetManifestResourceStream("WindowsISODownloader."+name)
        ?? throw new IOException("Embedded resource missing: "+name);
    internal static string ReadLicense(string name)
    {
        if (name is not ("FIDO-LICENSE.txt" or "INTER-OFL.txt")) throw new ArgumentException("Unknown license.");
        using var reader=new StreamReader(Resource(name));
        return reader.ReadToEnd();
    }
    internal static void VerifyFido(string path)
    {
        UpdateTransaction.RequireRegularFile(path);
        using var embedded = Resource("Fido.ps1");
        using var external = File.OpenRead(path);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(embedded), SHA256.HashData(external)))
            throw new IOException(UiText.T("Text_19b2dd70dce6"));
    }
    internal static string GetFidoPath(string? localAppData=null)
    {
        // Never execute a script beside the portable executable or from an unverified cache.
        string baseDir=localAppData??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDir)) throw new IOException("Local application data unavailable.");
        UpdateTransaction.RequireSafeDirectory(baseDir);
        using var embedded=Resource("Fido.ps1");
        string hash=Convert.ToHexString(SHA256.HashData(embedded)).ToLowerInvariant();
        string dir=baseDir;
        foreach(string component in new[]{"WID","Runtime",Version,hash})
        {
            dir=Path.Combine(dir,component);
            Directory.CreateDirectory(dir);
            UpdateTransaction.RequireSafeDirectory(dir);
        }
        string path=Path.Combine(dir,"Fido.ps1");
        if (!File.Exists(path))
        {
            string temp=Path.Combine(dir,"fido-"+Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                using(var source=Resource("Fido.ps1"))
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                { source.CopyTo(output);output.Flush(true); }
                VerifyFido(temp);
                try { File.Move(temp,path,false); }
                catch(IOException) when(File.Exists(path)) { /* concurrent instance won */ }
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        VerifyFido(path); // corrupted cache fails closed; never execute changed bytes
        return path;
    }
}
