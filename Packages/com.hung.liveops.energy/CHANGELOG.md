# Changelog

## [0.2.21] - 2026-11-30

- Re-pinned com.hung dependencies to their Odin-free versions.

## [0.2.20] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.2.19] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.2.18] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.2.17] - 2026-11-26
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.2.16] - 2026-11-25
### Changed
- Re-pinned `com.hung.*` dependencies for the Unity 6.6 compile fix release.

## [0.2.15] - 2026-11-14
### Fixed
- Clock rollback no longer extends Unlimited Energy. `TryStartRun` and the snapshot compared the expiry with the raw device clock, so setting the clock back kept runs free after the entitlement had run out, against design section 12. The entitlement is now paused during rollback and resumes when the clock catches up (BUG-261114-6f71).
- `Reconcile` no longer adopts a changed config when its save fails; the previous config stays until a reconcile commits (BUG-261114-74d0).
### Migration
- None.

## [0.2.14] - 2026-11-13
### Changed
- Release snapshot release-2026.11.13.1: dependency declarations updated (com.hung.base 0.31.1 Target3DDetection fix) and previously unreleased committed changes published. No API or behaviour change in this package from this entry.

## [0.2.13] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.30.0 (UI contracts moved to com.hung.ui). No code change in this package.

## [0.2.12] - 2026-11-03

- Patch release: re-pin dependencies to com.hung.base 0.29.0 (init-flow seams). No code change in this package.

## [0.2.11] - 2026-11-02

- Patch release: re-pin dependencies to com.hung.designpattern 0.5.1 (pool statics reset on SubsystemRegistration). No code change in this package.

## [0.2.10] - 2026-10-31

- Dependency alignment: com.hung.base 0.27.0 -> 0.28.0


## [0.2.9] - Unreleased

- Update declared dependency versions for the tested P2-C cohort; this does not activate optional product features.

## [0.2.8] - 2026-10-08

### Documentation

- Add `AI~/playbooks/adopt.md` with reusable host adoption steps and evidence boundaries (T4). No runtime behavior or dependency changes.


## [0.2.7] - 2026-09-27
- Dependency alignment: com.hung.base 0.22.0 -> 0.23.0.

## [0.2.6] - 2026-09-26
- Dependency alignment for the Base/UI release.

## [0.2.3] - 2026-08-15
- Dependency alignment: com.hung.base 0.19.3 -> 0.19.4.

## [0.2.2] - 2026-08-11
- Dependency-only patch: align Base 0.19.2 for the F4-IE editor prerequisite.

## [0.2.1] - 2026-08-09
- Dependency-only patch: align exact package constraints for the approved F3B propagation; no runtime or API behavior changed.
- Dependency alignment: com.hung.base 0.19.0 -> 0.19.1.

## [0.2.0] - 2026-07-27
### Changed
- Replaced the package-local `IClock` / `SystemClock` contracts with shared `Hung.Base.IClock` / `Hung.Base.SystemClock`.
- Added truthful `com.hung.base` dependency. Energy state and behavior are unchanged.

## [0.1.0] - 2026-07-21

**This is a new package identity, not a continuation of `com.hung.liveops.heart`'s version
lineage.** `0.1.0` is the first release of `com.hung.liveops.energy` as its own package `name`
in `package.json` — it is not "the version after Heart's `0.3.1`", not a downgrade, and not a
patch/major bump on Heart. Semver continuity does not apply across a package identity change.
There is no upgrade path from Heart; consumers migrating from Heart must adopt Energy fresh
(no save-format migration — see `Docs/migrations/liveops-heart-to-energy.md`).

Functionally complete for standalone (non-PVM) use:

- Primitive-only persistence DTO with explicit mapper and exact round-trip (Task 2).
- Validated immutable `EnergyConfig` / `EnergyConfigSO`, `IClock` / `SystemClock` (Task 3).
- Durable local JSON store with corrupt-payload quarantine (never deletes evidence) and
  atomic temp-file-then-replace saves (Task 4).
- Public contract (`IEnergyService`, `EnergySnapshot`, result types) and
  `EnergyServiceFactory.CreateLocal` composition entry point; internal save model (Task 5).
- Copy-on-write reconciliation/regeneration through a single commit helper; failed persistence
  never mutates published state or fires `Changed` (Task 6).
- Structured idempotent ledger for grants and `GrantUnlimited`, using an in-package FNV-1a
  payload fingerprint (Task 7).
- Run reservation state machine: `TryStartRun` / `MarkRunEntered` / `CompleteRun` /
  `CancelFailedStart`, all copy-on-write and idempotent (Task 8).

90/90 EditMode tests passing; both `Hung.LiveOps.Energy.csproj` and
`Hung.LiveOps.Energy.Tests.csproj` build with 0 errors.
