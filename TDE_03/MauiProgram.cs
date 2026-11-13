using Microsoft.Extensions.Logging;
using TDE_03.Services;
using TDE_03.ViewModels;
using TDE_03.Views;

namespace TDE_03
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddSingleton<DatabaseService>();

            builder.Services.AddTransient<MainViewModel>();
            builder.Services.AddTransient<ClientesViewModel>();
            builder.Services.AddTransient<ProdutosViewModel>();
            builder.Services.AddTransient<ComprasViewModel>();

            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<ClientesPage>();
            builder.Services.AddTransient<ProdutosPage>();
            builder.Services.AddTransient<ComprasPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
