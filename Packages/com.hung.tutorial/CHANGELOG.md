# Changelog

## [0.7.3] - 2026-12-18

### Changed
- Re-pinned `com.hung.ui` to 0.11.0.

## [0.7.2] - 2026-12-16

### Fixed
- `Hung.Tutorial.AutoTest` now also requires `UNITY_EDITOR || HUNG_AUTOTEST`, the same gate as `Hung.AutoTest`. Player builds failed with CS0234 (`Hung.AutoTest` missing) because the assembly compiled while its dependency was stripped.

## [0.7.1] - 2026-12-10

### Fixed
- `TutorialActionsCanvas` and `CallOutCanvas` used PetVsMonster's `Popup` sorting layer, which other games do not have, so the canvases were not drawn over the game UI. They now use `Default` and sort by order (10010 and 10000).

## [0.7.0] - 2026-12-10

### Added
- The package ships `TutorialActionsCanvas` and `CallOutCanvas` prefabs under `Runtime/UI/Resources/UI/` (built from PetVsMonster's, same look) with their art under `Runtime/UI/Art/`. Games no longer author or copy these two canvases.
- `Kit.ResourcesTutorialCanvasSource`: default canvas source; resolves canvases through `UILocator.Service`, whose Resources provider finds the package prefabs.
- `TutorialUiBridge.CanvasSource`; the constructor's `canvasSource` is optional and null means `ResourcesTutorialCanvasSource.Instance`.

### Changed
- `TutorialUiBridge(null)` no longer throws `ArgumentNullException`.
- Games must delete their own `Resources/UI/TutorialActionsCanvas` / `CallOutCanvas`: a second copy makes the Resources lookup pick either one. `ShowContentPopup` is still game-authored.

## [0.6.1] - 2026-12-07

### Changed
- Re-pinned `com.hung.ui` to 0.10.10.

## [0.6.0] - 2026-12-07

### Breaking
- Removed the legacy v1 tutorial runtime: `TutorialManager`, `TutorialStateMachine`, `TutorialRegistry`, `TutorialUIController`, `TutorialCoordinateResolver`, `TutorialStepContext`, `Trigger`, `TutorialDataSO`, `TutorialGraphSO`, the legacy graph editor (`Hung.Tutorial.Editor` assembly) and the legacy tests (`Hung.Tutorial.Tests` assembly).
- UI canvases dropped their v1 entry points (`TutorialActionsCanvas.PlayAction`, `CallOutCanvas.Active/Target`, `ShowContentPopup.isClose/IsConfirmButtonClicked/PrepareVideo(VideoClip)`).

### Added
- V2 platform: `Hung.Tutorial.Core` (engine-free graph runtime), `Hung.Tutorial.Unity` (`TutorialRuntimeHost`, campaign assets), `Runtime/Defaults` adapters, `Hung.Tutorial.Editor.V2` (CSV importer, graph window), `Samples~/Basic`.
- `Hung.Tutorial.Kit`: `TutorialFactSource`, `TutorialEventBridge`, `TutorialTargetResolver`, `TutorialCommandBus`, `StageSessionTutorialProgressStore`, `TutorialProgressMetadataAccess`, drag/world-highlight targets, `TutorialPresentationKeys`, `TutorialUiBridge` (canvases acquired through `Hung.UI.IUIAcquisitionService`), `TutorialWorldTargetAnchor` (`ITutorialWorldProjector` seam).
- `Hung.Tutorial.AutoTest` (compiled only when `com.hung.autotest` >= 0.6.0 is present): action registry, fact waiter, observation journal, runtime snapshot, state/cleanup assertions, EventSystem click/drag executors, semantic target guard, isolated progress reset.
- Multi-callout UI: `TutorialCalloutSettings`, `TutorialDragHandPose`, `TutorialSoftLockCallout`, `TutorialMaskRaycastImage`, `CalloutMultiGradient` shader/material.
- `ShowContentPopup.UserClosed` static event (popup id), raised once per user-confirmed close.

## [0.5.0] - 2026-11-30

- Breaking: `TutorialDataSO` serializes through `SerializedDictionary`; tutorials stored in Odin format are not read. Removed Odin Inspector.

## [0.4.8] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.4.7] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.4.6] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.4.5] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.4.4] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.4.3] - 2026-11-23
### Changed
- Dependency declarations re-pinned for release-2026.11.23.2 (package prefab asset-closure fix). No API or behaviour change in this package.

## [0.4.2] - 2026-11-14
### Added
- First test assembly `Hung.Tutorial.Tests` (EditMode): `TutorialStateMachine` stop-then-run, run-new-level timer cancel, branch post-actions once per step, branch length mismatch.
### Fixed
- A `BRANCH` step with fewer `AdvanceSteps` than `Conditions` threw `ArgumentOutOfRangeException` from `Tick` when an extra condition matched. Conditions without an advance entry are now skipped (BUG-261113-aac9).

## [0.4.1] - 2026-11-13
### Fixed
- A tutorial stopped during a step delay no longer freezes when run again. `Run` and `Stop` cancel the pending delay and clear the waiting flag; before, `Tick` returned early forever, and a pending delay could fire into the next run.
- A `BRANCH` step whose conditions do not match yet runs its post-process actions once instead of every frame.
- `TutorialManager` works on a runtime copy of its `TutorialDataSO`, so hand positions and callout scene references written during play no longer land on the project asset.
### Migration
- None. Code that read `TutorialManager`'s data field expecting the asset instance now gets the runtime copy.

## [0.4.0] - 2026-11-11
### Changed
- Types that were in the global or a non-Hung namespace now live in `Hung.Tutorial`. No type names, GUIDs or save formats changed.
### Migration
- Add `using Hung.Tutorial;` where your code uses these types: TutorialGraphSO, Trigger.

## [0.3.15] - 2026-11-03

- Replace Locator.UI with UILocator.Service (the UI contracts moved to com.hung.ui) and re-pin dependencies to com.hung.base 0.30.0 and com.hung.ui 0.10.0.

## [0.3.14] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.3.13] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.3.12] - 2026-10-31

- Dependency alignment: com.hung.base 0.27.0 -> 0.28.0; com.hung.data 0.13.0 -> 0.14.0; com.hung.ui 0.8.1 -> 0.9.0

## [0.3.11] - Unreleased

- Migrate affected service ownership to read-only Locator/ServiceSlots registration and exact-instance cleanup. Base adds explicit Ads/IAP Unsupported defaults and removes product gameplay contracts; see Base migration notes. Unreleased source; consumers are not automatically upgraded.
- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.3.10] - 2026-09-28
- Dependency alignment: com.hung.ui 0.7.1 -> 0.7.2.

