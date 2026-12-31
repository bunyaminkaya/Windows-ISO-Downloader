# Windows ISO Downloader 3.6.18

## İndirme seçenekleri

| Bilgisayarınız | İndirme |
|---|---|
| Intel veya AMD 64 bit (x64) | [Windows x64 — İndir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-x64.zip) |
| ARM64 tabanlı Windows | [Windows ARM64 — İndir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-arm64.zip) |

ZIP dosyasını çıkarıp Windows ISO Downloader.exe dosyasını çalıştırın. Normal paket tek EXE içerir; .NET SDK kurulumu gerekmez. Mevcut kullanıcılar Ayarlar üzerinden güncellemeyi kontrol edebilir.

**Diğer dosyalar:** `-IMZALI.zip` önceki otomatik güncelleme altyapısıyla uyumluluk içindir; elle indirmeniz gerekmez. `.sig` paket doğrulama imzalarıdır. SHA256SUMS.txt bütünlük kontrolü, kaynak ZIP ise geliştiriciler içindir. ZIP imzaları EXE Authenticode imzası değildir.

## Neler değişti?

- Ana ekran ve İndirme yöneticisi Windows 10/11 için aynı indirme sırasını kullanır.
- Duraklat düğmesi duraklama tamamlanınca Devam et olur; aynı seçim ve kayıt yoluyla sürdürür.
- Yeni ISO indir ile ikinci bir indirme eklenebilir. İki eşzamanlı iş desteklenir; diğerleri sırada bekler. Her işin ilerleme, hız ve kalan süre bilgisi ayrıdır.
- Microsoft bağlantı reddi (Sentinel) ayrı gösterilir. Bağlantı oluşturma sırayla yürütülür; açık sağlayıcı reddinde otomatik tekrar yapılmaz. Kullanıcı resmi Microsoft indirme sayfasını açabilir.
- İmzalı güncelleme, tek EXE yapısı, ISO analizi, geçmiş, hız sınırlama ve Windows 10/11/Server 2025 uyumluluk ön kontrolü korunur.

## Test durumu

- Kaynak testleri ve kullanıcının son Windows derleme, regresyon ve yerel WPF testleri başarılı.
- Kullanıcı eşzamanlı Windows 10/11 indirmelerinin çalıştığını gösterdi ve ARM64 dışında sorun olmadığını bildirdi.
- Fiziksel ARM64 cihaz testi yapılamadı. ARM64 paketinin otomatik derlenmesi fiziksel cihazda çalıştırma testi yerine geçmez.
- Microsoft bağlantılarının kullanılabilirliği sağlayıcıya bağlıdır; kısmi verinin sürdürülmesi sunucunun dosya/Range doğrulamasına bağlıdır.

[Geliştirici web sitesi](https://bunyaminkaya.com/windows-iso-downloader/) · [Kullanım rehberi](https://bunyaminkaya.github.io/Windows-ISO-Downloader/)
