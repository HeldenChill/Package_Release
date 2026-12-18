# Changelog

## [0.11.0] - 2026-12-18

### Added
- `LoadingScreen`: a canvas that covers the screen, runs a coroutine behind the cover, then reveals. Blocks taps and the back key, keeps a minimum hold, and still reveals when the work throws or takes too long.
- `WindTransition` with `ClothPanel`, `BoardsPanel` and `WindFx`: a gust blows a panel in from the left, a second one blows it out to the right. Own parts implement `IWindPart`.

## [0.10.10] - 2026-12-07

### Fixed
- `UiScopeRegistry.Enter` skips and drops canvases that were destroyed without unregistering (a canvas opened under an inactive parent never runs Awake, so Unity never calls its `OnDestroy`). A scope change no longer throws `MissingReferenceException` from `UICanvas.Deactivate`.

## [0.10.9] - 2026-11-30

- Removed Odin Inspector: groups are headers and buttons are context menu items.

## [0.10.8] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.10.7] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.10.6] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.10.5] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.10.4] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.10.3] - 2026-11-23
### Fixed
- Adds the shared UIItem and PopupCloseButton prefabs (moved from the template project, GUIDs kept) with art references removed, so package popups no longer depend on project assets.

## [0.10.2] - 2026-11-14
### Fixed
- `UIManager.CloseAll` and `HideAll` iterate a snapshot, so an `OnClose` that loads another canvas no longer throws `Collection was modified` (BUG-261114-f5f6). `DestroyAllUI` drops canvases already destroyed by `isDestroyOnClose` instead of throwing `MissingReferenceException`, and treats a null exception set as empty (BUG-261114-0da5).

## [0.10.1] - 2026-11-13
### Changed
- Release snapshot release-2026.11.13.1: dependency declarations updated (com.hung.base 0.31.1 Target3DDetection fix) and previously unreleased committed changes published. No API or behaviour change in this package from this entry.

## [0.10.0] - 2026-11-03
### Added
- Absorbed UI contract types from com.hung.base: IUIAcquisitionService, IUIService, UIAcquireResult, UIBackStack, UICanvas, UIToggle, UITransition, Scoping/IScopedUi, Scoping/UiScope, Scoping/UiScopePath, Scoping/UiScopeRegistry.
- UILocator: static resolver with Service => ServiceSlots.Get<IUIService>() replacing Locator.UI.
- UIToggle.SetText(string): null-safe label assignment, and serialized [SerializeField] TMP_Text nameTxt field.
- Absorbed test fixtures from Hung.Base.Tests: UICanvasSemanticsTests, UiScopeCanvasTests, UiScopeRegistryAllocationTests, UiScopeTests.

## [0.9.2] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.9.1] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.9.0] - 2026-10-31

- Repair UI-C0 test isolation: require an explicitly armed Editor repeat-play protocol, record actual entry flags, exclude the witness with an exact normal-fixture selector, and reject unexpected passing PlayMode identities. Add an unarmed-state regression; production UI behavior is unchanged by these review repairs.
- UI-C0: reset back-push/click-sound policies and global canvas-open observers at session start, including disabled-domain play. Products reapply policies/subscriptions after SubsystemRegistration. Add focused session, acquisition, composition and lifecycle qualification fixtures; see the UI README for evidence limits.
- Migrate affected service ownership to read-only Locator/ServiceSlots registration and exact-instance cleanup. Base adds explicit Ads/IAP Unsupported defaults and removes product gameplay contracts; see Base migration notes. Unreleased source; consumers are not automatically upgraded.

## [0.8.1] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.8.0] - 2026-10-07

- **Behaviour change:** every `UIAnim` tween (`UIPositionAnim`, `UIAlphaAnim`, `UIScaleAnim`, `UIPunchAnim`) now runs with `SetUpdate(true)`: UI animation and `OnAnimExit` no longer depend on `Time.timeScale`, so a canvas can open and close while the world is paused or slowed.
- `UISCanvas.AnyOpened` static event, raised once per open from `OnOpen` (before activation).

## [0.7.2] - 2026-09-28
- `UIItem.anims` is protected so product subclasses drive the same serialized list instead of redeclaring it (a redeclared serialized `anims` is serialized twice). Name, type and serialization unchanged.

## [0.7.1] - 2026-09-28
- `UIScaleAnim.Propertys` is public so product code can read authored keyframes (`StartSize`, `EndSize`, `IsSetStartSize`). Serialization unchanged.
- `UIAlphaAnim` plays authored IDLE data as an endless yoyo fade to 0 (PVM semantics); it runs until `Stop`/`Interrupt`.
- `UIAlphaAnim.Stop()` releases the running animation, so the next `Play` starts at once instead of being ignored or queued.

