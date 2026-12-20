
using System;

namespace YksDenemeAnaliz.Models
{
    public class CalismaKaydi
    {
        private int _sureDakika;
        private Ders _ders;
        private DateTime _tarih;

        public int Id { get; set; }

        public Ders Ders
        {
            get { return _ders; }
            set
            {
                if (value == null)
                    throw new ArgumentException("Ders seçilmelidir.");

                _ders = value;
            }
        }

        public DateTime Tarih
        {
            get { return _tarih; }
            set
            {
                if (value == DateTime.MinValue)
                    throw new ArgumentException("Çalışma tarihi geçersiz.");

                _tarih = value.Date;
            }
        }

        public int SureDakika
        {
            get { return _sureDakika; }
            set
            {
                if (value < 1 || value > 720)
                    throw new ArgumentException(
                        "Süre 1 ile 720 dakika arasında olmalı.");

                _sureDakika = value;
            }
        }
    }
}
