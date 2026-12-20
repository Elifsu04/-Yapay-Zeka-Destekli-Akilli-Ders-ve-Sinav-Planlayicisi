
using System;
using System.Data;
using System.Data.SQLite;

namespace YksDenemeAnaliz.Data
{
    // Bütün SQLite repository sınıflarının ortak temel sınıfı.
    public abstract class SqliteRepositoryBase
    {
        protected readonly string _baglantiMetni;

        protected SqliteRepositoryBase(string baglantiMetni)
        {
            if (string.IsNullOrWhiteSpace(baglantiMetni))
                throw new ArgumentException(
                    "Veritabanı bağlantı metni boş olamaz.",
                    "baglantiMetni");

            _baglantiMetni = baglantiMetni;
        }

        // VERİTABANI BAĞLANTISI
        protected SQLiteConnection BaglantiAc()
        {
            var baglanti =
                new SQLiteConnection(_baglantiMetni);

            try
            {
                baglanti.Open();
                return baglanti;
            }
            catch
            {
                baglanti.Dispose();
                throw;
            }
        }

        // PARAMETRELİ SQL KOMUTU OLUŞTURMA
        private static SQLiteCommand KomutOlustur(
            string sql,
            SQLiteConnection baglanti,
            object[] ciftler)
        {
            if (string.IsNullOrWhiteSpace(sql))
                throw new ArgumentException(
                    "SQL sorgusu boş olamaz.");

            if (baglanti == null ||
                baglanti.State != ConnectionState.Open)
                throw new InvalidOperationException(
                    "Veritabanı bağlantısı açık değil.");

            if (ciftler == null)
                ciftler = new object[0];

            if (ciftler.Length % 2 != 0)
                throw new ArgumentException(
                    "SQL parametreleri ad ve değer çiftleri halinde verilmelidir.");

            var komut = new SQLiteCommand(sql, baglanti);

            try
            {
                for (int i = 0; i < ciftler.Length; i += 2)
                {
                    if (!(ciftler[i] is string))
                        throw new ArgumentException(
                            "SQL parametre adı metin olmalıdır.");

                    string parametreAdi =
                        (string)ciftler[i];

                    if (string.IsNullOrWhiteSpace(parametreAdi))
                        throw new ArgumentException(
                            "SQL parametre adı boş olamaz.");

                    object deger =
                        ciftler[i + 1] ?? DBNull.Value;

                    komut.Parameters.AddWithValue(
                        parametreAdi, deger);
                }

                return komut;
            }
            catch
            {
                komut.Dispose();
                throw;
            }
        }

        // INSERT, UPDATE, DELETE VE DİĞER KOMUTLAR
        protected int Calistir(
            string sql, params object[] ciftler)
        {
            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(
                sql, baglanti, ciftler))
            {
                return komut.ExecuteNonQuery();
            }
        }

        // TEK DEĞER DÖNDÜREN SORGULAR
        protected object Skaler(
            string sql, params object[] ciftler)
        {
            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(
                sql, baglanti, ciftler))
            {
                return komut.ExecuteScalar();
            }
        }

        // TABLO DÖNDÜREN SORGULAR
        protected DataTable Tablo(
            string sql, params object[] ciftler)
        {
            var dt = new DataTable();

            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(
                sql, baglanti, ciftler))
            using (var okuyucu = komut.ExecuteReader())
            {
                dt.Load(okuyucu);
            }

            return dt;
        }
    }
}
