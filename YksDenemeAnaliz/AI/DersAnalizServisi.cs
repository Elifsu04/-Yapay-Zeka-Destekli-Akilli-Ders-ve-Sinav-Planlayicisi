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
        public double Fark { get; set; }          // pozitif: hedefin altında
        public string Durum { get; set; }
        public string Oneri { get; set; }
        public double Agirlik { get; set; }
        public double HaftalikSaat { get; set; }
    }

    // İş mantığı katmanı: arayüzden ve veritabanından bağımsız
    public class DersAnalizServisi
    {
        // denemeler: aynı sınav türünden, eskiden yeniye sıralı
        public List<DersAnalizSonucu> Analiz(List<Ders> dersler, List<Deneme> denemeler,
                                             double hedefToplam, double haftalikSaat)
        {
            var sonuclar = new List<DersAnalizSonucu>();
            if (dersler == null || dersler.Count == 0) return sonuclar;

            int toplamSoru = dersler.Sum(d => d.SoruSayisi);
            if (toplamSoru <= 0) return sonuclar;

            foreach (var ders in dersler)
            {
                double hedefDers = hedefToplam * ders.SoruSayisi / toplamSoru;
                var kayitlar = denemeler
                    .SelectMany(d => d.Sonuclar)
                    .Where(s => s.Ders.Id == ders.Id)
                    .ToList();

                var analiz = new DersAnalizSonucu { Ders = ders, Hedef = hedefDers };

                if (kayitlar.Count == 0)
                {
                    analiz.SonOrtalama = 0;
                    analiz.Fark = hedefDers;
                    analiz.Durum = "Veri yok";
                    analiz.Oneri = "Bu dersten henüz deneme girilmedi.";
                    analiz.Agirlik = hedefDers;
                    sonuclar.Add(analiz);
                    continue;
                }

                var son = kayitlar.Skip(Math.Max(0, kayitlar.Count - 3)).ToList();   // son 3 deneme
                double ort = son.Average(s => s.Net);
                double fark = hedefDers - ort;

                double trend = son.Count >= 2 ? son.Last().Net - son.First().Net : 0;
                bool geriliyor = trend < -0.5;

                int sonD = son.Sum(s => s.Dogru);
                int sonY = son.Sum(s => s.Yanlis);
                double yanlisOrani = (sonD + sonY) > 0 ? (double)sonY / (sonD + sonY) : 0;
                bool dikkat = yanlisOrani > 0.30 && sonY >= 3;

                string durum, oneri;
                if (fark <= 0) { durum = "Hedefte"; oneri = "Seviyeni koru, haftada bir tekrar yeterli."; }
                else if (fark < hedefDers * 0.15) { durum = "Hedefe yakın"; oneri = "Konu eksiklerini tespit edip kısa tekrar yap."; }
                else { durum = "Öncelikli"; oneri = "Konu eksiğini kapat, ardından soru çözümüne ağırlık ver."; }

                if (geriliyor)
                {
                    durum += " / Gerileyen";
                    oneri += " Netin düşüyor, son denemedeki yanlışlarını incele.";
                }
                if (dikkat)
                {
                    oneri += " Yanlış oranın %" + (yanlisOrani * 100).ToString("0") +
                             ": bilgi değil dikkat hatası olabilir, emin olmadığın soruyu boş bırak.";
                }

                analiz.SonOrtalama = ort;
                analiz.Fark = fark;
                analiz.Durum = durum;
                analiz.Oneri = oneri;
                analiz.Agirlik = Math.Max(fark, 0.2) * (geriliyor ? 1.5 : 1.0);
                sonuclar.Add(analiz);
            }

            // Haftalık saati ağırlığa göre dağıt
            double toplamAgirlik = sonuclar.Sum(s => s.Agirlik);
            foreach (var s in sonuclar)
                s.HaftalikSaat = toplamAgirlik > 0 ? haftalikSaat * s.Agirlik / toplamAgirlik : 0;

            return sonuclar;
        }
    }
}