using System;
using System.Linq;
using System.Collections.Generic;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Services
{
    internal static class TakvimService
    {
        public static IEnumerable<Rezervasyon> Maclar(IEnumerable<Rezervasyon> maclar, int? sahaId)
            => maclar.Where(m => !m.Askida && (!sahaId.HasValue || m.SahaId == sahaId))
                .OrderBy(m => m.Tarih).ThenBy(m => m.Baslangic).ThenBy(m => m.SahaId);
    }

    internal static class DashboardService
    {
        public static int? PopulerSaat(IEnumerable<Rezervasyon> maclar)
            => Sirala(maclar).Select(g => (int?)g.Key).FirstOrDefault();

        public static List<KeyValuePair<int, int>> SonOtuzGun(IEnumerable<Rezervasyon> maclar, DateTime bugun)
            => Sirala(maclar.Where(m => m.Tarih >= bugun.Date.AddDays(-29) && m.Tarih <= bugun.Date))
                .Take(6).ToList();

        private static IEnumerable<KeyValuePair<int, int>> Sirala(IEnumerable<Rezervasyon> maclar)
            => maclar.Where(m => !m.Askida).GroupBy(m => m.Baslangic.Hours)
                .Select(g => new KeyValuePair<int, int>(g.Key, g.Count()))
                .OrderByDescending(g => g.Value).ThenBy(g => g.Key);
    }
}
