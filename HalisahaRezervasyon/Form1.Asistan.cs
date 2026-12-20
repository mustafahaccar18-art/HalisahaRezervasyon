using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private const string YerelSaglayici = "Yerel asistan";
        private readonly DateEdit oneriTarihi = new DateEdit();
        private readonly ComboBoxEdit saglayici = new ComboBoxEdit();
        private readonly MemoEdit soru = new MemoEdit();
        private readonly MemoEdit cevap = new MemoEdit { Dock = DockStyle.Fill };
        private LabelControl oneriOzeti;
        private LabelControl asistanDurumu;
        private GridView oneriTablosu;
        private CancellationTokenSource etkinIstek;
        private SimpleButton soruDugmesi;

        private void AsistanSayfasiniKur()
        {
            var sekme = SayfaDuzeni(SayfaEkle("Yapay Zeka Asistanı"), 450);
            sekme.ColumnStyles[0].SizeType = SizeType.Percent;
            sekme.ColumnStyles[0].Width = 41;
            sekme.ColumnStyles[1].Width = 59;

            var oneriler = Arayuz.Duzen(1, 4);
            Arayuz.SabitSatir(oneriler, 48);
            Arayuz.SabitSatir(oneriler, 42);
            Arayuz.SabitSatir(oneriler, 74);
            Arayuz.EsnekSatir(oneriler);
            oneriler.Controls.Add(Etiket("Saha ve saat önerileri", true), 0, 0);
            var filtre = Arayuz.Duzen(3, 1);
            filtre.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 133));
            filtre.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 139));
            filtre.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            TarihHazirla(oneriTarihi);
            oneriTarihi.DateTime = DateTime.Today;
            oneriTarihi.Dock = DockStyle.Fill;
            filtre.Controls.Add(Arayuz.Alan(oneriTarihi), 0, 0);
            filtre.Controls.Add(Dugme("Saatleri öner", OnerileriGetir), 1, 0);
            oneriler.Controls.Add(filtre, 0, 1);
            oneriOzeti = Etiket("Bir tarih seçip önerileri alın.");
            oneriOzeti.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            oneriler.Controls.Add(oneriOzeti, 0, 2);
            oneriTablosu = TabloOlustur();
            Sutun(oneriTablosu, nameof(OneriSatiri.Saha), "Saha", ozet: SummaryItemType.Count, ozetBicimi: "{0} öneri");
            Sutun(oneriTablosu, nameof(OneriSatiri.Saat), "Saat");
            Sutun(oneriTablosu, nameof(OneriSatiri.Ucret), "Saha bedeli", "c2");
            Sutun(oneriTablosu, nameof(OneriSatiri.Yogunluk), "Tahmini doluluk");
            oneriTablosu.DoubleClick += (sender, e) => IslemYap(() =>
            {
                var grid = oneriTablosu.GridControl;
                var hit = oneriTablosu.CalcHitInfo(grid.PointToClient(Cursor.Position));
                if (hit.InRow && oneriTablosu.GetRow(hit.RowHandle) is OneriSatiri satir)
                    OneriyiFormaAktar(satir.Oneri);
            });
            oneriler.Controls.Add(oneriTablosu.GridControl, 0, 3);
            FormuYerlestir(sekme, oneriler);
            oneriTarihi.EditValueChanged += (sender, e) => IslemYap(() =>
            {
                yerelAsistan.TarihBaglaminiTemizle();
                OnerileriTemizle();
            });
            SohbetiKur(sekme);
            OnerileriGetir();
        }

        private void SohbetiKur(TableLayoutPanel sekme)
        {
            var sohbet = Arayuz.Duzen(1, 5);
            Arayuz.SabitSatir(sohbet, 46);
            Arayuz.SabitSatir(sohbet, 39);
            Arayuz.EsnekSatir(sohbet);
            Arayuz.SabitSatir(sohbet, 75);
            Arayuz.SabitSatir(sohbet, 34);

            var ust = Arayuz.Duzen(2, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
            ust.Controls.Add(Etiket("Rezervasyon asistanı", true), 0, 0);
            saglayici.Properties.Items.Add(YerelSaglayici);
            foreach (var ad in asistan.YapilandirilanSaglayicilar())
                saglayici.Properties.Items.Add(ad);
            saglayici.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            saglayici.SelectedIndex = 0;
            saglayici.Dock = DockStyle.Fill;
            ust.Controls.Add(Arayuz.Alan(saglayici), 1, 0);
            sohbet.Controls.Add(ust, 0, 0);

            var ornekler = Arayuz.Duzen(3, 1);
            for (var i = 0; i < 3; i++)
                ornekler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3));
            var sorular = new[] { "Yarın 19:00 müsait mi?", "Saha fiyatları", "Saati nasıl değiştiririm?" };
            for (var i = 0; i < sorular.Length; i++)
            {
                var ornek = sorular[i];
                ornekler.Controls.Add(Dugme(ornek, () => { soru.Text = ornek; SoruSor(this, EventArgs.Empty); }), i, 0);
            }
            sohbet.Controls.Add(ornekler, 0, 1);

            soru.Properties.ScrollBars = ScrollBars.None;
            cevap.Properties.ReadOnly = true;
            cevap.Text = "Asistan  ·  Merhaba. Müsait saatleri, saha ücretlerini ve rezervasyon kurallarını sorabilirsiniz.";
            sohbet.Controls.Add(Arayuz.Alan(cevap), 0, 2);

            var gonder = Arayuz.Duzen(2, 1);
            gonder.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            gonder.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            soru.Dock = DockStyle.Fill;
            soru.Properties.MaxLength = 3000;
            soru.Properties.NullValuePrompt = "Sorunuzu yazın…";
            soru.KeyDown += (sender, e) =>
            {
                if (e.KeyCode != Keys.Enter || e.Shift)
                    return;
                e.SuppressKeyPress = true;
                SoruSor(sender, EventArgs.Empty);
            };
            gonder.Controls.Add(Arayuz.Alan(soru), 0, 0);
            soruDugmesi = new YuvarlakDugme { Text = "Gönder", Dock = DockStyle.Fill, Margin = new Padding(4) };
            Arayuz.DugmeBicimle(soruDugmesi, Arayuz.Mavi, Color.White);
            soruDugmesi.Click += SoruSor;
            gonder.Controls.Add(soruDugmesi, 1, 0);
            sohbet.Controls.Add(gonder, 0, 3);

            asistanDurumu = Etiket("Yerel asistan · Uygulamanın güncel verilerini kullanır");
            saglayici.SelectedIndexChanged += (sender, e) => asistanDurumu.Text =
                saglayici.Text == YerelSaglayici ? "Yerel asistan · Uygulamanın güncel verilerini kullanır" :
                "Çevrimiçi modda yalnızca yazdığınız soru sağlayıcıya gider.";
            sohbet.Controls.Add(asistanDurumu, 0, 4);
            sekme.Controls.Add(Arayuz.KartOlustur(sohbet, new Padding(15, 9, 15, 10)), 1, 0);
            FormClosed += (sender, e) => etkinIstek?.Cancel();
        }

        private int oneriIstegi;

        private void OnerileriTemizle()
        {
            oneriIstegi++;
            oneriTablosu.GridControl.DataSource = null;
            oneriOzeti.Text = "Bir tarih seçip önerileri alın.";
        }

        private async void OnerileriGetir()
        {
            OnerileriTemizle();
            var istek = oneriIstegi;
            OneriRaporu rapor;
            try
            {
                var tarih = TarihOku(oneriTarihi);
                oneriOzeti.Text = "Müsait saatler hesaplanıyor…";
                rapor = await System.Threading.Tasks.Task.Run(() => oneriService.TahminEt(tarih));
            }
            catch (Exception hata)
            {
                if (!IsDisposed && istek == oneriIstegi)
                {
                    OnerileriTemizle();
                    Program.HataGoster(this, hata);
                }
                return;
            }
            if (IsDisposed || istek != oneriIstegi) return;
            var yogun = rapor.YogunSaatler.Count == 0 ? "Yoğunluk tahmini için geçmiş kayıt yok." :
                "Tahmini yoğun saatler  " + string.Join(", ", rapor.YogunSaatler.Select(SaatMetni));
            var sonuc = rapor.Sahalar.Count == 0 ? "Müsait bir saat bulunamadı." : "Öneriyi forma aktarmak için çift tıklayın.";
            oneriOzeti.Text = $"{yogun}\n{(rapor.ModelKullanildi ? "ML.NET" : "İstatistik")} · {rapor.GecmisMacSayisi} geçmiş maç\n{sonuc}";
            IzgarayiDoldur(oneriTablosu, rapor.Sahalar.Select(o => new OneriSatiri(o)).ToList());
        }

        private void OneriyiFormaAktar(SahaOnerisi oneri)
        {
            rezervasyonService.AktifSaha(oneri.Saha.Id);
            if (AktifKullanici.AdminMi)
            {
                RezervasyonFormunuTemizle();
                sahaSec.EditValue = oneri.Saha.Id;
                macTarihi.DateTime = TarihOku(oneriTarihi);
                baslangic.Text = SaatMetni(oneri.Baslangic);
                FiyatOnizlemesiniYenile();
            }
            else
            {
                musteriSahaSecimi.EditValue = oneri.Saha.Id;
                musteriTarihSecimi.DateTime = TarihOku(oneriTarihi);
                ikinciYari = oneri.Baslangic >= TimeSpan.FromHours(12);
                secilenSaat = oneri.Baslangic;
            }
            SayfayaGit(rezervasyonGirisSayfasi);
            DurumYaz("Öneri rezervasyon ekranına aktarıldı.");
        }

        private async void SoruSor(object sender, EventArgs e)
        {
            if (etkinIstek != null)
                return;

            var metin = soru.Text.Trim();
            if (metin.Length == 0)
            {
                asistanDurumu.Text = "Önce bir soru yazın.";
                return;
            }
            var secim = saglayici.Text;
            using (var kaynak = new CancellationTokenSource())
            {
                etkinIstek = kaynak;
                soruDugmesi.Enabled = saglayici.Enabled = false;
                SohbeteEkle("Siz", metin);
                soru.Text = string.Empty;
                asistanDurumu.Text = "Yanıt hazırlanıyor…";
                try
                {
                    var yanit = secim == YerelSaglayici
                        ? yerelAsistan.Yanitla(metin, oneriTarihi.EditValue is DateTime secili ? secili : DateTime.Today)
                        : await asistan.SorAsync(secim, metin, kaynak.Token);
                    if (!IsDisposed)
                    {
                        SohbeteEkle("Asistan", yanit);
                        asistanDurumu.Text = secim == YerelSaglayici ? "Yerel yanıt" : $"{secim} yanıtı";
                    }
                }
                catch (Exception hata)
                {
                    if (!IsDisposed && !kaynak.IsCancellationRequested)
                    {
                        SohbeteEkle("Asistan", hata is OperationCanceledException ?
                            "Yanıt zaman aşımına uğradı. Tekrar deneyin veya Yerel asistanı seçin." : hata.Message);
                        asistanDurumu.Text = "Yanıt alınamadı.";
                    }
                }
                finally
                {
                    etkinIstek = null;
                    if (!IsDisposed)
                    {
                        soruDugmesi.Enabled = saglayici.Enabled = true;
                        soru.Focus();
                    }
                }
            }
        }

        private void SohbeteEkle(string rol, string metin)
        {
            cevap.Text += $"{Environment.NewLine}{Environment.NewLine}{rol}  ·  {metin}";
            cevap.SelectionStart = cevap.Text.Length;
            cevap.SelectionLength = 0;
        }

        private sealed class OneriSatiri
        {
            public OneriSatiri(SahaOnerisi oneri) => Oneri = oneri;
            public SahaOnerisi Oneri { get; }
            public string Saha => Oneri.Saha.Ad;
            public string Saat => $"{SaatMetni(Oneri.Baslangic)}–{SaatMetni(Oneri.Bitis)}";
            public decimal Ucret => Oneri.Ucret;
            public string Yogunluk => Oneri.Yogunluk.ToString("P1");
        }
    }
}
