# Windows ISO Downloader 3.6.18 — İndirme akışı güncellemesi

Bünyamin Kaya tarafından geliştirilen bağımsız Windows indirme aracı. Microsoft ürünü değildir. 3.6.18 sürümü ortak indirme sırası, duraklatma/devam ve bağlantı hata yönetimini iyileştirir.

Windows ISO ve desteklenen Microsoft kurulum dosyaları için ürün, sürüm, mimari ve dil seçimi sunar. x64 ve ARM64 uygulama paketleri bulunur.

- [Son sürüm ve paketler](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/latest)
- [Tanıtım ve kullanım](https://bunyaminkaya.github.io/Windows-ISO-Downloader/)
- [Resmî indirme sayfası](https://bunyaminkaya.com/windows-iso-downloader/)
- [Sürüm notları](SURUM-3.6.18.md)
- [Komut satırı kılavuzu](CLI-KILAVUZ.md)
- [Doğrulama raporu](DOGRULAMA-RAPORU-3.6.18.md)

## Mevcut kullanıcılar için önemli

Önceki yayıncı özel anahtarı Windows yeniden kurulduğunda kaybolmuştur. 3.6.18 yeni RSA-3072 açık anahtarı ile derlenir. 3.6.17 ve öncesinden **bir defaya mahsus manuel geçiş** gereklidir: [yayın sayfasından](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/tag/v3.6.18) uygun ZIP'i indirin, SHA-256 kontrolü yapın, eski uygulamayı kapatın ve EXE'yi yedekleyip değiştirin. İmza denetimi devre dışı bırakılmaz. Sonraki sürümler aynı yeni anahtarla imzalandığında otomatik güncelleme yeniden kullanılabilir.

## 3.6.18 — İndirme iş akışı
- Windows 10/11 ISO indirmeleri ve İndirme yöneticisi aynı sırayı kullanır.
- Ana ekrandaki Duraklat düğmesi, duraklatma bittiğinde Devam et olur; aynı hedef dosya ve seçimle sürdürür.
- Yeni ISO indir ile yeni seçim eklenebilir. En fazla iki iş eşzamanlı yürür; diğerleri bekler.
- İndirmeler düğmesi sırayı ve geçmişi doğrudan açar.
- Diğer ürünler önceki tekli indirme yolunu korur ve düğme İptal olarak etiketlenir.
- Microsoft bağlantı reddi (Sentinel) ayrı gösterilir, otomatik tekrar yapılmaz, bağlantı çözümlemeleri sırayla yürütülür; kullanıcı resmi indirme sayfasını açabilir.
- 12 Python kaynak/yapı testi ve kullanıcının son Windows teknik testleri başarılı. Kullanıcı eşzamanlı indirmede sorun olmadığını bildirdi. Fiziksel ARM64 testi yapılamadı.

## 3.6.17 teknik geliştirmeleri (önceki yayın)

- Windows 10, Windows 11 ve Windows Server 2025 donanım ön kontrol matrisi.
- Windows 10 mimari geçişinde dinamik katalog yenilemesi ve önbellek süre sınırı düzeltildi.
- Çok bağlantılı indirme, hız sınırlama, seçili ISO'yu sıraya alma, bekleme/duraklatma, yeniden deneme, indirme geçmişi ve ISO analizi için genişletilmiş regresyon testleri.
- Windows'ta `TEKNIK-TESTLERI-CALISTIR.cmd` ile .NET ve WPF testleri; isteğe bağlı mevcut ISO ve canlı Microsoft bağlantı çözümleme testleri.

## Önceki sürümden korunan özellikler

- Tek EXE içeren x64 ve ARM64 ZIP paketleri; Fido ve lisanslar gömülü.
- Dört dosyalı uyumluluk arşivleri ve yeni kurulumlar için tek EXE; eski açık anahtardan otomatik geçiş yoktur.
- Güncelleme sonrası değiştirilmemiş eski yardımcı dosyalar geri alınabilir arşive taşınır.

- Windows 11 26H2 ve 25H2 ISO seçenekleri: x64 ve ARM64. Windows 10 22H2: x64 ve x86.
- Pencere boyutuna ve DPI ölçeğine orantılı uyum; ana kaydırma, açılır menü ve SHA-256 hizası iyileştirmeleri.
- Hakkında bölümüne [Windows Sürücü Yedekleme](https://bunyaminkaya.com/double-driver-surucu-yedekleme/), [DNS Hub](https://bunyaminkaya.com/dns-hub-programi/), [UUP Studio](https://bunyaminkaya.com/uup-studio-windows-iso/) ve [Tunvek VPN](https://bunyaminkaya.com/tunvek-ucretsiz-vpn/) bağlantıları eklendi.
- Önceki Office, Server, indirme ve doğrulama özellikleri korunuyor. ISO erişimi Microsoft kaynaklarına bağlıdır.


Normal ZIP içinden yalnızca Windows ISO Downloader.exe dosyasını çıkarın. Özel sürüme/mimariye uygun -IMZALI.zip paketleri dört dosyalı biçim uyumluluğu içindir; elle indirmeniz gerekmez. Paketler self-contained'dır; .NET SDK gerekmez. Genel yayında her ZIP için ayrı RSA-3072 .sig dosyası bulunur; EXE dosyaları Authenticode ile imzalanmamıştır.

Kaynak derleme: `dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-x64 --self-contained true` (ARM64 için `win-arm64`).

İndirilen değerlendirme ürünlerinin süre ve lisans koşulları geçerlidir. Dosya indirmek kullanım veya etkinleştirme hakkı vermez. Fido ayrı bir GPL-3.0-or-later bileşenidir; lisans metni dağıtıma dahildir.

## Doğrulama

31 Aralık 2026: Windows .NET 8 Release derlemesi 0 uyarı/0 hata; 11 kaynak testi, 61 kaynak hazırlama kontrolü, 1190 boyut/DPI kontrolü, 240 gerçek WPF öğe kontrolü, kuyruk ve tema regresyonları başarılı. Kullanıcı Windows üzerinde gerçek donanım sorgusunu, dört canlı Microsoft ISO bağlantısını ve salt okunur install.wim analizini (6 edisyon) doğruladı. Kullanıcı 3.6.16 → 3.6.17 otomatik güncellemesini doğruladı. Gerçek ISO aktarımı ve fiziksel ARM64 cihaz testi ayrı doğrulamalardır. Bu bölüm önceki sürüme aittir.
