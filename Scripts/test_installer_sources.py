"""Static contract check for the installer/project resource list.

The PowerShell test executes the actual copy functions on Windows. This test
does not execute PowerShell or compile C#.
"""
from pathlib import Path
from tempfile import TemporaryDirectory
import hashlib
import re
import shutil
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
source = root / "WindowsISODownloader"
script = (source / "Kurulum.ps1").read_text(encoding="utf-8-sig")
project = ET.parse(source / "WindowsISODownloader.csproj").getroot()
manifest_path = project.findtext("./PropertyGroup/ApplicationManifest")
assert manifest_path == "app.manifest"
explicit = re.search(r"\$required\s*=\s*@\((.*?)\)", script, flags=re.S)
assert explicit is not None
required = set(re.findall(r"'([^']+)'", explicit.group(1)))
assert manifest_path in required
for item in project.findall("./PropertyGroup/ApplicationIcon"):
    required.add(item.text.replace("\\", "/"))
for tag in ("Resource", "EmbeddedResource"):
    for item in project.findall(f"./ItemGroup/{tag}"):
        required.add(item.attrib["Include"].replace("\\", "/"))
extensions = re.search(r"\$_.Extension -in @\((.*?)\)", script, flags=re.S)
assert extensions is not None
extensions = set(re.findall(r"'([^']+)'", extensions.group(1)))
files = required | {p.name for p in source.iterdir() if p.is_file() and p.suffix in extensions}
files |= {p.relative_to(source).as_posix() for p in (source / "Assets").rglob("*") if p.is_file()}
assert {"app.manifest", "Assets/WindowsISODownloader.ico", "Fido.ps1", "Office-Kur.template.ps1", "Strings.resx"} <= files
assert "Copy-BuildSourceFiles -SourceRoot $Root -Destination $BuildRoot -Files $Files" in script
assert script.index("$sources = @(Get-BuildSourceFiles -SourceRoot $Root)") < script.index("$ok = Publish-App -Exe $exe -Files $sources")
assert script.index("Copy-BuildSourceFiles -SourceRoot $Root") < script.index("& $Exe publish $project")
for name in files:
    assert (source / name).is_file(), f"Missing packaged input: {name}"
with TemporaryDirectory(prefix="wid-installer-") as temp:
    staged = Path(temp) / "Bünyamin KAYA derleme"
    for name in files:
        dst = staged / name
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source / name, dst)
        assert hashlib.sha256(dst.read_bytes()).digest() == hashlib.sha256((source / name).read_bytes()).digest()
    assert ET.parse(staged / manifest_path).getroot().tag.endswith("assembly")
    assert "PerMonitorV2" in (staged / manifest_path).read_text(encoding="utf-8-sig")
workflow = (root / ".github/workflows/build-windows.yml").read_text(encoding="utf-8-sig")
assert "Tests/InstallerSourceRegression.ps1" in workflow
assert "dotnet publish $stagedProject" in workflow
print(f"PASS: installer manifest and {len(files)} required/selected files present; simulated staging with Turkish characters/spaces; original DPI manifest retained.")
