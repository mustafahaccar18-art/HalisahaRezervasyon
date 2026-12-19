using System.Collections.Generic;
using HalisahaRezervasyon.Entities;

namespace HalisahaRezervasyon.Interfaces
{
    public interface IRepository<T> where T : BaseEntity
    {
        List<T> Listele();
        T Bul(int id);
        void Ekle(T kayit);
        void Guncelle(T kayit);
        void Sil(int id);
    }
}
