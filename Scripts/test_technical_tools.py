"""Structural checks; behavior requires .NET tests and real Windows hardware."""
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
src=root/"WindowsISODownloader"
x="{http://schemas.microsoft.com/winfx/2006/xaml}"
w="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
settings=ET.parse(src/"SettingsWindow.xaml")
button=next(e for e in settings.iter() if e.get(x+"Name")=="SystemToolsButton")
assert button.get("Click")=="SystemToolsButton_Click"
tools=ET.parse(src/"SystemToolsWindow.xaml")
assert tools.getroot().get("FontFamily")=="{StaticResource AppFont}"
assert len(list(tools.iter(w+"TabItem")))==2
logic=(src/"SystemToolsWindow.xaml.cs").read_text(encoding="utf-8-sig")
for e in tools.iter():
    for evt in ("Click","TextChanged"):
        if e.get(evt): assert "void "+e.get(evt)+"(" in logic, e.get(evt)
# Obsolete functionality must be removed, not merely hidden.
assert not (src/"UsbPreparation.cs").exists()
assert not (src/"IsoArchive.cs").exists()
assert all(name not in logic for name in ("UsbPreparation","IsoArchive","UsbWrite_Click","ArchiveMove_Click"))
assert {e.get(x+"Name") for e in tools.iter(w+"TabItem")}=={"IsoTab","CompatibilityTab"}
iso=(src/"IsoMetadata.cs").read_text(encoding="utf-8-sig")
assert "WIMGetImageInformation" in iso and "DtdProcessing.Prohibit" in iso
assert "-Access ReadOnly" in (src/"WindowsToolProcess.cs").read_text(encoding="utf-8-sig")
parallel=(src/"ParallelRangeDownload.cs").read_text(encoding="utf-8-sig")
assert all(s in parallel for s in ["Plan(total, 3)","Validator(r) == validator","range.Length == total","RandomAccess.WriteAsync","File.Move(temp, partial, false)"])
assert "bytesPerSecond == 0" in (src/"ResumableDownload.cs").read_text(encoding="utf-8-sig")
assert "TechnicalToolsTests.RunAsync()" in (root/"Tests/Program.cs").read_text(encoding="utf-8-sig")
print("PASS: new tools XAML/event bindings, WIM read-only metadata, validated parallel range integration.")
