# BeFocusApp – Architecture

This document describes how the app is put together: the layers, the main components, how the
remaining time is calculated, how blocking works and where data is stored. For a user-level overview
see the [README](../README.md).

## Layers

```
┌───────────────────────────────────────────────────────────────┐
│ UI (MAUI)          MainPage, RulesPage, XAML + Localization   │
├───────────────────────────────────────────────────────────────┤
│ Interfaces         IUsageService, INotificationService        │
├───────────────────────────────────────────────────────────────┤
│ Core (no Android)  RuleEngine, RuleStore, AppPolicy,          │
│                    GroupStore, SetupState, AppStorage,        │
│                    UsageCalculator, AppCategories, Models     │
├───────────────────────────────────────────────────────────────┤
│ Android            UsageService, BlockerService,              │
│                    StatusNotifier                             │
└───────────────────────────────────────────────────────────────┘
```

- **UI** talks to the platform only through the interfaces in `Interface/`, which are registered in
  `MauiProgram.cs` (Android only).
- **Core** (`Services/`, `Models/`) has no Android dependencies. `RuleEngine` works on a plain
  dictionary *package name → milliseconds used today*, so it can be unit-tested.
- **Android** code lives in `Platforms/Android/`. `BlockerService` is started by the system, not by
  MAUI, so it cannot use dependency injection; it calls the static members of `UsageService` directly.

## Components

### Models

| Type | Purpose |
| --- | --- |
| `AppUsage` | One installed app: package, name, icon, time today, category, group, limited flag. |
| `AppGroup` | A list of `AppUsage` shown under one header in the main list (total time, shared switch). |
| `Rule` | "If `TriggerPackage` was used ≥ `TriggerMinutes` today, add `RewardMinutes`." |
| `RuleGroup` | Rules of one training app, shown under one header on the rules page. |
| `TimeFormat` | Shared formatting of durations (`"1 h 5 min"`, `"<1 min"`). |

### Services (platform-independent)

| Type | Purpose |
| --- | --- |
| `RuleEngine` | Calculates earned minutes, remaining time and progress of each training app. |
| `RuleStore` | Rules, base budget (default 30 min) and the user-defined order of training apps. `LoadGrouped()` returns rules grouped and ordered the same way for the rules page and the notification. |
| `AppPolicy` | The user's explicit *limited / not limited* choice per app, with fallback to the category default. Cached in memory. |
| `GroupStore` | Custom group assignment (package → group name). |
| `SetupState` | Whether the first-run setup is finished. Before that nothing is blocked or locked. |
| `SettingsLock` | Optional switch: while the budget is used up, Settings (incl. all sub-pages), Google Play, Galaxy Store and the uninstall dialog are blocked, so the blocker cannot be turned off. |
| `AppStorage` | The single gateway to MAUI `Preferences`: plain values and JSON with a safe fallback. Tests replace its backing store with an in-memory one. |
| `UsageCalculator` | Turns resume/pause events into foreground time per app and finds the foreground app. |
| `AppCategories` | Maps Android category codes to group keys and decides which categories are limited by default. |

### Android

| Type | Purpose |
| --- | --- |
| `UsageService` | Implements `IUsageService`: permissions, list of launchable apps with icons and categories, today's usage from `UsageStatsManager` events, the set of apps that are never blocked (launcher, phone, SMS, settings, keyboards, system UI). |
| `BlockerService` | `AccessibilityService` that blocks limited apps when the budget is used up (see below). |
| `StatusNotifier` | Implements `INotificationService`: the persistent notification with remaining minutes and the next rule of each training app, with buttons that open the training apps. |

### UI

| Page | Purpose |
| --- | --- |
| `MainPage` | Today's usage grouped by category or custom group, per-app and per-group switches, permission buttons, first-run setup ("Save and start"). Tapping an app moves it to another group. |
| `RulesPage` | Base budget, add/delete rules, reorder training apps. Read-only while locked. |

## Budget calculation

```
remaining = BaseMinutes
          + Σ RewardMinutes of rules whose training app was used ≥ TriggerMinutes today
          − Σ time today in limited apps (training apps excluded)
```

An app counts as **limited** (`UsageService.IsLimited`) when it:

1. has a launcher activity,
2. is not system-exempt (launcher, dialer, SMS, settings, permission controller, keyboards, this app…),
3. is limited by the user's choice in `AppPolicy`, or — if the user never chose — its category is
   *Games* or *Social*.

Today's usage (`UsageService.ComputeState` → `UsageCalculator.Compute`) is computed by replaying
`UsageEvents` since midnight. Several apps can be resumed at once (split screen, pop-up or minimized
windows; an app moved to a small window is often never paused), so at any moment only **one** app
accrues time: the most recently resumed app that is still resumed. When it pauses, time goes back to
the previously resumed app that is still open. That app is also reported as the foreground app.

While a limited app and a training app are open at the same time (e.g. a browser with a training app
in a floating window over it), the training app earns nothing; the limited app is still charged when it
is on top. `UsageCalculator` reports since when this *conflict* has lasted.

## Blocking (`BlockerService`)

The service combines three triggers so that an app is cut off promptly and reliably:

1. **Accessibility event** (`TYPE_WINDOW_STATE_CHANGED`): when a limited app opens, the budget is
   checked immediately. Events from keyboards and system UI are ignored so they cannot cancel the
   timer of the app that is still in use.
2. **Exact timer**: if time remains, a re-check is scheduled for the moment the budget runs out
   (+1 s).
3. **Watchdog**: every 10 s while the screen is on, the real foreground app (from usage events) is
   checked. This covers missed events.

**Conflict:** when a limited app and a training app are open together, the service shows a toast about
once a minute (training does not count, minutes until closing). After 5 minutes it performs *Home*,
which sends both apps away.

When the budget is used up, the service performs the global *Home* action and shows a toast.
**Settings lock (optional):** with `SettingsLock` switched on, the same check sends away Settings, app
stores and the uninstall dialog while the budget is used up (both on the accessibility event and in the
watchdog). Pages cannot be told apart without reading screen content, so the whole package is blocked.

Training apps and system-exempt apps are never blocked, and nothing is blocked before the first-run
setup is finished.

The persistent notification is refreshed at most every 15 s on app switches and every 60 s from the
watchdog, and never while the screen is off.

## Settings lock

`IUsageService.IsLocked()` is `true` when setup is finished **and** the remaining time is ≤ 0. While
locked, the switches on the main page revert, groups cannot be changed and the rules page is
read-only. Earning time through a training app unlocks the settings again.

## Storage

All data is stored on the device in MAUI `Preferences`:

| Key | Content | Owner |
| --- | --- | --- |
| `rules_json` | JSON list of `Rule` | `RuleStore` |
| `base_minutes` | int, daily base budget | `RuleStore` |
| `rule_order_json` | JSON list of training-app packages in display order | `RuleStore` |
| `exempt_packages` | JSON object package → limited (bool). The key name is historical. | `AppPolicy` |
| `group_overrides_json` | JSON object package → custom group name | `GroupStore` |
| `setup_complete` | bool | `SetupState` |
| `block_settings_when_locked` | bool, optional Settings lock | `SettingsLock` |

## Localization

Strings live in `Resources/Strings/AppResources.resx` (English, default) and `AppResources.cs.resx`
(Czech). Code uses `Strings.Get(key, args…)`; XAML uses the markup extension
`{loc:Translate Key}`. The language follows the device UI culture. Android-side strings for the
accessibility service label/description are in `Platforms/Android/Resources/values*/strings.xml`.

## Adding a feature – where to put it

- Pure calculation or stored setting → `Services/` (keep it free of Android types).
- Anything that needs Android APIs → `Platforms/Android/`, exposed to the UI through an interface in
  `Interface/` and registered in `MauiProgram.cs`.
- New UI text → add the key to **both** `.resx` files.

## Testing

`FocusApp.Tests` (xUnit) references the app project directly. To make that possible without a
separate class library, `FocusApp.csproj` also targets plain `net10.0`; that build contains no
`Platforms/` code and is used only by the tests.

- All storage goes through `AppStorage`, so each test gets a fresh `InMemoryPreferences`
  (`StorageTestBase`). Because the stores are static, test parallelization is disabled.
- Android-only logic is kept thin: the parts worth testing (usage-event replay, category mapping)
  live in `UsageCalculator` and `AppCategories` and are tested there.
- `UsageService`, `BlockerService`, `StatusNotifier` and the XAML pages need a device and are not
  covered by unit tests.
