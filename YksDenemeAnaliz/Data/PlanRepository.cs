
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
        void PlaniKaydet(
            List<PlanBlogu> bloklar,
            DateTime ilkGun,
            IEnumerable<int> dersIdleri);

        List<PlanBlogu> Listele();
        List<PlanBlogu> Listele(
            DateTime baslangic, DateTime bitis);

        void PlaniGuncelle(PlanBlogu blok);

        void PlanSil(int id);
    }

    public class SqlitePlanRepository :
        SqliteRepositoryBase, IPlanRepository
    {
        public SqlitePlanRepository(string baglantiMetni)
            : base(baglantiMetni)
        {
        }

        // HAFTALIK PLANI KAYDET
        public void PlaniKaydet(
            List<PlanBlogu> bloklar,
            DateTime ilkGun,
            IEnumerable<int> dersIdleri)
        {
            if (bloklar == null)
                throw new ArgumentNullException("bloklar");

            if (dersIdleri == null)
                throw new ArgumentNullException("dersIdleri");

            var idler = dersIdleri
                .Distinct()
                .ToList();

            if (idler.Count == 0)
                throw new ArgumentException(
                    "Plan için ders seçilmelidir.");

            if (idler.Any(id => id <= 0))
                throw new ArgumentException(
                    "Geçersiz ders kimliği bulundu.");

            // Kaydedilecek blokları önceden doğrula.
            foreach (var blok in bloklar)
            {
                if (blok == null)
                    throw new ArgumentException(
                        "Plan içerisinde boş blok bulundu.");

                if (!idler.Contains(blok.DersId))
                    throw new ArgumentException(
                        "Plan bloğundaki ders seçilen dersler arasında değil.");

                if (blok.Tarih.Date < ilkGun.Date)
                    throw new ArgumentException(
                        "Başlangıç tarihinden önceki plan kaydedilemez.");

                if (blok.SureDakika <= 0 ||
                    blok.SureDakika > 1440)
                    throw new ArgumentException(
                        "Plan süresi geçersiz.");

                if (blok.Baslangic < TimeSpan.Zero ||
                    blok.Baslangic >= TimeSpan.FromDays(1))
                    throw new ArgumentException(
                        "Plan başlangıç saati geçersiz.");
            }

            if (bloklar.Count == 0)
                return;

            // Parametreli IN sorgusu oluştur.
            var parametreler = idler
                .Select((id, index) => "@id" + index)
                .ToList();

            string inSorgusu =
                string.Join(",", parametreler);

            using (var baglanti = BaglantiAc())
            using (var islem = baglanti.BeginTransaction())
            {
                try
                {
                    // Yalnızca seçilen derslerin başlangıç
                    // tarihinden sonraki eski planlarını sil.
                    string silSql =
                        "DELETE FROM PlanBloklari " +
                        "WHERE Tarih >= @t AND DersId IN (" +
                        inSorgusu + ")";

                    using (var sil = new SQLiteCommand(
                        silSql, baglanti, islem))
                    {
                        sil.Parameters.AddWithValue(
                            "@t",
                            ilkGun.ToString(
                                "yyyy-MM-dd",
                                CultureInfo.InvariantCulture));

                        for (int i = 0; i < idler.Count; i++)
                        {
                            sil.Parameters.AddWithValue(
                                parametreler[i],
                                idler[i]);
                        }

                        sil.ExecuteNonQuery();
                    }

                    // Yeni blokları kaydet.
                    const string ekleSql =
                        @"INSERT INTO PlanBloklari
                          (DersId, Tarih, Baslangic, SureDakika)
                          VALUES
                          (@dersId, @tarih, @baslangic, @sure)";

                    foreach (var blok in bloklar)
                    {
                        using (var ekle = new SQLiteCommand(
                            ekleSql, baglanti, islem))
                        {
                            ekle.Parameters.AddWithValue(
                                "@dersId", blok.DersId);

                            ekle.Parameters.AddWithValue(
                                "@tarih",
                                blok.Tarih.ToString(
                                    "yyyy-MM-dd",
                                    CultureInfo.InvariantCulture));

                            ekle.Parameters.AddWithValue(
                                "@baslangic",
                                blok.Baslangic.ToString(
                                    @"hh\:mm\:ss",
                                    CultureInfo.InvariantCulture));

                            ekle.Parameters.AddWithValue(
                                "@sure", blok.SureDakika);

                            ekle.ExecuteNonQuery();
                        }
                    }

                    // Bütün işlemler başarılıysa kaydet.
                    islem.Commit();
                }
                catch
                {
                    // Hata oluşursa eski kayıtları da koru.
                    islem.Rollback();
                    throw;
                }
            }
        }

        // TEK BİR PLAN BLOĞUNU GÜNCELLE
        public void PlaniGuncelle(PlanBlogu blok)
        {
            if (blok == null)
                throw new ArgumentNullException("blok");

            if (blok.Id <= 0)
                throw new ArgumentException("Geçersiz plan kimliği.");

            if (blok.DersId <= 0)
                throw new ArgumentException("Geçersiz ders seçimi.");

            if (blok.SureDakika <= 0 || blok.SureDakika > 1440)
                throw new ArgumentException("Plan süresi geçersiz.");

            if (blok.Baslangic < TimeSpan.Zero ||
                blok.Baslangic >= TimeSpan.FromDays(1))
                throw new ArgumentException("Başlangıç saati geçersiz.");

            const string sql =
                @"UPDATE PlanBloklari
          SET DersId = @dersId,
              Tarih = @tarih,
              Baslangic = @baslangic,
              SureDakika = @sure
          WHERE Id = @id";

            using (var baglanti = BaglantiAc())
            using (var komut = new SQLiteCommand(sql, baglanti))
            {
                komut.Parameters.AddWithValue("@dersId", blok.DersId);

                komut.Parameters.AddWithValue(
                    "@tarih",
                    blok.Tarih.ToString("yyyy-MM-dd",
                        CultureInfo.InvariantCulture));

                komut.Parameters.AddWithValue(
                    "@baslangic",
                    blok.Baslangic.ToString(
                        @"hh\:mm\:ss",
                        CultureInfo.InvariantCulture));

                komut.Parameters.AddWithValue("@sure", blok.SureDakika);
                komut.Parameters.AddWithValue("@id", blok.Id);

                int sonuc = komut.ExecuteNonQuery();

                if (sonuc == 0)
                    throw new InvalidOperationException(
                        "Güncellenecek plan bulunamadı.");
            }
        }

        // TEK BİR PLAN BLOĞUNU SİL
        public void PlanSil(int id)
        {
            if (id <= 0)
                throw new ArgumentException("Geçersiz plan kimliği.");

            const string sql =
                "DELETE FROM PlanBloklari WHERE Id = @id";

            using (var baglanti = BaglantiAc())
            using (var komut = new SQLiteCommand(sql, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);

                int sonuc = komut.ExecuteNonQuery();

                if (sonuc == 0)
                    throw new InvalidOperationException(
                        "Silinecek plan bulunamadı.");
            }
        }
        // KAYITLI PLANLARI LİSTELE
        public List<PlanBlogu> Listele()
        {
            const string sql =
                @"SELECT
                    p.Id,
                    p.DersId,
                    p.Tarih,
                    p.Baslangic,
                    p.SureDakika,
                    d.Ad,
                    d.SinavTuru,
                    d.Alan,
                    d.SoruSayisi
                  FROM PlanBloklari p
                  INNER JOIN Dersler d
                    ON d.Id = p.DersId
                  ORDER BY p.Tarih, p.Baslangic";

            var dt = Tablo(sql);

            var liste = new List<PlanBlogu>();

            foreach (DataRow r in dt.Rows)
            {
                DateTime gun;
                TimeSpan saat;

                if (!DateTime.TryParse(
                    Convert.ToString(r["Tarih"]),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out gun))
                    continue;

                if (!TimeSpan.TryParse(
                    Convert.ToString(r["Baslangic"]),
                    CultureInfo.InvariantCulture,
                    out saat))
                    continue;

                int sure;

                if (!int.TryParse(
                    Convert.ToString(r["SureDakika"]),
                    out sure))
                    continue;

                if (sure <= 0 || sure > 1440)
                    continue;

                liste.Add(new PlanBlogu
                {
                    Id = Convert.ToInt32(r["Id"]),

                    DersId = Convert.ToInt32(
                        r["DersId"]),

                    Tarih = gun.Date,

                    Baslangic = saat,

                    SureDakika = sure,

                    Ders = new Ders
                    {
                        Id = Convert.ToInt32(
                            r["DersId"]),

                        Ad = Convert.ToString(
                            r["Ad"]),

                        SinavTuru = Convert.ToString(
                            r["SinavTuru"]),

                        Alan = Convert.ToString(
                            r["Alan"]),

                        SoruSayisi = Convert.ToInt32(
                            r["SoruSayisi"])
                    }
                });
            }

            return liste;
        }

        // SEÇİLİ TARİH ARALIĞINDAKİ PLANLARI LİSTELE
        public List<PlanBlogu> Listele(
            DateTime baslangic, DateTime bitis)
        {
            if (bitis <= baslangic)
                throw new ArgumentException("Tarih aralığı geçersiz.");

            const string sql =
                @"SELECT
            p.Id,
            p.DersId,
            p.Tarih,
            p.Baslangic,
            p.SureDakika,
            d.Ad,
            d.SinavTuru,
            d.Alan,
            d.SoruSayisi
          FROM PlanBloklari p
          INNER JOIN Dersler d ON d.Id = p.DersId
          WHERE p.Tarih >= @baslangic
            AND p.Tarih < @bitis
          ORDER BY p.Tarih, p.Baslangic";

            var dt = Tablo(
                sql,
                "@baslangic", baslangic.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture),
                "@bitis", bitis.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture));

            var liste = new List<PlanBlogu>();

            foreach (DataRow r in dt.Rows)
            {
                DateTime gun;
                TimeSpan saat;

                if (!DateTime.TryParse(
                    Convert.ToString(r["Tarih"]),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out gun))
                    continue;

                if (!TimeSpan.TryParse(
                    Convert.ToString(r["Baslangic"]),
                    CultureInfo.InvariantCulture,
                    out saat))
                    continue;

                int sure;

                if (!int.TryParse(
                    Convert.ToString(r["SureDakika"]),
                    out sure))
                    continue;

                if (sure <= 0 || sure > 1440)
                    continue;

                liste.Add(new PlanBlogu
                {
                    Id = Convert.ToInt32(r["Id"]),
                    DersId = Convert.ToInt32(r["DersId"]),
                    Tarih = gun.Date,
                    Baslangic = saat,
                    SureDakika = sure,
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
