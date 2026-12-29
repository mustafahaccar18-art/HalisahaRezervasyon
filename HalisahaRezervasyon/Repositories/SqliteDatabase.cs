using System;
using System.Data.SQLite;
using System.IO;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class SqliteDatabase
    {
        private const string Schema = @"
CREATE TABLE IF NOT EXISTS Sahalar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad TEXT NOT NULL CHECK (length(trim(Ad)) > 0),
    Kapali INTEGER NOT NULL CHECK (Kapali IN (0, 1)),
    SaatlikKurus INTEGER NOT NULL CHECK (SaatlikKurus BETWEEN 1 AND 100000000),
    OlusturmaTarihi TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Musteriler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AdSoyad TEXT NOT NULL CHECK (length(trim(AdSoyad)) > 0),
    Telefon TEXT NOT NULL,
    Abone INTEGER NOT NULL CHECK (Abone IN (0, 1)),
    OlusturmaTarihi TEXT NOT NULL
);
";
        private const string RezervasyonSemasi = @"
CREATE TABLE Rezervasyonlar (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SahaId INTEGER NOT NULL REFERENCES Sahalar(Id) ON DELETE RESTRICT,
    MusteriId INTEGER NOT NULL REFERENCES Musteriler(Id) ON DELETE RESTRICT,
    Tarih TEXT NOT NULL CHECK (Tarih GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    Baslangic INTEGER NOT NULL CHECK (typeof(Baslangic) = 'integer' AND Baslangic >= 0),
    Bitis INTEGER NOT NULL CHECK (typeof(Bitis) = 'integer' AND Bitis > Baslangic AND Bitis <= 1440),
    Krampon INTEGER NOT NULL CHECK (typeof(Krampon) = 'integer' AND Krampon BETWEEN 0 AND 99),
    Eldiven INTEGER NOT NULL CHECK (typeof(Eldiven) = 'integer' AND Eldiven BETWEEN 0 AND 99),
    ToplamKurus INTEGER NOT NULL CHECK (ToplamKurus >= 0),
    OlusturmaTarihi TEXT NOT NULL
);
";
        private const string RezervasyonKurallari = @"
CREATE INDEX IF NOT EXISTS IX_Rezervasyonlar_SahaTarih ON Rezervasyonlar (SahaId, Tarih, Baslangic);
CREATE INDEX IF NOT EXISTS IX_Rezervasyonlar_Musteri ON Rezervasyonlar (MusteriId);
CREATE TRIGGER IF NOT EXISTS Rezervasyon_Cakisma_Ekle
BEFORE INSERT ON Rezervasyonlar
WHEN EXISTS (SELECT 1 FROM Rezervasyonlar AS R WHERE R.SahaId = NEW.SahaId AND R.Tarih = NEW.Tarih
             AND R.Baslangic < NEW.Bitis AND R.Bitis > NEW.Baslangic)
BEGIN SELECT RAISE(ABORT, 'REZERVASYON_CAKISMASI'); END;
CREATE TRIGGER IF NOT EXISTS Rezervasyon_Cakisma_Guncelle
BEFORE UPDATE OF SahaId, Tarih, Baslangic, Bitis ON Rezervasyonlar
WHEN EXISTS (SELECT 1 FROM Rezervasyonlar AS R WHERE R.Id <> OLD.Id
             AND R.SahaId = NEW.SahaId AND R.Tarih = NEW.Tarih
             AND R.Baslangic < NEW.Bitis AND R.Bitis > NEW.Baslangic)
BEGIN SELECT RAISE(ABORT, 'REZERVASYON_CAKISMASI'); END;";

        // Bildirimler, değişiklikle aynı işlem içinde kaydedilir. İptalden sonra da okunabilir.
        private const string HizmetSemasi = @"
ALTER TABLE Rezervasyonlar ADD COLUMN Askida INTEGER NOT NULL DEFAULT 0 CHECK (Askida IN (0,1));
ALTER TABLE Sahalar ADD COLUMN Durum INTEGER NOT NULL DEFAULT 0 CHECK (Durum IN (0,1,2));
CREATE TRIGGER Saha_Tur_Sabit BEFORE UPDATE OF Kapali ON Sahalar
WHEN NEW.Kapali <> OLD.Kapali
BEGIN SELECT RAISE(ABORT,'SAHA_TURU_SABIT'); END;
CREATE TRIGGER Saha_Aktif_Ekle BEFORE INSERT ON Rezervasyonlar
WHEN (SELECT Durum FROM Sahalar WHERE Id=NEW.SahaId) <> 0
BEGIN SELECT RAISE(ABORT,'SAHA_AKTIF_DEGIL'); END;
CREATE TRIGGER Saha_Aktif_Guncelle BEFORE UPDATE OF SahaId,MusteriId,Tarih,Baslangic,Bitis,Krampon,Eldiven,ToplamKurus ON Rezervasyonlar
WHEN (SELECT Durum FROM Sahalar WHERE Id=NEW.SahaId) <> 0
BEGIN SELECT RAISE(ABORT,'SAHA_AKTIF_DEGIL'); END;

CREATE TABLE Bildirimler (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MusteriId INTEGER NOT NULL REFERENCES Musteriler(Id) ON DELETE CASCADE,
    Zaman TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    Mesaj TEXT NOT NULL, Okundu INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IX_Bildirim_Musteri ON Bildirimler(MusteriId,Id);
CREATE VIEW MacBilgisi AS SELECT R.Id,R.SahaId,R.MusteriId,
    datetime(R.Tarih,printf('+%d minutes',R.Baslangic)) AS Ilk,
    S.Ad || ' · ' || strftime('%d.%m.%Y',R.Tarih) || ' · ' ||
    printf('%02d:%02d–%02d:%02d',R.Baslangic/60,R.Baslangic%60,R.Bitis/60,R.Bitis%60) AS Baslik,
    datetime(R.Tarih,printf('+%d minutes',R.Bitis)) AS Son
    FROM Rezervasyonlar R JOIN Sahalar S ON S.Id=R.SahaId;
CREATE TRIGGER Saha_Durum_Bildir AFTER UPDATE OF Durum ON Sahalar WHEN NEW.Durum <> OLD.Durum
BEGIN
    INSERT INTO Bildirimler(MusteriId,Mesaj)
    SELECT MusteriId,Baslik || char(10) || CASE NEW.Durum
        WHEN 0 THEN 'Saha yeniden aktif. Rezervasyonunuz geçerli.'
        WHEN 1 THEN 'Saha bakımda. Rezervasyonunuz askıda. Tesisten haber bekleyin.'
        ELSE 'Saha hizmet dışı. Rezervasyonunuz askıda. Tesisten haber bekleyin.' END
    FROM MacBilgisi WHERE SahaId=NEW.Id AND
        (CASE WHEN NEW.Durum=0 THEN Ilk ELSE Son END)>datetime('now','localtime');
    UPDATE Rezervasyonlar SET Askida=(NEW.Durum<>0)
    WHERE SahaId=NEW.Id AND datetime(Tarih,printf('+%d minutes',
        CASE WHEN NEW.Durum=0 THEN Baslangic ELSE Bitis END))>datetime('now','localtime');
END;
CREATE TRIGGER Mac_Iptal_Bildir BEFORE DELETE ON Rezervasyonlar
BEGIN
    INSERT INTO Bildirimler(MusteriId,Mesaj)
    SELECT MusteriId,Baslik || char(10) || 'Rezervasyonunuz iptal edildi.' ||
        CASE (SELECT Durum FROM Sahalar WHERE Id=OLD.SahaId)
        WHEN 1 THEN ' Saha bakımda.' WHEN 2 THEN ' Saha hizmet dışı.' ELSE '' END
    FROM MacBilgisi WHERE Id=OLD.Id AND (OLD.Askida=1 OR Son>datetime('now','localtime'));
END;
CREATE TRIGGER Mac_Tasindi_Bildir AFTER UPDATE ON Rezervasyonlar
WHEN NEW.SahaId<>OLD.SahaId OR NEW.Tarih<>OLD.Tarih OR NEW.Baslangic<>OLD.Baslangic
    OR NEW.Bitis<>OLD.Bitis OR NEW.MusteriId<>OLD.MusteriId
BEGIN
    INSERT INTO Bildirimler(MusteriId,Mesaj)
    SELECT MusteriId,Baslik || char(10) || 'Rezervasyonunuz güncellendi. Yeni maç bilgileriniz yukarıda.'
    FROM MacBilgisi WHERE Id=NEW.Id AND Son>datetime('now','localtime');
    INSERT INTO Bildirimler(MusteriId,Mesaj)
    SELECT OLD.MusteriId,Ad || ' · ' || strftime('%d.%m.%Y',OLD.Tarih) || ' · ' ||
        printf('%02d:%02d',OLD.Baslangic/60,OLD.Baslangic%60) || ' rezervasyonunuz iptal edildi.'
    FROM Sahalar WHERE Id=OLD.SahaId AND NEW.MusteriId<>OLD.MusteriId;
    UPDATE Rezervasyonlar SET Askida=0 WHERE Id=NEW.Id AND Askida=1;
END;";

        private readonly string connectionString;
        private readonly string databasePath;

        public SqliteDatabase(string databasePath)
        {
            this.databasePath = databasePath;
            connectionString = new SQLiteConnectionStringBuilder
            {
                DataSource = databasePath,
                ForeignKeys = true,
                DefaultTimeout = 5
            }.ToString();
        }

        public SQLiteConnection Baglan()
        {
            var connection = new SQLiteConnection(connectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        public void Hazirla()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(databasePath));
            using (var connection = Baglan())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SQLiteCommand("PRAGMA user_version;", connection, transaction))
            {
                var version = Convert.ToInt32(command.ExecuteScalar());
                if (version > 11)
                    throw new InvalidOperationException("Bu veritabanı uygulamanın daha yeni bir sürümüyle oluşturulmuş.");

                if (version == 0)
                {
                    command.CommandText = Schema + RezervasyonSemasi + RezervasyonKurallari;
                    command.ExecuteNonQuery();

                }
                else if (version < 3)
                {
                    command.CommandText = @"
ALTER TABLE Rezervasyonlar RENAME TO Rezervasyonlar_v2;
" + RezervasyonSemasi + @"
INSERT INTO Rezervasyonlar (Id, SahaId, MusteriId, Tarih, Baslangic, Bitis, Krampon, Eldiven, ToplamKurus, OlusturmaTarihi)
SELECT Id, SahaId, MusteriId, Tarih, Baslangic, Bitis, Krampon, Eldiven, ToplamKurus, OlusturmaTarihi
FROM Rezervasyonlar_v2;
INSERT INTO sqlite_sequence (name, seq)
SELECT 'Rezervasyonlar', seq FROM sqlite_sequence WHERE name = 'Rezervasyonlar_v2'
AND NOT EXISTS (SELECT 1 FROM sqlite_sequence WHERE name = 'Rezervasyonlar');
UPDATE sqlite_sequence SET seq = MAX(seq, COALESCE(
    (SELECT seq FROM sqlite_sequence WHERE name = 'Rezervasyonlar_v2'), 0))
WHERE name = 'Rezervasyonlar';
DROP TABLE Rezervasyonlar_v2;
" + RezervasyonKurallari;
                    command.ExecuteNonQuery();
                }

                if (version < 2)
                {
                    command.CommandText = KullaniciRepository.Sema;
                    command.ExecuteNonQuery();
                }

                if (version > 0 && version < 4)
                    OrnekMusterileriKaldir(command);

                if (version < 5)
                {
                    command.CommandText = HizmetSemasi;
                    command.ExecuteNonQuery();
                    if (version == 0)
                        VarsayilanSahalariEkle(connection, transaction);
                }

                if (version < 6)
                {
                    // Mevcut kayıtların saatlerini değiştirmeden yeni maçları ve taşımaları sınırla.
                    command.CommandText = @"
CREATE TRIGGER Mac_Tam_Saat_Ekle BEFORE INSERT ON Rezervasyonlar
WHEN NEW.Baslangic % 60 <> 0 OR NEW.Bitis - NEW.Baslangic <> 60
BEGIN SELECT RAISE(ABORT,'MAC_TAM_SAAT'); END;
CREATE TRIGGER Mac_Tam_Saat_Guncelle BEFORE UPDATE OF SahaId,Tarih,Baslangic,Bitis ON Rezervasyonlar
WHEN NEW.Baslangic % 60 <> 0 OR NEW.Bitis - NEW.Baslangic <> 60
BEGIN SELECT RAISE(ABORT,'MAC_TAM_SAAT'); END;
PRAGMA user_version = 6;";
                    command.ExecuteNonQuery();
                }

                if (version < 7)
                {
                    command.CommandText = @"
ALTER TABLE Kullanicilar ADD COLUMN ParolaTalebi INTEGER NOT NULL DEFAULT 0;
ALTER TABLE Kullanicilar ADD COLUMN GeciciBitisUtc INTEGER;
PRAGMA user_version = 7;";
                    command.ExecuteNonQuery();
                }

                if (version < 8)
                {
                    command.CommandText = @"
ALTER TABLE Kullanicilar ADD COLUMN Eposta TEXT COLLATE NOCASE;
CREATE UNIQUE INDEX TekEposta ON Kullanicilar(Eposta);
CREATE TABLE ParolaKodlari (
    Hesap INTEGER PRIMARY KEY REFERENCES Kullanicilar(Id) ON DELETE CASCADE,
    Tuz BLOB NOT NULL, Ozet BLOB NOT NULL, Bitis INTEGER NOT NULL, Hak INTEGER NOT NULL);
CREATE TRIGGER ParolaKoduTemizle AFTER UPDATE OF ParolaOzeti,Eposta ON Kullanicilar
BEGIN DELETE FROM ParolaKodlari WHERE Hesap=NEW.Id; END;
PRAGMA user_version=8;";
                    command.ExecuteNonQuery();
                }

                if (version < 9)
                {
                    command.CommandText = @"
CREATE TABLE YoneticiBildirimleri (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RezervasyonId INTEGER NOT NULL,
    Islem TEXT NOT NULL, Musteri TEXT NOT NULL, Saha TEXT NOT NULL,
    MacSaati TEXT NOT NULL, IslemZamani TEXT NOT NULL,
    Okundu INTEGER NOT NULL DEFAULT 0 CHECK (Okundu IN (0,1))
);
CREATE INDEX IX_YoneticiOkunmayan ON YoneticiBildirimleri(Id) WHERE Okundu=0;
PRAGMA user_version=9;";
                    command.ExecuteNonQuery();
                }

                if (version < 10)
                {
                    // Önceden tanımlanmış süresiz abonelerin bitişi NULL kalır.
                    command.CommandText = @"
ALTER TABLE Musteriler ADD COLUMN AboneBaslangicUtc INTEGER;
ALTER TABLE Musteriler ADD COLUMN AboneBitisUtc INTEGER;
ALTER TABLE Musteriler ADD COLUMN PaketAy INTEGER CHECK (PaketAy IN (1,3,12));
ALTER TABLE Musteriler ADD COLUMN AboneSurum INTEGER NOT NULL DEFAULT 0;
PRAGMA user_version=10;";
                    command.ExecuteNonQuery();
                }

                if (version < 11)
                {
                    // Önceki bakımın başlangıcı bilinmiyorsa yalnızca geçişten sonrasını kaydet.
                    command.CommandText = @"
CREATE TABLE SahaKesintileri (
    Id INTEGER PRIMARY KEY,
    SahaId INTEGER NOT NULL REFERENCES Sahalar(Id) ON DELETE CASCADE,
    Durum INTEGER NOT NULL CHECK(Durum IN (1,2)),
    Baslangic TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    Bitis TEXT
);
CREATE UNIQUE INDEX AcikKesinti ON SahaKesintileri(SahaId) WHERE Bitis IS NULL;
INSERT INTO SahaKesintileri(SahaId,Durum) SELECT Id,Durum FROM Sahalar WHERE Durum<>0;
CREATE TRIGGER Kesinti_Ekle AFTER INSERT ON Sahalar WHEN NEW.Durum<>0
BEGIN
    INSERT INTO SahaKesintileri(SahaId,Durum) VALUES(NEW.Id,NEW.Durum);
END;
CREATE TRIGGER Kesinti_Degistir AFTER UPDATE OF Durum ON Sahalar WHEN NEW.Durum<>OLD.Durum
BEGIN
    UPDATE SahaKesintileri SET Bitis=datetime('now','localtime') WHERE SahaId=NEW.Id AND Bitis IS NULL;
    INSERT INTO SahaKesintileri(SahaId,Durum) SELECT NEW.Id,NEW.Durum WHERE NEW.Durum<>0;
END;
CREATE TABLE TestOdemeleri (
    Id INTEGER PRIMARY KEY,
    MusteriId INTEGER REFERENCES Musteriler(Id) ON DELETE SET NULL,
    RezervasyonId INTEGER REFERENCES Rezervasyonlar(Id) ON DELETE SET NULL,
    Tur TEXT NOT NULL CHECK(Tur IN ('Maç','Abonelik')),
    TutarKurus INTEGER NOT NULL CHECK(TutarKurus>=0),
    ZamanUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
PRAGMA user_version=11;";
                    command.ExecuteNonQuery();
                }
                transaction.Commit();
            }
        }

        private void VarsayilanSahalariEkle(SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var repo = new SahaRepository(this);
            repo.Ekle(new AcikSaha("Çınar Sahası", 850m), connection, transaction);
            repo.Ekle(new AcikSaha("Park Sahası", 950m), connection, transaction);
            repo.Ekle(new KapaliSaha("Arena Sahası", 1200m), connection, transaction);
        }

        private void OrnekMusterileriKaldir(SQLiteCommand command)
        {
            command.CommandText = @"
CREATE TEMP TABLE SilinecekOrnekMusteriler (Id INTEGER PRIMARY KEY);
INSERT INTO SilinecekOrnekMusteriler (Id)
SELECT Id FROM Musteriler AS M
WHERE (
    (M.Id = 1 AND M.AdSoyad = 'Deniz Kaya' AND M.Telefon = '0500 000 00 01') OR
    (M.Id = 2 AND M.AdSoyad = 'Ece Yıldız' AND M.Telefon = '0500 000 00 02') OR
    (M.Id = 3 AND M.AdSoyad = 'Mert Demir' AND M.Telefon = '0500 000 00 03') OR
    (M.Id = 4 AND M.AdSoyad = 'Ayşe Akın' AND M.Telefon = '0500 000 00 04')
) AND NOT EXISTS (SELECT 1 FROM Kullanicilar AS K WHERE K.MusteriId = M.Id);
INSERT OR IGNORE INTO SilinecekOrnekMusteriler (Id)
SELECT MusteriId FROM Kullanicilar WHERE KullaniciAdi = 'musteri' AND Rol = 2;
";
            command.ExecuteNonQuery();
            command.CommandText = "SELECT COUNT(*) FROM SilinecekOrnekMusteriler;";
            if (Convert.ToInt32(command.ExecuteScalar()) > 0)
            {
                YedekAl();
                command.CommandText = @"
DELETE FROM Rezervasyonlar WHERE MusteriId IN (SELECT Id FROM SilinecekOrnekMusteriler);
DELETE FROM Kullanicilar WHERE KullaniciAdi = 'musteri' AND Rol = 2
    AND MusteriId IN (SELECT Id FROM SilinecekOrnekMusteriler);
DELETE FROM Musteriler WHERE Id IN (SELECT Id FROM SilinecekOrnekMusteriler);
";
                command.ExecuteNonQuery();
            }

            command.CommandText = "DROP TABLE SilinecekOrnekMusteriler;";
            command.ExecuteNonQuery();
        }

        private void YedekAl()
        {
            var dizin = Path.Combine(Path.GetDirectoryName(databasePath), "yedekler");
            Directory.CreateDirectory(dizin);
            var dosya = Path.Combine(dizin, $"halisaha-ornek-veri-oncesi-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.db");
            var yedekAyar = new SQLiteConnectionStringBuilder { DataSource = dosya, Pooling = false };
            using (var kaynak = Baglan())
            using (var hedef = new SQLiteConnection(yedekAyar.ToString()))
            {
                hedef.Open();
                kaynak.BackupDatabase(hedef, "main", "main", -1, null, 100);
            }
        }
    }
}
