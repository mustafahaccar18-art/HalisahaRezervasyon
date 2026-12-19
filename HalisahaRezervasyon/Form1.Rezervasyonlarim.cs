using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private NavigationPage kendiRezervasyonSayfasi;
        private GridView kendiRezervasyonTablosu;
        private SimpleButton rezervasyonTasi;
        private SimpleButton rezervasyonIptal;

        private void RezervasyonlarimSayfasiniKur()
        {
            kendiRezervasyonSayfasi = SayfaEkle("Rezervasyonlarım");
            var sayfa = SayfaDuzeni(kendiRezervasyonSayfasi);
            var yerlesim = Arayuz.Duzen(1, 3);
            Arayuz.SabitSatir(yerlesim, 49);
            Arayuz.SabitSatir(yerlesim, 34);
            Arayuz.EsnekSatir(yerlesim);

            var baslik = Arayuz.Duzen(4, 1);
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 93));
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            baslik.Controls.Add(Arayuz.Etiket("Rezervasyonlarım", Arayuz.Baslik, Arayuz.Koyu), 0, 0);
            baslik.Controls.Add(Dugme("Yenile", MusteriListesiniYenile), 1, 0);
            rezervasyonTasi = Dugme("Başka saate taşı", RezervasyonTasimaEkraniniAc, true);
            rezervasyonIptal = Dugme("İptal et", KendiRezervasyonunuIptalEt, silme: true);
            baslik.Controls.Add(rezervasyonTasi, 2, 0);
            baslik.Controls.Add(rezervasyonIptal, 3, 0);
            yerlesim.Controls.Add(baslik, 0, 0);
            yerlesim.Controls.Add(Etiket($"Rezervasyonunuzu maçtan {RezervasyonService.DegisiklikSiniriSaat} saat öncesine kadar değiştirebilirsiniz."), 0, 1);

            kendiRezervasyonTablosu = TabloOlustur();
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Tarih), "Tarih", "dd.MM.yyyy");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Saha), "Saha", ozet: SummaryItemType.Count, ozetBicimi: "{0} rezervasyon");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Saatler), "Saat");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Krampon), "Krampon");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Eldiven), "Eldiven");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Tutar), "Tutar", "c2");
            Sutun(kendiRezervasyonTablosu, nameof(MusteriRezervasyonSatiri.Durum), "Durum");
            kendiRezervasyonTablosu.FocusedRowChanged += (sender, e) => MusteriIslemleriniDurumaGoreAyarla();
            yerlesim.Controls.Add(AramaliTablo(kendiRezervasyonTablosu), 0, 2);
            FormuYerlestir(sayfa, yerlesim);
            MusteriIslemleriniDurumaGoreAyarla();
        }

        private void MusteriListesiniYenile()
        {
            var sahaAdlari = sahalar.Listele().ToDictionary(s => s.Id);
            var satirlar = rezervasyonService.Rezervasyonlarim()
                .Select(r => new MusteriRezervasyonSatiri(r, sahaAdlari.TryGetValue(r.SahaId, out var saha) ? saha : null))
                .ToList();
            IzgarayiDoldur(kendiRezervasyonTablosu, satirlar);
            MusteriIslemleriniDurumaGoreAyarla();
        }

        private void MusteriIslemleriniDurumaGoreAyarla()
        {
            var secili = kendiRezervasyonTablosu.GetFocusedRow() as MusteriRezervasyonSatiri;
            var uygun = secili != null && RezervasyonService.Degistirilebilir(secili.Kayit, DateTime.Now);
            rezervasyonIptal.Enabled = uygun;
            rezervasyonTasi.Enabled = uygun && secili.SahaAktif && secili.Kayit.Bitis - secili.Kayit.Baslangic == RezervasyonService.MacSuresi;
            rezervasyonTasi.ToolTip = "Yalnızca bir saatlik maçlar tam saate taşınabilir.";
        }

        private MusteriRezervasyonSatiri KendiRezervasyonSeciminiOku()
            => kendiRezervasyonTablosu.GetFocusedRow() as MusteriRezervasyonSatiri
                ?? throw new InvalidOperationException("Önce bir rezervasyon seçin.");

        private void KendiRezervasyonunuIptalEt()
        {
            var secili = KendiRezervasyonSeciminiOku();
            var soru = $"{secili.Saha} için {secili.Tarih:dd.MM.yyyy} günü {secili.Saatler} rezervasyonu iptal edilsin mi?";
            if (XtraMessageBox.Show(this, soru, "Rezervasyon iptali", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                rezervasyonService.KendiRezervasyonunuIptalEt(secili.Kayit);
                DurumYaz("Rezervasyon iptal edildi. Saat yeniden müsait.");
            }
            finally
            {
                MusteriListesiniYenile();
            }
        }

        private void RezervasyonTasimaEkraniniAc()
        {
            var secili = KendiRezervasyonSeciminiOku();
            using (var pencere = new XtraForm
            {
                Text = "Rezervasyonu taşı", StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, ClientSize = new Size(545, 286),
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false,
                AutoScaleMode = AutoScaleMode.Dpi
            })
            {
                Tema.ArkaPlan(pencere, Arayuz.Zemin);
                var panel = FormPaneli(115);
                var yeniTarih = new DateEdit();
                TarihHazirla(yeniTarih);
                yeniTarih.Properties.MinValue = DateTime.Today;
                yeniTarih.DateTime = secili.Tarih;
                var yeniSaat = new ComboBoxEdit();
                yeniSaat.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                yeniSaat.Properties.NullText = "Müsait başlangıç saati seçin";
                var ozet = Etiket($"{secili.Saha.Replace("&", "&&")}  ·  {secili.Tarih:dd.MM.yyyy}  ·  {secili.Saatler}", true);
                var bilgi = Etiket("Saha, süre, ekipman ve kayıtlı tutar korunur.");
                var uyari = Etiket(string.Empty);
                uyari.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                Arayuz.EtiketRengi(uyari, Arayuz.Mercan);
                FormSatiri(panel, null, ozet, 44);
                FormSatiri(panel, null, bilgi, 31);
                FormSatiri(panel, "Yeni tarih", yeniTarih, 41);
                FormSatiri(panel, "Yeni saat", yeniSaat, 41);
                FormSatiri(panel, null, uyari, 49);
                var ayak = Arayuz.Duzen(2, 1);
                ayak.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                ayak.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                var kaydet = new YuvarlakDugme { Text = "Saati değiştir", Dock = DockStyle.Fill, Margin = new Padding(3) };
                Arayuz.DugmeBicimle(kaydet, Arayuz.Mavi, Color.White);
                var geri = Dugme("Vazgeç", () => pencere.DialogResult = DialogResult.Cancel);
                ayak.Controls.Add(geri, 0, 0);
                ayak.Controls.Add(kaydet, 1, 0);
                FormSatiri(panel, null, ayak, 42);
                panel.RowCount++;
                Arayuz.EsnekSatir(panel);
                pencere.AcceptButton = kaydet;
                pencere.CancelButton = geri;
                pencere.Controls.Add(Arayuz.KartOlustur(panel, new Padding(15, 7, 15, 10)));

                void SaatleriDoldur()
                {
                    yeniSaat.Properties.Items.Clear();
                    yeniSaat.EditValue = null;
                    kaydet.Enabled = false;
                    try
                    {
                        var tarih = TarihOku(yeniTarih);
                        var suAn = DateTime.Now;
                        var saatler = rezervasyonService.TasimaSaatleri(secili.Kayit, tarih)
                            .Where(s => s.Value && tarih.Add(s.Key) > suAn &&
                                (tarih != secili.Tarih || s.Key != secili.Kayit.Baslangic))
                            .Select(s => SaatMetni(s.Key)).ToArray();
                        yeniSaat.Properties.Items.AddRange(saatler);
                        uyari.Text = saatler.Length == 0 ? "Bu tarih için müsait başlangıç saati yok." : string.Empty;
                    }
                    catch (Exception hata)
                    {
                        uyari.Text = hata.Message;
                    }
                }

                yeniTarih.EditValueChanged += (sender, e) => SaatleriDoldur();
                yeniSaat.SelectedIndexChanged += (sender, e) => kaydet.Enabled = yeniSaat.SelectedIndex >= 0;
                kaydet.Click += (sender, e) =>
                {
                    try
                    {
                        rezervasyonService.KendiRezervasyonunuTasi(secili.Kayit, TarihOku(yeniTarih), SaatOku(yeniSaat.Text, false));
                        pencere.DialogResult = DialogResult.OK;
                    }
                    catch (Exception hata)
                    {
                        SaatleriDoldur();
                        uyari.Text = hata.Message.Contains("REZERVASYON_CAKISMASI") ?
                            "Seçilen saat artık dolu. Başka bir saat seçin." : hata.Message;
                    }
                };
                SaatleriDoldur();
                if (pencere.ShowDialog(this) == DialogResult.OK)
                {
                    MusteriListesiniYenile();
                    DurumYaz("Rezervasyon yeni saate taşındı.");
                }
            }
        }

        private sealed class MusteriRezervasyonSatiri
        {
            public MusteriRezervasyonSatiri(Rezervasyon kayit, Saha saha)
            {
                Kayit = kayit;
                Saha = saha?.Ad ?? $"Saha #{kayit.SahaId}";
                Hizmet = saha?.Hizmet;
                SahaAktif = saha?.Aktif == true;
            }

            public Rezervasyon Kayit { get; }
            public string Saha { get; }
            public bool SahaAktif { get; }
            public string Hizmet { get; }
            public DateTime Tarih => Kayit.Tarih;
            public string Saatler => $"{SaatMetni(Kayit.Baslangic)}–{SaatMetni(Kayit.Bitis)}";
            public int Krampon => Kayit.Krampon;
            public int Eldiven => Kayit.Eldiven;
            public decimal Tutar => Kayit.ToplamUcret;
            public string Durum
            {
                get
                {
                    var simdi = DateTime.Now;
                    if (Kayit.Askida) return SahaAktif ? "Askıda · Tesisle görüşün" : "Askıda · " + Hizmet;
                    if (Tarih.Add(Kayit.Bitis) <= simdi)
                        return "Tamamlandı";
                    if (Tarih.Add(Kayit.Baslangic) <= simdi)
                        return "Devam ediyor";
                    return RezervasyonService.Degistirilebilir(Kayit, simdi) ? "Değiştirilebilir" : "Değişiklik süresi doldu";
                }
            }
        }
    }
}
