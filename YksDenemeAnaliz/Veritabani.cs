using System;
using System.Data.SQLite;
using System.IO;

namespace YksDenemeAnaliz
{
    public static class Veritabani
    {
        // Veritabanı dosyası exe'nin yanında "yks.db" adıyla oluşur
        private static readonly string DosyaYolu =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "yks.db");

        public static string BaglantiMetni = "Data Source=" + DosyaYolu + ";Version=3;";

        // YKS kuralı: 4 yanlış 1 doğruyu götürür
        public static double NetHesapla(int dogru, int yanlis)
        {
            return dogru - yanlis / 4.0;
        }
        public class AyarBilgisi
        {
            public string Alan = "Sayısal";
            public double HedefTYT = 100;
            public double HedefAYT = 50;
            public DateTime SinavTarihi = new DateTime(2027, 6, 19);
        }

        public static AyarBilgisi AyarOku()
        {
            var ayar = new AyarBilgisi();
            using (var baglanti = new SQLiteConnection(BaglantiMetni))
            {
                baglanti.Open();
                using (var komut = new SQLiteCommand("SELECT Alan, HedefTYTNet, HedefAYTNet, SinavTarihi FROM Ayarlar WHERE Id=1", baglanti))
                using (var okuyucu = komut.ExecuteReader())
                {
                    if (okuyucu.Read())
                    {
                        ayar.Alan = okuyucu.IsDBNull(0) ? ayar.Alan : okuyucu.GetString(0);
                        ayar.HedefTYT = okuyucu.IsDBNull(1) ? ayar.HedefTYT : okuyucu.GetDouble(1);
                        ayar.HedefAYT = okuyucu.IsDBNull(2) ? ayar.HedefAYT : okuyucu.GetDouble(2);
                        DateTime t;
                        if (!okuyucu.IsDBNull(3) && DateTime.TryParse(okuyucu.GetString(3), out t))
                            ayar.SinavTarihi = t;
                    }
                }
            }
            return ayar;
        }

        public static void AyarKaydet(AyarBilgisi a)
        {
            using (var baglanti = new SQLiteConnection(BaglantiMetni))
            {
                baglanti.Open();
                string sql = "INSERT OR REPLACE INTO Ayarlar (Id, Alan, HedefTYTNet, HedefAYTNet, SinavTarihi) VALUES (1, @a, @t, @y, @s)";
                using (var komut = new SQLiteCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@a", a.Alan);
                    komut.Parameters.AddWithValue("@t", a.HedefTYT);
                    komut.Parameters.AddWithValue("@y", a.HedefAYT);
                    komut.Parameters.AddWithValue("@s", a.SinavTarihi.ToString("yyyy-MM-dd"));
                    komut.ExecuteNonQuery();
                }
            }
        }

        public static void Baslat()
        {
            using (var baglanti = new SQLiteConnection(BaglantiMetni))
            {
                baglanti.Open();
                TablolariOlustur(baglanti);
                DersleriYukle(baglanti);
            }
        }

