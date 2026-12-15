using System;

namespace YksDenemeAnaliz.Models
{
    public class CalismaKaydi
    {
        private int _sureDakika;

        public int Id { get; set; }
        public Ders Ders { get; set; }
        public DateTime Tarih { get; set; }

        // Kapsülleme: geçersiz süre nesneye hiç giremez
        public int SureDakika
        {
            get { return _sureDakika; }
            set
            {
                if (value < 1 || value > 720)
                    throw new ArgumentException("Süre 1 ile 720 dakika arasında olmalı.");
                _sureDakika = value;
            }
        }
    }
}