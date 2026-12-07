using Microsoft.Extensions.Logging;
using AppOdontologia.Services;
using AppOdontologia.ViewModels;
using AppOdontologia.Views;

namespace AppOdontologia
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

            // Los Entry viven dentro de un Border con borde propio: sacamos el borde nativo
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinBorde", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif WINDOWS
                var transparente = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
                var sinGrosor = new Microsoft.UI.Xaml.Thickness(0);
                var r = handler.PlatformView.Resources;

                r["TextControlBorderThemeThickness"] = sinGrosor;
                r["TextControlBorderThemeThicknessFocused"] = sinGrosor;
                r["TextControlBackground"] = transparente;
                r["TextControlBackgroundPointerOver"] = transparente;
                r["TextControlBackgroundFocused"] = transparente;
                r["TextControlBorderBrush"] = transparente;
                r["TextControlBorderBrushPointerOver"] = transparente;
                r["TextControlBorderBrushFocused"] = transparente;

                handler.PlatformView.BorderThickness = sinGrosor;
#endif
            });

#if DEBUG
            builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<ApiService>();
            builder.Services.AddSingleton<ConsultorioService>();
            builder.Services.AddTransient<TurnosViewModels>();
            builder.Services.AddTransient<TurnoPage>();
            builder.Services.AddTransient<ListaTurnosViewModel>();
            builder.Services.AddTransient<ListaTurnosPage>();

            return builder.Build();
        }
    }
}