        private static void TablolariOlustur(SQLiteConnection baglanti)
        {
            string sql = @"
CREATE TABLE IF NOT EXISTS Dersler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad TEXT NOT NULL,
    SinavTuru TEXT NOT NULL,
    Alan TEXT NOT NULL,
    SoruSayisi INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS Denemeler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Tarih TEXT NOT NULL,
    SinavTuru TEXT NOT NULL,
    DenemeAdi TEXT,
    ToplamNet REAL
);
CREATE TABLE IF NOT EXISTS DenemeSonuclari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DenemeId INTEGER NOT NULL,
    DersId INTEGER NOT NULL,
    Dogru INTEGER,
    Yanlis INTEGER,
    Bos INTEGER,
    Net REAL,
    FOREIGN KEY (DenemeId) REFERENCES Denemeler(Id),
    FOREIGN KEY (DersId) REFERENCES Dersler(Id)
);
CREATE TABLE IF NOT EXISTS CalismaKayitlari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DersId INTEGER NOT NULL,
    Tarih TEXT NOT NULL,
    SureDakika INTEGER NOT NULL,
    FOREIGN KEY (DersId) REFERENCES Dersler(Id)
);
CREATE TABLE IF NOT EXISTS Gorevler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DersId INTEGER NOT NULL,
    Baslik TEXT NOT NULL,
    SonTarih TEXT,
    Tamamlandi INTEGER DEFAULT 0,
    FOREIGN KEY (DersId) REFERENCES Dersler(Id)
);
CREATE TABLE IF NOT EXISTS Ayarlar (
    Id INTEGER PRIMARY KEY,
    Alan TEXT,
    HedefTYTNet REAL,
    HedefAYTNet REAL,
    SinavTarihi TEXT
);
CREATE TABLE IF NOT EXISTS PlanBloklari (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DersId INTEGER NOT NULL,
    Tarih TEXT NOT NULL,
    Baslangic TEXT NOT NULL,
    SureDakika INTEGER NOT NULL,
    FOREIGN KEY (DersId) REFERENCES Dersler(Id)
);";
            using (var komut = new SQLiteCommand(sql, baglanti))
            {
                komut.ExecuteNonQuery();
            }
        }

        private static void DersleriYukle(SQLiteConnection baglanti)
        {
            // Dersler daha önce yüklendiyse tekrar yükleme
            using (var kontrol = new SQLiteCommand("SELECT COUNT(*) FROM Dersler", baglanti))
            {
                if (Convert.ToInt32(kontrol.ExecuteScalar()) > 0) return;
            }

            // TYT
            DersEkle(baglanti, "Türkçe", "TYT", "Ortak", 40);
            DersEkle(baglanti, "Tarih", "TYT", "Ortak", 5);
            DersEkle(baglanti, "Coğrafya", "TYT", "Ortak", 5);
            DersEkle(baglanti, "Felsefe", "TYT", "Ortak", 5);
            DersEkle(baglanti, "Din Kültürü", "TYT", "Ortak", 5);
            DersEkle(baglanti, "Matematik", "TYT", "Ortak", 30);
            DersEkle(baglanti, "Geometri", "TYT", "Ortak", 10);
            DersEkle(baglanti, "Fizik", "TYT", "Ortak", 7);
            DersEkle(baglanti, "Kimya", "TYT", "Ortak", 7);
            DersEkle(baglanti, "Biyoloji", "TYT", "Ortak", 6);

            // AYT Sayısal
            DersEkle(baglanti, "Matematik", "AYT", "Sayısal", 40);
            DersEkle(baglanti, "Fizik", "AYT", "Sayısal", 14);
            DersEkle(baglanti, "Kimya", "AYT", "Sayısal", 13);
            DersEkle(baglanti, "Biyoloji", "AYT", "Sayısal", 13);

            // AYT Eşit Ağırlık
            DersEkle(baglanti, "Matematik", "AYT", "Eşit Ağırlık", 40);
            DersEkle(baglanti, "Edebiyat", "AYT", "Eşit Ağırlık", 24);
            DersEkle(baglanti, "Tarih-1", "AYT", "Eşit Ağırlık", 10);
            DersEkle(baglanti, "Coğrafya-1", "AYT", "Eşit Ağırlık", 6);

            // AYT Sözel
            DersEkle(baglanti, "Edebiyat", "AYT", "Sözel", 24);
            DersEkle(baglanti, "Tarih-1", "AYT", "Sözel", 10);
            DersEkle(baglanti, "Coğrafya-1", "AYT", "Sözel", 6);
            DersEkle(baglanti, "Tarih-2", "AYT", "Sözel", 11);
            DersEkle(baglanti, "Coğrafya-2", "AYT", "Sözel", 11);
            DersEkle(baglanti, "Felsefe Grubu", "AYT", "Sözel", 12);
            DersEkle(baglanti, "Din Kültürü", "AYT", "Sözel", 6);
        }

        private static void DersEkle(SQLiteConnection baglanti, string ad, string sinav, string alan, int soru)
        {
            string sql = "INSERT INTO Dersler (Ad, SinavTuru, Alan, SoruSayisi) VALUES (@ad, @sinav, @alan, @soru)";
            using (var komut = new SQLiteCommand(sql, baglanti))
            {
                komut.Parameters.AddWithValue("@ad", ad);
                komut.Parameters.AddWithValue("@sinav", sinav);
                komut.Parameters.AddWithValue("@alan", alan);
                komut.Parameters.AddWithValue("@soru", soru);
                komut.ExecuteNonQuery();
            }
        }
    }
}