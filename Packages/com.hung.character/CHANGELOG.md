# Changelog

## [0.4.9] - 2026-11-30

- Re-pinned com.hung dependencies to their Odin-free versions.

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
### Fixed
- Unity 6.6 compile: replace `Object.GetInstanceID()` (CS0619 in 6.6) with `GetHashCode()` for MotionProbe owner ids.

## [0.4.3] - 2026-11-23
### Changed
- Dependency declarations re-pinned for release-2026.11.23.2 (package prefab asset-closure fix). No API or behaviour change in this package.

## [0.4.2] - 2026-11-14
### Fixed
- `AIBrainModule.ResetModule` calls `AIAgent.ResetRuntimeState`, so a pooled character no longer keeps its previous life's AI blackboard (BUG-261114-9450). Needs com.hung.ai 0.2.0.

## [0.4.1] - 2026-11-14
### Added
- `CharacterBase.OnDespawn` rebuilds `RuntimeStats` from the definition, and new virtual `OnResetForReuse()` lets a game reset its own state. A pooled character reused after despawn used to keep the previous life's damage and stat modifiers, because `OnInit` runs once (BUG-261114-5b23, owner picked rebuild-on-despawn).
### Fixed
- `RegenStatModule` returns its timers to `TimerManager` and unsubscribes from its tracking stats on destroy, and when `WithRegenTime` is called again. They used to leak (BUG-261114-b746; no consumer in this repo, compile-checked only).
### Migration
- Code that cached a character's stats object (health bars, `RegenStatModule`) must re-read it after the character is spawned again; the old object is replaced on despawn.
- A subclass that overrides `OnDespawn` must call `base.OnDespawn()` to get the reset.

## [0.4.0] - 2026-11-11
### Changed
- Types that were in the global or a non-Hung namespace now live in `Hung.Character, Hung.Character.AI, Hung.Character.AI.Tests`. No type names, GUIDs or save formats changed.
### Migration
- Add `using Hung.Character;` or `using Hung.Character.AI;` where your code uses these types: AIBrainModule, BrainDataMap, CharacterMover, CharacterPerception, SenseWorldNode, SeeTargetNode, HearSoundNode, TrackTargetNode, LoseTargetNode, LookAroundNode, ENVIRONMENT_HASH, CharacterVisualModule, RegenStatModule.
- Assets with [SerializeReference] data keep loading through MovedFrom; open and save them once to rewrite the namespace.

## [0.3.5] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.3.4] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.3.3] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.3.2] - 2026-10-31

- Dependency alignment: com.hung.data 0.13.0 -> 0.14.0
- Dependency alignment: com.hung.base 0.27.0 -> 0.28.0


## [0.3.1] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.3.0] - 2026-10-18
### Removed
- **BrainGraph** (breaking): `Runtime/Base/BrainSystem/BrainGraph/**` (BrainGraphAsset, BrainGraphModule, BrainGraphRunner, registries, 15 node kinds) and the editor assembly `Hung.Character.Editor` (`Editor/BrainGraph/**`). Replacement: `com.hung.ai` with the optional `Hung.Character.AI` bridge (`AIBrainModule`). Assets that used `BrainGraphModule` must be rebuilt on `AIAgent` + `AIBrainModule`; there is no importer.
### Added
- Optional `Hung.Character.AI` assembly (compiles only with com.hung.ai 0.1.0+): `AIBrainModule`, `CharacterMover`, `BrainDataMap`, and perception nodes Sense World, See Target, Hear Sound, Track Target, Lose Target, Look Around. EditMode tests in `Hung.Character.AI.Tests`.


## [0.2.8] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.data 0.12.5 -> 0.12.6.

## [0.2.7] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.2.6] - 2026-09-20
- Performance: eliminated `CharacterBase.Update()` GC allocations (1,004 B -> 0 B). Cached BrainGraph node lookups (`nodeMap`) and pre-sorted outgoing edge lists (`GetOutgoingCached`).
- Performance: replaced dynamic string interpolation in `PerceptionNode` and `ConditionNode` with static constants under `DebugRuntime`.
- Dependency alignment: com.hung.base 0.21.1, com.hung.data 0.12.4.

## [0.2.4] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.2.3] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 and Data 0.10.2 for the F4-IE editor prerequisite.

## [0.2.2] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.data 0.10.0 -> 0.10.1; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.2.1] - 2026-07-21
- Dependency-only patch aligning package declarations with the ItemId migration release; no character API or runtime behavior changed.

## [0.2.0] - 2026-07-17

**Un-parked.** Runtime refreshed wholesale from Horror1Game's live core (Horror's `.meta` GUIDs win), which is now
the canon character architecture. Horror1Game is the first real consumer (B4 Wave 6).

### Two 0.1.0 decisions reversed — both rested on false premises

- **BrainGraph is back in the package core, out of `Samples~`.** 0.1.0 exiled it on the belief that it needed
  `com.unity.behavior`, a dependency Package_Repo lacks. It does not: BrainGraph references `Unity.Behavior` in
  **zero files** — it is a self-contained node-graph AI written as a *replacement* for Unity Behavior Graph
  (`BrainGraphModule.cs`: "runs a local Character BrainGraph without Unity Behavior Graph runtime dependency").
  The subsystem had been dropped because the *extraction environment* lacked a dependency it never used.
  `Samples~/BrainGraph` (69 files) deleted; the `samples` entry is gone from `package.json`. No
  `HUNG_CHARACTER_BEHAVIOR` define and no gated assembly are needed — nothing to gate.
