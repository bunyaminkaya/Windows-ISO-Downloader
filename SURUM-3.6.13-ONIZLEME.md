# Windows ISO Downloader 3.6.13 — Durum çubuğu ve Ayarlar boşluğu

- Ayarlar kartları ile dikey kaydırma çubuğu arasında, çubuk görünürken sol dış boşluğa eşit 18 DIP aralık.
- Ana ekranın büyük tanıtım bandı ve ziyaret düğmesi kaldırıldı; ilk açılış yüksekliği 850 yerine 690 DIP. Pencere yeniden boyutlandırılabilir.
- Pencerenin en altında, içerik ölçeklemesinden bağımsız ince durum çubuğu: solda “Geliştirici: Bünyamin KAYA”, sağda tıklanabilir ve altı çizili https://bunyaminkaya.com. Türkçe/İngilizce, Inter ve açık/koyu/sistem teması mevcut tasarım kaynaklarını kullanır.
- SHA-256, indirme yöneticisi, geçmiş, ISO analizi, Windows 11 ön kontrolü, ürün kataloğu ve v3.6.12 otomatik güncelleme altyapısı korunur.

Yayıncı: Önceden yapılandırılmış UpdateTrust.json (açık anahtar) dosyanızı yeni kaynağa taşıyın. Daha önce imzalanmış yayın zincirini değiştirmeyin. Ayrıntılar OTOMATIK-GUNCELLEME.md.

10 statik test betiği başarılı; iki temadaki durum çubuğu yazı kontrastı da kontrol edilmiştir. WPF gerçek pencere boyutu, tema ve kaydırma boşluğu kontrolleri Windows smoke testine eklendi; bu ortamda .NET SDK ve Windows bulunmadığından çalıştırılamadı. Bu dosya kaynak önizlemesidir; yayın öncesi Windows derleme ve işlev testleri gerekir.
