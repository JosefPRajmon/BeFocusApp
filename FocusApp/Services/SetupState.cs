namespace FocusApp.Services;

// Dokud uživatel nedokončí úvodní nastavení (tlačítko Uložit), blokování nefunguje a nic se nezamyká
public static class SetupState
{
    const string Key = "setup_complete";

    public static bool IsComplete => Preferences.Get(Key, false);

    public static void Complete() => Preferences.Set(Key, true);
}
