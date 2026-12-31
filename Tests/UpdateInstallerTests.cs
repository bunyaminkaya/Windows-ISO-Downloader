using System.IO.Compression;
using System.Security.Cryptography;
using WindowsISODownloader;

internal static class UpdateInstallerTests
{
    private static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
    private static void Reject(Action action,string message)
    {
        bool failed=false;
        try { action(); } catch (Exception ex) when (ex is IOException or ArgumentException or CryptographicException) { failed=true; }
        Check(failed,message);
    }
    internal static void Run()
    {
        string sandbox=Path.Combine(Path.GetTempPath(),"wid-update-fixture-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sandbox);
        try
        {
            // Real RSA signing/verification; no production key material.
            using var signer=RSA.Create(3072);
            var config=signer.ExportParameters(false);
            var publicKey=new UpdatePublicKey(Convert.ToBase64String(config.Modulus!),Convert.ToBase64String(config.Exponent!));
            var unsigned=new UpdatePackageSpec("v3.6.13","x64","Windows-ISO-Downloader-win-x64.zip",2_000_000,new string('a',64),null);
            unsigned.Validate(new Version(3,6,12),"x64");
            var signed=unsigned with { Signature=Convert.ToBase64String(signer.SignData(unsigned.SignedMessage(),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1)) };
            publicKey.Verify(signed);
            Reject(()=>publicKey.Verify(signed with { Sha256=new string('b',64) }),"Modified hash must fail signature");
            Reject(()=>publicKey.Verify(signed with { Architecture="arm64" }),"Modified architecture must fail signature");
            Reject(()=>publicKey.Verify(signed with { Tag="v3.6.14" }),"Modified tag must fail signature");
            Reject(()=>publicKey.Verify(signed with { AssetName="another.zip" }),"Modified asset name must fail signature");
            Reject(()=>publicKey.Verify(unsigned),"Missing signature must fail");
            Reject(()=>publicKey.Verify(signed with { Size=2_000_001 }),"Modified size must fail signature");
            string bytesPath=Path.Combine(sandbox,"signed-bytes.zip");
            File.WriteAllBytes(bytesPath,new byte[2_000_000]);
            var actualSpec=unsigned with { Sha256=UpdatePackage.HashFile(bytesPath) };
            actualSpec=actualSpec with { Signature=Convert.ToBase64String(signer.SignData(actualSpec.SignedMessage(),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1)) };
            UpdatePackage.VerifyArchive(bytesPath,actualSpec,publicKey);
            using(var changed=new FileStream(bytesPath,FileMode.Open,FileAccess.Write)){changed.WriteByte(1);}
            Reject(()=>UpdatePackage.VerifyArchive(bytesPath,actualSpec,publicKey),"Same-length altered package must fail SHA-256");
            Reject(()=>signed.Validate(new Version(3,6,13),"x64"),"Same version or downgrade must fail");
            Reject(()=>signed.Validate(new Version(3,6,12),"arm64"),"Wrong architecture must fail");
            // Duplicate/path traversal fixtures: extraction must reject before touching outside its folder.
            string bad=Path.Combine(sandbox,"bad.zip");
            using(var zip=ZipFile.Open(bad,ZipArchiveMode.Create))
            {
                foreach(var name in UpdatePackage.Files)
                {
                    var entry=zip.CreateEntry(name=="Fido.ps1"?"../"+name:"release/"+name);
                    using var writer=new StreamWriter(entry.Open()); writer.Write("fixture");
                }
            }
            Reject(()=>UpdatePackage.Extract(bad,Path.Combine(sandbox,"bad-extract")),"Traversal archive rejected");
            Check(!File.Exists(Path.Combine(sandbox,"Fido.ps1")),"No extraction into parent");
            string dup=Path.Combine(sandbox,"dup.zip");
            using(var zip=ZipFile.Open(dup,ZipArchiveMode.Create))
            {
                foreach(var name in UpdatePackage.Files.Append("Fido.ps1"))
                { using var writer=new StreamWriter(zip.CreateEntry("release/"+name).Open()); writer.Write("fixture"); }
            }
            Reject(()=>UpdatePackage.Extract(dup,Path.Combine(sandbox,"dup-extract")),"Duplicate executable/companion rejected");
            // Real file-system transaction: old exe, Fido/licences, missing companion, preserved user data.
            string root=Path.Combine(sandbox,"application"), stage=Path.Combine(root,"stage"), payload=Path.Combine(stage,"payload");
            Directory.CreateDirectory(payload);
            foreach(var name in UpdatePackage.Files)
            {
                if(name!="INTER-OFL.txt") File.WriteAllText(Path.Combine(root,name),"old "+name);
                File.WriteAllText(Path.Combine(payload,name),"new "+name);
            }
            File.WriteAllText(Path.Combine(root,"personal.iso"),"user file");
            var transaction=UpdateTransaction.Prepare(root,stage,payload);
            transaction.Install();
            Check(UpdatePackage.Files.All(name=>File.ReadAllText(Path.Combine(root,name))=="new "+name),"All fixed files installed");
            Check(File.ReadAllText(Path.Combine(root,"personal.iso"))=="user file","User file unchanged");
            transaction.Rollback();
            Check(UpdatePackage.Files.Where(n=>n!="INTER-OFL.txt").All(n=>File.ReadAllText(Path.Combine(root,n))=="old "+n),"All old files restored");
            Check(!File.Exists(Path.Combine(root,"INTER-OFL.txt")),"Only newly-created companion removed");
            Check(File.Exists(Path.Combine(transaction.BackupDirectory,UpdatePackage.ExeName)),"Recovery backup retained");
            // Inject a failure after the sidecars were already replaced.
            string stage2=Path.Combine(root,"stage2"), payload2=Path.Combine(stage2,"payload");
            Directory.CreateDirectory(payload2);
            foreach(var name in UpdatePackage.Files) File.WriteAllText(Path.Combine(payload2,name),"next "+name);
            var partial=UpdateTransaction.Prepare(root,stage2,payload2);
            File.WriteAllText(Path.Combine(payload2,UpdatePackage.ExeName),"tampered");
            Reject(partial.Install,"Tampered executable must fail mid-transaction");
            partial.Rollback();
            Check(File.ReadAllText(Path.Combine(root,"Fido.ps1"))=="old Fido.ps1","Partial replacement rolled back");
            Check(File.ReadAllText(Path.Combine(root,UpdatePackage.ExeName))=="old "+UpdatePackage.ExeName,"Original executable retained");
            Check(File.ReadAllText(Path.Combine(root,"personal.iso"))=="user file","User file survived rollback");
            // Single-file package extraction and update: no companion files created or overwritten.
            string clean=Path.Combine(sandbox,"clean.zip"), cleanPayload=Path.Combine(root,"stage3","payload");
            using(var archive=ZipFile.Open(clean,ZipArchiveMode.Create))
            { using var writer=new StreamWriter(archive.CreateEntry(UpdatePackage.ExeName).Open());writer.Write("single exe fixture"); }
            UpdatePackage.Extract(clean,cleanPayload,true);
            Check(Directory.GetFiles(cleanPayload).Length==1,"Clean archive contains only EXE");
            Reject(()=>UpdatePackage.Extract(dup,Path.Combine(sandbox,"bad-single"),true),"Extra files rejected from clean package");
            string only=Path.Combine(cleanPayload,UpdatePackage.ExeName);
            var onlyHashes=new Dictionary<string,string>{{UpdatePackage.ExeName,UpdatePackage.HashFile(only)}};
            var cleanTx=UpdateTransaction.Prepare(root,Path.GetDirectoryName(cleanPayload)!,cleanPayload,onlyHashes);
            cleanTx.Install();
            Check(File.ReadAllText(Path.Combine(root,UpdatePackage.ExeName))=="single exe fixture","Single exe replaced");
            Check(File.ReadAllText(Path.Combine(root,"Fido.ps1"))=="old Fido.ps1","Unowned sidecar preserved");
            cleanTx.Rollback();
            Check(File.ReadAllText(Path.Combine(root,UpdatePackage.ExeName))=="old "+UpdatePackage.ExeName,"Single exe rolled back");
            string cache=RuntimeInfo.GetFidoPath(sandbox);
            Check(File.Exists(cache) && cache.StartsWith(sandbox,StringComparison.Ordinal),"Embedded Fido extracted");
            Check(RuntimeInfo.GetFidoPath(sandbox)==cache,"Cache path deterministic");
            File.AppendAllText(cache,"corrupt");
            Reject(()=>RuntimeInfo.GetFidoPath(sandbox),"Tampered cached Fido rejected");
            Check(RuntimeInfo.ReadLicense("FIDO-LICENSE.txt").Contains("GNU GENERAL PUBLIC LICENSE"),"Fido license embedded");
            Check(RuntimeInfo.ReadLicense("INTER-OFL.txt").Contains("SIL OPEN FONT LICENSE"),"Inter license embedded");
            // Cleanup cannot remove user's modified files; only after commit.
            string stage4=Path.Combine(root,".wid-update-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage4);
            File.WriteAllText(Path.Combine(root,"CLI-KILAVUZ.md"),"user notes");
            File.WriteAllText(Path.Combine(stage4,"committed"),"fixture");
            LegacyPackageCleanup.ArchiveKnownFiles(root,stage4);
            Check(File.Exists(Path.Combine(root,"personal.iso")) && File.ReadAllText(Path.Combine(root,"CLI-KILAVUZ.md"))=="user notes","User files not touched");
            Check(File.ReadAllText(Path.Combine(root,"Fido.ps1"))=="old Fido.ps1","Unknown Fido not archived");
            // Test the historical allow-list against immutable historical bytes,
            // not today's embedded Fido (which changes as the resolver evolves).
            const string knownHash="07b0844f684b85dae2a7e3ca47a5a3911d9166f1a820a782eca8df27ece59edb";
            using var fixture=typeof(UpdateInstallerTests).Assembly.GetManifestResourceStream("WindowsISODownloader.Tests.Fido-Legacy-Verified.base64")
                ?? throw new InvalidOperationException("Verified legacy Fido fixture missing");
            using var reader=new StreamReader(fixture);
            byte[] legacyBytes=Convert.FromBase64String(reader.ReadToEnd());
            string legacyPath=Path.Combine(root,"Fido.ps1");
            string archivedPath=Path.Combine(stage4,"legacy-files","Fido.ps1");
            File.WriteAllBytes(legacyPath,legacyBytes);
            Check(UpdatePackage.HashFile(legacyPath).Equals(knownHash,StringComparison.OrdinalIgnoreCase),"Legacy fixture matches verified historical SHA-256");
            // An original file altered by the user is not a recognized sidecar.
            File.AppendAllText(legacyPath,"\n# user change");
            LegacyPackageCleanup.ArchiveKnownFiles(root,stage4);
            Check(File.Exists(legacyPath) && !File.Exists(archivedPath),"Modified legacy Fido preserved");
            File.WriteAllBytes(legacyPath,legacyBytes);
            string commitMarker=Path.Combine(stage4,"committed");
            File.Delete(commitMarker);
            LegacyPackageCleanup.ArchiveKnownFiles(root,stage4);
            Check(File.Exists(legacyPath) && !File.Exists(archivedPath),"Known Fido preserved before commit");
            File.WriteAllText(commitMarker,"fixture");
            LegacyPackageCleanup.ArchiveKnownFiles(root,stage4);
            Check(!File.Exists(legacyPath) && File.Exists(archivedPath),"Known Fido archived, not deleted");
            Check(File.ReadAllBytes(archivedPath).SequenceEqual(legacyBytes),"Archived Fido is byte-for-byte recoverable");
            File.WriteAllText(legacyPath,"new user file with the same name");
            LegacyPackageCleanup.ArchiveKnownFiles(root,stage4);
            Check(File.ReadAllText(legacyPath)=="new user file with the same name" && File.ReadAllBytes(archivedPath).SequenceEqual(legacyBytes),"Repeated cleanup preserves both user file and archived original");
            Console.WriteLine("PASS: fixed historical Fido fixture, pre-commit protection, modified file retention, and exact recoverable archive.");
            Console.WriteLine("PASS: RSA trust, identity, archive path constraints, exact backups, atomic file replacement, full and partial rollback.");
        }
        finally { Directory.Delete(sandbox,true); }
    }
}
