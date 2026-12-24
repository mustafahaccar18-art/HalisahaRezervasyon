using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Services;
using HalisahaRezervasyon.Repositories;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon
{
    // Yalnızca Demo.targets ile derlenir. Gerçek kullanıcı dosyalarını açmaz.
    internal static class Demo
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool kontrol = args.Contains("--kontrol");
            var yol = Path.Combine(Path.GetTempPath(), "HalisahaDemo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(yol);
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                DevExpress.Skins.SkinManager.EnableFormSkins();
                WindowsFormsSettings.DefaultFont = Arayuz.Govde;
                Tema.Baslat(Path.Combine(yol, "tema.txt"));
                var db = new SqliteDatabase(Path.Combine(yol, "demo.db"));
                db.Hazirla();
                var kimlik = new KimlikService(db);
                var parola = Guid.NewGuid().ToString("N");
                kimlik.MusteriKaydet("Demo Takımı", "05000000001", parola);
                var hesap = kimlik.GirisYap("Demo Takımı", parola, KullaniciRolu.Musteri);
                var alanlar = new SahaRepository(db);
                var sahalar = alanlar.Listele().OrderBy(s => s.Id).ToArray();
                var maclar = new RezervasyonRepository(db);
                var bugun = DateTime.Today;
                var basla = TimeSpan.FromHours(19);
                var bitir = TimeSpan.FromHours(20);
                void Ekle(Saha saha, int gun, int musteri) =>
                    maclar.Ekle(new Rezervasyon(saha.Id, musteri, bugun.AddDays(gun), basla, bitir,
                        0, 0, saha.UcretHesapla(basla, bitir)));
                for (int i = 1; i <= 30; i++)
                    Ekle(sahalar[(i-1) % sahalar.Length], -i, hesap.MusteriId.Value);
                var musteriler = new MusteriRepository(db);
                foreach (var saha in sahalar)
                {
                    var konuk = new Musteri("Konuk Takım " + saha.Ad, "0500000001" + saha.Id);
                    musteriler.Ekle(konuk);
                    Ekle(saha, 1, konuk.Id);
                }
                var yarin = bugun.AddDays(1);
                var sonuc = new OneriService(alanlar, maclar).TahminEt(yarin);
                if (!sonuc.ModelKullanildi || sonuc.GecmisMacSayisi != 30 ||
                    sonuc.YogunSaatler.First() != basla || sonuc.Sahalar.Count != 12 ||
                    sonuc.Sahalar.Any(s => s.Baslangic == basla) || maclar.Listele().Count != 33)
                    throw new InvalidOperationException("ML.NET demo verilerini doğrulayamadı.");
                using (var form = new Form1(db, Path.Combine(yol, "assistant.local.ini"), hesap))
                {
                    form.Shown += (s,e) => form.DemoyuAc(yarin);
                    if (kontrol)
                    {
                        var son = DateTime.UtcNow.AddSeconds(35);
                        using (var timer = new Timer { Interval = 250 })
                        {
                            timer.Tick += (s,e) => {
                                if (form.DemoHazir || DateTime.UtcNow > son) form.Close();
                            };
                            timer.Start();
                            Application.Run(form);
                            if (!form.DemoHazir) throw new Exception("Asistan ekranı doğrulanamadı.");
                        }
                    }
                    else Application.Run(form);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (kontrol) File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DemoError.log"), ex.ToString());
                else MessageBox.Show(ex.Message, "Demo açılamadı");
                return 1;
            }
            finally
            {
                System.Data.SQLite.SQLiteConnection.ClearAllPools();
                try { Directory.Delete(yol, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    public partial class Form1
    {
        internal bool DemoHazir { get; private set; }
        internal void DemoyuAc(DateTime hedef)
        {
            Text = "ML.NET DEMO • Geçici veriler";
            SayfayaGit(sayfalar.Pages.OfType<NavigationPage>().Single(p => p.Caption == "Yapay Zeka Asistanı"));
            oneriTarihi.DateTime = hedef;
            oneriOzeti.TextChanged += (s,e) => DemoHazir = oneriOzeti.Text.Contains("ML.NET · 30 geçmiş maç");
            OnerileriGetir();
        }
    }
}
