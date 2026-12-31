# Windows ISO Downloader 3.6.18

## Önemli: mevcut kullanıcılara tek seferlik manuel güncelleme

Önceki yayıncı özel anahtarı Windows yeniden kurulduğunda kaybolmuştur. 3.6.18, yeni RSA-3072 açık anahtarıyla derlenmiştir. Bu nedenle 3.6.17 ve daha eski sürümler yeni imzayı **güvenlik gereği kabul etmeyecektir**. Güvenlik doğrulaması devre dışı bırakılmamıştır.

1. Aşağıdan bilgisayarınıza uygun normal ZIP paketini indirin.
2. GitHub sürümündeki SHA256SUMS.txt ile SHA-256 değerini karşılaştırın.
3. Eski uygulamayı kapatın, EXE dosyasını yedekleyin ve yeni ZIP içindeki EXE ile değiştirin.
4. 3.6.18'i açın. Aynı yeni anahtarla imzalanan sonraki sürümler için otomatik güncelleme kullanılabilecektir.

## İndirme seçenekleri

| Bilgisayarınız | İndirme |
|---|---|
| Intel veya AMD 64 bit (x64) | [Windows x64 — İndir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-x64.zip) |
| ARM64 tabanlı Windows | [Windows ARM64 — İndir](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/download/v3.6.18/Windows-ISO-Downloader-win-arm64.zip) |

ZIP dosyasını çıkarıp Windows ISO Downloader.exe dosyasını çalıştırın. Normal paket tek EXE içerir; .NET SDK kurulumu gerekmez. 

**Diğer dosyalar:** `-IMZALI.zip` dört dosyalı paket biçimiyle uyumluluk içindir; elle indirmeniz gerekmez. Eski yayıncı anahtarını kullanan uygulamalarda bu paket de otomatik geçiş sağlamaz. `.sig` paket doğrulama imzalarıdır. SHA256SUMS.txt bütünlük kontrolü, kaynak ZIP ise geliştiriciler içindir. ZIP imzaları EXE Authenticode imzası değildir.

## Neler değişti?

- Ana ekran ve İndirme yöneticisi Windows 10/11 için aynı indirme sırasını kullanır.
- Duraklat düğmesi duraklama tamamlanınca Devam et olur; aynı seçim ve kayıt yoluyla sürdürür.
- Yeni ISO indir ile ikinci bir indirme eklenebilir. İki eşzamanlı iş desteklenir; diğerleri sırada bekler. Her işin ilerleme, hız ve kalan süre bilgisi ayrıdır.
- Microsoft bağlantı reddi (Sentinel) ayrı gösterilir. Bağlantı oluşturma sırayla yürütülür; açık sağlayıcı reddinde otomatik tekrar yapılmaz. Kullanıcı resmi Microsoft indirme sayfasını açabilir.
- İmzalı güncelleme, tek EXE yapısı, ISO analizi, geçmiş, hız sınırlama ve Windows 10/11/Server 2025 uyumluluk ön kontrolü korunur.

## Test durumu

- İlk 3.6.18 taslağının kaynak, Windows derleme, regresyon ve yerel WPF testleri başarılı. Yeni taslak aynı uygulama koduna yeni açık anahtarı gömer; CI tüm testleri yeniden çalıştırır.
- Kullanıcı eşzamanlı Windows 10/11 indirmelerinin çalıştığını gösterdi ve ARM64 dışında sorun olmadığını bildirdi.
- Fiziksel ARM64 cihaz testi yapılamadı. ARM64 paketinin otomatik derlenmesi fiziksel cihazda çalıştırma testi yerine geçmez.
- Microsoft bağlantılarının kullanılabilirliği sağlayıcıya bağlıdır; kısmi verinin sürdürülmesi sunucunun dosya/Range doğrulamasına bağlıdır.

[Geliştirici web sitesi](https://bunyaminkaya.com/windows-iso-downloader/) · [Kullanım rehberi](https://bunyaminkaya.github.io/Windows-ISO-Downloader/)
