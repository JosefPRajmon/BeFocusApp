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
                .UseAndroidInAppUpdates(ConfigureUpdates)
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

        /// <summary>
        /// Every Google Play update is immediate (full-screen, the app cannot be used before it is installed):
        /// updates without a priority have priority 0, so the threshold 0 applies to all of them.
        /// If the user cancels the update, the app closes; it asks again on the next start.
        /// </summary>
        static void ConfigureUpdates(AndroidInAppUpdatesOptions options)
        {
            options.ImmediateUpdatePriority = 0;
#if ANDROID
            options.UpdateCancelledAction = () => Platform.CurrentActivity?.FinishAffinity();
#endif
        }
    }
}
