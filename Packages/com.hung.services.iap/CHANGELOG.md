# Changelog

## [0.10.1] - 2026-12-16

- Docs: `AI~/playbooks/adopt.md` lessons from the BlockPaint adoption (asmdef name, ledger registration, Play-mode-only composition, permanent-product restores, product fetch before reconcile).

## [0.10.0] - 2026-11-30

- Breaking: `IAPData` serializes through `SerializedDictionary`; products stored in Odin format are not read. Removed Odin Inspector.

## [0.9.9] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.9.8] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.9.7] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.9.6] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.9.5] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.9.4] - 2026-11-23
### Changed
- Dependency declarations re-pinned for release-2026.11.23.2 (package prefab asset-closure fix). No API or behaviour change in this package.

## [0.9.3] - 2026-11-14

### Fixed

- `LegacyIapServiceAdapter.Restore` called `onRestoreFail` after every successful restore. `UnityPurchaseStoreAdapter.RestoreAsync` succeeds with no records (restored orders arrive through the pending-order event), so the integrity service reports `NothingToProcess`, which the facade treated as failure. `NothingToProcess` now invokes `onRestoreComplete` (BUG-261114-f46d).
- A pending order for another product resolved the in-flight purchase: Unity raises `OnPurchasePending` for Google fetched pending orders and approved Ask to Buy orders, and `PurchaseAsync` processed whatever came back, so the legacy callback reported success for the wrong product. `UnityPurchaseStoreAdapter` now answers the request only with an order for the requested store product, and `PurchaseIntegrityService.PurchaseAsync` returns `Pending` with the new `PurchaseIntegrityCodes.StoreOrderMismatch` if a mismatched order still arrives. The other order is still processed through `PurchaseObserved` (BUG-261114-abb6).
- After a store disconnect nothing reconnected, so purchases returned `Unsupported` for the rest of the session. `PurchaseAsync` now reconnects once when the store is `SupportedNotReady`; a failed reconnect reports `PurchaseIntegrityCodes.ReconnectFailed` and the request stays `Unsupported` (BUG-261114-d19d).
- Every new purchase was recorded and granted as `PurchaseSource.Redelivery` and confirmed twice, because the store raised `PurchaseObserved` for the order that also answered the request. The answering order now takes only the request path (BUG-261114-91cd).
- Ledger `validationAttemptCount`, `grantAttemptCount` and `confirmationAttemptCount` were saved but never written. Each stage outcome now counts one attempt. Save shape unchanged (BUG-261114-2d4c).

## [0.9.2] - 2026-11-14

### Fixed

- `PurchaseProcessingLock` cached a finished result when the processing step completed synchronously, which is the normal path (sync ledger, `UnityLocalPurchaseValidator`, grant handlers, store confirm). Every later redelivery, restore or reconcile of that transaction got the first result, so a `RetryableFailure` never retried until app restart. Concurrent calls still join one in-flight task. Found by the flow audit review (BUG-261113-4d70).

## [0.9.1] - 2026-11-13
### Fixed
- `PurchaseIntegrityService` keeps every step on the caller's thread. It awaited the store with `ConfigureAwait(false)` while the store completes with `RunContinuationsAsynchronously`, so ledger saves and `IPurchaseGrantHandler.GrantAsync` ran on a thread-pool thread and raced the game loop on `GameData`.
- A redelivered or restored transaction whose ledger state is `Granted`, `ConfirmationRetryable` or `StoreConfirmationPending` is confirmed only; it is no longer validated and granted again.
- Exceptions while processing a store redelivery are reported as `PurchaseIntegrityCodes.ObservedProcessingFailed` instead of being dropped.
### Migration
- None. Call `PurchaseAsync`, `RestoreAsync` and `ReconcileAsync` from the main thread and do not block on their `Result` there.

## [0.9.0] - 2026-11-11
### Changed
- Types that were in the global or a non-Hung namespace now live in `Hung.IAP`. No type names, GUIDs or save formats changed.
### Migration
- Add `using Hung.IAP;` where your code uses these types: IAPData.

## [0.8.3] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.8.2] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.8.1] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.8.0] - 2026-10-31

