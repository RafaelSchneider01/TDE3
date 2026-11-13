using SQLite;
using SQLiteNetExtensions.Attributes;

namespace TDE_03.Models
{
    [Table("Produto")]
    public class Produto
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoProduto { get; set; }

        [MaxLength(50), NotNull]
        public string NomeProduto { get; set; } = string.Empty;

        [MaxLength(50), NotNull]
        public string Tipo { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int QtdEstoque { get; set; }

        [OneToMany(CascadeOperations = CascadeOperation.All)]
        public List<ItemCompra> ItensCompra { get; set; } = new();

        [Ignore]
        public string DisplayText => $"{NomeProduto} ({Preco:C2} | Estoque: {QtdEstoque})";
    }
}
