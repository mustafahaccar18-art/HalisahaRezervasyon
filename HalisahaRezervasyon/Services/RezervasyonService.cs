using System;
using System.Collections.Generic;
using System.Linq;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Interfaces;
using HalisahaRezervasyon.Repositories;

namespace HalisahaRezervasyon.Services
{
    internal static class Ucretlendirme
    {
        public const decimal KramponUcreti = 100m;
        public const decimal EldivenUcreti = 50m;

        public static decimal Hesapla(Saha saha, Musteri musteri, TimeSpan baslangic, TimeSpan bitis,
            int krampon, int eldiven)
        {
            var tutar = saha.UcretHesapla(baslangic, bitis);
            tutar += Rezervasyon.EkipmanAdediniDogrula(krampon) * KramponUcreti;
            tutar += Rezervasyon.EkipmanAdediniDogrula(eldiven) * EldivenUcreti;
            return decimal.Round(musteri.UcretHesapla(tutar), 2, MidpointRounding.AwayFromZero);
        }
    }

    internal sealed class RezervasyonService
    {
        public const int DegisiklikSiniriSaat = 2;
        public static readonly TimeSpan MacSuresi = TimeSpan.FromHours(1);
        public const string SaatKurali = "Maçlar yalnızca tam saatte başlar ve 1 saat sürer.";

        private static void SaatDogrula(TimeSpan baslangic, TimeSpan bitis)
        {
            if (baslangic < TimeSpan.Zero || baslangic >= TimeSpan.FromDays(1) ||
                baslangic.Ticks % TimeSpan.TicksPerHour != 0 || bitis != baslangic + MacSuresi)
                throw new ArgumentException(SaatKurali);
        }
        private readonly IRepository<Saha> sahalar;
        private readonly IRepository<Musteri> musteriler;
        private readonly RezervasyonRepository rezervasyonlar;
        private readonly Kullanici aktifKullanici;

        public RezervasyonService(IRepository<Saha> sahalar, IRepository<Musteri> musteriler,
            RezervasyonRepository rezervasyonlar, Kullanici aktifKullanici)
        {
            this.sahalar = sahalar;
            this.musteriler = musteriler;
            this.rezervasyonlar = rezervasyonlar;
            this.aktifKullanici = aktifKullanici ?? throw new ArgumentNullException(nameof(aktifKullanici));
        }

        public List<Rezervasyon> Listele()
        {
            AdminYetkisiniDogrula();
            return rezervasyonlar.Listele();
        }

        public List<Rezervasyon> Rezervasyonlarim() => rezervasyonlar.MusterininKayitlari(MusteriOturumu());

        public static bool Degistirilebilir(Rezervasyon kayit, DateTime simdi)
            => kayit.Tarih.Add(kayit.Baslangic) - simdi >= TimeSpan.FromHours(DegisiklikSiniriSaat);

        public void KendiRezervasyonunuIptalEt(Rezervasyon kayit)
        {
            var musteriId = MusteriOturumu();
            KendiRezervasyonunuDogrula(kayit);
            rezervasyonlar.MusteriIptalEt(kayit, musteriId, DegisiklikSiniriSaat * 60);
        }

        public Dictionary<TimeSpan, bool> TasimaSaatleri(Rezervasyon kayit, DateTime tarih)
        {
            KendiRezervasyonunuDogrula(kayit);
            return MusaitSaatler(kayit.SahaId, tarih, kayit.Bitis - kayit.Baslangic, kayit.Id);
        }

        public void KendiRezervasyonunuTasi(Rezervasyon kayit, DateTime tarih, TimeSpan saat)
        {
            var musteriId = MusteriOturumu();
            KendiRezervasyonunuDogrula(kayit);
            SaatDogrula(saat, saat + (kayit.Bitis - kayit.Baslangic));
            if (tarih.Date.Add(saat) <= DateTime.Now)
                throw new ArgumentException("İleri bir tarih ve geçerli bir başlangıç saati seçin.");
            if (kayit.Tarih == tarih.Date && kayit.Baslangic == saat)
                throw new ArgumentException("Mevcut saatten farklı bir saat seçin.");

            AktifSaha(kayit.SahaId);
            rezervasyonlar.MusteriTasi(kayit, musteriId, DegisiklikSiniriSaat * 60, tarih.Date, saat);
        }

        private void KendiRezervasyonunuDogrula(Rezervasyon kayit)
        {
            if (kayit == null || kayit.MusteriId != MusteriOturumu())
                throw new UnauthorizedAccessException("Yalnızca kendi rezervasyonunuz üzerinde işlem yapabilirsiniz.");
            if (!Degistirilebilir(kayit, DateTime.Now))
                throw new InvalidOperationException($"Maçın başlamasına {DegisiklikSiniriSaat} saatten az kaldığı için değişiklik yapılamıyor.");
        }

