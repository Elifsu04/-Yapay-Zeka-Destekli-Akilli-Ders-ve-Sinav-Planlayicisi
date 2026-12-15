using System;

namespace YksDenemeAnaliz.Models
{
    public class Gorev
    {
        private string _baslik;

        public int Id { get; set; }
        public Ders Ders { get; set; }
        public DateTime SonTarih { get; set; }
        public bool Tamamlandi { get; set; }

        public string Baslik
        {
            get { return _baslik; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Görev başlığı boş olamaz.");
                if (value.Trim().Length > 200)
                    throw new ArgumentException("Görev başlığı 200 karakteri geçemez.");
                _baslik = value.Trim();
            }
        }

        // Süresi geçmiş ve tamamlanmamış mı?
        public bool Gecikmis
        {
            get { return !Tamamlandi && SonTarih.Date < DateTime.Today; }
        }
    }
}