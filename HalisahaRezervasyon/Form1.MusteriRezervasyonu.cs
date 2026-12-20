using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    public partial class Form1
    {
        private readonly LookUpEdit musteriSahaSecimi = new LookUpEdit();
        private readonly DateEdit musteriTarihSecimi = new DateEdit();
        private readonly SpinEdit musteriKramponAdedi = new SpinEdit();
        private readonly SpinEdit musteriEldivenAdedi = new SpinEdit();
        private readonly LabelControl secimBilgisi = Arayuz.Etiket("Müsait bir saat seçin", Arayuz.Vurgu, Arayuz.Koyu);
        private readonly LabelControl musteriToplam = Arayuz.Etiket("—", Arayuz.Buyuk, Arayuz.Mavi);
        private readonly LabelControl musaitlikOzeti = Arayuz.Etiket(string.Empty, Arayuz.Vurgu, Arayuz.Soluk);
        private readonly LabelControl rezervasyonSonucu = Arayuz.Etiket(string.Empty, Arayuz.Vurgu, Arayuz.MusaitMetin);
        private readonly YuvarlakDugme[] saatKutulari = new YuvarlakDugme[12];
        private SimpleButton rezervasyonDugmesi;
        private SimpleButton ilkYariDugmesi;
        private SimpleButton ikinciYariDugmesi;
        private bool ikinciYari = DateTime.Now.Hour >= 12;
        private TimeSpan? secilenSaat;
        private Dictionary<TimeSpan, bool> musaitSaatler = new Dictionary<TimeSpan, bool>();
        private Dictionary<int, Saha> musteriSahalari;
        private Musteri musteriProfili;
        private readonly LabelControl toplamBasligi = Arayuz.Etiket("Toplam tutar", Arayuz.Vurgu, Arayuz.Koyu);

        private void MusteriRezervasyonEkraniniKur()
        {
            var sayfa = SayfaEkle("Saha rezervasyonu");
            rezervasyonGirisSayfasi = sayfa;
            var govde = Arayuz.Duzen(1, 2);
            Tema.ArkaPlan(govde, Arayuz.Zemin);
            govde.Padding = new Padding(20, 14, 20, 12);
            Arayuz.SabitSatir(govde, 90);
            Arayuz.EsnekSatir(govde);
            var cerceve = Arayuz.Duzen(3, 2);
            Tema.ArkaPlan(cerceve, Arayuz.Zemin);
            cerceve.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cerceve.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20));
            cerceve.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Arayuz.SabitSatir(cerceve, 20);
            Arayuz.EsnekSatir(cerceve);
            cerceve.Controls.Add(govde, 1, 0);
            cerceve.SizeChanged += (sender, e) =>
            {
                cerceve.ColumnStyles[1].Width = Math.Min(cerceve.ClientSize.Width, Math.Max(1100, 1400 * DeviceDpi / 96));
                cerceve.RowStyles[0].Height = Math.Min(cerceve.ClientSize.Height, Math.Max(600, 650 * DeviceDpi / 96));
            };
            sayfa.Controls.Add(cerceve);

            var baslik = Arayuz.Duzen(2, 2);
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            baslik.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 188));
            var desen = new SahaDeseni();
            baslik.Controls.Add(desen, 1, 0);
            baslik.SetRowSpan(desen, 2);
            Arayuz.SabitSatir(baslik, 42);
            Arayuz.EsnekSatir(baslik);
            baslik.Controls.Add(Arayuz.Etiket("Saha rezervasyonu", Arayuz.Baslik, Color.White), 0, 0);
            baslik.Controls.Add(Arayuz.Etiket("Maçlar tam saatte başlar ve 1 saat sürer.", Arayuz.Govde, Arayuz.AcikMetin), 0, 1);
            var baslikKarti = Arayuz.KartOlustur(baslik, new Padding(21, 5, 18, 7), Arayuz.Gece);
            baslikKarti.Margin = new Padding(0, 0, 0, 10);
            govde.Controls.Add(baslikKarti, 0, 0);

            var islemAlani = Arayuz.Duzen(2, 1);
            islemAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            islemAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 329));
            govde.Controls.Add(islemAlani, 0, 1);
            var saatler = Arayuz.Duzen(1, 4);
            Arayuz.SabitSatir(saatler, 69);
            Arayuz.SabitSatir(saatler, 43);
            Arayuz.SabitSatir(saatler, 30);
            Arayuz.EsnekSatir(saatler);
            var kart = Arayuz.KartOlustur(saatler, new Padding(15, 9, 15, 12));
            kart.Margin = new Padding(0, 0, 12, 0);
            islemAlani.Controls.Add(kart, 0, 0);

            LookupHazirla(musteriSahaSecimi, nameof(Saha.SecimAdi), "Saha seçin");
            TarihHazirla(musteriTarihSecimi);
            musteriTarihSecimi.Properties.MinValue = DateTime.Today;
            musteriTarihSecimi.DateTime = DateTime.Today;
            var filtreler = Arayuz.Duzen(2, 1);
            filtreler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            filtreler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168));
            filtreler.Controls.Add(AlanPaneli("Saha", musteriSahaSecimi), 0, 0);
            filtreler.Controls.Add(AlanPaneli("Tarih", musteriTarihSecimi), 1, 0);
            saatler.Controls.Add(filtreler, 0, 0);

            var saatAraligi = Arayuz.Duzen(4, 1);
            saatAraligi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            saatAraligi.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            saatAraligi.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            saatAraligi.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            saatAraligi.Controls.Add(Etiket("Başlangıç saati", true), 0, 0);
            ilkYariDugmesi = Dugme("00:00–12:00", () => SaatYarisiniSec(false));
            ikinciYariDugmesi = Dugme("12:00–24:00", () => SaatYarisiniSec(true));
            saatAraligi.Controls.Add(Dugme("Yenile", () => SaatleriYenile(true)), 1, 0);
            saatAraligi.Controls.Add(ilkYariDugmesi, 2, 0);
            saatAraligi.Controls.Add(ikinciYariDugmesi, 3, 0);
            saatler.Controls.Add(saatAraligi, 0, 1);
            saatler.Controls.Add(musaitlikOzeti, 0, 2);
            var saatIzgarasi = Arayuz.Duzen(4, 3);
            for (var i = 0; i < 4; i++)
                saatIzgarasi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            for (var i = 0; i < 3; i++)
                Arayuz.EsnekSatir(saatIzgarasi, 100 / 3);
            for (var i = 0; i < saatKutulari.Length; i++)
            {
                var kutu = new YuvarlakDugme { Dock = DockStyle.Fill, Margin = new Padding(4) };
                kutu.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                kutu.AppearanceDisabled.TextOptions.WordWrap = WordWrap.Wrap;
                kutu.Click += (sender, e) => IslemYap(() => RezervasyonSaatiniSec((SimpleButton)sender));
                saatKutulari[i] = kutu;
                saatIzgarasi.Controls.Add(kutu, i % 4, i / 4);
            }
            saatler.Controls.Add(saatIzgarasi, 0, 3);

            RezervasyonOzetiniKur(islemAlani);
            SahaDurumlariniYenile();
            musteriProfili = musteriler.Bul(AktifKullanici.MusteriId.Value)
                ?? throw new InvalidOperationException("Hesabınıza ait müşteri profili bulunamadı.");
            foreach (var secici in new BaseEdit[] { musteriSahaSecimi, musteriTarihSecimi })
                secici.EditValueChanged += (sender, e) => { if (!sahaYukleniyor) IslemYap(() => SaatleriYenile()); };
            musteriKramponAdedi.EditValueChanged += (sender, e) => IslemYap(MusteriOzetiniYenile);
            musteriEldivenAdedi.EditValueChanged += (sender, e) => IslemYap(MusteriOzetiniYenile);
        }

        private void RezervasyonOzetiniKur(TableLayoutPanel islemAlani)
        {
            var ozet = Arayuz.Duzen(1, 8);
            Arayuz.SabitSatir(ozet, 39);
            Arayuz.SabitSatir(ozet, 48);
            Arayuz.SabitSatir(ozet, 65);
            Arayuz.SabitSatir(ozet, 65);
            Arayuz.SabitSatir(ozet, 81);
            Arayuz.SabitSatir(ozet, 44);
            Arayuz.SabitSatir(ozet, 55);
            Arayuz.EsnekSatir(ozet);
            ozet.AutoScroll = true;
            ozet.Controls.Add(Etiket("Rezervasyon özeti", true), 0, 0);
            secimBilgisi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozet.Controls.Add(secimBilgisi, 0, 1);
            SpinHazirla(musteriKramponAdedi, 0, Rezervasyon.AzamiEkipmanAdedi, 1);
            SpinHazirla(musteriEldivenAdedi, 0, Rezervasyon.AzamiEkipmanAdedi, 1);
            ozet.Controls.Add(AlanPaneli($"Krampon adedi · {Ucretlendirme.KramponUcreti:N0} TL / adet", musteriKramponAdedi), 0, 2);
            ozet.Controls.Add(AlanPaneli($"Eldiven adedi · {Ucretlendirme.EldivenUcreti:N0} TL / adet", musteriEldivenAdedi), 0, 3);

            var fiyat = Arayuz.Duzen(1, 2);
            Arayuz.SabitSatir(fiyat, 23);
            Arayuz.EsnekSatir(fiyat);
            fiyat.Controls.Add(toplamBasligi, 0, 0);
            fiyat.Controls.Add(musteriToplam, 0, 1);
            var fiyatKarti = Arayuz.KartOlustur(fiyat, new Padding(13, 5, 8, 7), Arayuz.AcikMavi);
            fiyatKarti.Margin = new Padding(0, 0, 0, 6);
            ozet.Controls.Add(fiyatKarti, 0, 4);
            rezervasyonDugmesi = Dugme("Ödemeye geç", MusteriRezervasyonKaydet, true);
            rezervasyonDugmesi.ToolTip = "Ödeme adımı yalnızca test kartıyla çalışır.";
            Tema.Bagla(rezervasyonDugmesi, "pasif", () => Arayuz.RenkAyarla(rezervasyonDugmesi.AppearanceDisabled, Arayuz.AcikMavi, Arayuz.Soluk));
            ozet.Controls.Add(rezervasyonDugmesi, 0, 5);
            rezervasyonSonucu.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozet.Controls.Add(rezervasyonSonucu, 0, 6);
            islemAlani.Controls.Add(Arayuz.KartOlustur(ozet, new Padding(16, 9, 16, 10)), 1, 0);
        }

        private static TableLayoutPanel AlanPaneli(string baslik, Control alan)
        {
            var panel = Arayuz.Duzen(1, 2);
            panel.Padding = new Padding(3, 0, 6, 3);
            Arayuz.SabitSatir(panel, 23);
            Arayuz.EsnekSatir(panel);
            panel.Controls.Add(Arayuz.Etiket(baslik, Arayuz.Kucuk, Arayuz.Koyu), 0, 0);
            alan.Dock = DockStyle.Fill;
            alan.Margin = new Padding(0, 2, 0, 0);
            panel.Controls.Add(Arayuz.Alan(alan), 0, 1);
            return panel;
        }

        private bool sahaYukleniyor;

        private bool SahaDurumlariniYenile()
        {
            var liste = sahalar.Listele();
            if (musteriSahalari != null && liste.Count == musteriSahalari.Count &&
                liste.All(s => musteriSahalari.TryGetValue(s.Id, out var eski) &&
                    s.Ad == eski.Ad && s.Durum == eski.Durum && s.SaatlikUcret == eski.SaatlikUcret))
                return false;
            var secim = musteriSahaSecimi.EditValue as int?;
            sahaYukleniyor = true;
            try
            {
                musteriSahalari = liste.ToDictionary(s => s.Id);
                musteriSahaSecimi.Properties.DataSource = liste;
                if (secim.HasValue && musteriSahalari.ContainsKey(secim.Value))
                    musteriSahaSecimi.EditValue = secim;
                else
                {
                    secilenSaat = null;
                    musteriSahaSecimi.EditValue = (liste.FirstOrDefault(s => s.Aktif) ?? liste.FirstOrDefault())?.Id;
                }
            }
            finally { sahaYukleniyor = false; }
            return true;
        }

        private void SaatleriYenile(bool secimiKoru = false)
        {
            SahaDurumlariniYenile();
            var onceki = secimiKoru ? secilenSaat : null;
            rezervasyonSonucu.Text = string.Empty;
            musaitSaatler = musteriSahaSecimi.EditValue is int sahaId && musteriTarihSecimi.EditValue is DateTime tarih
                ? rezervasyonService.MusaitSaatler(sahaId, tarih, RezervasyonService.MacSuresi)
                : new Dictionary<TimeSpan, bool>();
            secilenSaat = onceki is TimeSpan saat && musaitSaatler.TryGetValue(saat, out var musait) && musait ? onceki : null;
            SaatKartlariniYenile();
            MusteriOzetiniYenile();
        }

        private void SaatYarisiniSec(bool ogledenSonra)
        {
            ikinciYari = ogledenSonra;
            secilenSaat = null;
            SaatKartlariniYenile();
            MusteriOzetiniYenile();
        }

        private void SaatKartlariniYenile()
        {
            Arayuz.DugmeBicimle(ilkYariDugmesi, ikinciYari ? Arayuz.AcikMavi : Arayuz.Mavi, ikinciYari ? Arayuz.Koyu : Color.White);
            Arayuz.DugmeBicimle(ikinciYariDugmesi, ikinciYari ? Arayuz.Mavi : Arayuz.AcikMavi, ikinciYari ? Color.White : Arayuz.Koyu);
            var ilkDakika = ikinciYari ? 720 : 0;
            var musaitSayisi = 0;
            var doluSayisi = 0;
            var gorunenSaatler = musaitSaatler.Keys.Where(t => t.TotalMinutes >= ilkDakika &&
                t.TotalMinutes < ilkDakika + 720).OrderBy(t => t).ToArray();
            for (var i = 0; i < saatKutulari.Length; i++)
            {
                var saat = i < gorunenSaatler.Length ? gorunenSaatler[i] : TimeSpan.MinValue;
                var kutu = saatKutulari[i];
                var goster = musaitSaatler.TryGetValue(saat, out var musait);
                kutu.Visible = goster;
                kutu.Tag = goster && musait ? (object)saat : null;
                if (!goster)
                    continue;

                var secili = secilenSaat == saat;
                var durumMetni = musait ? secili ? "Seçildi" : "Müsait" : "Dolu";
                kutu.Text = $"{SaatMetni(saat)}–{SaatMetni(saat + RezervasyonService.MacSuresi)}";
                kutu.AltMetin = durumMetni;
                kutu.Invalidate();
                kutu.AccessibleName = $"{kutu.Text}, {durumMetni}";
                Arayuz.DugmeBicimle(kutu,
                    secili ? Arayuz.Mavi : musait ? Arayuz.MusaitZemin : Arayuz.DoluZemin,
                    secili ? Color.White : musait ? Arayuz.MusaitMetin : Arayuz.DoluMetin);
                Tema.Bagla(kutu, "dolu", () => Arayuz.RenkAyarla(kutu.AppearanceDisabled, Arayuz.DoluZemin, Arayuz.DoluMetin));
                kutu.AppearanceDisabled.Font = Arayuz.Vurgu;
                kutu.Enabled = musait;
                if (musait)
                    musaitSayisi++;
                else
                    doluSayisi++;
            }

            if (musteriSahaSecimi.EditValue is int id && musteriSahalari.TryGetValue(id, out var saha) && !saha.Aktif)
            {
                Arayuz.EtiketRengi(musaitlikOzeti, Arayuz.Mercan);
                musaitlikOzeti.Text = saha.Hizmet + " · Rezervasyon yapılamaz. Aktif bir saha seçin.";
                return;
            }
            Arayuz.EtiketRengi(musaitlikOzeti, Arayuz.Soluk);
            musaitlikOzeti.Text = musaitSayisi + doluSayisi > 0
                ? $"{musaitSayisi} müsait  ·  {doluSayisi} dolu"
                : musteriSahaSecimi.EditValue == null ? "Rezervasyon için saha seçin." : "Bu aralıkta seçilebilecek saat kalmadı.";
        }

        private void RezervasyonSaatiniSec(SimpleButton kutu)
        {
            if (!(kutu.Tag is TimeSpan saat))
                return;
            secilenSaat = saat;
            rezervasyonSonucu.Text = string.Empty;
            SaatKartlariniYenile();
            MusteriOzetiniYenile();
        }

        private void MusteriOzetiniYenile()
        {
            toplamBasligi.Text = musteriProfili?.Abone == true ? "Toplam · %15 indirimli" : "Toplam tutar";
            rezervasyonDugmesi.Enabled = secilenSaat.HasValue;
            Arayuz.DugmeBicimle(rezervasyonDugmesi, secilenSaat.HasValue ? Arayuz.Mavi : Arayuz.AcikMavi,
                secilenSaat.HasValue ? Color.White : Arayuz.Soluk);
            if (!(secilenSaat is TimeSpan ilk) || !(musteriSahaSecimi.EditValue is int sahaId) ||
                !musteriSahalari.TryGetValue(sahaId, out var saha))
            {
                secimBilgisi.Text = musteriSahaSecimi.EditValue is int id && musteriSahalari.TryGetValue(id, out var secim)
                    && !secim.Aktif ? secim.SecimAdi : "Müsait bir saat seçin";
                musteriToplam.Text = "—";
                return;
            }

            var son = ilk.Add(RezervasyonService.MacSuresi);
            secimBilgisi.Text = $"{saha.Ad.Replace("&", "&&")}\n{TarihOku(musteriTarihSecimi):dd.MM.yyyy}  ·  {SaatMetni(ilk)}–{SaatMetni(son)}";
            musteriToplam.Text = Ucretlendirme.Hesapla(saha, musteriProfili, ilk, son,
                (int)musteriKramponAdedi.Value, (int)musteriEldivenAdedi.Value).ToString("C2");
        }

        private void MusteriRezervasyonKaydet()
        {
            if (!(secilenSaat is TimeSpan ilk) || !(musteriSahaSecimi.EditValue is int sahaId))
                throw new InvalidOperationException("Önce saha ve müsait bir saat seçin.");

            var sure = RezervasyonService.MacSuresi;
            var tarih = TarihOku(musteriTarihSecimi);
            var gununSaatleri = rezervasyonService.MusaitSaatler(sahaId, tarih, sure);
            if (!gununSaatleri.TryGetValue(ilk, out var musait) || !musait)
            {
                SaatleriYenile();
                throw new InvalidOperationException("Bu saat artık uygun değil. Başka bir saat seçin.");
            }

            AboneligiYenile();
            var kayit = rezervasyonService.Hazirla(sahaId, AktifKullanici.MusteriId.Value,
                tarih, ilk, ilk.Add(sure),
                (int)musteriKramponAdedi.Value, (int)musteriEldivenAdedi.Value);
            using (var odeme = new OdemeFormu(musteriSahalari[sahaId].Ad, tarih,
                $"{SaatMetni(kayit.Baslangic)}–{SaatMetni(kayit.Bitis)}", kayit.ToplamUcret))
            {
                if (odeme.ShowDialog(this) != DialogResult.OK)
                    return;
            }

            try
            {
                rezervasyonService.Kaydet(kayit, null);
            }
            catch (SQLiteException hata) when (hata.Message.Contains("REZERVASYON_CAKISMASI"))
            {
                SaatleriYenile();
                throw;
            }

            musteriKramponAdedi.Value = musteriEldivenAdedi.Value = 0;
            SaatleriYenile();
            rezervasyonSonucu.Text = $"Rezervasyon onaylandı.\n{SaatMetni(kayit.Baslangic)}–{SaatMetni(kayit.Bitis)} · Tahsilat yapılmadı.";
        }
    }
}