- **`Enemy1AI.cs` was the only real `Unity.Behavior` consumer**, and it is game glue, not core. It now lives in
  Horror's `Hung.Character.Game`. Core's asmdef consequently drops `Unity.Behavior` +
  `Unity.Behavior.SerializableGUID`; the package core is now Behavior-free **and** Odin-free.

### Added

- `Base/BrainSystem/BrainGraph/**` (24 runtime files) — the node-graph AI, as ordinary core content.
- `Editor/BrainGraph/**` (6 files) + `Hung.Character.Editor.asmdef` — the graph authoring window, menus and node
  codegen. 0.1.0 shipped the graph system with no way to author graphs; a real `Editor` asmdef
  (`includePlatforms: ["Editor"]`) now excludes it from player builds structurally, superseding 0.1.0's
  `#if UNITY_EDITOR` wrapping (that guard existed only because the files sat in `Runtime/Editor/` with no editor
  asmdef). Runtime has zero `UnityEditor` usage — verified.
- `PlayerInput` is now core, not glue. It takes an `InputActionAsset` + serialized map/action names instead of a
  game-generated `PlayerInputActions` wrapper, so it is reusable, and it unsubscribes on destroy (0.1.0's excuse for
  excluding it — "depends on H1's game-specific generated wrapper" — no longer holds).
- `Character<TDef,TStats>.OnInit(TDef definition = null)` — an init seam letting a spawner inject a definition before
  activation; `Awake` bridges to it, guarded so it runs at most once.

### Changed

- `BuildDefaultHorrorEnemyGraph()` → `BuildDefaultEnemyGraph()` (+ menu labels) — the method builds a generic
  see/hear/idle awareness graph from framework node kinds; it carried one game's name for no reason.
- `com.hung.base` dependency 0.13.0 → 0.14.0: the input contract (`partial IInputService` + `Locator.Input`) is now
  canon in base.
- Asmdef GUID aligned to Horror's `e5e264677b498b84bbbe2acc8605130b` (old `bf02a41f…` had zero referencers), so
  adoption needs no asmdef reference edits.

### Harvest audit — nothing ported (all 5 candidates rejected)

Wave 6 planned to harvest 5 types from the `Utilities.Core` reference copy. The audit rejected every one:

| Candidate | Verdict |
|---|---|
| `IDamageable` | **Already canon** in `com.hung.combat` (`Runtime/Core/Combat/IDamageable.cs`) — porting would duplicate the type across packages |
| `IProjectile` | **Already canon** in `com.hung.base` (`Runtime/Gameplay/CharacterContracts/`) |
| `ELEMENTAL` | **Already canon** in `com.hung.base` (`Runtime/Gameplay/CharacterContracts/`) |
| `CHARACTER_TYPE` | **Already canon** in `com.hung.base` (`Runtime/Gameplay/CharacterContracts/`) |
| `Lock<T>` | No collision, but **unused** — no consumer in this package, and the canon donor (Horror's core) does not have it. Adding it would be speculative |

The four contract types were promoted to their proper packages in earlier waves; the plan's harvest list was written
before that. Nothing to do.

### Known

- Horror still carries four orphaned Unity.Behavior graph assets (`EnemyHear`/`EnemySeen`/`EnemySense`/
  `SenseBlackBoard`) whose `*Action` types were superseded by BrainGraph's `*Node` files and exist in no assembly.
  They are Horror-side glue and do **not** ship in this package.
- `Trigger.cs` third-copy debt from 0.1.0 is unchanged.

## [0.1.0] - 2026-07-07
- Extracted wholesale from Horror1Game's BrainGraph character core (canon per `Docs/audit/canon-decisions.md`): `Character<TDef,TStats>`, `ICharacter`, Logic/Physic/WorldInterface/Navigation/BrainSystem module families, `BrainGraphAsset`/`BrainGraphRunner`, `CharacterDefinition`/`CharacterStats`.
- Glue excluded (stays in each game's Assets): `Character/Player/{PlayerDefinition,PlayerStats}.cs`, `Base/Navigation/Module/Enemy1AI.cs`, `Base/Navigation/Module/PlayerInput.cs` (depends on H1's game-specific generated `PlayerInputActions`; each game supplies its own input brain-module via `Locator.Input`), `Player.prefab`, `Enemy1.prefab`, `Docs/`.
- StateMachine API fork resolved by union-merge into `com.hung.designpattern` 0.2.0 (user-signed; supersedes an initial verbatim-copy approach): `Logic/*` files now `using DesignPattern;`. H1's decorator-state API and H1-only STATE members were merged upstream — see designpattern CHANGELOG. Note H1 value drift: `NONE` is -1 (H1 had 0), `WALK=11`/`JUMP=12`/`IN_AIR=13` etc. renumbered, `STUN=9` (H1 had 104) — runtime-only enum, but check on H1 adoption if any STATE value was serialized.
- `BrainModule.Reset()` renamed to `ResetModule()` (user-signed fork — zero callers/overrides in H1; Unity's editor-magic `private void Reset()` on `BrainGraphModule` is untouched).
- `Runtime/Editor/BrainGraph/*.cs` (6 files) wrapped in `#if UNITY_EDITOR` — fixes a latent H1 player-build break (these files had no guards). No separate editor asmdef (package convention); H1's `Hung.Character.Editor.asmdef` was not copied.
- Debt: `Trigger.cs` is a third copy in the repo (`namespace Utilities`, alongside com.hung.base's `Base.Trigger` and com.hung.tutorial's global-ns `Trigger`) — no collision today, unification deferred.
