using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Interfaces;

namespace HalisahaRezervasyon.Services
{
    internal sealed class YerelAsistan
    {
        private readonly IRepository<Saha> sahalar;
        private readonly RezervasyonService rezervasyonlar;
        private readonly Kullanici kullanici;
        private DateTime? sonTarih;
        private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly Regex TarihDeseni = new Regex(@"(?<!\d)\d{1,2}[./-]\d{1,2}[./-]\d{4}(?!\d)");
        private static readonly Regex SaatDeseni = new Regex(@"(?<!\d)([01]?\d|2[0-3])[:.]([0-5]\d)(?!\d)|\bsaat\s+([01]?\d|2[0-3])\b");
        private static readonly Regex SureDeseni = new Regex(@"\b(\d{1,3})\s*(dakika|dk|saat)\b");

        public YerelAsistan(IRepository<Saha> sahalar, RezervasyonService rezervasyonlar, Kullanici kullanici)
        {
            this.sahalar = sahalar;
            this.rezervasyonlar = rezervasyonlar;
            this.kullanici = kullanici;
        }

        public void TarihBaglaminiTemizle() => sonTarih = null;

        public string Yanitla(string soru, DateTime varsayilanTarih)
        {
            if (string.IsNullOrWhiteSpace(soru))
                throw new ArgumentException("Önce bir soru yazın.");

            var metin = Sadelestir(soru);
            if (Var(metin, "askida", "askiya", "askidaki", "bekleyen mac"))
                return RezervasyonOzeti(true);
            if (Var(metin, "mac suresi", "kac dakika", "kac saatlik", "yarim saat", "bucuk"))
                return RezervasyonService.SaatKurali;
            var ikiSaat = RezervasyonService.DegisiklikSiniriSaat;
            if (Var(metin, "iptal", "ertele", "kaydir", "tasi", "degistir", "baska saate"))
                return $"Maçtan en az {ikiSaat} saat önce Rezervasyonlarım ekranından İptal et veya Başka saate taşı seçeneğini kullanabilirsiniz. Taşırken müsait tarih ve saati seçin. Saha, süre, ekipman ve kayıtlı tutar aynı kalır.";
            if (Var(metin, "odeme", "kart", "tahsilat", "iade"))
                return "Rezervasyon ekranında müsait bir saati seçip Ödemeye geç düğmesini kullanın. Bu sürümde hazır test kartı ile rezervasyon denenebilir, gerçek tahsilat yapılmaz.";
            if (Var(metin, "uyelik", "abone", "indirim"))
                return "Aboneliğim menüsünden aylık, 3 aylık veya yıllık paket seçin. Test ödemesini onaylayınca saha ve ekipman toplamına %15 indirim uygulanır. Bitiş tarihini aynı menüde görebilirsiniz. Otomatik yenileme yoktur.";
            if (Var(metin, "krampon", "eldiven", "ekipman"))
                return $"Krampon {Ucretlendirme.KramponUcreti:C0}, eldiven {Ucretlendirme.EldivenUcreti:C0} / adet. Rezervasyon özetinde her biri için 0–{Rezervasyon.AzamiEkipmanAdedi} adet seçilebilir.";
            if (Var(metin, "rezervasyonlarim", "kayitlarim", "maclarim"))
                return RezervasyonOzeti();
            if (Var(metin, "unuttum", "gecici sifre", "gecici parola"))
                return kullanici.AdminMi ? "Müşteri Yönetimi bölümünde hesabı seçin. Kimliği doğruladıktan sonra Geçici şifre ver düğmesini kullanın." :
                    "Giriş ekranından Admin ile iletişim seçeneğini açın. Şifremi unuttum mesajını gönderin. Yönetici kayıtlı telefonunuzdan size ulaşabilir. Kimlik doğrulamasından sonra geçici şifrenizi alıp 30 dakika içinde değiştirin.";
            if (Var(metin, "parola", "sifre"))
                return "Üst çubuktan Parolayı değiştir düğmesini seçin. Mevcut parolanızı ve yeni parolanızı iki kez girin.";
            if (Var(metin, "hesap ac", "kayit ol", "parola", "giris"))
                return "Giriş ekranında Hesap oluştur'u seçin. Adınızı ve soyadınızı tek alana girin. En az 8 karakterli bir parola oluşturun. Kayıt için geçerli bir telefon numarası zorunludur.";
            if (Var(metin, "nasil rezervasyon", "rezervasyon nasil", "rezervasyon yap", "mac ayir"))
                return "Saha rezervasyonu ekranında saha ve tarihi seçin. Maçlar tam saatte başlar ve 1 saat sürer. Yeşil bir başlangıç saatine tıklayın, varsa ekipman adetlerini girin ve Ödemeye geç düğmesiyle rezervasyonu tamamlayın.";

            if (Var(metin, "bakimda", "aktif", "hizmet disi", "saha durumu", "devre disi"))
                return string.Join(Environment.NewLine, SahaSec(metin).Select(s => s.SecimAdi));
            var tarihEslesmesi = TarihDeseni.Match(metin);
            var saatEslesmesi = SaatDeseni.Match(TarihDeseni.Replace(metin, string.Empty));
            if (Var(metin, "fiyat", "ucret", "kac tl", "kac para", "ne kadar", "tarife", "aydinlatma"))
                return FiyatBilgisi(metin);
            if (saatEslesmesi.Success || tarihEslesmesi.Success || Var(metin, "musait", "bos", "dolu", "oner", "hangi saha", "saatler"))
            {
                var tarih = TarihCikar(metin, tarihEslesmesi, varsayilanTarih);
                sonTarih = tarih;
                return MusaitlikYanitla(metin, tarih, saatEslesmesi);
            }

            if (Var(metin, "merhaba", "selam", "yardim"))
                return "Merhaba. Müsait saatleri, saha ücretlerini, ekipmanı ve rezervasyon kurallarını sorabilirsiniz. Örneğin “Yarın 19:00 müsait mi?”";
            return "Bu soruyu yerel bilgilerle yanıtlayamadım. Saha adı, tarih ve saat vererek müsaitlik sorabilir veya fiyat, ekipman, iptal ve saat değişikliği hakkında soru yazabilirsiniz.";
        }

