using SQLite;
using SQLiteNetExtensionsAsync.Extensions;
using TDE_03.Models;

namespace TDE_03.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection? _connection;
        private readonly SemaphoreSlim _initLock = new(1, 1);

        private async Task<SQLiteAsyncConnection> GetConnectionAsync()
        {
            if (_connection is not null)
                return _connection;

            await _initLock.WaitAsync();
            try
            {
                if (_connection is not null)
                    return _connection;

                var dbPath = Path.Combine(FileSystem.AppDataDirectory, "tde03_relacional.db3");
                _connection = new SQLiteAsyncConnection(dbPath,
                    SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

                await _connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
                await _connection.CreateTableAsync<Cliente>();
                await _connection.CreateTableAsync<Produto>();
                await _connection.CreateTableAsync<Compra>();
                await _connection.CreateTableAsync<ItemCompra>();

                return _connection;
            }
            finally
            {
                _initLock.Release();
            }
        }

        public async Task<(int Clientes, int Produtos, int Compras, int Itens)> GetResumoAsync()
        {
            var db = await GetConnectionAsync();
            var clientes = await db.Table<Cliente>().CountAsync();
            var produtos = await db.Table<Produto>().CountAsync();
            var compras = await db.Table<Compra>().CountAsync();
            var itens = await db.Table<ItemCompra>().CountAsync();
            return (clientes, produtos, compras, itens);
        }

        #region CRUD Cliente

        public async Task<List<Cliente>> GetClientesAsync()
        {
            var db = await GetConnectionAsync();
            return await db.Table<Cliente>().OrderBy(c => c.Nome).ToListAsync();
        }

        public async Task<bool> RgExistsAsync(long rg, int? ignoreCodigoCliente = null)
        {
            var db = await GetConnectionAsync();
            var existing = await db.Table<Cliente>()
                .Where(c => c.RG == rg)
                .FirstOrDefaultAsync();

            if (existing is null)
                return false;

            return !ignoreCodigoCliente.HasValue || existing.CodigoCliente != ignoreCodigoCliente.Value;
        }

        public async Task<bool> ClienteHasComprasAsync(int codigoCliente)
        {
            var db = await GetConnectionAsync();
            var count = await db.Table<Compra>()
                .Where(c => c.CodigoCliente == codigoCliente)
                .CountAsync();
            return count > 0;
        }

        public async Task<int> SaveClienteAsync(Cliente cliente)
        {
            var db = await GetConnectionAsync();
            if (cliente.CodigoCliente != 0)
                return await db.UpdateAsync(cliente);

            return await db.InsertAsync(cliente);
        }

        public async Task<int> DeleteClienteAsync(Cliente cliente)
        {
            var db = await GetConnectionAsync();
            return await db.DeleteAsync(cliente);
        }

        #endregion

        #region CRUD Produto

        public async Task<List<Produto>> GetProdutosAsync()
        {
            var db = await GetConnectionAsync();
            return await db.Table<Produto>().OrderBy(p => p.NomeProduto).ToListAsync();
        }

        public async Task<Produto?> GetProdutoByIdAsync(int codigoProduto)
        {
            var db = await GetConnectionAsync();
            return await db.FindAsync<Produto>(codigoProduto);
        }

        public async Task<bool> ProdutoHasItensAsync(int codigoProduto)
        {
            var db = await GetConnectionAsync();
            var count = await db.Table<ItemCompra>()
                .Where(i => i.CodigoProduto == codigoProduto)
                .CountAsync();
            return count > 0;
        }

        public async Task<int> SaveProdutoAsync(Produto produto)
        {
            var db = await GetConnectionAsync();
            if (produto.CodigoProduto != 0)
                return await db.UpdateAsync(produto);

            return await db.InsertAsync(produto);
        }

        public async Task<int> DeleteProdutoAsync(Produto produto)
        {
            var db = await GetConnectionAsync();
            return await db.DeleteAsync(produto);
        }

        #endregion

        #region CRUD Compra

        public async Task<List<Compra>> GetComprasAsync()
        {
            var db = await GetConnectionAsync();
            var compras = await db.GetAllWithChildrenAsync<Compra>(recursive: true);
            return compras.OrderByDescending(c => c.DataCompra)
                          .ThenByDescending(c => c.CodigoCompra)
                          .ToList();
        }

        public async Task<Compra?> GetCompraByIdAsync(int codigoCompra)
        {
            var db = await GetConnectionAsync();
            return await db.GetWithChildrenAsync<Compra>(codigoCompra, recursive: true);
        }

        public async Task<int> SaveCompraAsync(Compra compra)
        {
            var db = await GetConnectionAsync();
            if (compra.CodigoCompra != 0)
                return await db.UpdateAsync(compra);

            return await db.InsertAsync(compra);
        }

        public async Task CreateCompraComItensAsync(Compra compra, IEnumerable<ItemCompra> itens)
        {
            var db = await GetConnectionAsync();
            var itensList = itens.ToList();

            await db.RunInTransactionAsync(conn =>
            {
                foreach (var item in itensList)
                {
                    var produto = conn.Find<Produto>(item.CodigoProduto)
                        ?? throw new InvalidOperationException($"Produto #{item.CodigoProduto} não encontrado.");

                    if (item.Quantidade > produto.QtdEstoque)
                        throw new InvalidOperationException(
                            $"Estoque insuficiente para '{produto.NomeProduto}'. Disponível: {produto.QtdEstoque}.");

                    item.ValorParcial = produto.Preco * item.Quantidade;
                    produto.QtdEstoque -= item.Quantidade;
                    conn.Update(produto);
                }

                compra.ValorTotal = itensList.Sum(i => i.ValorParcial);
                conn.Insert(compra);

                foreach (var item in itensList)
                {
                    item.CodigoCompra = compra.CodigoCompra;
                    conn.Insert(item);
                }
            });
        }

        public async Task DeleteCompraAsync(Compra compra)
        {
            var db = await GetConnectionAsync();
            var itens = await db.Table<ItemCompra>()
                .Where(i => i.CodigoCompra == compra.CodigoCompra)
                .ToListAsync();

            foreach (var item in itens)
            {
                var produto = await db.FindAsync<Produto>(item.CodigoProduto);
                if (produto is not null)
                {
                    produto.QtdEstoque += item.Quantidade;
                    await db.UpdateAsync(produto);
                }
                await db.DeleteAsync(item);
            }

            await db.DeleteAsync(compra);
        }

        public async Task<decimal> RecalculateCompraTotalAsync(int codigoCompra)
        {
            var db = await GetConnectionAsync();
            var itens = await db.Table<ItemCompra>()
                .Where(i => i.CodigoCompra == codigoCompra)
                .ToListAsync();

            var total = itens.Sum(i => i.ValorParcial);
            var compra = await db.FindAsync<Compra>(codigoCompra);
            if (compra is not null)
            {
                compra.ValorTotal = total;
                await db.UpdateAsync(compra);
            }
            return total;
        }

        #endregion

        #region CRUD ItemCompra

        public async Task<List<ItemCompra>> GetItensByCompraAsync(int codigoCompra)
        {
            var db = await GetConnectionAsync();
            var itens = await db.GetAllWithChildrenAsync<ItemCompra>(
                i => i.CodigoCompra == codigoCompra, recursive: false);
            return itens.OrderBy(i => i.CodigoItem).ToList();
        }

        public async Task AddItemCompraAsync(ItemCompra item)
        {
            var db = await GetConnectionAsync();
            var produto = await db.FindAsync<Produto>(item.CodigoProduto)
                ?? throw new InvalidOperationException("Produto não encontrado.");

            item.ValorParcial = produto.Preco * item.Quantidade;
            produto.QtdEstoque -= item.Quantidade;

            await db.UpdateAsync(produto);
            await db.InsertAsync(item);
            await RecalculateCompraTotalAsync(item.CodigoCompra);
        }

        public async Task UpdateItemCompraAsync(ItemCompra item, int oldQuantidade)
        {
            var db = await GetConnectionAsync();
            var produto = await db.FindAsync<Produto>(item.CodigoProduto)
                ?? throw new InvalidOperationException("Produto não encontrado.");

            int delta = item.Quantidade - oldQuantidade;
            produto.QtdEstoque -= delta;
            item.ValorParcial = produto.Preco * item.Quantidade;

            await db.UpdateAsync(produto);
            await db.UpdateAsync(item);
            await RecalculateCompraTotalAsync(item.CodigoCompra);
        }

        public async Task DeleteItemCompraAsync(ItemCompra item)
        {
            var db = await GetConnectionAsync();
            var produto = await db.FindAsync<Produto>(item.CodigoProduto);
            if (produto is not null)
            {
                produto.QtdEstoque += item.Quantidade;
                await db.UpdateAsync(produto);
            }

            await db.DeleteAsync(item);
            await RecalculateCompraTotalAsync(item.CodigoCompra);
        }

        #endregion
    }
}
