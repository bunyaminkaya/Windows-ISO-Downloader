# Windows ISO Downloader 3.6.7 — 1. Aşama, Paket 2

> Tarihsel kayıt: 3.6.10 ile ISO arşivi ve kurulum USB özellikleri iptal edilmiştir. Güncel kapsam için GELISTIRME-PLANI-GUNCEL.md dosyasına bakın.

**Temel:** v3.6.6 Inter arayüzü kaynak paketi. **Durum:** Teknik kaynak önizlemesi (Windows EXE ve gerçek cihaz testleri bekliyor). Yeni genel tasarım ve katalog genişlemesi sonraki aşamalara bırakıldı.

## Yeni araçlar

Ana ekran → **ISO ve sistem araçları**.

- **ISO analizi:** Seçilen ISO salt okunur bağlanır. Windows WIMGAPI üzerinden sources/install.wim, install.esd veya install.swm üstverisi okunur. Edisyon, sayısal sürüm/Build, mimari, dil(ler), varsayılan dil ve varsa SPBUILD gösterilir. Dosya adından sürüm tahmini yapılmaz. ESD/SWM desteği yüklü Windows WIMGAPI yeteneklerine bağlıdır; okunamayan medya hata olarak bildirilir. ISO içindeki hiçbir uygulama çalıştırılmaz. SHA-256 ayrıca hesaplanabilir; güvenilir resmi değerle karşılaştırmak kullanıcıya aittir. Daha önce kullanıcı tarafından bağlanmış ISO ayrılmaz. Bağlama/detach zaman aşımında Explorer'da kontrol gerekebilir.
- **Windows 11 donanım ön kontrolü:** İşlemci çekirdek/hız/bit, RAM, sistem diski kapasitesi ve boş alanı, TPM sürümü/hazır durumu, UEFI ve Secure Boot gösterilir. CPU onaylı model listesi, grafik/WDDM ve ekran gereksinimleri manuel inceleme olarak işaretlenir; kesin uygunluk iddiası yok. PC Health Check, resmi gereksinimlerle doğrulanmalıdır. BIOS ve kayıt defteri değiştirilmez.
- **ISO arşivi:** Kullanıcının seçtiği dizini (isteğe bağlı alt dizinleri) tarar, ISO dosyalarını aratır, boyut ve tarih gösterir, analize gönderir, klasörü açar ve onayla aynı sürücüde taşır/yeniden adlandırır. Bağlantı ve junction'lar takip edilmez, mevcut dosya üzerine yazılmaz. Tarama sınırlıdır ve iptal edilebilir; silme veya çapraz sürücü taşıma yok.
- **Kurulum USB (sınırlı önizleme):** UEFI için yalnızca önceden FAT32 biçimlendirilmiş, boş ve doğrulanmış çıkarılabilir USB hedeflerinde Windows kurulum dosyalarını kopyalar. İçerik, boş alan, aygıt/volume kimliği kontrol edilir; harf yazma ve ayrıca açık onay gerekir. Her dosya SHA-256 ile yeniden okunup doğrulanır. Biçimlendirme, bölüm silme, önyükleme kaydı değiştirme, mevcut dosya üzerine yazma ve 4 GiB üzeri WIM bölme yok. Bu nedenle büyük install.wim içeren ISO'lar, legacy BIOS ve sabit olarak tanınan USB diskler desteklenmez. İptal edilen kopyalar otomatik silinmez; gerçek cihazda önyükleme denenmelidir. USB özelliği gerçek aygıtta doğrulanana kadar geliştirme önizlemesidir.

## İndirme yöneticisi

Yeni **Çok bağlantı** seçeneği (varsayılan kapalı). Yalnız Windows 10/11 ISO kuyruk işlerinde, sınırsız hız seçilmişse ve sunucu uygun Range desteği ile güçlü ETag sağlıyorsa üç paralel bağlantı kullanılır. Her aralığın ETag, içerik aralığı, toplam uzunluğu, biçimi ve bayt sayısı ayrı doğrulanır. Bir aralık geçersizse parçalar kullanılmaz; tek bağlantılı mevcut güvenli motor devreye girer. Tam dosya SHA-256 hesaplanır; bilinen resmi değer varsa doğrulanır. Hız limiti seçili veya mevcut yarım dosya varsa tek bağlantı kullanılır. Paralel aktarım duraklatılırsa parçalar yeniden indirilir; mevcut tek bağlantılı indirme yarım dosyaları korunur. Ani kapanmada paralel geçici dosyanın temizlenmesi garanti edilmez.

## 11 teknik başlık için durum

| Başlık | Durum |
|---|---|
| Otomatik güncelleme | Güvenlik doğrulama altyapısı mevcut; otomatik EXE değiştirme ve rollback henüz yok. İmzalı dağıtım/test gerekiyor. |
| Dinamik sürüm kataloğu | Windows 10/11 için önceki pakette kaynak tabanlı yenileme; tüm ürün katalogları değil. |
| İndirme yöneticisi | Önceki pakette Windows 10/11 ISO kuyruğu ve en fazla 2 eşzamanlı iş; bu pakette paralel bağlantı seçeneği. |
| İndirme geçmişi | Önceki pakette yerel geçmiş, SHA-256 ve klasör erişimi. |
| ISO analiz aracı | Yeni kod hazır; gerçek Windows medya testi gerekli. |
| Akıllı bağlantı yenileme | Önceki pakette yetkisiz/süresi dolmuş bağlantı için kimlik korumalı URL yenileme. |
| Bilgisayar uyumluluk kontrolü | Donanım ön kontrolü eklendi, tam uygunluk kararı verilmez. |
| Çok bağlantılı indirme | İsteğe bağlı üç bağlantı eklendi; Windows canlı indirme testi gerekli. |
| Hız sınırlama | Önceki pakette iş başına hız sınırı; paralel mod ile aynı anda kullanılmaz. |
| ISO arşiv yöneticisi | Yeni kod hazır; Windows dosya sistemi testi gerekli. |
| Önyüklenebilir USB | FAT32/UEFI kopyalama önizlemesi; büyük WIM, BIOS, biçimlendirme ve gerçek boot testi tamamlanmadı. |

## Doğrulama ve kurulum

- Önceki ve yeni Python statik kaynak kontrolleri geçirildi (XAML, temalar/Inter, düğmeler, kaynak manifesti, güvenlik kontrolleri, bağlantı testi mantığı).
- C# birim testleri ve Windows WPF smoke testleri genişletildi; bu ortamda .NET 8 SDK / Windows olmadığı için çalıştırılmadı. Gerçek ISO, USB aygıtı ve Microsoft sunucusunda paralel indirme denenmedi.
- Yeni arşivi açıp eski program kapalıyken `WindowsISODownloader\\Kurulum.cmd` çalıştırın. Önceki app.manifest düzeltmesi korunur ve yeni derleme girdileri zorunlu kaynak listesinde yer alır.
- Genel yayın için Windows x64/ARM64 derleme, WPF ve fiziksel USB testi, canlı indirme ve imzalama doğrulaması gereklidir. Github'a yayın yapılmadı.

Microsoft resmi referansları: [Windows 11 gereksinimleri](https://www.microsoft.com/windows/windows-11-specifications), [WIMGAPI](https://learn.microsoft.com/windows/win32/api/wimgapi/), [USB ile Windows kurulumu](https://learn.microsoft.com/windows-hardware/manufacture/desktop/install-windows-from-a-usb-flash-drive).
