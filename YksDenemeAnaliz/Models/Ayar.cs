
using System;
using System.Linq;

namespace YksDenemeAnaliz.Models
{
    public class Ayar
    {
        private static readonly string[] GecerliAlanlar =
        {
            "Sayısal",
            "Eşit Ağırlık",
            "Sözel"
        };

        private string _alan = "Sayısal";
        private double _hedefTyt = 100;
        private double _hedefAyt = 50;
        private int _gunlukHedefDakika = 420;

        private DateTime _sinavTarihi;

        public Ayar()
        {
            SinavTarihi = new DateTime(2027, 6, 19);
        }

        public DateTime SinavTarihi
        {
            get { return _sinavTarihi; }
            set
            {
                if (value == DateTime.MinValue)
                    throw new ArgumentException("Sınav tarihi geçersiz.");

                _sinavTarihi = value.Date;
            }
        }

        public string Alan
        {
            get { return _alan; }
            set
            {
                if (string.IsNullOrWhiteSpace(value) ||
                    !GecerliAlanlar.Contains(value.Trim()))
                {
                    throw new ArgumentException(
                        "Alan Sayısal, Eşit Ağırlık veya Sözel olmalı.");
                }

                _alan = value.Trim();
            }
        }

        public double HedefTYT
        {
            get { return _hedefTyt; }
            set
            {
                if (double.IsNaN(value) ||
                    double.IsInfinity(value) ||
                    value < 0 || value > 120)
                {
                    throw new ArgumentException(
                        "TYT hedef neti 0 ile 120 arasında olmalı.");
                }

                _hedefTyt = value;
            }
        }

        public double HedefAYT
        {
            get { return _hedefAyt; }
            set
            {
                if (double.IsNaN(value) ||
                    double.IsInfinity(value) ||
                    value < 0 || value > 80)
                {
                    throw new ArgumentException(
                        "AYT hedef neti 0 ile 80 arasında olmalı.");
                }

                _hedefAyt = value;
            }
        }

        public int GunlukHedefDakika
        {
            get { return _gunlukHedefDakika; }
            set
            {
                if (value < 30 || value > 1440)
                {
                    throw new ArgumentException(
                        "Günlük çalışma hedefi 0,5 ile 24 saat arasında olmalı.");
                }

                _gunlukHedefDakika = value;
            }
        }

        public int KalanGun
        {
            get
            {
                return (int)Math.Ceiling(
                    (SinavTarihi.Date - DateTime.Today).TotalDays);
            }
        }
    }
}
