
using System;
using System.Collections.Generic;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    // Bir dersin analiz sonucu
    public class DersAnalizSonucu
    {
        public Ders Ders { get; set; }
        public double SonOrtalama { get; set; }
        public double Hedef { get; set; }
        public double Fark { get; set; }
        public string Durum { get; set; }
        public string Oneri { get; set; }
        public double Agirlik { get; set; }
        public double HaftalikSaat { get; set; }

        // Yeni: Son 7 gündeki çalışma süresi
        public int HaftalikCalismaDakika { get; set; }

        // Yeni: Çalışma geçmişinin değerlendirmesi
        public string CalismaDurumu { get; set; }
    }

    // Ders başarılarını ve çalışma geçmişini analiz eden servis
    public class DersAnalizServisi
    {
        // Eski metot: Mevcut kullanımları bozmamak için korundu.
        public List<DersAnalizSonucu> Analiz(
            List<Ders> dersler,
            List<Deneme> denemeler,
            double hedefToplam,
            double haftalikSaat)
        {
            return Analiz(
                dersler,
                denemeler,
                new List<CalismaKaydi>(),
                hedefToplam,
                haftalikSaat);
        }

        // Yeni metot: Deneme sonuçları + çalışma geçmişi
        public List<DersAnalizSonucu> Analiz(
            List<Ders> dersler,
            List<Deneme> denemeler,
            List<CalismaKaydi> calismaKayitlari,
            double hedefToplam,
            double haftalikSaat)
        {
            var sonuclar = new List<DersAnalizSonucu>();

            if (dersler == null || dersler.Count == 0)
                return sonuclar;

            if (double.IsNaN(hedefToplam) ||
                double.IsInfinity(hedefToplam) ||
                hedefToplam < 0)
                throw new ArgumentException("Hedef net geçersiz.");

            if (double.IsNaN(haftalikSaat) ||
                double.IsInfinity(haftalikSaat) ||
                haftalikSaat < 0)
                throw new ArgumentException("Haftalık çalışma saati geçersiz.");

            if (dersler.Any(d =>
                d == null || d.Id <= 0 || d.SoruSayisi <= 0))
                throw new ArgumentException("Ders listesinde geçersiz ders bulundu.");

            if (dersler.Select(d => d.Id).Distinct().Count() != dersler.Count)
                throw new ArgumentException("Ders listesinde tekrar eden dersler var.");

            denemeler = denemeler ?? new List<Deneme>();
            calismaKayitlari = calismaKayitlari ?? new List<CalismaKaydi>();

            int toplamSoru = dersler.Sum(d => d.SoruSayisi);

            if (toplamSoru <= 0)
                return sonuclar;

            // Son 7 günün çalışma kayıtları
            DateTime baslangicTarihi = DateTime.Today.AddDays(-6);

            // Yalnızca analiz edilen sınavın derslerine ait kayıtları al.
            var dersIdleri = new HashSet<int>(
                dersler.Select(d => d.Id));

            var sonHaftaCalismalari = calismaKayitlari
                .Where(k =>
                    k != null &&
                    k.Ders != null &&
                    dersIdleri.Contains(k.Ders.Id) &&
                    k.Tarih.Date >= baslangicTarihi &&
                    k.Tarih.Date <= DateTime.Today &&
                    k.SureDakika > 0)
                .ToList();

            // Ders ID'sine göre haftalık çalışma dakikaları
            var calismaSureleri = sonHaftaCalismalari
                .GroupBy(k => k.Ders.Id)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(k => k.SureDakika));

            int toplamCalismaDakika = calismaSureleri.Values.Sum();

            double dersBasinaOrtalama = dersler.Count > 0
                ? (double)toplamCalismaDakika / dersler.Count
                : 0;

            // Denemeleri kronolojik sıraya koy
            var siraliDenemeler = denemeler
                .Where(d => d != null && d.Sonuclar != null)
                .OrderBy(d => d.Tarih)
                .ThenBy(d => d.Id)
                .ToList();

            foreach (var ders in dersler)
            {
                double hedefDers =
                    hedefToplam * ders.SoruSayisi / toplamSoru;

                int haftalikCalisma = calismaSureleri.ContainsKey(ders.Id)
                    ? calismaSureleri[ders.Id]
                    : 0;

                var kayitlar = siraliDenemeler
                    .SelectMany(d => d.Sonuclar
                        .Where(s =>
                            s != null &&
                            s.Ders != null &&
                            s.Ders.Id == ders.Id)
                        .Select(s => new
                        {
                            Deneme = d,
                            Sonuc = s
                        }))
                    .Where(x =>
                        !double.IsNaN(x.Sonuc.Net) &&
                        !double.IsInfinity(x.Sonuc.Net))
                    .ToList();

                var analiz = new DersAnalizSonucu
                {
                    Ders = ders,
                    Hedef = hedefDers,
                    HaftalikCalismaDakika = haftalikCalisma,
                    CalismaDurumu = "Kayıt yok"
                };

                // Deneme verisi bulunmuyorsa
                if (kayitlar.Count == 0)
                {
                    analiz.SonOrtalama = 0;
                    analiz.Fark = hedefDers;
                    analiz.Durum = "Veri yok";

                    analiz.Oneri =
                        "Bu dersten henüz deneme girilmedi. " +
                        "Önce bir deneme çözerek başlangıç seviyeni belirle.";

                    analiz.Agirlik = Math.Max(hedefDers, 0.2);

                    sonuclar.Add(analiz);
                    continue;
                }

                // Son üç denemeyi değerlendir
                var son = kayitlar
                    .Skip(Math.Max(0, kayitlar.Count - 3))
                    .ToList();

                double ortalama = son.Average(x => x.Sonuc.Net);
                double fark = hedefDers - ortalama;

                // Net değişimini hesapla
                double trend = 0;

                if (son.Count >= 2)
                {
                    trend =
                        son[son.Count - 1].Sonuc.Net -
                        son[0].Sonuc.Net;
                }

                bool geriliyor = trend < -0.5;
                bool gelisiyor = trend > 0.5;

                // Çalışma süresi ile net gelişimini birlikte değerlendir.
                bool azCalisiyor =
                    toplamCalismaDakika > 0 &&
                    haftalikCalisma < dersBasinaOrtalama * 0.75;

                bool cokCalisiyor =
                    toplamCalismaDakika > 0 &&
                    haftalikCalisma > dersBasinaOrtalama * 1.25;


                if (azCalisiyor && gelisiyor)
                {
                    analiz.CalismaDurumu = "Az çalışma, gelişiyor";

                    analiz.Oneri =
                        "Daha az çalışmana rağmen netlerin yükseliyor. " +
                        "Mevcut çalışma yöntemini koru ve düzenli devam et.";
                }
                else if (azCalisiyor && fark > hedefDers * 0.15)
                {
                    analiz.CalismaDurumu = "Az çalışma + düşük net";

                    analiz.Oneri =
                        "Bu derste hem çalışma süren hem net başarın düşük. " +
                        "Önceliğini bu derse ver ve düzenli çalışma süresi oluştur.";
                }
                else if (cokCalisiyor && !gelisiyor)
                {
                    analiz.CalismaDurumu = "Çok çalışma, gelişim yavaş";

                    analiz.Oneri =
                        "Bu derse diğerlerine göre fazla zaman ayırıyorsun " +
                        "ancak netlerinde belirgin artış yok. Çalışma yöntemini, " +
                        "konu eksiklerini ve yanlışlarını yeniden değerlendir.";
                }
                else if (toplamCalismaDakika > 0)
                {
                    analiz.CalismaDurumu = "Yeterli";
                }

                // Yanlış cevap oranı
                int toplamDogru = son.Sum(
                    x => Math.Max(0, x.Sonuc.Dogru));

                int toplamYanlis = son.Sum(
                    x => Math.Max(0, x.Sonuc.Yanlis));

                int toplamCevap = toplamDogru + toplamYanlis;

                double yanlisOrani = toplamCevap > 0
                    ? (double)toplamYanlis / toplamCevap
                    : 0;

                bool yuksekYanlisOrani =
                    yanlisOrani > 0.30 && toplamYanlis >= 3;

                // Başarı durumunu belirle
                string durum;
                string oneri;

                if (fark <= 0)
                {
                    durum = "Hedefte";

                    oneri =
                        "Hedefine ulaştın. Seviyeni korumak için " +
                        "düzenli tekrar ve soru çözümüne devam et.";
                }
                else if (fark < hedefDers * 0.15)
                {
                    durum = "Hedefe yakın";

                    oneri =
                        "Hedefine yakınsın. Eksik konularını belirleyip " +
                        "kısa tekrarlar yap.";
                }
                else
                {
                    durum = "Öncelikli";

                    oneri =
                        "Bu derse daha fazla zaman ayır. " +
                        "Konu eksiklerini tamamladıktan sonra " +
                        "bol miktarda soru çöz.";
                }

                if (geriliyor)
                {
                    durum += " / Gerileyen";

                    oneri +=
                        " Son denemelerde netlerin düşüyor. " +
                        "Yanlışlarını ve konu eksiklerini incele.";
                }
                else if (gelisiyor)
                {
                    durum += " / Gelişiyor";

                    oneri +=
                        " Netlerinde olumlu bir gelişim var. " +
                        "Çalışma düzenini koru.";
                }

                if (yuksekYanlisOrani)
                {
                    oneri +=
                        " Yanlış oranı %" +
                        (yanlisOrani * 100).ToString("0") +
                        ". Yanlışlarının nedenlerini incele; " +
                        "bilgi eksikliği, dikkat ve zaman yönetimini ayrı değerlendir.";
                }

                analiz.SonOrtalama = ortalama;
                analiz.Fark = fark;
                analiz.Durum = durum;
                analiz.Oneri = oneri;

                // Başlangıç çalışma önceliği
                analiz.Agirlik =
                    Math.Max(fark, 0.2) *
                    (geriliyor ? 1.5 : 1.0);

                sonuclar.Add(analiz);
            }

            // Çalışma geçmişini öncelik hesabına dahil et.
            // Hiç çalışma kaydı yoksa bu aşama ağırlıkları değiştirmez.
            if (toplamCalismaDakika > 0)
            {
                foreach (var sonuc in sonuclar)
                {
                    double mevcutDakika = sonuc.HaftalikCalismaDakika;

                    if (mevcutDakika < dersBasinaOrtalama)
                    {
                        double eksiklikOrani =
                            (dersBasinaOrtalama - mevcutDakika) /
                            dersBasinaOrtalama;

                        double carpani =
                            1.0 + (0.5 * eksiklikOrani);

                        sonuc.Agirlik *= carpani;
                    }
                }
            }

            // Haftalık çalışma saatlerini güncellenmiş ağırlıklara göre dağıt
            double toplamAgirlik = sonuclar.Sum(s => s.Agirlik);

            foreach (var sonuc in sonuclar)
            {
                sonuc.HaftalikSaat = toplamAgirlik > 0
                    ? haftalikSaat * sonuc.Agirlik / toplamAgirlik
                    : 0;
            }

            return sonuclar;
        }
    }
}
