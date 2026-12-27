using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private NavigationPage grafikSayfasi;
        private DateTime grafikAyi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private LabelControl ayBasligi, tutarOzeti, dolulukOzeti;
        private Series tutarlar, doluluklar;

        private void GrafikleriKur()
        {
            grafikSayfasi = SayfaEkle("Grafikler");
            var alan = Arayuz.Duzen(1, 2);
            Arayuz.SabitSatir(alan, 76);
            Arayuz.EsnekSatir(alan);
            SayfaDuzeni(grafikSayfasi).Controls.Add(alan);
            var ust = Arayuz.Duzen(6, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var boyut in new[] { 55, 145, 55, 105, 90 })
                ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, boyut));
            ust.Controls.Add(Etiket("Rezervasyon analizi", true));
            ust.Controls.Add(Dugme("‹", () => GrafikleriYenile(grafikAyi.AddMonths(-1))));
            ayBasligi = Arayuz.Etiket("", Arayuz.Vurgu);
            ayBasligi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            ust.Controls.Add(ayBasligi);
            ust.Controls.Add(Dugme("›", () => GrafikleriYenile(grafikAyi.AddMonths(1))));
            ust.Controls.Add(Dugme("Bu ay", () => GrafikleriYenile(DateTime.Today)));
            ust.Controls.Add(Dugme("Yenile", () => SayfayaGit(grafikSayfasi), true));
            var kart = Arayuz.KartOlustur(ust, new Padding(18, 8, 12, 8));
            kart.Margin = new Padding(0, 0, 0, 12);
            alan.Controls.Add(kart);

            var grafikler = Arayuz.Duzen(2, 1);
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            alan.Controls.Add(grafikler);
            var sol = GrafikKarti("Aylık rezervasyon tutarı", "Son 6 ay  ·  Tahsilat bilgisi içermez.",
                "{V:C2}", out tutarlar, out tutarOzeti);
            sol.Margin = new Padding(0, 0, 12, 0);
            grafikler.Controls.Add(sol);
            grafikler.Controls.Add(GrafikKarti("Saha doluluğu", "Aktif sahalar  ·  Günlük kapasite 24 saat.",
                "{V:N2} %", out doluluklar, out dolulukOzeti));
        }

        private static Control GrafikKarti(string baslik, string bilgi, string bicim, out Series seri, out LabelControl ozet)
        {
            var alan = Arayuz.Duzen(1, 4);
            Arayuz.SabitSatir(alan, 40);
            Arayuz.SabitSatir(alan, 33);
            Arayuz.EsnekSatir(alan);
            Arayuz.SabitSatir(alan, 35);
            alan.Controls.Add(Etiket(baslik, true));
            ozet = Arayuz.Etiket("", Arayuz.Vurgu, Arayuz.Mavi);
            alan.Controls.Add(ozet);
            var grafik = new ChartControl { Dock = DockStyle.Fill, AccessibleName = baslik };
            grafik.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
            grafik.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
            seri = new Series(baslik, ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
            seri.Label.TextPattern = bicim;
            seri.CrosshairLabelPattern = bicim;
            seri.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            grafik.Series.Add(seri);
            var eksen = (XYDiagram)grafik.Diagram;
            eksen.AxisX.Tickmarks.Visible = false;
            eksen.AxisY.Label.TextPattern = "{V:N2}";
            var gorunum = seri.View;
            Tema.Bagla(grafik, "grafik", () =>
            {
                grafik.BackColor = eksen.DefaultPane.BackColor = Tema.Yuzey(Arayuz.Panel);
                eksen.AxisX.Label.TextColor = eksen.AxisY.Label.TextColor = Tema.Yazi(Arayuz.Soluk);
                gorunum.Color = Tema.Yuzey(Arayuz.Mavi);
            });
            alan.Controls.Add(grafik);
            alan.Controls.Add(Etiket(bilgi));
            return Arayuz.KartOlustur(alan, new Padding(15, 10, 15, 8));
        }

        private void GrafikleriYenile(DateTime tarih)
        {
            grafikAyi = new DateTime(tarih.Year, tarih.Month, 1);
            ayBasligi.Text = grafikAyi.ToString("MMMM yyyy");
            var ilkAy = grafikAyi.AddMonths(-5);
            var bitis = grafikAyi.AddMonths(1);
            var maclar = tumMaclar.Where(m => !m.Kayit.Askida && m.Tarih >= ilkAy && m.Tarih < bitis).ToList();
            tutarlar.Points.Clear();
            for (int i = 0; i < 6; i++)
            {
                var ay = ilkAy.AddMonths(i);
                var toplam = maclar.Where(m => m.Tarih >= ay && m.Tarih < ay.AddMonths(1)).Sum(m => m.Toplam);
                tutarlar.Points.Add(new SeriesPoint(ay.ToString("MMM yy"), (double)toplam));
            }
            var secili = maclar.Where(m => m.Tarih >= grafikAyi).ToList();
            tutarOzeti.Text = $"{grafikAyi:MMMM}  ·  {secili.Count} maç  ·  {secili.Sum(m => m.Toplam):C2}";
            var saatler = secili.ToLookup(m => m.Kayit.SahaId, m => (m.Kayit.Bitis - m.Kayit.Baslangic).TotalHours);
            var kapasite = (bitis - grafikAyi).TotalHours;
            doluluklar.Points.Clear();
            double dolu = 0;
            foreach (var saha in guncelSahalar.Values.Where(s => s.Aktif).OrderBy(s => s.Ad))
            {
                var saat = saatler[saha.Id].Sum();
                dolu += saat;
                doluluklar.Points.Add(new SeriesPoint(saha.Ad, 100 * saat / kapasite));
            }
            dolulukOzeti.Text = doluluklar.Points.Count == 0 ? "Aktif saha yok" :
                $"{grafikAyi:MMMM}  ·  {dolu:N0} / {kapasite * doluluklar.Points.Count:N0} saat dolu";
        }
    }
}
