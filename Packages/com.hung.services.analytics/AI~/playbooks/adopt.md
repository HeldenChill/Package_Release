# Adopt the Analytics package

Use when adding `com.hung.services.analytics` to a host game, turning a backend on, or wiring game events. API overview: [package README](../../README.md). Lessons come from the PetVsMonster (PVM) adoption, September to December 2026; bug ids are PVM ledger ids.

## What the host owns

The package owns the proxy (`Locator.Analytics`, `Locator.RevenueSink`), backend adapters, category routing, the tracking pipeline and the standard rules. The host owns SDK folders and platform config files, keys, the settings asset, the stripping guard, consent timing, fact call sites, game-specific rules and dashboard acceptance.

```mermaid
flowchart LR
    Calls[Host call sites] --> Facts[AnalyticsTracking.Facts]
    Calls --> Loc[Locator.Analytics]
    Glue[Host glue: rules, naming, EventBus] --> Facts
    Facts --> Pipe[TrackingPipeline]
    Pipe --> Rules[Standard and host rules]
    Rules --> Loc
    Loc --> Svc[AnalyticsService]
    Svc --> Route{category match}
    Route --> FB[Firebase]
    Route --> AF[AppsFlyer]
    Route --> AM[AppMetrica]
```

## 1. Install and configure

1. Add the package at the same release tag as the other `com.hung.*` entries; it needs the `com.hung.base` version that tag pins.
2. Import only the SDKs you will ship into `Assets/`. Add platform files: `google-services.json` for Android Firebase, `GoogleService-Info.plist` for iOS Firebase.
3. Open `Hung/Analytics/Settings`. It creates `Assets/Resources/HungAnalyticsSettings.asset`. Tick rows, choose categories, enter keys: AppsFlyer dev key plus iOS app id, AppMetrica API key. Firebase needs no key here.
4. Paste keys trimmed. A leading space made every GameAnalytics design event fail with "SDK is not initialized" (BUG-0650). Never put keys in code comments or tracked leftover assets; a deleted SDK left its key in a tracked `Resources/` asset (BUG-261020-277e).
5. Press **Apply scripting defines**. A ticked row without its `HUNG_ANALYTICS_<ID>` define silently has no backend. Check the define on every build target you ship.
6. Run EDM4U Force Resolve (needs network) for native dependencies.
7. Remove legacy analytics owners from scenes: old `AnalyticsManager` or `FirebaseManager` objects and any `AppsFlyerObject`. The AppsFlyer sample object calls `initSDK` too, so AppsFlyer starts twice. PVM emptied `AppsFlyerObjectScript.cs` instead of deleting it, because a native purchase connector still needed the class linkage (BUG-261016-2b8d).

## 2. Stop IL2CPP from stripping the backends (required)

Each `Hung.Analytics.Integration.*` assembly registers itself from `[RuntimeInitializeOnLoadMethod]` and nothing references it. IL2CPP managed stripping removes the whole assembly. The player then boots with zero backends and drops every custom event without an error. Firebase still shows its `origin=auto` events, which hides the fault (BUG-0648, critical).

Add `Assets/link.xml`, or extend the host's existing one:

```xml
<linker>
  <assembly fullname="Hung.Analytics.Integration.Firebase" ignoreIfMissing="1" preserve="all" />
  <assembly fullname="Hung.Analytics.Integration.AppsFlyer" ignoreIfMissing="1" preserve="all" />
  <assembly fullname="Hung.Analytics.Integration.AppMetrica" ignoreIfMissing="1" preserve="all" />
  <assembly fullname="Hung.Analytics.Integration.GameAnalytics" ignoreIfMissing="1" preserve="all" />
</linker>
```

Verify after a build: `Library/Bee/artifacts/<Platform>/ManagedStripped/` contains each enabled backend DLL. The ads package has the same pattern for its provider assemblies; preserve those in the same file.

## 3. Choose routing per backend

