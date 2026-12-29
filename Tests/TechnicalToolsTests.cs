using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using WindowsISODownloader;

internal static class TechnicalToolsTests
{
    private static void Check(bool yes, string message) { if (!yes) throw new Exception(message); }
    internal static async Task RunAsync()
    {
        var editions = IsoMetadata.Parse("""
            <WIM><IMAGE INDEX="1"><NAME>Windows 11 Pro</NAME><WINDOWS><ARCH>9</ARCH><EDITIONID>Professional</EDITIONID>
            <LANGUAGES><LANGUAGE>tr-TR</LANGUAGE><DEFAULT>tr-TR</DEFAULT></LANGUAGES>
            <VERSION><MAJOR>10</MAJOR><MINOR>0</MINOR><BUILD>26100</BUILD><SPBUILD>1</SPBUILD></VERSION>
            </WINDOWS></IMAGE></WIM>
            """);
        Check(editions.Count == 1 && editions[0].Build == "26100" && editions[0].Architecture == "x64" && editions[0].DefaultLanguage == "tr-TR", "WIM metadata");
        try { IsoMetadata.Parse("<!DOCTYPE WIM [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><WIM>&x;</WIM>"); throw new Exception("DTD accepted"); }
        catch (System.Xml.XmlException) { }
        var h = new HardwareSnapshot("Sample", 4, 3000, 64, 8L*1024*1024*1024, true, 256_000_000_000, 100_000_000_000, true, "2.0, 0, 1.38", true, "disabled", "UEFI");
        var checks = SystemCompatibility.Evaluate(h);
        Check(checks.Any(x => x.Key == "Secure Boot" && x.State == CheckState.Pass), "Secure Boot capability");
        Check(checks.Any(x => x.Key == "CPU model" && x.State == CheckState.Review), "CPU model must not be inferred");
        Check(SystemCompatibility.Evaluate(h with { TpmVersion="1.2" }).Any(x => x.Key == "TPM" && x.State == CheckState.Fail), "TPM 1.2");
        var rows = SystemCompatibility.BuildRows(h, false);
        var ram = rows.Single(x => x.Key == "RAM");
        Check(ram.Current == "8 GB" && ram.Minimum == "4 GB" && ram.StatusKey == "Pass", "RAM display columns");
        var insufficient = SystemCompatibility.BuildRows(h with { RamBytes = 2L*1024*1024*1024, DiskBytes=32_000_000_000L, TpmVersion="1.2", Firmware="BIOS" }, false);
        Check(insufficient.Single(x=>x.Key=="RAM").StatusKey=="Fail" && insufficient.Single(x=>x.Key=="RAM").Minimum=="4 GB", "Insufficient RAM requirement");
        Check(insufficient.Single(x=>x.Key=="Storage").State==CheckState.Fail && insufficient.Single(x=>x.Key=="TPM").Minimum=="TPM 2.0", "Storage and TPM failure requirements");
        var unknown = SystemCompatibility.BuildRows(h with { TpmPresent=null, TpmVersion="", TpmReady=null, SecureBoot="unknown", RamBytes=0, InstalledRamKnown=false }, false);
        Check(unknown.Single(x=>x.Key=="TPM").StatusKey=="Review" && unknown.Single(x=>x.Key=="Secure Boot").State==CheckState.Review && unknown.Single(x=>x.Key=="RAM").State==CheckState.Review, "Unknown must not be false failure or success");
        Check(SystemCompatibility.BuildRows(h with { TpmReady=false }, true).Single(x=>x.Key=="TPM").State==CheckState.Review, "TPM 2.0 not ready needs review");
        Check(SystemCompatibility.BuildRows(h, true).Single(x=>x.Key=="CPU").Current.Contains("cores"), "English hardware label");
        string folder = Path.Combine(Path.GetTempPath(), "wid-tools-test-"+Guid.NewGuid());
        Directory.CreateDirectory(folder);
        try
        {
            var data = Enumerable.Range(0,10009).Select(i=>(byte)(i%251)).ToArray();
            var path = Path.Combine(folder, "partial");
            var uri = new Uri("https://download.microsoft.com/sample.iso");
            using var client = new HttpClient(new RangeServer(data, false));
            var hash = await ParallelRangeDownload.TryRunAsync(client, uri, path, 1, null, _=>{}, default, 1);
            Check(hash == Convert.ToHexString(SHA256.HashData(data)) && File.ReadAllBytes(path).SequenceEqual(data), "Parallel bytes or SHA mismatch");
            File.Delete(path);
            using var changed = new HttpClient(new RangeServer(data,true));
            var bad = await ParallelRangeDownload.TryRunAsync(changed,uri,path,1,null,_=>{},default,1);
            Check(bad==null && !File.Exists(path) && !Directory.EnumerateFiles(folder,"*.parallel.*").Any(), "Changed range not rejected");
            var ranges = ParallelRangeDownload.Plan(10009,3);
            Check(ranges[0].Start==0 && ranges[2].End==10008 && ranges[0].End+1==ranges[1].Start && ranges[1].End+1==ranges[2].Start, "Range coverage");
        }
        finally { Directory.Delete(folder,true); }
        Console.WriteLine("PASS: WIM metadata, hardware pre-check, range assembly/validator.");
    }
    private sealed class RangeServer(byte[] data, bool changed) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var range = request.Headers.Range!.Ranges.Single();
            int from = (int)range.From!.Value, to = (int)range.To!.Value;
            var content = new ByteArrayContent(data[from..(to+1)]);
            content.Headers.ContentRange = new ContentRangeHeaderValue(from,to,data.Length);
            var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { RequestMessage=request, Content=content };
            response.Headers.ETag = new EntityTagHeaderValue(changed && to > 0 ? "\"changed\"" : "\"stable\"");
            return Task.FromResult(response);
        }
    }
}
