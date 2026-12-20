# YKS SMART – Yapay Zekâ Destekli Akıllı Ders ve Sınav Planlayıcısı

YKS SMART, TYT ve AYT sınavlarına hazırlanan öğrencilerin deneme sonuçlarını takip etmelerini, ders bazında performanslarını analiz etmelerini ve kişiselleştirilmiş çalışma planları oluşturmalarını sağlayan yapay zekâ destekli bir masaüstü uygulamasıdır.

**Ders:** Nesne Tabanlı Programlama – Dönem Sonu Projesi  
**Geliştirici:** Elif Su Kansu  
**Öğrenci Numarası:** 250541004  
**Üniversite:** Fırat Üniversitesi – Yazılım Mühendisliği

---

## 1. Projenin Amacı

Projenin amacı, YKS'ye hazırlanan öğrencilerin çalışma süreçlerini tek bir platform üzerinden yönetebilmelerini sağlamaktır.

Uygulama; deneme sonuçlarını kayıt altına alır, ders bazında başarı durumunu analiz eder, net gelişimini grafiklerle gösterir, gelecek denemeler için tahminler oluşturur ve öğrencinin ihtiyaçlarına göre haftalık çalışma planları üretir.

Ayrıca Gemini API ile entegre çalışan yapay zekâ asistanı sayesinde öğrenciler, kendi çalışma ve deneme verilerine dayalı öneriler alabilir.

## 2. Özellikler

- **Deneme yönetimi:** TYT ve AYT (Sayısal, Eşit Ağırlık, Sözel) denemesi ekleme, listeleme, düzenleme ve silme.
- **Net hesaplama:** YKS kuralına göre dört yanlış bir doğruyu götürür.
- **Deneme analizi:** Ders bazında doğru, yanlış, boş ve net değerlerinin incelenmesi.
- **Grafiksel analiz:** Net gelişim grafiği, hedef net çizgisi ve ders bazında ortalama net grafikleri.
- **Öğrenci ayarları:** Alan seçimi, TYT/AYT hedef netleri ve YKS sınav tarihi.
- **Çalışma takibi:** Günlük çalışma kayıtlarının eklenmesi, düzenlenmesi ve silinmesi.
- **Görev yönetimi:** Görev oluşturma, düzenleme, tamamlama ve silme; gecikmiş görev uyarıları.
- **Haftalık takvim:** Çalışma kayıtları, görev son tarihleri ve otomatik oluşturulan çalışma planlarının görüntülenmesi.
- **Yapay zekâ destekli analiz:** Ders eksiklerinin belirlenmesi, net tahmini ve haftalık çalışma planı oluşturulması.
- **AI sohbet asistanı:** Gemini API aracılığıyla TYT, AYT, deneme analizi ve çalışma planı hakkında kişiselleştirilmiş destek.

## 3. Yapay Zekâ Modülleri

Uygulamada farklı görevleri yerine getiren yapay zekâ ve analiz bileşenleri bulunmaktadır.

### 3.1. Kural Tabanlı Analiz – DersAnalizServisi

- Hedef netlere uzaklığı hesaplar.
- Gerileme gösteren dersleri belirler.
- Yanlış cevap oranlarını inceler.
- Derslerin çalışma önceliklerini belirlemeye yardımcı olur.

### 3.2. ML.NET – MlNetTahmin

ML.NET regresyon modeli kullanılarak öğrencinin geçmiş deneme sonuçlarından hareketle sonraki denemelerdeki net performansı tahmin edilir.

Tahminler, mevcut deneme verilerinin miktarına bağlı olarak değişebilir. Az sayıda deneme sonucuyla yapılan tahminler yaklaşık değerlerdir.

### 3.3. Haftalık Planlama – PlanUretici

Derslerin öncelik ve ağırlıklarına göre haftalık çalışma sürelerini hesaplar ve çalışma bloklarını günlere dağıtır.

### 3.4. Gemini AI Sohbet Asistanı

Google Gemini API kullanılarak geliştirilen sohbet asistanı, öğrencinin sorularını yanıtlar ve mevcut öğrenci verilerini dikkate alarak öneriler sunar.

Asistanın amacı yalnızca genel cevaplar vermek değil, öğrencinin deneme sonuçlarını ve çalışma durumunu dikkate alan açıklayıcı ve uygulanabilir öneriler oluşturmaktır.

**API güvenliği:** Gemini API anahtarı kaynak kodunda saklanmaz. Windows ortam değişkeni olan `GEMINI_API_KEY` üzerinden okunur.

## 4. Kullanılan Teknolojiler

| Teknoloji | Kullanım amacı |
|---|---|
| C# | Uygulama geliştirme dili |
| Windows Forms | Masaüstü arayüzü |
| .NET Framework 4.8 | Uygulama altyapısı |
| Visual Studio 2026 | Geliştirme ortamı |
| DevExpress 26.1 | Gelişmiş arayüz bileşenleri |
| SQLite | Veritabanı |
| ADO.NET | Veritabanı işlemleri |
| ML.NET | Regresyon ve net tahmini |
| Google Gemini API | Yapay zekâ sohbet asistanı |
| Git ve GitHub | Sürüm kontrolü ve proje yönetimi |

## 5. Mimari ve Sınıf Yapısı

Proje, arayüz, iş mantığı ve veri erişim katmanlarını birbirinden ayıran bir yapıda geliştirilmiştir.

