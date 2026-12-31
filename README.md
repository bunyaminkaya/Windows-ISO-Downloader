# Windows ISO Downloader 3.6.18 Final

**Windows ISO, Office ve Microsoft araçlarını tek uygulamadan indirin.** Bünyamin Kaya tarafından geliştirilen ücretsiz, taşınabilir Windows uygulaması. Microsoft tarafından geliştirilmemiştir.

**Yayın tarihi:** 31 Aralık 2026 · **Son düzeltme:** 31 Aralık 2026 (HTTP 403) · **Platform:** Windows x64 ve ARM64 · **Arayüz:** Türkçe / English

[GitHub Pages tanıtım ve kullanım rehberi](https://bunyaminkaya.github.io/Windows-ISO-Downloader/) · [Resmî indirme sayfası](https://bunyaminkaya.com/windows-iso-downloader/) · [GitHub sürüm notları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/tag/v3.6.18)

## İndir

| Paket | Boyut | Bağlantı |
| --- | ---: | --- |
| Windows x64 | 65,6 MB | [ZIP indir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-x64.zip) |
| Windows ARM64 | 61,2 MB | [ZIP indir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-arm64.zip) |
| Düzeltilmiş kaynak kod | — | [Kaynak ZIP](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-V3.6.18-Kaynak.zip) |
| SHA-256 kontrol değerleri | — | [SHA256SUMS.txt](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/SHA256SUMS.txt) |

Normal kullanıcı paketlerinde yalnızca **Windows ISO Downloader.exe** bulunur. ZIP'i çıkarın ve uygulamayı çalıştırın. Ayrı kurulum veya .NET SDK kurulumu gerekmez. Fido, Inter yazı tipi ve lisans metinleri EXE içine gömülüdür. İmzalı geçiş arşivleri (`-IMZALI.zip`) dört dosyalı paket biçimiyle uyumluluk içindir; yeni kurulumlarda normal ZIP paketlerini kullanın. Ayrı `.sig` dosyaları otomatik güncelleyici içindir; normal kullanımda ayrıca indirmeniz gerekmez.

> **3.6.18 — HTTP 403 düzeltmesi:** GitHub API istek sınırı nedeniyle güncelleme bilgisi alınamadığında görülen hata için sürüm sorgulama akışı yenilendi. Öncelikle GitHub’ın herkese açık son sürüm yönlendirmesi kullanılır; gerektiğinde API üzerinden sorgulama yapılır ve istek sınırında bekleme uygulanır. SHA-256 ve RSA imza doğrulaması korunur. Önceki 3.6.18 paketini kullananlar, sürüm numarası değişmediği için aşağıdaki manuel geçiş adımlarını bir kez uygulamalıdır.

> **Önemli — tek seferlik manuel geçiş:** Yayıncı anahtarı değiştiği için 3.6.17 ve daha eski sürümler yeni imzaları otomatik olarak kabul edemez. Cihazınıza uygun normal 3.6.18 ZIP paketini indirin, SHA-256 değerini karşılaştırın, eski uygulamayı kapatın ve yedekledikten sonra yeni EXE’yi ayrı bir klasöre çıkarıp çalıştırın. Aynı manuel işlemi düzeltmeden önceki 3.6.18 kullanıcıları da uygulamalıdır. Sonraki sürümler aynı yeni anahtarla imzalandığında otomatik güncelleme kullanılabilir.

[En son GitHub yayını ve tüm yayın imzaları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/latest)

## Ekran görüntüsü

[![Windows ISO Downloader ana ekranı — 29 Aralık 2026](https://blogger.googleusercontent.com/img/b/R29vZ2xl/AVvXsEgYfR1FuBximDpdm5nrixMwEQ4gdxgl48oFTL6VjZvklIynlYFA56Tuy9dpJH0I3ysZO3S1CtgqMLwbYMBkHgcw19sbVFPKisyCU3xnwX8keDS9gYhqQXbBce3_ersXi9g-RHjXbVq97m2Akz3jrlYMCknzmJZrM3_D3g_x5riDxL-2bV0TzEHfqmhRpmc/s1600/2026-12-29-17-25-10-windows-iso-downloader.webp)](https://bunyaminkaya.github.io/Windows-ISO-Downloader/#ekranlar)

[29 Aralık 2026 tarihli ekran görüntülerinin tamamını inceleyin](https://bunyaminkaya.github.io/Windows-ISO-Downloader/#ekranlar)

## 3.6.18 Final — özellikler

- **Tek EXE:** Gerekli bileşenlerin ve lisansların gömülü olduğu x64 / ARM64 paketleri.
- **Güncelleme kontrolü (HTTP 403):** GitHub API istek sınırından kaynaklanan hata için alternatif sürüm sorgulama ve bekleme mekanizması eklendi.
- **Güvenli otomatik güncelleme:** Uygun mimari, dosya boyutu, SHA-256 ve RSA-3072 yayıncı imzası denetlenir; kullanıcı onayıyla güncelleme ve geri alma yedeği oluşturulur.
- **Dinamik Windows sürüm kataloğu:** Desteklenen Microsoft kaynaklarında sunulan Windows 10 ve Windows 11 ISO seçeneklerinin yenilenmesi; Windows 10 mimari değişikliklerinde sürüm etiketi yeniden sorgulanır.
- **İndirme yöneticisi:** Ana ekran ile ortak indirme sırası; ilk ISO indirilirken “Yeni ISO indir” ile ikinci iş ekleme, eş zamanlı en fazla iki Windows 10 / 11 ISO indirme ve ayrı ilerleme göstergeleri.
- **Duraklat / Devam et:** Aynı düğme ile seçili işi duraklatma ve desteklenen bağlantılarda kaldığı yerden sürdürme.
- **Microsoft bağlantı hataları:** Bağlantı çözümleme hatalarında daha açıklayıcı geri bildirim ve iyileştirilen istek akışı. Microsoft tarafından reddedilen bağlantıların kullanılabilirliği garanti edilmez.
- **İndirme geçmişi:** Tamamlanan indirmeleri listeleme ve dosya konumuna erişim.
- **Akıllı bağlantı yenileme:** Süresi dolan desteklenen ISO bağlantılarını yeniden çözümleme; sunucu desteğine göre devam etme, yeniden deneme ve paralel bağlantı seçenekleri.
- **ISO analizi:** Mevcut Windows ISO dosyasında sürüm, Build, dil ve mimari bilgilerini inceleme.
- **Windows uyumluluk ön kontrolü:** Windows 10 (22H2 x64), Windows 11 (x64 / ARM64) ve Windows Server 2025 (x64) için mevcut donanım değerlerini, minimum gereksinimleri ve durumları birlikte gösterir. Okunamayan özellikler kontrol gerekli olarak işaretlenir; kesin uyumluluk garantisi vermez.
- **SHA-256 doğrulaması:** İndirilen dosyanın bütünlük değerini hesaplama, kopyalama ve güvenilir referansla karşılaştırma.
- **Yenilenen arayüz:** Inter yazı tipi, açık / koyu / sistem teması, yeni Ayarlar ve Hakkında ekranları, DPI ve pencere boyutlandırma iyileştirmeleri.

## Desteklenen ürünler

| Ürün grubu | İçerik |
| --- | --- |
| Windows | Windows 11 26H2 / 25H2 ve Windows 10 22H2 ISO'ları (kaynakta sunulduğunda); Windows 11 Enterprise / IoT Enterprise LTSC değerlendirme seçenekleri |
| Windows Server | Desteklenen değerlendirme ISO, VHD ve VHDX dosyaları |
| Office | Office 2016, Office 2019 Volume, Microsoft 365 Apps; desteklenen ODT seçenekleri |
| Microsoft araçları | Edge, PowerToys, Visual Studio Code, Sysinternals Suite, Visual C++ Redistributable, Windows Terminal |
| Geliştirme araçları | Windows ADK, WinPE, Visual Studio Community / Build Tools, SQL Server ve .NET paketleri |
| Diğer | Windows Embedded POSReady 2009 değerlendirme ISO'su |

Ürün, sürüm, dosya türü, mimari ve dil seçenekleri yayın kaynaklarının sunduğu içerikle sınırlıdır. Windows 11 ISO'larında x64 ve desteklendiğinde ARM64, Windows 10 ISO'larında x64 ve x86 seçenekleri bulunur. Uygulamanın kendi paketleri x64 ve ARM64'tür. Değerlendirme ürünlerinin lisans ve süre koşulları geçerlidir; dosya indirmek etkinleştirme veya kullanım lisansı sağlamaz.

## Kullanım ve otomatik güncelleme

1. Cihazınıza uygun normal ZIP paketini indirin ve bir klasöre çıkarın.
2. Uygulamayı açın; ürün, sürüm, mimari ve dosya dilini seçin.
3. **Dosyayı indir** ile kayıt konumunu belirleyin. İndirme devam ederken **Yeni ISO indir** ile ikinci işi ekleyebilir, seçili işi **Duraklat / Devam et** ile yönetebilirsiniz. Ayarlar menüsünden indirme yöneticisine, geçmişe ve ISO / sistem araçlarına ulaşabilirsiniz.
4. Düzeltilmiş 3.6.18 kurulduktan sonra **Ayarlar → Güncellemeleri kontrol et** bölümünden aynı yeni yayıncı anahtarıyla imzalanmış bir sonraki sürüm bulunduğunda kullanıcı onayıyla otomatik güncelleme başlatılabilir.

Güncelleme, uygun koşullarda çalışır ve doğrulama başarısız olduğunda kurulu dosyaları değiştirmez. Başarılı geçişte yalnızca doğrulanmış eski dağıtım dosyaları kurtarma arşivine taşınır; kişisel ISO dosyaları korunur. ZIP paketlerinin ayrı RSA-3072 imzaları bulunur; EXE dosyasının Authenticode imzası henüz yoktur ve Windows SmartScreen uyarısı gösterebilir. SHA-256, yayıncı imzasının yerini tutmaz.

## Kaynak kod ve doğrulama

- [3.6.18 HTTP 403 düzeltmesinin test edilen kaynak kodu](https://github.com/bunyaminkaya/Windows-ISO-Downloader/tree/d0f89859eaa0048985e710c21ce303c2fa608c5e)
- [3.6.18 Final sürüm notları ve imzalı paketler](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/tag/v3.6.18)
- [Düzeltilmiş x64 / ARM64 derleme ve test sonuçları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/actions/runs/52991860491)
- [Yayın paketlerinin imza ve SHA-256 doğrulama sonuçları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/actions/runs/52995585417)

Kaynak koddan derlemek için **yukarıdaki düzeltilmiş kaynak kodu veya yayındaki özel Kaynak ZIP paketini** ve .NET 8 SDK'yı kullanın:

```powershell
dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-x64 --self-contained true
```

Yayın etiketi aynı kaldığından GitHub’ın otomatik oluşturduğu Source code arşivleri yerine tablodaki özel Kaynak ZIP paketini kullanın. ARM64 için `win-arm64` kullanın. EXE'nin komut satırı seçeneklerini görmek için CMD'de `start /wait "" "Windows ISO Downloader.exe" --help` komutunu çalıştırın.

Düzeltilmiş Windows x64 ve ARM64 paketleri derlendi; otomatik kontroller ve yayın paketi doğrulamaları başarılı oldu. Dört ZIP dosyasının SHA-256 değerleri ve RSA-3072 imzaları doğrulandı. Düzeltme sonrası x64 kullanıcı testinde güncelleme kontrolü “Güncel sürümü kullanıyorsunuz” sonucunu verdi. Bu, daha yeni bir sürümün otomatik yüklenmesi testi değildir. Kullanıcı testi Windows 10 ve Windows 11 ISO dosyalarının aynı anda indirilmesini göstermiştir. Fiziksel ARM64 cihaz testi, iki ISO’nun tam aktarım ve bütünlük testi ile yeni anahtar kullanılarak sonraki sürüme canlı otomatik güncelleme testi ayrıca yapılmalıdır.

## Geliştirici ve diğer ücretsiz araçlar

**Bünyamin KAYA** — [bunyaminkaya.com](https://bunyaminkaya.com/)

- [UUP Studio](https://bunyaminkaya.com/uup-studio-windows-iso/) — Windows UUP dosyalarından ISO hazırlama.
- [Tunvek](https://bunyaminkaya.com/tunvek-ucretsiz-vpn/) — Cloudflare WARP bağlantısını yönetme.
- [DNS Hub](https://bunyaminkaya.com/dns-hub-programi/) — DNS sunucularını test etme ve değiştirme.
- [Windows Sürücü Yedekleme](https://bunyaminkaya.com/double-driver-surucu-yedekleme/) — Windows sürücülerini yedekleme ve geri yükleme.

Öneri ve hata bildirimi için [GitHub Issues](https://github.com/bunyaminkaya/Windows-ISO-Downloader/issues) bölümünü kullanabilirsiniz. [Fido](https://github.com/pbatard/Fido) ayrı bir GPL-3.0-or-later bileşenidir; Inter ve ilgili lisans metinlerine uygulamanın Hakkında → Lisanslar ve kaynak kod bölümünden ulaşılabilir.
