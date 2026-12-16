# Changelog

## [0.7.13] - 2026-12-16

- Playbook section 8: wiring a designer tracking sheet (host facade plus lifetime and FTU rules, standard rules off, exit tracking, pointer metrics, tests, probe, bridge setup), from the BlockPaint adoption.

## [0.7.12] - 2026-12-16

- Added `AI~/playbooks/adopt.md`: host adoption playbook (install, IL2CPP link.xml guard, routing, consent startup, fact wiring, glue timing, test isolation, verification) built from the PetVsMonster adoption.

## [0.7.11] - 2026-11-30

- Re-pinned com.hung dependencies to their Odin-free versions.

## [0.7.10] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.7.9] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.7.8] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.7.7] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.7.6] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.7.5] - 2026-11-14
### Fixed
- `BuyIAPComplete` no longer sends event names Firebase refuses. `IAP_packname_{item}_Location_{placement}` reached 57 characters (limit 40), so purchase events for long pack names were lost. Names that fit are unchanged for existing dashboards; longer ones are sent as `IAP_packname_fallback` with `item` and `placement` parameters (BUG-261114-4727, owner picked keep-and-fallback).
### Migration
- Dashboards: add `IAP_packname_fallback` (params `item`, `placement`) to see purchases whose legacy name was over 40 characters.

## [0.7.4] - 2026-11-13
### Changed
- Release snapshot release-2026.11.13.1: dependency declarations updated (com.hung.base 0.31.1 Target3DDetection fix) and previously unreleased committed changes published. No API or behaviour change in this package from this entry.

## [0.7.3] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.7.2] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.7.1] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.7.0] - 2026-10-31

- Automatic startup now runs as `AutomaticPluginHost` feature `services.analytics` (optional, no dependencies). It is declared at `AfterAssembliesLoaded` only when the Editor suppression key, `AutomaticStartupProfile.legacyAnalytics` and `PluginStartupPolicy` all allow it. The host shuts it down on quit or the next play reset (deferred hold discarded, tracking runner destroyed, own slots released; vendor SDKs are not stopped). The `BeforeSceneLoad` `AnalyticsBootstrap.Boot` hook is removed. Explicit `Install` and `InstallDeferred` are unchanged.
- Migrate affected service ownership to read-only Locator/ServiceSlots registration and exact-instance cleanup. Base adds explicit Ads/IAP Unsupported defaults and removes product gameplay contracts; see Base migration notes. Unreleased source; consumers are not automatically upgraded.

## [0.6.0] - Unreleased

- Respect product-owned automatic startup selection before backend, Locator, tracking or store activity.

## [Unreleased]
### Fixed
- Editor harnesses can suppress automatic analytics/tracking startup through the scoped SessionState key exposed by AnalyticsBootstrap.EditorSuppressionKey. The guard runs before settings, backends, tracking or persistence access. Ordinary Editor launches and all player builds retain automatic startup; explicit Install APIs are unchanged. AutomaticBootCount and SuppressedAutomaticBootCount expose the observed startup path for harness assertions.

## [0.5.4] - 2026-10-16
### Added
- Opt-in deferred startup: `AnalyticsSettings.deferInitialization` installs a holding proxy before the first scene; no SDK starts until the game calls `AnalyticsBootstrap.StartDeferred(launchUserId)` (or `DiscardDeferred()` when consent is refused). Held calls keep their call-time values, replay in order, and are capped at 512. Default off: automatic startup is unchanged.
- `AnalyticsBootstrap.LaunchUserId`: AppsFlyer sets it as customer user id before `startSDK`, AppMetrica as `UserProfileID`, Firebase as user id.
- `AppsFlyerConversionListener`: logs an allow-listed conversion summary (af_status, media_source, campaign, is_first_launch) in debug or development builds.
### Changed
- AppMetrica activation also sets `LocationTracking = false`, `SessionTimeout = 300`, `CrashReporting = true`.

## [0.5.3] - 2026-10-16

### Fixed

- Save tracking state at StageStart so an open attempt and lifetime counter survive a foreground crash before Blur. Ticks remain in memory; recovery uses the last saved time/progress snapshot.

## [0.5.2] - 2026-10-16
### Fixed
- Hung/Analytics/Settings shows the four category flags (Ads, Product, Design, Revenue). Unity's flags popup also listed the composite `All` and wrote `-1` for "Everything"; stored values are now cleaned to defined bits when the window loads (`AnalyticsSettings.NormalizeCategories`).
### Added
- The AppMetrica row says when MAX/IronSource ad revenue already reaches AppMetrica through its auto ad-revenue adapters.