- Migrate affected service ownership to read-only Locator/ServiceSlots registration and exact-instance cleanup. Base adds explicit Ads/IAP Unsupported defaults and removes product gameplay contracts; see Base migration notes. Unreleased source; consumers are not automatically upgraded.

## [0.7.8] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.7.7] - 2026-10-15


### Fixed

- A transaction already `Completed` in the ledger is confirmed again when the store delivers it again (reconcile, redelivery, restore). The ledger records `Completed` as soon as `ConfirmAsync` reports success, but the store can still fail the consume or acknowledge afterwards; such an order stayed owned at the store forever (consumable re-buy blocked with `ItemAlreadyOwned`). The repeat confirm never validates or grants again, and a failure is reported to diagnostics without changing the `Completed` result.

## [0.7.6] - 2026-10-15

### Fixed

- Google Play receipts now normalize their transaction id to the `purchaseToken`, which is the id Unity IAP 5 gives the order. It used the `orderID`, so `UnityLocalPurchaseValidator` rejected every real Google purchase with `PURCHASE_RECEIPT_TRANSACTION_MISMATCH` (no grant, order never confirmed). `UnityCrossPlatformReceiptValidationBackend.Normalize` is now public static for testing.

## [0.7.5] - 2026-10-08

### Documentation

- Add `AI~/playbooks/adopt.md` with reusable host adoption steps and evidence boundaries (T4). No runtime behavior or dependency changes.


## [0.7.4] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.data 0.12.5 -> 0.12.6.

## [0.7.3] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.7.1] - 2026-08-31
- Dependency alignment: com.hung.data 0.12.2 -> 0.12.3. No runtime or API change.

## [0.6.0] - 2026-08-17
- Dependency alignment: com.hung.base 0.19.4 -> 0.20.0; com.hung.data 0.11.1 -> 0.12.0; adds com.hung.persistence 0.1.0 (transitive contract dependency for the ledger).

## [0.5.3] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.5.2] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 and Data 0.10.2 for the F4-IE editor prerequisite.

## [0.5.1] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.data 0.10.0 -> 0.10.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.5.0] - 2026-07-24
### Added
- Added logical purchase catalog, explicit legacy `IAP_ITEM -> PurchaseProductId` mapping, durable fail-closed purchase ledger, transaction coordinator, local Unity receipt validator seam, Unity Purchasing v5 store adapter, and legacy callback bridge.
- Added EditMode and PlayMode tests for catalog validation, ledger recovery, validation results, coordinator crash checkpoints, Unity order translation, legacy callback behavior, DesktopPremium omission, and file-backed recovery.

### Changed
- `IAPManager` is now composition/bootstrap compatibility only; package internals no longer mutate `GameData`, `Locator.Items`, or analytics.
- Legacy callback success now waits for durable completed purchase processing.
- Store confirmation now occurs only after validated purchase and durable game grant.

### Notes
- This is a candidate integrity wave. Deterministic Unity tests pass, but Android/iOS sandbox purchases and production player-build evidence are still required before stable promotion.

## [0.4.1] - 2026-07-21
- Migrated purchasing item data and documentation to canonical `ItemId`; aligned dependency versions with the ItemId release.

## [0.4.0] - 2026-07-14
### Added
- `Runtime/Data/DataManager.IAP.cs` - a `partial class DataManager` compiled into `Hung.Data` via this package's existing `Hung.Data.asmref`. It owns the `[SerializeField] IAPData iapData` field and implements `TryGetServiceSOData<T>`, both moved out of `com.hung.data` 0.8.0 so the data package no longer depends on this one's types.
### Why
Wave 2 of the Horror1Game adoption (B4). `com.hung.data` could not compile without IAP installed.

## [0.3.0] - 2026-07-11
- BREAKING: `IAP` namespace renamed to `Hung.IAP` (B1 Pass 5 namespace pass). `rootNamespace` set on `Hung.IAP.asmdef` (was empty).

## [0.2.0] - 2026-07-11
- Added `Doubles/NullIapService : IIAPService` (all purchase/restore calls resolve to the failure callback - never fakes a success).
- README documents the transaction state machine and its double-grant/failed-restore risk analysis (Ph6 step 8).

## [0.1.0] - 2026-07-07
- Extracted from Assets/_Game (contracts moved to com.hung.base).
