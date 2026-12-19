using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal sealed class ParolaFormu : XtraForm
    {
        public ParolaFormu(KimlikService kimlik, Kullanici hesap, string girisParolasi = null)
        {
            var kurulum = hesap == null;
            Text = kurulum ? "İlk kurulum" : hesap.AdminMi ? "Yönetici parolası" : "Müşteri parolası";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            var ilkGiris = kurulum || girisParolasi != null;
            ClientSize = new Size(460, ilkGiris ? 403 : 473);
            Tema.ArkaPlan(this, Arayuz.Panel);
            var panel = Arayuz.Duzen(1, ilkGiris ? 9 : 11);
            panel.Padding = new Padding(24, 12, 24, 14);
            Controls.Add(panel);
            int satir = 0;
            void Ekle(Control kontrol, int boy)
            {
                Arayuz.SabitSatir(panel, boy);
                kontrol.TabIndex = satir;
                panel.Controls.Add(kontrol, 0, satir++);
            }
            TextEdit Alan(string ad)
            {
                Ekle(Arayuz.Etiket(ad, Arayuz.Vurgu, Arayuz.Koyu), 26);
                var kutu = new TextEdit { AccessibleName = ad };
                kutu.Properties.UseSystemPasswordChar = true;
                kutu.Properties.MaxLength = 128;
                Ekle(Arayuz.Alan(kutu), 44);
                return kutu;
            }
            Ekle(Arayuz.Etiket(kurulum ? "Yönetici parolası belirleyin" : ilkGiris ? "Yeni parola belirleyin" : "Parolayı değiştir",
                Arayuz.Baslik, Arayuz.Koyu), 54);
            var mevcut = ilkGiris ? null : Alan("Mevcut parola");
            var yeni = Alan("Yeni parola");
            var tekrar = Alan("Yeni parola tekrar");
            var goster = new CheckEdit { Text = "Parolaları göster", Dock = DockStyle.Fill };
            goster.CheckedChanged += (s, e) =>
            {
                foreach (var alan in new[] { mevcut, yeni, tekrar })
                    if (alan != null) alan.Properties.UseSystemPasswordChar = !goster.Checked;
            };
            Ekle(goster, 36);
            var mesaj = Arayuz.Etiket("En az 8 karakter kullanın.", Arayuz.Govde, Arayuz.Soluk);
            mesaj.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            Ekle(mesaj, 56);
            var kaydet = new YuvarlakDugme { Text = "Parolayı kaydet", Dock = DockStyle.Fill };
            var vazgec = new YuvarlakDugme { Text = "Vazgeç", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            Arayuz.DugmeBicimle(kaydet, Arayuz.Mavi, Color.White);
            Arayuz.DugmeBicimle(vazgec, Arayuz.Zemin, Arayuz.Koyu);
            Ekle(kaydet, 45);
            Ekle(vazgec, 43);
            AcceptButton = kaydet;
            CancelButton = vazgec;
            FormClosing += (s, e) => e.Cancel = !panel.Enabled && e.CloseReason == CloseReason.UserClosing;
            kaydet.Click += async (s, e) =>
            {
                if (!panel.Enabled) return;
                var eski = girisParolasi ?? mevcut?.Text;
                var parola = yeni.Text;
                try
                {
                    if (parola != tekrar.Text) throw new ArgumentException("Yeni parolalar eşleşmiyor.");
                    panel.Enabled = false;
                    mesaj.Text = "Parola kaydediliyor…";
                    await Task.Run(() =>
                    {
                        if (kurulum) kimlik.IlkYoneticiyiOlustur(parola);
                        else kimlik.ParolaDegistir(hesap, eski, parola);
                    });
                }
                catch (ArgumentException hata)
                {
                    Arayuz.EtiketRengi(mesaj, Arayuz.Mercan);
                    mesaj.Text = hata.Message;
                    return;
                }
                catch (Exception hata)
                {
                    mesaj.Text = "Parola kaydedilemedi.";
                    Program.HataGoster(this, hata);
                    return;
                }
                finally { panel.Enabled = true; }
                DialogResult = DialogResult.OK;
            };
        }
    }
}
