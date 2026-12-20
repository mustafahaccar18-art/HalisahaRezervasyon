using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private readonly LookUpEdit sahaSec = new LookUpEdit();
        private readonly LookUpEdit musteriSec = new LookUpEdit();
        private readonly DateEdit macTarihi = new DateEdit();
        private readonly ComboBoxEdit baslangic = new ComboBoxEdit();
        private readonly TextEdit bitis = new TextEdit();
        private readonly SpinEdit krampon = new SpinEdit();
        private readonly SpinEdit eldiven = new SpinEdit();
        private readonly LabelControl fiyatTutari = Arayuz.Etiket("—", Arayuz.Baslik, Arayuz.Mavi);
        private Dictionary<int, Saha> guncelSahalar = new Dictionary<int, Saha>();
        private Dictionary<int, Musteri> guncelMusteriler = new Dictionary<int, Musteri>();
        private GridView rezervasyonTablosu;
        private LabelControl rezervasyonBasligi;
        private int? seciliRezervasyon;
        private readonly ComboBoxEdit macFiltresi = new ComboBoxEdit();
        private List<RezervasyonSatiri> tumMaclar = new List<RezervasyonSatiri>();
        private DateTime sonListeTarihi;

        private void RezervasyonYonetiminiKur()
        {
            rezervasyonGirisSayfasi = SayfaEkle("Rezervasyonlar");
            var sayfa = SayfaDuzeni(rezervasyonGirisSayfasi, 357);
            var panel = FormPaneli(103);
            rezervasyonBasligi = Etiket("Yeni rezervasyon", true);
            FormSatiri(panel, null, rezervasyonBasligi, 42);
            LookupHazirla(sahaSec, nameof(Saha.SecimAdi), "Saha seçin");
            LookupHazirla(musteriSec, nameof(Musteri.AdSoyad), "Müşteri seçin");
            TarihHazirla(macTarihi);
            for (var saat = 0; saat < 24; saat++)
                baslangic.Properties.Items.Add(SaatMetni(TimeSpan.FromHours(saat)));
            baslangic.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            bitis.Properties.ReadOnly = true;
            bitis.TabStop = false;
            baslangic.EditValueChanged += (sender, e) =>
                bitis.Text = SaatDene(baslangic.Text, false, out var ilk)
                    ? SaatMetni(ilk + RezervasyonService.MacSuresi) : string.Empty;
            SpinHazirla(krampon, 0, Rezervasyon.AzamiEkipmanAdedi, 1);
            SpinHazirla(eldiven, 0, Rezervasyon.AzamiEkipmanAdedi, 1);
            FormSatiri(panel, "Saha", sahaSec, 40);
            FormSatiri(panel, "Müşteri", musteriSec, 40);
            FormSatiri(panel, "Tarih", macTarihi, 40);
            FormSatiri(panel, "Başlangıç", baslangic, 40);
            FormSatiri(panel, "Bitiş (1 saat)", bitis, 40);
            FormSatiri(panel, "Krampon adedi", krampon, 40);
            FormSatiri(panel, "Eldiven adedi", eldiven, 40);
            FormSatiri(panel, "Ön izleme", fiyatTutari, 44);
            FormIslemleri(panel, () => RezervasyonKaydet(null),
                () => RezervasyonKaydet(SecimGerekli(seciliRezervasyon, "rezervasyon")),
                RezervasyonSil, RezervasyonFormunuTemizle, "İptal et");
            FormuYerlestir(sayfa, panel);

            macFiltresi.Properties.Items.AddRange(new[] { "Aktif maçlar", "Tamamlananlar", "Tüm maçlar", "Askıdakiler" });
            macFiltresi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            macFiltresi.SelectedIndex = 0;
            macFiltresi.Dock = DockStyle.Fill;
            rezervasyonTablosu = ListePaneli(sayfa, "Rezervasyonlar", 1, ekIslem: macFiltresi, altIslem: RaporAraclari());
            macFiltresi.SelectedIndexChanged += (sender, e) => IslemYap(() => MacListeleriniGuncelle(DateTime.Now));
            RezervasyonSutunlariniEkle(rezervasyonTablosu, true);
            rezervasyonTablosu.RowClick += (sender, e) => IslemYap(() =>
            {
                if (rezervasyonTablosu.GetRow(e.RowHandle) is RezervasyonSatiri satir)
                    RezervasyonuFormaYukle(satir.Kayit);
            });

            foreach (var alan in new BaseEdit[] { sahaSec, musteriSec, macTarihi, baslangic, bitis, krampon, eldiven })
                alan.EditValueChanged += (sender, e) => IslemYap(FiyatOnizlemesiniYenile);
        }

        private Control RaporAraclari()
        {
            var panel = Arayuz.Duzen(3, 1);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            panel.Controls.Add(Etiket("Filtrelenen listeyi kaydet"), 0, 0);
            panel.Controls.Add(Dugme("Excel raporu", () => RaporKaydet(false)), 1, 0);
            panel.Controls.Add(Dugme("PDF raporu", () => RaporKaydet(true)), 2, 0);
            return panel;
        }

        private void RaporKaydet(bool pdf)
        {
            AdminGerekli();
            var satirlar = Enumerable.Range(0, rezervasyonTablosu.DataRowCount)
                .Select(i => rezervasyonTablosu.GetRow(i)).OfType<RezervasyonSatiri>()
                .Select(x => new RaporSatiri(x.Kayit, x.Saha, x.Musteri, x.Saatler, x.Durum)).ToList();
            if (satirlar.Count == 0) throw new InvalidOperationException("Rapora eklenecek maç bulunamadı.");
            using (var secim = new SaveFileDialog
            {
                Filter = pdf ? "PDF belgesi|*.pdf" : "Excel çalışma kitabı|*.xlsx",
                FileName = $"Rezervasyonlar-{DateTime.Now:yyyyMMdd-HHmm}",
                AddExtension = true, OverwritePrompt = true
            })
            {
                if (secim.ShowDialog(this) != DialogResult.OK) return;
                var uzanti = pdf ? ".pdf" : ".xlsx";
                if (!string.Equals(System.IO.Path.GetExtension(secim.FileName), uzanti, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Dosya uzantısı " + uzanti + " olmalıdır.");
                RaporService.Kaydet(secim.FileName, macFiltresi.Text, satirlar, pdf);
                DurumYaz("Rapor kaydedildi · " + secim.FileName);
            }
        }

        private static void SpinHazirla(SpinEdit alan, int min, int max, int artis)
        {
            alan.Properties.IsFloatValue = false;
            alan.Properties.MinValue = min;
            alan.Properties.MaxValue = max;
            alan.Properties.Increment = artis;
            alan.Value = min;
        }

        private static void RezervasyonSutunlariniEkle(GridView tablo, bool ekipmanGoster, bool yaklasan = false)
        {
            var tarihSutunu = Sutun(tablo, nameof(RezervasyonSatiri.Tarih), "Tarih", "dd.MM.yyyy");
            tarihSutunu.SortOrder = yaklasan ? ColumnSortOrder.Ascending : ColumnSortOrder.Descending;
            Sutun(tablo, nameof(RezervasyonSatiri.Saha), "Saha", ozet: SummaryItemType.Count, ozetBicimi: "{0} maç");
            Sutun(tablo, nameof(RezervasyonSatiri.Musteri), "Müşteri");
            Sutun(tablo, nameof(RezervasyonSatiri.Saatler), "Saat");
            Sutun(tablo, nameof(RezervasyonSatiri.Durum), "Durum");
            if (ekipmanGoster)
                Sutun(tablo, nameof(RezervasyonSatiri.Ekipman), "Ekipman");
            Sutun(tablo, nameof(RezervasyonSatiri.Toplam), "Tutar", "c2", SummaryItemType.Sum, "{0:c2}");
        }

        private void ListeleriYenile()
        {
            AdminGerekli();
            var maclar = rezervasyonService.Listele();
            var sahaListesi = sahalar.Listele();
            var musteriListesi = musteriler.Listele();
            guncelSahalar = sahaListesi.ToDictionary(s => s.Id);
            guncelMusteriler = musteriListesi.ToDictionary(m => m.Id);
            tumMaclar = maclar.Select(r => new RezervasyonSatiri(r,
                guncelSahalar.TryGetValue(r.SahaId, out var saha) ? saha.Ad : $"Saha #{r.SahaId}", saha?.Aktif == true,
                guncelMusteriler.TryGetValue(r.MusteriId, out var musteri) ? musteri.AdSoyad : $"Müşteri #{r.MusteriId}")).ToList();

            LookupYukle(sahaSec, sahaListesi, guncelSahalar);
            LookupYukle(musteriSec, musteriListesi, guncelMusteriler);
            IzgarayiDoldur(sahaTablosu, sahaListesi);
            MusteriTablosunuDoldur(musteriListesi);
            MacListeleriniGuncelle(DateTime.Now);
            FiyatOnizlemesiniYenile();
        }

        private void MacListeleriniGuncelle(DateTime simdi)
        {
            sonListeTarihi = simdi.Date;
            foreach (var mac in tumMaclar)
                mac.Durum = mac.DurumHesapla(simdi);
            var filtre = macFiltresi.SelectedIndex;
            var liste = tumMaclar.Where(r => filtre == 3 ? r.Kayit.Askida :
                filtre == 2 || (filtre == 1 ? r.Tamamlandi : !r.Tamamlandi && !r.Kayit.Askida));
            var satirlar = (filtre == 0 ? liste.OrderBy(r => r.Tarih).ThenBy(r => r.Kayit.Baslangic)
                : liste.OrderByDescending(r => r.Tarih).ThenByDescending(r => r.Kayit.Baslangic)).ToList();
            if (seciliRezervasyon.HasValue && !satirlar.Any(r => r.Kayit.Id == seciliRezervasyon))
                RezervasyonFormunuTemizle();
            rezervasyonTablosu.Columns[nameof(RezervasyonSatiri.Tarih)].SortOrder =
                filtre == 0 ? ColumnSortOrder.Ascending : ColumnSortOrder.Descending;
            IzgarayiDoldur(rezervasyonTablosu, satirlar);
            DashboardGuncelle(tumMaclar.Where(r => !r.Kayit.Askida).ToList(), guncelSahalar.Values.Count(s => s.Aktif), simdi);
        }

        private static void LookupHazirla(LookUpEdit kontrol, string gorunumAlani, string bosMetin)
        {
            kontrol.Properties.ValueMember = nameof(BaseEntity.Id);
            kontrol.Properties.DisplayMember = gorunumAlani;
            kontrol.Properties.NullText = bosMetin;
            kontrol.Properties.ShowHeader = false;
            kontrol.Properties.ShowFooter = false;
            kontrol.Properties.Columns.Add(new LookUpColumnInfo(gorunumAlani));
        }

        private static void LookupYukle<T>(LookUpEdit kontrol, List<T> veri, Dictionary<int, T> kayitlar)
        {
            var secim = kontrol.EditValue;
            kontrol.Properties.DataSource = veri;
            kontrol.EditValue = secim is int id && kayitlar.ContainsKey(id) ? secim : null;
        }

        private static void TarihHazirla(DateEdit kontrol)
        {
            kontrol.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            kontrol.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            kontrol.Properties.Mask.EditMask = "dd.MM.yyyy";
        }

        private static DateTime TarihOku(DateEdit kontrol)
            => kontrol.EditValue is DateTime tarih ? tarih.Date : throw new ArgumentException("Geçerli bir tarih seçin.");

        private static string SaatMetni(TimeSpan saat) => $"{(int)saat.TotalHours:D2}:{saat.Minutes:D2}";

        private static bool SaatDene(string metin, bool bitisSaati, out TimeSpan saat)
        {
            if (bitisSaati && metin.Trim() == "24:00")
            {
                saat = TimeSpan.FromDays(1);
                return true;
            }
            return TimeSpan.TryParseExact(metin.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out saat);
        }

        private static TimeSpan SaatOku(string metin, bool bitisSaati)
            => SaatDene(metin, bitisSaati, out var saat) ? saat :
                throw new ArgumentException("Listeden tam saat seçin. Örnek: 18:00.");

        private decimal? onizlenenTutar;

        private void FiyatOnizlemesiniYenile()
        {
            decimal? fiyat = null;
            if (sahaSec.EditValue is int sahaId && musteriSec.EditValue is int musteriId &&
                macTarihi.EditValue is DateTime &&
                SaatDene(baslangic.Text, false, out var ilk) && SaatDene(bitis.Text, true, out var son) && son > ilk)
            {
                // Seçim listeleri açıkken başka oturumda tarife veya abonelik değişebilir.
                var saha = sahalar.Bul(sahaId);
                var musteri = musteriler.Bul(musteriId);
                if (saha?.Aktif == true && musteri != null)
                    fiyat = Ucretlendirme.Hesapla(saha, musteri, ilk, son, (int)krampon.Value, (int)eldiven.Value);
            }
            onizlenenTutar = fiyat;
            fiyatTutari.Text = fiyat?.ToString("C2") ?? "—";
        }

        private void RezervasyonKaydet(int? id)
        {
            AdminGerekli();
            var kayit = rezervasyonService.Hazirla(sahaSec.EditValue is int sahaId ? sahaId : 0,
                musteriSec.EditValue is int musteriId ? musteriId : 0, TarihOku(macTarihi),
                SaatOku(baslangic.Text, false), SaatOku(bitis.Text, true), (int)krampon.Value, (int)eldiven.Value);
            if (onizlenenTutar != kayit.ToplamUcret)
            {
                FiyatOnizlemesiniYenile();
                throw new InvalidOperationException("Ücret değişti. Güncel ön izlemeyi kontrol edip tekrar kaydedin.");
            }
            rezervasyonService.Kaydet(kayit, id);
            VeriDegisti(id.HasValue ? "Rezervasyon güncellendi." : "Rezervasyon eklendi.", RezervasyonFormunuTemizle);
        }

        private void RezervasyonSil()
        {
            AdminGerekli();
            var id = SecimGerekli(seciliRezervasyon, "rezervasyon");
            var mac = tumMaclar.Single(r => r.Kayit.Id == id);
            var uyari = mac.Tamamlandi ? "Tamamlanmış maçın kaydı silinecek." :
                "Rezervasyon iptal edilecek ve müşteriye uygulama içi bildirim gönderilecek.";
            if (XtraMessageBox.Show(this, $"{mac.Saha} · {mac.Tarih:dd.MM.yyyy} · {mac.Saatler}\n{uyari}\nDevam edilsin mi?",
                "Rezervasyon #" + id, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            rezervasyonService.Sil(id);
            VeriDegisti(mac.Tamamlandi ? "Geçmiş kayıt silindi." : "Rezervasyon iptal edildi.", RezervasyonFormunuTemizle);
        }

        private void VeriDegisti(string mesaj, Action formuTemizle)
        {
            formuTemizle();
            OnerileriTemizle();
            ListeleriYenile();
            DurumYaz(mesaj);
        }

        private void RezervasyonuFormaYukle(Rezervasyon kayit)
        {
            seciliRezervasyon = kayit.Id;
            rezervasyonBasligi.Text = $"Rezervasyon #{kayit.Id}";
            sahaSec.EditValue = kayit.SahaId;
            musteriSec.EditValue = kayit.MusteriId;
            macTarihi.DateTime = kayit.Tarih;
            baslangic.SelectedIndex = kayit.Baslangic.Minutes == 0 && kayit.Bitis - kayit.Baslangic == RezervasyonService.MacSuresi
                ? kayit.Baslangic.Hours : -1;
            krampon.Value = kayit.Krampon;
            eldiven.Value = kayit.Eldiven;
            FiyatOnizlemesiniYenile();
            DurumYaz($"Kayıtlı ücret  {kayit.ToplamUcret:C2}");
        }

        private void RezervasyonFormunuTemizle()
        {
            seciliRezervasyon = null;
            rezervasyonBasligi.Text = "Yeni rezervasyon";
            sahaSec.EditValue = musteriSec.EditValue = null;
            macTarihi.DateTime = DateTime.Today;
            baslangic.SelectedIndex = 19;
            krampon.Value = eldiven.Value = 0;
            FiyatOnizlemesiniYenile();
        }

        private sealed class RezervasyonSatiri
        {
            public RezervasyonSatiri(Rezervasyon kayit, string saha, bool aktif, string musteri)
            {
                Kayit = kayit;
                Saha = saha;
                SahaAktif = aktif;
                Musteri = musteri;
            }

            public Rezervasyon Kayit { get; }
            public string Saha { get; }
            public bool SahaAktif { get; }
            public string Musteri { get; }
            public DateTime Tarih => Kayit.Tarih;
            public string Durum { get; set; }
            public bool Tamamlandi => Durum == "Tamamlandı";
            public string DurumHesapla(DateTime simdi) => Kayit.Askida ? "Askıda" : Tarih.Add(Kayit.Bitis) <= simdi ? "Tamamlandı"
                : !SahaAktif ? "Askıda" : Tarih.Add(Kayit.Baslangic) <= simdi ? "Devam ediyor" : "Yaklaşan";
            public string Saatler => $"{SaatMetni(Kayit.Baslangic)}–{SaatMetni(Kayit.Bitis)}";
            public string Ekipman => string.Join(" · ", new[]
            {
                Kayit.Krampon > 0 ? $"{Kayit.Krampon} krampon" : null,
                Kayit.Eldiven > 0 ? $"{Kayit.Eldiven} eldiven" : null
            }.Where(metin => metin != null));
            public decimal Toplam => Kayit.ToplamUcret;
        }
    }
}
