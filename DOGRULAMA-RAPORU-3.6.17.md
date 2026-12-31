# Windows ISO Downloader 3.6.17 — 1. aşama doğrulama raporu

**31 Aralık 2026.** Kaynak test adayı; genel yayına hazır olduğu iddia edilmez.
Temel: kullanıcının 3.6.16 tek EXE kaynak ZIP'i. İmzalı 3.6.15 → 3.6.16 otomatik yükseltme kullanıcı tarafından daha önce doğrulandı. Bu çalışma 3.6.17'yi henüz yayınlamaz, imzalamaz veya mevcut kurulumun yerine geçirmez.

## Gerçekleştirilen değişiklikler

- Donanım tablosu: Windows 10 22H2 x64, Windows 11 x64/ARM64, Windows Server 2025 x64. Her sistem için minimum gereksinim ve ayrı durum. Ölçülemeyenler sarı; zorunlu olmayanlar nötr; karşılanmayan minimum kırmızı.
- Temel işlemci, RAM, disk/sistem bölümü, TPM, BIOS/UEFI ve Secure Boot bilgileri okunur. Sunucu komut seti, bellek tipi, ağ/depolama gibi kesin ölçülmeyen özellikler manuel inceleme gerektirir. Yükseltme/kurulum garantisi vermez.
- Windows 10 x86/x64 arasında geçişte resmi sürüm etiketi tekrar sorgulanır. Katalog önbelleği tam TTL sınırında sona erer.
- Test senaryoları: matris eşikleri, ARM64, x86, belirsiz değerler ve iki dil; WPF'de 13 satır/39 durum simgesi, iki tema ve üç pencere boyutu; indirme kuyruğunda iki eşzamanlı iş, üçüncünün beklemesi, duraklatma, devam, başarısız işin kaldırılması ve çıkış; hız sınırında paralel probe engeli, desteksiz HTTP Range geri dönüşü; ISO çoklu edisyon / ARM64 / bozuk indeks; katalog manuel yenileme.
- 3.6.16 UpdateTrust.json (RSA **açık anahtarı**) bayt düzeyinde korundu. Özel anahtar kullanılmadı. Tek EXE kaynak ve imza doğrulaması korunuyor.

## Bu oturumda fiilen çalıştırılan kontroller

| Test | Sonuç |
|---|---|
| test_about_links.py | PASS |
| test_auto_update.py | PASS |
| test_installer_sources.py | PASS: 61 gerekli/seçili dosya, app.manifest, Türkçe yol ve hazırlık simülasyonu |
| test_link_health.py | PASS: 6 senaryo |
| test_responsive_xaml.py | PASS |
| test_settings_scope.py | PASS |
| test_single_exe.py | PASS: kaynak/paket sözleşmesi (yayımlanmış EXE test edilmedi) |
| test_stage1.py | PASS |
| test_technical_tools.py | PASS |
| test_theme_fonts.py | PASS |
| test_ui_polish.py | PASS: 33 düğme, tablo yapısı/renk kontrastı, iki tema |

**11/11 Python kaynak/regresyon betiği başarılı**. Yapısal XML kontrolü WPF XAML derlemesinin yerine geçmez.
Bu çalışma ortamında .NET SDK, Windows PowerShell veya Windows masaüstü bulunmadığı için C# derleme, .NET davranış testleri, WPF çalışma zamanı testleri, gerçek donanım sorgusu, gerçek ISO bağlama, canlı link çözümleme ve ARM64 donanım testi burada çalıştırılamadı. Bunların senaryoları pakete dahil edildi.

## Windows üzerinde son doğrulama

