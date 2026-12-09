# BeFocusApp

**Získej čas u telefonu zpátky.** Android aplikace v .NET MAUI, která omezuje rozptylující aplikace a čas ti vrátí, až když se věnuješ tomu, co opravdu chceš: učení jazyků, trénink paměti, cvičení.

🇬🇧 [English version](README.md)

## Jak to funguje

1. **Vybereš, co se omezuje.** Předvybrané jsou hry a sociální sítě. Aplikace se seskupují podle kategorie v Androidu a můžeš si vytvořit vlastní skupiny (např. "Banky") a přepínat celou skupinu najednou.
2. **Nastavíš základní rozpočet** (výchozí 30 min/den) pro omezené aplikace.
3. **Přidáš pravidla.** *"Pokud dnes použiju DuoCards alespoň 15 min, přidej 45 min."* U trénovací aplikace jich může být víc a oznámení vždy ukáže nejbližší nesplněné.
4. **Omezené aplikace používáš v rámci zbývajícího času.** Po vyčerpání tě aplikace vrátí na plochu. Víc času získáš tím, že se věnuješ trénovacím aplikacím.
5. **Nastavení se zamkne**, jakmile je limit vyčerpaný, takže blokování nejde jen tak vypnout. Odemkne se, až když zase získáš čas.

```
zbývá = základní rozpočet + odměny splněných pravidel − čas v omezených aplikacích
```

Trénovací aplikace (ty z pravidel) se do rozpočtu nikdy nepočítají a telefon, SMS, plocha, systémové nastavení a klávesnice se neblokují nikdy.

## Funkce

- Čas v každé aplikaci za dnešek (z událostí využití v Androidu) a ikony aplikací
- Automatické skupiny podle kategorie a vlastní skupiny se společným přepínačem
- Pravidla po stupních u každé aplikace ("≥ 15 min → +45 min", "≥ 60 min → +20 min")
- Blokování přes `AccessibilityService` s časovačem, který otevřenou aplikaci ukončí přesně ve chvíli, kdy rozpočet dojde
- Blokovaná aplikace otevřená spolu s trénovací (rozdělená obrazovka, plovoucí okno): trénink se nepočítá, zobrazí se upozornění a po 5 minutách se obě aplikace zavřou
- Stálé oznámení: zbývající minuty, nejbližší pravidlo u každé trénovací aplikace, ťuknutím otevřeš trénovací aplikaci
- Úvodní nastavení: dokud neprojdeš aplikace a pravidla a nedáš **Uložit a spustit**, nic se neblokuje
- Zámek nastavení po vyčerpání limitu
- Volitelně: blokování systémového Nastavení, Obchodu Play, Galaxy Store a odinstalace po vyčerpání limitu (přepínač na stránce pravidel)
- Angličtina a čeština podle jazyka telefonu

## Technologie

| Oblast | Řešení |
| --- | --- |
| Framework | .NET MAUI (`net10.0-android`), C# |
| Data o využití | `UsageStatsManager.QueryEvents` (`ActivityResumed` / `ActivityPaused`, čas dostává jen právě používaná aplikace) |
| Blokování | `AccessibilityService` (`TYPE_WINDOW_STATE_CHANGED`) |
| Úložiště | MAUI `Preferences` (JSON pro pravidla, skupiny a volby u aplikací) |
| Oznámení | Standardní `Notification.Builder`, bez dalších NuGet balíčků |
| Lokalizace | Soubory `.resx` (`AppResources.resx` = angličtina, `AppResources.cs.resx` = čeština) a XAML rozšíření `{loc:Translate Klíč}` |

## Struktura projektu

