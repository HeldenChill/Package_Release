# Changelog

## 1.3.0

- First release from Package_Repo as `com.hung.feel` (moved from PetVsMonster incubation, 2026-12-14).

- New assembly `Hung.Feel.Juice` (refs Core, Unity, TMP): juice kit moved in from PetVsMonster.
- Core: `FeelCaptureTimeline`, `FeelCue`, `FeelSquash`, `FeelSpring`, `FeelArc`, `FeelFountain`.
- Unity: `FeelTime` (capture-aware unscaled time); `FeelDriver` ticks with it. `FeelTargets`: `Alpha/Color(SpriteRenderer)`, `MaterialFloat`, `MaterialAlpha`, `ShakeLocalEuler`, `PunchAnchorPos`.
- Juice: `FeelPunch`, `IPunchReceiver`, `FeelPivot`, `FeelHurtSquash`, `FeelCameraShake` + `IFeelCameraShakeSink`, `ReactionSequencer` + `IUiReaction*` + `ReactionInputBlock`, `DamageNumberMerge` + `IDamageNumberView` + `DamageNumberMergeConfig`, `FloaterSlotLayout`, `FeelFlight`.

## 1.2.0

- **Breaking:** `FeelRoutines` units are seconds (were ms) and it ticks from a clock: `Tick(FeelClock)` replaces `Tick(realDt, simDt)`.
- **Breaking (behaviour):** `FeelDriver` passes `Time.timeScale`; timelines run on the Scaled channel by default. UI that must animate while paused calls `SetUnscaled()` (Popup Info does).
- `FeelClock`: `Tick(realDt, gameScale)`, `UnscaledDt`, `HitStop(seconds)` (whole-frame, overlapping keeps the longer), `InHitStop`.
- `FeelTimeline`: `SetUnscaled`, `SetDelay`, `SetLoops(count, LoopMode.Restart|Yoyo)`, `CompletedLoops`, `SetGuard`.
- Eases: `InBack`, `OutBack`, `InCubic`, `OutCubic`, `InOutCubic`, `OutElastic`, `OutBounce`.
- `FeelNoise.Value1D`, `FeelWave.Shake`, `FeelWave.Punch` (engine-free).
- `FeelTargets`: `Position`, `LocalPosition`, `LocalScale`, `LocalEuler`, `RotateZ`, `ShakeLocalPosition`, `ShakeAnchorPos`, `PunchLocalScale`, `PunchLocalPosition`, `PunchLocalEuler`.
- `FeelLink.Link(gameObject, killOnDisable)`: auto-kill on destroy (DOTween `SetLink`).

## 1.1.0

- `Hung.Feel.FeelRoutines` (Core): manually ticked coroutine waits (`Tween` on sim time; `Sleep`, `Delay`, `WaitSignal` on real time; `Fast` skip; `WakeAll`). Ported from PvM `GachaClock`; the gacha reveal director runs on it.
- New assembly `Hung.Feel.TMP`: `Hung.Feel.Text.FeelTextLayers` (four-layer TMP text: glow, shadow, stroke, face), moved from PvM skill selection unchanged.

## [0.1.0] - 2026-12-03
### Added
- `Hung.Feel.Core` (layer:0): `Ease`, `Eases.Linear/OutQuad/CubicBezier`, `FeelClock` (speed, skip), `FeelTimeline` (absolute-time inserts, callbacks, once-only completion), `FeelRunner` (ids, kill, allocation-free tick).
- `Hung.Feel.Unity` (layer:1): `Feel` facade, `FeelDriver` on unscaled time, `FeelTargets` (scale, anchored position, alpha, colour).
- First proof in PvM: `UI.Feel.PopupInfoFeelTimeline`, now the only Popup Info motion (DOTween path removed after owner review).