| Category | Methods | Usual subscribers |
|---|---|---|
| `Ads` 1 | ad funnel, first ads session | Firebase |
| `Product` 2 | IAP, level pass, host product events | Firebase, AppMetrica, AppsFlyer |
| `Design` 4 | tutorial, currency, level start, fail and stars, every tracking rule event | Firebase |
| `Revenue` 8 | ad impression revenue | Firebase, AppsFlyer |

- Categories are a product decision: they decide what each dashboard sees. PVM routes its `level_start` and `level_finish` as `Product` so AppMetrica gets them, and keeps AppsFlyer on `Ads` plus `Revenue`.
- Tracking rule events are all `Design`. A backend without `Design` never sees them. When a tester cannot find tracking events in a dashboard, check that backend's categories first (BUG-0651).
- AppMetrica auto-tracks MAX and IronSource ad revenue through its own defines. Do not route `Revenue` to it as well, or revenue is counted twice.
- Old assets could hold `-1` (all bits). The settings window now normalizes the mask on load (BUG-261016-ecb6); check the saved value after upgrading.
- Revenue only arrives if the ads integration calls `Locator.RevenueSink.OnRevenue`. Check that your mediation provider does. MAX did not until ads was fixed (BUG-0676).

## 4. Decide startup timing (consent)

Default: automatic startup before the first scene, no prefab. With a consent flow, set `deferInitialization` true in the settings asset and start analytics only after consent resolves:

```csharp
// after consent and identity are known
if (!Hung.Analytics.AnalyticsBootstrap.StartDeferred(launchUserId))
    Debug.LogWarning("Analytics was not deferred; it started before consent.");
// consent denied or flow failed
Hung.Analytics.AnalyticsBootstrap.DiscardDeferred();
```

Calls made before `StartDeferred` are held, up to 512, and replayed. PVM runs one startup sequence per launch: consent UI, then identity request (5 s cap), then ads authorize, then `StartDeferred(userId)`. The user id reaches AppsFlyer before `startSDK`, the AppMetrica profile and the Firebase user id (BUG-261016-65a1, BUG-261016-db7d). Read consent only when the flow succeeded; an exception path must discard analytics, not start it (BUG-261016-766c).

## 5. Wire game events

Prefer tracking facts at the game's few chokepoints. Rules turn facts into events, so call sites never build event names.

| Fact | Where PVM sends it |
|---|---|
| `Progress(currentStage)` then `StageStart(stage, replay)` | level construction, before gameplay starts |
| `WaveReached(wave)` | wave-started EventBus handler in glue |
| `StageEnd(Win)` and `StageEnd(Fail)` | finish win, finish lose |
| `StageEnd(Abandon)` | quit to home mid-run, only when the run has not already ended (BUG-0647) |
| `Progress(completedCount + 1)` | stage completion service, after the save commits |
| `Feature(id, args)` | glue or chokepoints; `id` must be listed in `TrackingSettings.featureEvents` or it is dropped |
| `Tutorial(flowId, phase)` | an `ITutorialAnalytics` adapter on the tutorial runner |

Rules:

- Every `StageStart` needs exactly one `StageEnd`. A missing abandon path leaves an attempt open; the next cold start reports it as `checkpoint` or `game_closed`.
- Send `StageEnd` before the scene unloads. Do not send it from `OnDestroy`.
- Use `Locator.Analytics` directly only for one-off events (`LogEvent(name, category, params)`) and the named contract methods. For `LevelTrackEvent` on a win, call `GameData.level.MarkPassed(level)` first and pass its result as `firstPass`.
- Game logic that must not double-count (paid gacha, IAP) sends its fact only after the mutation succeeds (BUG-0661).

## 6. Host glue and rules

PVM keeps all of this in one static glue class, `PvmTrackingGlue`:

```mermaid
sequenceDiagram
    participant SR as SubsystemRegistration
    participant BSL as BeforeSceneLoad
    participant ASL as AfterSceneLoad
    participant Glue as Host glue
    SR->>SR: EventBus and analytics statics reset
    BSL->>BSL: AnalyticsBootstrap installs a new pipeline
    ASL->>Glue: Install
    Glue->>Glue: SetNamingProfile, Register rules, Subscribe EventBus
```

