
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using YksDenemeAnaliz.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public class GeminiOgrenciContextServisi
    {
        private readonly IDenemeRepository denemeRepo;
        private readonly ICalismaRepository calismaRepo;

        public GeminiOgrenciContextServisi(
            IDenemeRepository denemeRepo,
            ICalismaRepository calismaRepo)
        {
            this.denemeRepo = denemeRepo;
            this.calismaRepo = calismaRepo;
        }

        public string OgrenciBaglamiOlustur()
        {
            var sb = new StringBuilder();

            DateTime bugun = DateTime.Today;
            DateTime yediGunOnce = bugun.AddDays(-6);

            sb.AppendLine("ÖĞRENCİNİN GÜNCEL YKS VERİLERİ");
            sb.AppendLine("Bugünün tarihi: " +
                bugun.ToString("dd.MM.yyyy"));
            sb.AppendLine();

            // DENEME GEÇMİŞİ
            var denemeler = denemeRepo.Listele()
                .OrderByDescending(d => d.Tarih)
                .Take(5)
                .ToList();

            sb.AppendLine("SON 5 DENEME:");

            if (denemeler.Count == 0)
            {
                sb.AppendLine("Henüz deneme kaydı bulunmuyor.");
            }
            else
            {
                foreach (var deneme in denemeler)
                {
                    sb.AppendLine(
                        deneme.Tarih.ToString("dd.MM.yyyy") +
                        " | " + deneme.Tur +
                        " | " + deneme.Ad +
                        " | Toplam net: " +
                        deneme.ToplamNet.ToString("0.00"));

                    var ayt = deneme as AytDeneme;

                    if (ayt != null &&
                        !string.IsNullOrWhiteSpace(ayt.Alan))
                    {
                        sb.AppendLine("Alan: " + ayt.Alan);
                    }

                    foreach (var sonuc in deneme.Sonuclar)
                    {
                        sb.AppendLine(
                            "  - " + sonuc.Ders.Ad +
                            ": " + sonuc.Dogru + " doğru, " +
                            sonuc.Yanlis + " yanlış, " +
                            sonuc.Bos + " boş, " +
                            sonuc.Net.ToString("0.00") + " net");
                    }
                }
            }

            sb.AppendLine();

            // SON 7 GÜNLÜK ÇALIŞMA GEÇMİŞİ
            var calismalar = calismaRepo.CalismalariListele();

            var sonYediGun = calismalar
                .Where(c => c.Tarih >= yediGunOnce && c.Tarih <= bugun)
                .OrderByDescending(c => c.Tarih)
                .ToList();

            sb.AppendLine("SON 7 GÜNLÜK ÇALIŞMA GEÇMİŞİ:");

            if (sonYediGun.Count == 0)
            {
                sb.AppendLine("Son 7 günde çalışma kaydı bulunmuyor.");
            }
            else
            {
                foreach (var kayit in sonYediGun)
                {
                    sb.AppendLine(
                        kayit.Tarih.ToString("dd.MM.yyyy") +
                        " | " + kayit.Ders.Ad +
                        " | " + kayit.SureDakika + " dakika");
                }

                int toplamDakika = sonYediGun.Sum(c => c.SureDakika);

                sb.AppendLine(
                    "Son 7 günlük toplam çalışma: " +
                    (toplamDakika / 60) + " saat " +
                    (toplamDakika % 60) + " dakika");
            }

            // GÖREV DURUMU
            var gorevler = calismaRepo.GorevleriListele();

            var bekleyenGorevler = gorevler
                .Where(g => !g.Tamamlandi)
                .OrderBy(g => g.SonTarih)
                .ToList();

            var tamamlananGorevSayisi = gorevler.Count(g => g.Tamamlandi);

            sb.AppendLine();
            sb.AppendLine("GÖREV DURUMU:");
            sb.AppendLine("Toplam görev: " + gorevler.Count);
            sb.AppendLine("Tamamlanan görev: " + tamamlananGorevSayisi);
            sb.AppendLine("Bekleyen görev: " + bekleyenGorevler.Count);

            if (bekleyenGorevler.Count == 0)
            {
                sb.AppendLine("Bekleyen görev bulunmuyor.");
            }
            else
            {
                foreach (var gorev in bekleyenGorevler)
                {
                    sb.AppendLine(
                        "- " + gorev.Baslik +
                        " | Ders: " +
                        (gorev.Ders != null ? gorev.Ders.Ad : "Belirtilmemiş") +
                        " | Son tarih: " +
                        gorev.SonTarih.ToString("dd.MM.yyyy") +
                        " | Durum: " +
                        (gorev.Gecikmis ? "GECİKMİŞ" : "Bekliyor"));
                }
            }

            return sb.ToString();
        }
    }
}
