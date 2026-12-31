"""Static contracts for the verified update flow; filesystem and RSA behavior are covered in C# fixtures."""
from pathlib import Path
import xml.etree.ElementTree as ET
import json
import base64
root=Path(__file__).resolve().parents[1]
src=root/"WindowsISODownloader"
read=lambda p:(src/p).read_text(encoding="utf-8-sig")
update=read("MainWindow.Updates.cs")
worker=read("UpdateInstaller.cs")
package=read("UpdatePackage.cs")
transaction=read("UpdateTransaction.cs")
metadata=read("UpdateMetadata.cs")
app=read("App.xaml.cs")
assert "Process.Start(new ProcessStartInfo(release.Page" not in update
assert "UpdateInstaller.LaunchWorkerAsync" in update and "Application.Current.Shutdown()" in update
assert update.index("UpdatePackage.VerifyAndExtract")<update.index("LaunchWorkerAsync")
assert update.index("VerifyPublisherAsync(current,candidate")<update.index("LaunchWorkerAsync")
assert "_updateHandoff=true" in update and "if (!_updateHandoff)" in update
assert "await WaitForParentAsync" in worker and worker.index("await WaitForParentAsync")<worker.index("transaction.Install()")
assert worker.index("VerifyAndExtract(zip,payload,plan.Package,key)")<worker.index("transaction.Install()")
assert "transaction.Rollback()" in worker and "app-ready" in worker and "committed" in worker
assert "RuntimeInfo.VerifyFido" in worker and "ContentRendered" in app
assert "window.IsEnabled=false" in app and "UpdateInstaller.InstallationLocked()" in app
assert "File.Replace(source,target,null,false)" in transaction
assert transaction.index('WriteNew(Path.Combine(stage,"journal.json")')<transaction.index("internal void Install()")
assert "File.Delete(target)" in transaction and "file.NewHash" in transaction
assert "UpdatePackage.Files" in transaction and "LocalApplicationData" not in transaction
assert "SHA256.HashData" in package and "rsa.VerifyData" in package and "rsa.KeySize < 3072" in package
assert "if (key.IsConfigured) key.Verify(spec)" in package and "Thumbprint" in package
assert "ExtractToDirectory(" not in package
assert "ExactAssetUrl" in metadata and "Duplicate release asset" in metadata
assert 'UpdateTrust.json' in read("WindowsISODownloader.csproj") and 'UpdateTrust.json' in read("Kurulum.ps1")
trust=json.loads(read("UpdateTrust.json"))
assert set(trust)=={"Modulus","Exponent"} and all(isinstance(v,str) for v in trust.values())
if trust["Modulus"] or trust["Exponent"]:
    modulus=base64.b64decode(trust["Modulus"],validate=True)
    exponent=base64.b64decode(trust["Exponent"],validate=True)
    assert int.from_bytes(modulus,"big").bit_length()>=3072 and int.from_bytes(modulus,"big")%2==1
    assert int.from_bytes(exponent,"big")>=3 and int.from_bytes(exponent,"big")%2==1
else:
    assert trust=={"Modulus":"","Exponent":""}
for key in ("UpdateDownloading","UpdateInstalling","UpdateCancelled","UpdateSignatureRequired","UpdateSignatureInvalid","UpdateInstallPath"):
    for lang in ("Strings.resx","Strings.en.resx"):
        assert any(n.get("name")==key and (n.findtext("value") or "").strip() for n in ET.parse(src/lang).iter("data"))
signer=(root/"YAYIN-PAKETINI-IMZALA.ps1").read_text(encoding="utf-8-sig")
bootstrap=(root/"YAYIN-ANAHTARI-OLUSTUR.ps1").read_text(encoding="utf-8-sig")
helper=(root/"PFX-YARDIMCI.ps1").read_text(encoding="utf-8-sig")
batch=(root/"DORT-PAKETI-IMZALA.ps1").read_text(encoding="utf-8-sig")
assert "Assert-WidSamePublic" in bootstrap and "Get-WidPfxPublic" in bootstrap
assert "New-SelfSignedCertificate" not in bootstrap and "WriteAllText" not in bootstrap
assert "EphemeralKeySet" in signer and "SignData" in signer and "WID-UPDATE-V1" in signer and ".sig" in signer
assert "RSASignaturePadding]::Pkcs1" in signer and "ExportParameters($false)" in signer
assert signer.index("Test-WidEmbeddedTrust")<signer.index("$key.SignData")
assert "EphemeralKeySet" in helper and "Test-WidEmbeddedTrust" in helper
assert "ExportParameters($true)" not in helper+signer+bootstrap and "New-SelfSignedCertificate" not in helper+signer+bootstrap
assert "$obsolete" in batch and "Assert-WidSamePublic" in batch and "-PfxPassword $password" in batch
assert "Read-Host 'Publisher PFX password' -AsSecureString" in batch
assert "Get-WidPrimaryPfx" in helper
assert "YAYIN-ANAHTARI" not in update # no key generation on end-user machines during update
assert "UpdateInstallerTests.Run()" in (root/"Tests/Program.cs").read_text(encoding="utf-8-sig")
print("PASS: trust anchor, download validation, worker handoff, bounded file transaction, backup/rollback, startup proof, cancellation and two-language messages.")
