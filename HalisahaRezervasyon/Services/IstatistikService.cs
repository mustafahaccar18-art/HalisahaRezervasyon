using System;
using System.Linq;
using System.Collections.Generic;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Services
{
    internal sealed class AylikAnaliz
    {
        public List<(DateTime Ay, decimal Tutar)> Aylar { get; } = new List<(DateTime, decimal)>();
        public List<(string Ad, double Saat, double Oran)> Sahalar { get; } = new List<(string, double, double)>();
        public int MacSayisi { get; set; }
        public double Kapasite { get; set; }
        public double Dolu => Sahalar.Sum(s => s.Saat);
        public decimal Tutar => Aylar.Last().Tutar;
    }

    internal static class IstatistikService
    {
        public static AylikAnaliz Hesapla(DateTime tarih, IEnumerable<Rezervasyon> maclar, IEnumerable<Saha> sahalar)
        {
            var ay = new DateTime(tarih.Year, tarih.Month, 1);
            var ilk = ay.AddMonths(-5);
            var bitis = ay.AddMonths(1);
            var donem = maclar.Where(m => !m.Askida && m.Tarih >= ilk && m.Tarih < bitis)
                .ToLookup(m => new DateTime(m.Tarih.Year, m.Tarih.Month, 1));
            var sonuc = new AylikAnaliz { MacSayisi = donem[ay].Count() };
            for (var t = ilk; t <= ay; t = t.AddMonths(1))
                sonuc.Aylar.Add((t, donem[t].Sum(m => m.ToplamUcret)));
            var saatler = donem[ay].ToLookup(m => m.SahaId, m => (m.Bitis - m.Baslangic).TotalHours);
            // Gösterge tam ayın takvim kapasitesini kullanır.
            var kapasite = (bitis - ay).TotalHours;
            foreach (var saha in sahalar.Where(s => s.Aktif).OrderBy(s => s.Ad))
            {
                var saat = saatler[saha.Id].Sum();
                sonuc.Sahalar.Add((saha.Ad, saat, 100 * saat / kapasite));
            }
            sonuc.Kapasite = kapasite * sonuc.Sahalar.Count;
            return sonuc;
        }
    }
}
