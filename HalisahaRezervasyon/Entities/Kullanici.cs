namespace HalisahaRezervasyon.Entities
{
    internal enum KullaniciRolu
    {
        Admin = 1,
        Musteri = 2
    }

    internal sealed class Kullanici : BaseEntity
    {
        public Kullanici(string kullaniciAdi, string adSoyad, KullaniciRolu rol, int? musteriId)
        {
            KullaniciAdi = kullaniciAdi;
            AdSoyad = adSoyad;
            Rol = rol;
            MusteriId = musteriId;
        }

        public string KullaniciAdi { get; }
        public string AdSoyad { get; }
        public KullaniciRolu Rol { get; }
        public int? MusteriId { get; }
        internal string Eposta { get; set; }
        internal long? GeciciBitisUtc { get; set; }
        public bool AdminMi => Rol == KullaniciRolu.Admin;
        public string RolAdi => AdminMi ? "Admin" : "Müşteri";
    }
}
