using System;

namespace YksDenemeAnaliz.Models
{
    // Bir denemedeki tek bir dersin sonucu. Kuralları kendi içinde korur (kapsülleme).
    public class DersSonucu
    {
        private int _dogru;
        private int _yanlis;

        public Ders Ders { get; private set; }

        public DersSonucu(Ders ders)
        {
            if (ders == null) throw new ArgumentNullException("ders");
            Ders = ders;
        }

        public int Dogru
        {
            get { return _dogru; }
            set
            {
                Dogrula(value, _yanlis);
                _dogru = value;
            }
        }

        public int Yanlis
        {
            get { return _yanlis; }
            set
            {
                Dogrula(_dogru, value);
                _yanlis = value;
            }
        }

        // Hesaplanan değerler: dışarıdan atanamaz, hep tutarlı kalır
        public int Bos { get { return Ders.SoruSayisi - _dogru - _yanlis; } }

        // YKS kuralı: 4 yanlış 1 doğruyu götürür
        public double Net { get { return _dogru - _yanlis / 4.0; } }

        private void Dogrula(int dogru, int yanlis)
        {
            if (dogru < 0 || yanlis < 0)
                throw new ArgumentException("Doğru ve yanlış sayısı negatif olamaz.");
            if (dogru + yanlis > Ders.SoruSayisi)
                throw new ArgumentException(
                    "Doğru + Yanlış, soru sayısını geçemez (" + Ders.SoruSayisi + ").");
        }
    }
}