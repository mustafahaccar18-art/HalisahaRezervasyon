using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private readonly AbonelikService abonelikler;
        private SimpleButton abonelikDugmesi;

        private void AbonelikMenusunuKur()
        {
            abonelikDugmesi = Dugme("Aboneliğim", () => AbonelikAc(AktifKullanici.MusteriId.Value));
            abonelikDugmesi.Dock = DockStyle.None;
            abonelikDugmesi.Size = new Size(171, 36);
            musteriMenusu.Controls.Add(abonelikDugmesi);
            musteriMenusu.AutoScroll = true;
            AboneligiYenile();
        }

        private void AboneligiYenile()
        {
            var yeni = abonelikler.Getir(AktifKullanici.MusteriId.Value);
            var metin = yeni.Abone ? "Aboneliğim · %15" : "Aboneliğim";
            if (yeni.AboneSurum == musteriProfili.AboneSurum && abonelikDugmesi.Text == metin &&
                abonelikDugmesi.ToolTip == yeni.AbonelikDurumu) return;
            musteriProfili = yeni;
            abonelikDugmesi.Text = metin;
            abonelikDugmesi.ToolTip = yeni.AbonelikDurumu;
            MusteriOzetiniYenile();
        }

        private void AbonelikAc(int id)
        {
            var m = abonelikler.Getir(id);
            bool admin = AktifKullanici.AdminMi;
            bool suresiz = m.Abone && !m.AboneBitisUtc.HasValue;
            using (var form = new XtraForm
            {
                Text = admin ? "Aboneliği yönet" : "Aboneliğim",
                ClientSize = new Size(564, admin && m.Abone ? 454 : 408), StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                ShowInTaskbar = false, Padding = new Padding(16), Icon = Icon
            })
            {
                Tema.ArkaPlan(form, Arayuz.Zemin);
                var alan = Arayuz.Duzen(1, 8);
                foreach (var h in new[] { 40, 55, 37, 62, 57, 50, admin && m.Abone ? 46 : 0 }) Arayuz.SabitSatir(alan, h);
                Arayuz.EsnekSatir(alan);
                form.Controls.Add(Arayuz.KartOlustur(alan, new Padding(18, 12, 18, 12)));
                alan.Controls.Add(Etiket(m.AdSoyad.Replace("&", "&&") + "  ·  " + m.AbonelikDurumu, true), 0, 0);
                var tarih = m.AbonelikBitisi.HasValue
                    ? $"Başlangıç  {m.AboneBaslangicUtc?.ToLocalTime():dd.MM.yyyy HH:mm}    Bitiş  {m.AbonelikBitisi:dd.MM.yyyy HH:mm}"
                    : suresiz ? "Süresiz aboneliğiniz devam ediyor." : "Aktif paket yok.";
                var bilgi = Etiket(tarih + "\nYeni maçlarda saha ve ekipman toplamına %15 indirim.");
                bilgi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                alan.Controls.Add(bilgi, 0, 1);
                alan.Controls.Add(Etiket(m.Abone ? "Aboneliği uzat" : "Paket seç", true), 0, 2);
                var paketler = Arayuz.Duzen(3, 1);
                alan.Controls.Add(paketler, 0, 3);
                var ozet = Etiket("");
                ozet.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
                alan.Controls.Add(ozet, 0, 4);
                var secenekler = new[] { new AbonelikPaketi(1), new AbonelikPaketi(3), new AbonelikPaketi(12) };
                var dugmeler = new SimpleButton[3];
                AbonelikPaketi secili = null;
                var onay = Dugme(admin ? "Paketi tanımla" : "Test ödemesine geç", () =>
                {
                    if (admin && XtraMessageBox.Show(form, $"{m.AdSoyad} için {secili.Ad.ToLower()} paket tanımlansın mı?",
                        "Abonelik", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    bool Ode(decimal fiyat)
                    {
                        using (var odeme = new OdemeFormu(secili.Ad + " abonelik", DateTime.Today,
                            "Yeni maçlarda %15 indirim", fiyat, true))
                            return odeme.ShowDialog(form) == DialogResult.OK;
                    }
                    if (abonelikler.Baslat(m, secili, Ode)) form.DialogResult = DialogResult.OK;
                }, true);
                alan.Controls.Add(onay, 0, 5);
                void Sec(int s)
                {
                    secili = secenekler[s];
                    for (int j = 0; j < 3; j++)
                        Arayuz.DugmeBicimle(dugmeler[j], j == s ? Arayuz.Mavi : Arayuz.AcikMavi,
                            j == s ? Color.White : Arayuz.Koyu);
                    var bitis = AbonelikService.Bitis(m, secili, DateTime.UtcNow).ToLocalTime();
                    ozet.Text = $"Yeni bitiş   {bitis:dd.MM.yyyy HH:mm}\n" +
                        (admin ? "Yönetici tanımı için ödeme alınmaz." : "Test ödemesi · Otomatik yenileme ve tahsilat yok.");
                }
                for (int i = 0; i < 3; i++)
                {
                    int s = i;
                    var paket = secenekler[i];
                    var fiyat = paket.Fiyat.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
                    paketler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
                    dugmeler[i] = Dugme($"{paket.Ad}   {fiyat} TL", () => Sec(s));
                    paketler.Controls.Add(dugmeler[i], i, 0);
                }
                if (suresiz)
                {
                    paketler.Enabled = onay.Enabled = false;
                    ozet.Text = "Süresiz abonelik için yeni paket gerekmez.";
                }
                else Sec(0);
                if (admin && m.Abone)
                    alan.Controls.Add(Dugme("Aboneliği sonlandır", () =>
                    {
                        if (XtraMessageBox.Show(form, $"{m.AdSoyad} için indirim hemen sona erecek. Onaylıyor musunuz?",
                            "Abonelik", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                        abonelikler.Iptal(m);
                        form.DialogResult = DialogResult.OK;
                    }, silme: true), 0, 6);
                var kapat = Dugme("Kapat", form.Close);
                alan.Controls.Add(kapat, 0, 7);
                form.CancelButton = kapat;
                if (form.ShowDialog(this) != DialogResult.OK) return;
            }
            var guncel = abonelikler.Getir(id);
            var sonuc = guncel.Abone ? $"Abonelik aktif · %15 indirim · Bitiş {guncel.AbonelikBitisi:dd.MM.yyyy HH:mm}"
                : "Abonelik sonlandırıldı.";
            if (admin) VeriDegisti(sonuc, MusteriFormunuTemizle);
            else
            {
                AboneligiYenile();
                BildirimSayisiniYenile();
                DurumYaz(sonuc);
            }
            XtraMessageBox.Show(this, sonuc, "Abonelik", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
