using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TDE_03.Models;
using TDE_03.Services;

namespace TDE_03.ViewModels
{
    public partial class ComprasViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;

        public ObservableCollection<Cliente> Clientes { get; } = new();
        public ObservableCollection<Produto> Produtos { get; } = new();
        public ObservableCollection<Compra> Compras { get; } = new();
        public ObservableCollection<ItemCompra> ItensCompra { get; } = new();

        #region Estado da Compra (Passo 2)

        [ObservableProperty]
        private int editingCodigoCompra;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SaveCompraButtonText))]
        [NotifyPropertyChangedFor(nameof(CompraHeaderText))]
        private bool isEditCompraMode;

        public string SaveCompraButtonText => IsEditCompraMode ? "Atualizar Compra" : "Realizar Compra";
        public string CompraHeaderText => IsEditCompraMode
            ? $"Editando Compra #{EditingCodigoCompra}"
            : "2. Finalizar Compra";

        [ObservableProperty]
        private Cliente? selectedCliente;

        [ObservableProperty]
        private DateTime dataCompra = DateTime.Today;

        public decimal ValorTotalPreview => ItensCompra.Sum(i => i.ValorParcial);

        #endregion

        #region Estado do ItemCompra (Passo 1)

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SaveItemButtonText))]
        [NotifyPropertyChangedFor(nameof(CanSelectItemProduto))]
        private bool isEditItemMode;

        public string SaveItemButtonText => IsEditItemMode ? "Atualizar Item" : "Adicionar Item";
        public bool CanSelectItemProduto => !IsEditItemMode;

        private ItemCompra? _editingItem;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ValorParcialPreview))]
        private Produto? selectedProduto;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ValorParcialPreview))]
        private string quantidadeText = "1";

        public decimal ValorParcialPreview
        {
            get
            {
                if (SelectedProduto is null || !int.TryParse(QuantidadeText?.Trim(), out int qty) || qty <= 0)
                    return 0m;
                return SelectedProduto.Preco * qty;
            }
        }

        #endregion

        public ComprasViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;
            Title = "Realizar Compra";
        }

        [RelayCommand]
        public async Task LoadAllAsync()
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                await LoadLookupsAndComprasInternalAsync(IsEditCompraMode ? EditingCodigoCompra : null);
            }
            catch (Exception ex)
            {
                SetError($"Erro ao carregar dados de compras: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadLookupsAndComprasInternalAsync(int? editingCompraId)
        {
            var clientes = await _databaseService.GetClientesAsync();
            Clientes.Clear();
            foreach (var c in clientes) Clientes.Add(c);

            var produtos = await _databaseService.GetProdutosAsync();
            Produtos.Clear();
            foreach (var p in produtos) Produtos.Add(p);

            var compras = await _databaseService.GetComprasAsync();
            Compras.Clear();
            foreach (var comp in compras) Compras.Add(comp);

            if (editingCompraId.HasValue)
            {
                var itens = await _databaseService.GetItensByCompraAsync(editingCompraId.Value);
                ItensCompra.Clear();
                foreach (var item in itens) ItensCompra.Add(item);
                OnPropertyChanged(nameof(ValorTotalPreview));
            }
        }

        #region Passo 1: ItemCompra CRUD (Carrinho ou Compra em Edição)

        private bool ValidateItemInputs(out int quantidade)
        {
            quantidade = 0;

            if (SelectedProduto is null)
            {
                SetError("Selecione um produto para adicionar.");
                return false;
            }

            if (!int.TryParse(QuantidadeText?.Trim(), out quantidade) || quantidade <= 0)
            {
                SetError("A quantidade deve ser um número inteiro maior que zero.");
                return false;
            }

            if (IsEditCompraMode)
            {
                if (IsEditItemMode && _editingItem is not null)
                {
                    int delta = quantidade - _editingItem.Quantidade;
                    if (delta > SelectedProduto.QtdEstoque)
                    {
                        SetError($"Estoque insuficiente. Disponível adicional: {SelectedProduto.QtdEstoque} unidade(s).");
                        return false;
                    }
                }
                else if (quantidade > SelectedProduto.QtdEstoque)
                {
                    SetError($"Estoque insuficiente para '{SelectedProduto.NomeProduto}'. Disponível: {SelectedProduto.QtdEstoque}.");
                    return false;
                }
            }
            else
            {
                int jaNoCarrinho = ItensCompra
                    .Where(i => i.CodigoProduto == SelectedProduto.CodigoProduto && !ReferenceEquals(i, _editingItem))
                    .Sum(i => i.Quantidade);

                if (jaNoCarrinho + quantidade > SelectedProduto.QtdEstoque)
                {
                    int disponivelRestante = Math.Max(0, SelectedProduto.QtdEstoque - jaNoCarrinho);
                    SetError($"Estoque insuficiente para '{SelectedProduto.NomeProduto}'. Disponível para adicionar: {disponivelRestante}.");
                    return false;
                }
            }

            return true;
        }

        [RelayCommand]
        private async Task SaveItemAsync()
        {
            ClearMessages();

            if (!ValidateItemInputs(out int quantidade))
                return;

            if (!IsEditCompraMode)
            {
                if (IsEditItemMode && _editingItem is not null)
                {
                    _editingItem.Quantidade = quantidade;
                    _editingItem.ValorParcial = SelectedProduto!.Preco * quantidade;
                    RefreshCartCollection();
                    ResetItemFormFields();
                    SetSuccess("Item atualizado no carrinho!");
                }
                else
                {
                    var existente = ItensCompra.FirstOrDefault(i => i.CodigoProduto == SelectedProduto!.CodigoProduto);
                    if (existente is not null)
                    {
                        existente.Quantidade += quantidade;
                        existente.ValorParcial = SelectedProduto!.Preco * existente.Quantidade;
                        RefreshCartCollection();
                    }
                    else
                    {
                        ItensCompra.Add(new ItemCompra
                        {
                            CodigoProduto = SelectedProduto!.CodigoProduto,
                            Produto = SelectedProduto,
                            Quantidade = quantidade,
                            ValorParcial = SelectedProduto.Preco * quantidade
                        });
                        OnPropertyChanged(nameof(ValorTotalPreview));
                    }

                    ResetItemFormFields();
                    SetSuccess("Item adicionado ao carrinho!");
                }
                return;
            }

            try
            {
                IsBusy = true;

                if (IsEditItemMode && _editingItem is not null)
                {
                    int oldQty = _editingItem.Quantidade;
                    _editingItem.Quantidade = quantidade;
                    await _databaseService.UpdateItemCompraAsync(_editingItem, oldQty);
                    ResetItemFormFields();
                    await LoadLookupsAndComprasInternalAsync(EditingCodigoCompra);
                    SetSuccess("Item atualizado na compra!");
                }
                else
                {
                    var novoItem = new ItemCompra
                    {
                        CodigoCompra = EditingCodigoCompra,
                        CodigoProduto = SelectedProduto!.CodigoProduto,
                        Quantidade = quantidade
                    };

                    await _databaseService.AddItemCompraAsync(novoItem);
                    ResetItemFormFields();
                    await LoadLookupsAndComprasInternalAsync(EditingCodigoCompra);
                    SetSuccess("Item adicionado à compra!");
                }
            }
            catch (Exception ex)
            {
                SetError($"Erro ao salvar item: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void EditItem(ItemCompra? item)
        {
            if (item is null) return;
            ClearMessages();

            _editingItem = item;
            SelectedProduto = Produtos.FirstOrDefault(p => p.CodigoProduto == item.CodigoProduto);
            QuantidadeText = item.Quantidade.ToString();
            IsEditItemMode = true;
        }

        [RelayCommand]
        private async Task DeleteItemAsync(ItemCompra? item)
        {
            if (item is null) return;
            ClearMessages();

            if (!IsEditCompraMode)
            {
                ItensCompra.Remove(item);
                if (IsEditItemMode && ReferenceEquals(_editingItem, item))
                    ResetItemFormFields();

                OnPropertyChanged(nameof(ValorTotalPreview));
                SetSuccess("Item removido do carrinho!");
                return;
            }

            try
            {
                IsBusy = true;
                await _databaseService.DeleteItemCompraAsync(item);
                if (IsEditItemMode && _editingItem?.CodigoItem == item.CodigoItem)
                    ResetItemFormFields();

                await LoadLookupsAndComprasInternalAsync(EditingCodigoCompra);
                SetSuccess("Item removido da compra e estoque restaurado!");
            }
            catch (Exception ex)
            {
                SetError($"Erro ao excluir item: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void ClearItemForm()
        {
            ClearMessages();
            ResetItemFormFields();
        }

        private void ResetItemFormFields()
        {
            _editingItem = null;
            SelectedProduto = null;
            QuantidadeText = "1";
            IsEditItemMode = false;
        }

        private void RefreshCartCollection()
        {
            var snapshot = ItensCompra.ToList();
            ItensCompra.Clear();
            foreach (var item in snapshot)
                ItensCompra.Add(item);
            OnPropertyChanged(nameof(ValorTotalPreview));
        }

        #endregion

        #region Passo 2: Compra CRUD (Finalizar / Editar / Excluir)

        private bool ValidateCompraInputs()
        {
            if (ItensCompra.Count == 0)
            {
                SetError("Adicione pelo menos 1 item antes de realizar a compra.");
                return false;
            }

            if (SelectedCliente is null)
            {
                SetError("Selecione um cliente para finalizar a compra.");
                return false;
            }

            if (DataCompra.Date > DateTime.Today.AddDays(1))
            {
                SetError("A data da compra não pode ser futura.");
                return false;
            }

            return true;
        }

        [RelayCommand]
        private async Task SaveCompraAsync()
        {
            ClearMessages();

            if (!ValidateCompraInputs())
                return;

            try
            {
                IsBusy = true;

                if (IsEditCompraMode)
                {
                    var compra = new Compra
                    {
                        CodigoCompra = EditingCodigoCompra,
                        CodigoCliente = SelectedCliente!.CodigoCliente,
                        DataCompra = DataCompra.Date,
                        ValorTotal = ValorTotalPreview
                    };

                    await _databaseService.SaveCompraAsync(compra);
                    int updatedId = compra.CodigoCompra;
                    ResetAllForms();
                    await LoadLookupsAndComprasInternalAsync(null);
                    SetSuccess($"Compra #{updatedId} atualizada com sucesso!");
                }
                else
                {
                    var novaCompra = new Compra
                    {
                        CodigoCliente = SelectedCliente!.CodigoCliente,
                        DataCompra = DataCompra.Date
                    };

                    await _databaseService.CreateCompraComItensAsync(novaCompra, ItensCompra);
                    int createdId = novaCompra.CodigoCompra;
                    ResetAllForms();
                    await LoadLookupsAndComprasInternalAsync(null);
                    SetSuccess($"Compra #{createdId} realizada com sucesso!");
                }
            }
            catch (Exception ex)
            {
                SetError($"Erro ao finalizar compra: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task EditCompraAsync(Compra? compra)
        {
            if (compra is null) return;
            ClearMessages();
            ResetItemFormFields();

            try
            {
                IsBusy = true;
                EditingCodigoCompra = compra.CodigoCompra;
                DataCompra = compra.DataCompra;
                SelectedCliente = Clientes.FirstOrDefault(c => c.CodigoCliente == compra.CodigoCliente);
                IsEditCompraMode = true;

                await LoadLookupsAndComprasInternalAsync(compra.CodigoCompra);
                SetSuccess($"Editando Compra #{compra.CodigoCompra}. Altere os itens, cliente ou data.");
            }
            catch (Exception ex)
            {
                SetError($"Erro ao carregar compra para edição: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task DeleteCompraAsync(Compra? compra)
        {
            if (compra is null) return;
            ClearMessages();

            try
            {
                IsBusy = true;
                await _databaseService.DeleteCompraAsync(compra);

                if (IsEditCompraMode && EditingCodigoCompra == compra.CodigoCompra)
                    ResetAllForms();

                await LoadLookupsAndComprasInternalAsync(IsEditCompraMode ? EditingCodigoCompra : null);
                SetSuccess($"Compra #{compra.CodigoCompra} excluída e estoque restaurado!");
            }
            catch (Exception ex)
            {
                SetError($"Erro ao excluir compra: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void ClearCompraForm()
        {
            ClearMessages();
            ResetAllForms();
        }

        private void ResetAllForms()
        {
            ResetItemFormFields();
            EditingCodigoCompra = 0;
            SelectedCliente = null;
            DataCompra = DateTime.Today;
            IsEditCompraMode = false;
            ItensCompra.Clear();
            OnPropertyChanged(nameof(ValorTotalPreview));
        }

        #endregion
    }
}
