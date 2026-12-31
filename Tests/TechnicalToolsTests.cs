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
        TestComparison(h);
        // Multiple editions, ARM64 and invalid/missing metadata must never be guessed.
        var extra = IsoMetadata.Parse("<WIM><IMAGE INDEX='1'><WINDOWS><ARCH>12</ARCH><VERSION><MAJOR>10</MAJOR><MINOR>0</MINOR><BUILD>26100</BUILD></VERSION></WINDOWS></IMAGE><IMAGE INDEX='2'><WINDOWS><ARCH>999</ARCH></WINDOWS></IMAGE></WIM>");
        Check(extra.Count == 2 && extra[0].Architecture == "ARM64" && extra[1].Architecture == "" && extra[1].Build == "", "Multi-edition or unknown metadata");
        try { IsoMetadata.Parse("<WIM><IMAGE INDEX='1'><WINDOWS/></IMAGE><IMAGE INDEX='1'><WINDOWS/></IMAGE></WIM>"); throw new Exception("Duplicate image index accepted"); }
        catch (InvalidDataException) { }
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
            // Opt-in parallel transfer falls back if a probe is not supported.
            // A rate cap must not issue a Range probe on a new file.
            int rangeRequests = 0;
            using var ordinary = new HttpClient(new OrdinaryServer(data, () => Interlocked.Increment(ref rangeRequests)));
            var limited = await ResumableDownload.RunAsync(ordinary, uri, path, "limited", ".iso", 1, null, _=>{}, default,
                bytesPerSecond: 100 * 1024 * 1024, allowParallel: true);
            Check(limited == Convert.ToHexString(SHA256.HashData(data)) && rangeRequests == 0, "Limited download should not use parallel ranges");
            File.Delete(path);
            var probe = await ParallelRangeDownload.TryRunAsync(ordinary, uri, path, 1, null, _=>{}, default, 1);
            Check(probe == null && rangeRequests == 1 && !File.Exists(path), "Unsupported range must fall back without a partial file");
            var ranges = ParallelRangeDownload.Plan(10009,3);
            Check(ranges[0].Start==0 && ranges[2].End==10008 && ranges[0].End+1==ranges[1].Start && ranges[1].End+1==ranges[2].Start, "Range coverage");
        }
        finally { Directory.Delete(folder,true); }
        Console.WriteLine("PASS: WIM metadata, hardware pre-check, range assembly/validator.");
    }
    private static void TestComparison(HardwareSnapshot snapshot)
    {
        const long GiB = 1024L * 1024 * 1024;
        var h = snapshot with { ProcessorArchitecture = 9, SystemPartitionBytes = 32_000_000_000, RamBytes = 2 * GiB, ClockMhz = 1200 };
        var table = SystemCompatibility.BuildComparisonRows(h, false).ToDictionary(r => r.Key);
        Check(table.Count == 13, "Comparison coverage");
        Check(table["RAM"].Windows10.State == CheckState.Pass && table["RAM"].Windows11.State == CheckState.Fail &&
            table["RAM"].Windows11.Minimum == "4 GB" && table["RAM"].WindowsServer.State == CheckState.Pass, "Independent RAM thresholds");
        Check(table["CPU"].Windows10.State == CheckState.Pass && table["CPU"].Windows11.State == CheckState.Pass &&
            table["CPU"].WindowsServer.State == CheckState.Fail, "Independent CPU thresholds");
        Check(table["TPM"].Windows10.State == CheckState.NotApplicable && table["TPM"].Windows11.State == CheckState.Pass &&
            table["TPM"].WindowsServer.State == CheckState.NotApplicable, "TPM not a universal requirement");
        Check(table["Secure Boot"].Windows11.State == CheckState.Pass && table["Secure Boot"].WindowsServer.State == CheckState.NotApplicable, "UEFI capability vs server features");
        Check(table["Partition"].WindowsServer.State == CheckState.Pass && table["Storage"].WindowsServer.State == CheckState.NotApplicable, "Server threshold is system partition");
        var smaller = SystemCompatibility.BuildComparisonRows(h with { DiskBytes=32_000_000_000, SystemPartitionBytes=31_999_999_999, RamBytes=2 * GiB - 1, TpmPresent=false, Firmware="BIOS" }, false).ToDictionary(r=>r.Key);
        Check(smaller["Storage"].Windows10.State == CheckState.Pass && smaller["Storage"].Windows11.State == CheckState.Fail && smaller["Partition"].WindowsServer.State == CheckState.Fail, "Disk thresholds");
        Check(smaller["RAM"].Windows10.State == CheckState.Fail && smaller["RAM"].Windows11.State == CheckState.Fail && smaller["RAM"].WindowsServer.State == CheckState.Fail, "RAM boundary");
        Check(smaller["TPM"].Windows11.State == CheckState.Fail && smaller["Secure Boot"].Windows11.State == CheckState.Fail && smaller["Secure Boot"].WindowsServer.State == CheckState.NotApplicable, "Missing TPM or legacy BIOS not a blanket server failure");
        var arm = SystemCompatibility.BuildComparisonRows(h with { ProcessorArchitecture=12, ClockMhz=2800 }, true).ToDictionary(r=>r.Key);
        Check(arm["CPU"].Windows10.State == CheckState.Fail && arm["CPU"].Windows11.State == CheckState.Pass && arm["CPU"].WindowsServer.State == CheckState.Fail, "ARM64 architecture");
        Check(arm["CPU model"].Windows11.State == CheckState.Review && arm["CPU model"].Windows11.StatusText == "Review required", "Approved CPU never inferred");
        var x86 = SystemCompatibility.BuildComparisonRows(h with { ProcessorArchitecture=0, DataWidth=32 }, true).Single(r=>r.Key=="CPU");
        Check(x86.Windows10.State == CheckState.Fail && x86.Windows11.State == CheckState.Fail && x86.WindowsServer.State == CheckState.Fail, "32-bit target excluded");
        var unknown = SystemCompatibility.BuildComparisonRows(h with { ProcessorArchitecture=null, ClockMhz=0, DiskBytes=0, SystemPartitionBytes=0, RamBytes=GiB, InstalledRamKnown=false, TpmPresent=null, TpmVersion="", TpmReady=null, Firmware="unknown", SecureBoot="unknown" }, true).ToDictionary(r=>r.Key);
        Check(unknown["CPU"].Windows10.State == CheckState.Review && unknown["CPU"].Windows11.State == CheckState.Review && unknown["CPU"].WindowsServer.State == CheckState.Review, "Unknown architecture/clock");
        Check(unknown["RAM"].Windows11.State == CheckState.Review && unknown["Storage"].Windows10.State == CheckState.Review &&
            unknown["Partition"].WindowsServer.State == CheckState.Review && unknown["TPM"].Windows11.State == CheckState.Review, "Unknown/reported usable hardware must be reviewed");
        Check(unknown["Server CPU"].WindowsServer.State == CheckState.Review && unknown["Server memory"].WindowsServer.State == CheckState.Review &&
            unknown["Server IO"].WindowsServer.State == CheckState.Review && unknown["Free"].Windows11.State == CheckState.Review, "Manual checks remain visible");
        Console.WriteLine("PASS: Windows 10 / 11 / Server 2025 comparison thresholds, architectures, unknown and optional requirements.");
    }

    private sealed class OrdinaryServer(byte[] data, Action sawRange) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Headers.Range != null) sawRange();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage=request, Content=new ByteArrayContent(data) });
        }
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
