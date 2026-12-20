
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public class KuralTabanliOneri : IOneriMotoru
    {
        public string Ad
        {
            get { return "Kural tabanlı analiz"; }
        }

        public string Yorumla(
            List<Deneme> denemeler,
            double hedefNet)
        {
            if (denemeler == null || denemeler.Count == 0)
                return "Henüz deneme yok. Analiz için en az bir deneme kaydet.";

            if (double.IsNaN(hedefNet) ||
                double.IsInfinity(hedefNet) ||
                hedefNet < 0)
                return "Hedef net değeri geçersiz.";

            // Geçerli denemeleri seç.
            var gecerliDenemeler = denemeler
                .Where(d => d != null && d.Sonuclar != null)
                .ToList();

            if (gecerliDenemeler.Count == 0)
                return "Analiz edilebilecek deneme sonucu bulunamadı.";

            // İlk geçerli denemenin sınav türünü esas al.
            string sinavTuru = gecerliDenemeler[0].Tur;

            // TYT ve AYT sonuçlarının birbirine karışmasını önle.
            var siraliDenemeler = gecerliDenemeler
                .Where(d => d.Tur == sinavTuru)
                .OrderBy(d => d.Tarih)
                .ThenBy(d => d.Id)
                .ToList();

            // Ders sonuçlarını güvenli şekilde birleştir.
            var kayitlar = siraliDenemeler
                .SelectMany(d => d.Sonuclar)
                .Where(s =>
                    s != null &&
                    s.Ders != null &&
                    s.Ders.Id > 0 &&
                    s.Ders.SoruSayisi > 0 &&
                    !double.IsNaN(s.Net) &&
                    !double.IsInfinity(s.Net))
                .ToList();

            if (kayitlar.Count == 0)
                return "Geçerli ders sonucu bulunamadı.";

            // Dersleri gruplandır.
            var gruplar = kayitlar
                .GroupBy(s => s.Ders.Id)
                .ToList();

            // Her ders yalnızca bir kez toplam soru sayısına katılır.
            int toplamSoru = gruplar
                .Select(g => g.First().Ders.SoruSayisi)
                .Sum();

            if (toplamSoru <= 0)
                return "Toplam soru sayısı hesaplanamadı.";

            // Ders bazında analiz.
            var analizler = gruplar.Select(g =>
            {
                var son = g.ToList();

                // Gruplardaki kayıtlar zaten kronolojik
                // sıradaki denemelerden geliyor.
                son = son
                    .Skip(Math.Max(0, son.Count - 3))
                    .ToList();

                double ortalama = son.Average(s => s.Net);

                double hedef =
                    hedefNet *
                    g.First().Ders.SoruSayisi /
                    toplamSoru;

                double fark = hedef - ortalama;

                double trend = son.Count >= 2
                    ? son[son.Count - 1].Net - son[0].Net
                    : 0;

                int dogru = son.Sum(s => Math.Max(0, s.Dogru));
                int yanlis = son.Sum(s => Math.Max(0, s.Yanlis));

                double yanlisOrani =
                    dogru + yanlis > 0
                    ? (double)yanlis / (dogru + yanlis)
                    : 0;

                return new
                {
                    Ad = g.First().Ders.Ad,
                    Hedef = hedef,
                    Ortalama = ortalama,
                    Fark = fark,
                    Trend = trend,
                    YanlisOrani = yanlisOrani,
                    Yanlis = yanlis
                };
            }).ToList();

            var sb = new StringBuilder();

            sb.AppendLine(
                "KİŞİSEL DENEME ANALİZİ");

            sb.AppendLine(
                "Sınav türü: " + sinavTuru);

            sb.AppendLine(
                "İncelenen ders sayısı: " +
                analizler.Count);

            sb.AppendLine();

            // En çok geliştirilmesi gereken dersler.
            var zayif = analizler
                .Where(a => a.Fark > 0)
                .OrderByDescending(a => a.Fark)
                .Take(3)
                .ToList();

            if (zayif.Count > 0)
            {
                sb.AppendLine(
                    "ÖNCELİKLİ DERSLER:");

                foreach (var a in zayif)
                {
                    sb.AppendLine(
                        "- " + a.Ad +
                        ": hedefin " +
                        a.Fark.ToString(
                            "0.0",
                            CultureInfo.CurrentCulture) +
                        " net altında.");
                }
            }
            else
            {
                sb.AppendLine(
                    "Tebrikler! Bütün dersler hedef seviyesinde.");
            }

            sb.AppendLine();

            // Neti düşen dersler.
            var gerileyen = analizler
                .Where(a => a.Trend < -0.5)
                .OrderBy(a => a.Trend)
                .ToList();

            if (gerileyen.Count > 0)
            {
                sb.AppendLine(
                    "GERİLEYEN DERSLER:");

                foreach (var a in gerileyen)
                {
                    sb.AppendLine(
                        "- " + a.Ad +
                        ": son denemelerde " +
                        Math.Abs(a.Trend).ToString(
                            "0.0",
                            CultureInfo.CurrentCulture) +
                        " net düşüş var.");
                }

                sb.AppendLine(
                    "Öneri: Son denemelerdeki yanlışlarını incele ve eksik konuları tekrar et.");
            }

            sb.AppendLine();

            // Neti yükselen dersler.
            var gelisen = analizler
                .Where(a => a.Trend > 0.5)
                .OrderByDescending(a => a.Trend)
                .ToList();

            if (gelisen.Count > 0)
            {
                sb.AppendLine(
                    "GELİŞİM GÖSTEREN DERSLER:");

                foreach (var a in gelisen)
                {
                    sb.AppendLine(
                        "- " + a.Ad +
                        ": " +
                        a.Trend.ToString(
                            "+0.0;-0.0",
                            CultureInfo.CurrentCulture) +
                        " net gelişim.");
                }
            }

            sb.AppendLine();

            // Yüksek yanlış oranı.
            var dikkat = analizler
                .Where(a =>
                    a.YanlisOrani > 0.30 &&
                    a.Yanlis >= 3)
                .ToList();

            if (dikkat.Count > 0)
            {
                sb.AppendLine(
                    "YANLIŞ ORANI YÜKSEK DERSLER:");

                foreach (var a in dikkat)
                {
                    sb.AppendLine(
                        "- " + a.Ad +
                        ": yanlış oranı %" +
                        (a.YanlisOrani * 100).ToString(
                            "0",
                            CultureInfo.CurrentCulture));
                }

                sb.AppendLine(
                    "Öneri: Yanlışlarının bilgi eksikliği, dikkat veya zaman yönetiminden kaynaklanıp kaynaklanmadığını incele.");
            }

            return sb.ToString().TrimEnd();
        }
    }
}
