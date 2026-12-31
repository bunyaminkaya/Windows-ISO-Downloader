"""Shared queue/UI contracts. Native WPF smoke test checks actual state transitions."""
from pathlib import Path
import xml.etree.ElementTree as ET
root = Path(__file__).resolve().parents[1]
src = root / "WindowsISODownloader"
x = "{http://schemas.microsoft.com/winfx/2006/xaml}"
def named(file):
    return {e.get(x+"Name"): e for e in ET.parse(src/file).iter() if e.get(x+"Name")}
main = named("MainWindow.xaml")
manager = named("DownloadManagerWindow.xaml")
assert main["DownloadsShortcutButton"].get("Click") == "DownloadsShortcutButton_Click"
assert main["CancelButton"].get("Click") == "CancelButton_Click"
assert manager["PauseButton"].get("Click") == "Pause_Click" and "ResumeButton" not in manager
main_code=(src/"MainWindow.xaml.cs").read_text(encoding="utf-8")
shared=(src/"MainWindow.ManagedDownloads.cs").read_text(encoding="utf-8")
queue=(src/"DownloadManagerWindow.xaml.cs").read_text(encoding="utf-8")
assert main_code.index("if (IsWindowsQueueProduct) { await StartManagedDownloadAsync(); return; }") < main_code.index("if (ManagedDownloadsBusy)")
assert "await manager.AddSelectedAsync(this)" in shared and "await AddSelectedAsync(this)" in queue
assert "EnqueueCaptured(selection, target" in queue
assert "ToggleJob(_trackedJob)" in main_code and "ToggleJob(job)" in queue
assert 'ManagedJobState.Paused => Label("Devam et", "Resume")' in queue
assert "job.State = ManagedJobState.Paused" in queue and "job.State = ManagedJobState.Queued" in queue
assert "DescribeDownloadFailure(ex)" in queue and "stage = T(" in queue
assert 'message.StartsWith(App.T("Text_8448a5a88cec")' in queue and "0x80070020u" in queue and "0x80070070u" in queue
assert "job.Selection" in queue and "File.Move(partial, job.Target, false)" in queue
assert "job.PropertyChanged += TrackedJobChanged" in shared
assert "ShowCompletedFile(job.Target, hash)" in shared
assert "windows || !busy" in shared
assert "Download another ISO" in shared
assert "job.State is ManagedJobState.Running or ManagedJobState.Stopping" in queue or "j.State is ManagedJobState.Running or ManagedJobState.Stopping" in queue
smoke=(root/"Tests/ViewportWpfSmoke/Program.cs").read_text(encoding="utf-8")
assert 'mainPause.RaiseEvent' in smoke and 'Main pause was displayed as cancellation' in smoke
cli=(src/"MainWindow.Cli.cs").read_text(encoding="utf-8")
assert 'if(probe)' in cli and 'DownloadSafety.OpenAsync(DownloadClient,file.Url,token,end:0)' in cli
assert 'DownloadManagerWindow.DescribeDownloadFailure(ex)' in cli
probe=(root/"ISO-INDIRME-TANI.ps1").read_text(encoding="utf-8-sig")
assert '--probe --json' in probe and "foreach ($product in @('win10','win11'))" in probe
assert 'DriveFormat' in probe and 'AvailableFreeSpace' in probe
print("PASS: main/manager shared ISO queue, visible shortcut, same pause/resume button, pinned job and safe destination/result contracts.")

assert manager["OfficialPageButton"].get("Click") == "OfficialPage_Click"
assert "MicrosoftLinkGate.RunAsync" in main_code and "MicrosoftLinkRejectedException.Detect(message)" in main_code
assert "ProviderRejected = ex is MicrosoftLinkRejectedException" in queue
assert "https://www.microsoft.com/" in queue and "restricted=ex is MicrosoftLinkRejectedException" in cli
assert "if ($result.restricted)" in probe and "Remaining probes skipped" in probe
assert probe.index("$job = [pscustomobject]") < probe.index("$p.WaitForExit(210000)") < probe.index("if ($result.restricted)")
fido=(src/"Fido.ps1").read_text(encoding="utf-8-sig")
assert "if ($r.Errors[0].Type -eq 9) { throw" in fido and "Sentinel marked this request as rejected" in fido
print("PASS: provider denial detected before normal retry; serialized link requests; explicit official-page action; sequential diagnostic stops after denial.")