        private string RezervasyonOzeti(bool sadeceAskida = false)
        {
            var simdi = DateTime.Now;
            var kayitlar = kullanici.AdminMi ? rezervasyonlar.Listele() : rezervasyonlar.Rezervasyonlarim();
            var askida = kayitlar.Where(r => r.Askida).OrderBy(r => r.Tarih.Add(r.Baslangic)).ToList();
            var adlar = sahalar.Listele().ToDictionary(s => s.Id, s => s.Ad);
            string Mac(Rezervasyon r) =>
                $"#{r.Id} · {adlar[r.SahaId]} · {r.Tarih:dd.MM.yyyy} · {Saat(r.Baslangic)}–{Saat(r.Bitis)}";
            var satirlar = new List<string>();
            if (askida.Count > 0)
            {
                satirlar.Add($"Askıda olan maç sayısı: {askida.Count}");
                satirlar.AddRange(askida.Select(Mac));
                satirlar.Add(kullanici.AdminMi
                    ? "Rezervasyonlar bölümünde Askıdakiler listesinden taşıma veya iptal işlemi yapabilirsiniz."
                    : "Bu maçlar için tesisin kararı bekleniyor. Bildirimlerinizi kontrol edin.");
            }
            else if (sadeceAskida) return "Askıda maç bulunmuyor.";

            if (!sadeceAskida)
            {
                var yaklasan = kayitlar.Where(r => !r.Askida && r.Tarih.Add(r.Baslangic) > simdi)
                    .OrderBy(r => r.Tarih.Add(r.Baslangic)).ToList();
                if (yaklasan.Count > 0)
                {
                    satirlar.Add($"Yaklaşan maç sayısı: {yaklasan.Count}");
                    satirlar.Add("En yakın maç " + Mac(yaklasan[0]));
                }
                else if (askida.Count == 0) return "Yaklaşan veya askıda maç bulunmuyor.";
            }
            return string.Join(Environment.NewLine, satirlar);
        }

        private string FiyatBilgisi(string metin)
        {
            var liste = SahaSec(metin);
            if (liste.Count == 0)
                return "Şu anda fiyatı gösterilecek bir saha kaydı yok.";
            var fiyatlar = liste.Take(6).Select(s => $"{s.SecimAdi}: {s.SaatlikUcret:C2} / saat");
            return string.Join(Environment.NewLine, fiyatlar) +
                $"\nKapalı sahalarda 18:00 sonrası aydınlatma {KapaliSaha.SaatlikAydinlatma:C0} / saat eklenir. Rezervasyon özeti ekipman ve varsa abone indirimini de hesaplar.";
        }