- **Register rules at `AfterSceneLoad`, never `BeforeSceneLoad`.** With domain reload off, the previous play's pipeline is still static at `BeforeSceneLoad`. Rules registered then land on the stale pipeline, which bootstrap replaces a moment later.
- Unsubscribe old bindings before subscribing again. Keep the binding fields static.
- In glue, use `FindObjectOfType` rather than a singleton `.Ins` accessor. `Ins` can create a GameObject during boot or teardown.
- Host rules implement `IRule`: `Declare` names and budgets the events, `OnFact` emits them. Use the persisted operators (`Counter`, `Pending`, `OncePer`, `Accum`, `Since`) for state that must survive a restart. Keep frame time in memory.
- Rules that send to a backend other than `Design` take a `Func<IAnalyticsService>` and call `LogEvent` with their own category, like PVM's `PvmLevelEventsRule`.
- The package sends `Blur` and `Focus` facts but no standard rule emits them. Add a rule if the dashboard needs app focus events.
- Optional wire naming: `AnalyticsTracking.SetNamingProfile(profile)` maps event names and parameter keys, for example short names under Firebase's 40-character limit. Validate the map, and on invalid data fall back to defaults with an error log. Keep the map in a host asset.
- Tracking state is saved under `Database` key `analytics-tracking`, as a plain file in `ComHung/Saves/{primary,backup}`. It is not in PlayerPrefs. To reset first-time-user state, stop Play and move both files. The pipeline saves after `StageStart` too, so a crash mid-stage keeps the open attempt (BUG-261016-f043).

## 7. Keep tests and sandboxes off the network

- **EditMode tests:** build a real pipeline over `InMemoryTrackingStateStore`, a fixed `ITrackingClock` and an `AnalyticsService` with a `RecordingAnalyticsBackend` on `AnalyticsCategory.All`. On dispose, reset the naming profile to null and install a disabled pipeline, so no test leaks static state. PVM's helper is `PvmTrackingScope`.
- **Sandboxed or isolated Play Mode:** call `AnalyticsBackends.Clear()` at `BeforeSplashScreen`, after integration assemblies register and before bootstrap. The proxy then installs as no-op. A failed sandbox start must suppress backends too (BUG-261005-e7ad).
- **PlayMode fixtures that boot automatic plugins:** set `AnalyticsBootstrap.EditorSuppressionKey` in `SessionState` before entering Play. Capture and restore the previous value. Arm it before automatic startup; `OneTimeSetUp` can be too late.
- **Runtime proof in the Editor:** register a `RecordingAnalyticsBackend` at `BeforeSplashScreen` behind a `SessionState` flag, play to the event, assert the recorded name and parameters, and write the records to `AutoTestReports/*.json`. PVM's probe is `PvmAnalyticsRuntimeProbe`.
- The Editor without Firebase config files logs `TypeInitializationException` for queued Firebase events. The game keeps running. Do not take that as a device bug.

## 8. Wiring a tracking sheet (BlockPaint, December 2026)

Use when a designer hands over event sheets (an FTU sheet and a lifetime sheet). BlockPaint's code is in `Assets/Scripts/Gameplay/Tracking/`.

```mermaid
flowchart LR
    Game[Game call sites] --> Facade[Host facade]
    Facade --> Facts[Feature, StageStart, StageEnd facts]
    Facts --> Life[Lifetime rule]
    Facts --> Ftu[FTU rule gated by IsFtu]
    Life --> Emit[Emit ftu false]
    Ftu --> Emit2[Emit ftu true adds prefix]
```

