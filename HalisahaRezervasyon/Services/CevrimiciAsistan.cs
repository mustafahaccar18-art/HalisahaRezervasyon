using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace HalisahaRezervasyon.Services
{
    internal sealed class CevrimiciAsistan
    {
        private const string Talimat = "Halısaha rezervasyon uygulaması için Türkçe, kısa ve pratik yanıtlar ver. " +
            "Yerel veritabanına erişimin yok. Müsaitlik, fiyat ve işletme kuralları için yerel asistanı işaret et; slot ya da ödeme sonucu uydurma.";
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(35)
        };
        private readonly string ayarDosyasi;

        public CevrimiciAsistan(string ayarDosyasi) => this.ayarDosyasi = ayarDosyasi;

        public List<string> YapilandirilanSaglayicilar()
        {
            var sonuc = new List<string>();
            try
            {
                var ayarlar = AyarlariOku();
                foreach (var saglayici in new[] { "OpenAI", "Gemini" })
                {
                    var onEk = saglayici.ToUpperInvariant();
                    if (ayarlar.TryGetValue(onEk + "_API_KEY", out var anahtar) && !string.IsNullOrWhiteSpace(anahtar)
                        && ayarlar.TryGetValue(onEk + "_MODEL", out var model) && !string.IsNullOrWhiteSpace(model))
                        sonuc.Add(saglayici);
                }
            }
            catch (Exception hata) when (hata is IOException || hata is UnauthorizedAccessException || hata is InvalidOperationException)
            {
                // Yerel asistan erişilebilir kalır.
            }
            return sonuc;
        }

        public async Task<string> SorAsync(string saglayici, string soru, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(soru))
                throw new ArgumentException("Önce bir soru yazın.");

            var openAi = string.Equals(saglayici, "OpenAI", StringComparison.Ordinal);
            var onEk = openAi ? "OPENAI" : "GEMINI";
            var ayarlar = AyarlariOku();
            if (!ayarlar.TryGetValue(onEk + "_API_KEY", out var anahtar) || string.IsNullOrWhiteSpace(anahtar))
                throw new InvalidOperationException("Yerel ayar dosyasında " + onEk + "_API_KEY değerini doldurun.");
            if (!ayarlar.TryGetValue(onEk + "_MODEL", out var model) || !Regex.IsMatch(model, @"\A[A-Za-z0-9][A-Za-z0-9._:-]{0,127}\z"))
                throw new InvalidOperationException("Yerel ayar dosyasında geçerli bir " + onEk + "_MODEL değeri girin.");

            var adres = openAi ? "https://api.openai.com/v1/responses" :
                "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";
            object govde = openAi
                ? (object)new { model, instructions = Talimat, input = soru, store = false, max_output_tokens = 800 }
                : new
                {
                    system_instruction = new { parts = new[] { new { text = Talimat } } },
                    contents = new[] { new { parts = new[] { new { text = soru } } } },
                    generationConfig = new { maxOutputTokens = 800 }
                };

            var serializer = new JavaScriptSerializer();
            using (var istek = new HttpRequestMessage(HttpMethod.Post, adres))
            {
                istek.Content = new StringContent(serializer.Serialize(govde), Encoding.UTF8, "application/json");
                if (openAi)
                    istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
                else
                    istek.Headers.Add("x-goog-api-key", anahtar);

                using (var yanit = await Client.SendAsync(istek, cancellationToken).ConfigureAwait(false))
                {
                    if (!yanit.IsSuccessStatusCode)
                        throw new InvalidOperationException($"{saglayici} isteği başarısız oldu (HTTP {(int)yanit.StatusCode}). Anahtar, model ve kota ayarlarını kontrol edin.");

                    var metin = await yanit.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var nesne = serializer.DeserializeObject(metin);
                    var parcalar = openAi
                        ? Dizi(nesne, "output").SelectMany(o => Dizi(o, "content"))
                            .Where(o => (string)Alan(o, "type") == "output_text")
                        : Dizi(nesne, "candidates").Take(1).SelectMany(o => Dizi(Alan(o, "content"), "parts"))
                            .Where(o => !Equals(Alan(o, "thought"), true));

                    var cevap = string.Join(Environment.NewLine, parcalar.Select(o => Alan(o, "text") as string)
                        .Where(o => !string.IsNullOrWhiteSpace(o)));
                    if (string.IsNullOrWhiteSpace(cevap))
                        throw new InvalidOperationException(saglayici + " görüntülenebilir bir metin yanıtı döndürmedi.");

                    return cevap;
                }
            }
        }

        private Dictionary<string, string> AyarlariOku()
        {
            if (!File.Exists(ayarDosyasi))
                throw new InvalidOperationException("Çevrimiçi asistan için yerel ayar dosyasını oluşturun.\n" + ayarDosyasi);

            var ayarlar = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var satir in File.ReadLines(ayarDosyasi))
            {
                var metin = satir.Trim();
                var ayrac = metin.IndexOf('=');
                if (metin.StartsWith("#", StringComparison.Ordinal) || ayrac < 1)
                    continue;

                ayarlar[metin.Substring(0, ayrac).Trim()] = metin.Substring(ayrac + 1).Trim();
            }
            return ayarlar;
        }

        private static object Alan(object nesne, string ad)
            => nesne is Dictionary<string, object> alanlar && alanlar.TryGetValue(ad, out var deger) ? deger : null;

        private static IEnumerable<object> Dizi(object nesne, string ad)
            => Alan(nesne, ad) as object[] ?? Array.Empty<object>();
    }
}
