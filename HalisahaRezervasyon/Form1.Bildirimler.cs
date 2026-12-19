using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Repositories;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private BildirimRepository bildirimler;
        private SimpleButton bildirimDugmesi;
        private int okunmayan;

        private void BildirimleriKur(SqliteDatabase database)
        {
            bildirimler = new BildirimRepository(database, AktifKullanici);
            bildirimDugmesi = Dugme("Bildirimler", BildirimleriAc);
            bildirimDugmesi.Dock = DockStyle.None;
            bildirimDugmesi.Size = new Size(166, 36);
            musteriMenusu.Controls.Add(bildirimDugmesi);
            BildirimSayisiniYenile();

            var kontrol = new Timer { Interval = 10000 };
            kontrol.Tick += (s, e) =>
            {
                if (!Enabled) return;
                kontrol.Stop();
                try
                {
                    var yeni = BildirimSayisiniYenile();
                    var degisti = SahaDurumlariniYenile();
                    if (degisti) OnerileriTemizle();
                    if (yeni || degisti)
                    {
                        SaatleriYenile(true);
                        if (sayfalar.SelectedPage == kendiRezervasyonSayfasi)
                            MusteriListesiniYenile();
                    }
                }
                catch (Exception) { DurumYaz("Bildirimler yenilenemedi. Yeniden denenecek."); }
                finally { if (!IsDisposed) kontrol.Start(); }
            };
            Disposed += (s, e) => kontrol.Dispose();
            kontrol.Start();
        }

        private bool BildirimSayisiniYenile()
        {
            var sayi = bildirimler.OkunmayanSayisi();
            var yeni = sayi > okunmayan;
            okunmayan = sayi;
            bildirimDugmesi.Text = sayi == 0 ? "Bildirimler" : $"Bildirimler ({sayi})";
            Arayuz.DugmeBicimle(bildirimDugmesi, sayi > 0 ? Arayuz.Mercan : Arayuz.Zemin,
                sayi > 0 ? Color.White : Arayuz.Koyu);
            if (yeni) DurumYaz("Yeni rezervasyon bildiriminiz var. Bildirimler düğmesinden okuyabilirsiniz.");
            return yeni;
        }

        private void BildirimleriAc()
        {
            var mesajlar = bildirimler.Listele();
            using (var pencere = new XtraForm
            {
                Icon = this.Icon, Text = "Rezervasyon bildirimleri", ClientSize = new Size(600, 440),
                StartPosition = FormStartPosition.CenterParent, MinimizeBox = false,
                ShowInTaskbar = false, MinimumSize = new Size(400, 290)
            })
            {
                Tema.ArkaPlan(pencere, Arayuz.Panel);
                var panel = Arayuz.Duzen(1, 3);
                panel.Padding = new Padding(18);
                Arayuz.SabitSatir(panel, 48);
                Arayuz.EsnekSatir(panel);
                Arayuz.SabitSatir(panel, 48);
                panel.Controls.Add(Etiket("Bildirimler", true), 0, 0);
                var metin = new MemoEdit();
                metin.Properties.ReadOnly = true;
                metin.Text = mesajlar.Count == 0 ? "Henüz bildiriminiz yok." :
                    string.Join("\n\n──────────────────────────────\n\n", mesajlar.Select(m => m.Metin)).Replace("\n","\r\n");
                panel.Controls.Add(Arayuz.Alan(metin), 0, 1);
                var kapat = Dugme("Kapat", () => pencere.Close(), true);
                panel.Controls.Add(kapat, 0, 2);
                pencere.Controls.Add(panel);
                pencere.Shown += (s, e) => kapat.Focus();
                pencere.ShowDialog(this);
            }
            if (mesajlar.Count > 0) bildirimler.OkunduIsaretle(mesajlar[0].Id);
            BildirimSayisiniYenile();
            DurumYaz("Bildirimler güncellendi.");
        }
    }
}
