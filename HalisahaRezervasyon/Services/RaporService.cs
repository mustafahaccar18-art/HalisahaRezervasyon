using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using DevExpress.Spreadsheet;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Services
{
    internal sealed class RaporSatiri
    {
        public Rezervasyon Mac { get; }
        public string Saha { get; }
        public string Musteri { get; }
        public string Saat { get; }
        public string Durum { get; }

        public RaporSatiri(Rezervasyon mac, string saha, string musteri, string saat, string durum)
        {
            Mac = mac;
            Saha = saha;
            Musteri = musteri;
            Saat = saat;
            Durum = durum;
        }
    }

    internal static class RaporService
    {
        public static void Kaydet(string yol, string filtre, List<RaporSatiri> liste, bool pdf = false)
        {
            if (liste.Count == 0) throw new InvalidOperationException("Maç listesi boş.");
            var gecici = Path.Combine(Path.GetDirectoryName(yol), Path.GetRandomFileName());
            try
            {
                if (pdf) PdfRapor.Yaz(gecici, filtre, liste);
                else using (var kitap = new Workbook())
                {
                    kitap.Options.Culture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
                    Doldur(kitap.Worksheets[0], filtre, liste);
                    kitap.SaveDocument(gecici, DocumentFormat.Xlsx);
                }
                if (File.Exists(yol)) File.Replace(gecici, yol, null);
                else File.Move(gecici, yol);
            }
            finally { if (File.Exists(gecici)) File.Delete(gecici); }
        }

        private static void Doldur(Worksheet sayfa, string filtre, List<RaporSatiri> liste)
        {
            sayfa.Name = "Rezervasyonlar";
            var lacivert = Color.FromArgb(18, 44, 62);
            var yesil = Color.FromArgb(0, 113, 97);
            var acik = Color.FromArgb(233, 246, 244);
            int son = liste.Count + 4;
            var tablo = sayfa.Range["A1:I" + son];
            tablo.Font.Name = "Calibri";
            tablo.Font.Size = 11;
            tablo.Font.Color = lacivert;
            tablo.Alignment.Vertical = SpreadsheetVerticalAlignment.Center;
            tablo.RowHeight = 75;
            var genislik = new[] { 8, 15, 17, 24, 29, 18, 12, 11, 18 };
            for (int i = 0; i < genislik.Length; i++) sayfa.Columns[i].WidthInCharacters = genislik[i];

            sayfa.Range["A1:I1"].Merge();
            sayfa.Cells["A1"].Value = "   HALISAHA    /    Rezervasyon raporu";
            var baslik = sayfa.Range["A1:I1"];
            baslik.FillColor = lacivert;
            baslik.Font.Color = Color.White;
            baslik.Font.Size = 17;
            baslik.Font.Bold = true;
            baslik.RowHeight = 130;
            sayfa.Range["A2:I2"].Merge();
            sayfa.Cells["A2"].Value = $"   {filtre}   •   {liste.Count} maç   •   {liste.Min(x => x.Mac.Tarih):dd.MM.yyyy} – {liste.Max(x => x.Mac.Tarih):dd.MM.yyyy}   •   Oluşturma {DateTime.Now:dd.MM.yyyy HH:mm}";
            sayfa.Range["A2:I2"].FillColor = acik;
            sayfa.Range["A3:I3"].FillColor = yesil;
            sayfa.Range["A3:I3"].Font.Color = Color.White;
            sayfa.Range["A3:I3"].Font.Bold = true;
            var alanlar = new[] { "No", "Tarih", "Saat", "Saha", "Müşteri", "Durum", "Krampon", "Eldiven", "Tutar (TL)" };
            for (int i = 0; i < alanlar.Length; i++) sayfa.Cells[2, i].Value = alanlar[i];

            int r = 3;
            foreach (var x in liste)
            {
                var mac = x.Mac;
                if (r % 2 == 0) sayfa.Range.FromLTRB(0, r, 8, r).FillColor = Color.FromArgb(243, 247, 250);
                sayfa.Cells[r, 0].Value = mac.Id;
                sayfa.Cells[r, 1].Value = mac.Tarih;
                sayfa.Cells[r, 2].Value = x.Saat;
                sayfa.Cells[r, 3].Value = x.Saha;
                sayfa.Cells[r, 4].Value = x.Musteri;
                sayfa.Cells[r, 5].Value = x.Durum;
                if (x.Durum == "Askıda") sayfa.Cells[r, 5].Font.Color = Color.DarkRed;
                sayfa.Cells[r, 6].Value = mac.Krampon;
                sayfa.Cells[r, 7].Value = mac.Eldiven;
                sayfa.Cells[r, 8].Value = (double)mac.ToplamUcret;
                r++;
            }
            sayfa.Range["B4:B" + r].NumberFormat = "dd.mm.yyyy";
            sayfa.Range["I4:I" + son].NumberFormat = "#,##0.00";
            sayfa.Range["D4:E" + r].Alignment.WrapText = true;
            sayfa.Rows.AutoFit(3, r - 1);
            for (int i = 3; i < r; i++)
                if (sayfa.Rows[i].Height < 82) sayfa.Rows[i].Height = 82;
            sayfa.Range["A" + son + ":H" + son].Merge();
            sayfa.Range["A" + son + ":I" + son].FillColor = acik;
            sayfa.Range["A" + son + ":I" + son].Font.Bold = true;
            sayfa.Cells[r, 0].Value = "   Rezervasyon bedeli (TL)   •   Askıdaki maçlar hariç   •   Test ödemeleri";
            sayfa.Cells[r, 8].Value = (double)liste.Where(x => x.Durum != "Askıda").Sum(x => x.Mac.ToplamUcret);
            sayfa.AutoFilter.Apply(sayfa.Range["A3:I" + r]);
            sayfa.FreezeRows(2);
            sayfa.ActiveView.Orientation = PageOrientation.Landscape;
            sayfa.ActiveView.PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            sayfa.PrintOptions.FitToPage = true;
            sayfa.PrintOptions.FitToWidth = 1;
            sayfa.PrintOptions.FitToHeight = 0;
            sayfa.PrintOptions.PrintTitles.SetRows(0, 2);
            sayfa.HeaderFooterOptions.OddFooter.Right = "Sayfa &P / &N";
        }
    }
}
