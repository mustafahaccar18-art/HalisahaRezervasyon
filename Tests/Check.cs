using System;
using System.Linq;
using System.IO;
using DevExpress.Spreadsheet;
using System.Collections.Generic;
using HalisahaRezervasyon.Services;
using HalisahaRezervasyon.Interfaces;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon
{
    internal static class Check
    {
        private class Veri<T> : List<T>, IRepository<T> where T : BaseEntity
        {
            public List<T> Listele() => this.ToList();
            public T Bul(int id) => this.Single(x => x.Id == id);
            public void Ekle(T x) => Add(x);
            public void Sil(int id) => Remove(Bul(id));
            public void Guncelle(T x) => throw new NotSupportedException();
        }

        private static void Dogrula(bool kosul, string ad)
        {
            if (!kosul) throw new Exception(ad);
            Console.WriteLine("PASS " + ad);
        }

        [STAThread]
        private static int Main()
        {
            try
            {
                var sahalar = new Veri<Saha> {
                    new AcikSaha("Çınar", 900) { Id = 1 },
                    new KapaliSaha("İnci", 800) { Id = 2, Durum = HizmetDurumu.Bakimda }
                };
                var liste = new Veri<Rezervasyon>();
                var servis = new OneriService(sahalar, liste);
                var yarin = DateTime.Today.AddDays(1);
                Dogrula(!servis.TahminEt(yarin).ModelKullanildi, "Boş geçmiş");
                for (int i = 1; i <= 30; i++)
                    liste.Add(Mac(-i, 19));
                liste.Add(Mac(1, 9));
                liste.Add(Mac(-1, 11));
                liste.Last().Askida = true;
                var rapor = servis.TahminEt(yarin);
                Dogrula(rapor.ModelKullanildi && rapor.GecmisMacSayisi == 30, "ML.NET eğitim kümesi");
                Dogrula(rapor.YogunSaatler.First().Hours == 19, "Yoğun saat");
                Dogrula(rapor.Sahalar.Count == 12 && rapor.Sahalar.All(x => x.Saha.Aktif &&
                    x.Baslangic.Hours != 9 && x.Yogunluk >= 0 && x.Yogunluk <= 1), "Müsaitlik ve tahmin");
                liste.Add(Mac(1, 10));
                Dogrula(servis.TahminEt(yarin).Sahalar.All(x => x.Baslangic.Hours != 10), "Yeni rezervasyon");
                RaporKontrol();
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static void RaporKontrol()
        {
            var yol = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kontrol.xlsx");
            var maclar = new List<RaporSatiri>();
            for (int i = 0; i < 60; i++)
            {
                var mac = Mac(i, 19);
                mac.Id = i + 1;
                mac.Askida = i == 1;
                maclar.Add(new RaporSatiri(mac, "Çınar Sahası", i == 0 ? "=1+2" : "Örnek Müşteri",
                    "19:00–20:00", mac.Askida ? "Askıda" : "Yaklaşan"));
            }
            RaporService.Kaydet(yol, "Tüm maçlar", maclar);
            var pdf = Path.ChangeExtension(yol, ".pdf");
            RaporService.Kaydet(pdf, "Tüm maçlar", maclar, true);
            using (var okuyucu = File.OpenText(pdf))
                Dogrula(okuyucu.ReadLine().StartsWith("%PDF-"), "PDF belgesi");
            using (var kitap = new Workbook())
            {
                kitap.LoadDocument(yol, DocumentFormat.Xlsx);
                var hucre = kitap.Worksheets[0].Cells;
                Dogrula(hucre["B4"].Value.DateTimeValue == DateTime.Today && hucre["D4"].Value.TextValue == "Çınar Sahası", "Excel tarih ve Türkçe");
                Dogrula(hucre["E4"].Value.TextValue == "=1+2" && !hucre["E4"].HasFormula, "Excel metin güvenliği");
                Dogrula(hucre["I64"].Value.NumericValue == 59 * 1245.50, "Askıdaki maç hariç toplam");
            }
        }

        private static Rezervasyon Mac(int gun, int saat) => new Rezervasyon(1, 1, DateTime.Today.AddDays(gun),
            TimeSpan.FromHours(saat), TimeSpan.FromHours(saat + 1), 2, 1, 1245.50m);
    }
}