1. ZIP'i yeni, boş bir klasöre çıkarın. Mevcut 3.6.16 dağıtım klasörünü değiştirmeyin.
2. .NET 8 SDK yüklü Windows'ta **TEKNIK-TESTLERI-CALISTIR.cmd** dosyasını çalıştırın. Testler programınızı güncellemez.
3. Çalışma sonunda oluşan **WID-3.6.17-TEST-SONUCU.log** dosyasını paylaşın. FAIL varsa yayımlamayın.
4. Mevcut Windows kurulum ISO'su varsa PowerShell'de paket klasöründen: .\TEKNIK-TESTLERI-CALISTIR.cmd -VerifyMicrosoftLinks -IsoPath "C:\Downloads\Windows.iso"
   (ISO yolunu gerçek dosyanızla değiştirin.) Microsoft testi yalnızca ISO URL'si çözer, ISO indirmez, bağlantı tokenları rapora yazılmaz. ISO testi var olan dosyayı salt okunur açar. Bu parametreler verilmezse bu iki canlı test SKIP sayılır.
5. Sonuçlar başarılıysa eski uygulamayı kapatın ve test betiğinin oluşturduğu WindowsISODownloader\bin\Release\net8.0-windows\Windows ISO Downloader.exe dosyasını çalıştırın. Bu aşamada Kurulum.cmd kullanmayın; kurulum betiği AppData altındaki eski yerel uygulama kopyasını değiştirebilir. Ayarlar → ISO ve sistem araçları → Windows uyumluluğu: Windows 10, 11, Server 2025 sütunlarını açık/koyu temada ve ekran boyutunu değiştirerek inceleyin.
6. Gerçek işlev kontrolü: indirme yöneticisinde üç farklı hedefe iş ekleyin; iki aktif ve bir bekleyen olduğunu doğrulayın. Birini duraklatıp devam ettirin. Biten dosyanın geçmişte olduğunu, program yeniden açıldıktan sonra kaldığını ve yalnızca geçmiş kaydını temizlemenin dosyayı silmediğini kontrol edin. Hız sınırı seçilen işe uygulanır; bu sürümün eşzamanlı toplam değil iş başına hız sınırı olduğunu unutmayın. Çok bağlantı yalnızca sınırsız hızda, sunucu desteklerse kullanılır; paralel parçalar duraklatmadan sonra yeniden başlar.
7. 3.6.17 sürümü ancak testlerden sonra x64/ARM64 tek EXE paketleri üretilip nihai arşivler mevcut yayıncı anahtarıyla imzalanarak yayımlanır. 3.6.16 → 3.6.17 otomatik güncelleme gerçek cihazda tekrar test edilmelidir. ARM64 donanım testi ayrı bir doğrulama olarak kalır.

## Gereksinim referansları

- Windows 10: https://support.microsoft.com/tr-tr/windows/experience/windows-10-system-requirements
- Windows 11: https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements
- Windows Server 2025: https://learn.microsoft.com/en-us/windows-server/get-started/hardware-requirements?pivots=windows-server-2025

Windows 10 x86 ve diğer Windows Server sürümleri bu ön kontrol matrisi kapsamında değildir. Windows 10 standart desteğinin sona erdiği unutulmamalıdır. TPM/Secure Boot, Server 2025 temel gereksinimleriyle Secured-core ve diğer özel özelliklerin gereksinimleri birbirine karıştırılmadan gösterilir.

Kaynak paketine eski 3.6.4 GitHub Pages HTML kopyası eklenmedi; mevcut genel yayın sayfası korunmalıdır.

## Windows Python UTF-8 düzeltmesi

Kullanıcının Türkçe Windows/Python 3.14 ortamında CP1254 ile kaynak okurken oluşan UnicodeDecodeError düzeltildi. Test başlatıcısı UTF-8 modunu zorunlu kılar; dosya okumaları UTF-8-SIG olarak açıkça tanımlandı. 11/11 kontrol, ASCII varsayılan yerel ayar ve UTF-8 modunun başlangıçta kapalı olduğu ortamda (-X utf8 ile), varsayılan kodlama uyarıları hata sayılarak tekrar geçti. Uygulamanın C# ve XAML kaynakları değişmedi; ürün sürümü 3.6.17 olarak kaldı. Gerçek Windows derleme ve çalışma zamanı testleri halen kullanıcı ortamında tamamlanmalıdır.

## Kullanıcının Windows test sonucu ve WPF tema testi düzeltmesi

