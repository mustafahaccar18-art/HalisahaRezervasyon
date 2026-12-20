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
        private static void Price(string test, SqliteDatabase database)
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
            Reject<UnauthorizedAccessException>(() => new YoneticiBildirimRepository(database, kisi), "Customer denied");
            var tarih = DateTime.Today.AddDays(7);
            var a = new AcikSaha("Deneme Sahası", 980m);
            sahalar.Ekle(a);
            Check(sahalar.Bul(a.Id).Ad == a.Ad && sahalar.Listele().Count == 4, "Field create/read");
            a.SaatlikUcret = 1100m; sahalar.Guncelle(a);
            Check(sahalar.Bul(a.Id).SaatlikUcret == 1100m, "Field update");
            var m = new Musteri("Can Deneme", "05329998811");
            musteriler.Ekle(m); Check(musteriler.Bul(m.Id).AdSoyad == m.AdSoyad, "Customer create/read");
            m.AdSoyad = "Cem Deneme"; musteriler.Guncelle(m);
            Check(musteriler.Bul(m.Id).AdSoyad == "Cem Deneme", "Customer update");
            var k = yon.Hazirla(a.Id, m.Id, tarih, Saat(15), Saat(16), 1, 1);
            yon.Kaydet(k, null);
            Check(repo.Bul(k.Id).ToplamUcret == 1250m, "Booking create/read and equipment");
            Reject<SQLiteException>(() => sahalar.Sil(a.Id), "FK protects field");
            Reject<SQLiteException>(() => musteriler.Sil(m.Id), "FK protects customer");
            var y = yon.Hazirla(a.Id, m.Id, tarih, Saat(18), Saat(19), 0, 0); yon.Kaydet(y, k.Id);
            Check(repo.Bul(k.Id).Baslangic == Saat(18), "Booking update");
            yon.Sil(k.Id); Check(repo.Bul(k.Id) == null, "Booking delete");
            sahalar.Sil(a.Id); musteriler.Sil(m.Id);
            Check(sahalar.Bul(a.Id) == null && musteriler.Bul(m.Id) == null, "Field and customer delete");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), admin))
            {
                frm.Show(); Application.DoEvents();
                var id = kisi.MusteriId.Value;
                var u = new AbonelikService(database, kisi);
                var arena = sahalar.Listele().Single(x => x.Kapali);
                Check(svc.Hazirla(arena.Id, id, tarih, Saat(20), Saat(21), 2, 1).ToplamUcret == 1600m, "Standard demo price");
                u.Baslat(u.Getir(id), new AbonelikPaketi(3), f => f == 400m);
                Invoke(frm, "SayfayaGit", Field<NavigationPage>(frm, "musteriYonetimi"));
                Invoke(frm, "SayfayaGit", Field<NavigationPage>(frm, "rezervasyonGirisSayfasi"));
                Field<LookUpEdit>(frm, "sahaSec").EditValue = arena.Id;
                Field<LookUpEdit>(frm, "musteriSec").EditValue = id;
                Field<DateEdit>(frm, "macTarihi").DateTime = tarih;
                Field<ComboBoxEdit>(frm, "baslangic").Text = "20:00";
                Field<SpinEdit>(frm, "krampon").Value = 2;
                Field<SpinEdit>(frm, "eldiven").Value = 1;
                var label = Field<LabelControl>(frm, "fiyatTutari");
                var price = yon.Hazirla(arena.Id, id, tarih, Saat(20), Saat(21), 2, 1);
                Check(price.ToplamUcret == 1360m, "Subscription demo price");
                Check(label.Text == price.ToplamUcret.ToString("C2"), "Fresh subscription on first preview");
                void WaitPrice(decimal expected)
                {
                    var clock = Stopwatch.StartNew();
                    while (label.Text != expected.ToString("C2") && clock.Elapsed.TotalSeconds < 12)
                    {
                        Application.DoEvents();
                        Thread.Sleep(40);
                    }
                    Check(label.Text == expected.ToString("C2"), "Automatic price refresh " + expected);
                }
                var management = new AbonelikService(database, admin);
                management.Iptal(management.Getir(id));
                WaitPrice(1600m);
                u.Baslat(u.Getir(id), new AbonelikPaketi(3), f => true);
                WaitPrice(1360m);
                management.Iptal(management.Getir(id));
                try
                {
                    Invoke(frm, "RezervasyonKaydet", new object[] { null });
                    throw new Exception("Stale price was accepted");
                }
                catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException)
                {
                    Check(repo.Listele().Count == 0 && label.Text == 1600m.ToString("C2"), "Stale save blocked and preview corrected");
                }
                Invoke(frm, "SayfayaGit", Field<NavigationPage>(frm, "musteriYonetimi"));
                u.Baslat(u.Getir(id), new AbonelikPaketi(3), f => true);
                Invoke(frm, "SayfayaGit", Field<NavigationPage>(frm, "rezervasyonGirisSayfasi"));
                Check(label.Text == 1360m.ToString("C2"), "Refresh on navigation without clearing choices");
                svc.Kaydet(price, null);
                svc.KendiRezervasyonunuTasi(price, tarih, Saat(21));
                var ab = new AbonelikService(database, admin);
                var now = ab.Getir(id); ab.Baslat(now, new AbonelikPaketi(1), null);
                Check(ab.Getir(id).AbonelikBitisi == now.AbonelikBitisi.Value.AddMonths(1), "Admin extension after 3 month purchase");
                ab.Iptal(ab.Getir(id));
                Check(repo.Bul(price.Id).ToplamUcret == 1360m && !u.Getir(id).Abone, "Preserve booked price after move and admin cancel");
                arena.SaatlikUcret += 100m;
                sahalar.Guncelle(arena);
                WaitPrice(1700m);
                frm.Close();
            }

        }
    }
}
