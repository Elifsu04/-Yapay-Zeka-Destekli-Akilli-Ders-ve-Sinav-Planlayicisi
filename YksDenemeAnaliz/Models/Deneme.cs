using System;
using System.Collections.Generic;
using System.Linq;

namespace YksDenemeAnaliz.Models
{
    // Soyut taban sınıf: ortak özellikler burada, farklı olan "Tur" alt sınıfta
    public abstract class Deneme
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; }
        public string Ad { get; set; }
        public List<DersSonucu> Sonuclar { get; private set; }

        protected Deneme()
        {
            Sonuclar = new List<DersSonucu>();
            Tarih = DateTime.Today;
        }

        public abstract string Tur { get; }

        public double ToplamNet
        {
            get { return Sonuclar.Sum(s => s.Net); }
        }

        // Çok biçimlilik: alt sınıflar bunu kendine göre değiştirebilir
        public virtual string Ozet()
        {
            return Tur + " - " + (string.IsNullOrWhiteSpace(Ad) ? "Adsız" : Ad) +
                   ": " + ToplamNet.ToString("0.00") + " net";
        }
    }

    public class TytDeneme : Deneme
    {
        public override string Tur { get { return "TYT"; } }
    }

    public class AytDeneme : Deneme
    {
        public string Alan { get; set; }   // Sayısal, Eşit Ağırlık, Sözel

        public override string Tur { get { return "AYT"; } }

        public override string Ozet()
        {
            return "AYT (" + Alan + ") - " + (string.IsNullOrWhiteSpace(Ad) ? "Adsız" : Ad) +
                   ": " + ToplamNet.ToString("0.00") + " net";
        }
    }
}