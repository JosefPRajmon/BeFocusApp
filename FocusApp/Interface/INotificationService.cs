namespace FocusApp.Interface;

/// <summary>The persistent status notification (remaining minutes and rule progress).</summary>
public interface INotificationService
{
    /// <summary><c>true</c> if the app may post notifications (always true below Android 13).</summary>
    bool HasPermission();

    /// <summary>Asks the user for the notification permission if it is missing.</summary>
    void RequestPermission();

    /// <summary>Recalculates and re-posts the persistent notification.</summary>
    void Refresh();
}
