using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WindowsISODownloader;

internal sealed record UpdatePackageSpec(string Tag, string Architecture, string AssetName, long Size, string Sha256, string? Signature)
{
    internal Version Version => UpdateMetadata.ParseTag(Tag);
    internal bool SingleExe => Version >= new Version(3,6,16) && !AssetName.EndsWith("-IMZALI.zip",StringComparison.OrdinalIgnoreCase);
    internal void Validate(Version current, string architecture)
    {
        if (Version <= current || Architecture != architecture ||
            !UpdateMetadata.PackageNames(Architecture,Version).Contains(AssetName,StringComparer.OrdinalIgnoreCase) ||
            Size < 1_000_000 || Size > 300_000_000 ||
            Sha256.Length != 64 || !Sha256.All(Uri.IsHexDigit) ||
            (Signature != null && Signature.Length > 2048))
            throw new IOException("Invalid update package identity.");
    }
    // Fixed encoding, LF line endings and invariant integers: identical on the signing PC.
    internal byte[] SignedMessage() => Encoding.UTF8.GetBytes(string.Join("\n", new[]{
        "WID-UPDATE-V1", UpdateMetadata.Repository, Tag, Architecture, AssetName,
        Size.ToString(System.Globalization.CultureInfo.InvariantCulture), Sha256.ToLowerInvariant(), ""
    }));
}

internal sealed record UpdatePublicKey(string Modulus, string Exponent)
{
    internal bool IsConfigured => !string.IsNullOrEmpty(Modulus) || !string.IsNullOrEmpty(Exponent);
    internal static UpdatePublicKey Embedded()
    {
        using var stream = typeof(UpdatePublicKey).Assembly.GetManifestResourceStream("WindowsISODownloader.UpdateTrust.json")
            ?? throw new IOException("Update trust resource missing.");
        return JsonSerializer.Deserialize<UpdatePublicKey>(stream) ?? throw new IOException("Invalid update trust resource.");
    }
    internal void Verify(UpdatePackageSpec spec)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(spec.Signature))
            throw new IOException(UiText.T("UpdateSignatureRequired"));
        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters {
            Modulus = Convert.FromBase64String(Modulus), Exponent = Convert.FromBase64String(Exponent)
        });
        if (rsa.KeySize < 3072 || !rsa.VerifyData(spec.SignedMessage(),Convert.FromBase64String(spec.Signature),
                HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))
            throw new IOException(UiText.T("UpdateSignatureInvalid"));
    }
}

internal static class UpdatePackage
{
    internal const string ExeName = "Windows ISO Downloader.exe";
    internal static readonly string[] Files = { "Fido.ps1", "FIDO-LICENSE.txt", "INTER-OFL.txt", ExeName };
    internal static string ArchitectureName => RuntimeInformation.ProcessArchitecture switch
    {
        Architecture.X64 => "x64", Architecture.Arm64 => "arm64",
        _ => throw new IOException("Unsupported update architecture.")
    };
    internal static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
    internal static bool HashEquals(string a,string b) => string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    internal static void VerifyArchive(string path, UpdatePackageSpec spec, UpdatePublicKey key)
    {
        if (new FileInfo(path).Length != spec.Size || !HashEquals(HashFile(path), spec.Sha256))
            throw new IOException(UiText.T("Text_b20f17e588a2"));
        if (key.IsConfigured) key.Verify(spec); // Never downgrade to the certificate path for a configured key.
    }

