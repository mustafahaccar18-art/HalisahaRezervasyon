using System;
using System.Collections.Generic;
using System.Data.SQLite;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class YoneticiBildirimRepository
    {
        private readonly SqliteDatabase db;

        public YoneticiBildirimRepository(SqliteDatabase db, Kullanici oturum)
        {
            if (oturum?.AdminMi != true) throw new UnauthorizedAccessException("Yönetici oturumu gerekli.");
            this.db = db;
        }

        // İptal edilen kaydın bilgileri ve değişiklikten önceki saat de korunur.
        internal static void Ekle(SQLiteConnection c, SQLiteTransaction tx, Rezervasyon mac, string islem,
            DateTime? yeniTarih = null, TimeSpan yeniSaat = default)
        {
            string Saat(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}";
            string Aralik(DateTime tarih, TimeSpan baslangic) =>
                $"{tarih:dd.MM.yyyy}  {Saat(baslangic)}–{Saat(baslangic + (mac.Bitis - mac.Baslangic))}";
            var zaman = Aralik(mac.Tarih, mac.Baslangic);
            if (yeniTarih.HasValue) zaman += "  →  " + Aralik(yeniTarih.Value, yeniSaat);
            const string sql = @"INSERT INTO YoneticiBildirimleri
                (RezervasyonId,Islem,Musteri,Saha,MacSaati,IslemZamani)
                SELECT @id,@islem,M.AdSoyad,S.Ad,@zaman,@simdi
                FROM Musteriler M CROSS JOIN Sahalar S WHERE M.Id=@m AND S.Id=@s";
            using (var cmd = new SQLiteCommand(sql, c, tx))
            {
                cmd.Parameters.AddWithValue("@id", mac.Id);
                cmd.Parameters.AddWithValue("@m", mac.MusteriId);
                cmd.Parameters.AddWithValue("@s", mac.SahaId);
                cmd.Parameters.AddWithValue("@islem", islem);
                cmd.Parameters.AddWithValue("@zaman", zaman);
                cmd.Parameters.AddWithValue("@simdi", DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Bildirim kaydedilemedi.");
            }
        }

        public int OkunmayanSayisi()
        {
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM YoneticiBildirimleri WHERE Okundu=0", c))
                return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public List<Bildirim> Listele()
        {
            var sonuc = new List<Bildirim>();
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand(@"SELECT Id,RezervasyonId,Islem,Musteri,Saha,MacSaati,IslemZamani,Okundu
                FROM YoneticiBildirimleri ORDER BY Id DESC", c))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) sonuc.Add(new Bildirim
                {
                    Id = r.GetInt64(0), No = r.GetInt32(1), Islem = r.GetString(2), Musteri = r.GetString(3),
                    Saha = r.GetString(4), MacSaati = r.GetString(5), Zaman = r.GetString(6), Okundu = r.GetBoolean(7)
                });
            return sonuc;
        }

        public void OkunduIsaretle(long sonId)
        {
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE YoneticiBildirimleri SET Okundu=1 WHERE Id<=@id AND Okundu=0", c))
            {
                cmd.Parameters.AddWithValue("@id", sonId);
                cmd.ExecuteNonQuery();
            }
        }

        internal sealed class Bildirim
        {
            public long Id { get; set; }
            public int No { get; set; }
            public string Islem { get; set; }
            public string Musteri { get; set; }
            public string Saha { get; set; }
            public string MacSaati { get; set; }
            public string Zaman { get; set; }
            public bool Okundu { get; set; }
            public string Baslik => Okundu ? Islem : "●  " + Islem;
        }
    }
}
