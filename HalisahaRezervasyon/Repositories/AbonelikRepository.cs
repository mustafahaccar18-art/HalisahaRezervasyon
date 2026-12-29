using System;
using System.Data.SQLite;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class AbonelikRepository
    {
        private readonly SqliteDatabase db;
        public AbonelikRepository(SqliteDatabase db) => this.db = db;

        public void Kaydet(Musteri onceki, int? ay, DateTime? ilk, DateTime? son, string mesaj, decimal? testTutari = null)
        {
            using (var c = db.Baglan())
            using (var tx = c.BeginTransaction())
            using (var komut = new SQLiteCommand(@"UPDATE Musteriler SET Abone=@aktif,
                AboneBaslangicUtc=@ilk, AboneBitisUtc=@son, PaketAy=@ay, AboneSurum=AboneSurum+1
                WHERE Id=@id AND AboneSurum=@surum", c, tx))
            {
                komut.Parameters.AddWithValue("@id", onceki.Id);
                komut.Parameters.AddWithValue("@surum", onceki.AboneSurum);
                komut.Parameters.AddWithValue("@aktif", ay.HasValue ? 1 : 0);
                komut.Parameters.AddWithValue("@ilk", (object)ilk?.Ticks ?? DBNull.Value);
                komut.Parameters.AddWithValue("@son", (object)son?.Ticks ?? DBNull.Value);
                komut.Parameters.AddWithValue("@ay", (object)ay ?? DBNull.Value);
                if (komut.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Abonelik değişti. Pencereyi kapatıp yeniden açın.");
                komut.CommandText = "INSERT INTO Bildirimler(MusteriId,Mesaj) VALUES(@id,@mesaj)";
                komut.Parameters.AddWithValue("@mesaj", mesaj);
                komut.ExecuteNonQuery();
                if (testTutari.HasValue)
                {
                    komut.CommandText = @"INSERT INTO TestOdemeleri(MusteriId,Tur,TutarKurus)
                        VALUES(@id,'Abonelik',@tutar)";
                    komut.Parameters.AddWithValue("@tutar", (long)(testTutari.Value * 100));
                    komut.ExecuteNonQuery();
                }
                tx.Commit();
            }
        }
    }
}
