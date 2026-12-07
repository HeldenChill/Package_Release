# Basic Tutorial Sample

Standalone scene demonstrating the Plan B portable tutorial runtime with no PetVsMonster,
`Locator`, Addressables, DOTween, or Odin dependency.

## Contents

- `BasicTutorialSample.unity` — scene with a Canvas, one target button, the `TutorialOverlay`
  presenter prefab, and a `TutorialRuntimeHost` bootstrap.
- `BasicTutorialCampaign.asset` — a `TutorialCampaignSO` with one flow, `sample.first_click`.
- `BasicTutorialSample.cs` — implements `ITutorialFactSource`, `ITutorialCommandBus`,
  `ITutorialTargetResolver`, and `ITutorialAnalytics` using only Unity objects in the scene,
  and wires the default `PlayerPrefsTutorialProgressStore`, `UnityInteractionController`,
  and `UGuiTutorialPresenter` adapters.

## Flow

```text
sample.start durable wait.fact fact=sample.ready
sample.guide present presentation=hand.point target=sample.button
sample.restrict control policy=RestrictTargets targets=sample.button
sample.click durable wait.fact fact=sample.clicked
sample.done complete
```

## Import steps

1. Copy `Assets/_Game/_Tutorial/Samples/Basic/` into a project that already has the Tutorial
   package (`Base`, `Data`, `Package`, `Defaults`) imported.
2. Open `BasicTutorialSample.unity` and enter Play Mode.
3. Click the on-screen button; the flow completes and `sample.first_click` is recorded in
   `Tutorial.Sample.Progress.v1`. Reloading the scene does not restart a completed flow.

## Status

Option B (this sample) is current. Option C — the full tutorial visual-scripting platform with
plugin node types, subgraphs, and live debugging — is deferred until Option B is proven
reusable in another project.
