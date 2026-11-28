namespace FocusApp.Services;

public interface INotificationService
{
    bool HasPermission();
    void RequestPermission();
    // Přepočítá a znovu zobrazí stálé oznámení
    void Refresh();
}
