# Yapay Zekâ Destekli Akıllı Ders ve Sınav Planlayıcısı

YKS'ye (TYT/AYT) hazırlanan öğrenciler için deneme sonuçlarını kaydeden, ders bazında analiz eden,
net gelişimini tahmin eden ve haftalık çalışma planı üreten bir masaüstü uygulaması.

Nesne Tabanlı Programlama dersi dönem sonu projesi, Elif su KANSU , 250541004

## Özellikler
- TYT ve AYT (Sayısal / Eşit Ağırlık / Sözel) deneme girişi, YKS kuralıyla net hesabı (4 yanlış 1 doğruyu götürür)
- Kayıtlı denemelerin listesi, ders bazlı detay, deneme adını değiştirme ve silme
- Net gelişim grafiği (hedef net çizgisiyle) ve ders bazlı ortalama net grafiği
- Ayarlar: alan, hedef TYT/AYT neti, YKS tarihi ve kalan gün
- Çalışma kayıtları ve görev takibi (ekleme, düzenleme, silme, gecikmiş görev uyarısı)
- Haftalık plan takvimi: çalışmalar, görev son tarihleri ve otomatik üretilen plan blokları
- Yapay zekâ modülü: ders bazlı eksik analizi, ML.NET ile net tahmini ve haftalık çalışma planı üretimi

## Yapay Zekâ
Üç ayrı motor `IOneriMotoru` arayüzünün arkasında çalışır:
- **KuralTabanliOneri / DersAnalizServisi:** Hedefe uzaklık, gerileyen dersler ve dikkat hatası (yüksek yanlış oranı) tespiti
- **MlNetTahmin:** ML.NET regresyon modeli ile sonraki denemenin net tahmini ve hedefe kaç denemede ulaşılacağı
- **PlanUretici:** Ders ağırlıklarına göre haftalık çalışma bloklarını günlere dağıtan planlayıcı

Not: Tahmin modeli az sayıda denemeyle eğitildiği için yaklaşıktır, deneme sayısı arttıkça iyileşir.

## Kullanılan Teknolojiler
- C#, Windows Forms (.NET Framework 4.8), Visual Studio 2026
- DevExpress 26.1 (GridControl, ChartControl, SchedulerControl, RibbonForm, editörler)
- SQLite (System.Data.SQLite.Core), ADO.NET
- ML.NET (Microsoft.ML, Microsoft.ML.Mkl.Components)

## Mimari
```
Arayüz (Forms)  →  İş mantığı (AI, Models)  →  Veri erişimi (Data)  →  SQLite
```
- `Models/`: Ders, Deneme (soyut) + TytDeneme + AytDeneme, DersSonucu, Ayar, CalismaKaydi, Gorev, PlanBlogu
- `Data/`: arayüzler (`IDenemeRepository` vb.), soyut `SqliteRepositoryBase` ve SQLite gerçekleştirmeleri
- `AI/`: `IOneriMotoru`, öneri motorları, `DersAnalizServisi`, `PlanUretici`

## Kurulum ve Çalıştırma
1. Visual Studio 2022/2026 ve DevExpress 26.1 bileşenlerini kur (devexpress.com/products/try, 30 günlük deneme).
2. Repoyu klonla ve `YksDenemeAnaliz.sln` dosyasını aç.
3. NuGet paketlerini geri yükle (Çözüm > NuGet Paketlerini Geri Yükle).
4. Platform hedefinin **x64** olduğundan emin ol (ML.NET için gerekli).
5. F5 ile çalıştır. Veritabanı (`yks.db`) ilk açılışta otomatik oluşur ve TYT/AYT dersleri yüklenir.
6. Örnek veriyle denemek için **Ayarlar > Demo Verisi Yükle** düğmesini kullan.

## Veritabanı
Dersler, Denemeler, DenemeSonuclari, CalismaKayitlari, Gorevler, PlanBloklari, Ayarlar (7 tablo, yabancı anahtarlı).

## Ekran Görüntüleri
(Buraya ekran görüntüleri eklenecek.)

## Yapay Zekâ Araçlarının Kullanımı
(Raporla aynı açıklama buraya yazılacak.)