
using System;
using System.Threading.Tasks;
using Google.GenAI;

namespace YksDenemeAnaliz.AI
{
    public class GeminiServisi
    {
        private readonly Client _client;

        public GeminiServisi()
        {
            _client = new Client();
        }

        public async Task<string> MesajGonderAsync(string mesaj)
        {
            if (string.IsNullOrWhiteSpace(mesaj))
                throw new ArgumentException(
                    "Mesaj boş olamaz.");

            var cevap = await _client.Models.GenerateContentAsync(
                model: "gemini-3.8-flash",
                contents: mesaj
            );

            if (cevap == null ||
                cevap.Candidates == null ||
                cevap.Candidates.Count == 0 ||
                cevap.Candidates[0].Content == null ||
                cevap.Candidates[0].Content.Parts == null)
            {
                return "Gemini yanıt oluşturamadı.";
            }

            string sonuc = "";

            foreach (var parca in cevap.Candidates[0].Content.Parts)
            {
                if (!string.IsNullOrEmpty(parca.Text))
                    sonuc += parca.Text;
            }

            return string.IsNullOrWhiteSpace(sonuc)
                ? "Gemini boş yanıt döndürdü."
                : sonuc;
        }
    }
}
