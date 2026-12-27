using System;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using DevExpress.Skins;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal static partial class UiTests
    {
        private static void Workflow(string test, SqliteDatabase database)
        {
            string kod = null, hedef = null; int sayi = 0;
            var kimlik = new KimlikService(database, (adres, num) => { kod = num; hedef = adres; sayi++; });
            var parola = Guid.NewGuid().ToString("N").Substring(0, 16);
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("Test Üye", "", parola), "Empty rejected");
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("Test Üye", "   ", parola), "Whitespace rejected");
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("Test Üye", null, parola), "Null rejected");
            kimlik.MusteriKaydet("Ayşe Çelik", "05553004050", parola);
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE Musteriler SET Telefon='' WHERE AdSoyad='Ayşe Çelik'", c)) cmd.ExecuteNonQuery();
            kimlik.MusteriKaydet("Deniz Yıldız", "05551002030", parola);
            var kisi = kimlik.GirisYap("AYŞE   ÇELİK", parola, KullaniciRolu.Musteri);
            var diger = kimlik.GirisYap("Deniz Yıldız", parola, KullaniciRolu.Musteri);
            var ilkSifre = Guid.NewGuid().ToString("N"); kimlik.IlkYoneticiyiOlustur(ilkSifre);
            var adminAd = kimlik.DemoAdminAdSoyad();
            var admin = kimlik.GirisYap(adminAd, ilkSifre, KullaniciRolu.Admin);
            Check(kisi.AdSoyad == "Ayşe Çelik" && admin.AdminMi, "Split-name account registration and login work");
            Reject<ArgumentException>(() => kimlik.GirisYap("Ayşe Çelikler", parola, KullaniciRolu.Musteri),
                "Login requires the actual surname, not a matching prefix");
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("Deniz", "05551002030", parola),
                "Registration requires a surname");

            Reject<ArgumentException>(() => kimlik.MusteriKaydet("ayşe ÇELİK", "", parola), "No duplicates");
            Reject<ArgumentException>(() => kimlik.GirisYap("Ayşe Çelik", parola, KullaniciRolu.Admin), "Role separation");
            var sahaRepo = new SahaRepository(database);
            var musteriRepo = new MusteriRepository(database);
            var rezervasyonRepo = new RezervasyonRepository(database);
            var saha = sahaRepo.Listele().First();
            var adminRez = new RezervasyonService(sahaRepo, musteriRepo, rezervasyonRepo, admin);
            var kisiRez = new RezervasyonService(sahaRepo, musteriRepo, rezervasyonRepo, kisi);
            var digerRez = new RezervasyonService(sahaRepo, musteriRepo, rezervasyonRepo, diger);
            var ileri = DateTime.Today.AddDays(5);
            var saatler24 = kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1));
            Check(saatler24.Count == 24 && saatler24.Keys.All(x => x.Minutes == 0), "24 whole hours");
            var bucuk = TimeSpan.FromHours(10.5);
            Reject<ArgumentException>(() => adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, bucuk, bucuk + Saat(1), 0, 0), "No half-hour starts");
            Reject<ArgumentException>(() => kisiRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(10), bucuk, 0, 0), "No 30 minutes");
            Reject<ArgumentException>(() => adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(10), Saat(12), 0, 0), "No two hours");
            var yasak = new Rezervasyon(saha.Id, kisi.MusteriId.Value, ileri, bucuk, bucuk + Saat(1), 0, 0, 900m);
            Reject<SQLiteException>(() => rezervasyonRepo.Ekle(yasak), "DB guard insert");
            var geceMaci = adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(23), Saat(24), 0, 0);
            adminRez.Kaydet(geceMaci, null);
            Check(rezervasyonRepo.Bul(geceMaci.Id).Bitis == Saat(24), "23:00 to 24:00 allowed");
            yasak.Id = geceMaci.Id;
            Reject<SQLiteException>(() => rezervasyonRepo.Guncelle(yasak), "DB guard update");
            Reject<ArgumentException>(() => kisiRez.KendiRezervasyonunuTasi(geceMaci, ileri, bucuk), "Transfer rejects half hour");
            adminRez.Sil(geceMaci.Id);
            var mac = adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(14), Saat(15), 2, 1);
            adminRez.Kaydet(mac, null);
            var engel = adminRez.Hazirla(saha.Id, diger.MusteriId.Value, ileri, Saat(16), Saat(17), 0, 0);
            adminRez.Kaydet(engel, null);
            var iptal = adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(22), Saat(23), 0, 0);
            adminRez.Kaydet(iptal, null);
            var yaklasan = DateTime.Now.AddHours(1);
            var yaklasanSaat = Saat(yaklasan.Hour);
            var kilitli = adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, yaklasan.Date, yaklasanSaat,
                yaklasanSaat.Add(Saat(1)), 0, 0);
            adminRez.Kaydet(kilitli, null);

            Check(kisiRez.Rezervasyonlarim().Count == 3 && digerRez.Rezervasyonlarim().Count == 1,
                "Personal reservation lists are isolated");
            Check(RezervasyonService.Degistirilebilir(mac, ileri.AddHours(12)) &&
                !RezervasyonService.Degistirilebilir(mac, ileri.AddHours(12).AddSeconds(1)),
                "Two-hour boundary includes equality");
            Reject<UnauthorizedAccessException>(() => digerRez.KendiRezervasyonunuIptalEt(mac),
                "Other customer cannot cancel a reservation");
            Reject<InvalidOperationException>(() => kisiRez.KendiRezervasyonunuIptalEt(kilitli),
                "Late cancellation rejected in service");
            Reject<InvalidOperationException>(() => rezervasyonRepo.MusteriIptalEt(kilitli, kisi.MusteriId.Value, 120),
                "Late cancellation also rejected by atomic SQLite guard");
            Reject<SQLiteException>(() => kisiRez.KendiRezervasyonunuTasi(mac, ileri, Saat(16)),
                "Rescheduling into an occupied slot is rejected by SQLite");
            Check(rezervasyonRepo.Bul(mac.Id).Baslangic == Saat(14), "Failed move leaves original booking intact");
            kisiRez.KendiRezervasyonunuTasi(mac, ileri, Saat(15));
            var yeniMac = rezervasyonRepo.Bul(mac.Id);
            var musait = kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1));
            Check(yeniMac.Baslangic == Saat(15) && yeniMac.Bitis == Saat(16) &&
                yeniMac.ToplamUcret == mac.ToplamUcret && yeniMac.Krampon == 2 &&
                musait[Saat(14)] && !musait[Saat(15)], "Move releases old slot, occupies new one and preserves booking data");
            Reject<InvalidOperationException>(() => kisiRez.KendiRezervasyonunuIptalEt(mac),
                "Stale pre-move snapshot cannot cancel the new time");
            kisiRez.KendiRezervasyonunuIptalEt(iptal);
            Check(kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1))[Saat(22)] && rezervasyonRepo.Bul(iptal.Id) == null,
                "Cancellation releases the chosen slot");

            var yerel = new YerelAsistan(sahaRepo, kisiRez, kisi);
            Check(yerel.Yanitla("Yarın 18:30 müsait mi?", ileri) == RezervasyonService.SaatKurali, "Assistant explains whole hours");
            Check(yerel.Yanitla("Yarın 90 dakika müsait mi?", ileri) == RezervasyonService.SaatKurali, "Assistant rejects 90 minutes");
            Check(yerel.Yanitla("İptal süresi ne kadar?", ileri).Contains("2 saat"), "Assistant explains cutoff");
            Check(yerel.Yanitla("Saha fiyatları ne kadar?", ileri).Contains(saha.SaatlikUcret.ToString("C2", CultureInfo.CurrentCulture)),
                "Assistant reads actual field prices");
            Check(yerel.Yanitla($"{saha.Ad} {ileri:dd.MM.yyyy} 15:00 müsait mi?", ileri).Contains("Dolu") &&
                yerel.Yanitla("Peki 14:00?", ileri).Contains("Müsait"), "Assistant checks availability and follow-up time");
            Check(yerel.Yanitla("Rezervasyonlarım neler?", ileri).Contains("Yaklaşan"), "Assistant can answer using session-scoped data");

            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SkinManager.EnableFormSkins();
            Tema.Baslat(Path.Combine(test, "tema.txt"));
            WindowsFormsSettings.DefaultFont = Arayuz.Govde;

            var kaynak = Path.Combine(test, "test.db");
            if (File.Exists(kaynak))
            {
                var kopya = new SqliteDatabase(Path.Combine(test, "kopya.db"));
                using (var a = database.Baglan())
                using (var b = kopya.Baglan())
                {

                    a.BackupDatabase(b, "main", "main", -1, null, 0);
                }
                var rrepo = new RezervasyonRepository(kopya);
                int eski;
                using (var db = kopya.Baglan())
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Rezervasyonlar", db)) eski = Convert.ToInt32(cmd.ExecuteScalar());
                kopya.Hazirla(); kopya.Hazirla();
                Check(eski == rrepo.Listele().Count, "Migration retains bookings and enables fields");
            }
            var bildirim = new BildirimRepository(database, kisi);
            var digerBildirim = new BildirimRepository(database, diger);
            var eskiAdet = bildirim.Listele().Count;
            var bekleyen = adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(9), Saat(10), 0, 0);
            var tur = new KapaliSaha(saha.Ad, 900m) { Id = saha.Id };
            Reject<SQLiteException>(() => sahaRepo.Guncelle(tur), "Type locked");
            saha.Durum = HizmetDurumu.Bakimda;
            sahaRepo.Guncelle(saha);
            Check(kisiRez.Rezervasyonlarim().All(x => x.Askida), "Suspensions persist");
            Check(bildirim.Listele().Count == eskiAdet + 2 && digerBildirim.Listele().Count == 1, "Only owners receive affected match warnings");
            Check(bildirim.Listele()[0].Metin.Contains("bakımda"), "Notification contains reason");
            Check(kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1)).Count == 0, "No maintenance slots");
            Reject<InvalidOperationException>(() => adminRez.Kaydet(bekleyen, null), "No stale booking");
            Reject<SQLiteException>(() => rezervasyonRepo.Ekle(bekleyen), "No direct inserts");
            Reject<SQLiteException>(() => rezervasyonRepo.Guncelle(engel), "No direct updates");
            Check(!new OneriService(sahaRepo, rezervasyonRepo).TahminEt(ileri).Sahalar.Any(x => x.Saha.Id == saha.Id), "No suggestions");
            Check(yerel.Yanitla($"{saha.Ad} {ileri:dd.MM.yyyy} 15:00 müsait mi?", ileri).Contains("Bakımda"), "Assistant knows maintenance");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), kisi))
            {
                frm.Show(); Application.DoEvents();
                Field<LookUpEdit>(frm, "musteriSahaSecimi").EditValue = saha.Id;
                Application.DoEvents();
                Check(!Field<SimpleButton>(frm, "rezervasyonDugmesi").Enabled && Field<LabelControl>(frm, "musaitlikOzeti").Text.Contains("Bakımda"), "Payment disabled and warning visible");
                Application.DoEvents();
                bool goruldu = false;
                using (var zamanlayici = new System.Windows.Forms.Timer { Interval = 250 })
                {
                    zamanlayici.Tick += (ss, ee) =>
                    {
                        var kutu = Application.OpenForms.Cast<Form>().FirstOrDefault(p => p.Text == "Rezervasyon bildirimleri");
                        if (kutu == null) return;
                        zamanlayici.Stop();
                        goruldu = Controls(kutu).OfType<MemoEdit>().Any(m => m.Text.Contains("bakımda"));
                        Application.DoEvents();
                        kutu.Close();
                    };
                    zamanlayici.Start();
                    Field<SimpleButton>(frm, "bildirimDugmesi").PerformClick();
                }
                Check(goruldu && bildirim.OkunmayanSayisi() == 0, "Inbox opens and marks displayed messages as read");
                var sayfalar = Field<NavigationFrame>(frm, "sayfalar");
                Invoke(frm, "SayfayaGit", sayfalar.Pages[1]);
                Check(Field<GridView>(frm, "kendiRezervasyonTablosu").GetRowCellDisplayText(0, "Durum").Contains("Askıda"), "Suspended bookings visible");
                frm.Close();
            }
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
            {
                frm.Show(); Application.DoEvents();
                Invoke(frm, "SayfayaGit", Field<NavigationFrame>(frm, "sayfalar").Pages[2]);
                Application.DoEvents();
                Invoke(frm, "SayfayaGit", Field<NavigationFrame>(frm, "sayfalar").Pages[1]);
                var ilk = Field<ComboBoxEdit>(frm, "baslangic");
                ilk.SelectedIndex = 23;
                Check(ilk.Properties.Items.Count == 24 && Field<TextEdit>(frm, "bitis").Text == "24:00", "Admin end auto-calculated");
                var durumSec = Field<ComboBoxEdit>(frm, "macFiltresi");
                var macGrid = Field<GridView>(frm, "rezervasyonTablosu");
                Check(macGrid.DataRowCount == 0, "Suspended matches excluded from active list");
                durumSec.SelectedIndex = 3;
                Check(macGrid.DataRowCount == 3, "Suspended matches filter");
                Application.DoEvents();
                Check(Field<LabelControl>(frm, "aktifSahaSayisi").Text == "2", "Only active fields counted");
                frm.Close();
            }
            saha.Durum = HizmetDurumu.HizmetDisi; sahaRepo.Guncelle(saha);
            Reject<InvalidOperationException>(() => kisiRez.Hazirla(saha.Id, kisi.MusteriId.Value, ileri, Saat(9), Saat(10), 0, 0), "No offline booking");
            var son = bildirim.Listele()[0].Id;
            saha.Durum = HizmetDurumu.Aktif; sahaRepo.Guncelle(saha);
            bildirim.OkunduIsaretle(son);
            Check(kisiRez.Rezervasyonlarim().All(x => !x.Askida), "Reopening clears future suspension");
            Check(bildirim.OkunmayanSayisi() == 2 && bildirim.Listele()[0].Metin.Contains("yeniden aktif"), "Reopening and read tracking");
            Check(kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1))[Saat(9)] && !kisiRez.MusaitSaatler(saha.Id, ileri, Saat(1))[Saat(15)], "Reopening keeps reserved hours");
            adminRez.Kaydet(bekleyen, null);
            saha.Durum = HizmetDurumu.Bakimda; sahaRepo.Guncelle(saha);
            var alternatif = sahaRepo.Listele().Last();
            var tasinan = adminRez.Hazirla(alternatif.Id, diger.MusteriId.Value, ileri, Saat(16), Saat(17), 0, 0);
            adminRez.Kaydet(tasinan, engel.Id);
            Check(!rezervasyonRepo.Bul(engel.Id).Askida && digerBildirim.Listele()[0].Metin.Contains(alternatif.Ad), "Transfer clears hold and notifies");
            adminRez.Sil(bekleyen.Id);
            Check(bildirim.Listele()[0].Metin.Contains("iptal edildi") && bildirim.Listele()[0].Metin.Contains("bakımda"), "Cancellation persists");
            saha.Durum = HizmetDurumu.Aktif; sahaRepo.Guncelle(saha);
            using (var login = new LoginForm(kimlik))
            {
                login.Show();
                Application.DoEvents();
                Check(Controls(login).OfType<TextEdit>().Count(t => t.Visible) == 2 && Field<TextEdit>(login, "adSoyad").Visible && Field<TextEdit>(login, "parola").Visible, "Only name and password");
                Application.DoEvents();
                var sec = Field<GirisDugmesi>(login, "kayitSec");
                sec.PerformClick();
                Application.DoEvents();
                Check(Field<TextEdit>(login, "adSoyad").Visible && Field<TextEdit>(login, "parolaTekrar").Visible, "Registration");
                Check(!Controls(login).Any(t => t.Text.Contains("posta") && t.Visible), "No email on registration");
                Check(Field<TextEdit>(login, "kayitTelefon").AccessibleName == "Telefon (zorunlu)", "Required phone label");
                Application.DoEvents();
                var tema = Controls(login).OfType<SimpleButton>().Single(b => b.Text == "Gece modu");
                Check(tema.ImageOptions.Image != null, "Moon icon is present");
                var ay = tema.ImageOptions.Image;
                tema.PerformClick();
                Check(tema.Text == "Gündüz modu" && tema.ImageOptions.Image != null && tema.ImageOptions.Image != ay,
                    "Theme switching swaps to the sun icon");
                Application.DoEvents();
                sec.PerformClick();
                var rol = Field<GirisDugmesi>(login, "rolSec");
                foreach (bool gece in new[] { false, true })
                {
                    Tema.Ayarla(gece);
                    Invoke(rol, "OnMouseEnter", EventArgs.Empty);
                    Application.DoEvents();
                    Application.DoEvents();
                    foreach (var b in Controls(login).OfType<GirisDugmesi>().Where(x => x.Visible))
                        using (var bmp = new Bitmap(b.Width, b.Height))
                        {
                            using (var gr = Graphics.FromImage(bmp)) gr.Clear(Color.Magenta);
                            b.DrawToBitmap(bmp, b.ClientRectangle);
                            foreach (int x in new[] { 0, 1, 2, b.Width - 1, b.Width - 2, b.Width - 3 })
                                foreach (int y in new[] { 0, 1, 2, b.Height - 1, b.Height - 2, b.Height - 3 })
                                    if (bmp.GetPixel(x, y).ToArgb() != Tema.Yuzey(Arayuz.Panel).ToArgb())
                                        throw new Exception(b.Text + " corner error");
                            Check(true, b.Text + " corners, dark=" + gece);
                        }
                    Invoke(rol, "OnMouseLeave", EventArgs.Empty);
                }
                rol.PerformClick();
                rol.PerformClick();
                Check(Field<TextEdit>(login, "adSoyad").Text == adminAd && !rol.Visible && Field<TextEdit>(login, "parola").Text == "", "Manual admin login");
                Tema.Ayarla(false);
                login.Close();
            }

            using (var panel = new Form1(database, Path.Combine(test, "assistant.local.ini"), kisi))
            {
                panel.Show();
                Field<DateEdit>(panel, "musteriTarihSecimi").DateTime = ileri;
                Invoke(panel, "SaatYarisiniSec", true);
                Application.DoEvents();
                var kartlar = Field<YuvarlakDugme[]>(panel, "saatKutulari");
                Check(kartlar.Length == 12 && kartlar.Last().Text == "23:00–24:00" && kartlar.All(k => !k.Text.Contains(":30")), "Customer UI full hours");
                Application.DoEvents();
                Application.DoEvents();
                var frame = Field<NavigationFrame>(panel, "sayfalar");
                Check(frame.Pages.Count == 3, "Customer has booking, own reservations and assistant navigation");
                Invoke(panel, "SayfayaGit", frame.Pages[1]);
                Application.DoEvents();
                var liste = Field<GridView>(panel, "kendiRezervasyonTablosu");
                Check(liste.RowCount == 2, "Opening own reservations loads only two test records");
                Application.DoEvents();
                liste.FocusedRowHandle = 0;
                Exception pencereHatasi = null;
                using (var saatKutusuTesti = new System.Windows.Forms.Timer { Interval = 130 })
                {
                    saatKutusuTesti.Tick += (sender, e) =>
                    {
                        var tasima = Application.OpenForms.OfType<XtraForm>()
                            .FirstOrDefault(f => f.Text == "Rezervasyonu taşı");
                        if (tasima == null)
                            return;

                        saatKutusuTesti.Stop();
                        try
                        {
                            var saatler = Controls(tasima).OfType<ComboBoxEdit>().Single();
                            saatler.SelectedIndex = saatler.Properties.Items.IndexOf("17:00");
                            Check(saatler.SelectedIndex >= 0, "Transfer dialog lists a free new time");
                            Application.DoEvents();
                            Controls(tasima).OfType<SimpleButton>().Single(b => b.Text == "Saati değiştir").PerformClick();
                        }
                        catch (Exception ex)
                        {
                            pencereHatasi = ex;
                            tasima.DialogResult = DialogResult.Cancel;
                        }
                    };
                    saatKutusuTesti.Start();
                    Field<SimpleButton>(panel, "rezervasyonTasi").PerformClick();
                }
                if (pencereHatasi != null)
                    throw pencereHatasi;
                Check(rezervasyonRepo.Bul(mac.Id).Baslangic == TimeSpan.FromHours(17),
                    "Selecting a free time and confirming through the actual dialog moves the booking");
                Invoke(panel, "SayfayaGit", frame.Pages[2]);
                Application.DoEvents();
                Field<MemoEdit>(panel, "soru").Text = "Eldiven kaç TL?";
                Field<SimpleButton>(panel, "soruDugmesi").PerformClick();
                Check(Field<MemoEdit>(panel, "cevap").Text.Contains("50"), "Assistant UI replies without API keys");
                Application.DoEvents();
                panel.Close();
            }
            foreach (var r in adminRez.Listele()) adminRez.Sil(r.Id);
            var gun = new DateTime(2026, 12, 16);
            foreach (int h in new[] { 12, 13, 20 })
                rezervasyonRepo.Ekle(adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, gun, Saat(h), Saat(h + 1), 0, 0));
            Check(!kisiRez.MusaitSaatler(saha.Id, DateTime.Today, Saat(1)).Keys.Any(x => x <= DateTime.Now.TimeOfDay), "No past slots");
            Reject<ArgumentException>(() => adminRez.Kaydet(adminRez.Hazirla(saha.Id, kisi.MusteriId.Value, DateTime.Today.AddDays(-1), Saat(9), Saat(10), 0, 0), null), "Past insert blocked");
            using (var f = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
            {
                f.Show();
                Invoke(f, "SayfayaGit", Field<NavigationPage>(f, "takvimSayfasi"));
                Application.DoEvents();
                var takvim = Field<DevExpress.XtraScheduler.SchedulerControl>(f, "takvim");
                Check(takvim.DataStorage.Appointments.Count == 3, "Calendar lists all three games");
                takvim.ActiveViewType = DevExpress.XtraScheduler.SchedulerViewType.Day;
                takvim.Start = gun;
                Invoke(f, "SayfayaGit", Field<NavigationPage>(f, "takvimSayfasi"));
                Check(takvim.DataStorage.Appointments.Count == 3 && takvim.Start.Date == gun,
                    "Refreshing preserves the selected day without duplicates");
                Invoke(f, "SayfayaGit", Field<NavigationPage>(f, "grafikSayfasi"));
                Invoke(f, "GrafikleriYenile", gun);
                Application.DoEvents();
                var aylik = Field<DevExpress.XtraCharts.Series>(f, "tutarlar");
                var doluluk = Field<DevExpress.XtraCharts.Series>(f, "doluluklar");
                Check(aylik.Points.Count == 6 && aylik.Points[5].Values[0] == (double)adminRez.Listele().Sum(r => r.ToplamUcret),
                    "Chart includes selected month's reservation amounts");
                Check(doluluk.Points.Cast<DevExpress.XtraCharts.SeriesPoint>().Any(p =>
                    p.Argument == saha.Ad && Math.Abs(p.Values[0] - 300d / (31 * 24)) < 0.00001),
                    "Occupancy uses actual hours in the month");
                Invoke(f, "GrafikleriYenile", gun.AddMonths(-1));
                Check(aylik.Points[5].Values[0] == 0, "Empty month has zero reservation amount");
                Invoke(f, "SayfayaGit", Field<NavigationFrame>(f, "sayfalar").Pages[1]);
                Application.DoEvents();
                var grid = Field<GridView>(f, "rezervasyonTablosu");
                var filtre = Field<ComboBoxEdit>(f, "macFiltresi");
                Invoke(f, "MacListeleriniGuncelle", gun.AddHours(12.5));
                Check(grid.DataRowCount == 3 && grid.GetRowCellDisplayText(0, "Durum") == "Devam ediyor", "In progress at 12:30");
                Invoke(f, "ZamanDegisti", gun.AddHours(13));
                Check(grid.DataRowCount == 2 && grid.GetRowCellDisplayText(0, "Saatler").StartsWith("13:"), "First game disappears exactly at 13");
                Invoke(f, "ZamanDegisti", gun.AddHours(15).AddMinutes(13));
                Check(grid.DataRowCount == 1 && grid.GetRowCellDisplayText(0, "Saatler").StartsWith("20:"), "Only 20:00 active at 15:13");
                Application.DoEvents();
                filtre.SelectedIndex = 1;
                Invoke(f, "MacListeleriniGuncelle", gun.AddHours(15).AddMinutes(13));
                Check(grid.DataRowCount == 2 && grid.GetRowCellDisplayText(0, "Durum") == "Tamamlandı", "Two completed");
                filtre.SelectedIndex = 2;
                Check(grid.DataRowCount == 3 && adminRez.Listele().Count == 3, "All games retained");
                f.Close();
            }
            var past = new Rezervasyon(saha.Id, kisi.MusteriId.Value, DateTime.Today.AddDays(-1), Saat(12), Saat(13), 0, 0, 850m);
            rezervasyonRepo.Ekle(past);
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE Rezervasyonlar SET Askida=1 WHERE Id=@id", c))
            {
                cmd.Parameters.AddWithValue("@id", past.Id); cmd.ExecuteNonQuery();
            }
            var held = yerel.Yanitla("Rezervasyonlarım neler?", ileri);
            Check(held.Contains("#" + past.Id + " ") && held.Contains("Askıda") && held.Contains(past.Tarih.ToString("dd.MM.yyyy")), "Past unresolved hold in summary");
            Check(yerel.Yanitla("Askıdaki maçlarım", ileri).Contains("#" + past.Id + " "), "Direct hold query");
            Check(!new YerelAsistan(sahaRepo, digerRez, diger).Yanitla("Askıdaki maçlar", ileri).Contains("#" + past.Id + " "), "Holds scoped by owner");
            Check(new YerelAsistan(sahaRepo, adminRez, admin).Yanitla("Askıdaki maçlar", ileri).Contains("#" + past.Id + " "), "Admin can list holds");
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("Telefon Deneme", "telefon-degil", parola), "Reject phone text");
            Reject<ArgumentException>(() => musteriRepo.Ekle(new Musteri("Test Deneme", "12345")), "Admin rejects incomplete phone");
            Reject<ArgumentException>(() => musteriRepo.Ekle(new Musteri("Yeni Üye", "")), "Admin empty phone blocked");
            Reject<ArgumentException>(() => musteriRepo.Guncelle(new Musteri("Deniz Yıldız", "") { Id = diger.MusteriId.Value }), "Registered phone cannot be erased");
            kimlik.MusteriKaydet("Ayşe Çelik", "+90 (532) 111 22 33", parola);
            var ayni = kimlik.GirisYap("Ayşe Çelik", parola, KullaniciRolu.Musteri, "05321112233");
            Check(ayni.Id != kisi.Id && kimlik.GirisYap("Ayşe Çelik", parola, KullaniciRolu.Musteri).Id == kisi.Id, "Namesakes and legacy blank phone");
            musteriRepo.Guncelle(musteriRepo.Bul(kisi.MusteriId.Value));
            Check(musteriRepo.Bul(kisi.MusteriId.Value).Telefon == "", "Legacy namesake update");
            Reject<ArgumentException>(() => kimlik.MusteriKaydet("AYŞE ÇELİK", "532-111-2233", parola), "Equivalent phone rejected");
            Reject<UnauthorizedAccessException>(() => kimlik.GeciciSifreVer(kisi, ayni.MusteriId.Value), "Customer cannot change admin password");
            Reject<ArgumentException>(() => kimlik.ParolaDegistir(admin, "wrong", parola), "Old password checked");
            Reject<ArgumentException>(() => kimlik.ParolaDegistir(admin, ilkSifre, "short"), "Length checked");
            void Change(Form f, Action show, string old, string pass, string name)
            {
                using (var timer = new System.Windows.Forms.Timer { Interval = 200 })
                {
                    var watch = Stopwatch.StartNew();
                    bool pressed = false;
                    timer.Tick += (a, b) =>
                    {
                        var dlg = Application.OpenForms.OfType<ParolaFormu>().FirstOrDefault();
                        if (watch.Elapsed.TotalSeconds > 40) { dlg?.Close(); f.Close(); return; }
                        if (dlg == null || pressed) return;
                        pressed = true;
                        Application.DoEvents();
                        foreach (var t in Controls(dlg).OfType<TextEdit>()) t.Text = t.AccessibleName == "Mevcut parola" ? old : pass;
                        Controls(dlg).OfType<SimpleButton>().Single(btn => btn.Text == "Parolayı kaydet").PerformClick();
                    };
                    timer.Start(); show(); Check(pressed, "Password dialog shown " + name);
                }
            }
            kimlik.ParolaDegistir(admin, ilkSifre, parola);
            Reject<ArgumentException>(() => kimlik.GirisYap(adminAd, ilkSifre, KullaniciRolu.Admin), "Old password disabled");
            Check(new KimlikService(database).GirisYap(adminAd, parola, KullaniciRolu.Admin).Id == admin.Id, "New password persisted");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
            {
                frm.Show(); Application.DoEvents();
                Application.DoEvents();
                Check(Controls(frm).OfType<LabelControl>().Any(l => l.Text == "Toplam rezervasyon tutarı"), "Dashboard label");
                Change(frm, () => Controls(frm).OfType<SimpleButton>().Single(btn => btn.Text == "Parolayı değiştir").PerformClick(), parola, parola + "2", "parola");
                Check(kimlik.GirisYap(adminAd, parola + "2", KullaniciRolu.Admin).AdminMi, "Admin toolbar changes password");
                frm.Close();
            }
            const string email = "ayse@example.test";
            kimlik.AdresEkle(kisi, parola, email);
            Reject<ArgumentException>(() => kimlik.GirisYap(email, parola, KullaniciRolu.Musteri), "Email login disabled");
            Check(kimlik.GirisYap(kisi.AdSoyad, parola, KullaniciRolu.Musteri).Id == kisi.Id, "Previously linked account uses name");
            Reject<KimlikService.TelefonGerekliException>(() => kimlik.GirisYap(kisi.AdSoyad, "wrong", KullaniciRolu.Musteri), "Namesake fallback");
            var mid = kisi.MusteriId.Value;
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), kisi))
            {
                frm.Show(); Application.DoEvents();
                Change(frm, () => Controls(frm).OfType<SimpleButton>().Single(btn => btn.Text == "Parolayı değiştir").PerformClick(), parola, parola + "3", "musteri-parola");
                frm.Close();
            }
            Reject<ArgumentException>(() => kimlik.GirisYap(kisi.AdSoyad, parola, KullaniciRolu.Musteri), "Customer old password rejected");
            using (var login = new LoginForm(kimlik))
            {
                var wait = new System.Windows.Forms.Timer { Interval = 100 };
                wait.Tick += (a, b) => { if (!Field<bool>(login, "islemSuruyor")) { wait.Stop(); login.Close(); } };
                login.Shown += (a, b) =>
                {
                    var g = Field<CheckEdit>(login, "goster");
                    g.Checked = true; Check(!Field<TextEdit>(login, "parola").Properties.UseSystemPasswordChar, "Reveal password");
                    Field<GirisDugmesi>(login, "unuttum").PerformClick();
                    Check(!g.Checked && !Field<TextEdit>(login, "parola").Visible, "Forgot hides password");
                    Application.DoEvents();
                    Field<TextEdit>(login, "adSoyad").Text = kisi.AdSoyad;
                    Field<GirisDugmesi>(login, "devam").PerformClick();
                    wait.Start();
                };
                login.ShowDialog();
                wait.Dispose();
                Check(sayi == 0 && musteriRepo.Bul(mid).SifreTalebi && !musteriRepo.Bul(ayni.MusteriId.Value).SifreTalebi, "Request to right namesake without mail");
                kimlik.SifreTalebi(kisi.AdSoyad, "");
                Check(kimlik.TalepSayisi(admin) == 1, "Request deduplicated");
                Reject<UnauthorizedAccessException>(() => kimlik.TalebiKapat(kisi, mid), "Customer cannot dismiss");
                using (var panel = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
                {
                    panel.Show(); Application.DoEvents();
                    Invoke(panel, "SayfayaGit", Field<NavigationPage>(panel, "musteriYonetimi"));
                    var grid = Field<GridView>(panel, "musteriTablosu");
                    Check(((Musteri)grid.GetRow(0)).Id == mid && grid.GetRowCellDisplayText(0, "ParolaDurumu") == "Şifremi unuttum", "Admin sees request first");
                    panel.Close();
                }
                kimlik.TalebiKapat(admin, mid);
                Check(kimlik.TalepSayisi(admin) == 0, "Admin dismiss");
                kimlik.SifreTalebi(ayni.AdSoyad, "05321112233");
                Check(musteriRepo.Bul(ayni.MusteriId.Value).SifreTalebi, "Legacy request by phone");
                using (var panel = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
                {
                    panel.Show(); Application.DoEvents();
                    Invoke(panel, "SayfayaGit", Field<NavigationPage>(panel, "musteriYonetimi"));
                    var grid = Field<GridView>(panel, "musteriTablosu");
                    Check(grid.GetRowCellDisplayText(0, "KayitliTelefon") == "0532 111 22 33" && grid.GetRowCellDisplayText(0, "ParolaDurumu") == "Şifremi unuttum", "Admin request shows stored phone");
                    using (var d = new GeciciSifreFormu(kimlik, admin, musteriRepo.Bul(ayni.MusteriId.Value)))
                    {
                        d.Show(); Application.DoEvents();
                        Check(Controls(d).OfType<LabelControl>().Any(l => l.Visible && l.Text.Contains("0532 111 22 33")), "Stored phone in password dialog");
                        Application.DoEvents();
                        d.Close();
                    }
                    panel.Close();
                }
                kimlik.TalebiKapat(admin, ayni.MusteriId.Value);
                kimlik.SifreTalebi("Bilinmeyen Hesap", "");
                Check(kimlik.TalepSayisi(admin) == 0, "Unknown account ignored");
                kimlik.SifreTalebi(kisi.AdSoyad, "");
                login.Close();
            }
            Check(kimlik.GirisYap(kisi.AdSoyad, parola + "3", KullaniciRolu.Musteri).Id == kisi.Id, "Request keeps current password");
            var expired = kimlik.GeciciSifreVer(admin, mid);
            Check(kimlik.TalepSayisi(admin) == 0, "Issuing temporary password resolves request");
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE Kullanicilar SET GeciciBitisUtc=1 WHERE MusteriId=" + mid, c)) cmd.ExecuteNonQuery();
            Reject<ArgumentException>(() => kimlik.GirisYap(kisi.AdSoyad, expired, KullaniciRolu.Musteri), "Expired password denied");
            string temp;
            using (var dlg = new GeciciSifreFormu(kimlik, admin, musteriRepo.Bul(mid)))
            {
                var wait = new System.Windows.Forms.Timer { Interval = 100 };
                wait.Tick += (a, b) => { if (dlg.Olusturuldu) { wait.Stop(); dlg.Close(); } };
                dlg.Shown += (sender, ev) =>
                {
                    var create = Controls(dlg).OfType<SimpleButton>().Single(b => b.Text == "Geçici şifre oluştur");
                    Check(!create.Enabled, "Verification required");
                    Controls(dlg).OfType<CheckEdit>().Single().Checked = true;
                    create.PerformClick();
                    wait.Start();
                };
                dlg.ShowDialog();
                wait.Dispose();
                temp = Controls(dlg).OfType<TextEdit>().Single().Text;
                Check(temp.Length == 16 && temp != expired && musteriRepo.Bul(mid).ParolaDurumu == "Geçici şifre", "New temporary password issued");
                dlg.Close();
            }
            Reject<ArgumentException>(() => kimlik.GirisYap(kisi.AdSoyad, parola + "3", KullaniciRolu.Musteri), "Reset disables previous password");
            var pending = kimlik.GirisYap(kisi.AdSoyad, temp, KullaniciRolu.Musteri);
            Reject<UnauthorizedAccessException>(() => new Form1(database, "", pending), "Temporary login cannot open dashboard");
            using (var login = new LoginForm(kimlik))
            {
                login.Shown += (a, b) =>
                {
                    Field<TextEdit>(login, "adSoyad").Text = kisi.AdSoyad;
                    Field<TextEdit>(login, "parola").Text = temp;
                    Field<GirisDugmesi>(login, "devam").PerformClick();
                };
                Change(login, () => login.ShowDialog(), temp, parola + "4", "gecici");
                Check(login.AktifKullanici.Id == kisi.Id && !login.AktifKullanici.GeciciBitisUtc.HasValue, "Mandatory customer change");
            }
            Reject<ArgumentException>(() => kimlik.GirisYap(kisi.AdSoyad, temp, KullaniciRolu.Musteri), "Temporary password invalidated");
            Check(new KimlikService(database).GirisYap(kisi.AdSoyad, parola + "4", KullaniciRolu.Musteri).Id == kisi.Id, "Permanent customer password persisted");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), kisi))
            {
                frm.Show();
                Field<DateEdit>(frm, "musteriTarihSecimi").DateTime = ileri;
                Invoke(frm, "SaatYarisiniSec", true);
                var cards = Field<YuvarlakDugme[]>(frm, "saatKutulari");
                var buy = Field<SimpleButton>(frm, "rezervasyonDugmesi");
                var before = kisiRez.Rezervasyonlarim().Count;
                for (int i = 0; i < 2; i++)
                {
                    var onay = i == 1;
                    cards.First(k => k.Visible && k.Enabled).PerformClick();
                    Exception err = null;
                    using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
                    {
                        timer.Tick += (s, e) =>
                        {
                            var odeme = Application.OpenForms.OfType<OdemeFormu>().FirstOrDefault();
                            if (odeme == null) return;
                            timer.Stop();
                            try
                            {
                                var load = Controls(odeme).OfType<SimpleButton>().Single(b => b.Text == "Test kartını yükle");
                                var confirm = Controls(odeme).OfType<SimpleButton>().Single(b => b.Text == "Test ödemesini onayla");
                                Check(!confirm.Enabled, "Checkout cannot confirm before loading demo card");
                                if (onay) { load.PerformClick(); confirm.PerformClick(); }
                                else odeme.DialogResult = DialogResult.Cancel;
                            }
                            catch (Exception ex) { err = ex; odeme.DialogResult = DialogResult.Cancel; }
                        };
                        timer.Start(); buy.PerformClick();
                    }
                    if (err != null) throw err;
                    Check(kisiRez.Rezervasyonlarim().Count == before + (onay ? 1 : 0), onay ? "Demo checkout creates exactly one reservation" : "Aborted checkout creates no reservation");
                }
                Check(cards.Any(k => k.Visible && !k.Enabled), "Paid demo slot turns occupied");
                frm.Close();
            }
            Check(sayi == 0, "No external mail");

        }
    }
}
