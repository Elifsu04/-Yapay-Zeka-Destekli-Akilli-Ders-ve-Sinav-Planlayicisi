namespace YksDenemeAnaliz.Models
{
    public class Ders
    {
        public int Id { get; set; }
        public string Ad { get; set; }
        public string SinavTuru { get; set; }   // TYT veya AYT
        public string Alan { get; set; }        // Ortak, Sayısal, Eşit Ağırlık, Sözel
        public int SoruSayisi { get; set; }

        public override string ToString()
        {
            return Ad + " (" + SinavTuru + ")";
        }
    }
}