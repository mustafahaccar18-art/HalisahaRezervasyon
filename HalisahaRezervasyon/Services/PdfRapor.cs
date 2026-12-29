using System;
using System.Collections.Generic;
using System.Linq;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace HalisahaRezervasyon.Services
{
    internal static class PdfRapor
    {
        private static readonly int[] Genislik = { 42, 70, 74, 120, 145, 85, 57, 51, 94 };
        private static readonly string[] Baslik = { "No", "Tarih", "Saat", "Saha", "Müşteri", "Durum", "Krampon", "Eldiven", "Tutar (TL)" };

        public static void Yaz(string yol, string filtre, List<RaporSatiri> liste)
        {
            var lacivert = new XSolidBrush(XColor.FromArgb(18, 44, 62));
            var yesil = new XSolidBrush(XColor.FromArgb(0, 113, 97));
            var acik = new XSolidBrush(XColor.FromArgb(233, 246, 244));
            var gri = new XSolidBrush(XColor.FromArgb(243, 247, 250));
            var font = new XFont("Calibri", 10);
            var vurgu = new XFont("Calibri", 10, XFontStyleEx.Bold);
            var buyuk = new XFont("Calibri", 17, XFontStyleEx.Bold);
            var bilgi = $"{filtre}    /    {liste.Count} maç    /    {liste.Min(x => x.Mac.Tarih):dd.MM.yyyy} – {liste.Max(x => x.Mac.Tarih):dd.MM.yyyy}    /    Oluşturma {DateTime.Now:dd.MM.yyyy HH:mm}";
            var toplam = liste.Where(x => x.Durum != "Askıda").Sum(x => x.Mac.ToplamUcret);
            using (var belge = new PdfDocument())
            {
                belge.Info.Title = "Halısaha rezervasyon raporu";
                int i = 0;
                while (i < liste.Count)
                {
                    var sayfa = belge.AddPage();
                    sayfa.Size = PageSize.A4;
                    sayfa.Orientation = PageOrientation.Landscape;
                    using (var g = XGraphics.FromPdfPage(sayfa))
                    {
                        const int sol = 26;
                        int w = Genislik.Sum();
                        g.DrawRectangle(lacivert, sol, 25, w, 35);
                        g.DrawString("HALISAHA    /    Rezervasyon raporu", buyuk, XBrushes.White, sol + 10, 48);
                        g.DrawRectangle(acik, sol, 60, w, 23);
                        g.DrawString(bilgi, font, lacivert, sol + 10, 75);
                        g.DrawRectangle(yesil, sol, 83, w, 22);
                        int x = sol;
                        for (int j = 0; j < Baslik.Length; j++)
                        {
                            g.DrawString(Baslik[j], vurgu, XBrushes.White, x + 5, 98);
                            x += Genislik[j];
                        }
                        int y = 105;
                        for (; i < liste.Count; i++)
                        {
                            var r = liste[i];
                            var m = r.Mac;
                            var metin = new[] { m.Id.ToString(), m.Tarih.ToString("dd.MM.yyyy"), r.Saat,
                                r.Saha, r.Musteri, r.Durum, m.Krampon.ToString(), m.Eldiven.ToString(), m.ToplamUcret.ToString("N2") };
                            var hucreler = metin.Select((t, j) => Satirlar(g, font, t, Genislik[j] - 10)).ToArray();
                            var yukseklik = 10 + 12 * hucreler.Max(h => h.Count);
                            if (y + yukseklik > 525)
                            {
                                if (y == 105) throw new InvalidOperationException("Tek kayıt sayfaya sığmıyor.");
                                break;
                            }
                            if (i % 2 == 1) g.DrawRectangle(gri, sol, y, w, yukseklik);
                            x = sol;
                            for (int j = 0; j < hucreler.Length; j++)
                            {
                                var renk = j == 5 && r.Durum == "Askıda" ? XBrushes.DarkRed : lacivert;
                                int satir = y + 14;
                                foreach (string t in hucreler[j])
                                {
                                    double ofset = j == 8 ? Genislik[j] - 6 - g.MeasureString(t, font).Width : 5;
                                    g.DrawString(t, font, renk, x + ofset, satir);
                                    satir += 12;
                                }
                                x += Genislik[j];
                            }
                            y += yukseklik;
                        }
                        if (i == liste.Count)
                        {
                            g.DrawRectangle(acik, sol, y, w, 24);
                            g.DrawString("Rezervasyon bedeli (TL)    /    Askıdaki maçlar hariç    /    Test ödemeleri", vurgu, lacivert, sol + 6, y + 16);
                            g.DrawString(toplam.ToString("N2"), vurgu, lacivert, new XRect(sol, y, w - 6, 24), XStringFormats.CenterRight);
                        }
                        g.DrawString("Sayfa " + belge.PageCount, font, lacivert, sol + w - 55, 570);
                    }
                }
                belge.Save(yol);
            }
        }

        private static List<string> Satirlar(XGraphics g, XFont font, string metin, int genislik)
        {
            var sonuc = new List<string>();
            var kalan = (metin ?? "").Replace('\n', ' ').Replace('\r', ' ').Trim();
            while (kalan.Length > 0)
            {
                int n = kalan.Length;
                while (n > 1 && g.MeasureString(kalan.Substring(0, n), font).Width > genislik) n--;
                if (n < kalan.Length && kalan.LastIndexOf(' ', n) > 0) n = kalan.LastIndexOf(' ', n);
                sonuc.Add(kalan.Substring(0, n));
                kalan = kalan.Substring(n).TrimStart();
            }
            return sonuc;
        }
    }
}
