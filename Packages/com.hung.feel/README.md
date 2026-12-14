# Hung.Feel (com.hung.feel, incubating in PvM)

Game-feel (juice) engine, v1.2. Its own tween engine: no DOTween. Engine-free motion core plus a thin Unity UI layer. Incubated in
PvM in package shape; absorbed into Package_Repo later with a folder move.

## Assemblies

| Assembly | Layer | Depends on | Holds |
|---|---|---|---|
| `Hung.Feel.Core` | 0 (no engine) | nothing | `Ease`, `Eases` (Penner set + CSS cubic-bezier), `FeelClock`, `FeelCaptureTimeline`, `FeelCue`, `FeelTimeline`, `FeelRunner`, `FeelRoutines`, `FeelNoise`, `FeelWave`, `FeelSquash`, `FeelSpring`, `FeelArc`, `FeelFountain` |
| `Hung.Feel.Unity` | 1 | Core, `UnityEngine.UI` | `Feel` facade, `FeelDriver` (capture-aware real dt + `Time.timeScale`), `FeelTime` (unscaled, capture-aware), `FeelTargets` appliers (UI, world `Transform`, `SpriteRenderer`, `Material`, rotate, shake, punch), `FeelLink` |
| `Hung.Feel.Juice` | 2 | Core, Unity, TMP, `UnityEngine.UI`, `Unity.TextMeshPro` | Effects kit: `FeelPunch`, `IPunchReceiver`, `FeelPivot`, `FeelHurtSquash`, `FeelCameraShake` + `IFeelCameraShakeSink`, `ReactionSequencer` + `IUiReaction*` + `ReactionInputBlock`, `DamageNumberMerge` + `IDamageNumberView`, `FloaterSlotLayout`, `FeelFlight` |
| `Hung.Feel.Tests` | Editor | Core, Unity, TMP, Juice | EditMode tests, hand-ticked runner |

## Use

```csharp
using Hung.Feel;
using Hung.Feel.Unity;

var tl = Feel.Timeline(panel)   // same id restarts: the old one is killed, not completed
    .Insert(0f, 0.32f, Eases.CubicBezier(.2f, 1.56f, .35f, 1f), FeelTargets.Scale(panel, Vector3.one))
    .Insert(0f, 0.32f, Eases.OutQuad, FeelTargets.Alpha(group, 1f))
    .InsertCallback(0.32f, () => Debug.Log("landed"));
tl.OnComplete += Done;          // fires exactly once: finish, skip or Kill(true)
tl.Play();
```

## Rules

- One clock, seconds everywhere. Scaled channel (default): `Speed` x `Time.timeScale`, frozen by `Clock.HitStop(s)`. Unscaled channel: `SetUnscaled()`, for UI that must move while the game is paused. The toolkit never writes `Time.timeScale`.
- No DOTween, Odin, Addressables, TMP or game types in this package.
- Appliers capture their start value on first run, lerp unclamped (overshoot shows) and skip a destroyed target.
- `Feel` resets on `SubsystemRegistration`, so nothing survives between plays with domain reload off.
- Timeline options (before `Play`): `SetDelay(s)`, `SetLoops(n, LoopMode.Restart|Yoyo)` (-1 infinite), `SetUnscaled()`, `SetGuard(fn)` / `Link(gameObject)` (auto-kill on destroy).
- Shake/punch appliers want `Eases.Linear` and restore the origin exactly at the end.
- Tests: `Feel.Runner = new FeelRunner();` then `Feel.Runner.Tick(dt, gameScale)`.

## Juice kit (v1.3)

Reusable game-feel effects, extracted from PetVsMonster. Juice only: the kit never depends on DOTween, Cinemachine or a game's input system.

| Effect | API | The game wires |
|---|---|---|
| Squash punch + wobble on UI or world objects (unscaled: hit-stop and pause never freeze it) | `FeelPunch` (`PopScale`, `WobblePx`, `PivotOffset`), `IPunchReceiver` | Nothing; set `PopScale` for a global pop tuning |
| Punch centred on the visible body when the pivot sits elsewhere | `FeelPivot.Begin/Apply/End` | Nothing |
| Hurt squash on a hit | `FeelHurtSquash.Play(host, target, amp, duration)` | Nothing |
| Spring scale after an impulse | `FeelSpring.Evaluate` | Nothing |
| Camera shake | `FeelCameraShake.Play(amp, duration)` | Implement `IFeelCameraShakeSink` on the camera and `Register` it in `OnEnable` |
| Ordered reactions to one UI event (fly first, tutorial after) | `ReactionSequencer.Instance.Enqueue(IUiReaction)` | Set `ReactionInputBlock.DefaultSink` to disable/enable your input |
| Merged floating damage numbers (sum, split, fan) | `DamageNumberMerge.ShowMerged(damage, target, key, window)` | A spawn delegate returning `IDamageNumberView` (pool + styling) |
| Floater placement | `FloaterSlotLayout` | Nothing |
| Pickup flights and fountains | `FeelFlight.Fly`, `FeelArc`, `FeelFountain` | Your sprites and counter |

Time: `FeelTime.UnscaledNow/UnscaledDelta` advance exactly `Time.captureDeltaTime` per frame while recording, so captures match live play.

## Roadmap

v1.1: gacha reveal director (waits, sim vs real time, skip) and four-layer feel text (TMP).
v1.2: Core complete for juice (clock, loops, delay, link, eases, shake/punch, world targets).
Next: move PvM feel groups A-D onto the package (see `.cursor/plans/design/2026-12-07-hung-feel-core-complete.md`).

## FeelRoutines (v1.1, seconds since v1.2)

Scripted sequences as `IEnumerator` routines on a runner you tick yourself from a `FeelClock`: `clock.Tick(realDt); routines.Tick(clock)`. Yield `routines.Tween(seconds, apply, ease)` (Scaled time, so hit-stop and slow motion apply), `Sleep(s)` / `WaitSignal(timeoutSeconds)` (real time; `Fast` shortens or skips them, `WakeAll` ends sleeps), `Delay(s)` (real time, never shortened). Nested `IEnumerator` yields run inline. `Stop()` ends everything.

## Hung.Feel.TMP (v1.1)

`Hung.Feel.Text.FeelTextLayers.Style(text, kind, colour, settings)` styles one of four stacked TMP texts (glow, shadow, stroke, face) on its own material instance; the caller destroys the returned material. Depends on TextMeshPro only.

