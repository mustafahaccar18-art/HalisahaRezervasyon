using System;

namespace HalisahaRezervasyon.Entities
{
    public sealed class Rezervasyon : BaseEntity
    {
        public const int AzamiEkipmanAdedi = 99;
        private TimeSpan baslangic;
        private TimeSpan bitis = TimeSpan.FromDays(1);

        public Rezervasyon(int sahaId, int musteriId, DateTime tarih, TimeSpan baslangic, TimeSpan bitis,
            int krampon, int eldiven, decimal toplamUcret)
        {
            if (sahaId <= 0 || musteriId <= 0)
                throw new ArgumentException("Saha ve müşteri seçilmelidir.");
            if (toplamUcret < 0 || decimal.Round(toplamUcret, 2) != toplamUcret)
                throw new ArgumentException("Toplam ücret kuruş cinsinden geçerli bir tutar olmalıdır.");

            SahaId = sahaId;
            MusteriId = musteriId;
            Tarih = tarih.Date;
            Baslangic = baslangic;
            Bitis = bitis;
            Krampon = EkipmanAdediniDogrula(krampon);
            Eldiven = EkipmanAdediniDogrula(eldiven);
            ToplamUcret = toplamUcret;
        }

        public bool Askida { get; internal set; }
        public int SahaId { get; }
        public int MusteriId { get; }
        public DateTime Tarih { get; }
        public int Krampon { get; }
        public int Eldiven { get; }
        public decimal ToplamUcret { get; }

        public TimeSpan Baslangic
        {
            get => baslangic;
            private set
            {
                if (value < TimeSpan.Zero || value >= bitis || value.Ticks % TimeSpan.TicksPerMinute != 0)
                    throw new ArgumentException("Başlangıç saati geçersiz.");

                baslangic = value;
            }
        }

        public TimeSpan Bitis
        {
            get => bitis;
            private set
            {
                if (value <= baslangic || value > TimeSpan.FromDays(1) || value.Ticks % TimeSpan.TicksPerMinute != 0)
                    throw new ArgumentException("Bitiş saati başlangıç saatinden sonra olmalıdır.");

                bitis = value;
            }
        }

        internal static int EkipmanAdediniDogrula(int adet)
        {
            if (adet < 0 || adet > AzamiEkipmanAdedi)
                throw new ArgumentOutOfRangeException(nameof(adet), $"Ekipman adedi 0–{AzamiEkipmanAdedi} arasında olmalıdır.");
            return adet;
        }

        public bool Cakisiyor(int sahaId, DateTime tarih, TimeSpan baslangic, TimeSpan bitis)
            => SahaId == sahaId && Tarih == tarih.Date && Baslangic < bitis && baslangic < Bitis;
    }
}
