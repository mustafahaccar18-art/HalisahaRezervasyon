using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace HalisahaRezervasyon
{
    internal sealed class OdemeFormu : XtraForm
    {
        private readonly TextEdit kartSahibi = new TextEdit();
        private readonly TextEdit kartNumarasi = new TextEdit();
        private readonly TextEdit sonKullanma = new TextEdit();
        private readonly TextEdit guvenlikKodu = new TextEdit();
        private readonly SimpleButton onay = new YuvarlakDugme { Text = "Test ödemesini onayla" };
        private bool testKartiHazir;

        public OdemeFormu(string saha, DateTime tarih, string saatler, decimal tutar, bool abonelik = false)
        {
            Text = abonelik ? "Abonelik · test ödeme" : "Rezervasyon · test ödeme";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(760, 465);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            MaximizeBox = MinimizeBox = false;
            Tema.ArkaPlan(this, Arayuz.Zemin);

            var govde = Arayuz.Duzen(2, 1);
            govde.Padding = new Padding(15);
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
            Controls.Add(govde);

            var kart = Arayuz.Duzen(1, 8);
            Arayuz.SabitSatir(kart, 47);
            Arayuz.SabitSatir(kart, 48);
            Arayuz.SabitSatir(kart, 62);
            Arayuz.SabitSatir(kart, 62);
            Arayuz.SabitSatir(kart, 62);
            Arayuz.SabitSatir(kart, 43);
            Arayuz.SabitSatir(kart, 44);
            Arayuz.EsnekSatir(kart);
            kart.Controls.Add(Arayuz.Etiket("Kart bilgileri", Arayuz.Baslik, Arayuz.Koyu), 0, 0);
            var bilgilendirme = Arayuz.Etiket("Yalnızca test kartı kullanılabilir. Para çekilmez.", Arayuz.Govde, Arayuz.Soluk);
            bilgilendirme.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            kart.Controls.Add(bilgilendirme, 0, 1);

            kart.Controls.Add(Alan("Kart sahibi", kartSahibi, "Test kartı seçilmedi"), 0, 2);
            kart.Controls.Add(Alan("Kart numarası", kartNumarasi, "••••  ••••  ••••  ••••"), 0, 3);
            var detay = Arayuz.Duzen(2, 1);
            detay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            detay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            detay.Controls.Add(Alan("Son kullanma", sonKullanma, "AA / YY"), 0, 0);
            detay.Controls.Add(Alan("Güvenlik kodu", guvenlikKodu, "•••"), 1, 0);
            guvenlikKodu.Properties.UseSystemPasswordChar = true;
            kart.Controls.Add(detay, 0, 4);

            var doldur = new YuvarlakDugme { Text = "Test kartını yükle", Dock = DockStyle.Fill, Margin = new Padding(3) };
            Arayuz.DugmeBicimle(doldur, Arayuz.AcikMavi, Arayuz.Koyu);
            doldur.Click += (sender, e) => TestKartiniYukle();
            kart.Controls.Add(doldur, 0, 5);
            onay.Dock = DockStyle.Fill;
            onay.Enabled = false;
            onay.Click += (sender, e) =>
            {
                if (testKartiHazir)
                    DialogResult = DialogResult.OK;
            };
            Arayuz.DugmeBicimle(onay, Arayuz.Mavi, Color.White);
            Tema.Bagla(onay, "pasif", () => Arayuz.RenkAyarla(onay.AppearanceDisabled, Arayuz.AcikMavi, Arayuz.Soluk));
            kart.Controls.Add(onay, 0, 6);
            AcceptButton = onay;
            var odemeKarti = Arayuz.KartOlustur(kart, new Padding(14, 10, 14, 10));
            odemeKarti.Margin = new Padding(0, 0, 12, 0);
            govde.Controls.Add(odemeKarti, 0, 0);

            var ozet = Arayuz.Duzen(1, 5);
            Arayuz.SabitSatir(ozet, 30);
            Arayuz.SabitSatir(ozet, 86);
            Arayuz.SabitSatir(ozet, 24);
            Arayuz.SabitSatir(ozet, 57);
            Arayuz.EsnekSatir(ozet);
            ozet.Controls.Add(Arayuz.Etiket(abonelik ? "ABONELİK ÖZETİ" : "REZERVASYON ÖZETİ", Arayuz.Kucuk, Arayuz.Lime), 0, 0);
            var secim = Arayuz.Etiket($"{saha.Replace("&", "&&")}\n{tarih:dd.MM.yyyy}\n{saatler}", Arayuz.Vurgu, Color.White);
            secim.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozet.Controls.Add(secim, 0, 1);
            ozet.Controls.Add(Arayuz.Etiket("Test tutarı", Arayuz.Vurgu, Arayuz.AcikMetin), 0, 2);
            ozet.Controls.Add(Arayuz.Etiket(tutar.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), Arayuz.Baslik, Arayuz.Lime), 0, 3);
            var vazgec = new YuvarlakDugme
            {
                Text = abonelik ? "Paketlere dön" : "Rezervasyona dön", DialogResult = DialogResult.Cancel, Dock = DockStyle.Bottom, Height = 38
            };
            Arayuz.DugmeBicimle(vazgec, Arayuz.AcikMavi, Arayuz.Koyu);
            ozet.Controls.Add(vazgec, 0, 4);
            CancelButton = vazgec;
            govde.Controls.Add(Arayuz.KartOlustur(ozet, new Padding(15, 13, 15, 13), Arayuz.Gece), 1, 0);
        }

        private static TableLayoutPanel Alan(string baslik, TextEdit alan, string ipucu)
        {
            var satir = Arayuz.Duzen(1, 2);
            satir.Padding = new Padding(3, 0, 4, 1);
            Arayuz.SabitSatir(satir, 22);
            Arayuz.EsnekSatir(satir);
            satir.Controls.Add(Arayuz.Etiket(baslik, Arayuz.Kucuk, Arayuz.Koyu), 0, 0);
            alan.Properties.ReadOnly = true;
            alan.Properties.NullValuePrompt = ipucu;
            alan.Dock = DockStyle.Fill;
            satir.Controls.Add(Arayuz.Alan(alan), 0, 1);
            return satir;
        }

        private void TestKartiniYukle()
        {
            kartSahibi.Text = "TEST KARTI";
            kartNumarasi.Text = "••••  ••••  ••••  4242";
            sonKullanma.Text = DateTime.Today.AddYears(2).ToString("MM / yy");
            guvenlikKodu.Text = "000";
            testKartiHazir = true;
            onay.Enabled = true;
            onay.Focus();
        }
    }
}
