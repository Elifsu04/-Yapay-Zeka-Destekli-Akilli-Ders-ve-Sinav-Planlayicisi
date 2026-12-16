using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public interface IPlanRepository
    {
        // ilkGun ve sonrasındaki, verilen derslere ait eski planı silip yenisini yazar
        void PlaniKaydet(List<PlanBlogu> bloklar, DateTime ilkGun, IEnumerable<int> dersIdleri);

        List<PlanBlogu> Listele();
    }

    public class SqlitePlanRepository : SqliteRepositoryBase, IPlanRepository
    {
        public SqlitePlanRepository(string baglantiMetni) : base(baglantiMetni)
        {
        }

        public void PlaniKaydet(List<PlanBlogu> bloklar, DateTime ilkGun, IEnumerable<int> dersIdleri)
        {
            string idler = string.Join(",", dersIdleri.Select(i => i.ToString()));   // int'ler, güvenli
            if (idler.Length == 0) return;

            using (var baglanti = BaglantiAc())
            using (var islem = baglanti.BeginTransaction())
            {
                using (var sil = new SQLiteCommand(
                    "DELETE FROM PlanBloklari WHERE Tarih >= @t AND DersId IN (" + idler + ")", baglanti, islem))
                {
                    sil.Parameters.AddWithValue("@t", ilkGun.ToString("yyyy-MM-dd"));
                    sil.ExecuteNonQuery();
                }

                foreach (var b in bloklar)
                {
                    using (var ek = new SQLiteCommand(
                        "INSERT INTO PlanBloklari (DersId, Tarih, Baslangic, SureDakika) VALUES (@d,@t,@b,@s)",
                        baglanti, islem))
                    {
                        ek.Parameters.AddWithValue("@d", b.DersId);
                        ek.Parameters.AddWithValue("@t", b.Tarih.ToString("yyyy-MM-dd"));
                        ek.Parameters.AddWithValue("@b", b.Baslangic.ToString(@"hh\:mm\:ss"));
                        ek.Parameters.AddWithValue("@s", b.SureDakika);
                        ek.ExecuteNonQuery();
                    }
                }
                islem.Commit();
            }
        }

        public List<PlanBlogu> Listele()
        {
            var dt = Tablo(
                "SELECT p.Id, p.DersId, p.Tarih, p.Baslangic, p.SureDakika, " +
                "d.Ad, d.SinavTuru, d.Alan, d.SoruSayisi " +
                "FROM PlanBloklari p JOIN Dersler d ON d.Id = p.DersId " +
                "ORDER BY p.Tarih, p.Baslangic");

            var liste = new List<PlanBlogu>();
            foreach (DataRow r in dt.Rows)
            {
                DateTime gun;
                TimeSpan saat;
                if (!DateTime.TryParse(Convert.ToString(r["Tarih"]), CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out gun)) continue;
                if (!TimeSpan.TryParse(Convert.ToString(r["Baslangic"]), CultureInfo.InvariantCulture,
                                       out saat)) continue;

                liste.Add(new PlanBlogu
                {
                    Id = Convert.ToInt32(r["Id"]),
                    DersId = Convert.ToInt32(r["DersId"]),
                    Tarih = gun.Date,
                    Baslangic = saat,
                    SureDakika = Convert.ToInt32(r["SureDakika"]),
                    Ders = new Ders
                    {
                        Id = Convert.ToInt32(r["DersId"]),
                        Ad = Convert.ToString(r["Ad"]),
                        SinavTuru = Convert.ToString(r["SinavTuru"]),
                        Alan = Convert.ToString(r["Alan"]),
                        SoruSayisi = Convert.ToInt32(r["SoruSayisi"])
                    }
                });
            }
            return liste;
        }
    }
}