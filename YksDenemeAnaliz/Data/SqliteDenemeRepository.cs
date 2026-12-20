
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteDenemeRepository :
        SqliteRepositoryBase, IDenemeRepository
    {
        private readonly string _baglantiMetni;

        public SqliteDenemeRepository(string baglantiMetni)
            : base(baglantiMetni)
        {
            if (string.IsNullOrWhiteSpace(baglantiMetni))
                throw new ArgumentException(
                    "Veritabanı bağlantı metni boş olamaz.");

            _baglantiMetni = baglantiMetni;
        }

        // DERSLERİ GETİR
        public List<Ders> DersleriGetir(
            string sinavTuru, string alan)
        {
            if (string.IsNullOrWhiteSpace(sinavTuru))
                throw new ArgumentException(
                    "Sınav türü belirtilmelidir.");

            if (string.IsNullOrWhiteSpace(alan))
                throw new ArgumentException(
                    "Ders alanı belirtilmelidir.");

            var liste = new List<Ders>();

            using (var baglanti =
                new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                const string sql =
                    @"SELECT Id, Ad, SinavTuru, Alan, SoruSayisi
                      FROM Dersler
                      WHERE SinavTuru = @sinav
                      AND Alan = @alan
                      ORDER BY Id";

                using (var komut =
                    new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue(
                        "@sinav", sinavTuru);

                    komut.Parameters.AddWithValue(
                        "@alan", alan);

                    using (var okuyucu =
                        komut.ExecuteReader())
                    {
                        while (okuyucu.Read())
                        {
                            liste.Add(new Ders
                            {
                                Id = Convert.ToInt32(
                                    okuyucu["Id"]),

                                Ad = Convert.ToString(
                                    okuyucu["Ad"]),

                                SinavTuru = Convert.ToString(
                                    okuyucu["SinavTuru"]),

                                Alan = Convert.ToString(
                                    okuyucu["Alan"]),

                                SoruSayisi = Convert.ToInt32(
                                    okuyucu["SoruSayisi"])
                            });
                        }
                    }
                }
            }

            return liste;
        }

        // DENEME EKLE
        public void Ekle(Deneme deneme)
        {
            if (deneme == null)
                throw new ArgumentNullException(
                    "deneme");

            if (string.IsNullOrWhiteSpace(deneme.Ad))
                throw new ArgumentException(
                    "Deneme adı boş olamaz.");

            if (deneme.Tur != "TYT" &&
                deneme.Tur != "AYT")
                throw new ArgumentException(
                    "Sınav türü TYT veya AYT olmalıdır.");

            if (deneme.Sonuclar == null ||
                deneme.Sonuclar.Count == 0)
                throw new ArgumentException(
                    "Denemeye en az bir ders sonucu eklenmelidir.");

            // Veritabanına yazmadan önce bütün sonuçları doğrula.
            var kullanilanDersler = new HashSet<int>();

            foreach (var sonuc in deneme.Sonuclar)
            {
                if (sonuc == null || sonuc.Ders == null)
                    throw new ArgumentException(
                        "Geçersiz ders sonucu bulundu.");

                if (sonuc.Ders.Id <= 0)
                    throw new ArgumentException(
                        "Ders kimliği geçersiz.");

                if (!kullanilanDersler.Add(sonuc.Ders.Id))
                    throw new ArgumentException(
                        "Aynı ders denemeye birden fazla eklenemez.");

                if (sonuc.Dogru < 0 ||
                    sonuc.Yanlis < 0)
                    throw new ArgumentException(
                        "Doğru ve yanlış sayıları negatif olamaz.");

                if (sonuc.Ders.SoruSayisi <= 0)
                    throw new ArgumentException(
                        "Dersin soru sayısı geçersiz.");

                if (sonuc.Dogru + sonuc.Yanlis >
                    sonuc.Ders.SoruSayisi)
                    throw new ArgumentException(
                        sonuc.Ders.Ad +
                        " dersinde girilen doğru ve yanlış sayısı toplam soru sayısını aşıyor.");
            }

            // AYT denemesinde bütün dersler aynı alana ait olmalı.
            if (deneme.Tur == "AYT")
            {
                var alanlar = deneme.Sonuclar
                    .Select(s => s.Ders.Alan)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (alanlar.Count != 1 ||
                    string.IsNullOrWhiteSpace(alanlar[0]))
                    throw new ArgumentException(
                        "AYT denemesindeki dersler aynı alana ait olmalıdır.");
            }

            using (var baglanti =
                new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                using (var islem =
                    baglanti.BeginTransaction())
                {
                    try
                    {
                        const string sqlDeneme =
                            @"INSERT INTO Denemeler
                              (Tarih, SinavTuru, DenemeAdi, ToplamNet)
                              VALUES
                              (@tarih, @sinav, @ad, @net);

                              SELECT last_insert_rowid();";

                        using (var komut =
                            new SQLiteCommand(
                                sqlDeneme,
                                baglanti,
                                islem))
                        {
                            komut.Parameters.AddWithValue(
                                "@tarih",
                                deneme.Tarih.ToString(
                                    "yyyy-MM-dd",
                                    CultureInfo.InvariantCulture));

                            komut.Parameters.AddWithValue(
                                "@sinav", deneme.Tur);

                            komut.Parameters.AddWithValue(
                                "@ad", deneme.Ad.Trim());

                            komut.Parameters.AddWithValue(
                                "@net", deneme.ToplamNet);

                            deneme.Id = Convert.ToInt32(
                                komut.ExecuteScalar());
                        }

                        const string sqlSonuc =
                            @"INSERT INTO DenemeSonuclari
                              (DenemeId, DersId, Dogru, Yanlis, Bos, Net)
                              VALUES
                              (@denemeId, @dersId, @dogru,
                               @yanlis, @bos, @net)";

                        foreach (var sonuc in deneme.Sonuclar)
                        {
                            using (var komut =
                                new SQLiteCommand(
                                    sqlSonuc,
                                    baglanti,
                                    islem))
                            {
                                komut.Parameters.AddWithValue(
                                    "@denemeId", deneme.Id);

                                komut.Parameters.AddWithValue(
                                    "@dersId", sonuc.Ders.Id);

                                komut.Parameters.AddWithValue(
                                    "@dogru", sonuc.Dogru);

                                komut.Parameters.AddWithValue(
                                    "@yanlis", sonuc.Yanlis);

                                komut.Parameters.AddWithValue(
                                    "@bos", sonuc.Bos);

                                komut.Parameters.AddWithValue(
                                    "@net", sonuc.Net);

                                komut.ExecuteNonQuery();
                            }
                        }

                        islem.Commit();
                    }
                    catch
                    {
                        islem.Rollback();
                        throw;
                    }
                }
            }
        }

        // BÜTÜN DENEMELERİ LİSTELE
        public List<Deneme> Listele()
        {
            var liste = new List<Deneme>();

            var harita =
                new Dictionary<int, Deneme>();

            // Bir AYT denemesinde farklı alanlardan ders
            // bulunursa bu denemeyi geçersiz işaretle.
            var karisikAytDenemeler =
                new HashSet<int>();

            using (var baglanti =
                new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                const string sqlDenemeler =
                    @"SELECT Id, Tarih, SinavTuru, DenemeAdi
                      FROM Denemeler
                      ORDER BY Id DESC";

                using (var komut =
                    new SQLiteCommand(
                        sqlDenemeler, baglanti))
                using (var okuyucu =
                    komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        string tur =
                            Convert.ToString(
                                okuyucu["SinavTuru"]);

                        Deneme deneme;

                        tur = (tur ?? "").Trim().ToUpperInvariant();

                        if (tur == "TYT")
                            deneme = new TytDeneme();
                        else if (tur == "AYT")
                            deneme = new AytDeneme();
                        else
                            continue;

                        deneme.Id = Convert.ToInt32(
                            okuyucu["Id"]);

                        DateTime tarih;

                        if (DateTime.TryParse(
                            Convert.ToString(
                                okuyucu["Tarih"]),
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out tarih))
                        {
                            deneme.Tarih = tarih;
                        }

                        deneme.Ad =
                            okuyucu["DenemeAdi"] == DBNull.Value
                            ? ""
                            : Convert.ToString(
                                okuyucu["DenemeAdi"]);

                        liste.Add(deneme);
                        harita[deneme.Id] = deneme;
                    }
                }

                const string sqlSonuclar =
                    @"SELECT
                        r.DenemeId,
                        r.Dogru,
                        r.Yanlis,
                        d.Id,
                        d.Ad,
                        d.SinavTuru,
                        d.Alan,
                        d.SoruSayisi
                      FROM DenemeSonuclari r
                      INNER JOIN Dersler d
                        ON d.Id = r.DersId
                      ORDER BY r.Id";

                using (var komut =
                    new SQLiteCommand(
                        sqlSonuclar, baglanti))
                using (var okuyucu =
                    komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        int denemeId =
                            Convert.ToInt32(
                                okuyucu["DenemeId"]);

                        Deneme deneme;

                        if (!harita.TryGetValue(
                            denemeId, out deneme))
                            continue;

                        var ders = new Ders
                        {
                            Id = Convert.ToInt32(
                                okuyucu["Id"]),

                            Ad = Convert.ToString(
                                okuyucu["Ad"]),

                            SinavTuru = Convert.ToString(
                                okuyucu["SinavTuru"]),

                            Alan = Convert.ToString(
                                okuyucu["Alan"]),

                            SoruSayisi = Convert.ToInt32(
                                okuyucu["SoruSayisi"])
                        };

                        var sonuc =
                            new DersSonucu(ders);

                        sonuc.Dogru =
                            Convert.ToInt32(
                                okuyucu["Dogru"]);

                        sonuc.Yanlis =
                            Convert.ToInt32(
                                okuyucu["Yanlis"]);

                        deneme.Sonuclar.Add(sonuc);

                        var ayt = deneme as AytDeneme;

                        if (ayt != null &&
                            !karisikAytDenemeler.Contains(
                                denemeId))
                        {
                            if (string.IsNullOrWhiteSpace(
                                ayt.Alan))
                            {
                                ayt.Alan = ders.Alan;
                            }
                            else if (!string.Equals(
                                ayt.Alan,
                                ders.Alan,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                ayt.Alan = "";
                                karisikAytDenemeler.Add(
                                    denemeId);
                            }
                        }
                    }
                }
            }

            return liste;
        }

        // DENEME ADINI GÜNCELLE
        public void AdGuncelle(
            int denemeId, string yeniAd)
        {
            if (denemeId <= 0)
                throw new ArgumentException(
                    "Deneme kimliği geçersiz.");

            if (string.IsNullOrWhiteSpace(yeniAd))
                throw new ArgumentException(
                    "Yeni deneme adı boş olamaz.");

            using (var baglanti =
                new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                const string sql =
                    @"UPDATE Denemeler
                      SET DenemeAdi = @ad
                      WHERE Id = @id";

                using (var komut =
                    new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue(
                        "@ad", yeniAd.Trim());

                    komut.Parameters.AddWithValue(
                        "@id", denemeId);

                    int etkilenen =
                        komut.ExecuteNonQuery();

                    if (etkilenen == 0)
                        throw new InvalidOperationException(
                            "Güncellenecek deneme bulunamadı.");
                }
            }
        }

        // DENEME SİL
        public void Sil(int denemeId)
        {
            if (denemeId <= 0)
                throw new ArgumentException(
                    "Deneme kimliği geçersiz.");

            using (var baglanti =
                new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                using (var islem =
                    baglanti.BeginTransaction())
                {
                    try
                    {
                        const string sqlSonuclar =
                            @"DELETE FROM DenemeSonuclari
                              WHERE DenemeId = @id";

                        using (var komut =
                            new SQLiteCommand(
                                sqlSonuclar,
                                baglanti,
                                islem))
                        {
                            komut.Parameters.AddWithValue(
                                "@id", denemeId);

                            komut.ExecuteNonQuery();
                        }

                        const string sqlDeneme =
                            @"DELETE FROM Denemeler
                              WHERE Id = @id";

                        int etkilenen;

                        using (var komut =
                            new SQLiteCommand(
                                sqlDeneme,
                                baglanti,
                                islem))
                        {
                            komut.Parameters.AddWithValue(
                                "@id", denemeId);

                            etkilenen =
                                komut.ExecuteNonQuery();
                        }

                        if (etkilenen == 0)
                            throw new InvalidOperationException(
                                "Silinecek deneme bulunamadı.");

                        islem.Commit();
                    }
                    catch
                    {
                        islem.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
