using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.Data
{
    public interface IAyarRepository
    {
        Ayar Oku();
        void Kaydet(Ayar ayar);
    }
}