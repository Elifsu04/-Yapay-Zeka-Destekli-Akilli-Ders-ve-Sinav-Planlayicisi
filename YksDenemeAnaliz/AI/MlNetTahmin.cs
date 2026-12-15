using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    // Eğitim verisi: deneme sırası -> toplam net (0-1 aralığına ölçeklenmiş)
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
        public string Ad { get { return "ML.NET net tahmini (regresyon)"; } }

        public string Yorumla(List<Deneme> denemeler, double hedefNet)
        {
            if (denemeler == null || denemeler.Count < 3)
                return "Tahmin için en az 3 deneme gerekli (şu an " +
                       (denemeler == null ? 0 : denemeler.Count) + ").";

            int n = denemeler.Count;
            var netler = denemeler.Select(d => d.ToplamNet).ToList();
            // Bu sınavda alınabilecek en yüksek net (soru sayılarının toplamı)
            int tavan = denemeler.Last().Sonuclar.Sum(s => s.Ders.SoruSayisi);
            if (tavan <= 0) tavan = 120;

            // Etiketi küçük aralığa çekmek SDCA'yı kararlı yapar
            const float olcek = 100f;
            var egitim = netler
                .Select((net, i) => new NetVerisi { Sira = i, Net = (float)(net / olcek) })
                .ToList();

            Func<int, double> tahmin;
            string not = "";

            try
            {
                var ml = new MLContext(seed: 1);
                var veri = ml.Data.LoadFromEnumerable(egitim);

                var boru = ml.Transforms.Concatenate("Features", "Sira")
                    .Append(ml.Transforms.NormalizeMinMax("Features"))
                    .Append(ml.Regression.Trainers.Sdca(
                        labelColumnName: "Label",
                        featureColumnName: "Features",
                        maximumNumberOfIterations: 200));

                var model = boru.Fit(veri);
                var motor = ml.Model.CreatePredictionEngine<NetVerisi, NetTahminiSonucu>(model);
                tahmin = k => motor.Predict(new NetVerisi { Sira = k }).Tahmin * olcek;

                // Sağlık kontrolü: sonuç mantıksızsa modele güvenme
                double deneme = tahmin(n);
                if (double.IsNaN(deneme) || double.IsInfinity(deneme) || deneme < -50 || deneme > 300)
                    throw new InvalidOperationException("Kararsız sonuç");
            }
            catch (Exception)
            {
                // Yedek: aynı problemi analitik çözen en küçük kareler yöntemi
                double egim, kesim;
                EnKucukKareler(netler, out egim, out kesim);
                tahmin = k => kesim + egim * k;
                not = "\r\n(ML.NET modeli bu az veride kararsız çıktı, en küçük kareler yöntemi kullanıldı.)";
            }
           
            // Tahminleri 0 ile sınav tavanı arasında tut
            var hamTahmin = tahmin;
            bool tavanaTakildi = hamTahmin(n) > tavan;
            tahmin = k => Math.Max(0, Math.Min(tavan, hamTahmin(k)));
            if (tavanaTakildi)
                not += "\r\n(Doğrusal eğilim sınav tavanını (" + tavan + " net) aştığı için tahmin sınırlandı.)";
            double sonraki = tahmin(n);
            double simdiki = netler[n - 1];

            string metin = "Sonraki deneme için tahmin: " + sonraki.ToString("0.0") + " net " +
                           "(son deneme: " + simdiki.ToString("0.0") + ").\r\n";

            if (simdiki >= hedefNet)
                return metin + "Hedefe ulaştın (" + hedefNet.ToString("0.#") + ")." + not;

            int kac = -1;
            for (int k = n; k < n + 60; k++)
            {
                if (tahmin(k) >= hedefNet)
                {
                    kac = k - n + 1;
                    break;
                }
            }

            metin += kac > 0
                ? "Bu eğilimle hedefe yaklaşık " + kac + " denemede ulaşırsın."
                : "Mevcut eğilimle hedefe yakın bir sürede ulaşılamıyor, çalışma planını gözden geçir.";

            return metin + "\r\n(Model " + n + " deneme ile eğitildi, deneme arttıkça tahmin iyileşir.)" + not;
        }

        // y = kesim + egim * x (x: deneme sırası 0,1,2,...)
        private static void EnKucukKareler(List<double> y, out double egim, out double kesim)
        {
            int n = y.Count;
            double sx = 0, sy = 0, sxy = 0, sxx = 0;
            for (int i = 0; i < n; i++)
            {
                sx += i; sy += y[i]; sxy += i * y[i]; sxx += i * i;
            }
            double payda = n * sxx - sx * sx;
            egim = payda == 0 ? 0 : (n * sxy - sx * sy) / payda;
            kesim = (sy - egim * sx) / n;
        }
    }
}