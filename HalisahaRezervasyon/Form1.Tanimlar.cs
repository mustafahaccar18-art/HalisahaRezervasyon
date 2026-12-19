using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private readonly TextEdit sahaAdi = new TextEdit();
        private readonly TextEdit sahaUcreti = new TextEdit();
        private readonly ComboBoxEdit sahaTuru = new ComboBoxEdit();
        private readonly ComboBoxEdit hizmetDurumu = new ComboBoxEdit();
        private readonly TextEdit musteriAdi = new TextEdit();
        private readonly TextEdit musteriTelefonu = new TextEdit();
        private readonly CheckEdit abonelik = new CheckEdit { Text = "Abone müşteri · %15 indirim" };
        private LabelControl sahaBasligi;
        private LabelControl musteriBasligi;
        private GridView sahaTablosu;
        private GridView musteriTablosu;
        private int? seciliSaha;
        private int? seciliMusteri;
        private DevExpress.XtraBars.Navigation.NavigationPage musteriYonetimi;
        private int bekleyenTalep;
        private SimpleButton talebiKapat;

        private void MusteriTablosunuDoldur(System.Collections.Generic.List<Musteri> liste)
        {
            bekleyenIdler = liste.Where(m => m.SifreTalebi).Select(m => m.Id).OrderBy(id => id).ToArray();
            bekleyenTalep = bekleyenIdler.Length;
            AdminSayaciniYenile();
            menuOgeleri[musteriYonetimi].Text = bekleyenTalep == 0 ? "Müşteri Yönetimi" : $"Müşteri Yönetimi ({bekleyenTalep})";
            IzgarayiDoldur(musteriTablosu, liste.OrderByDescending(m => m.SifreTalebi).ToList());
            talebiKapat.Enabled = liste.Any(m => m.Id == seciliMusteri && m.SifreTalebi);
        }

        private void SahaSayfasiniKur()
        {
            var sekme = SayfaDuzeni(SayfaEkle("Saha Yönetimi"), 345);
            var panel = FormPaneli();
            sahaBasligi = Etiket("Yeni saha", true);
            sahaTuru.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            sahaTuru.Properties.Items.AddRange(new object[] { "Üstü açık", "Üstü kapalı" });
            hizmetDurumu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            hizmetDurumu.Properties.Items.AddRange(new object[] { "Aktif", "Bakımda", "Hizmet dışı" });
            sahaTuru.ToolTip = "Saha türü yalnızca oluşturulurken seçilir.";
            sahaAdi.Properties.MaxLength = 120;
            sahaUcreti.Properties.MaxLength = 14;
            FormSatiri(panel, null, sahaBasligi, 42);
            FormSatiri(panel, "Saha adı", sahaAdi, 43);
            FormSatiri(panel, "Tür", sahaTuru, 43);
            FormSatiri(panel, "Durum", hizmetDurumu, 43);
            FormSatiri(panel, "Saatlik TL", sahaUcreti, 43);
            FormIslemleri(panel, () => SahaKaydet(null),
                () => SahaKaydet(SecimGerekli(seciliSaha, "saha")), SahaSil, SahaFormunuTemizle);
            FormuYerlestir(sekme, panel);

            sahaTablosu = ListePaneli(sekme, "Kayıtlı sahalar", 1);
            Sutun(sahaTablosu, nameof(Saha.Ad), "Saha adı", ozet: SummaryItemType.Count, ozetBicimi: "{0} saha");
            Sutun(sahaTablosu, nameof(Saha.Tur), "Tür");
            Sutun(sahaTablosu, nameof(Saha.Hizmet), "Hizmet durumu");
            Sutun(sahaTablosu, nameof(Saha.SaatlikUcret), "Saatlik ücret", "c2");
            sahaTablosu.RowClick += (sender, e) => IslemYap(() =>
            {
                if (!(sahaTablosu.GetRow(e.RowHandle) is Saha kayit))
                    return;

                seciliSaha = kayit.Id;
                sahaBasligi.Text = $"Saha #{kayit.Id}";
                sahaAdi.Text = kayit.Ad;
                sahaTuru.SelectedIndex = kayit.Kapali ? 1 : 0;
                sahaTuru.Properties.ReadOnly = true;
                hizmetDurumu.SelectedIndex = (int)kayit.Durum;
                sahaUcreti.Text = kayit.SaatlikUcret.ToString("0.00", CultureInfo.CurrentCulture);
            });
        }

        private void MusteriSayfasiniKur()
        {
            musteriYonetimi = SayfaEkle("Müşteri Yönetimi");
            var sekme = SayfaDuzeni(musteriYonetimi, 345);
            var panel = FormPaneli();
            musteriBasligi = Etiket("Yeni müşteri", true);
            musteriAdi.Properties.MaxLength = 120;
            musteriTelefonu.Properties.MaxLength = 40;
            FormSatiri(panel, null, musteriBasligi, 42);
            FormSatiri(panel, "Ad soyad", musteriAdi, 43);
            musteriTelefonu.Properties.NullValuePrompt = "05xx xxx xx xx";
            FormSatiri(panel, "Telefon *", musteriTelefonu, 43);
            FormSatiri(panel, null, abonelik, 32);
            FormSatiri(panel, null, Dugme("Geçici şifre ver", () =>
            {
                AdminGerekli();
                var id = SecimGerekli(seciliMusteri, "müşteri");
                if (GeciciSifrePenceresi(this, id, false))
                    VeriDegisti("Geçici şifre oluşturuldu.", MusteriFormunuTemizle);
            }), 46);
            talebiKapat = Dugme("Talebi kapat", () =>
            {
                AdminGerekli();
                var id = SecimGerekli(seciliMusteri, "müşteri");
                if (TalebiKapatmayiOnayla(this, id))
                    VeriDegisti("Talep kapatıldı.", MusteriFormunuTemizle);
            });
            FormSatiri(panel, null, talebiKapat, 46);
            FormIslemleri(panel, () => MusteriKaydet(null),
                () => MusteriKaydet(SecimGerekli(seciliMusteri, "müşteri")), MusteriSil, MusteriFormunuTemizle);
            FormuYerlestir(sekme, panel);

            musteriTablosu = ListePaneli(sekme, "Kayıtlı müşteriler", 1);
            Sutun(musteriTablosu, nameof(Musteri.AdSoyad), "Ad soyad", ozet: SummaryItemType.Count, ozetBicimi: "{0} müşteri");
            Sutun(musteriTablosu, nameof(Musteri.KayitliTelefon), "Kayıtlı telefon");
            Sutun(musteriTablosu, nameof(Musteri.Abone), "Abonelik");
            Sutun(musteriTablosu, nameof(Musteri.ParolaDurumu), "Hesap durumu");
            musteriTablosu.RowClick += (sender, e) => IslemYap(() =>
            {
                if (!(musteriTablosu.GetRow(e.RowHandle) is Musteri kayit))
                    return;

                seciliMusteri = kayit.Id;
                talebiKapat.Enabled = kayit.SifreTalebi;
                DurumYaz(kayit.SifreTalebi ? $"{kayit.AdSoyad} • {kayit.KayitliTelefon} • Şifremi unuttum. Geçici şifre rica ediyorum." : kayit.AdSoyad);
                musteriBasligi.Text = $"Müşteri #{kayit.Id}";
                musteriAdi.Text = kayit.AdSoyad;
                musteriTelefonu.Text = kayit.Telefon;
                abonelik.Checked = kayit.Abone;
            });
        }

        private void SahaKaydet(int? id)
        {
            AdminGerekli();
            if (!decimal.TryParse(sahaUcreti.Text.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.CurrentCulture, out var ucret))
                throw new ArgumentException("Saatlik ücreti TL olarak girin. Örnek: 850,50.");

            var kayit = sahaTuru.SelectedIndex == 1
                ? (Saha)new KapaliSaha(sahaAdi.Text, ucret)
                : new AcikSaha(sahaAdi.Text, ucret);
            if (hizmetDurumu.SelectedIndex < 0) throw new ArgumentException("Hizmet durumunu seçin.");
            kayit.Durum = (HizmetDurumu)hizmetDurumu.SelectedIndex;
            if (id.HasValue)
            {
                var onceki = sahalar.Bul(id.Value) ?? throw new InvalidOperationException("Saha bulunamadı.");
                if (onceki.Durum != kayit.Durum)
                {
                    var simdi = DateTime.Now;
                    var maclar = rezervasyonService.Listele().Where(r => r.SahaId == id.Value &&
                        r.Tarih.Add(kayit.Aktif ? r.Baslangic : r.Bitis) > simdi).OrderBy(r => r.Tarih.Add(r.Baslangic)).ToList();
                    if (maclar.Count > 0)
                    {
                        var saatler = string.Join("\n", maclar.Take(6).Select(r =>
                            $"#{r.Id}   {r.Tarih:dd.MM.yyyy}   {SaatMetni(r.Baslangic)}–{SaatMetni(r.Bitis)}"));
                        var sonuc = kayit.Aktif ? "Henüz başlamamış maçlar yeniden geçerli olacak." :
                            "Bu maçlar askıya alınacak. Rezervasyonlar → Askıdakiler listesinden başka sahaya taşıyabilir veya iptal edebilirsiniz.";
                        if (XtraMessageBox.Show(this,
                            $"{kayit.SecimAdi}\nEtkilenen maç sayısı: {maclar.Count}\n{saatler}\n\n{sonuc}\nMüşterilere uygulama içi bildirim gönderilsin ve durum değişsin mi?",
                            "Saha durumu değişiyor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    }
                }
            }
            Kaydet(sahalar, kayit, id);
            VeriDegisti(id.HasValue ? "Saha güncellendi." : "Saha eklendi.", SahaFormunuTemizle);
        }

        private void MusteriKaydet(int? id)
        {
            AdminGerekli();
            var kayit = abonelik.Checked
                ? new AboneMusteri(musteriAdi.Text, musteriTelefonu.Text)
                : new Musteri(musteriAdi.Text, musteriTelefonu.Text);
            Kaydet(musteriler, kayit, id);
            VeriDegisti(id.HasValue ? "Müşteri güncellendi." : "Müşteri eklendi.", MusteriFormunuTemizle);
        }

        private static void Kaydet<T>(Interfaces.IRepository<T> repository, T kayit, int? id) where T : BaseEntity
        {
            if (id.HasValue)
            {
                kayit.Id = id.Value;
                repository.Guncelle(kayit);
            }
            else
            {
                repository.Ekle(kayit);
            }
        }

        private void SahaSil()
        {
            AdminGerekli();
            var id = SecimGerekli(seciliSaha, "saha");
            if (!SilmeyiOnayla("saha"))
                return;

            sahalar.Sil(id);
            VeriDegisti("Saha silindi.", SahaFormunuTemizle);
        }

        private void MusteriSil()
        {
            AdminGerekli();
            var id = SecimGerekli(seciliMusteri, "müşteri");
            if (!SilmeyiOnayla("müşteri"))
                return;

            musteriler.Sil(id);
            VeriDegisti("Müşteri silindi.", MusteriFormunuTemizle);
        }

        private void SahaFormunuTemizle()
        {
            seciliSaha = null;
            sahaBasligi.Text = "Yeni saha";
            sahaAdi.Text = string.Empty;
            sahaUcreti.Text = string.Empty;
            sahaTuru.Properties.ReadOnly = false;
            sahaTuru.SelectedIndex = 0;
            hizmetDurumu.SelectedIndex = 0;
        }

        private void MusteriFormunuTemizle()
        {
            seciliMusteri = null;
            talebiKapat.Enabled = false;
            musteriBasligi.Text = "Yeni müşteri";
            musteriAdi.Text = string.Empty;
            musteriTelefonu.Text = string.Empty;
            abonelik.Checked = false;
        }
    }
}
