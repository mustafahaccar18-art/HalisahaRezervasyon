using System;
using System.Security.Cryptography;

namespace HalisahaRezervasyon.Services
{
    internal static class Parola
    {
        public const int TurSayisi = 600000;
        private const int TuzUzunlugu = 16;
        private const int OzetUzunlugu = 32;
        private static readonly byte[] BosTuz = new byte[TuzUzunlugu];

        public static byte[] TuzOlustur()
        {
            var tuz = new byte[TuzUzunlugu];
            using (var uretici = RandomNumberGenerator.Create())
                uretici.GetBytes(tuz);
            return tuz;
        }

        public static byte[] Ozetle(string parola, byte[] tuz, int turSayisi)
        {
            using (var turetici = new Rfc2898DeriveBytes(parola, tuz, turSayisi, HashAlgorithmName.SHA256))
                return turetici.GetBytes(OzetUzunlugu);
        }

        public static bool Dogrula(string parola, byte[] tuz, int turSayisi, byte[] beklenen)
        {
            var sonuc = Ozetle(parola, tuz ?? BosTuz, turSayisi);
            if (beklenen == null || sonuc.Length != beklenen.Length)
                return false;

            var fark = 0;
            for (var i = 0; i < sonuc.Length; i++)
                fark |= sonuc[i] ^ beklenen[i];
            return fark == 0;
        }
    }
}