## [0.7.0] - 2026-09-27
- Requires com.hung.base 0.23.0. `UIManager` implements `CloseUIDirectly`, `IsContain` and `IsInBackStack`; `BackStack` initializes lazily.
- `UIButton` adds serialized `tf` with `Tf`/`RectTf`, and click-SFX policy `DefaultClickSfx` (default true) via overridable `PlaysClickSfx`. Click no longer throws without `Locator.Audio`.
- `MaskRaycastImage.maskRectTfs` is protected for product adapters.
- `UIPositionAnim`: SHOW/HIDE reverse mid-flight from the current position; new serialized `waitFrame` (default false) delays only the first play by 5 frames. **Behaviour change:** 0.6.0 waited 5 frames before every play. See `Docs/adr/adr-e5-0006-ui-canvas-button-position-semantics.md`.
- `UIAnim.AbandonCurrent` lets an effect replace its running animation without completing it.

## [0.6.0] - 2026-09-26
- Added typed `UIManager.AcquireAsync<T>(address)`, injectable `IUIAsyncPrefabProvider`, Addressables provider, in-flight deduplication, and retained prefab leases. The existing callback API remains available.
- Optional `IUIAddressResolver` routes the existing callback API through addressed acquisition with exactly one success or failure callback.
- Animation completion now checks an operation generation so delayed callbacks from interrupted effects cannot complete a later operation.
- UI animation requests queue a distinct HIDE during SHOW; interrupt clears pending requests. Concrete alpha, scale, punch, and position effects use the shared guard.
- `UISCanvasTransition` coordinates all configured HIDE effects; root-level `UIAnim` components no longer bypass it. SHOW runs once, `IsFullyShown`/`FullyShown` report completion of all SHOW effects, and close without HIDE completes immediately.
- `UISCanvas` disables authored raycast blockers during hide and restores them on reopen, leaving authored non-blocking groups untouched. Subclasses can skip individual effects with `ShouldAnimateOnShow` and `ShouldAnimateOnHide`.
- SHOW readiness and close completion ignore configured effects that did not start, preventing a missing target or inert animation from holding the canvas indefinitely.
- `UIItem.OnIconSpriteAssigned` lets product adapters apply icon presentation after the shared sprite assignment.
- Added `closeBtns` while retaining serialized `closeButton`; see `Docs/adr/adr-e5-0005-ui-close-buttons.md`.
- Lowered minimum Addressables dependency from 2.8.1 to 1.22.3 for Unity 2022.3 consumers. Package Repo's Unity 6 manifest may still resolve 2.8.1.

## [0.5.4] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.5.3] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 for the F4-IE editor prerequisite.

## [0.5.2] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.5.1] - 2026-07-21
- Dependency-only patch aligning package declarations with the ItemId migration release; no UI API or runtime behavior changed.

## [0.5.0] - 2026-07-15
- **`UIManager.GetUIAsync<T>(Action<T>)`** implements the new `IUIService` member (see `com.hung.base` 0.13.0). Default path is synchronous: it invokes the callback immediately with `GetUI<T>()`.
- **New extension seam: `partial void TryGetUIAsyncOverride<T>(Action<T> onComplete, ref bool handled)`.** A game whose canvases are not resolvable by the synchronous `CanvasRegistry` (Addressables, asset bundles) implements this in its own `partial UIManager` and sets `handled = true`; otherwise `GetUIAsync` falls back to the sync path. Uses a `ref bool` rather than a `bool` return because a `partial void` cannot return a value.

## [0.4.0] - 2026-07-14
### Changed
- `UIManager` is now `public partial class`. A game adds its own UI helpers - screen-space math, ad-banner insets, an Addressables-backed canvas loader - from a `Hung.UI.asmref` folder instead of forking the manager. Same extension seam `com.hung.data` uses for `DataManager`. No API change for existing consumers.
### Why
Wave 2 of the Horror1Game adoption (B4): Horror's `UIManager` fork carried five game-specific helpers that have no place in `IUIService`, and adopting the package would otherwise have meant losing them.

## [0.3.0] - 2026-07-11
### Changed
- **Migration (B1 Pass 6 - liveops+ui+tutorial+audio+tools):** `Base.UI` (15 files) merged with bare `UI` (47 files repo-wide, incl. Assets/_Game/_UI game-side content sharing this package's namespace) into one `Hung.UI` namespace - no real type-name collisions (one nested-`Propertys`-class false positive, checked before merging). `rootNamespace` `Base.UI`->`Hung.UI`.
- Squat cleanup: `DetectMouse.cs`/`FontMaterialProp.cs` (bare pre-rename `Utilities` namespace, deferred from Pass 1)->`Hung.Utilities`; `UIDropdown.cs`/`UIDropdownShow.cs` (`Hung.Utilitys` typo namespace, found during Pass 5)->`Hung.UI`.
- Migration map: code with `using Base.UI;` or bare `using UI;` on any of the merged files must switch to `using Hung.UI;`.

## [0.2.0] - 2026-07-11
### Changed
- **Migration (B1 Pass 3 - base, dependency):** `com.hung.base` renamed `Base`->`Hung.Base`. Two files in this package that squatted the bare `Base` namespace (`UISButton.cs`, `MaskRaycastImage.cs`) renamed alongside it, `Base`->`Hung.Base`. This package's own `Base.UI` squat intentionally NOT renamed this pass (Pass 6's territory).
### Fixed
- `UICanvas.cs`, `UIButton.cs`, `UIManager.cs` (`Base.UI`) used base-family symbols (`Locator`, `SFX_TYPE`, `IUIService`) unqualified via implicit access to the old bare-`Base` enclosing namespace; broke when `Base` became `Hung.Base` - added explicit `using Hung.Base;` to each.

