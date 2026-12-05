namespace FocusApp.Models;

/// <summary>Formats usage durations for the UI, e.g. "1 h 05 min" or "&lt;1 min".</summary>
static class TimeFormat
{
    public static string Duration(TimeSpan t) =>
        t.TotalMinutes < 1 ? "<1 min" : $"{(int)t.TotalHours} h {t.Minutes} min";
}
