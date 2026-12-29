using System;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;

namespace HalisahaRezervasyon.Services
{
    internal sealed class AbonelikPaketi
    {
        public int Ay { get; }
        public decimal Fiyat { get; }
        public string Ad => Ay == 12 ? "Yıllık" : Ay == 3 ? "3 aylık" : "Aylık";
        public AbonelikPaketi(int ay)
        {
            Ay = ay;
            switch (ay)
            {
                case 1: Fiyat = 150m; break;
                case 3: Fiyat = 400m; break;
                case 12: Fiyat = 1200m; break;
                default: throw new ArgumentException("Geçerli bir abonelik paketi seçin.");
            }
        }
    }

    internal sealed class AbonelikService
    {
        private readonly AbonelikRepository depo;
        private readonly MusteriRepository musteriler;
        private readonly Kullanici oturum;

        public AbonelikService(SqliteDatabase db, Kullanici oturum)
        {
            this.oturum = oturum ?? throw new ArgumentNullException(nameof(oturum));
            depo = new AbonelikRepository(db);
            musteriler = new MusteriRepository(db);
        }

        public Musteri Getir(int id)
        {
            if (!oturum.AdminMi && oturum.MusteriId != id)
                throw new UnauthorizedAccessException("Yalnızca kendi aboneliğinizi görüntüleyebilirsiniz.");
            return musteriler.Bul(id) ?? throw new ArgumentException("Müşteri bulunamadı.");
        }

        public static DateTime Bitis(Musteri m, AbonelikPaketi paket, DateTime simdi)
        {
            if (m.Abone && !m.AboneBitisUtc.HasValue)
                throw new InvalidOperationException("Süresiz aboneliğin uzatılması gerekmez.");
            var tarih = m.AboneBitisUtc > simdi ? m.AboneBitisUtc.Value : simdi;
            return tarih.ToLocalTime().AddMonths(paket.Ay).ToUniversalTime();
        }

        public bool Baslat(Musteri secim, AbonelikPaketi paket, Func<decimal, bool> testOdeme)
        {
            var m = Getir(secim.Id);
            if (m.AboneSurum != secim.AboneSurum)
                throw new InvalidOperationException("Abonelik değişti. Pencereyi yeniden açın.");
            Bitis(m, paket, DateTime.UtcNow);
            if (!oturum.AdminMi && (testOdeme == null || !testOdeme(paket.Fiyat))) return false;

            var simdi = DateTime.UtcNow;
            var son = Bitis(m, paket, simdi);
            var ilk = m.AboneBitisUtc > simdi ? m.AboneBaslangicUtc : simdi;
            var kaynak = oturum.AdminMi ? "Yönetici tanımladı" : $"Test ödemesi {paket.Fiyat:N0} TL";
            depo.Kaydet(m, paket.Ay, ilk, son,
                $"{paket.Ad} abonelik · {kaynak}. %15 indirim {son.ToLocalTime():dd.MM.yyyy HH:mm} tarihine kadar geçerli.",
                oturum.AdminMi ? (decimal?)null : paket.Fiyat);
            return true;
        }

        public void Iptal(Musteri m)
        {
            if (!oturum.AdminMi) throw new UnauthorizedAccessException("Yönetici yetkisi gerekiyor.");
            if (!m.Abone) throw new InvalidOperationException("Aktif abonelik yok.");
            depo.Kaydet(m, null, null, null, "Yönetici aboneliğinizi sonlandırdı. Kayıtlı maç tutarları değişmedi.");
        }
    }
}
