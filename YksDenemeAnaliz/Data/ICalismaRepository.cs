using System;
using System.Collections.Generic;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public interface ICalismaRepository
    {
        List<Ders> DersleriGetir(string alan);     // TYT dersleri + verilen alanın AYT dersleri

        void CalismaEkle(CalismaKaydi kayit);
        List<CalismaKaydi> CalismalariListele();
        List<CalismaKaydi> CalismalariListele(
            DateTime baslangic, DateTime bitis);
        void CalismaSil(int id);
        int HaftalikToplamDakika(DateTime pazartesi);
        void GorevEkle(Gorev gorev);
        List<Gorev> GorevleriListele();
        List<Gorev> GorevleriListele(
            DateTime baslangic, DateTime bitis);
        void GorevDurumuGuncelle(int id, bool tamamlandi);
        void GorevSil(int id);
        void CalismaSureGuncelle(int id, int sureDakika);
        void GorevBaslikGuncelle(int id, string baslik);
    }
}