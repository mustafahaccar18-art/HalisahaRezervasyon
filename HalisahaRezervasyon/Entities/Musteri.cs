using System;
using System.Text.RegularExpressions;

namespace HalisahaRezervasyon.Entities
{
    public abstract class Kisi : BaseEntity
    {
        private string adSoyad;

        public string AdSoyad
        {
            get => adSoyad;
            set => adSoyad = string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Müşteri adı boş bırakılamaz.")
                : value.Trim();
        }
    }

    public class Musteri : Kisi
    {
        public Musteri(string adSoyad, string telefon)
        {
            AdSoyad = adSoyad;
            Telefon = telefon?.Trim() ?? string.Empty;
        }

        public string Telefon { get; }

        // Okuma sırasında eski kayıtları koru. Yeni girişlerde ülke kodunu standartlaştır.
        internal static string TelefonAnahtari(string telefon)
        {
            var sayi = Regex.Replace((telefon ?? "").Trim(), @"[\s()\-]", "");
            if (sayi.Length == 0) return "";
            var eslesme = Regex.Match(sayi, @"\A(?:\+90|0090|90|0)?([2-5][0-9]{9})\z");
            return eslesme.Success ? "0" + eslesme.Groups[1].Value : null;
        }

        internal static string TelefonDogrula(string telefon)
        {
            if (string.IsNullOrWhiteSpace(telefon)) return "";
            var sonuc = TelefonAnahtari(telefon);
            if (string.IsNullOrEmpty(sonuc))
                throw new ArgumentException("Geçerli bir Türkiye telefon numarası girin. Örnek 0532 123 45 67.");
            return sonuc;
        }
        internal static string ZorunluTelefon(string telefon)
        {
            if (string.IsNullOrWhiteSpace(telefon))
                throw new ArgumentException("Telefon numarası zorunludur.");
            return TelefonDogrula(telefon);
        }

        public string KayitliTelefon
        {
            get
            {
                var no = TelefonAnahtari(Telefon);
                return string.IsNullOrEmpty(no) ? "Telefon kayıtlı değil" :
                    $"{no.Substring(0, 4)} {no.Substring(4, 3)} {no.Substring(7, 2)} {no.Substring(9, 2)}";
            }
        }

        public bool SifreTalebi { get; internal set; }
        public string Eposta { get; internal set; }
        public string ParolaDurumu { get; internal set; }
        public DateTime? AboneBaslangicUtc { get; internal set; }
        public DateTime? AboneBitisUtc { get; internal set; }
        public int? PaketAy { get; internal set; }
        internal long AboneSurum { get; set; }
        public string AbonelikDurumu => Abone
            ? (AboneBitisUtc.HasValue ? $"{PaketAy} ay · Aktif" : "Süresiz")
            : (AboneBitisUtc.HasValue ? "Süresi doldu" : "Standart");
        public DateTime? AbonelikBitisi => AboneBitisUtc?.ToLocalTime();
        public virtual bool Abone => false;
        public virtual decimal UcretHesapla(decimal tutar) => tutar;
    }

    public sealed class AboneMusteri : Musteri
    {
        public AboneMusteri(string adSoyad, string telefon) : base(adSoyad, telefon) { }

        public override bool Abone => !AboneBitisUtc.HasValue || DateTime.UtcNow < AboneBitisUtc.Value;
        public override decimal UcretHesapla(decimal tutar) => Abone ? tutar * 0.85m : tutar;
    }
}
