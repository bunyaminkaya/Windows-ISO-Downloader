# Windows ISO Downloader — güncel 3 aşamalı geliştirme planı

29 Aralık 2026 · v3.6.15 kaynak önizlemesi

## 1. Aşama — 9 teknik ve işlevsel geliştirme

Kod hazır ifadesi kaynak önizlemesinde bulunduğunu gösterir; Windows derleme / işlev testleri tamamlanmadan bitmiş sayılmaz.

| Geliştirme | Öncelik | Durum |
|---|---|---|
| Otomatik güncelleme | Çok yüksek | Kod hazır — imzalı yayın yapılandırması ve gerçek Windows kurulum/geri alma testi bekliyor |
| Dinamik sürüm kataloğu | Çok yüksek | Kod hazır; Windows kaynak testleri gerekli |
| İndirme yöneticisi | Çok yüksek | Kod hazır |
| İndirme geçmişi | Yüksek | Kod hazır |
| ISO analiz aracı | Yüksek | Kod hazır |
| Akıllı bağlantı yenileme | Yüksek | Kod hazır |
| Bilgisayar uyumluluk kontrolü | Yüksek | Ön kontrol kodu ve tablo hazır; tüm donanım gereksinimleri otomatik doğrulanmaz |
| Çok bağlantılı indirme | Orta | Kod hazır; sunucu desteğine bağlı |
| Hız sınırlama | Orta | Kod hazır |

İptal edilen kapsam: ISO arşiv yöneticisi ve önyüklenebilir USB hazırlama. Bu iki ürün içi araç uygulamadan ve aktif yapılacaklar listesinden çıkarılmıştır.

## 2. Aşama — görsel tasarım

Sol kategorili, erişilebilir ve DPI uyumlu ana ekran; Inter yazı tipi ve tutarlı düğme/açılır menü tasarımı, ürün bilgi paneli, kayıt konumu, ilerleme göstergesi, açık/koyu/sistem tema desteği. Ayarlar altında dil, tema, güncelleme kontrolü, indirme yöneticisi/geçmiş ve ISO/sistem araçları (yalnızca ISO analizi ve Windows 11 uyumluluğu). Hakkında ve geliştiricinin diğer araç bağlantıları korunur. v3.6.13: ana ekrandaki tanıtım bandı yerine sabit tema uyumlu alt durum çubuğu; Ayarlar kaydırma çubuğu boşluğu düzenlendi. v3.6.14: alt geliştirici bilgileri ayırıcı çizgi olmadan ana pencere arka planıyla bütünleşir. 

## 3. Aşama — ürün kataloğu

Hedef 23 ana üründen 45+ seçeneğe geçiş; yalnızca doğrulanmış resmi kaynaklar, paket türlerinin açık etiketlenmesi ve bağlantı testleri.

- Windows: Windows 11 Enterprise, Insider Preview (izin durumuna göre), Microsoft Media Creation Tool (resmi aracı indirme seçeneği; program içinde USB hazırlama yok), Windows 11 Installation Assistant, PC Health Check.
- Office: LTSC Professional Plus 2024, LTSC Standard 2024, LTSC 2021, Visio 2024, Project 2024, Office Deployment Tool.
- Microsoft araçları: PowerShell 7, Edge WebView2 Runtime, WinGet, WSL, DirectX End-User Runtime, Windows Admin Center.
- Geliştirme: Windows SDK, Windows App SDK Runtime, .NET Framework 4.8/4.8.1 ve Developer Pack.
- SQL Server: SQL Server 2025 Express, SSMS, Express LocalDB, resmi SQL Server bağlantı sürücüleri.
- Windows Güncellemeleri: Microsoft Update Catalog üzerinden KB araması, mimari ve tür filtreleri, resmi paket bağlantısı.

Yeni ürünler geliştirme hedefidir; henüz eklenmiş/indirilebilir oldukları anlamına gelmez.
