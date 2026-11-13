using CommunityToolkit.Mvvm.ComponentModel;

namespace TDE_03.ViewModels
{
    public partial class BaseViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private string title = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasError))]
        private string errorMessage = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSuccess))]
        private string successMessage = string.Empty;

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
        public bool HasSuccess => !string.IsNullOrWhiteSpace(SuccessMessage);

        protected void ClearMessages()
        {
            ErrorMessage = string.Empty;
            SuccessMessage = string.Empty;
        }

        protected void SetError(string message)
        {
            SuccessMessage = string.Empty;
            ErrorMessage = message;
        }

        protected void SetSuccess(string message)
        {
            ErrorMessage = string.Empty;
            SuccessMessage = message;
        }
    }
}
