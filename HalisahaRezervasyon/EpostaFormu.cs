using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal sealed class EpostaFormu : XtraForm
    {
        public EpostaFormu(KimlikService kimlik, Kullanici hesap)
        {
            var admin = hesap.AdminMi;
            Text = admin ? "E-posta ayarları" : "Hesabınıza e-posta ekleyin";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(475, admin ? 470 : 405);
            Tema.ArkaPlan(this, Arayuz.Panel);
            var panel = Arayuz.Duzen(1, admin ? 12 : 10);
            panel.Padding = new Padding(22, 12, 22, 12);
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
                Ekle(Arayuz.Etiket(ad, Arayuz.Vurgu, Arayuz.Koyu), 25);
                var kutu = new TextEdit { AccessibleName = ad };
                kutu.Properties.MaxLength = 254;
                Ekle(Arayuz.Alan(kutu), 43);
                return kutu;
            }
            Ekle(Arayuz.Etiket(Text, Arayuz.Bolum, Arayuz.Koyu), 38);
            var host = admin ? Alan("SMTP sunucusu") : null;
            var port = admin ? Alan("STARTTLS portu") : null;
            var adres = Alan(admin ? "Gönderici e-postası" : "E-posta");
            var tekrar = admin ? null : Alan("E-posta tekrar");
            var parola = Alan(admin ? "SMTP uygulama parolası" : "Mevcut parolanız");
            parola.Properties.UseSystemPasswordChar = true;
            if (admin)
            {
                port.Text = "587";
                try
                {
                    var ayar = EpostaGonderici.Oku();
                    host.Text = ayar.Sunucu;
                    port.Text = ayar.Port.ToString();
                    adres.Text = ayar.Adres;
                }
                catch (ArgumentException) { /* İlk kurulum */ }
            }
            var mesaj = Arayuz.Etiket(admin ? "Ayarlar bu Windows kullanıcısı için şifrelenerek saklanır." :
                "Giriş ve parola yenileme için kendi e-posta adresinizi kullanın.", Arayuz.Govde, Arayuz.Soluk);
            mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            Ekle(mesaj, 47);
            var kaydet = new YuvarlakDugme { Text = "Kaydet", Dock = DockStyle.Fill };
            var kapat = new YuvarlakDugme { Text = admin ? "Vazgeç" : "Daha sonra", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            Arayuz.DugmeBicimle(kaydet, Arayuz.Mavi, Color.White);
            Arayuz.DugmeBicimle(kapat, Arayuz.Zemin, Arayuz.Koyu);
            Ekle(kaydet, 43);
            Ekle(kapat, 43);
            AcceptButton = kaydet;
            CancelButton = kapat;
            FormClosing += (s, e) => e.Cancel = !panel.Enabled && e.CloseReason == CloseReason.UserClosing;
            kaydet.Click += async (s, e) =>
            {
                if (!panel.Enabled) return;
                panel.Enabled = false;
                try
                {
                    var posta = KimlikService.AdresDogrula(adres.Text);
                    var sifre = parola.Text;
                    if (admin)
                    {
                        if (!int.TryParse(port.Text, out int no)) throw new ArgumentException("Port numarasını kontrol edin.");
                        new EpostaGonderici(host.Text, no, posta, sifre).Kaydet();
                    }
                    else
                    {
                        if (posta != KimlikService.AdresDogrula(tekrar.Text)) throw new ArgumentException("Adresler eşleşmiyor.");
                        await Task.Run(() => kimlik.AdresEkle(hesap, sifre, posta));
                    }
                }
                catch (ArgumentException hata) { mesaj.Text = hata.Message; return; }
                catch (Exception hata) { Program.HataGoster(this, hata); return; }
                finally { panel.Enabled = true; }
                DialogResult = DialogResult.OK;
            };
        }
    }
}
