using System;
using System.Data;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteAyarRepository : SqliteRepositoryBase, IAyarRepository
    {
        public SqliteAyarRepository(string baglantiMetni) : base(baglantiMetni)
        {
        }

        public Ayar Oku()
        {
            var ayar = new Ayar();
            var dt = Tablo("SELECT Alan, HedefTYTNet, HedefAYTNet, SinavTarihi FROM Ayarlar WHERE Id=1");
            if (dt.Rows.Count == 0) return ayar;   // henüz kayıt yoksa varsayılanlar

            DataRow r = dt.Rows[0];
            if (r["Alan"] != DBNull.Value) ayar.Alan = Convert.ToString(r["Alan"]);
            if (r["HedefTYTNet"] != DBNull.Value) ayar.HedefTYT = Convert.ToDouble(r["HedefTYTNet"]);
            if (r["HedefAYTNet"] != DBNull.Value) ayar.HedefAYT = Convert.ToDouble(r["HedefAYTNet"]);

            DateTime t;
            if (r["SinavTarihi"] != DBNull.Value && DateTime.TryParse(Convert.ToString(r["SinavTarihi"]), out t))
                ayar.SinavTarihi = t;
            return ayar;
        }

        public void Kaydet(Ayar ayar)
        {
            if (ayar == null) throw new ArgumentNullException("ayar");

            Calistir("INSERT OR REPLACE INTO Ayarlar (Id, Alan, HedefTYTNet, HedefAYTNet, SinavTarihi) " +
                     "VALUES (1, @a, @t, @y, @s)",
                     "@a", ayar.Alan,
                     "@t", ayar.HedefTYT,
                     "@y", ayar.HedefAYT,
                     "@s", ayar.SinavTarihi.ToString("yyyy-MM-dd"));
        }
    }
}