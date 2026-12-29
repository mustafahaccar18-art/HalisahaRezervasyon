using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Services
{
    internal sealed class DolulukModeli
    {
        private sealed class Dilim
        {
            public string Saha { get; set; }
            public string Gun { get; set; }
            public string Saat { get; set; }
            public string SahaSaat { get; set; }
            public bool Label { get; set; }
        }

        private static Dilim Ornek(int saha, DateTime tarih, int saat) => new Dilim
        {
            Saha = saha.ToString(), Gun = tarih.DayOfWeek.ToString(),
            Saat = saat.ToString(), SahaSaat = saha + "/" + saat
        };

        private readonly object kilit = new object();
        private MLContext ml;
        private ITransformer model;
        private string sonVeri;

        public double[] Tahmin(List<Rezervasyon> gecmis, List<Saha> sahalar, List<TimeSpan> saatler,
            DateTime bugun, DateTime hedef, HashSet<(int saha, DateTime saat)> kapali = null)
        {
            if (gecmis.Count < 20 || gecmis.Select(r => r.Tarih).Distinct().Count() < 7)
                return null;

            // Gelecek rezervasyonları ve müşteri bilgilerini eğitim verisine katma.
            var veri = string.Join(",", saatler.Select(s => s.Ticks)) + ":" +
                (kapali == null ? "" : string.Join(",", kapali.OrderBy(x => x.saha).ThenBy(x => x.saat)
                    .Select(x => x.saha + "/" + x.saat.Ticks))) + ":" + bugun.Ticks + ":" + string.Join(",", sahalar.Select(s => s.Id)) + ":" +
                string.Join(",", gecmis.Select(r => $"{r.SahaId}/{r.Tarih.Ticks}/{r.Baslangic.Ticks}/{r.Bitis.Ticks}"));
            lock (kilit)
            {
                if (veri != sonVeri)
                {
                    var gunler = gecmis.ToLookup(r => (r.SahaId, r.Tarih));
                    var egitim = new List<Dilim>();
                    foreach (var saha in sahalar)
                    {
                        var maclar = gecmis.Where(r => r.SahaId == saha.Id).ToList();
                        if (maclar.Count == 0) continue;
                        // İlk kayıt öncesindeki günleri boş kabul etme.
                        for (var gun = maclar.Min(r => r.Tarih); gun < bugun; gun = gun.AddDays(1))
                        foreach (var saat in saatler)
                        {
                            if (kapali != null && kapali.Contains((saha.Id, gun.Add(saat)))) continue;
                            var satir = Ornek(saha.Id, gun, saat.Hours);
                            satir.Label = gunler[(saha.Id, gun)].Any(r => r.Baslangic < saat.Add(TimeSpan.FromHours(1)) && r.Bitis > saat);
                            egitim.Add(satir);
                        }
                    }
                    if (egitim.Count(x => x.Label) < 20 || egitim.All(x => x.Label)) return null;
                    ml = ml ?? new MLContext(seed: 42);
                    var akis = ml.Transforms.Categorical.OneHotEncoding(new[]
                    {
                        new InputOutputColumnPair("Alan", "Saha"), new InputOutputColumnPair("Hafta", "Gun"),
                        new InputOutputColumnPair("Zaman", "Saat"), new InputOutputColumnPair("Etkilesim", "SahaSaat")
                    }).Append(ml.Transforms.Concatenate("Features", "Alan", "Hafta", "Zaman", "Etkilesim"))
                      .Append(ml.BinaryClassification.Trainers.LbfgsLogisticRegression(new LbfgsLogisticRegressionBinaryTrainer.Options { NumberOfThreads = 1 }));
                    model = akis.Fit(ml.Data.LoadFromEnumerable(egitim));
                    sonVeri = veri;
                }
                var adaylar = from saat in saatler from saha in sahalar select Ornek(saha.Id, hedef, saat.Hours);
                return model.Transform(ml.Data.LoadFromEnumerable(adaylar)).GetColumn<float>("Probability")
                    .Select(p => (double)p).ToArray();
            }
        }
    }
}
