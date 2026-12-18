# Changelog

## [0.5.14] - 2026-12-18

### Changed
- Re-pinned `com.hung.ui` to 0.11.0.

## [0.5.13] - 2026-12-07

### Changed
- Re-pinned `com.hung.ui` to 0.10.10.

## [0.5.12] - 2026-11-30

- Re-pinned com.hung dependencies to their Odin-free versions.

## [0.5.11] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.5.10] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.5.9] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.5.8] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.5.7] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.5.6] - 2026-11-23
### Fixed
- Popup prefabs no longer reference project art (Layer Lab sprites and fonts, template UI) or project data SOs; nested items use com.hung.ui prefabs. Games skin the popups with prefab variants and assign the data SO.

## [0.5.5] - 2026-11-14
### Fixed
- A failed daily gift save inside `Finalize` returns `RewardFeatureCommitResult(false)` and restores the slot status instead of throwing out of the claim (BUG-261114-c587).

## [0.5.4] - 2026-11-13
### Changed
- Release snapshot release-2026.11.13.1: dependency declarations updated (com.hung.base 0.31.1 Target3DDetection fix) and previously unreleased committed changes published. No API or behaviour change in this package from this entry.

## [0.5.3] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.5.2] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.5.1] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.5.0] - 2026-10-31

- Migrate affected service ownership to read-only Locator/ServiceSlots registration and exact-instance cleanup. Base adds explicit Ads/IAP Unsupported defaults and removes product gameplay contracts; see Base migration notes. Unreleased source; consumers are not automatically upgraded.

## [0.4.9] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.4.8] - 2026-09-28

- Dependency alignment: com.hung.ui 0.7.1 -> 0.7.2.

## [0.4.7] - 2026-09-28
- Dependency alignment: com.hung.ui 0.7.0 -> 0.7.1.

## [0.4.6] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.data 0.12.5 -> 0.12.6; com.hung.ui 0.6.0 -> 0.7.0.

## [0.4.5] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.4.3] - 2026-08-31
- Dependency alignment: com.hung.data 0.12.2 -> 0.12.3, com.hung.ui 0.5.4 -> 0.5.5. No runtime or API change.

## [0.4.1] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.4.0] - 2026-08-14
### Breaking
- DailyGiftManager and DailyGiftPopup now serialize a `ScriptableObject` which must implement `Hung.Data.LiveOps.IDailyGiftConfig`.
- DailyGift no longer references global `DailyGiftDataSO`, `DailyGiftItem`, or `GameData.ItemData` configuration models.

## [0.3.2] - 2026-08-11
- Dependency-only patch: align Base 0.19.2, Data 0.10.2, and UI 0.5.3 for the F4-IE editor prerequisite.

## [0.3.1] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.data 0.10.0 -> 0.10.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.ui 0.5.1 -> 0.5.2.

## [0.3.0] - 2026-07-27
### Changed
- DailyGift now reconciles eligibility through injectable UTC `IClock` and `RewardDayPolicy` instead of local day polling.
- Added additive full reward-day, cycle, slot, and streak key state adoption on `DailyGiftDbModel`.
- Single-claim and claim-all paths can route through `IRewardClaimCoordinator` for recoverable reward grants; legacy Locator item grant remains only as compatibility fallback when no coordinator is configured.

### Added
- EditMode tests for elapsed-day progression, backward-clock freeze, and coordinator-backed claim finalization.

## [0.2.1] - 2026-07-21
- Migrated reward item references and grant calls to canonical `ItemId`; aligned dependency versions with the ItemId release.

## [0.2.0] - 2026-07-11
- **Migration (B1 Pass 6):** `DailyGift`/`UI.DailyGift`->`Hung.LiveOps.DailyGift`; `UI` files merged into `Hung.UI` alongside com.hung.ui's own rename. Asmdef file renamed `Hung.Subsystem.DailyGift.asmdef`->`Hung.LiveOps.DailyGift.asmdef` (the `"name"` field already said `Hung.LiveOps.DailyGift`, only the filename was stale - deferred from Ph5). `rootNamespace` set (was empty).

## [0.1.0] - 2026-07-07
- Extracted from Package_Repo's `_SubSystem/DailyGift`, reconciled with PetVsMonster's live-hardened version (login-streak feature ported; PvM's disabled reward-claim path and incomplete item-type migration rejected — see `com.hung.base` CHANGELOG for detail).
- `IDailyGiftService`/`Locator.DailyGift`/`DailyGiftDbModel`/`DailyGiftTrack` moved into `com.hung.base/Runtime/Services/Contracts/DailyGift/`; `DailyGiftDataSO` moved into `com.hung.data/Runtime/LiveOps/DailyGift/`. Both `Hung.Base.asmref`/`Hung.Data.asmref` injection sites retired.
- Asmdef renamed `Hung.Subsystem.DailyGift` → `Hung.LiveOps.DailyGift` (GUID preserved); `Hung.UI.Game` reference dropped (EventBus/UIManager only, per vision's LiveOps sideways-comms rule).
- `DailyGiftManager.prefab` brought in from PetVsMonster (Package_Repo had no install prefab of its own).
