using System;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;

namespace HalisahaRezervasyon.Services
{
    internal sealed class KimlikService
    {
        internal const string DemoAdminAdi = "admin";

        private readonly SqliteDatabase database;
        private readonly KullaniciRepository kullanicilar;

        private readonly Action<string,string> gonder;
        public KimlikService(SqliteDatabase database, Action<string,string> gonder = null)
        {
            this.database = database;
            this.gonder = gonder;
            kullanicilar = new KullaniciRepository(database);
        }

        internal sealed class TelefonGerekliException : ArgumentException
        {
            public TelefonGerekliException() : base("Ad soyad birden fazla hesapla eşleşiyor. Kayıtlı telefonunuz varsa girin ve şifrenizi kontrol edin.") { }
        }

        public Kullanici GirisYap(string adSoyad, string parola, KullaniciRolu rol, string telefon = "")
        {
            const string hata = "Ad soyad ve şifrenizi kontrol edin.";
            if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrEmpty(parola) || parola.Length > 128)
                throw new ArgumentException(hata);
            var kayit = kullanicilar.AdaGoreBul(adSoyad, rol, Musteri.TelefonDogrula(telefon), out var ayniIsim);
            if (!Parola.Dogrula(parola, kayit?.Tuz, kayit?.TurSayisi ?? Parola.TurSayisi, kayit?.Ozet))
            {
                if (ayniIsim && rol == KullaniciRolu.Musteri) throw new TelefonGerekliException();
                throw new ArgumentException(hata);
            }
            if (kayit.Kullanici.GeciciBitisUtc <= DateTime.UtcNow.Ticks)
                throw new ArgumentException("Geçici şifrenizin süresi doldu. Yeni bir şifre talep edin.");
            return kayit.Kullanici;
        }

        public void MusteriKaydet(string adSoyad, string telefon, string parola, string eposta = null)
        {
            if (eposta != null) eposta = AdresDogrula(eposta);
            adSoyad = KullaniciRepository.AdDuzenle(adSoyad);
            if (!adSoyad.Contains(" ") || adSoyad.Length > 120)
                throw new ArgumentException("Adınızı ve soyadınızı birlikte girin (en fazla 120 karakter).");
            if (string.IsNullOrWhiteSpace(parola) || parola.Length < 8 || parola.Length > 128)
                throw new ArgumentException("Parola 8–128 karakter olmalıdır.");
            if (telefon?.Trim().Length > 40)
                throw new ArgumentException("Telefon en fazla 40 karakter olmalıdır.");

            var musteri = new Musteri(adSoyad, Musteri.ZorunluTelefon(telefon));
            var tuz = Parola.TuzOlustur();
            var ozet = Parola.Ozetle(parola, tuz, Parola.TurSayisi);

            using (var connection = database.Baglan())
            using (var transaction = connection.BeginTransaction())
            {
                KullaniciRepository.HesapDogrula(connection, transaction, musteri);
                new MusteriRepository(database).Ekle(musteri, connection, transaction);
                // Eski şemanın benzersiz hesap kodu yalnızca içeride kullanılır.
                var kullanici = new Kullanici(Guid.NewGuid().ToString("N"), adSoyad, KullaniciRolu.Musteri, musteri.Id);
                kullanici.Eposta = eposta;
                KullaniciRepository.Ekle(kullanici, tuz, ozet, Parola.TurSayisi, connection, transaction);
                transaction.Commit();
            }
        }

        internal static string AdresDogrula(string adres)
        {
            adres = (adres ?? "").Trim().ToLowerInvariant();
            try
            {
                if (adres.Length > 3 && adres.Length <= 254 &&
                    System.Text.RegularExpressions.Regex.IsMatch(adres, @"\A[!-~]+@[a-z0-9.-]+\.[a-z]{2,}\z") &&
                    new System.Net.Mail.MailAddress(adres).Address == adres) return adres;
            }
            catch (FormatException) { }
            throw new ArgumentException("Geçerli bir e-posta adresi girin.");
        }

        public void AdresEkle(Kullanici hesap, string parola, string adres)
        {
            adres = AdresDogrula(adres);
            var kayit = kullanicilar.Bul(hesap.KullaniciAdi);
            if (kayit == null || kayit.Kullanici.Id != hesap.Id || hesap.AdminMi ||
                !Parola.Dogrula(parola, kayit.Tuz, kayit.TurSayisi, kayit.Ozet))
                throw new ArgumentException("Mevcut parola hatalı.");
            kullanicilar.EpostaEkle(kayit, adres);
            hesap.Eposta = adres;
        }

        public void SifreTalebi(string isim, string telefon)
        {
            isim = KullaniciRepository.AdDuzenle(isim);
            if (isim.Length == 0) throw new ArgumentException("Kayıtlı adınızı ve soyadınızı girin.");
            kullanicilar.SifreTalebi(isim, Musteri.TelefonDogrula(telefon));
        }

        public int TalepSayisi(Kullanici oturum) => BekleyenMusteriIdleri(oturum).Length;

        public int[] BekleyenMusteriIdleri(Kullanici oturum)
        {
            if (oturum?.AdminMi != true) throw new UnauthorizedAccessException("Yönetici oturumu gerekli.");
            return kullanicilar.BekleyenMusteriIdleri();
        }

