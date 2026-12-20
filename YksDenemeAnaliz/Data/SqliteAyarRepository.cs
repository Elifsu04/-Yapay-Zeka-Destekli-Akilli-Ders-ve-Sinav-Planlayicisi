
using System;
using System.Data;
using System.Globalization;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteAyarRepository :
        SqliteRepositoryBase, IAyarRepository
    {
        public SqliteAyarRepository(string baglantiMetni)
            : base(baglantiMetni)
        {
        }

        public Ayar Oku()
        {
            var ayar = new Ayar();

            var dt = Tablo(
                @"SELECT Alan, HedefTYTNet,
                         HedefAYTNet, SinavTarihi,
                         GunlukHedefDakika
                  FROM Ayarlar
                  WHERE Id = 1");

            if (dt.Rows.Count == 0)
                return ayar;

            DataRow r = dt.Rows[0];

            if (r["Alan"] != DBNull.Value &&
                !string.IsNullOrWhiteSpace(Convert.ToString(r["Alan"])))
            {
                ayar.Alan = Convert.ToString(r["Alan"]);
            }

            if (r["HedefTYTNet"] != DBNull.Value)
            {
                ayar.HedefTYT = Convert.ToDouble(
                    r["HedefTYTNet"],
                    CultureInfo.InvariantCulture);
            }

            if (r["HedefAYTNet"] != DBNull.Value)
            {
                ayar.HedefAYT = Convert.ToDouble(
                    r["HedefAYTNet"],
                    CultureInfo.InvariantCulture);
            }

            if (r["GunlukHedefDakika"] != DBNull.Value)
            {
                ayar.GunlukHedefDakika = Convert.ToInt32(
                    r["GunlukHedefDakika"]);
            }

            DateTime tarih;

            if (r["SinavTarihi"] != DBNull.Value &&
                DateTime.TryParseExact(
                    Convert.ToString(r["SinavTarihi"]),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out tarih))
            {
                ayar.SinavTarihi = tarih;
            }

            return ayar;
        }

        public void Kaydet(Ayar ayar)
        {
            if (ayar == null)
                throw new ArgumentNullException("ayar");

            if (double.IsNaN(ayar.HedefTYT) ||
                double.IsInfinity(ayar.HedefTYT) ||
                ayar.HedefTYT < 0 ||
                ayar.HedefTYT > 120)
            {
                throw new ArgumentException(
                    "TYT hedef neti 0 ile 120 arasında olmalı.");
            }

            if (double.IsNaN(ayar.HedefAYT) ||
                double.IsInfinity(ayar.HedefAYT) ||
                ayar.HedefAYT < 0 ||
                ayar.HedefAYT > 80)
            {
                throw new ArgumentException(
                    "AYT hedef neti 0 ile 80 arasında olmalı.");
            }

            string alan = string.IsNullOrWhiteSpace(ayar.Alan)
                ? "Sayısal"
                : ayar.Alan.Trim();

            const string sql =
                @"INSERT OR REPLACE INTO Ayarlar
                  (Id, Alan, HedefTYTNet,
                   HedefAYTNet, SinavTarihi,
                   GunlukHedefDakika)
                  VALUES
                  (1, @alan, @tyt, @ayt, @tarih, @dakika)";

            Calistir(
                sql,
                "@alan", alan,
                "@tyt", ayar.HedefTYT,
                "@ayt", ayar.HedefAYT,
                "@tarih", ayar.SinavTarihi.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                "@dakika", ayar.GunlukHedefDakika);
        }
    }
}
