# Windows ISO Downloader v3.6.6 — Aşama 1 arayüz düzeltmesi

**Temel:** Kurulum düzeltmesi uygulanmış v3.6.5 kaynak paketi.
**Durum:** Kaynak önizlemesi. Windows EXE derlemesi ve gerçek pencere çalıştırma testi henüz yapılmadı.

## Kullanıcı talebi doğrultusunda yapılanlar

- İndirme sırası ve Geçmiş sekmelerinin Windows varsayılan beyaz başlık şablonu kaldırıldı. Pasif, seçili, üzerine gelinen ve klavye odaklı sekmeler mevcut koyu/açık tema kaynaklarından renk alır. Seçili sekme vurgu rengiyle ayrılır. Liste öğeleri aynı tema renklerini kullanır.
- Hız seçimi menüsünün yazı boyutu 14 DIP, yüksekliği 38 DIP; araç çubuğu düğmeleriyle uyumlu. Ana ekrandaki mevcut 20 DIP seçili değer boyutu korunur.
- Ortak ComboBox stilinde metin karakteri ile yapılan ok kaldırıldı; yuvarlatılmış uçlu çizgisel chevron kullanılır. Ok açılınca yukarı döner; tüm mevcut ComboBox'lar (ana ekran, hız ve Office kanal menüsü) aynı stili kullanır.
- Inter 4.001 Regular, Bold, Italic ve Bold Italic font dosyaları orijinal halleriyle WPF Resource olarak gömüldü. Türkçe karakterler font cmap tablosunda doğrulandı. Font lisansı kaynak pakette, gömülü kaynakta ve kurulum/dağıtım klasöründe INTER-OFL.txt olarak korunur. Uygulamanın kendi pencereleri, seçim alanları, düğmeler, metin kutuları ve SHA-256 alanları ortak AppFont kaynağını kullanır. Windows tarafından yönetilen sistem iletişim kutuları ve başlık çubuğu yazısı işletim sistemi tarafından belirlenir. Kaynak font referansı Microsoft'un belgelenmiş bağıl Component yöntemini kullanır: https://learn.microsoft.com/dotnet/desktop/wpf/advanced/packaging-fonts-with-applications
- İndirme yöneticisi ve Hakkında pencerelerinin yerel başlık çubuğu tema değişikliğini izler; Office seçenekleri ve dosya bilgi pencereleri de tema ve ortak font referansını kullanır. Windows'un desteklediği yerel başlık çubuğu görünümü korunur.
- Hakkında bölümüne görseldeki sırayla UUP Studio, Tunvek, DNS Hub ve Sürücü Yedekleme açıklamaları ile Sayfayı aç bağlantıları eklendi. Dört URL ve eski iletişim bağlantıları korunur; orijinal uzun makale adları bağlantıların ipucunda, kısa adlar ve açıklamalar görünür olarak kullanılır. Türkçe/İngilizce kaynakları birlikte güncellendi.
- Mevcut 23 ürün kataloğu, indirme yöneticisi ve geçmiş, bağlantı çözümleme, doğrulama, sürüm kontrolü ve diğer işlevler korunur. v3.6.5'teki manifest kurulum düzeltmesi korunur.

## Doğrulama

- Statik XAML, görünüm ve bağlantı testleri geçti.
- Sekme metni ile zemin renkleri için koyu/açık tema kontrastı hesaplandı; test edilen normal, seçili ve hover renk çiftleri 4.5:1'in üzerinde (en düşük 5.93:1).
- 47 derleme girdisinin varlığı ve Türkçe karakterli klasörde kopyalama simülasyonu başarılı; orijinal DPI manifesti korundu.
- Dört Inter dosyasının gömülü kaynak referansı, lisans ve Türkçe karakter kapsamı kontrol edildi.
- Mevcut ürün kataloğu ve indirme işlevleri kaynak dosyaları önceki paketle karşılaştırıldı.
- Windows'a özel WPF smoke testine gerçek Inter kaynak çözümlemesi, hız menüsü yazısı, vektör ok, seçili/pasif sekmelerin koyu ve açık tema renkleri ve Hakkında açıklamaları eklendi. Bu test ile gerçek Windows derlemesi mevcut ortamda .NET SDK/WPF bulunmadığı için çalıştırılmadı.

## Kurulum

Önce çalışan eski uygulamayı kapatın. ZIP'i yeni bir klasöre çıkarıp `WindowsISODownloader\Kurulum.cmd` dosyasını çalıştırın. Sağlam .NET 8 SDK otomatik olarak kullanılır; yeniden kurulum gerekmez. Kurulum, geçici derleme klasöründeki manifest ve gömülü font dosyalarını denetler. Programın ayarları ve indirme geçmişi korunur.
