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
        private static void Setup(string test, SqliteDatabase database)
        {
            string kod = null, hedef = null; int sayi = 0;
            var kimlik = new KimlikService(database, (adres, num) => { kod = num; hedef = adres; sayi++; });
            var parola = Guid.NewGuid().ToString("N").Substring(0, 16);
            Application.EnableVisualStyles();
            SkinManager.EnableFormSkins();
            Tema.Baslat(Path.Combine(test, "tema.txt"));
            WindowsFormsSettings.DefaultFont = Arayuz.Govde;
            Check(kimlik.DemoAdminAdSoyad() == null, "No embedded admin password");
            Reject<ArgumentException>(() => kimlik.IlkYoneticiyiOlustur("short"), "Reject short password");
            using (var init = new ParolaFormu(kimlik, null))
            {
                init.Shown += (sender, e) =>
                {
                    foreach (var input in Controls(init).OfType<TextEdit>()) input.Text = parola;
                    Controls(init).OfType<SimpleButton>().Single(b => b.Text == "Parolayı kaydet").PerformClick();
                };
                Check(init.ShowDialog() == DialogResult.OK, "First setup saved");
            }
            database.Hazirla();
            Check(kimlik.GirisYap(kimlik.DemoAdminAdSoyad(), parola, KullaniciRolu.Admin).AdminMi, "Admin login after restart");
            Reject<ArgumentException>(() => kimlik.IlkYoneticiyiOlustur(parola + "X"), "Prevent reinitialization");
            using (var login = new LoginForm(kimlik))
            using (var timer = new System.Windows.Forms.Timer { Interval = 200 })
            {
                int stage = 0;
                var sw = Stopwatch.StartNew();
                timer.Tick += (a, b) =>
                {
                    if (Field<bool>(login, "islemSuruyor")) return;
                    if (sw.Elapsed.TotalSeconds > 30 || stage > 2) { timer.Stop(); login.Close(); return; }
                    if (stage == 0)
                    {
                        Field<GirisDugmesi>(login, "kayitSec").PerformClick();
                        Field<TextEdit>(login, "adSoyad").Text = "Deneme Üye";
                        Field<TextEdit>(login, "parolaTekrar").Text = parola;
                    }
                    if (stage == 1)
                    {
                        Check(Field<LabelControl>(login, "durum").Text.Contains("zorunlu") && new MusteriRepository(database).Listele().Count == 0, "UI prevents missing phone");
                        Field<TextEdit>(login, "kayitTelefon").Text = "+90 (532) 123 45 67";
                    }
                    Field<TextEdit>(login, "parola").Text = parola;
                    stage++;
                    Field<GirisDugmesi>(login, "devam").PerformClick();
                };
                timer.Start();
                login.ShowDialog();
                timer.Stop();
                Check(login.AktifKullanici?.AdSoyad == "Deneme Üye", "Registration with phone then login with only name and password");
            }
            kimlik.SifreTalebi("Deneme Üye", "");
            var kayit = new MusteriRepository(database).Listele().Single();
            Check(kayit.SifreTalebi && kayit.Telefon == "05321234567", "Request uses normalized saved number");

        }
    }
}
