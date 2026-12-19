using System;
using System.Collections.Generic;
using System.Data.SQLite;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class BildirimRepository
    {
        private readonly SqliteDatabase database;
        private readonly int musteriId;

        public BildirimRepository(SqliteDatabase database, Kullanici oturum)
        {
            this.database = database;
            musteriId = oturum.MusteriId ?? throw new UnauthorizedAccessException("Müşteri oturumu gerekli.");
        }

        public int OkunmayanSayisi()
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Bildirimler WHERE MusteriId=@m AND Okundu=0", c))
            {
                cmd.Parameters.AddWithValue("@m", musteriId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public List<(long Id, string Metin)> Listele()
        {
            var sonuc = new List<(long, string)>();
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand(@"SELECT Id, strftime('%d.%m.%Y %H:%M',Zaman), Mesaj, Okundu
                FROM Bildirimler WHERE MusteriId=@m ORDER BY Id DESC", c))
            {
                cmd.Parameters.AddWithValue("@m", musteriId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        var baslik = r.GetInt32(3) == 0 ? "YENİ   ·   " : "";
                        sonuc.Add((r.GetInt64(0), baslik + r.GetString(1) + "\n" + r.GetString(2)));
                    }
            }
            return sonuc;
        }

        public void OkunduIsaretle(long sonId)
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE Bildirimler SET Okundu=1 WHERE MusteriId=@m AND Id<=@id AND Okundu=0", c))
            {
                cmd.Parameters.AddWithValue("@m", musteriId);
                cmd.Parameters.AddWithValue("@id", sonId);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
