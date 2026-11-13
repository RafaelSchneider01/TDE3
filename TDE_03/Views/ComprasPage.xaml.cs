using TDE_03.ViewModels;

namespace TDE_03.Views
{
    public partial class ComprasPage : ContentPage
    {
        private readonly ComprasViewModel _viewModel;

        public ComprasPage(ComprasViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAllAsync();
        }
    }
}
