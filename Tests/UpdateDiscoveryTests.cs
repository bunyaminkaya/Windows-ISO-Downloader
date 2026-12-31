using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using WindowsISODownloader;

internal static class UpdateDiscoveryTests
{
    private const string Tag = "v3.6.18";
    private const string Base = "https://github.com/" + UpdateMetadata.Repository + "/releases/";
    private static readonly Version Current = new(3,6,18), Previous = new(3,6,17);
    private const long Size = 2_000_000;
    private static readonly string Hash = new('a',64);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static async Task Reject(Func<Task> test, string message)
    {
        try { await test(); }
        catch (Exception ex) when (ex is ArgumentException or IOException or HttpRequestException or CryptographicException) { return; }
        throw new Exception(message);
    }

    private sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> send) : HttpMessageHandler
    {
        internal List<string> Paths { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Paths.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(send(request));
        }
    }
    private sealed class NeverReadContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream,TransportContext? context) =>
            throw new Exception("Package body must not be read during update discovery.");
        protected override bool TryComputeLength(out long length) { length=Size; return true; }
    }
    private static HttpResponseMessage RedirectTo(string url)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(url, UriKind.RelativeOrAbsolute);
        return response;
    }
    private static HttpResponseMessage Text(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text,Encoding.UTF8) };

    internal static async Task RunAsync()
    {
        using var rsa = RSA.Create(3072);
        var parameters = rsa.ExportParameters(false);
        var key = new UpdatePublicKey(Convert.ToBase64String(parameters.Modulus!),Convert.ToBase64String(parameters.Exponent!));

        var noApi = new Handler(r => r.RequestUri == UpdateDiscovery.Latest
            ? RedirectTo("/" + UpdateMetadata.Repository + "/releases/tag/" + Tag)
            : throw new Exception("Same version made additional requests."));
        using (var c = new HttpClient(noApi))
        {
            Check(await UpdateDiscovery.CheckAsync(c,"x64",Current,key,default)==null,"Same version not current.");
            Check(await UpdateDiscovery.CheckAsync(c,"arm64",new Version(3,6,19),key,default)==null,"Downgrade advertised.");
            Check(noApi.Paths.Count==2,"Current-version check must request only Latest.");
        }

        foreach (var arch in new[]{"x64","arm64"})
        {
            string name = "Windows-ISO-Downloader-win-"+arch+".zip";
            var spec = new UpdatePackageSpec(Tag,arch,name,Size,Hash,null);
            string signature = Convert.ToBase64String(rsa.SignData(spec.SignedMessage(), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
            Handler Fixture(bool badSignature=false, bool wrongRange=false, bool noSig=false, bool duplicate=false, bool fullHeaders=false, bool forbidden=false)
                => new(r =>
                {
                    string url=r.RequestUri!.AbsoluteUri;
                    if (url==Base+"latest") return RedirectTo(Base+"tag/"+Tag);
                    if (r.RequestUri.Host=="api.github.com") return new(HttpStatusCode.Forbidden);
                    if (url==Base+"download/"+Tag+"/SHA256SUMS.txt")
                        return Text(Hash+"  "+name+"\n"+(duplicate?Hash+"  "+name+"\n":""));
                    if (url==Base+"download/"+Tag+"/"+name+".sig")
                        return noSig?new(HttpStatusCode.NotFound):Text(badSignature?Convert.ToBase64String(new byte[384]):signature);
                    if (url==Base+"download/"+Tag+"/"+name)
                    {
                        Check(r.Headers.Range?.Ranges.Single().From==0 && r.Headers.Range?.Ranges.Single().To==0,"Missing one-byte probe.");
                        return RedirectTo("https://release-assets.githubusercontent.com/wid-fixture");
                    }
                    if (url=="https://release-assets.githubusercontent.com/wid-fixture")
                    {
                        if (forbidden) return new(HttpStatusCode.Forbidden);
                        var p=new HttpResponseMessage(fullHeaders?HttpStatusCode.OK:HttpStatusCode.PartialContent){Content=new NeverReadContent()};
                        if (!fullHeaders) { p.Content.Headers.ContentRange=new ContentRangeHeaderValue(wrongRange?1:0,wrongRange?1:0,Size); p.Content.Headers.ContentLength=1; }
                        else p.Content.Headers.ContentLength=Size;
                        return p;
                    }
                    throw new Exception("Unexpected network request: "+url);
                });
            foreach(bool fullHeaders in new[]{false,true})
            {
                var handler=Fixture(fullHeaders:fullHeaders);
                using var client=new HttpClient(handler);
                var found=await UpdateDiscovery.CheckAsync(client,arch,Previous,key,default);
                Check(found!=null && found.Architecture==arch && found.Tag==Tag && found.Size==Size &&
                    found.Sha256==Hash && found.Signature?.AbsoluteUri.EndsWith(name+".sig")==true,
                    "Newer signed release not discovered correctly.");
                Check(handler.Paths.All(u=>!u.Contains("api.github.com")),"Normal release path contacted REST API.");
            }
            foreach(var h in new[]{Fixture(badSignature:true),Fixture(wrongRange:true),Fixture(noSig:true),Fixture(duplicate:true),Fixture(forbidden:true)})
            {
                using var c=new HttpClient(h);
                await Reject(()=>UpdateDiscovery.CheckAsync(c,arch,Previous,key,default),"Bad release accepted.");
            }
        }

        foreach(var bad in new[]{"http://github.com/"+UpdateMetadata.Repository+"/releases/tag/"+Tag,
                    "https://evil.example/"+UpdateMetadata.Repository+"/releases/tag/"+Tag,
                    Base+"tag/v3.6.19-preview",Base+"tag/"+Tag+"?draft=1",
                    "https://github.com/Other/Other/releases/tag/"+Tag,Base+"tag/"+Tag+"/more"})
        {
            var h=new Handler(_=>RedirectTo(bad)); using var c=new HttpClient(h);
            await Reject(()=>UpdateDiscovery.CheckAsync(c,"x64",Previous,key,default),"Unsafe release redirect accepted.");
            Check(h.Paths.Count==1,"Unsafe redirect followed.");
        }
        foreach(var status in new[]{HttpStatusCode.Forbidden,(HttpStatusCode)429})
        {
            var h=new Handler(_=>new(status)); using var c=new HttpClient(h);
            try { await UpdateDiscovery.CheckAsync(c,"x64",Current,key,default); throw new Exception("Rate limit reported as current."); }
            catch(UpdateDiscovery.Unavailable e) { Check(e.ResourceKey=="UpdateRateLimited","Wrong rate limit status."); }
            Check(h.Paths.Count==1,"Rate limit retried.");
        }
        var apiForbidden=new Handler(r=>r.RequestUri==UpdateDiscovery.Latest?Text("<html>latest</html>"):new(HttpStatusCode.Forbidden));
        using(var c=new HttpClient(apiForbidden))
        {
            try { await UpdateDiscovery.CheckAsync(c,"x64",Current,key,default); throw new Exception("REST rate limit reported as current."); }
            catch(UpdateDiscovery.Unavailable e) { Check(e.ResourceKey=="UpdateRateLimited","Wrong REST limit status."); }
            Check(apiForbidden.Paths.Count==2 && apiForbidden.Paths[1].Contains("api.github.com"),"REST fallback must be a single request.");
        }
        var apiSame=new Handler(r=>r.RequestUri==UpdateDiscovery.Latest?Text("<html>latest</html>"):Text(
            "{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v3.6.18\"}"));
        using(var c=new HttpClient(apiSame))
            Check(await UpdateDiscovery.CheckAsync(c,"x64",Current,key,default)==null,"REST compatibility fallback failed.");
        Console.WriteLine("PASS: API-independent latest lookup, x64/ARM64 signed metadata, one-byte/headers-only probes, invalid signature/redirect/range rejection, 403/429 handling, no same-version/downgrade installation.");
    }

    internal static async Task RunLiveAsync()
    {
        using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}) {Timeout=TimeSpan.FromSeconds(45)};
        var key=UpdatePublicKey.Embedded();
        // Use build version, not the test assembly version. The synthetic previous
        // version exercises the real download metadata including both signatures;
        // it does not represent a legacy installation with the old trust key.
        foreach(var arch in new[]{"x64","arm64"})
        {
            Check(await UpdateDiscovery.CheckAsync(client,arch,Current,key,default)==null,
                "Expected currently published v3.6.18.");
            Console.WriteLine("PASS: live "+arch+" current v3.6.18, no update needed.");
            var found=await UpdateDiscovery.CheckAsync(client,arch,Previous,key,default);
            Check(found!=null && found.Tag==Tag && found.Architecture==arch && found.Signature!=null,
                "Current published signed package was not found.");
            Console.WriteLine("PASS: live "+arch+" v3.6.18 signed package metadata; no ZIP contents downloaded or installed.");
        }
    }
}
