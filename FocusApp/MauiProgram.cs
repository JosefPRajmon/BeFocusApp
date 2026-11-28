using Maui.Android.InAppUpdates;
using Maui.InAppReviews;
using Microsoft.Extensions.Logging;
namespace FocusApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseAndroidInAppUpdates()
                .UseInAppReviews()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
#if ANDROID
            builder.Services.AddSingleton<FocusApp.Interface.IUsageService, FocusApp.Platforms.Android.UsageService>();

            builder.Services.AddSingleton<FocusApp.Interface.INotificationService, FocusApp.Platforms.Android.StatusNotifier>();
#endif
            builder.Services.AddTransient<MainPage>();
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
