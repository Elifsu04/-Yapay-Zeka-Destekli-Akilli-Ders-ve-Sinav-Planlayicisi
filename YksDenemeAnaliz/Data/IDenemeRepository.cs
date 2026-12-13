using System.Collections.Generic;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    // Veri erişiminin sözleşmesi: arayüz, verinin nereden geldiğini bilmez
    public interface IDenemeRepository
    {
        List<Ders> DersleriGetir(string sinavTuru, string alan);
        void Ekle(Deneme deneme);
        List<Deneme> Listele();
        void AdGuncelle(int denemeId, string yeniAd);
        void Sil(int denemeId);
    }
}