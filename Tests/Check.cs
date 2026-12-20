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
                using (var cmd = new SQLiteCommand(@"ALTER TABLE Musteriler DROP COLUMN AboneSurum;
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
