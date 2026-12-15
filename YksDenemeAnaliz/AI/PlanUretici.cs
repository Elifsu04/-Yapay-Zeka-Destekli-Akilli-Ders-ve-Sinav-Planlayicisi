using System;
using System.Collections.Generic;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    // Ağırlıklara göre haftalık çalışma planı üreten kural tabanlı planlayıcı
    public class PlanUretici
    {
        public int YerlesmeyenDakika { get; private set; }

        public List<PlanBlogu> Uret(Dictionary<int, double> agirlik, double haftalikSaat,
                                    double gunlukMaxSaat, DateTime ilkGun, int gunSayisi)
        {
            if (agirlik == null || agirlik.Count == 0)
                throw new ArgumentException("Plan için ders ağırlığı bulunamadı.");
            if (haftalikSaat <= 0 || gunlukMaxSaat <= 0 || gunSayisi <= 0)
                throw new ArgumentException("Plan parametreleri geçersiz.");

            YerlesmeyenDakika = 0;
            double toplamAgirlik = agirlik.Values.Sum();
            double toplamDk = haftalikSaat * 60;

            // 1) Her dersin süresini 15 dk'ya yuvarlayıp 60 dk'lık bloklara böl
            var kuyruklar = new Dictionary<int, Queue<int>>();
            foreach (var kv in agirlik)
            {
                int dk = (int)(Math.Round(toplamDk * kv.Value / toplamAgirlik / 15.0) * 15);
                var q = new Queue<int>();
                while (dk >= 60) { q.Enqueue(60); dk -= 60; }
                if (dk >= 30) q.Enqueue(dk);
                if (q.Count > 0) kuyruklar[kv.Key] = q;
            }

            // 2) Dersleri dağıtarak sırala: her seferinde en çok bloğu kalan dersten al
            var sirali = new List<KeyValuePair<int, int>>();
            while (kuyruklar.Count > 0)
            {
                var en = kuyruklar.OrderByDescending(k => k.Value.Count).First();
                sirali.Add(new KeyValuePair<int, int>(en.Key, en.Value.Dequeue()));
                if (en.Value.Count == 0) kuyruklar.Remove(en.Key);
            }

            // 3) Günlere yerleştir
            int kapasite = (int)(gunlukMaxSaat * 60);
            var yuk = new int[gunSayisi];
            var gunDersleri = new List<HashSet<int>>();
            var gunBloklari = new List<List<KeyValuePair<int, int>>>();
            for (int g = 0; g < gunSayisi; g++)
            {
                gunDersleri.Add(new HashSet<int>());
                gunBloklari.Add(new List<KeyValuePair<int, int>>());
            }

            foreach (var b in sirali)
            {
                int secilen = -1;
                // Önce bu dersin o gün olmadığı, en az yüklü gün
                for (int g = 0; g < gunSayisi; g++)
                    if (yuk[g] + b.Value <= kapasite && !gunDersleri[g].Contains(b.Key)
                        && (secilen < 0 || yuk[g] < yuk[secilen]))
                        secilen = g;
                // Olmazsa aynı dersin tekrar etmesine izin ver
                if (secilen < 0)
                    for (int g = 0; g < gunSayisi; g++)
                        if (yuk[g] + b.Value <= kapasite && (secilen < 0 || yuk[g] < yuk[secilen]))
                            secilen = g;

                if (secilen < 0) { YerlesmeyenDakika += b.Value; continue; }

                yuk[secilen] += b.Value;
                gunDersleri[secilen].Add(b.Key);
                gunBloklari[secilen].Add(b);
            }

            // 4) Saat ata: her gün 17:00'den başla, bloklar arası 15 dk ara
            var sonuc = new List<PlanBlogu>();
            for (int g = 0; g < gunSayisi; g++)
            {
                var bas = TimeSpan.FromHours(17);
                foreach (var b in gunBloklari[g])
                {
                    // Gece yarısını aşan blok yerleştirilmez
                    if (bas.Add(TimeSpan.FromMinutes(b.Value)) > TimeSpan.FromHours(24))
                    {
                        YerlesmeyenDakika += b.Value;
                        continue;
                    }
                    sonuc.Add(new PlanBlogu
                    {
                        DersId = b.Key,
                        Tarih = ilkGun.Date.AddDays(g),
                        Baslangic = bas,
                        SureDakika = b.Value
                    });
                    bas = bas.Add(TimeSpan.FromMinutes(b.Value + 15));
                }
            }
            return sonuc;
        }
    }
}