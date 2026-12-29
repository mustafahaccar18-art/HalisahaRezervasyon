using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Interfaces;
using HalisahaRezervasyon.Repositories;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1 : XtraForm
    {
        private readonly KimlikService kimlik;
        private readonly IRepository<Saha> sahalar;
        private readonly IRepository<Musteri> musteriler;
        private readonly RezervasyonService rezervasyonService;
        private readonly OneriService oneriService;
        private readonly CevrimiciAsistan asistan;
        private readonly YerelAsistan yerelAsistan;
        private readonly FlowLayoutPanel musteriMenusu = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        private readonly Dictionary<NavigationPage, SimpleButton> musteriMenuOgeleri =
            new Dictionary<NavigationPage, SimpleButton>();
        private readonly NavigationFrame sayfalar = new NavigationFrame { Dock = DockStyle.Fill, AllowTransitionAnimation = DefaultBoolean.False };
        private readonly AccordionControl menu = new AccordionControl { Dock = DockStyle.Fill, AllowItemSelection = true };
        private readonly Dictionary<NavigationPage, AccordionControlElement> menuOgeleri =
            new Dictionary<NavigationPage, AccordionControlElement>();
        private readonly LabelControl durum = Arayuz.Etiket(string.Empty);
        private NavigationPage rezervasyonGirisSayfasi;

        internal Form1(SqliteDatabase database, string ayarDosyasi, Kullanici aktifKullanici)
        {
            InitializeComponent();
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AktifKullanici = aktifKullanici ?? throw new ArgumentNullException(nameof(aktifKullanici));
            if (AktifKullanici.GeciciBitisUtc.HasValue) throw new UnauthorizedAccessException("Önce parolanızı değiştirin.");
            kimlik = new KimlikService(database);
            abonelikler = new AbonelikService(database, AktifKullanici);
            sahalar = new SahaRepository(database);
            musteriler = new MusteriRepository(database);
            var rezervasyonlar = new RezervasyonRepository(database);
            rezervasyonService = new RezervasyonService(sahalar, musteriler, rezervasyonlar, AktifKullanici);
            oneriService = new OneriService(sahalar, rezervasyonlar, new KesintiRepository(database));
            asistan = new CevrimiciAsistan(ayarDosyasi);
            yerelAsistan = new YerelAsistan(sahalar, rezervasyonService, AktifKullanici);

            SuspendLayout();
            ArayuzuKur();
            if (AktifKullanici.AdminMi)
            {
                yoneticiBildirimleri = new YoneticiBildirimRepository(database, AktifKullanici);
                okunmayanMac = yoneticiBildirimleri.OkunmayanSayisi();
                DashboardKur();
                RezervasyonYonetiminiKur();
                SahaSayfasiniKur();
                MusteriSayfasiniKur();
                AsistanSayfasiniKur();
                TakvimKur();
                GrafikleriKur();
                ListeleriYenile();
                RezervasyonFormunuTemizle();
                SahaFormunuTemizle();
                MusteriFormunuTemizle();
            }
            else
            {
                MusteriRezervasyonEkraniniKur();
                RezervasyonlarimSayfasiniKur();
                AsistanSayfasiniKur();
            }
            SayfayaGit((NavigationPage)sayfalar.Pages[0]);
            ResumeLayout(true);
            DurumYaz("Hazır");
            if (!AktifKullanici.AdminMi)
            {
                AbonelikMenusunuKur();
                BildirimleriKur(database);
            }
            var saat = new Timer { Interval = 1000 };
            var son = DateTime.Now;
            int kontrol = 0;
            saat.Tick += (sender, e) =>
            {
                if (++kontrol >= 5 && Enabled)
                {
                    kontrol = 0;
                    if (!AktifKullanici.AdminMi) IslemYap(AboneligiYenile);
                    else IslemYap(() =>
                    {
                        if (sayfalar.SelectedPage == rezervasyonGirisSayfasi)
                            FiyatOnizlemesiniYenile();
                        var toplam = yoneticiBildirimleri.OkunmayanSayisi();
                        if (toplam != okunmayanMac)
                        {
                            if (toplam > okunmayanMac) DurumYaz("Yeni rezervasyon bildiriminiz var.");
                            okunmayanMac = toplam;
                            AdminSayaciniYenile();
                        }
                        if (kimlik.BekleyenMusteriIdleri(AktifKullanici).SequenceEqual(bekleyenIdler)) return;
                        MusteriTablosunuDoldur(musteriler.Listele());
                        DurumYaz($"Müşteri Yönetimi • Bekleyen şifre talebi sayısı {bekleyenTalep}");
                    });
                }
                var simdi = DateTime.Now;
                if (son.Ticks / TimeSpan.TicksPerMinute == simdi.Ticks / TimeSpan.TicksPerMinute) return;
                son = simdi;
                IslemYap(() => ZamanDegisti(simdi));
            };
            Disposed += (sender, e) => saat.Dispose();
            saat.Start();
        }

        private void ZamanDegisti(DateTime simdi)
        {
            if (AktifKullanici.AdminMi)
            {
                if (sayfalar.SelectedPage == musteriYonetimi) MusteriTablosunuDoldur(musteriler.Listele());
                if (sonListeTarihi != simdi.Date || tumMaclar.Any(r => r.Durum != r.DurumHesapla(simdi)))
                    MacListeleriniGuncelle(simdi);
            }
            else if (sayfalar.SelectedPage == kendiRezervasyonSayfasi)
            {
                kendiRezervasyonTablosu.RefreshData();
                MusteriIslemleriniDurumaGoreAyarla();
            }
            else if (sayfalar.SelectedPage == rezervasyonGirisSayfasi &&
                     musteriTarihSecimi.EditValue is DateTime tarih &&
                     musaitSaatler.Keys.Any(saat => tarih.Date.Add(saat) <= simdi))
                SaatleriYenile(true);
        }

        internal Kullanici AktifKullanici { get; }
        internal bool OturumKapatildi { get; private set; }

        private void ArayuzuKur()
        {
            var kabuk = Arayuz.Duzen(1, 3);
            Tema.ArkaPlan(kabuk, Arayuz.Zemin);
            Arayuz.SabitSatir(kabuk, 65);
            Arayuz.EsnekSatir(kabuk);
            Arayuz.SabitSatir(kabuk, 30);
            Controls.Add(kabuk);

            var ust = Arayuz.Duzen(6, 1);
            Tema.ArkaPlan(ust, Arayuz.Gece);
            ust.Padding = new Padding(22, 8, 15, 8);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AktifKullanici.AdminMi ? 170 : 248));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AktifKullanici.AdminMi ? 165 : 0));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 136));
            var marka = Arayuz.Duzen(2, 1);
            marka.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 47));
            marka.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var logo = new PictureBox { Image = Icon.ToBitmap(), Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 7, 10, 7) };
            logo.Disposed += (s, e) => logo.Image.Dispose();
            marka.Controls.Add(logo, 0, 0);
            marka.Controls.Add(Arayuz.Etiket("Halısaha", Arayuz.Bolum, Color.White), 1, 0);
            ust.Controls.Add(marka, 0, 0);
            var karsilama = $"Hoş geldiniz, {AktifKullanici.AdSoyad} ({AktifKullanici.RolAdi})";
            var hosGeldiniz = Arayuz.Etiket(karsilama.Replace("&", "&&"), Arayuz.Vurgu, Arayuz.AcikMetin);
            hosGeldiniz.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            hosGeldiniz.Margin = new Padding(6, 0, 16, 0);
            hosGeldiniz.ToolTip = karsilama;
            ust.Controls.Add(hosGeldiniz, 1, 0);
            var cikis = Dugme("Çıkış yap", () =>
            {
                OturumKapatildi = true;
                Close();
            });
            cikis.ToolTip = "Oturumu kapat";
            Arayuz.DugmeBicimle(cikis, Arayuz.Lime, Arayuz.Koyu);
            if (AktifKullanici.AdminMi)
            {
                adminBildirim = Dugme("Bildirimler", AdminBildirimleriniAc);
                adminBildirim.ToolTip = "Rezervasyon bildirimleri ve şifre talepleri";
                ust.Controls.Add(adminBildirim, 2, 0);
            }
            ust.Controls.Add(Dugme("Parolayı değiştir", () =>
            {
                using (var pencere = new ParolaFormu(kimlik, AktifKullanici))
                    if (pencere.ShowDialog(this) == DialogResult.OK)
                        DurumYaz("Parolanız değiştirildi.");
            }), 3, 0);
            ust.Controls.Add(Tema.Dugme(), 4, 0);
            ust.Controls.Add(cikis, 5, 0);
            kabuk.Controls.Add(ust, 0, 0);

            if (!AktifKullanici.AdminMi)
            {
                var musteriGovdesi = Arayuz.Duzen(1, 2);
                Arayuz.SabitSatir(musteriGovdesi, 50);
                Arayuz.EsnekSatir(musteriGovdesi);
                musteriMenusu.Padding = new Padding(17, 5, 4, 4);
                Tema.ArkaPlan(musteriMenusu, Arayuz.Panel);
                musteriGovdesi.Controls.Add(musteriMenusu, 0, 0);
                musteriGovdesi.Controls.Add(sayfalar, 0, 1);
                kabuk.Controls.Add(musteriGovdesi, 0, 1);
                durum.Padding = new Padding(22, 0, 4, 0);
                kabuk.Controls.Add(durum, 0, 2);
                return;
            }

            var govde = Arayuz.Duzen(2, 1);
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 246));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var yan = Arayuz.Duzen(1, 2);
            Tema.ArkaPlan(yan, Arayuz.Gece);
            yan.Padding = new Padding(12, 18, 12, 14);
            Arayuz.SabitSatir(yan, 48);
            Arayuz.EsnekSatir(yan);
            var menuBasligi = Arayuz.Etiket("YÖNETİM", Arayuz.Kucuk, Arayuz.Lime);
            menuBasligi.Padding = new Padding(11, 0, 0, 0);
            yan.Controls.Add(menuBasligi, 0, 0);
            Tema.ArkaPlan(menu, Arayuz.Gece);
            menu.ForeColor = Color.White;
            menu.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Hidden;
            menu.ItemHeight = 46;
            menu.CustomDrawElement += (sender, e) =>
            {
                var alan = e.ObjectInfo.HeaderBounds;
                alan.Width = menu.ClientSize.Width - alan.Left - 3;
                if (alan.Width < 50 || alan.Height < 12) return;
                var secili = menu.SelectedElement == e.Element;
                var uzerinde = alan.Contains(menu.PointToClient(Cursor.Position));
                var g = e.Graphics;
                var onceki = g.Save();
                g.TranslateTransform(alan.Left, alan.Top + 3);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var yol = GirisDugmesi.Yuvarlat(alan.Width, alan.Height - 6, alan.Height - 10))
                using (var boya = new SolidBrush(secili ? Arayuz.Lime : uzerinde ? Color.FromArgb(39, 68, 81) : Tema.Yuzey(Arayuz.Gece)))
                    g.FillPath(boya, yol);
                g.Restore(onceki);
                var renk = secili ? Arayuz.Gece : Arayuz.AcikMetin;
                var x = 36 * DeviceDpi / 96;
                const TextFormatFlags hizala = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g, (string)e.Element.Tag, Arayuz.Simge,
                    new Rectangle(alan.X + 5, alan.Y, x - 5, alan.Height), renk, hizala | TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(g, e.Element.Text, Arayuz.Kucuk,
                    new Rectangle(alan.X + x, alan.Y, alan.Width - x - 4, alan.Height), renk, hizala);
                e.Handled = true;
            };
            menu.BorderStyle = BorderStyles.NoBorder;
            yan.Controls.Add(menu, 0, 1);
            govde.Controls.Add(yan, 0, 0);
            govde.Controls.Add(sayfalar, 1, 0);
            kabuk.Controls.Add(govde, 0, 1);
            durum.Padding = new Padding(22, 0, 4, 0);
            kabuk.Controls.Add(durum, 0, 2);
        }

        private NavigationPage SayfaEkle(string ad)
        {
            var sayfa = new NavigationPage { Caption = ad };
            sayfalar.Pages.Add(sayfa);
            if (!AktifKullanici.AdminMi)
            {
                var secenek = Dugme(ad, () => SayfayaGit(sayfa));
                secenek.Dock = DockStyle.None;
                secenek.Size = new Size(196, 36);
                musteriMenuOgeleri.Add(sayfa, secenek);
                musteriMenusu.Controls.Add(secenek);
                return sayfa;
            }
            var simgeler = new[] { "\uE80F", "\uE787", "\uE809", "\uE716", "\uE8BD", "\uE8BF", "\uE9D2" };
            var menuOgesi = new AccordionControlElement { Text = ad, Style = ElementStyle.Item,
                Tag = simgeler[menu.Elements.Count] };
            menuOgesi.Click += (sender, e) => IslemYap(() => SayfayaGit(sayfa));
            menu.Elements.Add(menuOgesi);
            menuOgeleri.Add(sayfa, menuOgesi);
            Tema.Bagla(menu, "ogeler", menu.Invalidate);
            return sayfa;
        }

        private void SayfayaGit(NavigationPage sayfa)
        {
            if (!AktifKullanici.AdminMi)
            {
                if (SahaDurumlariniYenile()) OnerileriTemizle();
                if (sayfa == kendiRezervasyonSayfasi)
                    MusteriListesiniYenile();
                else if (sayfa == rezervasyonGirisSayfasi)
                    SaatleriYenile(true);
                foreach (var oge in musteriMenuOgeleri)
                {
                    var etkin = oge.Key == sayfa;
                    Arayuz.DugmeBicimle(oge.Value, etkin ? Arayuz.Mavi : Arayuz.Zemin, etkin ? Color.White : Arayuz.Koyu);
                }
            }
            if (AktifKullanici.AdminMi && sayfa == rezervasyonGirisSayfasi) FiyatOnizlemesiniYenile();
            if (AktifKullanici.AdminMi && sayfa == musteriYonetimi) MusteriTablosunuDoldur(musteriler.Listele());
            if (sayfa == takvimSayfasi || sayfa == grafikSayfasi)
            {
                ListeleriYenile();
                if (sayfa == takvimSayfasi) TakvimiYenile();
                else GrafikleriYenile(grafikAyi);
            }
            if (sayfalar.SelectedPage != sayfa)
                sayfalar.SelectedPage = sayfa;
            if (!menuOgeleri.TryGetValue(sayfa, out var secili))
                return;

            menu.SelectedElement = secili;
            menu.Invalidate();
        }

        private static TableLayoutPanel SayfaDuzeni(NavigationPage sayfa, int solGenislik = 0)
        {
            var duzen = Arayuz.Duzen(solGenislik > 0 ? 2 : 1, 1);
            Tema.ArkaPlan(duzen, Arayuz.Zemin);
            duzen.Padding = new Padding(18, 16, 18, 12);
            if (solGenislik > 0)
                duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, solGenislik));
            duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            sayfa.Controls.Add(duzen);
            return duzen;
        }

        private void AdminGerekli()
        {
            if (!AktifKullanici.AdminMi)
                throw new UnauthorizedAccessException("Bu işlem yalnızca yöneticiye açıktır.");
        }

        private void IslemYap(Action islem)
        {
            try { islem(); }
            catch (Exception exception)
            {
                DurumYaz("İşlem tamamlanamadı.");
                Program.HataGoster(this, exception);
            }
        }

        private void DurumYaz(string metin) => durum.Text = metin;

        private bool SilmeyiOnayla(string tur) =>
            XtraMessageBox.Show(this, $"Seçili {tur} silinsin mi?", "Silme onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        private static int SecimGerekli(int? id, string tur)
            => id ?? throw new InvalidOperationException($"İşlem için tablodan bir {tur} seçin.");

        private static LabelControl Etiket(string metin, bool baslik = false)
            => Arayuz.Etiket(metin, baslik ? Arayuz.Bolum : Arayuz.Govde, baslik ? Arayuz.Koyu : Arayuz.Soluk);

        private SimpleButton Dugme(string metin, Action islem, bool birincil = false, bool silme = false)
        {
            var dugme = new YuvarlakDugme { Text = metin, Dock = DockStyle.Fill, Margin = new Padding(3) };
            Arayuz.DugmeBicimle(dugme, silme ? Arayuz.Mercan : birincil ? Arayuz.Mavi : Arayuz.AcikMavi,
                birincil || silme ? Color.White : Arayuz.Koyu);
            dugme.Click += (sender, e) => IslemYap(islem);
            return dugme;
        }

        private static TableLayoutPanel FormPaneli(int sutunGenisligi = 92)
        {
            var panel = Arayuz.Duzen(2, 0);
            panel.AutoScroll = true;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, sutunGenisligi));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return panel;
        }

        private static void FormuYerlestir(TableLayoutPanel sayfa, Control form)
        {
            var kart = Arayuz.KartOlustur(form, new Padding(17, 12, 17, 16));
            if (sayfa.ColumnCount > 1)
                kart.Margin = new Padding(0, 0, 13, 0);
            sayfa.Controls.Add(kart, 0, 0);
        }

        private static void FormSatiri(TableLayoutPanel panel, string etiket, Control kontrol, int yukseklik)
        {
            var satir = panel.RowCount++;
            Arayuz.SabitSatir(panel, yukseklik);
            kontrol.Dock = DockStyle.Fill;
            if (etiket == null)
            {
                panel.Controls.Add(kontrol, 0, satir);
                panel.SetColumnSpan(kontrol, 2);
            }
            else
            {
                panel.Controls.Add(Etiket(etiket), 0, satir);
                panel.Controls.Add(Arayuz.Alan(kontrol), 1, satir);
            }
        }

        private void FormIslemleri(TableLayoutPanel form, Action ekle, Action guncelle, Action sil, Action temizle, string silMetni = "Sil")
        {
            var panel = Arayuz.Duzen(2, 2);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Arayuz.EsnekSatir(panel, 50);
            Arayuz.EsnekSatir(panel, 50);
            panel.Controls.Add(Dugme("Ekle", ekle, true), 0, 0);
            panel.Controls.Add(Dugme("Güncelle", guncelle), 1, 0);
            panel.Controls.Add(Dugme(silMetni, sil, silme: true), 0, 1);
            panel.Controls.Add(Dugme("Formu temizle", temizle), 1, 1);
            FormSatiri(form, null, panel, 80);
            form.RowCount++;
            Arayuz.EsnekSatir(form);
        }

        private GridView ListePaneli(TableLayoutPanel sayfa, string baslik, int sutun, int satir = 0,
            Control ekIslem = null, Control altIslem = null)
        {
            var panel = Arayuz.Duzen(1, 2);
            Arayuz.SabitSatir(panel, 48);
            Arayuz.EsnekSatir(panel);
            var ust = Arayuz.Duzen(ekIslem == null ? 2 : 3, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            if (ekIslem != null)
                ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            ust.Controls.Add(Etiket(baslik, true), 0, 0);
            if (ekIslem != null)
                ust.Controls.Add(Arayuz.Alan(ekIslem), 1, 0);
            ust.Controls.Add(Dugme("Listeyi yenile", () => { ListeleriYenile(); DurumYaz("Listeler yenilendi."); }), ust.ColumnCount - 1, 0);
            panel.Controls.Add(ust, 0, 0);
            var view = TabloOlustur();
            panel.Controls.Add(AramaliTablo(view), 0, 1);
            if (altIslem != null)
            {
                panel.RowCount++;
                Arayuz.SabitSatir(panel, 46);
                panel.Controls.Add(altIslem, 0, 2);
            }
            sayfa.Controls.Add(Arayuz.KartOlustur(panel, new Padding(14, 9, 14, 12)), sutun, satir);
            return view;
        }

        private static GridView TabloOlustur()
        {
            var grid = new GridControl { Dock = DockStyle.Fill, Margin = new Padding(0, 5, 0, 0) };
            var view = new GridView(grid);
            grid.MainView = view;
            view.OptionsBehavior.AutoPopulateColumns = false;
            view.OptionsBehavior.Editable = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowFooter = true;
            view.BorderStyle = BorderStyles.NoBorder;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            view.OptionsView.ShowHorizontalLines = DefaultBoolean.False;
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            view.OptionsView.EnableAppearanceEvenRow = true;
            Tema.Bagla(grid, "tablo", () =>
            {
                foreach (var stil in new[] { view.Appearance.Empty, view.Appearance.Row, view.Appearance.FooterPanel })
                    Arayuz.RenkAyarla(stil, Arayuz.Panel, Arayuz.Koyu);
                Arayuz.RenkAyarla(view.Appearance.HeaderPanel, Arayuz.Zemin, Arayuz.Soluk);
                Arayuz.RenkAyarla(view.Appearance.EvenRow, Arayuz.Zemin, Arayuz.Koyu);
                Arayuz.RenkAyarla(view.Appearance.FocusedRow, Arayuz.AcikMavi, Arayuz.Koyu);
                Arayuz.RenkAyarla(view.Appearance.HideSelectionRow, Arayuz.AcikMavi, Arayuz.Koyu);
            });
            view.CustomDrawFooter += (sender, e) =>
            {
                using (var boya = new SolidBrush(Tema.Yuzey(Arayuz.Zemin)))
                    e.Graphics.FillRectangle(boya, e.Bounds);
                e.Handled = true;
            };
            view.CustomDrawFooterCell += (sender, e) =>
            {
                var alan = Rectangle.Inflate(e.Bounds, -5, 0);
                TextRenderer.DrawText(e.Graphics, e.Info.DisplayText, Arayuz.Vurgu, alan, Tema.Yazi(Arayuz.Mavi),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            };
            view.ColumnPanelRowHeight = 38;
            view.Appearance.Row.Font = Arayuz.Govde;
            view.Appearance.EvenRow.Options.UseBackColor = true;
            view.Appearance.HeaderPanel.Font = Arayuz.Vurgu;
            view.Appearance.FooterPanel.Font = Arayuz.Vurgu;
            view.RowHeight = 38;
            view.OptionsFind.FindNullPrompt = "Listede ara…";
            view.OptionsFind.AlwaysVisible = false;
            view.OptionsFind.ShowFindButton = false;
            view.OptionsFind.ShowClearButton = false;
            return view;
        }

        private static Control AramaliTablo(GridView view)
        {
            var grid = view.GridControl;
            var aramaKutusu = new SearchControl { Dock = DockStyle.Fill, Client = grid };
            aramaKutusu.Properties.NullValuePrompt = "Listede ara…";
            var aramaPaneli = Arayuz.Alan(aramaKutusu);
            aramaPaneli.Dock = DockStyle.Top;
            aramaPaneli.Height = 36;
            aramaPaneli.Margin = new Padding(0, 4, 0, 7);
            var tasiyici = Arayuz.Duzen(1, 2);
            Arayuz.SabitSatir(tasiyici, 47);
            Arayuz.EsnekSatir(tasiyici);
            tasiyici.Controls.Add(aramaPaneli, 0, 0);
            tasiyici.Controls.Add(grid, 0, 1);
            return tasiyici;
        }

        private static GridColumn Sutun(GridView view, string alan, string ad, string bicim = null,
            SummaryItemType ozet = SummaryItemType.None, string ozetBicimi = null)
        {
            var sutun = view.Columns.AddVisible(alan, ad);
            if (bicim != null)
            {
                sutun.DisplayFormat.FormatType = bicim == "c2" ? FormatType.Numeric : FormatType.DateTime;
                sutun.DisplayFormat.FormatString = bicim;
            }
            if (ozet != SummaryItemType.None)
                sutun.Summary.Add(ozet, alan, ozetBicimi);
            return sutun;
        }

        private static void IzgarayiDoldur(GridView view, object veri)
        {
            var ilk = view.GridControl.DataSource == null;
            view.BeginDataUpdate();
            try { view.GridControl.DataSource = veri; }
            finally { view.EndDataUpdate(); }
            if (ilk)
            {
                view.GridControl.ForceInitialize();
                view.BestFitColumns();
            }
        }
    }
}
