using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows;

namespace WindowsISODownloader;
public partial class MainWindow
{
    private AvailableUpdate? _availableUpdate;
    private bool _checkingUpdate, _installingUpdate, _updateHandoff;
    private CancellationTokenSource? _updateCancellation;
    private int? _updatePercent;
    private long _nextUpdateCheck;
    private string? _updateCheckError;
    internal bool UpdateInstallBusy => _installingUpdate;
    private bool OtherOperationsBusy => _cancel!=null || _resultActions>0 || ManagedDownloadsBusy;
    private Window UpdateOwner => _settingsWindow is { IsVisible:true } settings ? settings : this;

    private async Task CheckUpdateMetadataAsync(bool manual)
    {
        if (_checkingUpdate) return;
        // Coalesce the startup check and repeated button presses. A failed check
        // never becomes a "current version" result.
        if (Environment.TickCount64 < _nextUpdateCheck)
        {
            if (manual && _updateCheckError != null) SetUpdateStatus(_updateCheckError);
            else if (manual && _availableUpdate == null) SetUpdateStatus("Text_1a24cc9dedd3");
            return;
        }
        _checkingUpdate=true; RefreshSettingsState();
        try
        {
            _availableUpdate = await UpdateDiscovery.CheckAsync(DownloadClient,
                UpdatePackage.ArchitectureName, new Version(RuntimeInfo.Version),
                UpdatePublicKey.Embedded(), CancellationToken.None);
            _updateCheckError=null;
            _nextUpdateCheck=Environment.TickCount64+30_000;
            if (_availableUpdate==null) SetUpdateStatus(manual?"Text_1a24cc9dedd3":null);
            else SetUpdateStatus("Text_3c6577b3d64d",prefix:_availableUpdate.Tag);
        }
        catch(Exception ex)
        {
            _availableUpdate=null;
            _updateCheckError=ex is UpdateDiscovery.Unavailable unavailable ? unavailable.ResourceKey : "UpdateCheckUnavailable";
            _nextUpdateCheck=Environment.TickCount64+60_000;
            if(manual) SetUpdateStatus(_updateCheckError);
            else App.WriteCrash("Update check: "+ex.GetType().Name);
        }
        finally { _checkingUpdate=false; RefreshSettingsState(); }
    }

