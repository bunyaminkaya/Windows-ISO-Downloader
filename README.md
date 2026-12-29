# Windows ISO Downloader 3.6.16

Bünyamin Kaya tarafından geliştirilen bağımsız Windows indirme aracı. Microsoft ürünü değildir.

Windows ISO ve desteklenen Microsoft kurulum dosyaları için ürün, sürüm, mimari ve dil seçimi sunar. x64 ve ARM64 uygulama paketleri bulunur.

- [Son sürüm ve paketler](https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/latest)
- [Tanıtım ve kullanım](https://bunyaminkaya.github.io/Windows-ISO-Downloader/)
- [Resmî indirme sayfası](https://bunyaminkaya.com/windows-iso-downloader/)
- [Sürüm notları](SURUM-3.6.16.md)
- [Komut satırı kılavuzu](CLI-KILAVUZ.md)
- [Doğrulama raporu](DOGRULAMA-RAPORU.md)

## 3.6.16 ile gelen yenilikler

- Tek EXE içeren x64 ve ARM64 ZIP paketleri; Fido ve lisanslar gömülü.
- v3.6.15 için dört dosyalı imzalı geçiş arşivleri, yeni kurulumlar için tek EXE.
- Güncelleme sonrası değiştirilmemiş eski yardımcı dosyalar geri alınabilir arşive taşınır.

- Windows 11 26H2 ve 25H2 ISO seçenekleri: x64 ve ARM64. Windows 10 22H2: x64 ve x86.
- Pencere boyutuna ve DPI ölçeğine orantılı uyum; ana kaydırma, açılır menü ve SHA-256 hizası iyileştirmeleri.
- Hakkında bölümüne [Windows Sürücü Yedekleme](https://bunyaminkaya.com/double-driver-surucu-yedekleme/), [DNS Hub](https://bunyaminkaya.com/dns-hub-programi/), [UUP Studio](https://bunyaminkaya.com/uup-studio-windows-iso/) ve [Tunvek VPN](https://bunyaminkaya.com/tunvek-ucretsiz-vpn/) bağlantıları eklendi.
- Önceki Office, Server, indirme ve doğrulama özellikleri korunuyor. ISO erişimi Microsoft kaynaklarına bağlıdır.


Normal ZIP içinden yalnızca Windows ISO Downloader.exe dosyasını çıkarın. Özel sürüme/mimariye uygun -IMZALI.zip paketleri v3.6.15 otomatik geçişi içindir; elle indirmeniz gerekmez. Paketler self-contained'dır; .NET SDK gerekmez. Her ZIP için RSA-3072 .sig dosyası yayınlanır; EXE dosyaları Authenticode ile imzalanmamıştır.

Kaynak derleme: `dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-x64 --self-contained true` (ARM64 için `win-arm64`).

İndirilen değerlendirme ürünlerinin süre ve lisans koşulları geçerlidir. Dosya indirmek kullanım veya etkinleştirme hakkı vermez. Fido ayrı bir GPL-3.0-or-later bileşenidir; lisans metni dağıtıma dahildir.
