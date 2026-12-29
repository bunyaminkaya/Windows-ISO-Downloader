using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace WindowsISODownloader;

internal sealed record UpdatePlan(string Token, int ParentPid, long ParentStart, string Language, string OldHash, UpdatePackageSpec Package);

internal static class UpdateInstaller
{
    internal const string WorkerArg="--wid-update-worker";
    internal const string ReadyArg="--wid-update-ready";
    private const string StagePrefix=".wid-update-";
    private const string WorkerName="wid-update-worker.exe";
    private static string T(string tr,string en)=>UiText.Language=="en"?en:tr;
    internal static bool ValidToken(string token) => Guid.TryParseExact(token,"N",out var guid) && guid.ToString("N")==token;
    internal static string CurrentExe()
    {
        string current=Environment.ProcessPath??throw new IOException("Application path unavailable.");
        if (!Path.GetFileName(current).Equals(UpdatePackage.ExeName,StringComparison.OrdinalIgnoreCase))
            throw new IOException(UiText.T("UpdateInstallPath"));
        UpdateTransaction.RequireRegularFile(current);
        return Path.GetFullPath(current);
    }
    internal static bool InstallationLocked()
    {
        try
        {
            string? exe=Environment.ProcessPath;
            if (exe==null || !Path.GetFileName(exe).Equals(UpdatePackage.ExeName,StringComparison.OrdinalIgnoreCase)) return false;
            string path=Path.Combine(Path.GetDirectoryName(exe)!,".wid-update.lock");
            if (!File.Exists(path)) return false;
            UpdateTransaction.RequireRegularFile(path);
            using var probe=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.None);
            return false;
        }
        catch(IOException) { return true; }
        catch(UnauthorizedAccessException) { return false; }
    }
    internal static void RequireNoOtherInstance(string target)
    {
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(UpdatePackage.ExeName)))
        using (process)
        {
            if (process.Id==Environment.ProcessId || process.HasExited) continue;
            try
            {
                if (string.Equals(process.MainModule?.FileName,target,StringComparison.OrdinalIgnoreCase))
                    throw new IOException(T("Programın diğer açık pencerelerini kapatın.","Close other running instances of this installation."));
            }
            catch (InvalidOperationException) when (process.HasExited) { }
            catch (System.ComponentModel.Win32Exception) { throw new IOException(T("Başka bir program örneği doğrulanamadı; güncelleme durduruldu.","Another application instance could not be checked; update stopped.")); }
        }
    }
    internal static string CreateStage(string current,out string token)
    {
        using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())
            if (new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))
                throw new IOException(T("Güvenlik için programı yönetici olarak değil, normal kullanıcı olarak çalıştırın.","For safety, run the application as a normal user, not as administrator."));
        string root=Path.GetDirectoryName(current)!;
        UpdateTransaction.RequireSafeDirectory(root);
        var drive=new DriveInfo(Path.GetPathRoot(root)!);
        if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable) || !drive.DriveFormat.Equals("NTFS",StringComparison.OrdinalIgnoreCase))
            throw new IOException(UiText.T("UpdateInstallPath"));
        token=Guid.NewGuid().ToString("N");
        string stage=Path.Combine(root,StagePrefix+token);
        Directory.CreateDirectory(stage);
        UpdateTransaction.RequireSafeDirectory(stage);
        return stage;
    }
    internal static string StageFor(string token)
    {
        if (!ValidToken(token)) throw new IOException("Invalid update token.");
        string stage=Path.Combine(Path.GetDirectoryName(CurrentExe())!,StagePrefix+token);
        UpdateTransaction.RequireSafeDirectory(stage);
        return stage;
    }
    internal static UpdatePlan ReadPlan(string stage)
    {
        string path=Path.Combine(stage,"plan.json");
        UpdateTransaction.RequireRegularFile(path);
        if (new FileInfo(path).Length>32_768) throw new IOException("Invalid update plan.");
        var plan=JsonSerializer.Deserialize<UpdatePlan>(File.ReadAllText(path))??throw new IOException("Missing update plan.");
        if (!ValidToken(plan.Token) || Path.GetFileName(stage)!=StagePrefix+plan.Token ||
            plan.ParentPid<=0 || plan.ParentStart<=0 || plan.Language is not ("tr" or "en") ||
            plan.OldHash.Length!=64 || !plan.OldHash.All(Uri.IsHexDigit))
            throw new IOException("Invalid update plan.");
        return plan;
    }
    private static string Marker(string stage,string name)=>Path.Combine(stage,name);
    private static bool MatchesMarker(string stage,string name,string value)
    {
        try
        {
            string p=Marker(stage,name);
            UpdateTransaction.RequireRegularFile(p);
            if (new FileInfo(p).Length>1024) return false;
            return File.ReadAllText(p)==value;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    internal static async Task LaunchWorkerAsync(string current,string stage,UpdatePlan plan,CancellationToken cancellation)
    {
        string worker=Path.Combine(stage,WorkerName);
        await Task.Run(()=>UpdateTransaction.CopyDurable(current,worker),cancellation);
        if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(worker),plan.OldHash))
            throw new IOException("Updater copy verification failed.");
        UpdateTransaction.WriteNew(Marker(stage,"plan.json"),JsonSerializer.Serialize(plan));
        var start=new ProcessStartInfo(worker) { WorkingDirectory=stage,UseShellExecute=false };
        start.ArgumentList.Add(WorkerArg);
        using var process=Process.Start(start)??throw new IOException("Could not start updater.");
        try
        {
            var until=Stopwatch.StartNew();
            while (until.Elapsed<TimeSpan.FromSeconds(45))
            {
                cancellation.ThrowIfCancellationRequested();
                if (process.HasExited) throw new IOException("Updater stopped before handoff.");
                if (MatchesMarker(stage,"worker-ready",plan.Token)) return;
                await Task.Delay(150,cancellation);
            }
            throw new IOException("Updater did not acknowledge handoff.");
        }
        catch { try { if (!process.HasExited) { process.Kill(); await process.WaitForExitAsync(); } } catch {} throw; }
    }

    internal static async Task RunWorkerAsync()
    {
        string worker=Path.GetFullPath(Environment.ProcessPath??throw new IOException("Updater path unavailable."));
        string stage=Path.GetDirectoryName(worker)!;
        if (Path.GetFileName(worker)!=WorkerName || !Path.GetFileName(stage).StartsWith(StagePrefix,StringComparison.Ordinal))
            throw new IOException("Invalid updater location.");
        UpdateTransaction.RequireSafeDirectory(stage);
        UpdateTransaction.RequireRegularFile(worker);
        var plan=ReadPlan(stage);
        UiText.Language=plan.Language;
        plan.Package.Validate(new Version(RuntimeInfo.Version),UpdatePackage.ArchitectureName);
        string root=Path.GetDirectoryName(stage)!;
        string target=Path.Combine(root,UpdatePackage.ExeName);
        string zip=Path.Combine(stage,"package.zip");
        string payload=Path.Combine(stage,"payload");
        UpdateTransaction.RequireRegularFile(target);
        UpdateTransaction.RequireRegularFile(zip);
        if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(worker),plan.OldHash) ||
            !UpdatePackage.HashEquals(UpdatePackage.HashFile(target),plan.OldHash))
            throw new IOException("Installed version changed before handoff.");
        // Reserve the installation root across updater processes. Do not wait or
        // kill other updater instances; an occupied lock means no installation.
        string lockPath=Path.Combine(root,".wid-update.lock");
        if (File.Exists(lockPath)) UpdateTransaction.RequireRegularFile(lockPath);
        using var installLock=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        UpdateTransaction.WriteNew(Marker(stage,"worker-ready"),plan.Token);
        UpdateTransaction? transaction=null;
        Process? launched=null;
        bool committed=false, parentExited=false;
        try
        {
            await WaitForParentAsync(plan,target);
            parentExited=true;
            RequireNoOtherInstance(target);
            // Validate exact bytes again after the main process closes.
            var key=UpdatePublicKey.Embedded();
            var verifiedHashes=UpdatePackage.VerifyAndExtract(zip,payload,plan.Package,key);
            string candidate=Path.Combine(payload,UpdatePackage.ExeName);
            using(var candidateLock=File.OpenRead(candidate))
            {
                UpdatePackage.VerifyExe(candidate,plan.Package);
                await UpdatePackage.VerifyPublisherAsync(target,candidate,key,CancellationToken.None);
            }
            if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(target),plan.OldHash))
                throw new IOException("Installed version changed after shutdown.");
            transaction=UpdateTransaction.Prepare(root,stage,payload,verifiedHashes);
            transaction.Install();
            var start=new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=root};
            start.ArgumentList.Add(ReadyArg); start.ArgumentList.Add(plan.Token);
            launched=Process.Start(start)??throw new IOException("New version could not start.");
            string proof=plan.Token+":"+launched.Id;
            var timer=Stopwatch.StartNew();
            while (timer.Elapsed<TimeSpan.FromSeconds(100) && !launched.HasExited && !MatchesMarker(stage,"app-ready",proof))
                await Task.Delay(200);
            if (launched.HasExited || !MatchesMarker(stage,"app-ready",proof)) throw new IOException("New version did not report a healthy startup.");
            await Task.Delay(1800);
            if (launched.HasExited) throw new IOException("New version exited during startup.");
            UpdateTransaction.WriteNew(Marker(stage,"committed"),proof);
            committed=true;
        }
        catch (Exception ex)
        {
            // Only stop the new process that this updater itself launched.
            if (launched!=null && !launched.HasExited)
            {
                try { launched.Kill(); } catch(InvalidOperationException) when (launched.HasExited) { }
                await launched.WaitForExitAsync();
            }
            if (transaction!=null) transaction.Rollback();
            // Only restart the original after successful rollback and hash check.
            if (parentExited && UpdatePackage.HashEquals(UpdatePackage.HashFile(target),plan.OldHash))
            {
                installLock.Dispose(); // let the restored application start normally
                Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=root});
            }
            throw new IOException(T("Güncelleme tamamlanamadı; eski sürüm değiştirilmedi veya geri yüklendi.","Update failed; the old version was untouched or restored.")+"\n"+ex.Message+"\n"+stage,ex);
        }
        finally { launched?.Dispose(); }
        if (committed)
        {
            // Keep journal and verified original files as a recovery backup.
            // The worker cannot delete its running EXE; the new process cleans it.
            try { File.Delete(zip); Directory.Delete(payload); } catch {}
        }
    }
    private static async Task WaitForParentAsync(UpdatePlan plan,string target)
    {
        Process? parent=null;
        try { parent=Process.GetProcessById(plan.ParentPid); } catch(ArgumentException) { return; }
        using(parent)
        {
            try
            {
                if (parent.HasExited || parent.StartTime.ToUniversalTime().Ticks != plan.ParentStart) return;
                if (!string.Equals(parent.MainModule?.FileName,target,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Updater parent does not match application.");
                using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
                await parent.WaitForExitAsync(timeout.Token);
            }
            catch (InvalidOperationException) when (parent.HasExited) { }
            catch (System.ComponentModel.Win32Exception) when (parent.HasExited) { }
        }
    }
    internal static async Task CompleteStartupAsync(string token)
    {
        // No arbitrary filesystem argument is accepted; token identifies a sibling stage.
        string stage=StageFor(token);
        var plan=ReadPlan(stage);
        if (plan.Package.Version.ToString(3)!=RuntimeInfo.Version)
            throw new IOException("Startup version does not match update plan.");
        string current=CurrentExe();
        // The Fido source accompanying the new version must match its signed/embedded copy.
        RuntimeInfo.VerifyFido(RuntimeInfo.GetFidoPath());
        string proof=token+":"+Environment.ProcessId;
        UpdateTransaction.WriteNew(Marker(stage,"app-ready"),proof);
        var timer=Stopwatch.StartNew();
        while (timer.Elapsed<TimeSpan.FromSeconds(120))
        {
            if (MatchesMarker(stage,"committed",proof))
            {
                // Worker exits immediately after commit. Best-effort cleanup while
                // retaining the old verified executable and companion files in backup.
                _=Task.Run(async() =>
                {
                    for(int i=0;i<30;i++)
                    {
                        try
                        {
                            File.Delete(Path.Combine(stage,WorkerName));
                            LegacyPackageCleanup.ArchiveKnownFiles(Path.GetDirectoryName(current)!,stage);
                            return;
                        }
                        catch(IOException) {} catch(UnauthorizedAccessException) {}
                        await Task.Delay(500);
                    }
                });
                return;
            }
            await Task.Delay(200);
        }
        throw new IOException("Update commit did not complete. Recovery backup: "+stage);
    }
}