## [0.3.9] - 2026-09-28
- Dependency alignment: com.hung.ui 0.7.0 -> 0.7.1.

## [0.3.8] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.data 0.12.5 -> 0.12.6; com.hung.ui 0.6.0 -> 0.7.0.

## [0.3.7] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.3.5] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.3.4] - 2026-08-11
- Dependency-only patch: align Base 0.19.2, Data 0.10.2, and UI 0.5.3 for the F4-IE editor prerequisite.

## [0.3.3] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.data 0.10.0 -> 0.10.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.ui 0.5.1 -> 0.5.2; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.3.2] - 2026-07-21
- Migrated tutorial reward configuration to canonical `ItemId`; aligned dependency versions with the ItemId release.

## [0.3.1] - 2026-07-15
- **Fix: `TutorialStateMachine.PrepareTutorial` null-refed on any level whose `LoadingDatas` was never authored.** The guard checked `_tutorialData == null` and then dereferenced `_tutorialData.LoadingDatas.ContainsKey(step)` — but `LoadingDatas` is an optional `Dictionary` that Odin leaves **null** when the author never fills that section in. Now `_tutorialData?.LoadingDatas == null`.
- **Fix (same shape): `Tick` dereferenced a possibly-null `ConditionActions`.** That `List` has no initializer either, so a level entry authored without steps null-refed on the first tick. Now guarded.
- Found by TemplateGame's new `TutorialHarness` (B4 Wave 3) — the first thing to ever drive the tutorial state machine in this repo. Pre-existing; adoption did not cause it.

## [0.3.0] - 2026-07-15
- **`TutorialUIController.Acquire` now calls `Locator.UI.GetUIAsync<T>` instead of `GetUI<T>`** for all three tutorial canvases (`TutorialActionsCanvas`, `CallOutCanvas`, `ShowContentPopup`). Requires `com.hung.base` 0.13.0 + `com.hung.ui` 0.5.0.
- **Why:** Horror1Game (B4 Wave 3) loads these three canvases from Addressables. The default `GetUIAsync` implementation is synchronous and invokes immediately, so this is a no-op for TemplateGame — but the canvas fields are now assigned in a callback, so **do not assume they are non-null on the line after `Acquire()` returns** in a game that overrides the loader.

## [0.2.0] - 2026-07-11
- **Migration (B1 Pass 6):** `Tutorial`->`Hung.Tutorial` (6 files), `Tutorial.EditorTools`->`Hung.Tutorial.EditorTools` (2 files). `Base.UI`/bare `UI` files (`CallOutCanvas`/`ShowContentPopup`/`TutorialActionsCanvas`) merged into `Hung.UI` alongside com.hung.ui's own Pass 6 rename. No external consumers of the Tutorial namespace (only `Locator.Tutorial` property access). `rootNamespace` set on both asmdefs (was empty).

## [0.1.0] - 2026-07-07
- Created from Horror1Game's 16-file tutorial graph version (TutorialGraphSO, StateMachine, Registry, editor window) — canon per wave 1 decision (H1 tutorial variant supersedes the baseline 8-file version). GUIDs preserved via meta copy. API break: old `PrepareTutorial(level)→Task` + enum keys (`CUSTOM_CONDITION`/`CUSTOM_ACTION`) replaced by `Run(level)` + string keys, adds `Init/Stop/CurrentStep/IsRunning`. The 4 broken consumers (HomeCanvas, LoadingCanvas, LoseCanvas, WinCanvas) migrated to the new API following H1's same-named canvases as reference.
- `ITutorialService`, `TutorialKeys`, `ENUM.TUTORIAL.cs` (HAND_ACTION/TUTORIAL_LOADING/TUTORIAL_ACTION/POSITION_TYPE), `Locator.Tutorial` moved to `com.hung.base/Runtime/Services/Contracts/Tutorial/` (same-package pattern as UI contracts — Base needs these types visible with zero upward dependency).
- No separate Editor asmdef — Editor/ files compile into `Hung.Tutorial` via `#if UNITY_EDITOR` guard, matching H1's own convention.
- Old `Assets/_Game/_Tutorial` code deleted (asmrefs, scripts, meta). Prefabs (`TutorialManager`, `CallOutCanvas`, `ShowContentPopup`, `TutorialActionsCanvas`) and non-code assets (Data/TutorialData.asset, Base/Tutorial.json, Video/*) left in place deliberately — they now show Missing Script and need manual component re-wiring by the user in Unity (Phase 3 Wave 2b Task 6 runtime checklist).
- 0 compile errors: Hung.Base, Hung.Tutorial, Assembly-CSharp.
