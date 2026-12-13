using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public class KuralTabanliOneri : IOneriMotoru
    {
        public string Ad { get { return "Kural tabanlı analiz"; } }

        public string Yorumla(List<Deneme> denemeler, double hedefNet)
        {
            if (denemeler == null || denemeler.Count == 0)
                return "Henüz deneme yok, analiz için en az bir deneme kaydet.";

            // Derslere göre grupla; sıra korunur (eskiden yeniye)
            var gruplar = denemeler.SelectMany(d => d.Sonuclar).GroupBy(s => s.Ders.Id).ToList();
            int toplamSoru = gruplar.Sum(g => g.First().Ders.SoruSayisi);

            var analizler = gruplar.Select(g =>
            {
                var son = g.Skip(Math.Max(0, g.Count() - 3)).ToList();   // son 3 deneme
                double ort = son.Average(s => s.Net);
                double hedef = hedefNet * g.First().Ders.SoruSayisi / toplamSoru;
                double trend = son.Count >= 2 ? son.Last().Net - son.First().Net : 0;
                int dogru = son.Sum(s => s.Dogru);
                int yanlis = son.Sum(s => s.Yanlis);
                double yanlisOrani = (dogru + yanlis) > 0 ? (double)yanlis / (dogru + yanlis) : 0;
                return new
                {
                    Ad = g.First().Ders.Ad,
                    Fark = hedef - ort,
                    Trend = trend,
                    YanlisOrani = yanlisOrani,
                    Yanlis = yanlis
                };
            }).ToList();

            var sb = new StringBuilder();

            var zayif = analizler.Where(a => a.Fark > 0).OrderByDescending(a => a.Fark).Take(3).ToList();
            if (zayif.Count > 0)
            {
                sb.AppendLine("Öncelikli dersler (hedefe en uzak):");
                foreach (var a in zayif)
                    sb.AppendLine("  - " + a.Ad + ": hedefin " + a.Fark.ToString("0.0") + " net altında");
            }
            else sb.AppendLine("Tüm dersler hedef seviyede.");

            var gerileyen = analizler.Where(a => a.Trend < -0.5).ToList();
            if (gerileyen.Count > 0)
                sb.AppendLine("Gerileyen dersler: " + string.Join(", ", gerileyen.Select(a => a.Ad)));

            var dikkat = analizler.Where(a => a.YanlisOrani > 0.30 && a.Yanlis >= 3).ToList();
            if (dikkat.Count > 0)
                sb.AppendLine("Dikkat hatası olasılığı (yanlış oranı yüksek): " +
                              string.Join(", ", dikkat.Select(a => a.Ad)));

            return sb.ToString().TrimEnd();
        }
    }
}