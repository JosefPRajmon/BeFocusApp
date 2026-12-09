# BeFocusApp

**Earn your screen time.** An Android app built with .NET MAUI that limits distracting apps and gives you time back only when you spend time on things you actually want to do: learning a language, memory training, exercise.

🇨🇿 [Česká verze](README.cs.md)

## How it works

1. **Choose what is limited.** Games and social apps are preselected. Apps are grouped by their Android category, and you can create your own groups (e.g. "Banks") and switch a whole group at once.
2. **Set a base budget** (default 30 min/day) for limited apps.
3. **Add rules.** *"If I use DuoCards for at least 15 min today, add 45 min."* A training app can have several rules; the notification always shows the nearest unfulfilled one.
4. **Use your limited apps within the remaining time.** When the time is up, the app sends you back to the home screen. Spend time on your training apps to earn more.
5. **Settings lock** once your limit is used up, so you cannot simply switch the blocking off. They unlock again when you earn time.

```
remaining = base budget + rewards of fulfilled rules − time in limited apps
```

Training apps (the ones used in rules) never count against the budget, and phone, SMS, launcher, system settings and keyboards are never blocked.

## Features

- Per-app usage for today (read from Android usage events), with app icons
- Automatic grouping by app category plus custom groups with a shared switch
- Rules with tiers per app ("≥ 15 min → +45 min", "≥ 60 min → +20 min")
- Blocking through an `AccessibilityService`, with a timer that cuts an open app off exactly when the budget runs out
- A limited app open together with a training app (split screen, floating window): training does not count, a warning appears and after 5 minutes both apps are closed
- Persistent notification: minutes remaining, nearest rule per training app, tap to open the training app
- First-run setup: nothing is blocked until you review the apps and rules and press **Save and start**
- Settings lock when the limit is used up
- Optional: block system Settings, Google Play, Galaxy Store and uninstalling while the limit is used up (switch on the rules page)
- English and Czech, selected automatically from the device language

## Tech

| Area | Choice |
| --- | --- |
| Framework | .NET MAUI (`net10.0-android`), C# |
| Usage data | `UsageStatsManager.QueryEvents` (`ActivityResumed` / `ActivityPaused`, time goes only to the app in use) |
| Blocking | `AccessibilityService` (`TYPE_WINDOW_STATE_CHANGED`) |
| Storage | MAUI `Preferences` (JSON for rules, groups and per-app choices) |
| Notification | Platform `Notification.Builder`, no extra NuGet packages |
| Localization | `.resx` resources (`AppResources.resx` = English, `AppResources.cs.resx` = Czech) and a XAML markup extension `{loc:Translate Key}` |

## Project structure

```
FocusApp/
├── Models/               AppUsage, AppGroup, Rule (+ RuleGroup)
├── Services/             Platform-independent logic and storage
│   ├── RuleEngine.cs       remaining time and rule progress
│   ├── RuleStore.cs        rules and base budget
│   ├── AppPolicy.cs        per-app limit choices and category defaults
│   ├── GroupStore.cs       custom groups
│   ├── SetupState.cs       first-run setup flag
│   ├── UsageCalculator.cs  today's time per app from resume/pause events
│   ├── AppCategories.cs    Android category → group, default limits
│   └── AppStorage.cs       single gateway to MAUI Preferences (JSON helpers)
├── Interface/            IUsageService, INotificationService (platform abstractions)
├── Platforms/Android/    Android implementations
│   ├── UsageService.cs     usage events, app list, icons, categories
│   ├── BlockerService.cs   accessibility service that blocks apps
│   ├── StatusNotifier.cs   persistent notification
│   └── Resources/          accessibility config, strings (en / cs), icon
├── Localization/         Strings.cs, TranslateExtension.cs
├── Resources/Strings/    AppResources.resx, AppResources.cs.resx
├── MainPage.xaml(.cs)    today's usage, groups, setup
└── RulesPage.xaml(.cs)   base budget and rules
```

The Android-specific code sits behind interfaces, and the rule calculation (`RuleEngine`) works on plain data (usage per package in milliseconds), which keeps the core logic separate from the platform.

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for a detailed description of the components, data flow and storage.

## Permissions

| Permission / service | Why |
| --- | --- |
| Usage access (`PACKAGE_USAGE_STATS`) | Measure time spent in each app |
| Accessibility service | Detect which app was opened and return you to the home screen. It does not read screen content. |
| Notifications (`POST_NOTIFICATIONS`) | Persistent status notification |
| `<queries>` for launcher intents | List installed apps |

All data stays on the device.

## Build and run

Requirements: Visual Studio with the .NET MAUI workload and the .NET SDK matching `net10.0-android`, plus an Android device (an emulator has little usage data).

1. Open `FocusApp.slnx` and select the Android target.
2. Run on a device.
3. In the app, allow usage access and turn on the **Focus blocker** service in Accessibility settings.
4. Pick limited apps, add your rules and press **Save and start**.

## Tests

Unit tests (xUnit) live in `FocusApp.Tests/` and cover all platform-independent code: budget calculation, rule storage and order, per-app policy, groups, setup state, usage-event replay, categories, models and localization (including a check that Czech has the same keys and placeholders as English).

The app project also targets plain `net10.0` (no platform code) so the tests can reference it directly, without a separate class library. Storage is swapped for an in-memory store in tests.

```
dotnet test FocusApp.Tests
```

Or use Test Explorer in Visual Studio.

## Known limitations

- Android always lets the user turn off an accessibility service or uninstall an app, and apps may not prevent it. The settings lock only applies inside the app. With the optional Settings lock the usual ways are blocked while the limit is used up, but restarting in safe mode still turns the service off.
- While you still have time left, settings can be loosened (e.g. a higher budget). Delaying such changes is on the roadmap.
- App categories are declared by app authors; many apps (including banks) have none and land in "Other". Assign them to a group once by tapping the app.
- Some phones keep floating windows open after *Home*; the check then repeats every 10 s while the conflict lasts.
- Aggressive battery management (Samsung, Xiaomi, …) can stop background services; disable battery optimization for the app.

## Roadmap

- Loosening changes take effect only at midnight
- Google Play in-app update check and review prompt
- DNS/VPN-based blocking of selected domains instead of whole apps
- A local API so other apps can award points
