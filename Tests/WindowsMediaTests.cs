using WindowsISODownloader;

internal static class WindowsMediaTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string message) { if (!ok) throw new Exception(message); count++; }
        void Reject(Action action, string message) { try { action(); } catch (Exception ex) when (ex is IOException or ArgumentException) { count++; return; } throw new Exception(message); }
        string Page(string release, int id, string label) => $"<h2>Current release | Version {release}</h2><select><option value=\"{id}\">{label}</option></select>";
        var x64 = Page("26H2", 3813, "Windows 11 (multi-edition ISO for x64 devices)");
        var arm = Page("26H2", 3816, "Windows 11 (multi-edition ISO for Arm64) ");
        var win10 = Page("22H2", 2618, "Windows 10 (multi-edition ISO)");
        Check(WindowsMediaCatalog.ParseOfficialPage("Windows 11", "x64", x64) == new WindowsMediaCatalog.Release("26H2",3813), "26H2 x64");
        Check(WindowsMediaCatalog.ParseOfficialPage("Windows 11", "ARM64",arm).EditionId == 3816, "26H2 ARM64");
        Check(WindowsMediaCatalog.ParseOfficialPage("Windows 10", "x64",win10).EditionId == 2618, "22H2 x64");
        Check(WindowsMediaCatalog.ParseOfficialPage("Windows 10", "x86",win10).Version == "22H2", "22H2 x86");
        Check(WindowsMediaCatalog.Architectures("Windows 10").SequenceEqual(new[]{"x64","x86"}), "Windows 10 architecture catalog");
        Check(WindowsMediaCatalog.Architectures("Windows 11").SequenceEqual(new[]{"x64","arm64"}), "Windows 11 architecture catalog");
        Check(WindowsMediaCatalog.OfficialPage("Windows 11","arm64") == "windows11arm64", "ARM64 page");
        Reject(()=>WindowsMediaCatalog.ParseOfficialPage("Windows 11","arm64",x64),"Do not use x64 edition for ARM64");
        Reject(()=>WindowsMediaCatalog.ParseOfficialPage("Windows 11","x86",x64),"Unsupported Windows 11 x86");
        Reject(()=>WindowsMediaCatalog.ParseOfficialPage("Windows 10","arm64",win10),"Unsupported public Windows 10 ARM64");
        Reject(()=>WindowsMediaCatalog.ParseOfficialPage("Windows 11","x64","no metadata"),"No guessed edition");
        Reject(()=>WindowsMediaCatalog.ParseOfficialPage("Windows 11","x64",x64+x64),"Ambiguous metadata");
        // Fixture URLs represent filename patterns only; they are not actual live download links.
        var root = "https://software.download.prss.microsoft.com/dbazure/";
        bool Match(string filename,string product,string v,string a) => WindowsMediaCatalog.MatchesRelease(new Uri(root+filename),product,v,a);
        Check(Match("Win11_26H2_Turkish_x64.iso?token=fake","Windows 11","26H2","x64"),"26H2 Turkish x64");
        Check(Match("Win11_26H2_English_Arm64.iso","Windows 11","26H2","ARM64"),"26H2 ARM64");
        Check(Match("Win10_22H2_Turkish_x32v1.iso","Windows 10","22H2","x86"),"Microsoft x32 naming for x86");
        Check(Match("Win10_22H2_Turkish_x86v1.iso","Windows 10","22H2","x86"),"22H2 x86");
        Check(Match("Win10_22H2_English_x64v1.iso","Windows 10","22H2","x64"),"22H2 x64");
        Check(Match("Windows11_Client_x64_tr-tr_26300_9457.iso","Windows 11","26H2","x64"),"Real 26H2 x64 name");
        Check(Match("Windows11_Client_arm64_tr-tr_26300_9457.iso","Windows 11","26H2","arm64"),"Real 26H2 arm64 name");
        Check(Match("Win11_25H2_Turkish_x64_v2.iso","Windows 11","25H2","x64"),"Real 25H2 x64 name");
        Check(Match("Win11_25H2_Turkish_Arm64_v2.iso","Windows 11","25H2","arm64"),"Real 25H2 ARM64 name");
        Check(!Match("Windows11_Client_x64_tr-tr_26200_10251.iso","Windows 11","26H2","x64"),"Reject wrong build family");
        Check(!Match("Windows11_Client_arm64_tr-tr_26300_9457.iso","Windows 11","26H2","x64"),"Reject wrong architecture in build name");
        Check(!Match("Win11_26H2_Turkish_x64.iso","Windows 11","25H2","x64"),"No silent change from 25H2 to 26H2");
        Check(!Match("Win11_26H2_Turkish_ARM64.iso","Windows 11","26H2","x64"),"No silent architecture switch");
        Check(!Match("Win10_22H2_Turkish_x64.iso","Windows 11","22H2","x64"),"No other product");
        Check(!WindowsMediaCatalog.IsMicrosoftIsoUrl(new Uri("https://microsoft.com.evil.test/file.iso")),"No lookalike domain");
        Check(!WindowsMediaCatalog.IsMicrosoftIsoUrl(new Uri("https://download.microsoft.com:444/file.iso")),"No nonstandard port");
        Check(!WindowsMediaCatalog.IsMicrosoftIsoUrl(new Uri("https://user@download.microsoft.com/file.iso")),"No userinfo");
        Check(WindowsMediaCatalog.SafeMediaName(new Uri(root+"Win11_26H2_Turkish_x64.iso?token=secret"))=="Win11_26H2_Turkish_x64.iso","Diagnostic excludes signed query");
        Check(WindowsMediaCatalog.SafeMediaName(new Uri(root+"bad%20file.iso?token=secret"))=="unknown.iso","Diagnostic rejects arbitrary filenames");
        Check(MicrosoftLinkRejectedException.Detect("Error: Sentinel marked this request as rejected.") == "Sentinel", "Sentinel classification");
        Check(MicrosoftLinkRejectedException.Detect("message code 715-123130") == "715-123130", "Provider error code classification");
        Check(MicrosoftLinkRejectedException.Detect("HTTP 403 Forbidden") == "HTTP 403", "Explicit HTTP 403 classification");
        Check(MicrosoftLinkRejectedException.Detect("(429) Too Many Requests") == "HTTP 429", "Explicit HTTP 429 classification");
        Check(MicrosoftLinkRejectedException.Detect("HTTP 4030; ordinary file failure") == null, "No false positive");
        var now = new DateTimeOffset(2026,12,31,12,0,0,TimeSpan.Zero);
        var gate = new MicrosoftLinkRequestGate(() => now);
        var fixture = new Uri(root + "Win10_22H2_Turkish_x64v1.iso");
        int calls = 0;
        Task<Uri> Denied(CancellationToken _) { calls++; return Task.FromException<Uri>(new MicrosoftLinkRejectedException("Sentinel")); }
        Task<Uri> Allowed(CancellationToken _) { calls++; return Task.FromResult(fixture); }
        void MustDecline(Func<CancellationToken,Task<Uri>> resolver) {
            try { gate.RunAsync(resolver, default).GetAwaiter().GetResult(); }
            catch (MicrosoftLinkRejectedException e) { Check(e.Code == "Sentinel" && e.RetryAfter == now + MicrosoftLinkRequestGate.Cooldown, "Same refusal and cooldown"); return; }
            throw new Exception("Provider refusal not propagated");
        }
        MustDecline(Denied);
        MustDecline(Allowed);
        Check(calls == 1, "No resolver called during cooldown");
        now += MicrosoftLinkRequestGate.Cooldown;
        Check(gate.RunAsync(Allowed, default).GetAwaiter().GetResult() == fixture && calls == 2, "Explicit retry after local cooldown");
        var serialized = new MicrosoftLinkRequestGate();
        var firstReady = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool secondStarted = false;
        var first = serialized.RunAsync(ct => firstReady.Task.WaitAsync(ct), default);
        var second = serialized.RunAsync(_ => { secondStarted = true; return Task.FromResult(fixture); }, default);
        Check(!secondStarted, "Second resolver waits until first completes");
        firstReady.SetResult(fixture);
        Check(first.GetAwaiter().GetResult() == fixture && second.GetAwaiter().GetResult() == fixture && secondStarted, "Serialized resolvers released in order");
        Console.WriteLine($"PASS: {count} Windows media catalog/architecture/identity checks.");
    }
}
