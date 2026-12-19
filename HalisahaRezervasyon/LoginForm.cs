using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal sealed class LoginForm : XtraForm
    {
        private readonly KimlikService kimlik;
        private readonly TextEdit adSoyad = new TextEdit();
        private readonly TextEdit parola = new TextEdit();
        private LabelControl telefonEtiketi;
        private readonly TextEdit kayitTelefon = new TextEdit();
        private readonly TextEdit parolaTekrar = new TextEdit();
        private readonly LabelControl durum = Arayuz.Etiket("", null, Arayuz.Mercan);
        private readonly LabelControl baslik = Arayuz.Etiket("", Arayuz.Baslik, Arayuz.Koyu);
        private readonly GirisDugmesi devam = new GirisDugmesi("Giriş yap", 1);
        private readonly GirisDugmesi kayitSec = new GirisDugmesi("Hesap oluştur", 2);
        private readonly GirisDugmesi rolSec = new GirisDugmesi("Yönetici girişi");
        private readonly TableLayoutPanel form = Arayuz.Duzen(1, 13);
        private readonly TextEdit talepMesaji = new TextEdit();
        private KullaniciRolu rol;
        private readonly GirisDugmesi unuttum = new GirisDugmesi("Admin ile iletişim");
        private readonly CheckEdit goster = new CheckEdit { Text = "Göster", Dock = DockStyle.Right, Width = 88 };
        private bool talepModu;
        private bool kayitModu;
        private bool islemSuruyor;

        public LoginForm(KimlikService kimlik)
        {
            this.kimlik = kimlik;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Text = "Halısaha Rezervasyon Sistemi";
            ClientSize = new Size(964, 606);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Tema.ArkaPlan(this, Arayuz.Panel);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedSingle;

            talepMesaji.Properties.ReadOnly = true;
            talepMesaji.Text = "Şifremi unuttum. Geçici şifre rica ediyorum.";
            adSoyad.Properties.MaxLength = 120;
            kayitTelefon.Properties.MaxLength = 40;
            adSoyad.TextChanged += (s, e) =>
            {
                if (kayitModu || talepModu || !kayitTelefon.Visible) return;
                kayitTelefon.Text = "";
                form.GetControlFromPosition(0, 4).Visible = false;
                form.RowStyles[4].Height = 0;
            };
            parola.Properties.MaxLength = parolaTekrar.Properties.MaxLength = 128;
            parola.Properties.UseSystemPasswordChar = parolaTekrar.Properties.UseSystemPasswordChar = true;
            durum.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            var ana = Arayuz.Duzen(2, 1);
            ana.Padding = new Padding(14);
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 49));
            ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 51));
            ana.Controls.Add(new GirisSahaGorseli { Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, 0);
            form.Padding = new Padding(50, 2, 36, 2);
            var ust = Arayuz.Duzen(3, 1);
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
            var logo = new PictureBox { Margin = Padding.Empty, Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
                Anchor = AnchorStyles.Left, Size = new Size(28, 28) };
            logo.Disposed += (sender, e) => logo.Image.Dispose();
            ust.Controls.Add(logo, 0, 0);
            ust.Controls.Add(Arayuz.Etiket("Halısaha", Arayuz.Bolum, Arayuz.Koyu), 1, 0);
            var tema = Tema.Dugme();
            tema.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            tema.Cursor = Cursors.Hand;
            Arayuz.DugmeBicimle(tema, Arayuz.Panel, Arayuz.Koyu);
            ust.Controls.Add(tema, 2, 0);
            Arayuz.SabitSatir(form, 42);
            Arayuz.EsnekSatir(form, 46);
            Arayuz.SabitSatir(form, 62);
            form.Controls.Add(ust, 0, 0);
            form.Controls.Add(baslik, 0, 2);
            AlanEkle("Ad Soyad", adSoyad, 3);
            AlanEkle("Telefon", kayitTelefon, 4);
            AlanEkle("Yöneticiye gidecek mesaj", talepMesaji, 5);
            AlanEkle("Şifre", parola, 6);
            AlanEkle("Şifre tekrar", parolaTekrar, 7);
            Arayuz.SabitSatir(form, 48);
            Arayuz.SabitSatir(form, 52);
            Arayuz.SabitSatir(form, 50);
            Arayuz.SabitSatir(form, 44);
            Arayuz.EsnekSatir(form, 54);
            form.Controls.Add(durum, 0, 8);
            form.Controls.Add(devam, 0, 9);
            form.Controls.Add(kayitSec, 0, 10);
            var yardim = Arayuz.Duzen(2, 1);
            yardim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            yardim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            yardim.Controls.Add(unuttum, 0, 0);
            yardim.Controls.Add(rolSec, 1, 0);
            form.Controls.Add(yardim, 0, 11);
            unuttum.Click += (s, e) => EkraniGoster(KullaniciRolu.Musteri, talep: true);
            goster.CheckedChanged += (s, e) =>
                parola.Properties.UseSystemPasswordChar = parolaTekrar.Properties.UseSystemPasswordChar = !goster.Checked;
            devam.TabIndex = 8;
            kayitSec.TabIndex = 9;
            rolSec.TabIndex = 10;
            ust.TabIndex = 11;
            ana.Controls.Add(form, 1, 0);
            Controls.Add(ana);
            AcceptButton = devam;
            devam.Click += DevamEt;
            Shown += (sender, e) => adSoyad.Focus();
            FormClosing += (sender, e) => e.Cancel = islemSuruyor && e.CloseReason == CloseReason.UserClosing;
            kayitSec.Click += (sender, e) =>
                EkraniGoster(KullaniciRolu.Musteri, !talepModu && !kayitModu && rol == KullaniciRolu.Musteri);
            rolSec.Click += (sender, e) =>
            {
                try
                {
                    EkraniGoster(KullaniciRolu.Admin);
                    adSoyad.Text = kimlik.DemoAdminAdSoyad();
                    parola.Focus();
                }
                catch (Exception hata) { Program.HataGoster(this, hata); }
            };
            EkraniGoster(KullaniciRolu.Musteri);
        }

        public Kullanici AktifKullanici { get; private set; }

        private async void DevamEt(object sender, EventArgs e)
        {
            if (islemSuruyor) return;
            var isim = adSoyad.Text;
            var parolaMetni = parola.Text;
            var girisRolu = rol;
            var telefon = girisRolu == KullaniciRolu.Musteri ? kayitTelefon.Text : "";
            try
            {
                if (talepModu)
                {
                    GirisDurumunuAyarla(true);
                    await Task.Run(() => kimlik.SifreTalebi(isim, telefon));
                    EkraniGoster(KullaniciRolu.Musteri);
                    DurumGoster("Bilgiler eşleşirse mesaj yöneticiye iletilir. Geçici şifreyi yöneticiden şahsen alın.", Arayuz.Mavi);
                    return;
                }
                DurumGoster(kayitModu ? "Hesap oluşturuluyor…" : "Giriş doğrulanıyor…", Arayuz.Soluk);
                GirisDurumunuAyarla(true);
                if (kayitModu)
                {
                    if (parolaMetni != parolaTekrar.Text)
                        throw new ArgumentException("Parolalar eşleşmiyor.");

                    await Task.Run(() => kimlik.MusteriKaydet(isim, telefon, parolaMetni));
                    EkraniGoster(KullaniciRolu.Musteri);
                    adSoyad.Text = isim;
                    DurumGoster("Hesabınız oluşturuldu. Parolanızla giriş yapın.", Arayuz.Mavi);
                }
                else
                {
                    var hesap = await Task.Run(() => kimlik.GirisYap(isim, parolaMetni, girisRolu, telefon));
                    if (hesap.GeciciBitisUtc.HasValue || (hesap.AdminMi && parolaMetni.Length < 8))
                    {
                        parola.Text = "";
                        using (var degistir = new ParolaFormu(kimlik, hesap, parolaMetni))
                            if (degistir.ShowDialog(this) != DialogResult.OK)
                            {
                                DurumGoster("Giriş için yeni bir parola belirleyin.", Arayuz.Soluk);
                                return;
                            }
                    }
                    AktifKullanici = hesap;
                }
            }
            catch (ArgumentException exception)
            {
                if (exception is KimlikService.TelefonGerekliException)
                {
                    form.GetControlFromPosition(0, 4).Visible = true;
                    form.RowStyles[4].Height = 70 * DeviceDpi / 96f;
                }
                DurumGoster(exception.Message, Arayuz.Mercan);
            }
            catch (Exception exception)
            {
                durum.Text = string.Empty;
                Program.HataGoster(this, exception);
            }
            finally
            {
                GirisDurumunuAyarla(false);
            }

            if (AktifKullanici != null)
                DialogResult = DialogResult.OK;
        }

        private void DurumGoster(string metin, Color renk)
        {
            Arayuz.EtiketRengi(durum, renk);
            durum.Text = metin;
        }

        private void GirisDurumunuAyarla(bool mesgul)
        {
            islemSuruyor = UseWaitCursor = mesgul;
            form.Enabled = !mesgul;
        }

        private void EkraniGoster(KullaniciRolu yeniRol, bool kayit = false, bool talep = false)
        {
            if (rol != yeniRol) adSoyad.Text = "";
            rol = yeniRol;
            talepModu = talep;
            kayitModu = kayit;
            goster.Checked = false;
            bool admin = rol == KullaniciRolu.Admin;
            bool normal = !kayit && !admin && !talep;
            baslik.Text = talep ? "Şifremi unuttum" : kayit ? "Hesap oluştur" :
                admin ? "Yönetici girişi" : "Hoş geldiniz";
            devam.Text = talep ? "Mesajı gönder" : kayit ? "Kayıt ol" : "Giriş yap";
            kayitSec.Text = admin ? "Müşteri girişine dön" : kayit || talep ? "Girişe dön" : "Hesap oluştur";
            if (!talep) kayitTelefon.Text = "";
            telefonEtiketi.Text = kayitTelefon.AccessibleName = kayit ? "Telefon (zorunlu)" : "Kayıtlı telefon (isteğe bağlı)";
            kayitTelefon.Properties.NullValuePrompt = kayit ? "Örnek 0532 123 45 67" : "Aynı isimde hesap varsa girin";
            DurumGoster(talep ? "Yönetici kimliğinizi doğruladıktan sonra geçici şifrenizi size verebilir." : "", Arayuz.Soluk);
            parola.Text = parolaTekrar.Text = "";
            form.SuspendLayout();
            void Satir(int i, bool gorunur, int boy)
            {
                form.GetControlFromPosition(0, i).Visible = gorunur;
                form.RowStyles[i].Height = gorunur ? boy * DeviceDpi / 96f : 0;
            }
            Satir(4, kayit || talep, 70);
            Satir(5, talep, 70);
            Satir(6, !talep, 70);
            Satir(7, kayit, 70);
            Satir(11, normal, 44);
            form.ResumeLayout();
            adSoyad.Focus();
        }

        private void AlanEkle(string metin, TextEdit alan, int sira)
        {
            Arayuz.SabitSatir(form, 70);
            var satir = Arayuz.Duzen(1, 2);
            satir.TabIndex = sira;
            Arayuz.SabitSatir(satir, 26);
            Arayuz.EsnekSatir(satir);
            var etiket = Arayuz.Etiket(metin, Arayuz.Vurgu, Arayuz.Koyu);
            if (alan == kayitTelefon) telefonEtiketi = etiket;
            if (alan == parola)
            {
                var satirBasligi = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                satirBasligi.Controls.Add(etiket);
                satirBasligi.Controls.Add(goster);
                satir.Controls.Add(satirBasligi, 0, 0);
            }
            else satir.Controls.Add(etiket, 0, 0);
            alan.AccessibleName = metin;
            alan.Properties.AutoHeight = false;
            alan.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            alan.Properties.Appearance.Font = Arayuz.Govde;
            Tema.Bagla(alan, "Alan", () =>
            {
                alan.Properties.Appearance.BackColor = Tema.Yuzey(Arayuz.Panel);
                alan.Properties.Appearance.ForeColor = Tema.Yazi(Arayuz.Koyu);
            });
            var kart = Arayuz.KartOlustur(alan, new Padding(12, 4, 12, 4));
            kart.Margin = new Padding(0, 0, 0, 3);
            alan.Enter += (sender, e) => { kart.Vurgulu = true; kart.Invalidate(); };
            alan.Leave += (sender, e) => { kart.Vurgulu = false; kart.Invalidate(); };
            kart.Click += (sender, e) => alan.Focus();
            satir.Controls.Add(kart, 0, 1);
            form.Controls.Add(satir, 0, sira);
        }
    }
}