        private int MusteriOturumu() => aktifKullanici.MusteriId
            ?? throw new UnauthorizedAccessException("Bu işlem müşteri hesabı gerektirir.");

        public Dictionary<TimeSpan, bool> MusaitSaatler(int sahaId, DateTime tarih, TimeSpan sure)
            => MusaitSaatler(sahaId, tarih, sure, null);

        private Dictionary<TimeSpan, bool> MusaitSaatler(int sahaId, DateTime tarih, TimeSpan sure, int? haricId)
        {
            if (sure != MacSuresi) throw new ArgumentException(SaatKurali);
            if (sahaId <= 0)
                throw new ArgumentException("Saha ve rezervasyon süresi seçilmelidir.");

            if (sahalar.Bul(sahaId)?.Aktif != true)
                return new Dictionary<TimeSpan, bool>();
            var simdi = DateTime.Now;
            var dolu = rezervasyonlar.DoluAraliklar(sahaId, tarih, haricId);
            return Enumerable.Range(0, 24).Select(i => TimeSpan.FromHours(i))
                .Where(baslangic => tarih.Date.Add(baslangic) > simdi && baslangic + sure <= TimeSpan.FromDays(1))
                .ToDictionary(baslangic => baslangic,
                    baslangic => !dolu.Any(r => r.Baslangic < baslangic + sure && baslangic < r.Bitis));
        }

        public Rezervasyon Hazirla(int sahaId, int musteriId, DateTime tarih, TimeSpan baslangic,
            TimeSpan bitis, int krampon, int eldiven)
        {
            MusteriYetkisiniDogrula(musteriId);
            var saha = AktifSaha(sahaId);
            var musteri = musteriler.Bul(musteriId) ?? throw new ArgumentException("Geçerli bir müşteri seçin.");
            SaatDogrula(baslangic, bitis);

            var ucret = Ucretlendirme.Hesapla(saha, musteri, baslangic, bitis, krampon, eldiven);
            return new Rezervasyon(sahaId, musteriId, tarih, baslangic, bitis, krampon, eldiven, ucret);
        }

        public void Kaydet(Rezervasyon kayit, int? id)
        {
            MusteriYetkisiniDogrula(kayit.MusteriId);
            SaatDogrula(kayit.Baslangic, kayit.Bitis);
            AktifSaha(kayit.SahaId);
            if (kayit.Tarih.Add(kayit.Baslangic) <= DateTime.Now)
                throw new ArgumentException("Geçmiş bir saate rezervasyon yapılamaz. İleri bir saat seçin.");
            if (id.HasValue)
            {
                AdminYetkisiniDogrula();
                kayit.Id = id.Value;
                rezervasyonlar.Guncelle(kayit);
            }
            else if (!aktifKullanici.AdminMi)
            {
                var guncel = Hazirla(kayit.SahaId, kayit.MusteriId, kayit.Tarih, kayit.Baslangic,
                    kayit.Bitis, kayit.Krampon, kayit.Eldiven);
                if (guncel.ToplamUcret != kayit.ToplamUcret)
                    throw new InvalidOperationException("Ücret değişti. Güncel tutarı kontrol edip tekrar onaylayın.");
                rezervasyonlar.MusteriEkle(kayit);
            }
            else
            {
                rezervasyonlar.Ekle(kayit);
            }
        }

        public Saha AktifSaha(int id)
        {
            var saha = sahalar.Bul(id) ?? throw new ArgumentException("Geçerli bir saha seçin.");
            if (!saha.Aktif)
                throw new InvalidOperationException($"{saha.SecimAdi}. Rezervasyon için aktif bir saha seçin.");
            return saha;
        }

        public void Sil(int id)
        {
            AdminYetkisiniDogrula();
            rezervasyonlar.Sil(id);
        }

        private void AdminYetkisiniDogrula()
        {
            if (!aktifKullanici.AdminMi)
                throw new UnauthorizedAccessException("Bu rezervasyon yönetimi işlemi yalnızca yöneticiye açıktır.");
        }

        private void MusteriYetkisiniDogrula(int musteriId)
        {
            if (!aktifKullanici.AdminMi && aktifKullanici.MusteriId != musteriId)
                throw new UnauthorizedAccessException("Yalnızca kendi hesabınız için rezervasyon oluşturabilirsiniz.");
        }
    }
}