```text
YKS SMART
│
├── Forms
│   ├── Form1
│   ├── DenemeFormları
│   ├── CalismaForm
│   ├── TakvimForm
│   ├── OneriForm
│   └── GeminiSohbetForm
│
├── Models
│   ├── Ders
│   ├── Deneme
│   ├── TytDeneme
│   ├── AytDeneme
│   ├── DersSonucu
│   ├── Ayar
│   ├── CalismaKaydi
│   ├── Gorev
│   └── PlanBlogu
│
├── Data
│   ├── IDenemeRepository
│   ├── ICalismaRepository
│   ├── IPlanRepository
│   ├── SqliteRepositoryBase
│   └── SQLite Repository sınıfları
│
├── AI
│   ├── IOneriMotoru
│   ├── KuralTabanliOneri
│   ├── MlNetTahmin
│   ├── DersAnalizServisi
│   ├── PlanUretici
│   ├── GeminiServisi
│   └── GeminiOgrenciContextServisi
│
└── Veritabani
    └── SQLite
```

### Kullanılan Nesne Tabanlı Programlama İlkeleri

- **Kalıtım:** `TytDeneme` ve `AytDeneme` sınıfları ortak `Deneme` sınıfından türetilmiştir.
- **Soyutlama:** Repository arayüzleri ve soyut sınıflar aracılığıyla işlemler ayrıştırılmıştır.
- **Çok biçimlilik:** Farklı öneri motorları ortak `IOneriMotoru` arayüzü üzerinden kullanılmaktadır.
- **Kapsülleme:** Veri ve iş mantığı ilgili sınıflar içerisinde düzenlenmiştir.

## 6. Veritabanı Tasarımı

Uygulamada SQLite kullanılmaktadır.

Veritabanında yedi temel tablo bulunmaktadır:

| Tablo | Açıklama |
|---|---|
| Dersler | TYT ve AYT ders bilgileri |
| Denemeler | Öğrencinin deneme kayıtları |
| DenemeSonuclari | Denemelerdeki ders bazlı sonuçlar |
| CalismaKayitlari | Günlük çalışma kayıtları |
| Gorevler | Öğrencinin görev ve hedefleri |
| PlanBloklari | Otomatik oluşturulan çalışma planları |
| Ayarlar | Öğrenci tercihleri ve hedefleri |

Tablolar arasındaki ilişkiler yabancı anahtarlar kullanılarak kurulmuştur. Veritabanı işlemleri ADO.NET ve `System.Data.SQLite` üzerinden gerçekleştirilmektedir.

## 7. Kurulum ve Çalıştırma

### Gereksinimler

- Visual Studio 2022 veya uyumlu Visual Studio sürümü
- .NET Framework 4.8
- DevExpress 26.1
- Gerekli NuGet paketleri
- Gemini sohbet asistanı için Google Gemini API anahtarı

### Kurulum Adımları

1. Projenin GitHub deposunu bilgisayarınıza klonlayın.
2. `YksDenemeAnaliz.sln` dosyasını Visual Studio ile açın.
3. NuGet paketlerini geri yükleyin.
4. DevExpress bileşenlerinin bilgisayarınızda kurulu olduğunu doğrulayın.
5. ML.NET uyumluluğu için proje platform hedefini `x64` olarak kontrol edin.
6. Gemini kullanımı için Windows ortam değişkenlerinde `GEMINI_API_KEY` adında bir değişken oluşturup kendi API anahtarınızı tanımlayın.
7. Projeyi derleyin ve `F5` ile çalıştırın.

Uygulama ilk açıldığında SQLite veritabanı oluşturulur ve gerekli ders kayıtları yüklenir.

**Önemli:** API anahtarları, parolalar ve kişisel bağlantı bilgileri GitHub deposuna yüklenmemelidir.

## 8. Ekran Görüntüleri

Bu bölümde uygulamanın temel ekranlarına ait görüntüler yer alacaktır.

- Ana kontrol paneli
- Deneme ekleme ve deneme listesi
- Deneme analiz grafikleri
- Çalışma kayıtları ve görev yönetimi
- Haftalık çalışma takvimi
- Yapay zekâ öneri ekranı
- Gemini AI sohbet asistanı

## 9. Yapay Zekâ Araçlarının Kullanımı

Projenin geliştirilmesi sırasında yapay zekâ araçlarından kod geliştirme, hata ayıklama, algoritma tasarımı ve teknik dokümantasyon konularında destek alınmıştır.

Bunun yanında uygulamanın kendi işlevleri kapsamında ML.NET ile net tahmini, kural tabanlı analiz ve Google Gemini API ile sohbet asistanı geliştirilmiştir.

Yapay zekâ tarafından üretilen öneriler öğrencinin kararlarını desteklemek amacıyla sunulmaktadır.

## 10. Sonuç

YKS SMART, YKS hazırlık sürecindeki deneme analizi, çalışma takibi, görev yönetimi ve haftalık planlama ihtiyaçlarını tek bir masaüstü uygulamasında bir araya getirmektedir.

Nesne tabanlı programlama ilkeleri, ilişkisel veritabanı tasarımı, DevExpress arayüz bileşenleri ve yapay zekâ entegrasyonu kullanılarak geliştirilen proje, öğrencilerin çalışma süreçlerini daha düzenli ve verimli yönetmelerini amaçlamaktadır.

---

**Geliştirici:** Elif Su Kansu  
**Üniversite:** Fırat Üniversitesi  
**Bölüm:** Yazılım Mühendisliği  
**Proje:** YKS SMART