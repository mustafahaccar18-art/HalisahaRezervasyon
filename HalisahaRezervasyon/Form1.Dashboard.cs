using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private readonly LabelControl toplamMac = Arayuz.Etiket("0", Arayuz.Buyuk, Arayuz.Mavi);
        private readonly LabelControl rezervasyonTutari = Arayuz.Etiket("0", Arayuz.Buyuk, Arayuz.Koyu);
        private readonly LabelControl aktifSahaSayisi = Arayuz.Etiket("0", Arayuz.Buyuk, Arayuz.Koyu);
        private readonly LabelControl populerSaat = Arayuz.Etiket("—", Arayuz.Buyuk, Arayuz.Koyu);
        private readonly LabelControl bugununMaclari = Arayuz.Etiket(string.Empty, Arayuz.Govde, Arayuz.AcikMetin);
        private readonly SaatGrafigi saatGrafigi = new SaatGrafigi();
        private GridView dashboardTablosu;

        private void DashboardKur()
        {
            var sayfa = SayfaEkle("Genel Bakış");
            var panel = Arayuz.Duzen(1, 3);
            panel.Padding = new Padding(19, 15, 19, 12);
            Tema.ArkaPlan(panel, Arayuz.Zemin);
            Arayuz.SabitSatir(panel, 112);
            Arayuz.SabitSatir(panel, 117);
            Arayuz.EsnekSatir(panel);
            sayfa.Controls.Add(panel);

            var ust = Arayuz.Duzen(3, 2);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 188));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
            var saha = new SahaDeseni();
            ust.Controls.Add(saha, 1, 0);
            ust.SetRowSpan(saha, 2);
            Arayuz.SabitSatir(ust, 43);
            Arayuz.EsnekSatir(ust);
            ust.Controls.Add(Arayuz.Etiket("Genel bakış", Arayuz.Baslik, Color.White), 0, 0);
            ust.Controls.Add(bugununMaclari, 0, 1);
            var ac = Dugme("Rezervasyonları aç", () =>
            {
                macFiltresi.SelectedIndex = tumMaclar.Any(r => r.Kayit.Askida) ? 3 : 0;
                SayfayaGit(rezervasyonGirisSayfasi);
            });
            ac.Margin = new Padding(0, 9, 0, 9);
            Arayuz.DugmeBicimle(ac, Arayuz.Lime, Arayuz.Koyu);
            ust.Controls.Add(ac, 2, 0);
            ust.SetRowSpan(ac, 2);
            var ustKart = Arayuz.KartOlustur(ust, new Padding(21, 9, 19, 10), Arayuz.Gece);
            ustKart.Margin = new Padding(0, 0, 0, 12);
            panel.Controls.Add(ustKart, 0, 0);

            var kartlar = Arayuz.Duzen(4, 1);
            kartlar.Margin = new Padding(0, 0, 0, 12);
            for (var i = 0; i < 4; i++)
                kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kartlar.Controls.Add(OzetKarti("Toplam rezervasyon", toplamMac, Arayuz.AcikMavi), 0, 0);
            kartlar.Controls.Add(OzetKarti("Toplam rezervasyon tutarı", rezervasyonTutari, Arayuz.CiroKarti), 1, 0);
            kartlar.Controls.Add(OzetKarti("Aktif saha sayısı", aktifSahaSayisi, Arayuz.SahaKarti), 2, 0);
            kartlar.Controls.Add(OzetKarti("En popüler saat", populerSaat, Arayuz.SaatKarti), 3, 0);
            kartlar.GetControlFromPosition(3, 0).Margin = Padding.Empty;
            panel.Controls.Add(kartlar, 0, 1);

            var alt = Arayuz.Duzen(2, 1);
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 272));
            panel.Controls.Add(alt, 0, 2);
            dashboardTablosu = ListePaneli(alt, "Yaklaşan maçlar", 0);
            RezervasyonSutunlariniEkle(dashboardTablosu, false, true);
            var grafikPaneli = Arayuz.Duzen(1, 3);
            Arayuz.SabitSatir(grafikPaneli, 34);
            Arayuz.SabitSatir(grafikPaneli, 23);
            Arayuz.EsnekSatir(grafikPaneli);
            grafikPaneli.Controls.Add(Etiket("En yoğun saatler", true), 0, 0);
            grafikPaneli.Controls.Add(Arayuz.Etiket("Son 30 gün", Arayuz.Kucuk, Arayuz.Soluk), 0, 1);
            grafikPaneli.Controls.Add(saatGrafigi, 0, 2);
            var grafikKarti = Arayuz.KartOlustur(grafikPaneli, new Padding(14, 9, 13, 13));
            grafikKarti.Margin = new Padding(12, 0, 0, 0);
            alt.Controls.Add(grafikKarti, 1, 0);
        }

        private static Kart OzetKarti(string baslik, LabelControl deger, Color renk)
        {
            var icerik = Arayuz.Duzen(1, 2);
            Arayuz.SabitSatir(icerik, 25);
            Arayuz.EsnekSatir(icerik);
            icerik.Controls.Add(Arayuz.Etiket(baslik, Arayuz.Vurgu, Arayuz.Soluk), 0, 0);
            icerik.Controls.Add(deger, 0, 1);
            var kart = Arayuz.KartOlustur(icerik, new Padding(13, 9, 10, 9), renk);
            kart.Margin = new Padding(0, 0, 10, 0);
            return kart;
        }

        private void DashboardGuncelle(List<RezervasyonSatiri> satirlar, int sahaSayisi, DateTime simdi)
        {
            var askida = tumMaclar.Count(r => r.Kayit.Askida);
            bugununMaclari.Text = $"{simdi:d MMMM yyyy, dddd}  ·  Bugün {satirlar.Count(r => r.Tarih == simdi.Date)} maç" +
                (askida == 0 ? "" : $"  ·  {askida} maç askıda");
            toplamMac.Text = satirlar.Count.ToString("N0");
            rezervasyonTutari.Text = satirlar.Sum(r => r.Toplam).ToString("C2");
            aktifSahaSayisi.Text = sahaSayisi.ToString("N0");
            var yogunSaat = satirlar.GroupBy(r => r.Kayit.Baslangic.Hours)
                .OrderByDescending(grup => grup.Count()).ThenBy(grup => grup.Key).FirstOrDefault();
            populerSaat.Text = yogunSaat == null ? "—" : $"{yogunSaat.Key:D2}:00";
            IzgarayiDoldur(dashboardTablosu, satirlar
                .Where(r => r.SahaAktif && r.Tarih.Add(r.Kayit.Baslangic) > simdi)
                .OrderBy(r => r.Tarih).ThenBy(r => r.Kayit.Baslangic).ToList());
            saatGrafigi.Guncelle(satirlar.Where(r => r.Tarih >= simdi.Date.AddDays(-29) && r.Tarih <= simdi.Date)
                .GroupBy(r => r.Kayit.Baslangic.Hours)
                .Select(g => new KeyValuePair<int, int>(g.Key, g.Count()))
                .OrderByDescending(g => g.Value).ThenBy(g => g.Key).Take(6).ToList());
        }
    }

    internal sealed class SaatGrafigi : Control
    {
        private List<KeyValuePair<int, int>> saatler = new List<KeyValuePair<int, int>>();

        public SaatGrafigi()
        {
            Dock = DockStyle.Fill;
            Margin = new Padding(0, 7, 0, 0);
            Tema.ArkaPlan(this, Arayuz.Panel);
            Tema.Bagla(this, nameof(SaatGrafigi), Invalidate);
            AccessibleName = "Son 30 günün en yoğun saatleri";
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        public void Guncelle(List<KeyValuePair<int, int>> veri)
        {
            saatler = veri;
            AccessibleDescription = string.Join(", ", veri.Select(saat => $"{saat.Key:D2}:00, {saat.Value} maç"));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (saatler.Count == 0)
            {
                TextRenderer.DrawText(e.Graphics, "Bu dönemde rezervasyon yok.", Arayuz.Kucuk, ClientRectangle, Tema.Yazi(Arayuz.Soluk),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
                return;
            }

            var barGenisligi = ClientSize.Width - 80 * DeviceDpi / 96;
            var satirYuksekligi = Math.Min(42 * DeviceDpi / 96, ClientSize.Height / saatler.Count);
            if (barGenisligi <= 0 || satirYuksekligi < 13)
                return;
            var grafikSol = 53 * DeviceDpi / 96;

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var arka = new Pen(Tema.Yuzey(Arayuz.AcikMavi), 8))
            using (var on = new Pen(Tema.Yuzey(Arayuz.Mavi), 8))
            {
                arka.StartCap = arka.EndCap = on.StartCap = on.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                for (var i = 0; i < saatler.Count; i++)
                {
                    var y = i * satirYuksekligi;
                    var barY = y + satirYuksekligi / 2 - 4;
                    var veri = saatler[i];
                    TextRenderer.DrawText(e.Graphics, $"{veri.Key:D2}:00", Arayuz.Kucuk,
                        new Rectangle(0, y, grafikSol, satirYuksekligi), Tema.Yazi(Arayuz.Koyu), TextFormatFlags.VerticalCenter);
                    var sol = grafikSol + 4;
                    var uzunluk = Math.Max(1, barGenisligi - 8);
                    e.Graphics.DrawLine(arka, sol, barY + 4, sol + uzunluk, barY + 4);
                    e.Graphics.DrawLine(on, sol, barY + 4, sol + Math.Max(1, uzunluk * veri.Value / saatler[0].Value), barY + 4);
                    TextRenderer.DrawText(e.Graphics, veri.Value.ToString(), Arayuz.Kucuk,
                        new Rectangle(grafikSol + barGenisligi, y, ClientSize.Width - grafikSol - barGenisligi, satirYuksekligi),
                        Tema.Yazi(Arayuz.Koyu), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }
}
