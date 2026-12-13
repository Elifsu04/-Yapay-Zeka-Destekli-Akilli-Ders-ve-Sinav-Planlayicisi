using System.Collections.Generic;
using YksDenemeAnaliz.Models;

namespace YksDenemeAnaliz.AI
{
    public interface IOneriMotoru
    {
        string Ad { get; }

        // denemeler: aynı sınav türünden, eskiden yeniye sıralı
        string Yorumla(List<Deneme> denemeler, double hedefNet);
    }
}