Kullanıcının UTF-8 düzeltmeli paketi üzerinde paylaştığı Windows çalıştırma günlüğü:
- 11/11 Python testi ve 61 dosyalık kurulum kaynak hazırlama testi başarılı.
- WPF .NET 8 Release derlemesi başarılı: **0 uyarı, 0 hata**.
- Katalog, transfer, geçmiş, hız sınırlama, paket güvenliği, otomatik güncelleme sözleşmeleri, Windows 10/11/Server 2025 uyumluluk eşikleri ve 1190 boyut/DPI kontrolü başarılı.
- Gerçek WPF öğe sınırlarına ilişkin 240 kontrol başarılı. Test, koyu tema alt çubuğu renk/ayırıcı doğrulamasında durdu. Sonraki yerel WPF ve kuyruk denetimleri henüz sonuçlanmadı.

XAML'de ana pencere ve alt çubuk aynı dinamik BgBrush kaynağını kullanıyor; alt çubuk kenarlığı sıfır. Önceki test ölçüm için kök öğeleri pencereden ayırdığı halde uygulamanın tema kaynaklarını güncelliyordu. Bu durum dinamik kaynak invalidasyonunun ayrılmış öğelere ulaşmamasına neden olabilir; gerçek uygulamada renk hatası bulunduğu henüz kanıtlanmadı.

Bu revizyonda tema değiştirilirken gerçek kök öğeler ilgili pencerelerine geri bağlanıyor, dispatcher kaynak/binding değişikliklerini işliyor ve alt çubuğun hem pencere hem de uygulama paletiyle birebir aynı olduğu doğrulanıyor. Yazı ve bağlantı rengi kontrolleri ile sıfır kenarlık şartı korunuyor. Boyut testleri için kökler yeniden ayrılıyor. Ayarlar ve sistem araçları için de aynı tema geçişi prosedürü kullanılıyor. Test sırasında gerçek uygulama başlangıcının çalışmasını önleyen izole App alt sınıfı eklendi. Hata halinde beklenen ve gerçek renk değerleri günlükte ayrı ayrı yazılacak.

Uygulama kaynakları, güven anahtarı ve sürüm numarası değişmedi. Revizyon sonrası 11/11 Python testi tekrar başarılı; Windows üzerinde WPF çalışma zamanı testi yeniden yürütülmeden hata giderildi veya birinci aşama tamamlandı kabul edilmemelidir. Gerçek ISO, canlı Microsoft bağlantı doğrulaması, son yayın paketi ve cihazda otomatik güncelleme bu test revizyonunda yapılmadı.

## WPF App.xaml yükleme düzeltmesi — ikinci Windows test sonucu

Önceki WPF düzeltme paketini çalıştıran kullanıcının raporunda 11 Python testi, 61 dosyalık kaynak hazırlama, 0 uyarı / 0 hata ile WPF derlemesi ve tüm katalog/transfer/geçmiş/paket/uyumluluk regresyonları tekrar başarılı. Ancak yerel WPF testi önceki revizyondaki yeni SmokeApplication alt sınıfının App.InitializeComponent() çağrısında durdu. WPF, uygulama derlemesine ait App.xaml kaynağını ayrı test derlemesindeki alt sınıfa yüklemedi. Dolayısıyla önceki koyu tema kontrolü bu çalıştırmada yeniden test edilemedi.

