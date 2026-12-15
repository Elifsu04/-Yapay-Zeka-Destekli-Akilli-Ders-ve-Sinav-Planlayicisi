using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public class SqliteCalismaRepository : SqliteRepositoryBase, ICalismaRepository
    {
        public SqliteCalismaRepository(string baglantiMetni) : base(baglantiMetni)
        {
        }

        private static DateTime TarihOku(object deger)
        {
            return DateTime.Parse(Convert.ToString(deger), CultureInfo.InvariantCulture);
        }

        private static Ders DersOlustur(DataRow r, string idSutunu)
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

        public List<Ders> DersleriGetir(string alan)
        {
            var dt = Tablo(
                "SELECT Id, Ad, SinavTuru, Alan, SoruSayisi FROM Dersler " +
                "WHERE SinavTuru='TYT' OR Alan=@a ORDER BY SinavTuru, Id", "@a", alan);

            var liste = new List<Ders>();
            foreach (DataRow r in dt.Rows) liste.Add(DersOlustur(r, "Id"));
            return liste;
        }

        public void CalismaEkle(CalismaKaydi kayit)
        {
            if (kayit == null) throw new ArgumentNullException("kayit");
            if (kayit.Ders == null) throw new ArgumentException("Ders seçilmedi.");

            Calistir("INSERT INTO CalismaKayitlari (DersId, Tarih, SureDakika) VALUES (@d,@t,@s)",
                "@d", kayit.Ders.Id,
                "@t", kayit.Tarih.ToString("yyyy-MM-dd"),
                "@s", kayit.SureDakika);
        }

        public List<CalismaKaydi> CalismalariListele()
        {
            var dt = Tablo(
                "SELECT c.Id, c.Tarih, c.SureDakika, d.Id AS DersId, d.Ad, d.SinavTuru, d.Alan, d.SoruSayisi " +
                "FROM CalismaKayitlari c JOIN Dersler d ON d.Id = c.DersId " +
                "ORDER BY c.Tarih DESC, c.Id DESC");

            var liste = new List<CalismaKaydi>();
            foreach (DataRow r in dt.Rows)
            {
                liste.Add(new CalismaKaydi
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Tarih = TarihOku(r["Tarih"]),
                    SureDakika = Convert.ToInt32(r["SureDakika"]),
                    Ders = DersOlustur(r, "DersId")
                });
            }
            return liste;
        }

        public void CalismaSil(int id)
        {
            Calistir("DELETE FROM CalismaKayitlari WHERE Id=@id", "@id", id);
        }

        public int HaftalikToplamDakika(DateTime pazartesi)
        {
            object sonuc = Skaler(
                "SELECT IFNULL(SUM(SureDakika),0) FROM CalismaKayitlari WHERE Tarih >= @p",
                "@p", pazartesi.ToString("yyyy-MM-dd"));
            return Convert.ToInt32(sonuc);
        }

        public void GorevEkle(Gorev gorev)
        {
            if (gorev == null) throw new ArgumentNullException("gorev");
            if (gorev.Ders == null) throw new ArgumentException("Ders seçilmedi.");

            Calistir("INSERT INTO Gorevler (DersId, Baslik, SonTarih, Tamamlandi) VALUES (@d,@b,@t,@x)",
                "@d", gorev.Ders.Id,
                "@b", gorev.Baslik,
                "@t", gorev.SonTarih.ToString("yyyy-MM-dd"),
                "@x", gorev.Tamamlandi ? 1 : 0);
        }

        public List<Gorev> GorevleriListele()
        {
            var dt = Tablo(
                "SELECT g.Id, g.Baslik, g.SonTarih, g.Tamamlandi, " +
                "d.Id AS DersId, d.Ad, d.SinavTuru, d.Alan, d.SoruSayisi " +
                "FROM Gorevler g JOIN Dersler d ON d.Id = g.DersId " +
                "ORDER BY g.Tamamlandi, g.SonTarih");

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

        public void GorevDurumuGuncelle(int id, bool tamamlandi)
        {
            Calistir("UPDATE Gorevler SET Tamamlandi=@t WHERE Id=@id",
                "@t", tamamlandi ? 1 : 0, "@id", id);
        }

        public void GorevSil(int id)
        {
            Calistir("DELETE FROM Gorevler WHERE Id=@id", "@id", id);
        }
        public void CalismaSureGuncelle(int id, int sureDakika)
        {
            if (sureDakika < 1 || sureDakika > 720)
                throw new ArgumentException("Süre 1 ile 720 dakika arasında olmalı.");
            Calistir("UPDATE CalismaKayitlari SET SureDakika=@s WHERE Id=@id", "@s", sureDakika, "@id", id);
        }

        public void GorevBaslikGuncelle(int id, string baslik)
        {
            var kontrol = new Gorev { Baslik = baslik };   // doğrulama modelin içinde
            Calistir("UPDATE Gorevler SET Baslik=@b WHERE Id=@id", "@b", kontrol.Baslik, "@id", id);
        }
    }
}