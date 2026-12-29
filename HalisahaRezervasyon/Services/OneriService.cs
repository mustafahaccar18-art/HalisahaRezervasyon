using System;
using System.Collections.Generic;
using System.Linq;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Interfaces;

namespace HalisahaRezervasyon.Services
{
    internal sealed class SahaOnerisi
    {
        public SahaOnerisi(Saha saha, TimeSpan baslangic, double yogunluk)
        {
            Saha = saha;
            Baslangic = baslangic;
            Yogunluk = yogunluk;
        }

        public Saha Saha { get; }
        public TimeSpan Baslangic { get; }
        public TimeSpan Bitis => Baslangic.Add(TimeSpan.FromHours(1));
        public double Yogunluk { get; }
        public decimal Ucret => Saha.UcretHesapla(Baslangic, Bitis);
    }

    internal sealed class OneriRaporu
    {
        public bool ModelKullanildi { get; set; }
        public int GecmisMacSayisi { get; set; }
        public List<TimeSpan> YogunSaatler { get; set; }
        public List<SahaOnerisi> Sahalar { get; set; }
    }

    internal sealed class OneriService
    {
        private readonly Repositories.KesintiRepository kesintiler;
        private readonly DolulukModeli model = new DolulukModeli();
        private readonly IRepository<Saha> sahalar;
        private readonly IRepository<Rezervasyon> rezervasyonlar;

        public OneriService(IRepository<Saha> sahalar, IRepository<Rezervasyon> rezervasyonlar, Repositories.KesintiRepository kesintiler = null)
        {
            this.kesintiler = kesintiler;
            this.sahalar = sahalar;
            this.rezervasyonlar = rezervasyonlar;
        }

        public OneriRaporu TahminEt(DateTime tarih)
        {
            var simdi = DateTime.Now;
            tarih = tarih.Date;
            if (tarih < simdi.Date)
                throw new ArgumentException("Öneri için bugün veya ileri bir tarih seçin.");

            var sahaListesi = sahalar.Listele().Where(s => s.Aktif).ToList();
            var kayitlar = rezervasyonlar.Listele();
            var gecmis = kayitlar.Where(r => !r.Askida && r.Tarih >= simdi.Date.AddDays(-90) && r.Tarih < simdi.Date).ToList();
            var bugununMaclari = kayitlar.Where(r => r.Tarih == tarih).ToList();
            var haftaninGunu = gecmis.Where(r => r.Tarih.DayOfWeek == tarih.DayOfWeek).ToList();
            var gozlemGunu = Enumerable.Range(1, 90).Count(i => simdi.Date.AddDays(-i).DayOfWeek == tarih.DayOfWeek);
            var saatler = Enumerable.Range(9, 14).Select(saat => TimeSpan.FromHours(saat)).ToList();
            var kapali = kesintiler?.KapaliSaatler(simdi.Date.AddDays(-90), simdi.Date)
                ?? new HashSet<(int saha, DateTime saat)>();
            var olasiliklar = model.Tahmin(gecmis, sahaListesi, saatler, simdi.Date, tarih, kapali);
            var indeks = 0;
            var saatTahminleri = new Dictionary<TimeSpan, double>();
            var oneriler = new List<SahaOnerisi>();

            foreach (var saat in saatler)
            {
                var bitis = saat.Add(TimeSpan.FromHours(1));
                var saatToplami = 0d;
                foreach (var saha in sahaListesi)
                {
                    // Bir saat dilimindeki bitişik maçlar tek dolu dilim olarak sayılır.
                    var doluGun = haftaninGunu.Where(r => !kapali.Contains((saha.Id, r.Tarih.Add(saat))) && r.Cakisiyor(saha.Id, r.Tarih, saat, bitis))
                        .Select(r => r.Tarih).Distinct().Count();
                    var tumGunlerDolu = gecmis.Where(r => !kapali.Contains((saha.Id, r.Tarih.Add(saat))) && r.Cakisiyor(saha.Id, r.Tarih, saat, bitis))
                        .Select(r => r.Tarih).Distinct().Count();
                    var kayip = kapali.Where(x => x.saha == saha.Id && x.saat.TimeOfDay == saat).ToList();
                    var genelOran = (tumGunlerDolu + 1d) / (92d - kayip.Count);
                    var acikGun = gozlemGunu - kayip.Count(x => x.saat.DayOfWeek == tarih.DayOfWeek);
                    var tahmin = olasiliklar != null ? olasiliklar[indeks++] : (doluGun + 4 * genelOran) / (acikGun + 4);
                    saatToplami += tahmin;

                    var ileriSaat = tarih > simdi.Date || saat > simdi.TimeOfDay;
                    if (ileriSaat && !bugununMaclari.Any(r => r.Cakisiyor(saha.Id, tarih, saat, bitis)))
                        oneriler.Add(new SahaOnerisi(saha, saat, tahmin));
                }
                saatTahminleri.Add(saat, saatToplami / Math.Max(sahaListesi.Count, 1));
            }

            return new OneriRaporu
            {
                ModelKullanildi = olasiliklar != null,
                GecmisMacSayisi = gecmis.Count,
                YogunSaatler = gecmis.Count == 0 ? new List<TimeSpan>() :
                    saatTahminleri.OrderByDescending(cift => cift.Value).ThenBy(cift => cift.Key)
                        .Take(3).Select(cift => cift.Key).ToList(),
                Sahalar = oneriler.OrderBy(o => o.Yogunluk).ThenBy(o => o.Ucret).ThenBy(o => o.Baslangic)
                    .ThenBy(o => o.Saha.Id).Take(12).ToList()
            };
        }
    }
}
