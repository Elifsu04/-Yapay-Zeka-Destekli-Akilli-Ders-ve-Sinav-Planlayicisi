using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public interface IPlanRepository
    {
        // ilkGun ve sonrasındaki, verilen derslere ait eski planı silip yenisini yazar
        void PlaniKaydet(List<PlanBlogu> bloklar, DateTime ilkGun, IEnumerable<int> dersIdleri);
    }

    public class SqlitePlanRepository : SqliteRepositoryBase, IPlanRepository
    {
        private readonly string _baglantiMetni;

        public SqlitePlanRepository(string baglantiMetni) : base(baglantiMetni)
        {
            _baglantiMetni = baglantiMetni;
        }

        public void PlaniKaydet(List<PlanBlogu> bloklar, DateTime ilkGun, IEnumerable<int> dersIdleri)
        {
            string idler = string.Join(",", dersIdleri.Select(i => i.ToString()));   // int'ler, güvenli
            if (idler.Length == 0) return;

            using (var baglanti = new SQLiteConnection(_baglantiMetni))
            {
                baglanti.Open();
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
        }
    }
}