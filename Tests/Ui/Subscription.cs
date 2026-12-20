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
        private static void Subscription(string test, SqliteDatabase database)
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
            var musteriler = new MusteriRepository(database);
            Reject<UnauthorizedAccessException>(() => new YoneticiBildirimRepository(database, kisi), "Customer denied");
            using (var frm = new Form1(database, Path.Combine(test, "assistant.local.ini"), kisi))
            using (var timer = new System.Windows.Forms.Timer { Interval = 350 })
            {
                frm.Show(); Application.DoEvents();
                int step = 0;
                Exception hata = null;
                var btn = Field<SimpleButton>(frm, "abonelikDugmesi");
                var id = kisi.MusteriId.Value;
                SimpleButton Btn(Form f, string ad) => Controls(f).OfType<SimpleButton>().First(x => x.Text.StartsWith(ad));
                timer.Tick += (o, e) =>
                {
                    var win = Application.OpenForms.Cast<Form>().LastOrDefault(x => x != frm);
                    if (win == null) return;
                    try
                    {
                        if (step == 0 && win.Text == "Aboneliğim")
                        {
                            Btn(win, "3 aylık").PerformClick();
                            Application.DoEvents();
                            step = 1; Btn(win, "Test ödemesine geç").PerformClick();
                        }
                        else if (step == 1 && win is OdemeFormu)
                        {
                            Application.DoEvents();
                            Check(!Btn(win, "Test ödemesini").Enabled, "Card required");
                            step = 2; Btn(win, "Paketlere dön").PerformClick();
                        }
                        else if (step == 2 && win.Text == "Aboneliğim")
                        {
                            Check(!musteriler.Bul(id).Abone, "Back leaves customer standard");
                            step = 3; Btn(win, "Test ödemesine geç").PerformClick();
                        }
                        else if (step == 3 && win is OdemeFormu)
                        {
                            Btn(win, "Test kartını yükle").PerformClick(); step = 4; Btn(win, "Test ödemesini").PerformClick();
                        }
                        else if (step == 4)
                        {
                            Check(musteriler.Bul(id).Abone, "Payment activated subscription");
                            step = 5; win.Close();
                        }
                        else if (step == 5 && win.Text == "Aboneliği yönet")
                        {
                            Application.DoEvents();
                            Check(Btn(win, "Aboneliği sonlandır").Enabled, "Admin cancel enabled");
                            step = 6; win.Close();
                        }
                    }
                    catch (Exception ex) { hata = ex; win.Close(); }
                };
                timer.Start(); btn.PerformClick();
                if (hata != null) throw hata;
                Check(step == 5 && btn.Text.Contains("%15") && musteriler.Bul(id).PaketAy == 3, "Customer status refreshed");
                using (var yonet = new Form1(database, Path.Combine(test, "a.ini"), admin))
                {
                    yonet.Show(); Application.DoEvents();
                    typeof(Form1).GetMethod("AbonelikAc", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(yonet, new object[] { id });
                    yonet.Close();
                }
                timer.Stop(); if (hata != null) throw hata;
                Check(step == 6, "Admin management dialog");
                frm.Close();
            }

        }
    }
}
