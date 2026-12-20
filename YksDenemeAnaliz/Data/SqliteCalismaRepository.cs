
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteCalismaRepository :
        SqliteRepositoryBase, ICalismaRepository
    {
        public SqliteCalismaRepository(string baglantiMetni)
            : base(baglantiMetni)
        {
        }

        // TARİH OKUMA
        private static DateTime TarihOku(object deger)
        {
            DateTime tarih;

            if (deger == null ||
                deger == DBNull.Value ||
                !DateTime.TryParse(
                    Convert.ToString(deger),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out tarih))
            {
                throw new FormatException(
                    "Veritabanında geçersiz tarih bulundu.");
            }

            return tarih.Date;
        }

        // DERS NESNESİ OLUŞTURMA
        private static Ders DersOlustur(
            DataRow r, string idSutunu)
        {
            return new Ders
            {
                Id = Convert.ToInt32(r[idSutunu]),
                Ad = Convert.ToString(r["Ad"]),
                SinavTuru = Convert.ToString(r["SinavTuru"]),
                Alan = Convert.ToString(r["Alan"]),
                SoruSayisi = Convert.ToInt32(r["SoruSayisi"])
            };
        }

        // DERSLERİ GETİR
        public List<Ders> DersleriGetir(string alan)
        {
            if (string.IsNullOrWhiteSpace(alan))
                throw new ArgumentException(
                    "Çalışma alanı belirtilmelidir.");

            var dt = Tablo(
                @"SELECT Id, Ad, SinavTuru, Alan, SoruSayisi
                  FROM Dersler
                  WHERE SinavTuru = 'TYT'
                     OR (SinavTuru = 'AYT' AND Alan = @a)
                  ORDER BY SinavTuru, Id",
                "@a", alan);

            var liste = new List<Ders>();

            foreach (DataRow r in dt.Rows)
            {
                liste.Add(DersOlustur(r, "Id"));
            }

            return liste;
        }

        // ÇALIŞMA KAYDI EKLE
        public void CalismaEkle(CalismaKaydi kayit)
        {
            if (kayit == null)
                throw new ArgumentNullException("kayit");

            if (kayit.Ders == null)
                throw new ArgumentException(
                    "Çalışma için ders seçilmelidir.");

            if (kayit.Ders.Id <= 0)
                throw new ArgumentException(
                    "Geçersiz ders seçildi.");

            if (kayit.SureDakika < 1 ||
                kayit.SureDakika > 720)
                throw new ArgumentException(
                    "Çalışma süresi 1 ile 720 dakika arasında olmalıdır.");

            if (kayit.Tarih.Date > DateTime.Today)
                throw new ArgumentException(
                    "Gelecek tarihli çalışma kaydı oluşturulamaz.");

            Calistir(
                @"INSERT INTO CalismaKayitlari
                  (DersId, Tarih, SureDakika)
                  VALUES (@d, @t, @s)",
                "@d", kayit.Ders.Id,
                "@t", kayit.Tarih.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                "@s", kayit.SureDakika);
        }

        // ÇALIŞMALARI LİSTELE
        public List<CalismaKaydi> CalismalariListele()
        {
            var dt = Tablo(
                @"SELECT
                    c.Id,
                    c.Tarih,
                    c.SureDakika,
                    d.Id AS DersId,
                    d.Ad,
                    d.SinavTuru,
                    d.Alan,
                    d.SoruSayisi
                  FROM CalismaKayitlari c
                  INNER JOIN Dersler d
                    ON d.Id = c.DersId
                  ORDER BY c.Tarih DESC, c.Id DESC");

            var liste = new List<CalismaKaydi>();

            foreach (DataRow r in dt.Rows)
            {
                int sure = Convert.ToInt32(r["SureDakika"]);

                if (sure < 1 || sure > 720)
                    continue;

                liste.Add(new CalismaKaydi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Tarih = TarihOku(r["Tarih"]),
                    SureDakika = sure,
                    Ders = DersOlustur(r, "DersId")
                });
            }

            return liste;
        }

        // SEÇİLİ TARİH ARALIĞINDAKİ ÇALIŞMALARI LİSTELE
        public List<CalismaKaydi> CalismalariListele(
            DateTime baslangic, DateTime bitis)
        {
            if (bitis <= baslangic)
                throw new ArgumentException("Tarih aralığı geçersiz.");

            var dt = Tablo(
                @"SELECT
            c.Id,
            c.Tarih,
            c.SureDakika,
            d.Id AS DersId,
            d.Ad,
            d.SinavTuru,
            d.Alan,
            d.SoruSayisi
          FROM CalismaKayitlari c
          INNER JOIN Dersler d ON d.Id = c.DersId
          WHERE c.Tarih >= @baslangic
            AND c.Tarih < @bitis
          ORDER BY c.Tarih DESC, c.Id DESC",
                "@baslangic", baslangic.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture),
                "@bitis", bitis.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture));

            var liste = new List<CalismaKaydi>();

            foreach (DataRow r in dt.Rows)
            {
                int sure = Convert.ToInt32(r["SureDakika"]);

                if (sure < 1 || sure > 720)
                    continue;

                liste.Add(new CalismaKaydi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Tarih = TarihOku(r["Tarih"]),
                    SureDakika = sure,
                    Ders = DersOlustur(r, "DersId")
                });
            }

            return liste;
        }

        // ÇALIŞMA KAYDI SİL
        public void CalismaSil(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "Geçersiz çalışma kaydı.");

            Calistir(
                "DELETE FROM CalismaKayitlari WHERE Id=@id",
                "@id", id);
        }

        // HAFTALIK TOPLAM ÇALIŞMA SÜRESİ
        public int HaftalikToplamDakika(DateTime pazartesi)
        {
            DateTime baslangic = pazartesi.Date;
            DateTime bitis = baslangic.AddDays(7);

            object sonuc = Skaler(
                @"SELECT IFNULL(SUM(SureDakika), 0)
                  FROM CalismaKayitlari
                  WHERE Tarih >= @baslangic
                    AND Tarih < @bitis",
                "@baslangic",
                baslangic.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                "@bitis",
                bitis.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture));

            return Convert.ToInt32(sonuc);
        }

        // GÖREV EKLE
        public void GorevEkle(Gorev gorev)
        {
            if (gorev == null)
                throw new ArgumentNullException("gorev");

            if (gorev.Ders == null)
                throw new ArgumentException(
                    "Görev için ders seçilmelidir.");

            if (gorev.Ders.Id <= 0)
                throw new ArgumentException(
                    "Geçersiz ders seçildi.");

            if (string.IsNullOrWhiteSpace(gorev.Baslik))
                throw new ArgumentException(
                    "Görev başlığı boş olamaz.");

            Calistir(
                @"INSERT INTO Gorevler
                  (DersId, Baslik, SonTarih, Tamamlandi)
                  VALUES (@d, @b, @t, @x)",
                "@d", gorev.Ders.Id,
                "@b", gorev.Baslik.Trim(),
                "@t", gorev.SonTarih.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                "@x", gorev.Tamamlandi ? 1 : 0);
        }

        // GÖREVLERİ LİSTELE
        public List<Gorev> GorevleriListele()
        {
            var dt = Tablo(
                @"SELECT
                    g.Id,
                    g.Baslik,
                    g.SonTarih,
                    g.Tamamlandi,
                    d.Id AS DersId,
                    d.Ad,
                    d.SinavTuru,
                    d.Alan,
                    d.SoruSayisi
                  FROM Gorevler g
                  INNER JOIN Dersler d
                    ON d.Id = g.DersId
                  ORDER BY g.Tamamlandi, g.SonTarih");

            var liste = new List<Gorev>();

            foreach (DataRow r in dt.Rows)
            {
                liste.Add(new Gorev
                {
                    Id = Convert.ToInt32(r["Id"]),

                    Baslik = Convert.ToString(
                        r["Baslik"]),

                    SonTarih = TarihOku(
                        r["SonTarih"]),

                    Tamamlandi =
                        Convert.ToInt32(
                            r["Tamamlandi"]) == 1,

                    Ders = DersOlustur(r, "DersId")
                });
            }

            return liste;
        }

        // SEÇİLİ TARİH ARALIĞINDAKİ GÖREVLERİ LİSTELE
        public List<Gorev> GorevleriListele(
            DateTime baslangic, DateTime bitis)
        {
            if (bitis <= baslangic)
                throw new ArgumentException("Tarih aralığı geçersiz.");

            var dt = Tablo(
                @"SELECT
            g.Id,
            g.Baslik,
            g.SonTarih,
            g.Tamamlandi,
            d.Id AS DersId,
            d.Ad,
            d.SinavTuru,
            d.Alan,
            d.SoruSayisi
          FROM Gorevler g
          INNER JOIN Dersler d ON d.Id = g.DersId
          WHERE
              (g.SonTarih >= @baslangic
               AND g.SonTarih < @bitis)
              OR
              (g.SonTarih < @baslangic
               AND g.Tamamlandi = 0)
          ORDER BY g.Tamamlandi, g.SonTarih",
                "@baslangic", baslangic.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture),
                "@bitis", bitis.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture));

            var liste = new List<Gorev>();

            foreach (DataRow r in dt.Rows)
            {
                liste.Add(new Gorev
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Baslik = Convert.ToString(r["Baslik"]),
                    SonTarih = TarihOku(r["SonTarih"]),
                    Tamamlandi = Convert.ToInt32(r["Tamamlandi"]) == 1,
                    Ders = DersOlustur(r, "DersId")
                });
            }

            return liste;
        }

        // GÖREV DURUMU GÜNCELLE
        public void GorevDurumuGuncelle(
            int id, bool tamamlandi)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "Geçersiz görev kimliği.");

            Calistir(
                @"UPDATE Gorevler
                  SET Tamamlandi = @t
                  WHERE Id = @id",
                "@t", tamamlandi ? 1 : 0,
                "@id", id);
        }

        // GÖREV SİL
        public void GorevSil(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "Geçersiz görev kimliği.");

            Calistir(
                "DELETE FROM Gorevler WHERE Id=@id",
                "@id", id);
        }

        // ÇALIŞMA SÜRESİ GÜNCELLE
        public void CalismaSureGuncelle(
            int id, int sureDakika)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "Geçersiz çalışma kaydı.");

            if (sureDakika < 1 ||
                sureDakika > 720)
                throw new ArgumentException(
                    "Süre 1 ile 720 dakika arasında olmalıdır.");

            Calistir(
                @"UPDATE CalismaKayitlari
                  SET SureDakika = @s
                  WHERE Id = @id",
                "@s", sureDakika,
                "@id", id);
        }

        // GÖREV BAŞLIĞI GÜNCELLE
        public void GorevBaslikGuncelle(
            int id, string baslik)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "Geçersiz görev kimliği.");

            if (string.IsNullOrWhiteSpace(baslik))
                throw new ArgumentException(
                    "Görev başlığı boş olamaz.");

            var kontrol = new Gorev
            {
                Baslik = baslik.Trim()
            };

            Calistir(
                @"UPDATE Gorevler
                  SET Baslik = @b
                  WHERE Id = @id",
                "@b", kontrol.Baslik,
                "@id", id);
        }
    }
}
