using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class SahaRepository : SqliteRepository<Saha>
    {
        public SahaRepository(SqliteDatabase database) : base(database) { }
        protected override string Tablo => "Sahalar";

        protected override Saha Oku(SQLiteDataReader reader)
        {
            var ad = (string)reader["Ad"];
            var ucret = Convert.ToInt64(reader["SaatlikKurus"]) / 100m;
            var saha = Convert.ToBoolean(reader["Kapali"])
                ? (Saha)new KapaliSaha(ad, ucret) : new AcikSaha(ad, ucret);
            saha.Durum = (HizmetDurumu)Convert.ToInt32(reader["Durum"]);
            return saha;
        }

        protected override Dictionary<string, object> Alanlar(Saha kayit) => new Dictionary<string, object>
        {
            ["Ad"] = kayit.Ad,
            ["Durum"] = (int)kayit.Durum,
            ["Kapali"] = kayit.Kapali ? 1 : 0,
            ["SaatlikKurus"] = (long)(kayit.SaatlikUcret * 100m)
        };
    }

    internal sealed class MusteriRepository : SqliteRepository<Musteri>
    {
        public MusteriRepository(SqliteDatabase database) : base(database) { }
        protected override string Tablo => "Musteriler";

        protected override void GuncellemeKontrol(Musteri kayit, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            if (string.IsNullOrWhiteSpace(kayit.Telefon))
            {
                using (var onceki = new SQLiteCommand("SELECT Telefon FROM Musteriler WHERE Id=@id", connection, transaction))
                {
                    onceki.Parameters.AddWithValue("@id", kayit.Id);
                    if (!string.IsNullOrWhiteSpace(onceki.ExecuteScalar() as string))
                        throw new ArgumentException("Kayıtlı telefon silinemez. Yeni bir numara girin.");
                }
            }
            using (var command = new SQLiteCommand("SELECT 1 FROM Kullanicilar WHERE MusteriId=@id", connection, transaction))
            {
                command.Parameters.AddWithValue("@id", kayit.Id);
                if (command.ExecuteScalar() != null)
                    KullaniciRepository.HesapDogrula(connection, transaction, kayit);
            }
        }

        protected override string OkumaKaynagi => @"(SELECT M.*, K.Id AS HesapId, K.Eposta, K.ParolaTalebi, K.GeciciBitisUtc
            FROM Musteriler M LEFT JOIN Kullanicilar K ON K.MusteriId=M.Id)";

        protected override Musteri Oku(SQLiteDataReader reader)
        {
            var ad = (string)reader["AdSoyad"];
            var telefon = (string)reader["Telefon"];
            var bitis = UtcOku(reader["AboneBitisUtc"]);
            var aktif = Convert.ToBoolean(reader["Abone"]) && (!bitis.HasValue || DateTime.UtcNow < bitis.Value);
            var kayit = aktif ? new AboneMusteri(ad, telefon) : new Musteri(ad, telefon);
            kayit.AboneBaslangicUtc = UtcOku(reader["AboneBaslangicUtc"]);
            kayit.AboneBitisUtc = bitis;
            kayit.PaketAy = reader["PaketAy"] is DBNull ? (int?)null : Convert.ToInt32(reader["PaketAy"]);
            kayit.AboneSurum = Convert.ToInt64(reader["AboneSurum"]);
            kayit.Eposta = reader["Eposta"] as string;
            kayit.SifreTalebi = !(reader["ParolaTalebi"] is DBNull) && Convert.ToBoolean(reader["ParolaTalebi"]);
            kayit.ParolaDurumu = reader["HesapId"] is DBNull ? "Hesap yok" :
                kayit.SifreTalebi ? "Şifremi unuttum" :
                reader["GeciciBitisUtc"] is DBNull ? "Aktif" :
                Convert.ToInt64(reader["GeciciBitisUtc"]) <= DateTime.UtcNow.Ticks ? "Süresi doldu" : "Geçici şifre";
            return kayit;
        }

        private static DateTime? UtcOku(object deger) => deger is DBNull
            ? (DateTime?)null : new DateTime(Convert.ToInt64(deger), DateTimeKind.Utc);

        protected override Dictionary<string, object> Alanlar(Musteri kayit)
        {
            var alanlar = new Dictionary<string, object>
            {
                ["AdSoyad"] = kayit.AdSoyad,
                ["Telefon"] = kayit.Id == 0 ? Musteri.ZorunluTelefon(kayit.Telefon) : Musteri.TelefonDogrula(kayit.Telefon)
            };
            // Profil düzenlemek, başka oturumda satın alınan paketi değiştirmemeli.
            if (kayit.Id == 0) alanlar["Abone"] = kayit.Abone ? 1 : 0;
            return alanlar;
        }
    }

    internal sealed class RezervasyonRepository : SqliteRepository<Rezervasyon>
    {
        private readonly SqliteDatabase database;

        public RezervasyonRepository(SqliteDatabase database) : base(database) => this.database = database;

        public List<(TimeSpan Baslangic, TimeSpan Bitis)> DoluAraliklar(int sahaId, DateTime tarih, int? haricId = null)
        {
            const string sql = "SELECT Baslangic, Bitis FROM Rezervasyonlar WHERE SahaId = @sahaId AND Tarih = @tarih AND (@haricId IS NULL OR Id <> @haricId);";
            var araliklar = new List<(TimeSpan, TimeSpan)>();
            using (var connection = database.Baglan())
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@sahaId", sahaId);
                command.Parameters.AddWithValue("@haricId", (object)haricId ?? DBNull.Value);
                command.Parameters.AddWithValue("@tarih", tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        araliklar.Add((TimeSpan.FromMinutes(reader.GetInt32(0)), TimeSpan.FromMinutes(reader.GetInt32(1))));
                }
            }
            return araliklar;
        }
        public List<Rezervasyon> MusterininKayitlari(int musteriId)
        {
            const string sql = "SELECT * FROM Rezervasyonlar WHERE MusteriId = @musteriId ORDER BY Tarih DESC, Baslangic DESC;";
            var liste = new List<Rezervasyon>();
            using (var connection = database.Baglan())
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@musteriId", musteriId);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        liste.Add(KayitOku(reader));
                }
            }
            return liste;
        }

        public void MusteriEkle(Rezervasyon kayit)
        {
            using (var c = database.Baglan())
            using (var tx = c.BeginTransaction())
            {
                Ekle(kayit, c, tx);
                YoneticiBildirimRepository.Ekle(c, tx, kayit, "Yeni rezervasyon");
                using (var cmd = new SQLiteCommand(@"INSERT INTO TestOdemeleri(MusteriId,RezervasyonId,Tur,TutarKurus)
                    VALUES(@m,@r,'Maç',@t)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@m", kayit.MusteriId);
                    cmd.Parameters.AddWithValue("@r", kayit.Id);
                    cmd.Parameters.AddWithValue("@t", (long)(kayit.ToplamUcret * 100));
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
        }

        public void MusteriIptalEt(Rezervasyon onceki, int musteriId, int sinirDakikasi)
            => MusteriIslemi("DELETE FROM Rezervasyonlar", onceki, musteriId, sinirDakikasi, null);

        public void MusteriTasi(Rezervasyon onceki, int musteriId, int sinirDakikasi, DateTime tarih, TimeSpan baslangic)
        {
            var bitis = baslangic + (onceki.Bitis - onceki.Baslangic);
            const string sql = "UPDATE Rezervasyonlar SET Tarih = @tarih, Baslangic = @baslangic, Bitis = @bitis";
            MusteriIslemi(sql, onceki, musteriId, sinirDakikasi, command =>
            {
                command.Parameters.AddWithValue("@tarih", TarihDegeri(tarih));
                command.Parameters.AddWithValue("@baslangic", (int)baslangic.TotalMinutes);
                command.Parameters.AddWithValue("@bitis", (int)bitis.TotalMinutes);
            }, tarih, baslangic);
        }

        private void MusteriIslemi(string islem, Rezervasyon onceki, int musteriId, int sinirDakikasi,
            Action<SQLiteCommand> yeniDegerler, DateTime? yeniTarih = null, TimeSpan yeniSaat = default)
        {
            const string kosullar = @" WHERE Id = @id AND MusteriId = @musteriId AND SahaId = @sahaId
AND Tarih = @oncekiTarih AND Baslangic = @oncekiBaslangic AND Bitis = @oncekiBitis
AND julianday(Tarih, printf('+%d minutes', Baslangic)) >= julianday('now', 'localtime', printf('+%d minutes', @sinir))";
            var yeniSaatKosulu = yeniDegerler == null ? ";" :
                " AND julianday(@tarih, printf('+%d minutes', @baslangic)) > julianday('now', 'localtime');";
            using (var connection = database.Baglan())
            using (var tx = connection.BeginTransaction())
            using (var command = new SQLiteCommand(islem + kosullar + yeniSaatKosulu, connection, tx))
            {
                command.Parameters.AddWithValue("@id", onceki.Id);
                command.Parameters.AddWithValue("@musteriId", musteriId);
                command.Parameters.AddWithValue("@sahaId", onceki.SahaId);
                command.Parameters.AddWithValue("@oncekiTarih", TarihDegeri(onceki.Tarih));
                command.Parameters.AddWithValue("@oncekiBaslangic", (int)onceki.Baslangic.TotalMinutes);
                command.Parameters.AddWithValue("@oncekiBitis", (int)onceki.Bitis.TotalMinutes);
                command.Parameters.AddWithValue("@sinir", sinirDakikasi);
                yeniDegerler?.Invoke(command);
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Rezervasyon değişti veya değişiklik süresi doldu. Listeyi yenileyin.");
                YoneticiBildirimRepository.Ekle(connection, tx, onceki,
                    yeniTarih.HasValue ? "Saat değişikliği" : "İptal", yeniTarih, yeniSaat);
                tx.Commit();
            }
        }

        private static string TarihDegeri(DateTime tarih) => tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        protected override string Tablo => "Rezervasyonlar";

        protected override Rezervasyon Oku(SQLiteDataReader reader) => new Rezervasyon(
            Convert.ToInt32(reader["SahaId"]), Convert.ToInt32(reader["MusteriId"]),
            DateTime.ParseExact((string)reader["Tarih"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeSpan.FromMinutes(Convert.ToInt32(reader["Baslangic"])),
            TimeSpan.FromMinutes(Convert.ToInt32(reader["Bitis"])),
            Convert.ToInt32(reader["Krampon"]), Convert.ToInt32(reader["Eldiven"]),
            Convert.ToInt64(reader["ToplamKurus"]) / 100m) { Askida = Convert.ToBoolean(reader["Askida"]) };

        protected override Dictionary<string, object> Alanlar(Rezervasyon kayit) => new Dictionary<string, object>
        {
            ["SahaId"] = kayit.SahaId,
            ["MusteriId"] = kayit.MusteriId,
            ["Tarih"] = kayit.Tarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["Baslangic"] = (int)kayit.Baslangic.TotalMinutes,
            ["Bitis"] = (int)kayit.Bitis.TotalMinutes,
            ["Krampon"] = kayit.Krampon,
            ["Eldiven"] = kayit.Eldiven,
            ["ToplamKurus"] = (long)(kayit.ToplamUcret * 100m)
        };
    }
}
