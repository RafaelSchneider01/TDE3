using SQLite;
using SQLiteNetExtensions.Attributes;

namespace TDE_03.Models
{
    [Table("Cliente")]
    public class Cliente
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCliente { get; set; }

        [MaxLength(50), NotNull]
        public string Nome { get; set; } = string.Empty;

        public long RG { get; set; }

        [MaxLength(14), NotNull]
        public string Telefone { get; set; } = string.Empty;

        [OneToMany(CascadeOperations = CascadeOperation.All)]
        public List<Compra> Compras { get; set; } = new();

        [Ignore]
        public string DisplayText => $"{CodigoCliente} - {Nome}";
    }
}