## [0.1.0] - 2026-07-07
- Extracted from Assets/_Game/_UI (mechanical move, GUIDs preserved). Framework files: Base/ widgets, UIManager, BasePopup, generic state-button components, Anim files (reborn as UITransition impls in wave 2b Task 4a), RecyclableScrollRect Main/ (Demo/ deleted), UIParticleSystem. UICanvas + UIToggle moved into com.hung.base instead (IUIService/InitCanvas constrain on them there). Game-side leftover (`_UI/Scripts` named canvases, game components, `UI_ANIM.cs`, Debug_* canvases) stays in Assets as assembly `Hung.UI.Game`. `_UI/Base/Hung.Base.asmref` retired.
### PvM absorption verdicts

| File | PvM delta | Verdict | Reason |
|---|---|---|---|
| UIToggle.cs | adds `IsOn` getter | MERGE | zero-dependency, useful read accessor |
| UIDropdown.cs | none (whitespace only) | no-op | identical |
| UIAnim.cs (base) | centralizes `state = ANIM.NONE` reset into `OnAnimExit`; adds opt-in `isAnimQueue`/`animQueue` (defers `Play` calls that arrive mid-animation); adds static `CopyRectTransform` helper; drops decorative unused `[Button]` on the virtual `Play(ANIM)` stub | MERGE | strict DRY/robustness improvement, opt-in (default false), zero behavior change for existing callers |
| UIPositionAnim.cs | null-guards `StartTf`/`EndTf` with error log instead of NRE; supports the new anim queue; `SetupBaseData` auto-generates Start/End/Region anchor RectTransforms instead of leaving them for manual wiring | MERGE | depends on UIAnim merge above; guards a real crash (destroyed anchor references) and removes manual anchor setup |
| BasePopup.cs | none (whitespace only) | no-op | identical |
| TopCanvas.cs | `UpdateUIHeart`/unlimited-heart branch commented out; uses PvM-specific `GameData.ItemData.Stackable.Quantity` shape instead of `.Quantity` | REJECT | regression — PvM fork removed working logic and diverged onto a PvM-only data shape; not applicable to Package_Repo's `GameData` |

- Asmref/asmdef fallout from claiming the `Hung.UI` name for the package: every consumer that referenced the OLD monolithic Hung.UI (by name-string OR by its preserved file GUID `eb17b1cd92d58324986c35a6da748f08`) now resolves to `Hung.UI.Game` instead, since that's the renamed file. Fixed by adding an explicit `"Hung.UI"` package reference alongside wherever framework types (UICanvas is in Base now; UISCanvas/BasePopup/UIManager are in the package) are actually used: `Hung.Items`, `Hung.Game`, `Hung.Subsystem.PiggyBank`, `Hung.Tutorial` asmdefs, plus 3 subsystem `UI/Hung.UI.asmref` injection points (SpinWheel/DailyReward/PiggyBank were name-based, not GUID — repointed to the Hung.UI.Game GUID). `Hung.Tool.asmdef` needed BOTH `Hung.UI` (UISCanvas/BasePopup) and `Hung.UI.Game` (UIPack/ListItemShow — game-side types its UIFlow importer inspects by reflection; known coupling, unchanged from pre-wave-2b).
- Two-tier `UICanvas` lifecycle: `Open()`/`Close()` framework-owned, subclasses override `OnOpen(object)`/`OnClose()`/`OnBackKey()`; `CanClose()` veto hook added for `ShowContentPopup`'s cooldown guard; `Show()`/`Hide()` stay virtual (tier-2 raw visibility). ~29 game consumer files migrated.
- `UITransition` abstraction (`PlayIntro`/`PlayOutro`/`Interrupt`): `UIAnim` implements it over the existing DOTween `Play(ANIM)` machinery; `UISCanvasTransition` adapts `UISCanvas`'s richer multi-child-anim close orchestration. Resolved lazily via `UICanvas.EnsureTransition()` (virtual-dispatch hook on first `Open`/`Close`), not `Awake()` — avoids C# method-hiding breaking the self-add for ~25 subclasses that declare their own non-`override` `Awake()`.
- 0 compile errors: Hung.Base, Hung.UI.Game, Hung.Tutorial, Assembly-CSharp.