Yeni düzeltme:
- Bu alt sınıf kaldırıldı. Derlenmiş App.xaml, gerçek WindowsISODownloader.App örneğine yükleniyor.
- App.xaml.cs dosyasında, yalnızca süreç içi yerel WPF testinin kullanacağı internal App(bool initializeRuntime) kurucusu eklendi. Uygulamanın normal public App() kurucusu daima true ile çalışır; mevcut CLI, güncelleme, gerçek pencere, ayarlar ve başlangıç işlemleri korunur. Test için false seçildiğinde OnStartup, kullanıcı ayarları, güncelleme işçisi ve ağ işlemlerinden önce döner. Herhangi bir komut satırı veya ortam değişkeniyle bu test modu açılamaz.
- Test, dispatcher'ı çalıştırdıktan sonra doğru App türünün ve gömülü AppFont kaynağının yüklenmiş olmasını ve gerçek pencere açılmamasını kontrol eder. Bu başlangıç kontrolü PASS olmadan geometri veya kuyruk testlerine geçmez.
- Koyu/açık tema beklenen gerçek renkleri, pencere/alt çubuk renk eşitliği, yazı/bağlantı rengi ve ayırıcısız çubuk koşulları korunur. Palet etkinleştirilmeden kontroller geçemez.
- Uygulamanın görünümü ve diğer işlevleri, UpdateTrust.json, 3.6.17 sürümü ve paket dosya listesi değiştirilmedi. Uygulama kaynaklarında yalnızca App.xaml.cs başlangıç/çıkış test izolasyonu değişikliği var.

11/11 Python testi yeniden yerel olarak başarılı. Bu ortamda Windows ve .NET SDK bulunmadığından yeni App kurucusu ve WPF çalışma zamanı derlemesi burada doğrulanamadı. ZIP'i boş klasöre çıkarıp TEKNIK-TESTLERI-CALISTIR.cmd ile tam yerel doğrulamayı tekrar yapın. İsterseniz doğrudan yalnızca kalan WPF testini önce PowerShell'de paket kökünden `dotnet run --project ".\Tests\ViewportWpfSmoke\ViewportWpfSmoke.csproj" -c Release` ile çalıştırabilirsiniz. Bu komut uygulamayı kurmaz, yayımlamaz ve ISO indirmez. Yeni WPF testi ve yerel donanım testi geçmeden 1. aşama tamamlandı denmemeli.

## 31 Aralık 2026 — Son Windows doğrulaması

Bu bölüm üstteki tarihsel bekleyen test notlarının yerini alır. Kullanıcının WPF-Baslangic-Duzeltme paketinden ilettiği üç başarılı günlük:
- 11/11 Python kontrolü, 61 dosya hazırlama, 0 uyarı/0 hata WPF derlemesi ve bütün .NET regresyonları: PASS.
- Yerel WPF: App.xaml doğru sınıfla yüklendi, normal başlangıç bastırıldı; 240 öğe sınırı, koyu #FF181B21/açık #FFF7F9FC alt çubuk (ayırıcı 0), tema ve dil, Inter Türkçe glifleri, kuyruk duraklatma/devam/hata/çıkış işlemleri: PASS.
- Yerel donanım toplama: Windows 10: 3 pass / 0 fail / 2 review; Windows 11: 4 pass / 1 fail / 4 review; Server 2025: 3 pass / 0 fail / 4 review. Bunlar cihaz ön kontrolü değerleridir, test çalışmasının sonucu PASS.
- Microsoft canlı bağlantı çözümleme: win10 x64, win10 x86, win11 x64, win11 arm64, tümü software.download.prss.microsoft.com üzerindeki ISO adresi: PASS. ISO verisi indirilmedi.
- Mevcut Windows ISO'su: salt okunur install.wim, 6 edisyon, Build/mimari okundu; dosya boyutu ve zaman damgası değişmedi: PASS.
- Önceki WPF-Duzeltme klasörünün SmokeApplication hatası tarihsel ve düzeltilmiş test adayı değildir.

Yayına hazırlık için GitHub 3.6.16 dalının RSA Modulus/Exponent değerleri karşılaştırıldı ve aynı bulundu. GitHub'daki açık anahtar dosyasının özgün baytları (son satır sonu dahil) korunur; özel anahtar talep edilmez. Final kaynak dalına yalnızca doğrulanmış değişiklikler taşınır. GitHub Actions x64/ARM64 derleme ve paket testleri, yayın ZIP imzaları, gerçek ISO aktarımı ve 3.6.16 → 3.6.17 otomatik güncellemesi ayrıca doğrulanmalıdır. Fiziksel ARM64 donanım testi yapılmamıştır.
