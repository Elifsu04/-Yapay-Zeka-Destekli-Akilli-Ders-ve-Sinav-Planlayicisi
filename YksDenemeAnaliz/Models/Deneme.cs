
using System;
using System.Collections.Generic;
using System.Linq;

namespace YksDenemeAnaliz.Models
{
    public abstract class Deneme
    {
        private DateTime _tarih;
        private string _ad;

        public int Id { get; set; }

        public DateTime Tarih
        {
            get { return _tarih; }
            set
            {
                if (value == DateTime.MinValue)
                    throw new ArgumentException("Deneme tarihi geçersiz.");

                _tarih = value.Date;
            }
        }

        public string Ad
        {
            get { return _ad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    _ad = "";
                else
                {
                    string temizAd = value.Trim();

                    if (temizAd.Length > 100)
                        throw new ArgumentException(
                            "Deneme adı en fazla 100 karakter olabilir.");

                    _ad = temizAd;
                }
            }
        }

        public List<DersSonucu> Sonuclar { get; private set; }

        protected Deneme()
        {
            Sonuclar = new List<DersSonucu>();
            Tarih = DateTime.Today;
            Ad = "";
        }

        public abstract string Tur { get; }

        public double ToplamNet
        {
            get
            {
                return Sonuclar
                    .Where(s => s != null)
                    .Sum(s => s.Net);
            }
        }

        public virtual string Ozet()
        {
            return Tur + " - " +
                   (string.IsNullOrWhiteSpace(Ad) ? "Adsız" : Ad) +
                   ": " + ToplamNet.ToString("0.00") + " net";
        }
    }

    public class TytDeneme : Deneme
    {
        public override string Tur
        {
            get { return "TYT"; }
        }
    }

    public class AytDeneme : Deneme
    {
        public string Alan { get; set; }

        public override string Tur
        {
            get { return "AYT"; }
        }

        public override string Ozet()
        {
            string alanAdi = string.IsNullOrWhiteSpace(Alan)
                ? "Alan belirtilmedi"
                : Alan;

            return "AYT (" + alanAdi + ") - " +
                   (string.IsNullOrWhiteSpace(Ad) ? "Adsız" : Ad) +
                   ": " + ToplamNet.ToString("0.00") + " net";
        }
    }
}