```
FocusApp/
├── Models/               AppUsage, AppGroup, Rule (+ RuleGroup)
├── Services/             Logika a úložiště nezávislé na platformě
│   ├── RuleEngine.cs       zbývající čas a pokrok u pravidel
│   ├── RuleStore.cs        pravidla a základní rozpočet
│   ├── AppPolicy.cs        volby omezení u aplikací a výchozí podle kategorie
│   ├── GroupStore.cs       vlastní skupiny
│   ├── SetupState.cs       příznak dokončeného úvodního nastavení
│   ├── UsageCalculator.cs  dnešní čas aplikací z událostí resume/pause
│   ├── AppCategories.cs    kategorie Androidu → skupina, výchozí omezení
│   └── AppStorage.cs       jediný přístup k MAUI Preferences (JSON pomocníci)
├── Interface/            IUsageService, INotificationService (abstrakce platformy)
├── Platforms/Android/    Implementace pro Android
│   ├── UsageService.cs     události využití, seznam aplikací, ikony, kategorie
│   ├── BlockerService.cs   accessibility služba, která blokuje aplikace
│   ├── StatusNotifier.cs   stálé oznámení
│   └── Resources/          konfigurace přístupnosti, texty (en / cs), ikona
├── Localization/         Strings.cs, TranslateExtension.cs
├── Resources/Strings/    AppResources.resx, AppResources.cs.resx
├── MainPage.xaml(.cs)    dnešní využití, skupiny, nastavení
└── RulesPage.xaml(.cs)   základní rozpočet a pravidla
```

Kód specifický pro Android je za rozhraními a výpočet pravidel (`RuleEngine`) pracuje s obyčejnými daty (využití po balíčcích v milisekundách), takže jádro logiky zůstává oddělené od platformy.

## Oprávnění

| Oprávnění / služba | K čemu |
| --- | --- |
| Přístup k využití (`PACKAGE_USAGE_STATS`) | Měření času v jednotlivých aplikacích |
| Služba přístupnosti | Zjištění, která aplikace se otevřela, a návrat na plochu. Nečte obsah obrazovky. |
| Oznámení (`POST_NOTIFICATIONS`) | Stálé oznámení se stavem |
| `<queries>` pro launcher | Seznam nainstalovaných aplikací |

Všechna data zůstávají v zařízení.

## Sestavení a spuštění

Požadavky: Visual Studio s úlohou .NET MAUI a .NET SDK odpovídající `net10.0-android` a Android zařízení (emulátor má málo dat o využití).

1. Otevři `FocusApp.slnx` a vyber cíl Android.
2. Spusť na zařízení.
3. V aplikaci povol přístup k využití a v Přístupnosti zapni službu **Focus blokátor**.
4. Vyber omezené aplikace, přidej pravidla a dej **Uložit a spustit**.

## Testy

Unit testy (xUnit) jsou ve složce `FocusApp.Tests/` a pokrývají veškerý kód nezávislý na platformě: výpočet rozpočtu, ukládání a pořadí pravidel, volby u aplikací, skupiny, úvodní nastavení, zpracování událostí využití, kategorie, modely a lokalizaci (včetně kontroly, že čeština má stejné klíče a zástupné symboly jako angličtina).

Aplikační projekt cílí i na čistý `net10.0` (bez kódu platformy), takže na něj testy odkazují přímo bez samostatné knihovny. Úložiště se v testech nahrazuje úložištěm v paměti.

```
dotnet test FocusApp.Tests
```

Nebo přes Test Explorer ve Visual Studiu.

## Známá omezení

- Android vždy dovolí uživateli vypnout službu přístupnosti nebo odinstalovat aplikaci a aplikace tomu nesmí bránit. Zámek nastavení platí jen uvnitř aplikace. S volitelným zámkem Nastavení jsou běžné cesty po vyčerpání limitu zablokované, restart do nouzového režimu službu ale vypne i tak.
- Dokud ti zbývá čas, jde nastavení uvolnit (např. zvýšit rozpočet). Odložení takových změn je v plánu.
- Kategorie aplikací určují jejich autoři. Hodně aplikací (včetně bank) ji nemá a spadne do "Ostatní". Stačí je jednou zařadit do skupiny ťuknutím.
- Některé telefony nechají plovoucí okno otevřené i po návratu na plochu. Kontrola se pak opakuje každých 10 s, dokud konflikt trvá.
- Agresivní správa baterie (Samsung, Xiaomi, …) může zastavit služby na pozadí. Vypni pro aplikaci optimalizaci baterie.

## Plány

- Uvolňující změny nastavení se projeví až o půlnoci
- Kontrola aktualizace a výzva k hodnocení přes Google Play
- Blokování vybraných domén přes DNS/VPN místo celých aplikací
- Lokální API, aby jiné aplikace mohly přidávat body
