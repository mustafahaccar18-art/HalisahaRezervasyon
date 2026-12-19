using System;

namespace HalisahaRezervasyon.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; internal set; }
        public DateTime OlusturmaTarihi { get; internal set; } = DateTime.UtcNow;
    }
}
