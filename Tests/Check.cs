using System;
using System.Linq;
using System.Data.SQLite;
using HalisahaRezervasyon.Repositories;
using System.IO;
using DevExpress.Spreadsheet;
using System.Collections.Generic;
using HalisahaRezervasyon.Services;
using HalisahaRezervasyon.Interfaces;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon
{
    internal static class Check
    {
        private class Veri<T> : List<T>, IRepository<T> where T : BaseEntity
        {
            public List<T> Listele() => this.ToList();
            public T Bul(int id) => this.Single(x => x.Id == id);
            public void Ekle(T x) => Add(x);
            public void Sil(int id) => Remove(Bul(id));
            public void Guncelle(T x) => throw new NotSupportedException();
        }

        private static void Dogrula(bool kosul, string ad)
        {
            if (!kosul) throw new Exception(ad);
            Console.WriteLine("PASS " + ad);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0) return UiTests.Run(args.Single());
            try
            {
                var sahalar = new Veri<Saha> {
                    new AcikSaha("Çınar", 900) { Id = 1 },
                    new KapaliSaha("İnci", 800) { Id = 2, Durum = HizmetDurumu.Bakimda }
                };
                var liste = new Veri<Rezervasyon>();
                var servis = new OneriService(sahalar, liste);
                var yarin = DateTime.Today.AddDays(1);
                Dogrula(!servis.TahminEt(yarin).ModelKullanildi, "Boş geçmiş");
                for (int i = 1; i <= 30; i++)
                    liste.Add(Mac(-i, 19));
                liste.Add(Mac(1, 9));
                liste.Add(Mac(-1, 11));
                liste.Last().Askida = true;
                var rapor = servis.TahminEt(yarin);
                Dogrula(rapor.ModelKullanildi && rapor.GecmisMacSayisi == 30, "ML.NET eğitim kümesi");
                Dogrula(rapor.YogunSaatler.First().Hours == 19, "Yoğun saat");
                Dogrula(rapor.Sahalar.Count == 12 && rapor.Sahalar.All(x => x.Saha.Aktif &&
                    x.Baslangic.Hours != 9 && x.Yogunluk >= 0 && x.Yogunluk <= 1), "Müsaitlik ve tahmin");
                liste.Add(Mac(1, 10));
                Dogrula(servis.TahminEt(yarin).Sahalar.All(x => x.Baslangic.Hours != 10), "Yeni rezervasyon");
                ModelOlcumu();
                AbonelikKontrol();
                RaporKontrol();
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static void Reddet<T>(Action islem, string ad) where T : Exception
        {
            try { islem(); }
            catch (T) { Dogrula(true, ad); return; }
            throw new Exception(ad);
        }

        private static void ModelOlcumu()
        {
            // İlk 56 günle bir kez eğit. Son 14 günün hiçbir sonucunu eğitime ekleme.
            var ilk = new DateTime(2026, 1, 1);
            var kesim = ilk.AddDays(56);
            var rng = new Random(241);
            var sahalar = new List<Saha> { new AcikSaha("A", 800) { Id = 1 }, new KapaliSaha("B", 900) { Id = 2 } };
            var saatler = Enumerable.Range(9, 14).Select(h => TimeSpan.FromHours(h)).ToList();
            var egitim = new List<Rezervasyon>();
            var test = new HashSet<(DateTime, int, TimeSpan)>();
            for (int i = 0; i < 70; i++)
            foreach (var t in saatler)
            foreach (var s in sahalar)
            {
                var gun = ilk.AddDays(i);
                var haftaSonu = gun.DayOfWeek == DayOfWeek.Saturday || gun.DayOfWeek == DayOfWeek.Sunday;
                double oran = t.Hours >= 18 && t.Hours <= 21 ? 0.68 : 0.09;
                if (haftaSonu) oran += 0.13;
                if (s.Id == 2 && t.Hours == 16) oran = 0.74;
                if (rng.NextDouble() >= oran) continue;
                if (gun < kesim) egitim.Add(new Rezervasyon(s.Id, 1, gun, t, t.Add(TimeSpan.FromHours(1)), 0, 0, 800));
                else test.Add((gun, s.Id, t));
            }
            var model = new DolulukModeli();
            double hata = 0, sabitHata = 0;
            double taban = egitim.Count / (56d * saatler.Count * sahalar.Count);
            int n = 0, dogru = 0;
            for (int i = 0; i < 14; i++)
            {
                var gun = kesim.AddDays(i);
                var olasilik = model.Tahmin(egitim, sahalar, saatler, kesim, gun);
                int k = 0;
                foreach (var t in saatler)
                foreach (var s in sahalar)
                {
                    int y = test.Contains((gun, s.Id, t)) ? 1 : 0;
                    double p = olasilik[k++];
                    hata += (p - y) * (p - y);
                    sabitHata += (taban - y) * (taban - y);
                    if ((p >= 0.5 ? 1 : 0) == y) dogru++;
                    n++;
                }
            }
            Console.WriteLine($"ML test={n} dolu={test.Count} dogru={dogru} Brier={hata/n:F5} sabit={sabitHata/n:F5}");
            Dogrula(egitim.All(x => x.Tarih < kesim) && n == 392, "Ayrı 14 günlük zaman testi");
            Dogrula(hata < sabitHata, "Sentetik veride ortalama doluluk tahmininden düşük Brier hatası");
            var bakim = new HashSet<(int, DateTime)>(egitim.Select(m => (m.SahaId, m.Tarih.Add(m.Baslangic))));
            Dogrula(model.Tahmin(egitim, sahalar, saatler, kesim, kesim, bakim) == null, "Kapalı saatler eğitimden çıkarılır");
        }

        private static void GecmisKontrol(SqliteDatabase db, int id)
        {
            long Sayi(string sql)
            {
                using (var c = db.Baglan())
                using (var cmd = new SQLiteCommand(sql, c)) return Convert.ToInt64(cmd.ExecuteScalar());
            }
            Dogrula(Sayi("PRAGMA user_version") == 11, "Şema 11");
            Dogrula(Sayi("SELECT SUM(TutarKurus) FROM TestOdemeleri WHERE Tur='Abonelik'") == 15000, "Yalnızca onaylı paket ödemesi");
            var repo = new SahaRepository(db);
            var saha = repo.Listele().First();
            saha.Durum = HizmetDurumu.Bakimda;
            repo.Guncelle(saha);
            Dogrula(Sayi("SELECT COUNT(*) FROM SahaKesintileri WHERE Bitis IS NULL") == 1, "Bakım başlangıcı");
            saha.Durum = HizmetDurumu.Aktif;
            repo.Guncelle(saha);
            Dogrula(Sayi("SELECT COUNT(*) FROM SahaKesintileri WHERE Bitis IS NOT NULL") == 1, "Bakım sonu");
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE SahaKesintileri SET Baslangic='2026-01-01 18:30:00',Bitis='2026-01-01 20:00:00'", c)) cmd.ExecuteNonQuery();
            var ilk = new DateTime(2026, 1, 1);
            var kapali = new KesintiRepository(db).KapaliSaatler(ilk, ilk.AddDays(1));
            Dogrula(kapali.Count == 2 && kapali.Contains((saha.Id, ilk.AddHours(18))), "Kısmi saat ve bitiş sınırı");
            var mac = new Rezervasyon(saha.Id, id, DateTime.Today.AddDays(1), TimeSpan.FromHours(12), TimeSpan.FromHours(13), 0, 0, 125.50m);
            var maclar = new RezervasyonRepository(db);
            maclar.MusteriEkle(mac);
            Dogrula(Sayi("SELECT TutarKurus FROM TestOdemeleri WHERE Tur='Maç'") == 12550, "Maç ödemesi kuruş olarak yazılır");
            maclar.Sil(mac.Id);
            Dogrula(Sayi("SELECT COUNT(*) FROM TestOdemeleri WHERE Tur='Maç' AND RezervasyonId IS NULL") == 1, "Silinen maçın ödeme kaydı korunur");
            var bos = IstatistikService.Hesapla(new DateTime(2024,2,1), new Rezervasyon[0], new[] { saha });
            Dogrula(bos.Kapasite == 696 && bos.Aylar.Count == 6 && bos.Tutar == 0, "Artık yılda boş ay kapasitesi");
        }

        private static void AbonelikKontrol()
        {
            var yol = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                var db = new SqliteDatabase(yol);
                db.Hazirla();
                var repo = new MusteriRepository(db);
                var eski = new AboneMusteri("Eski Üye", "05320000001");
                repo.Ekle(eski);
                // Sürüm 9'daki müşteri alanlarını ve mevcut süresiz üyeyi geri yükle.
                using (var c = db.Baglan())
                using (var cmd = new SQLiteCommand(@"DROP TRIGGER Kesinti_Ekle;
                    DROP TRIGGER Kesinti_Degistir;
                    DROP TABLE SahaKesintileri;
                    DROP TABLE TestOdemeleri;
                    ALTER TABLE Musteriler DROP COLUMN AboneSurum;
                    ALTER TABLE Musteriler DROP COLUMN PaketAy;
                    ALTER TABLE Musteriler DROP COLUMN AboneBitisUtc;
                    ALTER TABLE Musteriler DROP COLUMN AboneBaslangicUtc;
                    PRAGMA user_version=9;", c)) cmd.ExecuteNonQuery();
                db.Hazirla();
                Dogrula(repo.Bul(eski.Id).AbonelikDurumu == "Süresiz", "Sürüm 9 geçişi");
                var kimlik = new KimlikService(db);
                var sifre = Guid.NewGuid().ToString("N");
                kimlik.IlkYoneticiyiOlustur(sifre);
                kimlik.MusteriKaydet("Deneme Üye", "05320000002", sifre);
                var admin = kimlik.GirisYap(kimlik.DemoAdminAdSoyad(), sifre, KullaniciRolu.Admin);
                var uye = kimlik.GirisYap("Deneme Üye", sifre, KullaniciRolu.Musteri);
                var a = new AbonelikService(db, admin);
                var u = new AbonelikService(db, uye);
                var id = uye.MusteriId.Value;
                var ilk = u.Getir(id);
                var ay = new AbonelikPaketi(1);
                Reddet<ArgumentException>(() => new AbonelikPaketi(2), "Geçersiz paket");
                Reddet<UnauthorizedAccessException>(() => u.Getir(eski.Id), "Başkasının hesabı");
                Reddet<InvalidOperationException>(() => a.Baslat(a.Getir(eski.Id), ay, null), "Süresiz paket korunuyor");
                Dogrula(!u.Baslat(ilk, ay, null) && !u.Baslat(ilk, ay, f => false) && !u.Getir(id).Abone, "Ödeme iptali");
                Dogrula(u.Baslat(ilk, ay, f => f == 150m), "Aylık test ödemesi");
                db.Hazirla();
                GecmisKontrol(db, eski.Id);
                var aktif = u.Getir(id);
                Dogrula(aktif.Abone && aktif.AbonelikBitisi == aktif.AboneBaslangicUtc.Value.ToLocalTime().AddMonths(1), "Kalıcı başlangıç ve bitiş");
                Dogrula(Ucretlendirme.Hesapla(new KapaliSaha("Arena", 1200), aktif, TimeSpan.FromHours(20),
                    TimeSpan.FromHours(21), 2, 1) == 1360m, "Ekipman dahil %15 indirim");
                repo.Guncelle(ilk);
                Dogrula(u.Getir(id).Abone, "Profil düzenleme paketi korur");
                Reddet<UnauthorizedAccessException>(() => u.Iptal(aktif), "Yönetici yetkisi");
                Reddet<InvalidOperationException>(() => u.Baslat(ilk, ay, f => true), "Eski pencere reddedildi");
                Dogrula(u.Baslat(aktif, new AbonelikPaketi(3), f => f == 400m) &&
                    u.Getir(id).AbonelikBitisi == aktif.AbonelikBitisi.Value.AddMonths(3), "Kalan süreye üç ay ekleme");
                a.Iptal(a.Getir(id));
                Dogrula(!u.Getir(id).Abone && u.Getir(id).UcretHesapla(100) == 100, "Yönetici iptali");
                var yil = new AbonelikPaketi(12);
                Dogrula(yil.Fiyat == 1200m && a.Baslat(a.Getir(id), yil, null) && u.Getir(id).PaketAy == 12, "Yıllık yönetici tanımı");
                var hizmet = new RezervasyonService(new SahaRepository(db), repo, new RezervasyonRepository(db), uye);
                var mac = hizmet.Hazirla(new SahaRepository(db).Listele().First().Id, id, DateTime.Today.AddDays(3),
                    TimeSpan.FromHours(14), TimeSpan.FromHours(15), 0, 0);
                using (var c = db.Baglan())
                using (var cmd = new SQLiteCommand("UPDATE Musteriler SET AboneBitisUtc=@t WHERE Id=@id", c))
                {
                    cmd.Parameters.AddWithValue("@t", DateTime.UtcNow.AddMinutes(-1).Ticks);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
                Dogrula(!u.Getir(id).Abone && u.Getir(id).UcretHesapla(100) == 100, "Süre dolunca normal ücret");
                Reddet<InvalidOperationException>(() => hizmet.Kaydet(mac, null), "Ödemede eski indirim reddedildi");
                Dogrula(u.Baslat(u.Getir(id), ay, f => true) && u.Getir(id).Abone, "Süre sonrası yeni paket");
                using (var c = db.Baglan())
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Bildirimler WHERE MusteriId=@id", c))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    Dogrula(Convert.ToInt32(cmd.ExecuteScalar()) == 5, "Yalnız başarılı işlemler için bildirim");
                }
            }
            finally { File.Delete(yol); }
        }

        private static void RaporKontrol()
        {
            var yol = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Kontrol.xlsx");
            var maclar = new List<RaporSatiri>();
            for (int i = 0; i < 60; i++)
            {
                var mac = Mac(i, 19);
                mac.Id = i + 1;
                mac.Askida = i == 1;
                maclar.Add(new RaporSatiri(mac, "Çınar Sahası", i == 0 ? "=1+2" : "Örnek Müşteri",
                    "19:00–20:00", mac.Askida ? "Askıda" : "Yaklaşan"));
            }
            RaporService.Kaydet(yol, "Tüm maçlar", maclar);
            var pdf = Path.ChangeExtension(yol, ".pdf");
            RaporService.Kaydet(pdf, "Tüm maçlar", maclar, true);
            using (var okuyucu = File.OpenText(pdf))
                Dogrula(okuyucu.ReadLine().StartsWith("%PDF-"), "PDF belgesi");
            using (var kitap = new Workbook())
            {
                kitap.LoadDocument(yol, DocumentFormat.Xlsx);
                var hucre = kitap.Worksheets[0].Cells;
                Dogrula(hucre["B4"].Value.DateTimeValue == DateTime.Today && hucre["D4"].Value.TextValue == "Çınar Sahası", "Excel tarih ve Türkçe");
                Dogrula(hucre["E4"].Value.TextValue == "=1+2" && !hucre["E4"].HasFormula, "Excel metin güvenliği");
                Dogrula(hucre["I64"].Value.NumericValue == 59 * 1245.50, "Askıdaki maç hariç toplam");
            }
        }

        private static Rezervasyon Mac(int gun, int saat) => new Rezervasyon(1, 1, DateTime.Today.AddDays(gun),
            TimeSpan.FromHours(saat), TimeSpan.FromHours(saat + 1), 2, 1, 1245.50m);
    }
}
