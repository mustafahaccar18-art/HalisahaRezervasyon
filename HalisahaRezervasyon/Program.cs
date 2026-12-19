using System;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using DevExpress.Skins;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                var kultur = CultureInfo.GetCultureInfo("tr-TR");
                Thread.CurrentThread.CurrentCulture = kultur;
                Thread.CurrentThread.CurrentUICulture = kultur;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, e) => HataGoster(null, e.Exception);
                SkinManager.EnableFormSkins();
                WindowsFormsSettings.DefaultFont = Arayuz.Govde;

                var klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "HalisahaRezervasyon");
                Tema.Baslat(Path.Combine(klasor, "arayuz-temasi.txt"));
                var database = new SqliteDatabase(Path.Combine(klasor, "halisaha.db"));
                database.Hazirla();
                OturumlariCalistir(database, Path.Combine(klasor, "assistant.local.ini"));
            }
            catch (Exception exception)
            {
                HataGoster(null, exception);
            }
        }

        private static void OturumlariCalistir(SqliteDatabase database, string ayarDosyasi)
        {
            var kimlik = new KimlikService(database);
            if (kimlik.DemoAdminAdSoyad() == null)
            {
                using (var kurulum = new ParolaFormu(kimlik, null))
                    if (kurulum.ShowDialog() != DialogResult.OK) return;
            }
            while (true)
            {
                Kullanici aktifKullanici;
                using (var giris = new LoginForm(kimlik))
                {
                    if (giris.ShowDialog() != DialogResult.OK)
                        return;
                    aktifKullanici = giris.AktifKullanici;
                }

                using (var ana = new Form1(database, ayarDosyasi, aktifKullanici))
                {
                    Application.Run(ana);
                    if (!ana.OturumKapatildi)
                        return;
                }
            }
        }

        internal static void HataGoster(IWin32Window owner, Exception exception)
        {
            var mesaj = exception.Message;
            if (exception is SQLiteException sqlite)
            {
                if (mesaj.Contains("MAC_TAM_SAAT"))
                    mesaj = RezervasyonService.SaatKurali;
                else if (mesaj.Contains("SAHA_TURU_SABIT"))
                    mesaj = "Saha türü oluşturulduktan sonra değiştirilemez.";
                else if (mesaj.Contains("SAHA_AKTIF_DEGIL"))
                    mesaj = "Saha şu anda rezervasyon kabul etmiyor. Aktif bir saha seçin.";
                else if (mesaj.Contains("REZERVASYON_CAKISMASI"))
                    mesaj = "Bu saha seçilen saat aralığında dolu. Başka bir saat veya saha seçin.";
                else if (mesaj.Contains("FOREIGN KEY constraint failed"))
                    mesaj = "Bağlı rezervasyonu veya kullanıcı hesabı bulunan kayıt silinemez. Seçilen saha ya da müşteri güncel olmayabilir.";
                else if (sqlite.ResultCode == SQLiteErrorCode.Busy || sqlite.ResultCode == SQLiteErrorCode.Locked)
                    mesaj = "Veritabanı başka bir işlem tarafından kullanılıyor. Biraz sonra tekrar deneyin.";
            }
            else if (exception is OperationCanceledException)
            {
                mesaj = "Asistan isteği zaman aşımına uğradı. Tekrar deneyin.";
            }

            XtraMessageBox.Show(owner, mesaj, "İşlem tamamlanamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
