# Windows ISO Downloader 3.6.4 — doğrulama raporu
21 Aralık 2026

- Hakkında penceresindeki dört bağlantının adresi, Türkçe başlıklarının birebir eşleşmesi, İngilizce karşılıkları, bağlantı olayları, tema kaynakları, mevcut iletişim bağlantıları ve kaydırma dışındaki Kapat düğmesi otomatik olarak kontrol edildi.
- Önceki ana pencere XAML/DPI yapısı ve 1.190 yerleşim kontrolü, 37 indirme, 13 devam/yeniden deneme, 498 ek kontrol, 29 Windows medya kontrolü ve Server katalog kontrolleri geçti.
- 37 Fido, 4 SDK sağlık, Office kurulum betiği taklit ve 6 Python bağlantı sağlığı testi geçti.
- Yerel 3.6.4 hazırlığında Windows WPF projesi ve WPF smoke test projesi 0 uyarı, 0 hata ile derlendi. GitHub ana dalına birleştirilirken daha önce Windows üzerinde doğrulanan CLI başlangıç düzeltmesi korunmuştur. x64 ve ARM64 self-contained EXE'ler üretildi; PE, uygulama sürümü, gömülü Fido, 8.0.34 çalışma zamanı ve DPI bildirimi kontrol edildi.
- Yeni linklerin canlı HTTP yanıtları veya gerçek Windows üzerinde varsayılan tarayıcıda açılması test edilmedi. WPF görsel testi ve etkileşimli pencere testleri Linux ortamında yapılmadı.
- Canlı ISO sorguları ve tam indirmeler yeniden yürütülmedi; mevcut indirme kodu ve katalogları değişmedi. EXE'ler Authenticode ile imzalanmadı. Mevcut .NET 8 hedefi değiştirilmedi.
- Önceki doğrulama raporu DOGRULAMA-RAPORU-3.6.3.md olarak korunmuştur.
