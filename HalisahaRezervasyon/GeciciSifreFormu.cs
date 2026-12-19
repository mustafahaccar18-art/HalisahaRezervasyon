using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal sealed class GeciciSifreFormu : XtraForm
    {
        public GeciciSifreFormu(KimlikService kimlik, Kullanici admin, Musteri musteri)
        {
            var telefonVar = !string.IsNullOrEmpty(Musteri.TelefonAnahtari(musteri.Telefon));
            Text = "Geçici şifre";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(510, 336);
            Tema.ArkaPlan(this, Arayuz.Panel);
            var panel = Arayuz.Duzen(1, 6);
            panel.Padding = new Padding(24, 16, 24, 16);
            Controls.Add(panel);
            foreach (var boy in new[] { 46, 32, 84, 44, 48, 48 }) Arayuz.SabitSatir(panel, boy);
            panel.Controls.Add(Arayuz.Etiket($"Müşteri #{musteri.Id} · {musteri.AdSoyad.Replace("&", "&&")}", Arayuz.Bolum, Arayuz.Koyu), 0, 0);
            panel.Controls.Add(Arayuz.Etiket(telefonVar ? "Kayıtlı telefon  ·  " + musteri.KayitliTelefon : "Telefon kayıtlı değil · Kimliği şahsen doğrulayın", Arayuz.Vurgu, telefonVar ? Arayuz.Mavi : Arayuz.Mercan), 0, 1);
            var mesaj = Arayuz.Etiket("Mevcut parola geçersiz olacak. Geçici şifre 30 dakika geçerlidir.", Arayuz.Govde, Arayuz.Koyu);
            mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            panel.Controls.Add(mesaj, 0, 2);
            var onay = new CheckEdit { Text = "Müşterinin kimliğini doğruladım", Dock = DockStyle.Fill };
            panel.Controls.Add(onay, 0, 3);
            var olustur = new YuvarlakDugme { Text = "Geçici şifre oluştur", Enabled = false, Dock = DockStyle.Fill };
            var kapat = new YuvarlakDugme { Text = "Vazgeç", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            Arayuz.DugmeBicimle(olustur, Arayuz.Mavi, Color.White);
            Arayuz.DugmeBicimle(kapat, Arayuz.Zemin, Arayuz.Koyu);
            panel.Controls.Add(olustur, 0, 4);
            panel.Controls.Add(kapat, 0, 5);
            CancelButton = kapat;
            onay.CheckedChanged += (s, e) => olustur.Enabled = onay.Checked;
            FormClosing += (s, e) => e.Cancel = !panel.Enabled && e.CloseReason == CloseReason.UserClosing;
            olustur.Click += async (s, e) =>
            {
                if (!onay.Checked || !panel.Enabled || Olusturuldu) return;
                panel.Enabled = false;
                try
                {
                    var sifre = await Task.Run(() => kimlik.GeciciSifreVer(admin, musteri.Id));
                    Olusturuldu = true;
                    mesaj.Text = "Şifre 30 dakika geçerli. Müşteriye doğrudan iletin. İlk girişte yeni parolasını belirlemesi gerekir.";
                    onay.Visible = olustur.Visible = false;
                    var sonuc = new TextEdit { Text = sifre, Dock = DockStyle.Fill, AccessibleName = "Geçici şifre" };
                    sonuc.Properties.ReadOnly = true;
                    sonuc.Properties.Appearance.Font = Arayuz.Bolum;
                    panel.Controls.Remove(onay);
                    panel.Controls.Add(sonuc, 0, 3);
                    onay.Dispose();
                    kapat.Text = "Kapat";
                }
                catch (Exception hata) { Program.HataGoster(this, hata); }
                finally { panel.Enabled = true; }
            };
        }

        public bool Olusturuldu { get; private set; }
    }
}
