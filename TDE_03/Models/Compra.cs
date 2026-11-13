using SQLite;
using SQLiteNetExtensions.Attributes;

namespace TDE_03.Models
{
    [Table("Compra")]
    public class Compra
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCompra { get; set; }

        public DateTime DataCompra { get; set; } = DateTime.Today;

        public decimal ValorTotal { get; set; }

        [ForeignKey(typeof(Cliente))]
        public int CodigoCliente { get; set; }

        [ManyToOne]
        public Cliente? Cliente { get; set; }

        [OneToMany(CascadeOperations = CascadeOperation.All)]
        public List<ItemCompra> ItensCompra { get; set; } = new();

        [Ignore]
        public string ClienteNome => Cliente?.Nome ?? $"Cliente #{CodigoCliente}";

        [Ignore]
        public string DataFormatada => DataCompra.ToString("dd/MM/yyyy");
    }
}