    internal static Dictionary<string,string> VerifyAndExtract(string zip,string destination,UpdatePackageSpec spec,UpdatePublicKey key)
    {
        // Keep the verified archive locked against modification or deletion for
        // the complete hash/signature check AND bounded extraction.
        using var archiveLock=File.OpenRead(zip);
        VerifyArchive(zip,spec,key);
        Extract(zip,destination,spec.SingleExe);
        return (spec.SingleExe ? new[]{ExeName} : Files).ToDictionary(name=>name,name=>HashFile(Path.Combine(destination,name)),StringComparer.Ordinal);
    }
    internal static void Extract(string zip, string destination, bool singleExe=false)
    {
        Directory.CreateDirectory(destination);
        using var archive = ZipFile.OpenRead(zip);
        if (archive.Entries.Count > 1000) throw new IOException("Too many update archive entries.");
        if (singleExe && archive.Entries.Count(x=>!string.IsNullOrEmpty(x.Name))!=1) throw new IOException("Single EXE package contains unexpected files.");
        string? prefix = null;
        foreach (var name in (singleExe ? new[]{ExeName} : Files))
        {
            // Extract only from a single common folder and only into fixed local filenames.
            // Do not use ExtractToDirectory or an archive path as a destination.
            var matches = archive.Entries.Where(x => x.Name.Equals(name,StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1) throw new IOException("Missing or duplicate update file: "+name);
            var entry = matches[0];
            string entryPath = entry.FullName.Replace('\\','/');
            var pieces = entryPath.Split('/');
            if (pieces.Length > 2 || pieces.Any(x => x is "" or "." or ".." || x.Contains(':')) ||
                !pieces[^1].Equals(name,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Invalid update archive path.");
            string folder = pieces.Length == 1 ? "" : pieces[0];
            if (prefix != null && !prefix.Equals(folder,StringComparison.Ordinal)) throw new IOException("Mixed update folders.");
            prefix = folder;
            long maximum = name == ExeName ? 500_000_000 : 4_000_000;
            if (entry.Length <= 0 || entry.Length > maximum) throw new IOException("Invalid update file size: "+name);
            using var input = entry.Open();
            using var output = new FileStream(Path.Combine(destination,name),FileMode.CreateNew,FileAccess.Write,FileShare.None);
            var buffer = new byte[65536];
            long received = 0;
            int n;
            while ((n=input.Read(buffer)) != 0)
            {
                received += n;
                if (received > maximum || received > entry.Length) throw new IOException("Update entry exceeded declared size.");
                output.Write(buffer,0,n);
            }
            if (received != entry.Length) throw new IOException("Incomplete update entry.");
            output.Flush(true);
        }
    }
    internal static void VerifyExe(string path, UpdatePackageSpec spec)
    {
        using (var input = File.OpenRead(path))
        using (var reader = new BinaryReader(input))
        {
            if (input.Length < 1_000_000 || reader.ReadUInt16() != 0x5a4d) throw new IOException("Not a Windows executable.");
            input.Position = 0x3c;
            int pe = reader.ReadInt32();
            if (pe < 64 || pe > input.Length-6) throw new IOException("Invalid PE header.");
            input.Position = pe;
            if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != (spec.Architecture=="arm64"?0xaa64:0x8664))
                throw new IOException("Update executable architecture mismatch.");
        }
        string? text = FileVersionInfo.GetVersionInfo(path).ProductVersion?.Split('+')[0];
        if (!Version.TryParse(text,out var actual) || actual.Build < 0 || actual.Revision > 0 || actual.ToString(3) != spec.Version.ToString(3))
            throw new IOException(UiText.T("Error_99caeca7e0f4"));
    }

    // Existing certificate-based installs retain their original trust requirement.
    // The pinned release key is the alternative for locally built / unsigned EXEs.
    internal static async Task VerifyPublisherAsync(string current, string candidate, UpdatePublicKey key, CancellationToken token)
    {
        if (key.IsConfigured) return; // VerifyArchive has already checked the detached signature.
        string Esc(string path) => path.Replace("'","''");
        string code = "$ErrorActionPreference='Stop'; $a=Get-AuthenticodeSignature -LiteralPath '"+Esc(current)+
            "'; $b=Get-AuthenticodeSignature -LiteralPath '"+Esc(candidate)+
            "'; if($a.Status -ne 'Valid' -or $b.Status -ne 'Valid' -or $null -eq $a.SignerCertificate -or $null -eq $b.SignerCertificate -or $a.SignerCertificate.Thumbprint -ne $b.SignerCertificate.Thumbprint){exit 1}; exit 0";
        string powershell = Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe");
        var start = new ProcessStartInfo(powershell) { UseShellExecute=false, CreateNoWindow=true };
        foreach (var arg in new[]{"-NoProfile","-NonInteractive","-EncodedCommand",Convert.ToBase64String(Encoding.Unicode.GetBytes(code))})
            start.ArgumentList.Add(arg);
        using var process = Process.Start(start) ?? throw new IOException(UiText.T("UpdateSignatureRequired"));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch { if (!process.HasExited) process.Kill(); token.ThrowIfCancellationRequested(); throw new IOException(UiText.T("UpdateSignatureRequired")); }
        if (process.ExitCode != 0) throw new IOException(UiText.T("UpdateSignatureRequired"));
    }
}
