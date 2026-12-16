# Adopt the Ads package

Use when composing `com.hung.services.ads` into a host game. API overview: [package README](../../README.md). This playbook defines reusable integration steps; the host owns its placements, reward policy and proof artifacts.

## Choose one composition owner

Keep neutral orchestration in `Hung.Ads`. Select the vendor integration and installed SDK deliberately; optional adapter assemblies are not proof that a provider is configured. The neutral and IronSource integration both have an `AdsManager` type, so identify the assembly and namespace when wiring one. Do not publish two competing owners of the host ads service.

For routed providers, follow the README's routed-mode configuration and inspect the current routing setup. Decide whether it replaces or coexists with an existing mediation owner before enabling it. Installing a newer package does not make routing adopted.

## Wire the host boundary

1. Supply provider components and platform configuration; verify serialized references in the Editor.
2. Publish the composed `IAdsService` through the host service boundary before callers use it.
3. Use `AdsShowRequest` and terminal `AdsShowResult` where the caller supports them. Legacy callback callers must still obey request terminality.
4. Keep unavailable-inventory fallback in host glue. Denying, granting a free reward, or invoking only a close continuation changes game economy and must be chosen per placement.
5. Give durable reward grants their own idempotency identity. Ad callback deduplication does not make an arbitrary economy callback durable.

```mermaid
flowchart LR
    Host[Host rewarded call] --> Glue[Host reward policy]
    Glue --> Service[Composed ads service]
    Service --> Request[Request controller]
    Request --> Provider[Selected provider]
    Provider --> Terminal[One terminal outcome]
    Terminal --> Grant[Host idempotent grant]
```

## Pause and revenue ownership

Provider-backed rewarded/interstitial paths use the Ads pause lease through the pause service. Terminal handling releases that lease, leaving unrelated pause reasons intact. Do not reset global time scale from an ad close callback. Verify unavailable and misconfigured paths do not leak leases.

Compose analytics and its revenue sink before provider impression callbacks can run. Pass neutral revenue fields to that sink; vendor analytics dependencies stay in integration adapters. Identify the actual SDK owner rather than relying on a similarly named manager.

## Verify adoption

- Inspect provider wiring and the single service owner.
- Exercise availability, reward, close, failure and duplicate/late callbacks.
- Exercise background/resume and concurrent non-ad pause reasons.
- Confirm the load queue advances and missing providers fail rather than crash.
- Capture current test-device or sandbox artifacts for mediation and revenue callbacks. Editor fallback behavior does not establish device SDK behavior or production fill.

Record package version, build, platform, provider configuration, placement, request identity and evidence path. Distinguish source wiring, unit tests, Editor proof and device proof.

## Lessons from the BlockPaint adoption (2026-12-16)

- **Check the LevelPlay SDK version first.** The IronSource integration needs the API with `LevelPlayRewardedAd` (`grep -rl "class LevelPlayRewardedAd" Assets/LevelPlay`). An older SDK (namespace `com.unity3d.mediation`) fails the whole compile as soon as `HUNG_ADS_IRONSOURCE` is set. Upgrade the SDK before adding the define.
- **The integration hardcodes PetVsMonster's LevelPlay app key and ad unit ids** (`AdsManager.cs`, `RewardedAds.cs`, `InterstitialAds.cs`, `BannerAds.cs`). A second game must not ship them; making them serialized is open package work (needs ADR-E5).
- **Interstitial caps come from the package `GameConfig`** (global namespace, `Hung.Data`) via `Locator.Data.GetSOData<GameConfig>()`; create the asset and assign `DataManager.gameConfig`, or caps are missing. `adsCappingCount` 0 disables the watch-count cap.
- **`Placement` is a fixed enum**; games without a matching value use `IN_GAME` and carry the real placement name separately for analytics.
- **Explicit registration only:** `Locator.Ads` falls back to `UnsupportedAdsService`; host glue uses `ServiceSlots.TryGet<IAdsService>` and `Reward.IsCanShowFor(placement)` before showing.
- **Host glue contract that worked:** one rewarded request in flight, exactly one callback per request, unavailable reported to the caller (the host chooses deny/grant), `ad_reward_complete` sent by the host grant path, not the glue.
- **Register `IAdsEntitlements` reading live player data** so a mid-session NoAds purchase stops interstitials without restart.
- **AutoTest:** install a fake host ads port before ad-button clicks; real providers never earn in Play-mode tests.
