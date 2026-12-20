
using System;
using System.Collections.Generic;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public class PlanUretici
    {
        public int YerlesmeyenDakika { get; private set; }

        // Eski kullanım: mevcut kodlarla uyumluluk sağlar.
        public List<PlanBlogu> Uret(
            Dictionary<int, double> agirlik,
            double haftalikSaat,
            double gunlukMaxSaat,
            DateTime ilkGun,
            int gunSayisi)
        {
            return Uret(
                agirlik,
                haftalikSaat,
                gunlukMaxSaat,
                ilkGun,
                gunSayisi,
                new TimeSpan(17, 0, 0),
                15);
        }

        // Yeni kullanım: başlangıç saati ve mola süresi seçilebilir.
        public List<PlanBlogu> Uret(
            Dictionary<int, double> agirlik,
            double haftalikSaat,
            double gunlukMaxSaat,
            DateTime ilkGun,
            int gunSayisi,
            TimeSpan baslangicSaati,
            int molaDakikasi)
        {
            YerlesmeyenDakika = 0;

            // 1. Giriş kontrolleri
            if (agirlik == null || agirlik.Count == 0)
                throw new ArgumentException(
                    "Plan için ders ağırlığı bulunamadı.");

            if (double.IsNaN(haftalikSaat) ||
                double.IsInfinity(haftalikSaat) ||
                haftalikSaat <= 0)
                throw new ArgumentException(
                    "Haftalık çalışma saati geçersiz.");

            if (double.IsNaN(gunlukMaxSaat) ||
                double.IsInfinity(gunlukMaxSaat) ||
                gunlukMaxSaat <= 0 ||
                gunlukMaxSaat > 12)
                throw new ArgumentException(
                    "Günlük çalışma saati 0 ile 12 arasında olmalıdır.");

            if (gunSayisi <= 0 || gunSayisi > 90)
                throw new ArgumentException(
                    "Plan gün sayısı 1 ile 90 arasında olmalıdır.");

            if (ilkGun == DateTime.MinValue)
                throw new ArgumentException(
                    "Başlangıç tarihi geçersiz.");

            if (baslangicSaati < TimeSpan.Zero ||
                baslangicSaati >= TimeSpan.FromDays(1))
                throw new ArgumentException(
                    "Başlangıç saati geçersiz.");

            if (molaDakikasi < 0 || molaDakikasi > 180)
                throw new ArgumentException(
                    "Mola süresi 0 ile 180 dakika arasında olmalıdır.");

            if (agirlik.Any(x =>
                x.Key <= 0 ||
                double.IsNaN(x.Value) ||
                double.IsInfinity(x.Value) ||
                x.Value < 0))
                throw new ArgumentException(
                    "Ders kimliği veya ağırlığı geçersiz.");

            double toplamAgirlik = agirlik.Values.Sum();

            if (double.IsNaN(toplamAgirlik) ||
                double.IsInfinity(toplamAgirlik) ||
                toplamAgirlik <= 0)
                throw new ArgumentException(
                    "Toplam ders ağırlığı geçersiz.");

            // 2. Haftalık toplam süre
            double hedefDakika = haftalikSaat * 60;

            if (double.IsNaN(hedefDakika) ||
                double.IsInfinity(hedefDakika) ||
                hedefDakika > int.MaxValue)
                throw new ArgumentException(
                    "Haftalık süre çok yüksek.");

            int toplamDakika = (int)Math.Round(
                hedefDakika,
                MidpointRounding.AwayFromZero);

            // 3. Ders ağırlıklarına göre süre dağıtımı
            var dagitim = agirlik
                .Where(x => x.Value > 0)
                .Select(x =>
                {
                    double pay =
                        toplamDakika * (x.Value / toplamAgirlik);

                    int tamDakika = (int)Math.Floor(pay);

                    return new
                    {
                        DersId = x.Key,
                        Dakika = tamDakika,
                        Kalan = pay - tamDakika
                    };
                })
                .ToList();

            var sureler = dagitim.ToDictionary(
                x => x.DersId,
                x => x.Dakika);

            int dagitilanDakika = sureler.Values.Sum();

            int kalanDakika =
                toplamDakika - dagitilanDakika;

            foreach (var item in dagitim
                .OrderByDescending(x => x.Kalan)
                .ThenBy(x => x.DersId)
                .Take(kalanDakika))
            {
                sureler[item.DersId]++;
            }

            // 4. Dersleri en fazla 60 dakikalık bloklara ayır
            var bloklar =
                new List<KeyValuePair<int, int>>();

            foreach (var item in sureler)
            {
                int kalan = item.Value;

                while (kalan > 0)
                {
                    int blokDakika = Math.Min(60, kalan);

                    bloklar.Add(
                        new KeyValuePair<int, int>(
                            item.Key,
                            blokDakika));

                    kalan -= blokDakika;
                }
            }

            // Büyük blokları önce yerleştir.
            bloklar = bloklar
                .OrderByDescending(x => x.Value)
                .ThenBy(x => x.Key)
                .ToList();

            // 5. Günlük kapasite
            int gunlukMaxDakika = (int)Math.Floor(
                gunlukMaxSaat * 60);

            // Başlangıç saatinden gece yarısına kadar kalan süre.
            int gunlukZamanAraligi =
                (int)(TimeSpan.FromDays(1) - baslangicSaati)
                .TotalMinutes;

            // Kullanıcının belirlediği günlük sınır ile
            // kullanılabilir zaman aralığının küçüğü alınır.
            int gunlukKapasite = Math.Min(
                gunlukMaxDakika,
                gunlukZamanAraligi);

            var gunlukCalisma = new int[gunSayisi];
            var gunlukGecenSure = new int[gunSayisi];

            var gunBloklari =
                new List<List<KeyValuePair<int, int>>>();

            for (int i = 0; i < gunSayisi; i++)
            {
                gunBloklari.Add(
                    new List<KeyValuePair<int, int>>());
            }

            // 6. Blokları günlere dengeli dağıt
            foreach (var blok in bloklar)
            {
                int secilenGun = -1;
                int enAzCalisma = int.MaxValue;

                // Önce farklı derslerin art arda gelmesini tercih et.
                for (int g = 0; g < gunSayisi; g++)
                {
                    int mola = gunBloklari[g].Count > 0
                        ? molaDakikasi
                        : 0;

                    int yeniCalisma =
                        gunlukCalisma[g] + blok.Value;

                    int yeniGecenSure =
                        gunlukGecenSure[g] +
                        mola + blok.Value;

                    if (yeniCalisma > gunlukKapasite ||
                        yeniGecenSure > gunlukZamanAraligi)
                        continue;

                    bool ayniDers =
                        gunBloklari[g].Count > 0 &&
                        gunBloklari[g].Last().Key == blok.Key;

                    if (ayniDers)
                        continue;

                    if (yeniCalisma < enAzCalisma)
                    {
                        enAzCalisma = yeniCalisma;
                        secilenGun = g;
                    }
                }

                // Farklı ders mümkün değilse aynı derse izin ver.
                if (secilenGun == -1)
                {
                    for (int g = 0; g < gunSayisi; g++)
                    {
                        int mola = gunBloklari[g].Count > 0
                            ? molaDakikasi
                            : 0;

                        int yeniCalisma =
                            gunlukCalisma[g] + blok.Value;

                        int yeniGecenSure =
                            gunlukGecenSure[g] +
                            mola + blok.Value;

                        if (yeniCalisma > gunlukKapasite ||
                            yeniGecenSure > gunlukZamanAraligi)
                            continue;

                        if (yeniCalisma < enAzCalisma)
                        {
                            enAzCalisma = yeniCalisma;
                            secilenGun = g;
                        }
                    }
                }

                // Hiçbir güne sığmayan süre.
                if (secilenGun == -1)
                {
                    YerlesmeyenDakika += blok.Value;
                    continue;
                }

                int ara = gunBloklari[secilenGun].Count > 0
                    ? molaDakikasi
                    : 0;

                gunlukCalisma[secilenGun] += blok.Value;

                gunlukGecenSure[secilenGun] +=
                    ara + blok.Value;

                gunBloklari[secilenGun].Add(blok);
            }

            // 7. Tarih ve başlangıç saatlerini oluştur
            var sonuc = new List<PlanBlogu>();

            for (int g = 0; g < gunSayisi; g++)
            {
                TimeSpan baslangic = baslangicSaati;

                foreach (var blok in gunBloklari[g])
                {
                    sonuc.Add(new PlanBlogu
                    {
                        DersId = blok.Key,
                        Tarih = ilkGun.Date.AddDays(g),
                        Baslangic = baslangic,
                        SureDakika = blok.Value
                    });

                    baslangic = baslangic.Add(
                        TimeSpan.FromMinutes(
                            blok.Value + molaDakikasi));
                }
            }

            return sonuc
                .OrderBy(x => x.Tarih)
                .ThenBy(x => x.Baslangic)
                .ToList();
        }
    }
}
