using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteDenemeRepository : SqliteRepositoryBase, IDenemeRepository
    {
        private readonly string _baglantiMetni;

        public SqliteDenemeRepository(string baglantiMetni) : base(baglantiMetni)
        {
            _baglantiMetni = baglantiMetni;
        }

        public List<Ders> DersleriGetir(string sinavTuru, string alan)
        {
            var liste = new List<Ders>();
            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();
                const string sql = "SELECT Id, Ad, SinavTuru, Alan, SoruSayisi FROM Dersler " +
                                   "WHERE SinavTuru=@s AND Alan=@a ORDER BY Id";
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@s", sinavTuru);
                    komut.Parameters.AddWithValue("@a", alan);
                    using (var o = komut.ExecuteReader())
                    {
                        while (o.Read())
                        {
                            liste.Add(new Ders
                            {
                                Id = o.GetInt32(0),
                                Ad = o.GetString(1),
                                SinavTuru = o.GetString(2),
                                Alan = o.GetString(3),
                                SoruSayisi = o.GetInt32(4)
                            });
                        }
                    }
                }
            }
            return liste;
        }

        public void Ekle(Deneme deneme)
        {
            if (deneme == null) throw new ArgumentNullException("deneme");

            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();
                // İşlem (transaction): ya hepsi kaydolur ya hiçbiri
                using (var islem = baglanti.BeginTransaction())
                {
                    const string sql1 = "INSERT INTO Denemeler (Tarih, SinavTuru, DenemeAdi, ToplamNet) " +
                                        "VALUES (@t,@s,@ad,@n); SELECT last_insert_rowid();";
                    using (var k1 = new SQLiteCommand(sql1, baglanti, islem))
                    {
                        k1.Parameters.AddWithValue("@t", deneme.Tarih.ToString("yyyy-MM-dd"));
                        k1.Parameters.AddWithValue("@s", deneme.Tur);
                        k1.Parameters.AddWithValue("@ad", deneme.Ad);
                        k1.Parameters.AddWithValue("@n", deneme.ToplamNet);
                        deneme.Id = Convert.ToInt32(k1.ExecuteScalar());
                    }

                    const string sql2 = "INSERT INTO DenemeSonuclari (DenemeId, DersId, Dogru, Yanlis, Bos, Net) " +
                                        "VALUES (@d,@ders,@do,@ya,@bo,@ne)";
                    foreach (var s in deneme.Sonuclar)
                    {
                        using (var k2 = new SQLiteCommand(sql2, baglanti, islem))
                        {
                            k2.Parameters.AddWithValue("@d", deneme.Id);
                            k2.Parameters.AddWithValue("@ders", s.Ders.Id);
                            k2.Parameters.AddWithValue("@do", s.Dogru);
                            k2.Parameters.AddWithValue("@ya", s.Yanlis);
                            k2.Parameters.AddWithValue("@bo", s.Bos);
                            k2.Parameters.AddWithValue("@ne", s.Net);
                            k2.ExecuteNonQuery();
                        }
                    }
                    islem.Commit();
                }
            }
        }

        public List<Deneme> Listele()
        {
            var liste = new List<Deneme>();
            var harita = new Dictionary<int, Deneme>();

            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();

                using (var k = new SQLiteCommand(
                    "SELECT Id, Tarih, SinavTuru, DenemeAdi FROM Denemeler ORDER BY Id DESC", baglanti))
                using (var o = k.ExecuteReader())
                {
                    while (o.Read())
                    {
                        // Çok biçimlilik: tür bilgisine göre doğru alt sınıf oluşturulur
                        Deneme d = o.GetString(2) == "TYT" ? (Deneme)new TytDeneme() : new AytDeneme();
                        d.Id = o.GetInt32(0);
                        DateTime t;
                        if (DateTime.TryParse(o.GetString(1), CultureInfo.InvariantCulture,
                                              DateTimeStyles.None, out t))
                            d.Tarih = t;
                        d.Ad = o.IsDBNull(3) ? "" : o.GetString(3);
                        liste.Add(d);
                        harita[d.Id] = d;
                    }
                }

                const string sql = "SELECT r.DenemeId, r.Dogru, r.Yanlis, " +
                                   "d.Id, d.Ad, d.SinavTuru, d.Alan, d.SoruSayisi " +
                                   "FROM DenemeSonuclari r JOIN Dersler d ON d.Id = r.DersId " +
                                   "ORDER BY r.Id";
                using (var k = new SQLiteCommand(sql, baglanti))
                using (var o = k.ExecuteReader())
                {
                    while (o.Read())
                    {
                        Deneme d;
                        if (!harita.TryGetValue(o.GetInt32(0), out d)) continue;

                        var ders = new Ders
                        {
                            Id = o.GetInt32(3),
                            Ad = o.GetString(4),
                            SinavTuru = o.GetString(5),
                            Alan = o.GetString(6),
                            SoruSayisi = o.GetInt32(7)
                        };
                        var sonuc = new DersSonucu(ders);
                        sonuc.Dogru = o.GetInt32(1);
                        sonuc.Yanlis = o.GetInt32(2);
                        d.Sonuclar.Add(sonuc);

                        var ayt = d as AytDeneme;
                        if (ayt != null && ayt.Alan == null) ayt.Alan = ders.Alan;
                    }
                }
            }
            return liste;
        }

        public void AdGuncelle(int denemeId, string yeniAd)
        {
            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();
                using (var k = new SQLiteCommand("UPDATE Denemeler SET DenemeAdi=@ad WHERE Id=@id", baglanti))
                {
                    k.Parameters.AddWithValue("@ad", yeniAd);
                    k.Parameters.AddWithValue("@id", denemeId);
                    k.ExecuteNonQuery();
                }
            }
        }

        public void Sil(int denemeId)
        {
            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();
                using (var islem = baglanti.BeginTransaction())
                {
                    using (var k1 = new SQLiteCommand("DELETE FROM DenemeSonuclari WHERE DenemeId=@id", baglanti, islem))
                    {
                        k1.Parameters.AddWithValue("@id", denemeId);
                        k1.ExecuteNonQuery();
                    }
                    using (var k2 = new SQLiteCommand("DELETE FROM Denemeler WHERE Id=@id", baglanti, islem))
                    {
                        k2.Parameters.AddWithValue("@id", denemeId);
                        k2.ExecuteNonQuery();
                    }
                    islem.Commit();
                }
            }
        }
    }
}