    internal void MarkUpdateCompleted() => SetUpdateStatus("UpdateCompleted", suffix:RuntimeInfo.Version);
    internal void CancelUpdateDownload() => _updateCancellation?.Cancel();
    internal async Task HandleUpdateRequestAsync()
    {
        if (_checkingUpdate) return;
        if (OtherOperationsBusy)
        {
            MessageBox.Show(UpdateOwner,Translate("Önce devam eden işlemleri tamamlayın.","Finish active operations first."),Translate("Güncelleme","Update"),MessageBoxButton.OK,MessageBoxImage.Information);
            return;
        }
        if (_availableUpdate==null) await CheckUpdateMetadataAsync(true);
        var release=_availableUpdate;
        if (release==null || _checkingUpdate || OtherOperationsBusy) return;
        if (MessageBox.Show(UpdateOwner,
                Translate("Yeni sürüm "+release.Tag+" doğrulanıp indirilecek. Program kısa süre kapanıp yeniden açılacak. Ayarlarınız, indirme geçmişiniz ve dosyalarınız korunur. Duraklatılmış sıradaki işler yeniden eklenebilir. Devam edilsin mi?",
                    "Version "+release.Tag+" will be verified and installed. The application will close briefly and restart. Preferences, download history and files are preserved. Paused queue entries may need to be re-added. Continue?"),
                Translate("Güvenli güncelleme","Secure update"),MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        if (OtherOperationsBusy) return;
        _checkingUpdate=true; _installingUpdate=true; _updatePercent=0;
        using var cancellation=new CancellationTokenSource();
        _updateCancellation=cancellation;
        BeginResultAction();
        bool resultEnabled=ResultActions.IsEnabled, hashEnabled=HashCompareGrid.IsEnabled, officeEnabled=OfficeOptionsButton.IsEnabled;
        ResultActions.IsEnabled=false; HashCompareGrid.IsEnabled=false; OfficeOptionsButton.IsEnabled=false;
        RefreshSettingsState();
        string? stage=null;
        try
        {
            var token=cancellation.Token;
            string current=UpdateInstaller.CurrentExe();
            UpdateInstaller.RequireNoOtherInstance(current);
            var key=UpdatePublicKey.Embedded();
            if (key.IsConfigured && release.Signature==null) throw new IOException(App.T("UpdateSignatureRequired"));
            if (!key.IsConfigured) await UpdatePackage.VerifyPublisherAsync(current,current,key,token);
            string expected=release.Sha256??await LoadUpdateChecksumAsync(release,token);
            string? signature=!key.IsConfigured || release.Signature==null?null:(await ReadSmallUpdateAssetAsync(release.Signature,4096,token)).Trim();
            var spec=new UpdatePackageSpec(release.Tag,release.Architecture,release.AssetName,release.Size,expected,signature);
            spec.Validate(new Version(RuntimeInfo.Version),UpdatePackage.ArchitectureName);
            if (key.IsConfigured) key.Verify(spec); // verify before spending bandwidth
            stage=UpdateInstaller.CreateStage(current,out var updateToken);
            DownloadSafety.CheckSpace(current, checked(release.Size+new FileInfo(current).Length*3+600_000_000));
            string oldHash=await Task.Run(()=>UpdatePackage.HashFile(current),token);
            string zip=Path.Combine(stage,"package.zip");
            SetUpdateStatus("UpdateDownloading");
            using (var response=await DownloadSafety.OpenAsync(DownloadClient,release.Package,token))
            {
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength is long len && len!=release.Size) throw new IOException(App.T("Error_6935a47753c5"));
                await using var input=await response.Content.ReadAsStreamAsync(token);
                await using var output=new FileStream(zip,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                var buffer=new byte[128*1024];
                long total=0; int read;
                while ((read=await DownloadSafety.ReadChunkAsync(input,buffer,TimeSpan.FromSeconds(120),token))>0)
                {
                    total+=read;
                    if (total>release.Size) throw new IOException(App.T("Error_295c8c8b567d"));
                    await output.WriteAsync(buffer.AsMemory(0,read),token);
                    int percent=(int)(total*100/release.Size);
                    if (_updatePercent!=percent) { _updatePercent=percent; RefreshSettingsState(); }
                }
                if (total!=release.Size) throw new IOException(App.T("Error_8c645415fcff"));
                output.Flush(true);
            }
            token.ThrowIfCancellationRequested();
            SetUpdateStatus("Text_6a418377458f");
            string verify=Path.Combine(stage,"verify");
            string candidate=Path.Combine(verify,UpdatePackage.ExeName);
            await Task.Run(()=>
            {
                UpdatePackage.VerifyAndExtract(zip,verify,spec,key);
                UpdatePackage.VerifyExe(candidate,spec);
            },token);
            await UpdatePackage.VerifyPublisherAsync(current,candidate,key,token);
            token.ThrowIfCancellationRequested();
            Directory.Delete(verify,true);
            if (_cancel!=null || _resultActions!=1 || ManagedDownloadsBusy)
                throw new IOException(Translate("Başka bir işlem başladı; güncelleme ertelendi.","Another operation started; update deferred."));
            SetUpdateStatus("UpdateInstalling");
            _updateCancellation=null; RefreshSettingsState(); // final handoff is non-cancellable
            using var parent=Process.GetCurrentProcess();
            var plan=new UpdatePlan(updateToken,parent.Id,parent.StartTime.ToUniversalTime().Ticks,App.Language,oldHash,spec);
            await UpdateInstaller.LaunchWorkerAsync(current,stage,plan,CancellationToken.None);
            _updateHandoff=true;
            // The verified worker will not replace the executable until this process exits.
            Application.Current.Shutdown();
        }
        catch(OperationCanceledException) { SetUpdateStatus("UpdateCancelled"); }
        catch(Exception ex)
        {
            SetUpdateStatus("Text_724be8b2de24",suffix:ex.Message);
            App.WriteCrash("Update: "+ex);
        }
        finally
        {
            // Once handed off, the worker owns staging and recovery data.
            if (!_updateHandoff)
            {
                try { if(stage!=null && Directory.Exists(stage)) Directory.Delete(stage,true); } catch {}
                _updateCancellation=null; _updatePercent=null; _checkingUpdate=false; _installingUpdate=false;
                ResultActions.IsEnabled=resultEnabled; HashCompareGrid.IsEnabled=hashEnabled; OfficeOptionsButton.IsEnabled=officeEnabled;
                EndResultAction(); RefreshSettingsState();
            }
        }
    }
    private static async Task<string> ReadSmallUpdateAssetAsync(Uri uri,int max,CancellationToken token)
    {
        using var response=await DownloadSafety.OpenAsync(DownloadClient,uri,token);
        response.EnsureSuccessStatusCode();
        await using var input=await response.Content.ReadAsStreamAsync(token);
        using var output=new MemoryStream();
        var buffer=new byte[4096]; int n;
        while ((n=await DownloadSafety.ReadChunkAsync(input,buffer,TimeSpan.FromSeconds(45),token))>0)
        {
            if (output.Length+n>max) throw new IOException(App.T("Error_0078def9d4cb"));
            output.Write(buffer,0,n);
        }
        return Encoding.UTF8.GetString(output.ToArray());
    }
    private static async Task<string> LoadUpdateChecksumAsync(AvailableUpdate update,CancellationToken token)
    {
        if (update.Checksums==null) throw new IOException(App.T("Error_6c33c68865e7"));
        return UpdateMetadata.ReadChecksum(await ReadSmallUpdateAssetAsync(update.Checksums,65_536,token),update.AssetName);
    }
    private void InitializeUpdateCloseGuard()
    {
        Closing+=(_,e)=>
        {
            if (_installingUpdate&&!_updateHandoff)
            {
                e.Cancel=true;
                if (_updateCancellation!=null && MessageBox.Show(UpdateOwner,
                    Translate("Güncelleme indirmesi sürüyor. İptal edilsin mi?","Update is downloading. Cancel it?"),
                    Translate("Güncelleme","Update"),MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)
                    CancelUpdateDownload();
            }
        };
    }
}
