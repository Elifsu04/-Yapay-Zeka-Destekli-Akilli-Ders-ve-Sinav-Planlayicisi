using System;

namespace YksDenemeAnaliz.Models
{
    public class Ders
    {
        private string _ad = "";
        private string _sinavTuru = "TYT";
        private string _alan = "Ortak";
        private int _soruSayisi;

        public int Id { get; set; }

        public string Ad
        {
            get { return _ad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ders adı boş olamaz.");

                if (value.Trim().Length > 100)
                    throw new ArgumentException("Ders adı en fazla 100 karakter olabilir.");

                _ad = value.Trim();
            }
        }

        public string SinavTuru
        {
            get { return _sinavTuru; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Sınav türü belirtilmelidir.");

                string tur = value.Trim().ToUpperInvariant();

                if (tur != "TYT" && tur != "AYT")
                    throw new ArgumentException("Sınav türü TYT veya AYT olmalıdır.");

                _sinavTuru = tur;
            }
        }

        public string Alan
        {
            get { return _alan; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ders alanı belirtilmelidir.");

                string alan = value.Trim();

                if (alan != "Ortak" &&
                    alan != "Sayısal" &&
                    alan != "Eşit Ağırlık" &&
                    alan != "Sözel")
                {
                    throw new ArgumentException("Geçersiz ders alanı.");
                }

                _alan = alan;
            }
        }

        public int SoruSayisi
        {
            get { return _soruSayisi; }
            set
            {
                if (value < 1 || value > 120)
                    throw new ArgumentException(
                        "Soru sayısı 1 ile 120 arasında olmalıdır.");

                _soruSayisi = value;
            }
        }

        public override string ToString()
        {
            return (Ad ?? "Adsız") + " (" + (SinavTuru ?? "Belirsiz") + ")";
        }
    }
}
