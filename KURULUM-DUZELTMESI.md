# v3.6.5 Aşama 1 — Kurulum düzeltmesi

**Raporlanan hata:** CSC CS1926, `%LOCALAPPDATA%\WID\build\app.manifest` bulunamadı.

**Neden:** Kaynak arşivinde `WindowsISODownloader/app.manifest` bulunuyordu. Kurulum betiği yalnızca belirli dosya uzantılarını kopyalıyordu ve `.manifest` uzantısını atlıyordu. .NET 8 SDK kurulumu veya Türkçe kullanıcı adı bu özel hatanın nedeni değildi.

**Düzeltme:**
- `Kurulum.ps1` manifesti zorunlu kaynak olarak kopyalar.
- Proje dosyasındaki ApplicationManifest, ApplicationIcon, Resource ve EmbeddedResource girdileri ve gerekli uygulama kaynakları derleme başlamadan denetlenir; Assets klasörü içeriği korunur.
- Kaynak ve hedef dosyaların mevcudiyeti ve boyutu denetlenir. Eksikler için derleme öncesi açık hata verilir.
- UTF-8 konsol kodlaması ayarlanır.
- GitHub Actions artık kullanıcı kurulumunun kullandığı kaynak kopyalama işlevi ile oluşturulan klasörden derleme alır.
- Windows PowerShell kaynak kopyalama regresyon testi eklendi.

**Kullanım:** ZIP'i yeni bir klasöre çıkarın. Çalışan eski Windows ISO Downloader pencerelerini kapatın. `WindowsISODownloader\Kurulum.cmd` dosyasını çalıştırın. Kurulum geçici build/publish klasörlerini yeniden oluşturur; sağlam bir .NET 8 SDK varsa tekrar kurulmaz. Kullanıcı ayarları ve indirme geçmişi silinmez. Mevcut v3.6.5 kaynak klasörünüz eksiksizse yalnızca yeni Kurulum.ps1 ile de değiştirebilirsiniz.

**Kontroller:** Python statik kaynak kontrolü ve Türkçe karakter/boşluk içeren klasördeki kopyalama simülasyonu 42 dosya için geçti. Eski manifest içerik olarak değiştirilmedi. Önceki statik kontroller tekrar çalıştırıldı. Bu ortamda Windows, .NET SDK ve PowerShell bulunmadığından gerçek PowerShell regresyonu ve EXE derlemesi çalıştırılamadı. Dolayısıyla bu paket kaynak önizlemesi olarak kalır; uygulamanın sürüm numarası 3.6.5'tir. Başka işlev veya ürün kataloğu değiştirilmedi.
