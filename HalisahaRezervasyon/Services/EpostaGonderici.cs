using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace HalisahaRezervasyon.Services
{
    internal sealed class EpostaGonderici
    {
        private static readonly string Yol = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "HalisahaRezervasyon", "smtp.dat");
        public string Sunucu { get; }
        public int Port { get; }
        public string Adres { get; }
        private readonly string parola;

        public EpostaGonderici(string sunucu, int port, string adres, string parola)
        {
            Sunucu = sunucu.Trim();
            if (Uri.CheckHostName(Sunucu) == UriHostNameType.Unknown || port < 1 || port > 65535)
                throw new ArgumentException("SMTP sunucusunu ve portunu kontrol edin.");
            Port = port;
            Adres = KimlikService.AdresDogrula(adres);
            if (string.IsNullOrWhiteSpace(parola)) throw new ArgumentException("SMTP uygulama parolasını girin.");
            this.parola = parola;
        }

        public void Kaydet()
        {
            var veri = Encoding.UTF8.GetBytes(string.Join("\n", Sunucu, Port.ToString(), Adres, parola));
            Directory.CreateDirectory(Path.GetDirectoryName(Yol));
            File.WriteAllBytes(Yol, ProtectedData.Protect(veri, null, DataProtectionScope.CurrentUser));
        }

        public static EpostaGonderici Oku()
        {
            if (!File.Exists(Yol)) throw new ArgumentException("Gönderici ayarlanmamış. Yönetici e-posta ayarlarını tamamlamalı.");
            var veri = ProtectedData.Unprotect(File.ReadAllBytes(Yol), null, DataProtectionScope.CurrentUser);
            var alan = Encoding.UTF8.GetString(veri).Split(new[] { '\n' }, 4);
            return new EpostaGonderici(alan[0], int.Parse(alan[1]), alan[2], alan[3]);
        }

        public static MailMessage Mesaj(string gonderen, string hedef, string kod)
        {
            return new MailMessage(gonderen, hedef)
            {
                SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8,
                Subject = "Halısaha • Şifre yenileme kodunuz",
                Body = $"Şifre yenileme kodunuz\r\n\r\n{kod}\r\n\r\n" +
                    "Bu kod 10 dakika geçerlidir. Uygulamada kodu ve yeni şifrenizi girin. " +
                    "Kodu kimseyle paylaşmayın. Bu isteği siz yapmadıysanız mesajı dikkate almayın."
            };
        }

        public void Gonder(string hedef, string kod)
        {
            using (var mesaj = Mesaj(Adres, hedef, kod))
            using (var smtp = new SmtpClient(Sunucu, Port)
            {
                EnableSsl = true, Timeout = 15000, UseDefaultCredentials = false,
                Credentials = new NetworkCredential(Adres, parola), DeliveryMethod = SmtpDeliveryMethod.Network
            }) smtp.Send(mesaj);
        }
    }
}
