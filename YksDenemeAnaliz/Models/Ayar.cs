using System;
using System.Linq;

namespace YksDenemeAnaliz.Models
{
    public class Ayar
    {
        private static readonly string[] GecerliAlanlar = { "Sayısal", "Eşit Ağırlık", "Sözel" };

        private string _alan = "Sayısal";
        private double _hedefTyt = 100;
        private double _hedefAyt = 50;

        public DateTime SinavTarihi { get; set; }

        public Ayar()
        {
            SinavTarihi = new DateTime(2027, 6, 19);
        }

        public string Alan
        {
            get { return _alan; }
            set
            {
                if (!GecerliAlanlar.Contains(value))
                    throw new ArgumentException("Alan Sayısal, Eşit Ağırlık veya Sözel olmalı.");
                _alan = value;
            }
        }

        public double HedefTYT
        {
            get { return _hedefTyt; }
            set
            {
                if (value < 0 || value > 120)
                    throw new ArgumentException("TYT hedef neti 0 ile 120 arasında olmalı.");
                _hedefTyt = value;
            }
        }

        public double HedefAYT
        {
            get { return _hedefAyt; }
            set
            {
                if (value < 0 || value > 80)
                    throw new ArgumentException("AYT hedef neti 0 ile 80 arasında olmalı.");
                _hedefAyt = value;
            }
        }

        // Hesaplanan değer: saklanmaz
        public int KalanGun
        {
            get { return (int)Math.Ceiling((SinavTarihi.Date - DateTime.Today).TotalDays); }
        }
    }
}