# Changelog

## [0.3.21] - 2026-11-30

- Removed Odin Inspector: groups are headers and buttons are context menu items.

## [0.3.20] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.3.19] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.3.18] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.3.17] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.3.16] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.3.15] - 2026-11-23
### Changed
- Dependency declarations re-pinned for release-2026.11.23.2. No API or behaviour change.

## [0.3.14] - 2026-11-23
### Changed
- Release snapshot release-2026.11.23.1: dependency declarations re-pinned to actual versions (designpattern 0.5.3, utilities 0.2.5, ui 0.10.2) and previously unreleased committed changes published. No API or behaviour change from this entry.

## [0.3.13] - 2026-11-13
### Changed
- Release snapshot release-2026.11.13.1: dependency declarations updated (com.hung.base 0.31.1 Target3DDetection fix) and previously unreleased committed changes published. No API or behaviour change in this package from this entry.

## [0.3.12] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.3.11] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.3.10] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.3.9] - 2026-10-31

- Dependency alignment: com.hung.combat 0.4.8 -> 0.4.9
- Dependency alignment: com.hung.base 0.27.0 -> 0.28.0


## [0.3.8] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.3.7] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0; com.hung.combat 0.4.6 -> 0.4.7.

## [0.3.6] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.3.4] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.3.3] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 for the F4-IE editor prerequisite; align Combat 0.4.3.

## [0.3.2] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1; com.hung.combat 0.4.1 -> 0.4.2; com.hung.designpattern 0.4.2 -> 0.4.3; com.hung.utilities 0.2.1 -> 0.2.2.

## [0.3.1] - 2026-07-21
- Dependency-only patch aligning package declarations with the ItemId migration release; no skill API or runtime behavior changed.

## [0.3.0] - 2026-07-11
### Changed
- **Migration (B1 Pass 4 - gameplay):** package's `namespace _Game` (9 files: `BaseSkill`/`SkillData`/`ColliderController`/`EffectVFXController`/`BaseBullet`/`BaseProjectile`/`BaseThrow`/`ExplosionThrow`/`ViroBullet`) -> `Hung.Skill`. rootNamespace set on the asmdef. Bumped `com.hung.combat` dependency to 0.4.0 (Pass 4's own combat rename).
- Game-side consumers in `Hung.Skill.Game` (still `namespace _Game`, unrenamed - separate pass) lost implicit same-namespace access; added explicit `using Hung.Skill;` to `CharacterSkill.cs`, `FireBallSkill.cs`, `ImpulsoSkill.cs`, `LacerateSkill.cs`, `OrbisSkill.cs`, `PestilentiaSolumSkill.cs`, `ViroSkill.cs`, `NoviceGun.cs`, `ProcessSkillModule.cs`.
### Fixed
- `BaseBullet.cs` shadow bug: `using DesignPattern;` (bare, for `ObjectContainer`/`SkillObjContainer` which still squat that namespace in com.hung.base) resolved to the sibling `Hung.DesignPattern` package instead once nested under `Hung.Skill` (same shadow class as Pass 1/3) - fixed with `using global::DesignPattern;`.

## [0.2.0] - 2026-07-10
- BaseBullet adopts typed damage (`DamageHitBuilders.From`) per PvM; requires com.hung.combat.
- PvM's `rb.velocity` + dead-using diffs remain rejected (canon `linearVelocity` correct).

## [0.1.0] - 2026-07-09
- Extracted from PetVsMonster/Package_Repo `_Skill` folder: BaseSkill, SkillData, projectile bases, ColliderController, EffectVFXController.
