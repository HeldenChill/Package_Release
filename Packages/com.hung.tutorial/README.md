# Hung Tutorial

## Purpose

Tutorial V2 platform for Unity games: an engine-free graph runtime, a Unity host, authoring tools
(CSV importer, graph window), a Kit of generic game adapters, hand/callout/content-popup UI, and
optional AutoTest glue. 0.6.0 removed the legacy v1 runtime (see CHANGELOG).

## Layer + dependencies

- Layer: `4`
- Dependencies: `com.hung.designpattern`, `com.hung.utilities`, `com.hung.base`, `com.hung.data`, `com.hung.ui` (pins in `package.json`)
- Optional: `com.hung.autotest` >= 0.6.0 turns on `Hung.Tutorial.AutoTest` (`HUNG_TUTORIAL_AUTOTEST`)

## Prerequisites

- DOTween (Asset Store) — used by the UI canvases
- TextMeshPro (`Unity.TextMeshPro`)

## Assemblies

| Assembly | Contents |
|---|---|
| `Hung.Tutorial.Core` | Graph runtime, handlers, ports (`ITutorialFactSource`, `ITutorialCommandBus`, `ITutorialTargetResolver`, `ITutorialProgressStore`, `ITutorialAnalytics`, `ITutorialPresenter`, `IInteractionController`). No engine references. |
| `Hung.Tutorial.Unity` | `TutorialRuntimeHost`, `TutorialCampaignSO`, default adapters (`Runtime/Defaults`) |
| `Hung.Tutorial` | UI canvases: `TutorialActionsCanvas`, `CallOutCanvas`, `ShowContentPopup` and helpers |
| `Hung.Tutorial.Kit` | Generic game adapters: fact source, event bridge, target resolver, command bus, progress stores, `TutorialUiBridge`, `TutorialWorldTargetAnchor` |
| `Hung.Tutorial.AutoTest` | Optional AutoTest glue |
| `Hung.Tutorial.Editor.V2` | CSV importer, graph editor window |

## Adopting in a new game

A game implements five ports and hands them to `TutorialRuntimeHost`. The Kit covers most of
each; PetVsMonster's files are the worked examples.

| Port | Start from | PetVsMonster example |
|---|---|---|
| `ITutorialFactSource` | `Kit.TutorialFactSource` + `Kit.TutorialEventBridge` (publish game events as facts) | `PvmTutorialFactSource.cs`, `PvmTutorialEventBridge.cs` |
| `ITutorialCommandBus` | `Kit.TutorialCommandBus` (register game commands by id) | `PvmTutorialCommandBus.cs` |
| `ITutorialTargetResolver` | `Kit.TutorialTargetResolver` (register target keys to `RectTransform`s or world anchors) | `PvmTutorialTargetResolver.cs`, `PvmTutorialWorldTargetAnchor.cs` |
| `ITutorialProgressStore` | Your save system (`Core` `InMemoryTutorialProgressStore` for tests), wrapped by `Kit.StageSessionTutorialProgressStore` for in-stage lessons | `PvmStageSessionTutorialProgressStore.cs` |
| `ITutorialAnalytics` | Your analytics SDK adapter | `PvmTutorialAnalyticsAdapter.cs` |

Presentation: either the sample's `UGuiTutorialPresenter`, or `Kit.TutorialUiBridge` with the
package canvases. Since 0.7.0 the package ships `TutorialActionsCanvas` and `CallOutCanvas` under
`Runtime/UI/Resources/UI/`, and `new TutorialUiBridge()` (no canvas source) loads them through
`Kit.ResourcesTutorialCanvasSource` and `UILocator.Service`: a game needs no canvas prefabs or loader.
Delete any game copy of those two prefabs (two copies make the lookup ambiguous); both canvases are
always in the build, even when no tutorial runs. A custom source can still load by address (addresses
default to `UI/Hung.UI.<Canvas>.prefab`; override in the constructor), so the game authors the three
canvas prefabs with its own art. World targets need an `ITutorialWorldProjector`
(`TutorialWorldTargetAnchor.DefaultProjector`) and, for grid cells, a subclass overriding
`TryGetCellWorldPosition`. `ShowContentPopup.UserClosed` reports user-confirmed popup closes;
re-raise it on the game's event bus if flows gate on it.

## Samples

- `Basic` — standalone scene, one flow, default UGUI presenter, no game dependencies.

## Known limitations / sharp edges

- The package ships `TutorialActionsCanvas` and `CallOutCanvas`; `ShowContentPopup` is still game-authored.
- `TutorialAutoTestScript` and prerequisite types are game content and stay in the game.