## [0.5.1] - 2026-10-01
### Added
- Optional `ITrackingNamingProfile` for game-owned wire event names, B-mode templates, and parameter keys. Set it through `AnalyticsTracking`, `TrackingPipeline`, or `EventEmitter`; canonical facts and persisted state are unchanged.
### Changed
- Apply naming profiles before queued fact replay and before B-mode rendering/length checks. Preserve typed residual parameters; invalid wire names and key collisions fall back to canonical output.

## [0.5.0] - 2026-09-30
### Added
- Tracking message space (`Runtime/Tracking/`): the game sends facts through `AnalyticsTracking.Facts`, and rules built from persisted operators (`Counter`, `Since`, `Accum`, `Pending`, `OncePer`, `BucketSet`) emit Design events through `EventEmitter`. The emitter handles the `ftu_` prefix, output mode A/B per event, the 40-char fallback and the B-name budget.
- Opt-in standard rule pack (`StandardRules`): open_app, login_day, ftu_timeplay, stage_start/fail/quit/complete, checkpoint, consecutive_fail/_wave/_heat, consecutive_win, gacha, gacha_feeling, feature events, tutorial. Games add their own rules with `AnalyticsTracking.Register`.
- `TrackingSettings` (`Resources/HungTrackingSettings`, optional) holds every threshold, bucket, mode and the feature-event list.
- Tracking state is saved through `Database` under key `analytics-tracking` (ADR-E5-0007). It is loaded on the first frame and falls back to memory when com.hung.data is absent.
### Changed
- `AdsRewardComplete` and `BuyIAPComplete` also raise a tracking Monetize fact. Their existing event names are unchanged.

## [0.4.0] - 2026-09-29
### Changed (breaking)
- `AnalyticsManager`/`FirebaseManager` replaced by `AnalyticsService` (proxy) + `AnalyticsBootstrap` (BeforeSceneLoad, no prefab). `Locator.Analytics`/`Locator.RevenueSink` are always set, even with zero backends.
- SDK adapters split into define-gated assemblies: `Hung.Analytics.Integration.{Firebase,AppsFlyer,AppMetrica,GameAnalytics}` (`HUNG_ANALYTICS_*`). Core references only `Hung.Base`.
- Per-event `AnalyticsCategory` routing; per-backend subscriptions in `Resources/HungAnalyticsSettings.asset` (`Hung/Analytics/Settings`).
- Remote Config is now `FirebaseRemoteConfigCache.TryGet*` (non-blocking); blocking `GetConfigValueRemoteAsync` removed.
- `LevelTrackEvent` no longer writes `GameData`; FAIL logs `level_{n}_fail` and no longer marks the level passed.
- Removed `ftu_loading_start` (it read `GameData` from inside Firebase init). Games that want it call `Locator.Analytics.LogEvent("ftu_loading_start", AnalyticsCategory.Design)` from their loading flow.
### Added
- AppMetrica backend; currency events now actually log. GameAnalytics backend (needs `GameAnalyticsSDK.asmdef` in the SDK folder, see README).
### Fixed
- Backend exceptions no longer reach callers; Firebase callbacks run on the main thread; Messaging unsubscribes on quit; first-ads-session no longer leaks a pooled timer; ad revenue mediation network no longer hardcoded to IronSource.
### Migration
- Remove missing-script components from `AdsManager.prefab`; remove any `AppsFlyerObject` from scenes; set keys in the settings window; `GoogleFireBaseTrackEvent(x)` -> `LogEvent(x, AnalyticsCategory.Ads)`; `LevelTrackEvent(state, level)` -> `LevelTrackEvent(state, level, stars, firstPass, isFtu)` with `GameData.level.MarkPassed`.

## [0.3.7] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.data 0.12.5 -> 0.12.6.

## [0.3.6] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.3.4] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.3.3] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 and Data 0.10.2 for the F4-IE editor prerequisite.

## [0.3.2] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.data 0.10.0 -> 0.10.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.3.1] - 2026-07-21
- Dependency-only patch aligning package declarations with the ItemId migration release; no analytics API or runtime behavior changed.

## [0.3.0] - 2026-07-11
- BREAKING: `Analytics` namespace renamed to `Hung.Analytics` (B1 Pass 5 namespace pass) - code now matches the asmdef's `rootNamespace`, which was already `Hung.Analytics` (pre-existing mismatch).

## [0.2.0] - 2026-07-11
- `AnalyticsManager` implements `IRevenueEventSink` (com.hung.base) and assigns `Locator.RevenueSink = this` in `Awake`, alongside `Locator.Analytics`. `OnRevenue` remaps neutral `extra` keys to AppsFlyer's `AdRevenueScheme` constants before calling `AppsFlyer.logAdRevenue` - this is now the only call site (moved from com.hung.services.ads's `AdsManager`).
- Added `Doubles/RecordingAnalyticsService : IAnalyticsService, IRevenueEventSink` (records calls for test assertions).

## [0.1.0] - 2026-07-07
- Extracted from Assets/_Game (contracts moved to com.hung.base).
