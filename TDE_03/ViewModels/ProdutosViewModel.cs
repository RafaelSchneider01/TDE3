using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TDE_03.Models;
using TDE_03.Services;

namespace TDE_03.ViewModels
{
    public partial class ProdutosViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private List<Produto> _allProdutos = new();

        public ObservableCollection<Produto> Produtos { get; } = new();

        [ObservableProperty]
        private int editingCodigoProduto;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditing))]
        [NotifyPropertyChangedFor(nameof(SaveButtonText))]
        private bool isEditMode;

        public bool IsEditing => IsEditMode;
        public string SaveButtonText => IsEditMode ? "Atualizar Produto" : "Cadastrar Produto";

        [ObservableProperty]
        private string nomeProduto = string.Empty;

        [ObservableProperty]
        private string tipo = string.Empty;

        [ObservableProperty]
        private string precoText = string.Empty;

        [ObservableProperty]
        private string qtdEstoqueText = string.Empty;

        [ObservableProperty]
        private string searchText = string.Empty;

        public ProdutosViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;
            Title = "Cadastro de Produtos";
        }

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            Produtos.Clear();
            var term = SearchText?.Trim() ?? string.Empty;
            var filtered = string.IsNullOrEmpty(term)
                ? _allProdutos
                : _allProdutos.Where(p =>
                    p.NomeProduto.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Tipo.Contains(term, StringComparison.OrdinalIgnoreCase));

            foreach (var item in filtered)
                Produtos.Add(item);
        }

        [RelayCommand]
        public async Task LoadProdutosAsync()
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                _allProdutos = await _databaseService.GetProdutosAsync();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                SetError($"Erro ao carregar produtos: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool ValidateInputs(out decimal parsedPreco, out int parsedEstoque)
        {
            parsedPreco = 0;
            parsedEstoque = 0;

            var nomeTrimmed = NomeProduto?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(nomeTrimmed))
            {
                SetError("Informe o nome do produto.");
                return false;
            }
            if (nomeTrimmed.Length > 50)
            {
                SetError("O nome do produto deve ter no máximo 50 caracteres.");
                return false;
            }

            var tipoTrimmed = Tipo?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(tipoTrimmed))
            {
                SetError("Informe o tipo do produto.");
                return false;
            }
            if (tipoTrimmed.Length > 50)
            {
                SetError("O tipo do produto deve ter no máximo 50 caracteres.");
                return false;
            }

            var precoTrimmed = PrecoText?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(precoTrimmed))
            {
                SetError("Informe o preço do produto.");
                return false;
            }
            if (!TryParseDecimalFlexible(precoTrimmed, out parsedPreco) || parsedPreco <= 0)
            {
                SetError("O preço deve ser um valor numérico maior que zero.");
                return false;
            }

            var estoqueTrimmed = QtdEstoqueText?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(estoqueTrimmed))
            {
                SetError("Informe a quantidade em estoque.");
                return false;
            }
            if (!int.TryParse(estoqueTrimmed, out parsedEstoque) || parsedEstoque < 0)
            {
                SetError("A quantidade em estoque deve ser um número inteiro maior ou igual a zero.");
                return false;
            }

            return true;
        }

        private static bool TryParseDecimalFlexible(string input, out decimal value)
        {
            var normalized = input.Replace("R$", "", StringComparison.OrdinalIgnoreCase).Trim();
            return decimal.TryParse(normalized, NumberStyles.Number, new CultureInfo("pt-BR"), out value)
                || decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        [RelayCommand]
        private async Task SaveProdutoAsync()
        {
            ClearMessages();

            if (!ValidateInputs(out decimal parsedPreco, out int parsedEstoque))
                return;

            try
            {
                IsBusy = true;

                var produto = new Produto
                {
                    CodigoProduto = IsEditMode ? EditingCodigoProduto : 0,
                    NomeProduto = NomeProduto.Trim(),
                    Tipo = Tipo.Trim(),
                    Preco = parsedPreco,
                    QtdEstoque = parsedEstoque
                };

                await _databaseService.SaveProdutoAsync(produto);
                var msg = IsEditMode ? "Produto atualizado com sucesso!" : "Produto cadastrado com sucesso!";
                ResetFormFields();
                SetSuccess(msg);
            }
            catch (Exception ex)
            {
                SetError($"Erro ao salvar produto: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }

            await LoadProdutosAsync();
        }

        [RelayCommand]
        private void EditProduto(Produto? produto)
        {
            if (produto is null) return;
            ClearMessages();

            EditingCodigoProduto = produto.CodigoProduto;
            NomeProduto = produto.NomeProduto;
            Tipo = produto.Tipo;
            PrecoText = produto.Preco.ToString("F2", new CultureInfo("pt-BR"));
            QtdEstoqueText = produto.QtdEstoque.ToString();
            IsEditMode = true;
        }

        [RelayCommand]
        private async Task DeleteProdutoAsync(Produto? produto)
        {
            if (produto is null) return;
            ClearMessages();

            try
            {
                IsBusy = true;

                if (await _databaseService.ProdutoHasItensAsync(produto.CodigoProduto))
                {
                    SetError($"Não é possível excluir '{produto.NomeProduto}' porque está vinculado a itens de compra.");
                    return;
                }

                await _databaseService.DeleteProdutoAsync(produto);
                if (IsEditMode && EditingCodigoProduto == produto.CodigoProduto)
                    ResetFormFields();

                SetSuccess("Produto excluído com sucesso!");
            }
            catch (Exception ex)
            {
                SetError($"Erro ao excluir produto: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }

            await LoadProdutosAsync();
        }

        [RelayCommand]
        private void ClearForm()
        {
            ClearMessages();
            ResetFormFields();
        }

        private void ResetFormFields()
        {
            EditingCodigoProduto = 0;
            NomeProduto = string.Empty;
            Tipo = string.Empty;
            PrecoText = string.Empty;
            QtdEstoqueText = string.Empty;
            IsEditMode = false;
        }
    }
}
