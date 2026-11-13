using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TDE_03.Services;

namespace TDE_03.ViewModels
{
    public partial class MainViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;

        [ObservableProperty]
        private int totalClientes;

        [ObservableProperty]
        private int totalProdutos;

        [ObservableProperty]
        private int totalCompras;

        [ObservableProperty]
        private int totalItens;

        public MainViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;
            Title = "Menu Principal";
        }

        [RelayCommand]
        public async Task LoadResumoAsync()
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                var resumo = await _databaseService.GetResumoAsync();
                TotalClientes = resumo.Clientes;
                TotalProdutos = resumo.Produtos;
                TotalCompras = resumo.Compras;
                TotalItens = resumo.Itens;
            }
            catch (Exception ex)
            {
                SetError($"Erro ao carregar resumo: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task GoToClientesAsync()
        {
            await Shell.Current.GoToAsync("ClientesPage");
        }

        [RelayCommand]
        private async Task GoToProdutosAsync()
        {
            await Shell.Current.GoToAsync("ProdutosPage");
        }

        [RelayCommand]
        private async Task GoToComprasAsync()
        {
            await Shell.Current.GoToAsync("ComprasPage");
        }
    }
}
