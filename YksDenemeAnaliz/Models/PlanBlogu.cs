using System;

namespace YksDenemeAnaliz.Models
{
    public class PlanBlogu
    {
        public int Id { get; set; }
        public int DersId { get; set; }
        public Ders Ders { get; set; }   // Listele() tarafından doldurulur
        public DateTime Tarih { get; set; }
        public TimeSpan Baslangic { get; set; }
        public int SureDakika { get; set; }
    }
} 