        private string MusaitlikYanitla(string metin, DateTime tarih, Match saatEslesmesi)
        {
            var simdi = DateTime.Now;
            if (tarih < simdi.Date)
                return "Bu tarih geçmiş. Bugün veya ileri bir tarih için müsaitlik sorgulayabilirsiniz.";

            TimeSpan? istenenSaat = null;
            if (saatEslesmesi.Success)
            {
                var saat = saatEslesmesi.Groups[1].Success ? int.Parse(saatEslesmesi.Groups[1].Value)
                    : int.Parse(saatEslesmesi.Groups[3].Value);
                var dakika = saatEslesmesi.Groups[2].Success ? int.Parse(saatEslesmesi.Groups[2].Value) : 0;
                if (dakika != 0) return RezervasyonService.SaatKurali;
                istenenSaat = TimeSpan.FromMinutes(saat * 60 + dakika);
                if (tarih.Add(istenenSaat.Value) <= simdi)
                    return "Bu saat geçmiş. Daha ileri bir saat seçebilirsiniz.";
            }

            var sureEslesmesi = SureDeseni.Matches(metin).Cast<Match>().LastOrDefault(m =>
                m.Groups[2].Value != "saat" || !metin.Substring(m.Index + m.Length).TrimStart().StartsWith("once", StringComparison.Ordinal));
            var sureDakika = sureEslesmesi == null ? 60 : int.Parse(sureEslesmesi.Groups[1].Value) *
                (sureEslesmesi.Groups[2].Value == "saat" ? 60 : 1);
            if (sureDakika != 60 || Var(metin, "bucuk", "yarim saat"))
                return RezervasyonService.SaatKurali;

            var sure = RezervasyonService.MacSuresi;
            var liste = SahaSec(metin);
            if (liste.Count == 0)
                return "Şu anda sorgulanabilecek saha kaydı yok.";
            var satirlar = new List<string>();
            foreach (var saha in liste.Take(6))
            {
                if (!saha.Aktif)
                {
                    satirlar.Add(saha.SecimAdi + " · Rezervasyon yapılamaz.");
                    continue;
                }
                var saatler = rezervasyonlar.MusaitSaatler(saha.Id, tarih, sure);
                if (istenenSaat.HasValue)
                {
                    var sonuc = saatler.TryGetValue(istenenSaat.Value, out var musait)
                        ? musait ? "Müsait" : "Dolu"
                        : "Süre gün sonunu aşıyor";
                    satirlar.Add($"{saha.Ad}: {sonuc}");
                }
                else
                {
                    var gecerli = saatler.Where(s => s.Value && tarih.Add(s.Key) > simdi).OrderBy(s => s.Key)
                        .Take(4).Select(s => Saat(s.Key)).ToArray();
                    satirlar.Add($"{saha.Ad}: {(gecerli.Length > 0 ? string.Join(", ", gecerli) : "Müsait saat yok")}");
                }
            }
            var baslik = istenenSaat.HasValue ? $"{tarih:dd.MM.yyyy} · {Saat(istenenSaat.Value)} · {sureDakika} dk"
                : $"{tarih:dd.MM.yyyy} · {sureDakika} dk için ilk müsait saatler";
            return baslik + "\n" + string.Join(Environment.NewLine, satirlar);
        }

        private DateTime TarihCikar(string metin, Match tarih, DateTime varsayilan)
        {
            if (tarih.Success)
            {
                var bicimler = new[] { "d.M.yyyy", "d/M/yyyy", "d-M-yyyy" };
                if (DateTime.TryParseExact(tarih.Value, bicimler, Turkce, DateTimeStyles.None, out var sonuc))
                    return sonuc.Date;
                throw new ArgumentException("Tarihi gün.ay.yıl biçiminde yazın. Örnek: 18.12.2026.");
            }
            if (Var(metin, "obur gun", "yarindan sonra")) return DateTime.Today.AddDays(2);
            if (Var(metin, "yarin")) return DateTime.Today.AddDays(1);
            if (Var(metin, "bugun", "bu aksam")) return DateTime.Today;
            return sonTarih ?? varsayilan.Date;
        }

        private List<Saha> SahaSec(string metin)
        {
            var liste = sahalar.Listele();
            var adla = liste.Where(s =>
            {
                var ad = Sadelestir(s.Ad);
                var cekirdek = ad.EndsWith(" sahasi", StringComparison.Ordinal) ? ad.Substring(0, ad.Length - " sahasi".Length) : ad;
                return metin.Contains(ad) || Regex.IsMatch(metin, @"\b" + Regex.Escape(cekirdek) + @"\b");
            }).ToList();
            if (adla.Count > 0) return adla;
            if (Var(metin, "kapali")) return liste.Where(s => s.Kapali).ToList();
            if (Var(metin, "acik saha")) return liste.Where(s => !s.Kapali).ToList();
            return liste;
        }

        private static bool Var(string metin, params string[] kelimeler) => kelimeler.Any(metin.Contains);
        private static string Saat(TimeSpan saat) => $"{(int)saat.TotalHours:D2}:{saat.Minutes:D2}";

        private static string Sadelestir(string metin)
        {
            var harfler = metin.ToLower(Turkce).Replace('ı', 'i').Normalize(NormalizationForm.FormD);
            return new string(harfler.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        }
    }
}
