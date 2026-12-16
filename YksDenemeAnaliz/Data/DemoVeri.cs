using System;
using System.Collections.Generic;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    // Sunum için örnek deneme verisi üretir (gerçek öğrenci verisi değildir)
    public static class DemoVeri
    {
        private static readonly double[] TytSeviye = { 0.40, 0.48, 0.55, 0.62, 0.68, 0.74 };
        private static readonly double[] AytSeviye = { 0.35, 0.45, 0.55 };

        public static void Yukle(IDenemeRepository repo, Ayar ayar)
        {
            Uret(repo, "TYT", "Ortak", TytSeviye, "TYT Deneme ");
            Uret(repo, "AYT", ayar.Alan, AytSeviye, "AYT Deneme ");
        }

        private static void Uret(IDenemeRepository repo, string sinav, string alan,
                                 double[] seviyeler, string adOnEki)
        {
            List<Ders> dersler = repo.DersleriGetir(sinav, alan);
            if (dersler.Count == 0) return;

            for (int i = 0; i < seviyeler.Length; i++)
            {
                Deneme deneme;
                if (sinav == "TYT") deneme = new TytDeneme();
                else deneme = new AytDeneme { Alan = alan };

                deneme.Ad = adOnEki + (i + 1);
                deneme.Tarih = DateTime.Today.AddDays(-7 * (seviyeler.Length - i));

                foreach (var ders in dersler)
                {
                    // Matematik ve fen dersleri biraz geride, gelişim denemeler boyunca artıyor
                    double fark = 0;
                    if (ders.Ad == "Matematik") fark = -0.10;
                    else if (ders.Ad == "Fizik" || ders.Ad == "Kimya") fark = -0.05;

                    int dogru = (int)Math.Round(ders.SoruSayisi * Math.Max(0.10, seviyeler[i] + fark));
                    int yanlis = (int)Math.Round(ders.SoruSayisi * 0.12);
                    if (dogru + yanlis > ders.SoruSayisi) yanlis = ders.SoruSayisi - dogru;

                    var sonuc = new DersSonucu(ders);
                    sonuc.Dogru = dogru;
                    sonuc.Yanlis = yanlis;
                    deneme.Sonuclar.Add(sonuc);
                }
                repo.Ekle(deneme);
            }
        }
    }
}