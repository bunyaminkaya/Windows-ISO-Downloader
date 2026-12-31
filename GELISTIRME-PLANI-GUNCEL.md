# Windows ISO Downloader — güncel 3 aşamalı geliştirme planı

31 Aralık 2026 · v3.6.17 yayın hazırlığı (önceki kararlı yayın 3.6.16)

## 1. Aşama — 10 teknik ve işlevsel geliştirme

| Geliştirme | Öncelik | Durum |
|---|---|---|
| İmzalı otomatik güncelleme | Çok yüksek | Tamamlandı: kullanıcı 3.6.15 → 3.6.16 otomatik geçişini doğruladı |
| Tek EXE paket yapısı | Yüksek | Tamamlandı; anahtar ve gömülü kaynaklar korunuyor |
| Dinamik sürüm kataloğu | Çok yüksek | Tamamlandı; 4 canlı Microsoft ISO bağlantısı başarılı |
| İndirme yöneticisi | Çok yüksek | WPF ve kuyruk regresyonları başarılı; tam ISO aktarımı saha testi |
| İndirme geçmişi | Yüksek | Kalıcılık ve güvenli temizleme regresyonları başarılı |
| ISO analiz aracı | Yüksek | Gerçek ISO salt okunur analiz başarılı (6 edisyon) |
| Akıllı bağlantı yenileme | Yüksek | Regresyon başarılı; gerçek süre dolan bağlantı saha testi |
| Çok bağlantılı indirme | Orta | Paralel aktarım ve geri dönüş regresyonları başarılı |
| Hız sınırlama | Orta | Hız sınırı regresyonu başarılı; gerçek aktarım saha testi |
| Windows uyumluluk kontrolü | Yüksek | Windows 10 / 11 / Server 2025 matrisi; .NET, WPF ve gerçek donanım sorgusu başarılı |

Teknik geliştirme ve Windows çalışma zamanı doğrulamaları başarılı. Yayın öncesi x64/ARM64 final derlemeleri, güvenli paket imzaları ve canlı sürüm geçişi; gerçek ISO aktarımı ile fiziksel ARM64 cihaz doğrulaması ayrı izlenir.

İptal edilen kapsam: ISO arşiv yöneticisi ve önyüklenebilir USB hazırlama. Bu iki ürün içi araç uygulamadan ve aktif yapılacaklar listesinden çıkarılmıştır.

## 2. Aşama — görsel tasarım

Sol kategorili, erişilebilir ve DPI uyumlu ana ekran; Inter yazı tipi ve tutarlı düğme/açılır menü tasarımı, ürün bilgi paneli, kayıt konumu, ilerleme göstergesi, açık/koyu/sistem tema desteği. Ayarlar altında dil, tema, güncelleme kontrolü, indirme yöneticisi/geçmiş ve ISO/sistem araçları (yalnızca ISO analizi ve Windows 10 / 11 / Server 2025 uyumluluk ön kontrolü). Hakkında ve geliştiricinin diğer araç bağlantıları korunur. v3.6.13: ana ekrandaki tanıtım bandı yerine sabit tema uyumlu alt durum çubuğu; Ayarlar kaydırma çubuğu boşluğu düzenlendi. v3.6.14: alt geliştirici bilgileri ayırıcı çizgi olmadan ana pencere arka planıyla bütünleşir. 

## 3. Aşama — ürün kataloğu

Hedef 23 ana üründen 45+ seçeneğe geçiş; yalnızca doğrulanmış resmi kaynaklar, paket türlerinin açık etiketlenmesi ve bağlantı testleri.

- Windows: Windows 11 Enterprise, Insider Preview (izin durumuna göre), Microsoft Media Creation Tool (resmi aracı indirme seçeneği; program içinde USB hazırlama yok), Windows 11 Installation Assistant, PC Health Check.
- Office: LTSC Professional Plus 2024, LTSC Standard 2024, LTSC 2021, Visio 2024, Project 2024, Office Deployment Tool.
- Microsoft araçları: PowerShell 7, Edge WebView2 Runtime, WinGet, WSL, DirectX End-User Runtime, Windows Admin Center.
- Geliştirme: Windows SDK, Windows App SDK Runtime, .NET Framework 4.8/4.8.1 ve Developer Pack.
- SQL Server: SQL Server 2025 Express, SSMS, Express LocalDB, resmi SQL Server bağlantı sürücüleri.
- Windows Güncellemeleri: Microsoft Update Catalog üzerinden KB araması, mimari ve tür filtreleri, resmi paket bağlantısı.

Yeni ürünler geliştirme hedefidir; henüz eklenmiş/indirilebilir oldukları anlamına gelmez.
