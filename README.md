# # Yapay Zekâ Destekli Akıllı Ders ve Sınav Planlayıcısı

YKS'ye (TYT/AYT) hazırlanan öğrenciler için deneme sonuçlarını kaydeden, analiz eden ve
yapay zekâ destekli çalışma önerisi üreten bir masaüstü uygulaması.

Nesne Tabanlı Programlama dersi dönem projesi — Elif su KANSU , 250541004

## Özellikler
- TYT ve AYT (Sayısal / Eşit Ağırlık / Sözel) deneme girişi, YKS kuralıyla net hesabı (4 yanlış 1 doğruyu götürür)
- Kayıtlı denemelerin listesi ve ders bazlı detayı
- Net gelişim grafiği ve ders bazlı ortalama grafiği, hedef net çizgisi
- Hedef net, alan ve sınav tarihi ayarları
- Ders bazlı öneri modülü
- Çalışma kaydı, görev takibi ve haftalık plan takvimi

## Kullanılan Teknolojiler
- C#, Windows Forms (.NET Framework 4.8), Visual Studio 2026
- DevExpress 26.1 (GridControl, ChartControl, SchedulerControl, RibbonForm)
- SQLite (System.Data.SQLite.Core)

## Kurulum ve Çalıştırma
1. DevExpress 26.1 bileşenlerini kur (devexpress.com/products/try, 30 günlük deneme).
2. Repoyu klonla ve `YksDenemeAnaliz.sln` dosyasını Visual Studio ile aç.
3. NuGet paketlerini geri yükle (Çözüm > NuGet Paketlerini Geri Yükle).
4. F5 ile çalıştır. Veritabanı (`yks.db`) ilk açılışta otomatik oluşur, TYT/AYT dersleri yüklenir.

## Veritabanı
Dersler, Denemeler, DenemeSonuclari, CalismaKayitlari, Gorevler, Ayarlar tabloları.
(ER şeması rapora eklenecek.)

## Yapay Zekâ
(Bu bölüm geliştirme sürecinde doldurulacak.)