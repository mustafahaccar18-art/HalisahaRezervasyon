using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Interfaces;

namespace HalisahaRezervasyon.Repositories
{
    internal abstract class SqliteRepository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly SqliteDatabase database;

        protected SqliteRepository(SqliteDatabase database) => this.database = database;

        protected abstract string Tablo { get; }
        protected abstract T Oku(SQLiteDataReader reader);
        protected abstract Dictionary<string, object> Alanlar(T kayit);

        protected virtual string OkumaKaynagi => Tablo;

        public List<T> Listele()
        {
            var kayitlar = new List<T>();
            using (var connection = database.Baglan())
            using (var command = new SQLiteCommand($"SELECT * FROM {OkumaKaynagi} ORDER BY Id;", connection))
            {
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        kayitlar.Add(KayitOku(reader));
                }
            }
            return kayitlar;
        }

        public T Bul(int id)
        {
            using (var connection = database.Baglan())
            using (var command = new SQLiteCommand($"SELECT * FROM {OkumaKaynagi} WHERE Id = @id;", connection))
            {
                command.Parameters.AddWithValue("@id", id);
                using (var reader = command.ExecuteReader())
                    return reader.Read() ? KayitOku(reader) : null;
            }
        }

        public void Ekle(T kayit)
        {
            using (var connection = database.Baglan())
                Ekle(kayit, connection, null);
        }

        internal void Ekle(T kayit, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            var alanlar = Alanlar(kayit);
            alanlar.Add("OlusturmaTarihi", kayit.OlusturmaTarihi.ToString("O", CultureInfo.InvariantCulture));
            var sutunlar = string.Join(", ", alanlar.Keys);
            var parametreler = string.Join(", ", alanlar.Keys.Select(ad => "@" + ad));
            using (var command = new SQLiteCommand($"INSERT INTO {Tablo} ({sutunlar}) VALUES ({parametreler});", connection, transaction))
            {
                ParametreleriEkle(command, alanlar);
                command.ExecuteNonQuery();
                kayit.Id = checked((int)connection.LastInsertRowId);
            }
        }

        protected virtual void GuncellemeKontrol(T kayit, SQLiteConnection connection, SQLiteTransaction transaction) { }

        public void Guncelle(T kayit)
        {
            var alanlar = Alanlar(kayit);
            var atamalar = string.Join(", ", alanlar.Keys.Select(ad => ad + " = @" + ad));
            using (var connection = database.Baglan())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SQLiteCommand($"UPDATE {Tablo} SET {atamalar} WHERE Id = @id;", connection, transaction))
            {
                GuncellemeKontrol(kayit, connection, transaction);
                ParametreleriEkle(command, alanlar);
                IdIleCalistir(command, kayit.Id);
                transaction.Commit();
            }
        }

        public void Sil(int id)
        {
            using (var connection = database.Baglan())
            using (var command = new SQLiteCommand($"DELETE FROM {Tablo} WHERE Id = @id;", connection))
            {
                IdIleCalistir(command, id);
            }
        }

        protected T KayitOku(SQLiteDataReader reader)
        {
            var kayit = Oku(reader);
            kayit.Id = Convert.ToInt32(reader["Id"]);
            kayit.OlusturmaTarihi = DateTime.ParseExact((string)reader["OlusturmaTarihi"], "O",
                CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return kayit;
        }

        private static void ParametreleriEkle(SQLiteCommand command, Dictionary<string, object> alanlar)
        {
            foreach (var alan in alanlar)
                command.Parameters.AddWithValue("@" + alan.Key, alan.Value);
        }

        private static void IdIleCalistir(SQLiteCommand command, int id)
        {
            command.Parameters.AddWithValue("@id", id);
            if (command.ExecuteNonQuery() == 0)
                throw new InvalidOperationException("Kayıt bulunamadı. Listeyi yenileyin.");
        }
    }
}
