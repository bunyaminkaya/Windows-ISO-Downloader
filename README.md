# Windows ISO Downloader 3.6.17 Final

**Windows ISO, Office ve Microsoft araçlarını tek uygulamadan indirin.** Bünyamin Kaya tarafından geliştirilen ücretsiz, taşınabilir Windows uygulaması. Microsoft tarafından geliştirilmemiştir.

**Yayın tarihi:** 31 Aralık 2026 · **Platform:** Windows x64 ve ARM64 · **Arayüz:** Türkçe / English

[GitHub Pages tanıtım ve kullanım rehberi](https://bunyaminkaya.github.io/Windows-ISO-Downloader/) · [Resmî indirme sayfası](https://bunyaminkaya.com/windows-iso-downloader/) · [GitHub sürüm notları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/tag/v3.6.17)

## İndir

| Paket | Boyut | Bağlantı |
| --- | ---: | --- |
| Windows x64 | 65,6 MB | [ZIP indir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.17/Windows-ISO-Downloader-win-x64.zip) |
| Windows ARM64 | 61,2 MB | [ZIP indir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.17/Windows-ISO-Downloader-win-arm64.zip) |
| Kaynak kod | 2,09 MB | [Kaynak ZIP](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.17/Windows-ISO-Downloader-V3.6.17-Kaynak.zip) |
| SHA-256 kontrol değerleri | — | [SHA256SUMS.txt](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.17/SHA256SUMS.txt) |

Normal kullanıcı paketlerinde yalnızca **Windows ISO Downloader.exe** bulunur. ZIP'i çıkarın ve uygulamayı çalıştırın. Ayrı kurulum veya .NET SDK kurulumu gerekmez. Fido, Inter yazı tipi ve lisans metinleri EXE içine gömülüdür. İmzalı geçiş arşivleri (`-IMZALI.zip`) otomatik güncelleme uyumluluğu içindir; yeni kurulumlarda normal ZIP paketlerini kullanın.

[En son GitHub yayını ve tüm yayın imzaları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/latest)

## Ekran görüntüsü

[![Windows ISO Downloader ana ekranı — 29 Aralık 2026](https://blogger.googleusercontent.com/img/b/R29vZ2xl/AVvXsEgYfR1FuBximDpdm5nrixMwEQ4gdxgl48oFTL6VjZvklIynlYFA56Tuy9dpJH0I3ysZO3S1CtgqMLwbYMBkHgcw19sbVFPKisyCU3xnwX8keDS9gYhqQXbBce3_ersXi9g-RHjXbVq97m2Akz3jrlYMCknzmJZrM3_D3g_x5riDxL-2bV0TzEHfqmhRpmc/s1600/2026-12-29-17-25-10-windows-iso-downloader.webp)](https://bunyaminkaya.github.io/Windows-ISO-Downloader/#ekranlar)

[29 Aralık 2026 tarihli ekran görüntülerinin tamamını inceleyin](https://bunyaminkaya.github.io/Windows-ISO-Downloader/#ekranlar)

## 3.6.17 Final — özellikler

- **Tek EXE:** Gerekli bileşenlerin ve lisansların gömülü olduğu x64 / ARM64 paketleri.
- **Güvenli otomatik güncelleme:** Uygun mimari, dosya boyutu, SHA-256 ve RSA-3072 yayıncı imzası denetlenir; kullanıcı onayıyla güncelleme ve geri alma yedeği oluşturulur.
- **Dinamik Windows sürüm kataloğu:** Desteklenen Microsoft kaynaklarında sunulan Windows 10 ve Windows 11 ISO seçeneklerinin yenilenmesi; Windows 10 mimari değişikliklerinde sürüm etiketi yeniden sorgulanır.
- **İndirme yöneticisi:** Windows 10 ve Windows 11 ISO dosyalarını sıraya ekleme, eş zamanlı en fazla iki ISO indirme, ayrı ilerleme göstergeleri ve hız sınırı.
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
3. **Dosyayı indir** ile kayıt konumunu belirleyin. Ayarlar menüsünden indirme yöneticisine, geçmişe ve ISO / sistem araçlarına ulaşabilirsiniz.
4. **Ayarlar → Güncellemeleri kontrol et** bölümünden uyumlu, imzalı bir yeni sürüm bulunduğunda kullanıcı onayıyla otomatik güncelleme başlatılabilir. Güven zinciriyle uyumlu olmayan eski kurulumlarda bu sürümün normal paketini ayrı bir klasöre elle çıkarın.

Güncelleme, uygun koşullarda çalışır ve doğrulama başarısız olduğunda kurulu dosyaları değiştirmez. Başarılı geçişte yalnızca doğrulanmış eski dağıtım dosyaları kurtarma arşivine taşınır; kişisel ISO dosyaları korunur. ZIP paketlerinin ayrı RSA-3072 imzaları bulunur; EXE dosyasının Authenticode imzası henüz yoktur ve Windows SmartScreen uyarısı gösterebilir. SHA-256, yayıncı imzasının yerini tutmaz.

## Kaynak kod ve doğrulama

- [3.6.17 sürümüne ait kaynak kod etiketi](https://github.com/bunyaminkaya/Windows-ISO-Downloader/tree/v3.6.17)
- [3.6.17 Final sürüm notları ve imzalı paketler](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/tag/v3.6.17)
- [GitHub Actions derleme ve doğrulama sonuçları](https://github.com/bunyaminkaya/Windows-ISO-Downloader/actions/runs/52937677519)

Kaynak koddan derlemek için **3.6.17 etiketindeki kaynakları** ve .NET 8 SDK'yı kullanın:

```powershell
dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-x64 --self-contained true
```

ARM64 için `win-arm64` kullanın. EXE'nin komut satırı seçeneklerini görmek için CMD'de `start /wait "" "Windows ISO Downloader.exe" --help` komutunu çalıştırın.

Windows x64 ve ARM64 derlemeleri, x64 çalışma zamanı, ZIP içeriği, SHA-256, RSA-3072 ve geri alma regresyon kontrolleri başarılıdır. Dört ZIP'in RSA-3072 imzaları ve SHA-256 değerleri doğrulanmıştır. Windows 10 x64/x86 ve Windows 11 x64/ARM64 için canlı Microsoft bağlantı çözümleme testleri ile mevcut bir Windows ISO'sunun salt okunur analizi başarılıdır. **3.6.16 → 3.6.17 canlı otomatik güncelleme saha testi kullanıcı tarafından başarıyla doğrulandı.** Tam ISO aktarımı ve fiziksel ARM64 cihaz testi ayrıca yapılmalıdır.

## Geliştirici ve diğer ücretsiz araçlar

**Bünyamin KAYA** — [bunyaminkaya.com](https://bunyaminkaya.com/)

- [UUP Studio](https://bunyaminkaya.com/uup-studio-windows-iso/) — Windows UUP dosyalarından ISO hazırlama.
- [Tunvek](https://bunyaminkaya.com/tunvek-ucretsiz-vpn/) — Cloudflare WARP bağlantısını yönetme.
- [DNS Hub](https://bunyaminkaya.com/dns-hub-programi/) — DNS sunucularını test etme ve değiştirme.
- [Windows Sürücü Yedekleme](https://bunyaminkaya.com/double-driver-surucu-yedekleme/) — Windows sürücülerini yedekleme ve geri yükleme.

Öneri ve hata bildirimi için [GitHub Issues](https://github.com/bunyaminkaya/Windows-ISO-Downloader/issues) bölümünü kullanabilirsiniz. [Fido](https://github.com/pbatard/Fido) ayrı bir GPL-3.0-or-later bileşenidir; Inter ve ilgili lisans metinlerine uygulamanın Hakkında → Lisanslar ve kaynak kod bölümünden ulaşılabilir.