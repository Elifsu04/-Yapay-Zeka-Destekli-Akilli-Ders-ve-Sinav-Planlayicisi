using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    // Eğitim verisi: deneme sırası -> toplam net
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

            var egitim = denemeler
                .Select((d, i) => new NetVerisi { Sira = i, Net = (float)d.ToplamNet })
                .ToList();

            try
            {
                var ml = new MLContext(seed: 1);
                var veri = ml.Data.LoadFromEnumerable(egitim);

                var boru = ml.Transforms.Concatenate("Features", "Sira")
                    .Append(ml.Transforms.NormalizeMinMax("Features"))
                    .Append(ml.Regression.Trainers.Sdca(
                        labelColumnName: "Label",
                        featureColumnName: "Features",
                        l2Regularization: 0.0001f,
                        l1Regularization: 0f,
                        maximumNumberOfIterations: 1000));

                var model = boru.Fit(veri);
                var motor = ml.Model.CreatePredictionEngine<NetVerisi, NetTahminiSonucu>(model);

                int n = egitim.Count;
                double sonraki = motor.Predict(new NetVerisi { Sira = n }).Tahmin;
                double simdiki = egitim[n - 1].Net;

                string metin = "Sonraki deneme için tahmin: " + sonraki.ToString("0.0") + " net " +
                               "(son deneme: " + simdiki.ToString("0.0") + ").\r\n";

                if (simdiki >= hedefNet)
                    return metin + "Hedefe ulaştın (" + hedefNet.ToString("0.#") + ").";

                int kac = -1;
                for (int k = n; k < n + 60; k++)
                {
                    if (motor.Predict(new NetVerisi { Sira = k }).Tahmin >= hedefNet)
                    {
                        kac = k - n + 1;
                        break;
                    }
                }

                metin += kac > 0
                    ? "Bu eğilimle hedefe yaklaşık " + kac + " denemede ulaşırsın."
                    : "Mevcut eğilimle hedefe ulaşılamıyor, çalışma planını gözden geçir.";

                return metin + "\r\n(Model " + n + " deneme ile eğitildi, deneme arttıkça tahmin iyileşir.)";
            }
            catch (Exception ex)
            {
                return "ML.NET modeli çalıştırılamadı: " + ex.Message;
            }
        }
    }
}