- **One host facade, two host rules.** Game code calls only the facade (`LevelStart`, `LevelEnd`, `BoosterUse`, ...). The facade sends `Feature` facts with host ids (`bp.level_end`) plus `StageStart`/`StageEnd`. A lifetime rule emits with `ftu: false`. An FTU rule returns early unless `ctx.IsFtu`, then emits with `ftu: true`, so the emitter adds `ftu_` and the rule passes names without it.
- **Sheet-only output:** create `Resources/HungTrackingSettings` with `useStandardRules: 0`. Otherwise the standard pack also sends `stage_start`, `open_app`, `login_day` and the rest. A minimal YAML with `enabled: 1` and `useStandardRules: 0` is enough; missing fields keep code defaults.
- **`featureEvents` gates only the standard `FeatureRule`.** Every `Feature` fact still reaches every registered rule, so host rules can use any id with an empty list.
- **FTU semantics:** `IsFtu` is true only for the first cold start of a tracking save. A relaunch never re-enters FTU, which matches "FTU events stop after the user kills the app". In-memory state is enough for FTU-only counters.
- **The facade owns the open-level flag.** `LevelEnd` with no open level is a no-op; `LevelStart` while open closes the old level as quit. This removes double ends (win screen then menu) and leaked counters (restart without an end).
- **Track exits in one place.** Route every way out of a level (quit popup, revive decline, popup dismissal, retry) through one host method, and classify there (timed out without revive = fail timeout, else quit). Per-popup hooks miss dismissal paths.
- **Count events at the source that already guards the action:** booster use where the count is decremented, revive accept after the coin check, purchases inside the buy method.
- **Pointer metrics:** count per gesture. A stroke that paints one cell or fewer is a touch; that is how a player probes cells one at a time. Time first input at first contact, not at release.
- **Session context:** lives and current level exist only after save data loads, so send a `Session` fact from the boot-ready point and emit `session_start` from it. Keep `session_no` in a `Counter` incremented on `ColdStart`.
- **Category check:** every rule event is `Design`. A backend set to Product plus Revenue receives none of them; tell the owner before declaring the sheet wired.

### Tests and proof

- Test helper: install a pipeline with `TrackingBootstrap.Install(service, settings, InMemoryTrackingStateStore, fixed clock)`, add rules with `pipeline.Add`, call `Start()`, then clear the recorder (bootstrap sends `ColdStart`). Booting twice over the same store gives a second session, which tests "no FTU after relaunch". Add `InternalsVisibleTo` for the host test assembly to reach facade test seams (`ResetForTests`, a replaceable clock).
- Static facade state must reset at `SubsystemRegistration` (domain reload off).
- Runtime probe: an Editor-only component in the host assembly registers a `RecordingAnalyticsBackend` at `BeforeSplashScreen` behind a `SessionState` flag set by a bridge-callable static `Arm()`, and writes events to `AutoTestReports/*.json` on destroy. Run one AutoTest case per check.
- Test actions that call gameplay methods directly (scripted strokes, auto-solve) bypass the pointer; pointer counters stay 0 there. Use cases that drive the simulated pointer.
- To re-test FTU, delete `<persistentDataPath>/ComHung/Saves/{primary,backup}/analytics-tracking.save`. Probe runs create these files; remove them afterwards if none existed before.

### Setup through an agent bridge

- `AnalyticsSettingsWindow.LoadOrCreate()` takes no arguments and creates the settings asset. `ApplyDefines(settings)` takes an argument, so a no-argument bridge cannot call it; the owner presses the button.
- Package tests run in the host only when the package is listed in `testables` in `Packages/manifest.json`.
- After a manifest edit, call `UnityEditor.PackageManager.Client.Resolve` (the Editor does not resolve while unfocused).

## Verify adoption

1. Package EditMode `Hung.Analytics.Tests` green in the host (add the package to `testables`).
2. Host rule and glue tests green.
3. Editor Play with `debugLog` on: one `[Analytics] <id> active, categories: ...` line per enabled backend. `init failed` means the key is empty or the config is wrong.
4. Player build: `ManagedStripped` holds every enabled backend DLL (section 2).
5. Device: logcat or Xcode console shows `[Analytics] <id> active`. Firebase DebugView shows `origin=app` events. AppsFlyer and AppMetrica test consoles show the routed events.
6. Record package version, enabled backends with their categories, defines, build, platform and evidence path. Keep source wiring, tests, Editor proof and device proof as separate claims; only device and dashboard evidence prove delivery.
