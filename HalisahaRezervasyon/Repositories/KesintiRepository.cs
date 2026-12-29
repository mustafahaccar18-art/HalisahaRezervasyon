using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;

namespace HalisahaRezervasyon.Repositories
{
    internal sealed class KesintiRepository
    {
        private readonly SqliteDatabase db;
        public KesintiRepository(SqliteDatabase db) => this.db = db;

        // Kısmen bakımda geçen bir saat de bir saatlik maç için uygun değildir.
        public HashSet<(int saha, DateTime saat)> KapaliSaatler(DateTime ilk, DateTime son)
        {
            var sonuc = new HashSet<(int, DateTime)>();
            using (var c = db.Baglan())
            using (var cmd = new SQLiteCommand(@"SELECT SahaId,Baslangic,Bitis FROM SahaKesintileri
                WHERE Baslangic<@son AND (Bitis IS NULL OR Bitis>@ilk)", c))
            {
                cmd.Parameters.AddWithValue("@ilk", ilk.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@son", son.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    var bas = DateTime.Parse(r.GetString(1), CultureInfo.InvariantCulture);
                    var bit = r.IsDBNull(2) ? son : DateTime.Parse(r.GetString(2), CultureInfo.InvariantCulture);
                    if (bit <= bas) continue;
                    var saat = bas < ilk ? ilk : bas.Date.AddHours(bas.Hour);
                    for (; saat < bit && saat < son; saat = saat.AddHours(1))
                        sonuc.Add((r.GetInt32(0), saat));
                }
            }
            return sonuc;
        }
    }
}
