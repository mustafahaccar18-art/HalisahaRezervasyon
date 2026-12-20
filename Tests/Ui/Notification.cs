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
        private static void Notification(string test, SqliteDatabase database)
        {
            string kod = null, hedef = null; int sayi = 0;
            var kimlik = new KimlikService(database, (adres, num) => { kod = num; hedef = adres; sayi++; });
            var sifre = Guid.NewGuid().ToString("N");
            kimlik.IlkYoneticiyiOlustur(sifre);
            var parola = Guid.NewGuid().ToString("N").Substring(0, 16);
            Application.EnableVisualStyles();
            SkinManager.EnableFormSkins();
            Tema.Baslat(Path.Combine(test, "tema.txt"));
            WindowsFormsSettings.DefaultFont = Arayuz.Govde;
            kimlik.MusteriKaydet("Deneme Üye", "05321234567", parola);
            var admin = kimlik.GirisYap(kimlik.DemoAdminAdSoyad(), sifre, KullaniciRolu.Admin);
            var kisi = kimlik.GirisYap("Deneme Üye", parola, KullaniciRolu.Musteri);
            var repo = new RezervasyonRepository(database);
            var sahalar = new SahaRepository(database);
            var musteriler = new MusteriRepository(database);
            var svc = new RezervasyonService(sahalar, musteriler, repo, kisi);
            var yon = new RezervasyonService(sahalar, musteriler, repo, admin);
            var bildirim = new YoneticiBildirimRepository(database, admin);
            Reject<UnauthorizedAccessException>(() => new YoneticiBildirimRepository(database, kisi), "Customer denied");
            var saha = sahalar.Listele().First();
            var tarih = DateTime.Today.AddDays(7);
            Rezervasyon Mac(int h) => svc.Hazirla(saha.Id, kisi.MusteriId.Value, tarih, Saat(h), Saat(h + 1), 0, 0);
            yon.Kaydet(Mac(15), null);
            Check(bildirim.OkunmayanSayisi() == 0, "Admin action excluded");
            var mac = Mac(16);
            svc.Kaydet(mac, null);
            Check(bildirim.Listele().Single().Islem == "Yeni rezervasyon", "One creation notification");
            Reject<SQLiteException>(() => svc.Kaydet(Mac(16), null), "Overlap rejected");
            Reject<SQLiteException>(() => svc.KendiRezervasyonunuTasi(mac, tarih, Saat(15)), "Move collision rejected");
            Check(bildirim.OkunmayanSayisi() == 1, "No false notifications");
            svc.KendiRezervasyonunuTasi(mac, tarih.AddDays(1), Saat(23));
            var tasima = bildirim.Listele().First();
            Check(tasima.MacSaati.Contains("16:00") && tasima.MacSaati.Contains("23:00–24:00") && tasima.MacSaati.Contains(tarih.AddDays(1).ToString("dd.MM.yyyy")), "Old/new date and time");
            Reject<InvalidOperationException>(() => svc.KendiRezervasyonunuIptalEt(mac), "Stale cancel rejected");
            svc.KendiRezervasyonunuIptalEt(repo.Bul(mac.Id));
            database.Hazirla();
            Check(bildirim.OkunmayanSayisi() == 3 && bildirim.Listele().First().Islem == "İptal" && bildirim.Listele().All(b => b.No == mac.Id && b.Saha == saha.Ad && b.Musteri == kisi.AdSoyad), "Cancel snapshot persists");
            kimlik.SifreTalebi("Deneme Üye", "");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
            using (var timer = new System.Windows.Forms.Timer { Interval = 250 })
            {
                frm.Show(); Application.DoEvents();
                Check(Controls(frm).OfType<SimpleButton>().Count(x => x.Text == "Excel raporu" || x.Text == "PDF raporu") == 2, "Admin report actions");
                var btn = Field<SimpleButton>(frm, "adminBildirim");
                Check(btn.Text == "Bildirimler (4)", "Combined badge");
                var clock = Stopwatch.StartNew();
                int stage = 0;
                Exception error = null;
                timer.Tick += (a, b) =>
                {
                    var win = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Text == "Yönetici bildirimleri");
                    try
                    {
                        if (win == null) return;
                        if (clock.Elapsed.TotalSeconds > 30) throw new Exception("Timeout stage " + stage);
                        var read = Controls(win).OfType<SimpleButton>().Single(v => v.Text == "Okundu işaretle");
                        var grid = (GridView)Controls(win).OfType<DevExpress.XtraGrid.GridControl>().Single(g => g.Name == "RezervasyonBildirimleri").MainView;
                        if (stage == 0)
                        {
                            stage = 1;
                            Check(grid.DataRowCount == 3 && read.Enabled, "Visible events");
                            Application.DoEvents();
                            svc.Kaydet(Mac(19), null);
                            read.PerformClick();
                            Check(bildirim.OkunmayanSayisi() == 1 && kimlik.TalepSayisi(admin) == 1, "Newer message and password request preserved");
                            read.PerformClick();
                            Check(btn.Text == "Bildirimler (1)" && !read.Enabled, "Only password remains");
                            svc.Kaydet(Mac(21), null);
                        }
                        else if (stage == 1 && read.Enabled)
                        {
                            Check(grid.DataRowCount == 5 && btn.Text == "Bildirimler (2)", "Live update while open");
                            stage = 2; timer.Stop(); win.Close();
                        }
                    }
                    catch (Exception ex) { error = ex; timer.Stop(); win?.Close(); }
                };
                timer.Start(); btn.PerformClick(); timer.Stop();
                if (error != null) throw error;
                Check(stage == 2 && bildirim.OkunmayanSayisi() == 1, "Badge persists on close");
                frm.Close();
            }
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("CREATE TRIGGER TestFail BEFORE INSERT ON YoneticiBildirimleri BEGIN SELECT RAISE(ABORT,'Test'); END", c)) cmd.ExecuteNonQuery();
            Reject<SQLiteException>(() => svc.Kaydet(Mac(22), null), "Notification failure");
            Check(svc.MusaitSaatler(saha.Id, tarih, Saat(1))[Saat(22)], "Reservation rolled back");

        }
    }
}
