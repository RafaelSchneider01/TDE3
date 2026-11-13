using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TDE_03.Models;
using TDE_03.Services;

namespace TDE_03.ViewModels
{
    public partial class ClientesViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private List<Cliente> _allClientes = new();

        public ObservableCollection<Cliente> Clientes { get; } = new();

        [ObservableProperty]
        private int editingCodigoCliente;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditing))]
        [NotifyPropertyChangedFor(nameof(SaveButtonText))]
        private bool isEditMode;

        public bool IsEditing => IsEditMode;
        public string SaveButtonText => IsEditMode ? "Atualizar Cliente" : "Cadastrar Cliente";

        [ObservableProperty]
        private string nome = string.Empty;

        [ObservableProperty]
        private string rgText = string.Empty;

        [ObservableProperty]
        private string telefone = string.Empty;

        [ObservableProperty]
        private string searchText = string.Empty;

        public ClientesViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;
            Title = "Cadastro de Clientes";
        }

        partial void OnSearchTextChanged(string value)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            Clientes.Clear();
            var term = SearchText?.Trim() ?? string.Empty;
            var filtered = string.IsNullOrEmpty(term)
                ? _allClientes
                : _allClientes.Where(c =>
                    c.Nome.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.RG.ToString().Contains(term) ||
                    c.Telefone.Contains(term, StringComparison.OrdinalIgnoreCase));

            foreach (var item in filtered)
                Clientes.Add(item);
        }

        [RelayCommand]
        public async Task LoadClientesAsync()
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                _allClientes = await _databaseService.GetClientesAsync();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                SetError($"Erro ao carregar clientes: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool ValidateInputs(out long parsedRg)
        {
            parsedRg = 0;

            var nomeTrimmed = Nome?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(nomeTrimmed))
            {
                SetError("Informe o nome do cliente.");
                return false;
            }
            if (nomeTrimmed.Length < 2)
            {
                SetError("O nome deve ter pelo menos 2 caracteres.");
                return false;
            }
            if (nomeTrimmed.Length > 50)
            {
                SetError("O nome deve ter no máximo 50 caracteres.");
                return false;
            }

            var rgTrimmed = RgText?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rgTrimmed))
            {
                SetError("Informe o RG do cliente.");
                return false;
            }
            if (!rgTrimmed.All(char.IsDigit) || rgTrimmed.Length > 10 || !long.TryParse(rgTrimmed, out parsedRg) || parsedRg <= 0)
            {
                SetError("O RG deve conter apenas números (1 a 10 dígitos).");
                return false;
            }

            var telTrimmed = Telefone?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(telTrimmed))
            {
                SetError("Informe o telefone do cliente.");
                return false;
            }
            if (telTrimmed.Length > 14)
            {
                SetError("O telefone deve ter no máximo 14 caracteres.");
                return false;
            }
            var digitCount = telTrimmed.Count(char.IsDigit);
            if (digitCount < 8)
            {
                SetError("O telefone deve conter pelo menos 8 dígitos.");
                return false;
            }

            return true;
        }

        [RelayCommand]
        private async Task SaveClienteAsync()
        {
            ClearMessages();

            if (!ValidateInputs(out long parsedRg))
                return;

            try
            {
                IsBusy = true;

                var rgExists = await _databaseService.RgExistsAsync(parsedRg, IsEditMode ? EditingCodigoCliente : null);
                if (rgExists)
                {
                    SetError("Já existe um cliente cadastrado com este RG.");
                    return;
                }

                var cliente = new Cliente
                {
                    CodigoCliente = IsEditMode ? EditingCodigoCliente : 0,
                    Nome = Nome.Trim(),
                    RG = parsedRg,
                    Telefone = Telefone.Trim()
                };

                await _databaseService.SaveClienteAsync(cliente);
                var msg = IsEditMode ? "Cliente atualizado com sucesso!" : "Cliente cadastrado com sucesso!";
                ResetFormFields();
                SetSuccess(msg);
            }
            catch (Exception ex)
            {
                SetError($"Erro ao salvar cliente: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }

            await LoadClientesAsync();
        }

        [RelayCommand]
        private void EditCliente(Cliente? cliente)
        {
            if (cliente is null) return;
            ClearMessages();

            EditingCodigoCliente = cliente.CodigoCliente;
            Nome = cliente.Nome;
            RgText = cliente.RG.ToString();
            Telefone = cliente.Telefone;
            IsEditMode = true;
        }

        [RelayCommand]
        private async Task DeleteClienteAsync(Cliente? cliente)
        {
            if (cliente is null) return;
            ClearMessages();

            try
            {
                IsBusy = true;

                if (await _databaseService.ClienteHasComprasAsync(cliente.CodigoCliente))
                {
                    SetError($"Não é possível excluir '{cliente.Nome}' porque possui compras vinculadas.");
                    return;
                }

                await _databaseService.DeleteClienteAsync(cliente);
                if (IsEditMode && EditingCodigoCliente == cliente.CodigoCliente)
                    ResetFormFields();

                SetSuccess("Cliente excluído com sucesso!");
            }
            catch (Exception ex)
            {
                SetError($"Erro ao excluir cliente: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }

            await LoadClientesAsync();
        }

        [RelayCommand]
        private void ClearForm()
        {
            ClearMessages();
            ResetFormFields();
        }

        private void ResetFormFields()
        {
            EditingCodigoCliente = 0;
            Nome = string.Empty;
            RgText = string.Empty;
            Telefone = string.Empty;
            IsEditMode = false;
        }
    }
}
