using System.Data;
using System.Data.SQLite;

namespace YksDenemeAnaliz.Data
{
    // Tüm SQLite repository'lerinin ortak atası: bağlantı ve sorgu kodu burada bir kez yazılır
    public abstract class SqliteRepositoryBase
    {
        protected readonly string _baglantiMetni;

        protected SqliteRepositoryBase(string baglantiMetni)
        {
            _baglantiMetni = baglantiMetni;
        }

        protected SQLiteConnection BaglantiAc()
        {
            var baglanti = new SQLiteConnection(_baglantiMetni);
            baglanti.Open();
            return baglanti;
        }

        // Parametreler ad/değer çifti olarak verilir: "@id", 5, "@ad", "x"
        private static SQLiteCommand KomutOlustur(string sql, SQLiteConnection baglanti, object[] ciftler)
        {
            var komut = new SQLiteCommand(sql, baglanti);
            for (int i = 0; i + 1 < ciftler.Length; i += 2)
                komut.Parameters.AddWithValue((string)ciftler[i], ciftler[i + 1]);
            return komut;
        }

        protected int Calistir(string sql, params object[] ciftler)
        {
            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(sql, baglanti, ciftler))
                return komut.ExecuteNonQuery();
        }

        protected object Skaler(string sql, params object[] ciftler)
        {
            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(sql, baglanti, ciftler))
                return komut.ExecuteScalar();
        }

        protected DataTable Tablo(string sql, params object[] ciftler)
        {
            var dt = new DataTable();
            using (var baglanti = BaglantiAc())
            using (var komut = KomutOlustur(sql, baglanti, ciftler))
            using (var okuyucu = komut.ExecuteReader())
                dt.Load(okuyucu);
            return dt;
        }
    }
}