        public void TalebiKapat(Kullanici oturum, int musteriId)
        {
            YoneticiIcinHesap(oturum, musteriId);
            kullanicilar.TalebiKapat(musteriId);
        }

        public void KodGonder(string eposta)
        {
            var adres = AdresDogrula(eposta);
            Action<string,string> ilet = gonder ?? EpostaGonderici.Oku().Gonder;
            var veri = new byte[4];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(veri);
            var kod = (BitConverter.ToUInt32(veri, 0) % 100000000).ToString("D8");
            var tuz = Parola.TuzOlustur();
            var depo = new ParolaKoduRepository(database);
            if (!depo.Kaydet(adres, tuz, Parola.Ozetle(kod, tuz, Parola.TurSayisi))) return;
            try { ilet(adres, kod); }
            catch (Exception)
            {
                depo.Iptal(tuz);
                throw new ArgumentException("E-posta gönderilemedi. Bağlantıyı ve SMTP ayarlarını kontrol edin.");
            }
        }

        public void ParolaSifirla(string eposta, string kod, string yeni)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(kod ?? "", @"\A[0-9]{8}\z"))
                throw new ArgumentException("E-postadaki 8 haneli kodu girin.");
            if (string.IsNullOrWhiteSpace(yeni) || yeni.Length < 8 || yeni.Length > 128)
                throw new ArgumentException("Parola 8–128 karakter olmalıdır.");
            new ParolaKoduRepository(database).Sifirla(AdresDogrula(eposta), kod, yeni);
        }

        private KullaniciRepository.GirisKaydi YoneticiIcinHesap(Kullanici oturum, int musteriId)
        {
            var admin = oturum?.AdminMi == true ? kullanicilar.Bul(oturum.KullaniciAdi)?.Kullanici : null;
            if (admin == null || !admin.AdminMi || admin.Id != oturum.Id)
                throw new UnauthorizedAccessException("Yönetici oturumu gerekli.");
            return kullanicilar.MusteriHesabi(musteriId)
                ?? throw new ArgumentException("Bu müşteri için giriş hesabı bulunmuyor.");
        }

        public string GeciciSifreVer(Kullanici oturum, int musteriId)
        {
            var hesap = YoneticiIcinHesap(oturum, musteriId);
            var veri = new byte[12];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(veri);
            var sifre = Convert.ToBase64String(veri).Replace('+', '-').Replace('/', '_');
            var tuz = Parola.TuzOlustur();
            var ozet = Parola.Ozetle(sifre, tuz, Parola.TurSayisi);
            kullanicilar.ParolayiGuncelle(hesap, tuz, ozet, Parola.TurSayisi, DateTime.UtcNow.AddMinutes(30).Ticks);
            return sifre;
        }

        public void ParolaDegistir(Kullanici oturum, string mevcut, string yeni)
        {
            if (oturum == null) throw new UnauthorizedAccessException("Oturum gerekli.");
            if (string.IsNullOrWhiteSpace(yeni) || yeni.Length < 8 || yeni.Length > 128 || mevcut == yeni)
                throw new ArgumentException("Mevcut paroladan farklı, 8–128 karakterli bir parola girin.");
            var kayit = kullanicilar.Bul(oturum.KullaniciAdi);
            if (kayit == null || kayit.Kullanici.Id != oturum.Id || kayit.Kullanici.Rol != oturum.Rol ||
                kayit.Kullanici.GeciciBitisUtc <= DateTime.UtcNow.Ticks ||
                !Parola.Dogrula(mevcut ?? "", kayit.Tuz, kayit.TurSayisi, kayit.Ozet))
                throw new ArgumentException("Mevcut parola hatalı.");
            var tuz = Parola.TuzOlustur();
            var ozet = Parola.Ozetle(yeni, tuz, Parola.TurSayisi);
            kullanicilar.ParolayiGuncelle(kayit, tuz, ozet, Parola.TurSayisi);
            oturum.GeciciBitisUtc = null;
        }

        public void IlkYoneticiyiOlustur(string parola)
        {
            if (string.IsNullOrWhiteSpace(parola) || parola.Length < 8 || parola.Length > 128)
                throw new ArgumentException("Parola 8–128 karakter olmalıdır.");
            var tuz = Parola.TuzOlustur();
            var ozet = Parola.Ozetle(parola, tuz, Parola.TurSayisi);
            using (var c = database.Baglan())
            using (var tx = c.BeginTransaction())
            {
                using (var cmd = new System.Data.SQLite.SQLiteCommand("SELECT 1 FROM Kullanicilar WHERE Rol=1 LIMIT 1", c, tx))
                    if (cmd.ExecuteScalar() != null) throw new ArgumentException("Yönetici zaten oluşturulmuş.");
                var admin = new Kullanici(DemoAdminAdi, "Yönetici", KullaniciRolu.Admin, null);
                KullaniciRepository.Ekle(admin, tuz, ozet, Parola.TurSayisi, c, tx);
                tx.Commit();
            }
        }

        public string DemoAdminAdSoyad() => kullanicilar.Bul(DemoAdminAdi)?.Kullanici.AdSoyad;
    }
}
