using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;
using Bildirim = HalisahaRezervasyon.Repositories.YoneticiBildirimRepository.Bildirim;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private SimpleButton adminBildirim;
        private YoneticiBildirimRepository yoneticiBildirimleri;
        private int okunmayanMac;

        private void AdminSayaciniYenile()
        {
            int toplam = bekleyenTalep + okunmayanMac;
            adminBildirim.Text = toplam == 0 ? "Bildirimler" : $"Bildirimler ({toplam})";
            adminBildirim.ToolTip = $"Okunmamış rezervasyon bildirimi {okunmayanMac}  •  Bekleyen şifre talebi {bekleyenTalep}";
            Arayuz.DugmeBicimle(adminBildirim, toplam > 0 ? Arayuz.Mercan : Arayuz.AcikMavi,
                toplam > 0 ? Color.White : Arayuz.Koyu);
        }
        private int[] bekleyenIdler = Array.Empty<int>();

        private bool GeciciSifrePenceresi(IWin32Window sahip, int id, bool talepGerekli)
        {
            AdminGerekli();
            var musteri = musteriler.Bul(id) ?? throw new ArgumentException("Müşteri bulunamadı.");
            if (musteri.ParolaDurumu == "Hesap yok") throw new ArgumentException("Müşterinin giriş hesabı yok.");
            if (talepGerekli && !musteri.SifreTalebi) throw new ArgumentException("Bu talep zaten kapatılmış.");
            using (var pencere = new GeciciSifreFormu(kimlik, AktifKullanici, musteri))
            {
                pencere.ShowDialog(sahip);
                return pencere.Olusturuldu;
            }
        }

        private bool TalebiKapatmayiOnayla(IWin32Window sahip, int id)
        {
            AdminGerekli();
            var kayit = musteriler.Bul(id);
            if (kayit?.SifreTalebi != true) throw new ArgumentException("Bu talep zaten kapatılmış.");
            if (XtraMessageBox.Show(sahip, $"{kayit.AdSoyad} (#{id}) için talep, parola değişmeden kapatılsın mı?",
                "Şifre talebi", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return false;
            kimlik.TalebiKapat(AktifKullanici, id);
            return true;
        }

        private void AdminBildirimleriniAc()
        {
            AdminGerekli();
            using (var pencere = new XtraForm
            {
                Icon = Icon, Text = "Yönetici bildirimleri", ClientSize = new Size(950, 560),
                MinimumSize = new Size(760, 460), StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false, ShowInTaskbar = false
            })
            using (var saat = new Timer { Interval = 5000 })
            {
                Tema.ArkaPlan(pencere, Arayuz.Panel);
                var panel = Arayuz.Duzen(1, 6);
                panel.Padding = new Padding(22, 14, 22, 18);
                Arayuz.SabitSatir(panel, 48);
                Arayuz.EsnekSatir(panel, 60);
                Arayuz.SabitSatir(panel, 46);
                Arayuz.SabitSatir(panel, 36);
                Arayuz.EsnekSatir(panel, 40);
                Arayuz.SabitSatir(panel, 52);
                pencere.Controls.Add(panel);
                var ust = Arayuz.Duzen(2, 1);
                ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212));
                var macBaslik = Etiket("Rezervasyonlar", true);
                ust.Controls.Add(macBaslik, 0, 0);
                panel.Controls.Add(ust, 0, 0);
                var maclar = TabloOlustur();
                maclar.GridControl.Name = "RezervasyonBildirimleri";
                maclar.OptionsView.ShowFooter = false;
                maclar.OptionsCustomization.AllowFilter = false;
                maclar.OptionsCustomization.AllowSort = false;
                maclar.OptionsView.RowAutoHeight = true;
                var saatEditor = new DevExpress.XtraEditors.Repository.RepositoryItemMemoEdit();
                maclar.GridControl.RepositoryItems.Add(saatEditor);
                Sutun(maclar, nameof(Bildirim.Zaman), "İşlem zamanı").Width = 142;
                Sutun(maclar, nameof(Bildirim.No), "Maç").Width = 55;
                Sutun(maclar, nameof(Bildirim.Baslik), "İşlem").Width = 155;
                Sutun(maclar, nameof(Bildirim.Musteri), "Müşteri").Width = 140;
                Sutun(maclar, nameof(Bildirim.Saha), "Saha").Width = 130;
                Sutun(maclar, nameof(Bildirim.MacSaati), "Maç tarihi ve saati").ColumnEdit = saatEditor;
                panel.Controls.Add(maclar.GridControl, 0, 1);
                long sonId = 0;
                int gorunenOkunmayan = 0;
                SimpleButton okundu = null;
                okundu = Dugme("Okundu işaretle", () =>
                {
                    yoneticiBildirimleri.OkunduIsaretle(sonId);
                    MaclariYenile();
                });
                okundu.ToolTip = "Listedeki tüm rezervasyon bildirimlerini okundu işaretle";
                ust.Controls.Add(okundu, 1, 0);

                void MaclariYenile()
                {
                    var liste = yoneticiBildirimleri.Listele();
                    sonId = liste.FirstOrDefault()?.Id ?? 0;
                    gorunenOkunmayan = okunmayanMac = liste.Count(b => !b.Okundu);
                    AdminSayaciniYenile();
                    okundu.Enabled = okunmayanMac > 0;
                    macBaslik.Text = liste.Count == 0 ? "Henüz rezervasyon bildirimi yok" :
                        $"Rezervasyonlar  ·  {okunmayanMac} okunmamış";
                    IzgarayiDoldur(maclar, liste);
                    maclar.Columns[nameof(Bildirim.No)].MaxWidth = 58;
                    maclar.Columns[nameof(Bildirim.MacSaati)].Width = 245;
                    maclar.MoveFirst();
                }

                var baslik = Etiket("Şifre talepleri", true);
                var bilgi = Arayuz.Etiket("", Arayuz.Govde, Arayuz.Soluk);
                panel.Controls.Add(baslik, 0, 2);
                panel.Controls.Add(bilgi, 0, 3);

                var tablo = TabloOlustur();
                tablo.OptionsView.ShowFooter = false;
                tablo.OptionsCustomization.AllowFilter = false;
                tablo.RowHeight = 46;
                Sutun(tablo, nameof(Musteri.Id), "No").Width = 55;
                Sutun(tablo, nameof(Musteri.AdSoyad), "Müşteri").Width = 220;
                Sutun(tablo, nameof(Musteri.KayitliTelefon), "Kayıtlı telefon").Width = 185;
                Sutun(tablo, nameof(Musteri.ParolaDurumu), "Mesaj").Width = 190;
                panel.Controls.Add(tablo.GridControl, 0, 4);

                var alt = Arayuz.Duzen(3, 1);
                foreach (var oran in new[] { 42, 33, 25 })
                    alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, oran));
                SimpleButton sifre = null, kapat = null;
                sifre = Dugme("Geçici şifre ver", () => Islem(true), true);
                kapat = Dugme("Talebi kapat", () => Islem(false));
                var don = Dugme("Kapat", pencere.Close);
                alt.Controls.Add(sifre, 0, 0);
                alt.Controls.Add(kapat, 1, 0);
                alt.Controls.Add(don, 2, 0);
                panel.Controls.Add(alt, 0, 5);
                pencere.CancelButton = don;

                int[] gorunenIdler = Array.Empty<int>();
                void Yenile()
                {
                    var secim = (tablo.GetFocusedRow() as Musteri)?.Id;
                    var liste = musteriler.Listele();
                    var talepler = liste.Where(m => m.SifreTalebi).ToList();
                    MusteriTablosunuDoldur(liste);
                    gorunenIdler = bekleyenIdler;
                    IzgarayiDoldur(tablo, talepler);
                    tablo.Columns[nameof(Musteri.Id)].MaxWidth = 60;
                    if (secim.HasValue && talepler.Any(m => m.Id == secim))
                        tablo.FocusedRowHandle = tablo.LocateByValue(nameof(Musteri.Id), secim.Value);
                    baslik.Text = $"Şifre talepleri ({talepler.Count})";
                    bilgi.Text = talepler.Count == 0 ? "Bekleyen şifre talebi yok. Yeni talepler burada görünecek." :
                        "Müşteriyi kayıtlı numarasından arayın ve geçici şifre vermeden önce kimliğini doğrulayın.";
                    sifre.Enabled = kapat.Enabled = talepler.Count > 0;
                }

                void Islem(bool sifreVer)
                {
                    if (!(tablo.GetFocusedRow() is Musteri kayit)) return;
                    saat.Stop();
                    try
                    {
                        var sonuc = sifreVer ? GeciciSifrePenceresi(pencere, kayit.Id, true)
                            : TalebiKapatmayiOnayla(pencere, kayit.Id);
                        if (sonuc) DurumYaz(sifreVer ? "Geçici şifre oluşturuldu." : "Talep kapatıldı.");
                    }
                    finally
                    {
                        saat.Start();
                        Yenile();
                    }
                }

                saat.Tick += (s, e) =>
                {
                    if (!pencere.Enabled) return;
                    try
                    {
                        if (yoneticiBildirimleri.OkunmayanSayisi() != gorunenOkunmayan) MaclariYenile();
                        if (!kimlik.BekleyenMusteriIdleri(AktifKullanici).SequenceEqual(gorunenIdler)) Yenile();
                    }
                    catch (Exception) { bilgi.Text = "Bildirimler yenilenemedi. Tekrar denenecek."; }
                };
                MaclariYenile();
                Yenile();
                saat.Start();
                pencere.ShowDialog(this);
            }
        }
    }
}
