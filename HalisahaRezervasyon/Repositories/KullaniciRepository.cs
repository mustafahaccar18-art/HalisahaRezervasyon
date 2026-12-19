using System;
using System.Data.SQLite;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class KullaniciRepository
    {
        internal const string Sema = @"
CREATE TABLE Kullanicilar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciAdi TEXT NOT NULL COLLATE NOCASE UNIQUE CHECK (length(KullaniciAdi) BETWEEN 3 AND 32),
    AdSoyad TEXT NOT NULL CHECK (length(trim(AdSoyad)) > 0),
    Rol INTEGER NOT NULL CHECK (Rol IN (1, 2)),
    MusteriId INTEGER UNIQUE REFERENCES Musteriler(Id) ON DELETE RESTRICT,
    ParolaTuzu BLOB NOT NULL CHECK (length(ParolaTuzu) = 16),
    ParolaOzeti BLOB NOT NULL CHECK (length(ParolaOzeti) = 32),
    TurSayisi INTEGER NOT NULL CHECK (TurSayisi >= 600000),
    OlusturmaTarihi TEXT NOT NULL,
    CHECK ((Rol = 1 AND MusteriId IS NULL) OR (Rol = 2 AND MusteriId IS NOT NULL))
);";

        private readonly SqliteDatabase database;

        public KullaniciRepository(SqliteDatabase database) => this.database = database;

        // SQLite NOCASE Türkçe i/İ ve ı/I çiftlerini karşılaştırmaz.
        internal static string AdDuzenle(string ad) =>
            System.Text.RegularExpressions.Regex.Replace((ad ?? "").Trim(), @"\s+", " ").Normalize();

        private static List<(string Kod, string Telefon)> AyniAdliHesaplar(SQLiteConnection connection,
            SQLiteTransaction transaction, string ad, KullaniciRolu rol, int? haricMusteri = null)
        {
            const string sql = @"SELECT K.KullaniciAdi, COALESCE(M.AdSoyad,K.AdSoyad), COALESCE(M.Telefon,'')
                FROM Kullanicilar K LEFT JOIN Musteriler M ON M.Id=K.MusteriId
                WHERE K.Rol=@rol AND (@haric IS NULL OR K.MusteriId<>@haric)";
            var tr = CultureInfo.GetCultureInfo("tr-TR");
            var aranan = AdDuzenle(ad).ToUpper(tr);
            var sonuc = new List<(string, string)>();
            using (var command = new SQLiteCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@rol", (int)rol);
                command.Parameters.AddWithValue("@haric", (object)haricMusteri ?? DBNull.Value);
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                    {
                        if (AdDuzenle(reader.GetString(1)).ToUpper(tr) != aranan) continue;
                        sonuc.Add((reader.GetString(0), Musteri.TelefonAnahtari(reader.GetString(2)) ?? ""));
                    }
            }
            return sonuc;
        }

        internal static void HesapDogrula(SQLiteConnection connection, SQLiteTransaction transaction, Musteri musteri)
        {
            var hesaplar = AyniAdliHesaplar(connection, transaction, musteri.AdSoyad, KullaniciRolu.Musteri, musteri.Id);
            if (hesaplar.Count == 0) return;
            var telefon = Musteri.TelefonDogrula(musteri.Telefon);
            if ((musteri.Id == 0 && telefon.Length == 0) || hesaplar.Any(h => h.Telefon == telefon))
                throw new ArgumentException("Bu isimde bir hesap var. Farklı bir telefon numarası girin.");
        }

        public GirisKaydi AdaGoreBul(string ad, KullaniciRolu rol, string telefon, out bool ayniIsim)
        {
            using (var connection = database.Baglan())
            using (var transaction = connection.BeginTransaction(System.Data.IsolationLevel.ReadCommitted))
            {
                var adaylar = AyniAdliHesaplar(connection, transaction, ad, rol);
                ayniIsim = adaylar.Count > 1;
                if (ayniIsim || telefon.Length > 0)
                    adaylar = adaylar.Where(a => a.Telefon == telefon).ToList();
                return adaylar.Count == 1 ? Bul(adaylar[0].Kod, connection, transaction) : null;
            }
        }

        public void SifreTalebi(string isim, string telefon)
        {
            using (var c = database.Baglan())
            using (var tx = c.BeginTransaction())
            using (var cmd = new SQLiteCommand(@"UPDATE Kullanicilar SET ParolaTalebi=1
                WHERE Rol=2 AND ParolaTalebi=0 AND KullaniciAdi=@kod", c, tx))
            {
                var adaylar = AyniAdliHesaplar(c, tx, isim, KullaniciRolu.Musteri);
                if (adaylar.Count > 1 || telefon.Length > 0)
                    adaylar = adaylar.Where(a => a.Telefon == telefon).ToList();
                if (adaylar.Count != 1) return;
                cmd.Parameters.AddWithValue("@kod", adaylar[0].Kod);
                cmd.ExecuteNonQuery();
                tx.Commit();
            }
        }

        public int[] BekleyenMusteriIdleri()
        {
            var idler = new List<int>();
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("SELECT MusteriId FROM Kullanicilar WHERE Rol=2 AND ParolaTalebi=1 ORDER BY MusteriId", c))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) idler.Add(Convert.ToInt32(r[0]));
            return idler.ToArray();
        }

        public void TalebiKapat(int musteriId)
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("UPDATE Kullanicilar SET ParolaTalebi=0 WHERE Rol=2 AND MusteriId=@id AND ParolaTalebi=1", c))
            {
                cmd.Parameters.AddWithValue("@id", musteriId);
                if (cmd.ExecuteNonQuery() != 1) throw new ArgumentException("Bu müşterinin açık şifre talebi yok.");
            }
        }

        public GirisKaydi EpostaylaBul(string adres)
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("SELECT KullaniciAdi FROM Kullanicilar WHERE Eposta=@adres AND Rol=2", c))
            {
                cmd.Parameters.AddWithValue("@adres", adres);
                return cmd.ExecuteScalar() is string kod ? Bul(kod, c, null) : null;
            }
        }

        public void EpostaEkle(GirisKaydi hesap, string adres)
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand(@"UPDATE OR IGNORE Kullanicilar SET Eposta=@adres
                WHERE Id=@id AND Rol=2 AND Eposta IS NULL AND ParolaOzeti=@ozet AND GeciciBitisUtc IS NULL", c))
            {
                cmd.Parameters.AddWithValue("@adres", adres);
                cmd.Parameters.AddWithValue("@id", hesap.Kullanici.Id);
                cmd.Parameters.AddWithValue("@ozet", hesap.Ozet);
                if (cmd.ExecuteNonQuery() != 1) throw new ArgumentException("Adres kullanımda veya hesap değişti.");
            }
        }

        public GirisKaydi MusteriHesabi(int id)
        {
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand("SELECT KullaniciAdi FROM Kullanicilar WHERE MusteriId=@id AND Rol=@rol", c))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@rol", (int)KullaniciRolu.Musteri);
                return cmd.ExecuteScalar() is string kod ? Bul(kod, c, null) : null;
            }
        }

        public void ParolayiGuncelle(GirisKaydi onceki, byte[] tuz, byte[] ozet, int tur, long? bitis = null)
        {
            const string sql = @"UPDATE Kullanicilar SET ParolaTuzu=@tuz, ParolaOzeti=@ozet, TurSayisi=@tur,
                ParolaTalebi=0, GeciciBitisUtc=@bitis
                WHERE Id=@id AND Rol=@rol AND ParolaOzeti=@eski
                AND (@bitis IS NOT NULL OR GeciciBitisUtc IS NULL OR GeciciBitisUtc>@simdi)";
            using (var c = database.Baglan())
            using (var cmd = new SQLiteCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@id", onceki.Kullanici.Id);
                cmd.Parameters.AddWithValue("@rol", (int)onceki.Kullanici.Rol);
                cmd.Parameters.AddWithValue("@bitis", (object)bitis ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@simdi", DateTime.UtcNow.Ticks);
                cmd.Parameters.AddWithValue("@eski", onceki.Ozet);
                cmd.Parameters.AddWithValue("@tuz", tuz);
                cmd.Parameters.AddWithValue("@ozet", ozet);
                cmd.Parameters.AddWithValue("@tur", tur);
                if (cmd.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Hesap değişti. Yeniden giriş yapın.");
            }
        }

        public GirisKaydi Bul(string ad)
        {
            using (var connection = database.Baglan())
                return Bul(ad, connection, null);
        }

        private static GirisKaydi Bul(string kullaniciAdi, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            const string sql = @"SELECT K.Id, K.KullaniciAdi, COALESCE(M.AdSoyad, K.AdSoyad) AS AdSoyad,
    K.Rol, K.MusteriId, K.ParolaTuzu, K.ParolaOzeti, K.TurSayisi, K.OlusturmaTarihi, K.GeciciBitisUtc, K.Eposta
FROM Kullanicilar K LEFT JOIN Musteriler M ON M.Id = K.MusteriId WHERE K.KullaniciAdi = @ad;";
            using (var command = new SQLiteCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@ad", kullaniciAdi);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    int? musteriId = reader["MusteriId"] is DBNull ? (int?)null : Convert.ToInt32(reader["MusteriId"]);
                    var kullanici = new Kullanici((string)reader["KullaniciAdi"], (string)reader["AdSoyad"],
                        (KullaniciRolu)Convert.ToInt32(reader["Rol"]), musteriId)
                    {
                        Id = Convert.ToInt32(reader["Id"]),
                        Eposta = reader["Eposta"] as string,
                        GeciciBitisUtc = reader["GeciciBitisUtc"] is DBNull ? (long?)null : Convert.ToInt64(reader["GeciciBitisUtc"]),
                        OlusturmaTarihi = DateTime.ParseExact((string)reader["OlusturmaTarihi"], "O",
                            CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    };
                    return new GirisKaydi(kullanici, (byte[])reader["ParolaTuzu"], (byte[])reader["ParolaOzeti"],
                        Convert.ToInt32(reader["TurSayisi"]));
                }
            }
        }

        public static void Ekle(Kullanici kullanici, byte[] tuz, byte[] ozet, int turSayisi,
            SQLiteConnection connection, SQLiteTransaction transaction)
        {
            const string sql = @"INSERT INTO Kullanicilar
    (KullaniciAdi, AdSoyad, Rol, MusteriId, ParolaTuzu, ParolaOzeti, TurSayisi, OlusturmaTarihi)
VALUES (@ad, @adSoyad, @rol, @musteri, @tuz, @ozet, @tur, @tarih);";
            using (var command = new SQLiteCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@ad", kullanici.KullaniciAdi);
                command.Parameters.AddWithValue("@adSoyad", kullanici.AdSoyad);
                command.Parameters.AddWithValue("@rol", (int)kullanici.Rol);
                command.Parameters.AddWithValue("@musteri", (object)kullanici.MusteriId ?? DBNull.Value);
                command.Parameters.AddWithValue("@tuz", tuz);
                command.Parameters.AddWithValue("@ozet", ozet);
                command.Parameters.AddWithValue("@tur", turSayisi);
                command.Parameters.AddWithValue("@tarih", kullanici.OlusturmaTarihi.ToString("O", CultureInfo.InvariantCulture));
                command.ExecuteNonQuery();
                if (kullanici.Eposta != null)
                {
                    command.CommandText = "UPDATE OR IGNORE Kullanicilar SET Eposta=@eposta WHERE KullaniciAdi=@ad";
                    command.Parameters.AddWithValue("@eposta", kullanici.Eposta);
                    if (command.ExecuteNonQuery() != 1) throw new ArgumentException("Bu e-posta adresi zaten kullanımda.");
                }
            }
        }

        internal sealed class GirisKaydi
        {
            public GirisKaydi(Kullanici kullanici, byte[] tuz, byte[] ozet, int turSayisi)
            {
                Kullanici = kullanici;
                Tuz = tuz;
                Ozet = ozet;
                TurSayisi = turSayisi;
            }

            public Kullanici Kullanici { get; }
            public byte[] Tuz { get; }
            public byte[] Ozet { get; }
            public int TurSayisi { get; }
        }
    }
}
