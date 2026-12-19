using System;
using System.Data.SQLite;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class ParolaKoduRepository
    {
        private readonly SqliteDatabase db;
        public ParolaKoduRepository(SqliteDatabase db) => this.db = db;

        public bool Kaydet(string adres, byte[] tuz, byte[] ozet)
        {
            var simdi = DateTime.UtcNow;
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand(@"INSERT OR REPLACE INTO ParolaKodlari(Hesap,Tuz,Ozet,Bitis,Hak)
                SELECT Id,@tuz,@ozet,@bitis,5 FROM Kullanicilar WHERE Eposta=@adres AND Rol=2
                AND NOT EXISTS (SELECT 1 FROM ParolaKodlari WHERE Hesap=Kullanicilar.Id AND Bitis>@esik)", c))
            {
                cmd.Parameters.AddWithValue("@adres", adres);
                cmd.Parameters.AddWithValue("@tuz", tuz);
                cmd.Parameters.AddWithValue("@ozet", ozet);
                cmd.Parameters.AddWithValue("@bitis", simdi.AddMinutes(10).Ticks);
                cmd.Parameters.AddWithValue("@esik", simdi.AddMinutes(9).Ticks);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void Iptal(byte[] tuz)
        {
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand("DELETE FROM ParolaKodlari WHERE Tuz=@tuz", c))
            {
                cmd.Parameters.AddWithValue("@tuz", tuz);
                cmd.ExecuteNonQuery();
            }
        }

        public void Sifirla(string adres, string kod, string yeni)
        {
            const string hata = "Kod hatalı veya süresi dolmuş. Gerekirse yeni kod isteyin.";
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand(@"SELECT Tuz,Ozet FROM ParolaKodlari JOIN Kullanicilar ON Id=Hesap
                WHERE Eposta=@adres AND Rol=2 AND Hak>0 AND Bitis>@simdi", c))
            {
                cmd.Parameters.AddWithValue("@adres", adres);
                cmd.Parameters.AddWithValue("@simdi", DateTime.UtcNow.Ticks);
                byte[] tuz, ozet;
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) throw new ArgumentException(hata);
                    tuz = (byte[])r["Tuz"];
                    ozet = (byte[])r["Ozet"];
                }
                cmd.Parameters.AddWithValue("@kodTuz", tuz);
                if (!Parola.Dogrula(kod, tuz, Parola.TurSayisi, ozet))
                {
                    cmd.CommandText = "UPDATE ParolaKodlari SET Hak=Hak-1 WHERE Tuz=@kodTuz AND Hak>0";
                    cmd.ExecuteNonQuery();
                    throw new ArgumentException(hata);
                }
                var yeniTuz = Parola.TuzOlustur();
                cmd.Parameters.AddWithValue("@tuz", yeniTuz);
                cmd.Parameters.AddWithValue("@tur", Parola.TurSayisi);
                cmd.Parameters.AddWithValue("@ozet", Parola.Ozetle(yeni, yeniTuz, Parola.TurSayisi));
                cmd.Parameters["@simdi"].Value = DateTime.UtcNow.Ticks;
                // Güncellemeyle aynı işlemde tetikleyici kodu siler.
                cmd.CommandText = @"UPDATE Kullanicilar SET ParolaTuzu=@tuz,ParolaOzeti=@ozet,TurSayisi=@tur,
                    ParolaTalebi=0,GeciciBitisUtc=NULL WHERE Rol=2 AND Eposta=@adres AND Id IN
                    (SELECT Hesap FROM ParolaKodlari WHERE Tuz=@kodTuz AND Hak>0 AND Bitis>@simdi)";
                if (cmd.ExecuteNonQuery()!=1) throw new ArgumentException(hata);
            }
        }
    }
}
