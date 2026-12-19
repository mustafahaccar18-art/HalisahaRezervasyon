using System;

namespace HalisahaRezervasyon.Entities
{
    public enum HizmetDurumu { Aktif, Bakimda, HizmetDisi }

    public abstract class Saha : BaseEntity
    {
        private decimal saatlikUcret;

        protected Saha(string ad, decimal saatlikUcret)
        {
            if (string.IsNullOrWhiteSpace(ad))
                throw new ArgumentException("Saha adı boş bırakılamaz.");

            Ad = ad.Trim();
            SaatlikUcret = saatlikUcret;
        }

        public string Ad { get; }
        public abstract bool Kapali { get; }
        public string Tur => Kapali ? "Üstü kapalı" : "Üstü açık";
        public HizmetDurumu Durum { get; set; }
        public bool Aktif => Durum == HizmetDurumu.Aktif;
        public string Hizmet => Aktif ? "Aktif" : Durum == HizmetDurumu.Bakimda ? "Bakımda" : "Hizmet dışı";
        public string SecimAdi => Ad + " · " + Hizmet;

        public decimal SaatlikUcret
        {
            get => saatlikUcret;
            set
            {
                if (value <= 0 || value > 1000000m || decimal.Round(value, 2) != value)
                    throw new ArgumentException("Saatlik ücret 0,01–1.000.000 TL arasında ve en fazla iki ondalıklı olmalıdır.");

                saatlikUcret = value;
            }
        }

        public virtual decimal UcretHesapla(TimeSpan baslangic, TimeSpan bitis)
            => SaatlikUcret * (bitis - baslangic).Ticks / TimeSpan.TicksPerHour;
    }

    public sealed class AcikSaha : Saha
    {
        public AcikSaha(string ad, decimal saatlikUcret) : base(ad, saatlikUcret) { }

        public override bool Kapali => false;
    }

    public sealed class KapaliSaha : Saha
    {
        public const decimal SaatlikAydinlatma = 150m;
        private static readonly TimeSpan AydinlatmaBaslangici = TimeSpan.FromHours(18);

        public KapaliSaha(string ad, decimal saatlikUcret) : base(ad, saatlikUcret) { }

        public override bool Kapali => true;

        public override decimal UcretHesapla(TimeSpan baslangic, TimeSpan bitis)
        {
            var aydinlatmaBaslangici = baslangic < AydinlatmaBaslangici ? AydinlatmaBaslangici : baslangic;
            var aydinlatmaSuresi = Math.Max(0, (bitis - aydinlatmaBaslangici).Ticks);
            return base.UcretHesapla(baslangic, bitis) + SaatlikAydinlatma * aydinlatmaSuresi / TimeSpan.TicksPerHour;
        }
    }
}
