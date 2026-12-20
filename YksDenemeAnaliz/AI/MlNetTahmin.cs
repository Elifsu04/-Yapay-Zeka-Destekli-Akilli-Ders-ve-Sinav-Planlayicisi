
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.ML;
using Microsoft.ML.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public class NetVerisi
    {
        public float Sira { get; set; }

        [ColumnName("Label")]
        public float Net { get; set; }
    }

    public class NetTahminiSonucu
    {
        [ColumnName("Score")]
        public float Tahmin { get; set; }
    }

    public class MlNetTahmin : IOneriMotoru
    {
        public string Ad
        {
            get { return "ML.NET Akıllı Net Tahmini"; }
        }

        public string Yorumla(
            List<Deneme> denemeler,
            double hedefNet)
        {
            if (denemeler == null || denemeler.Count == 0)
                return "Tahmin için deneme verisi bulunamadı.";

            if (double.IsNaN(hedefNet) ||
                double.IsInfinity(hedefNet) ||
                hedefNet < 0)
                return "Hedef net değeri geçersiz.";

            // Geçerli denemeleri kronolojik sırala.
            var siraliDenemeler = denemeler
                .Where(d => d != null && d.Sonuclar != null)
                .OrderBy(d => d.Tarih)
                .ThenBy(d => d.Id)
                .ToList();

            if (siraliDenemeler.Count == 0)
                return "Geçerli deneme kaydı bulunamadı.";

            // Son denemenin sınav türünü esas al.
            string sinavTuru = siraliDenemeler.Last().Tur;

            if (string.IsNullOrWhiteSpace(sinavTuru))
                return "Sınav türü belirlenemedi.";

            // TYT ve AYT verilerini birbirinden ayır.
            siraliDenemeler = siraliDenemeler
                .Where(d => d.Tur == sinavTuru)
                .ToList();

            string alan = null;

            // AYT alan kontrolü.
            if (sinavTuru == "AYT")
            {
                var sonAyt =
                    siraliDenemeler.Last() as AytDeneme;

                if (sonAyt == null ||
                    string.IsNullOrWhiteSpace(sonAyt.Alan))
                    return "AYT alan bilgisi bulunamadı.";

                alan = sonAyt.Alan;

                siraliDenemeler = siraliDenemeler
                    .Where(d =>
                    {
                        var ayt = d as AytDeneme;

                        return ayt != null &&
                            string.Equals(
                                ayt.Alan,
                                alan,
                                StringComparison.OrdinalIgnoreCase);
                    })
                    .ToList();
            }

            // En az üç deneme şartı.
            if (siraliDenemeler.Count < 3)
            {
                return "Tahmin için aynı sınav türünde " +
                       "en az 3 deneme gerekli. Mevcut sayı: " +
                       siraliDenemeler.Count;
            }

            // Deneme netlerini al.
            var netler = siraliDenemeler
                .Select(d => d.ToplamNet)
                .ToList();

            if (netler.Any(deger =>
                double.IsNaN(deger) ||
                double.IsInfinity(deger)))
            {
                return "Deneme sonuçlarında geçersiz net değeri var.";
            }

            // Sınavın toplam soru sayısını hesapla.
            int tavan = siraliDenemeler
                .Select(d =>
                    d.Sonuclar
                        .Where(s =>
                            s != null &&
                            s.Ders != null &&
                            s.Ders.SoruSayisi > 0)
                        .GroupBy(s => s.Ders.Id)
                        .Select(g => g.First().Ders.SoruSayisi)
                        .Sum())
                .DefaultIfEmpty(0)
                .Max();

            if (tavan <= 0)
                return "Sınavın toplam soru sayısı belirlenemedi.";

            // Hedefin ulaşılabilirliğini kontrol et.
            if (hedefNet > tavan)
            {
                return "Belirlenen hedef net, sınavın toplam " +
                       "soru sayısından büyük olamaz. " +
                       "Maksimum net: " + tavan;
            }

            int n = netler.Count;

            // Eğitim verilerini oluştur.
            const float olcek = 100f;

            var egitim = netler
                .Select((net, index) => new NetVerisi
                {
                    Sira = index,
                    Net = (float)(net / olcek)
                })
                .ToList();

            Func<int, double> tahmin;
            string modelBilgisi;

            try
            {
                // ML.NET modelini oluştur.
                var ml = new MLContext(seed: 1);

                var veri =
                    ml.Data.LoadFromEnumerable(egitim);

                var boru = ml.Transforms
                    .Concatenate("Features", "Sira")
                    .Append(
                        ml.Regression.Trainers.Ols(
                            labelColumnName: "Label",
                            featureColumnName: "Features"));

                var model = boru.Fit(veri);

                var motor = ml.Model.CreatePredictionEngine
                    <NetVerisi, NetTahminiSonucu>(model);

                tahmin = sira =>
                {
                    var sonuc = motor.Predict(
                        new NetVerisi
                        {
                            Sira = sira
                        });

                    return sonuc.Tahmin * olcek;
                };

                // İlk tahminin geçerliliğini kontrol et.
                double kontrol = tahmin(n);

                if (double.IsNaN(kontrol) ||
                    double.IsInfinity(kontrol))
                {
                    throw new InvalidOperationException(
                        "Model geçersiz tahmin üretti.");
                }

                modelBilgisi =
                    "Tahmin yöntemi: ML.NET doğrusal regresyon.";
            }
            catch (Exception)
            {
                // ML.NET çalışmazsa matematiksel yedek.
                double egim;
                double kesim;

                EnKucukKareler(
                    netler,
                    out egim,
                    out kesim);

                tahmin = sira =>
                    kesim + egim * sira;

                modelBilgisi =
                    "ML.NET modeli çalıştırılamadı. " +
                    "Yedek doğrusal regresyon yöntemi kullanıldı.";
            }

            // Gerçekçi tahmin sınırları.
            double altSinir = -tavan / 4.0;

            Func<int, double> sinirliTahmin = sira =>
            {
                double sonuc = tahmin(sira);

                if (double.IsNaN(sonuc) ||
                    double.IsInfinity(sonuc))
                    return 0;

                return Math.Max(
                    altSinir,
                    Math.Min(tavan, sonuc));
            };

            double simdikiNet = netler.Last();
            double sonrakiNet = sinirliTahmin(n);

            // Sonuç raporu.
            var sb = new StringBuilder();

            sb.AppendLine("YAPAY ZEKÂ NET ANALİZİ");
            sb.AppendLine("------------------------------");

            sb.AppendLine("Sınav türü: " + sinavTuru);

            if (sinavTuru == "AYT")
                sb.AppendLine("Alan: " + alan);

            sb.AppendLine(
                "İncelenen deneme sayısı: " + n);

            sb.AppendLine(
                "Son deneme neti: " +
                simdikiNet.ToString(
                    "0.00", CultureInfo.CurrentCulture));

            sb.AppendLine(
                "Sonraki deneme tahmini: " +
                sonrakiNet.ToString(
                    "0.00", CultureInfo.CurrentCulture));

            sb.AppendLine(
                "Hedef net: " +
                hedefNet.ToString(
                    "0.00", CultureInfo.CurrentCulture));

            sb.AppendLine();
            sb.AppendLine(modelBilgisi);
            sb.AppendLine();

            // Tahmin değişimini değerlendir.
            if (simdikiNet >= hedefNet)
            {
                sb.AppendLine(
                    "Tebrikler! Mevcut netin hedef seviyesinde.");
            }
            else if (sonrakiNet >= hedefNet)
            {
                sb.AppendLine(
                    "Modelin mevcut eğilimine göre sonraki " +
                    "denemede hedef seviyeye ulaşabilirsin.");
            }
            else if (sonrakiNet > simdikiNet)
            {
                sb.AppendLine(
                    "Olumlu bir net artışı öngörülüyor. " +
                    "Çalışma düzenini korumaya devam et.");
            }
            else if (sonrakiNet < simdikiNet)
            {
                sb.AppendLine(
                    "Tahmini netinde düşüş görülüyor. " +
                    "Konu eksiklerini ve çalışma düzenini gözden geçir.");
            }
            else
            {
                sb.AppendLine(
                    "Netlerinde belirgin bir değişim öngörülmüyor. " +
                    "Çalışma stratejini geliştirmeyi dene.");
            }

            // Tahmin güvenilirliği hakkında açıklama.
            sb.AppendLine();
            sb.AppendLine(
                "ÖNEMLİ: Bu tahmin geçmiş denemelerdeki " +
                "doğrusal eğilime dayanır. Gerçek sınav başarısını " +
                "garanti etmez.");

            if (n < 5)
            {
                sb.AppendLine(
                    "Uyarı: Deneme sayısı az olduğundan " +
                    "tahminin güvenilirliği sınırlıdır.");
            }
            else
            {
                sb.AppendLine(
                    "Daha fazla deneme verisiyle tahmin " +
                    "eğilimi daha sağlıklı değerlendirilebilir.");
            }

            return sb.ToString();
        }

        // Matematiksel yedek regresyon.
        private static void EnKucukKareler(
            List<double> y,
            out double egim,
            out double kesim)
        {
            int n = y.Count;

            double sx = 0;
            double sy = 0;
            double sxy = 0;
            double sxx = 0;

            for (int i = 0; i < n; i++)
            {
                sx += i;
                sy += y[i];
                sxy += i * y[i];
                sxx += i * i;
            }

            double payda = n * sxx - sx * sx;

            egim = payda == 0
                ? 0
                : (n * sxy - sx * sy) / payda;

            kesim = (sy - egim * sx) / n;
        }
    }
}
