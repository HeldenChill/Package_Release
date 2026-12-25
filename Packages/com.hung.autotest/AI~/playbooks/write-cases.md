# Write cases you can trust

Use when adding or changing an AutoTest case, assertion or scenario executor. A green case is worth something only if it can turn red. Names: [name cases and suites](name-cases-and-suites.md). Running and reading: [run from the agent](run-from-agent.md).

```mermaid
flowchart LR
    Setup[Set up and check the precondition] --> Act[Act by input only]
    Act --> Wait[Wait for the outcome]
    Wait --> Assert[Assert cause and outcome]
    Assert --> Clean[Clean up]
    Clean --> Red[Prove once that it can fail]
```

## Design the case

- **End the case at once when its precondition fails.** Otherwise the later checks pass on nothing. Report which precondition it was.
- **After setup, only input acts,** on the real target, as a player would. Do not call game logic directly: the case would stay green while the button is broken.
- **Take expected values from config or the formula,** not from a guess or an old layout. After a change of game values, update the cases in the same task.
- **Check that the game is still being played.** A lost run can look like a hang, and a check that reads only the feature stays green behind the game-over screen.

## Assertions and time

- **An assertion that waits must time out before the case ends.** Until its own timeout it answers Passed, so a case that ends earlier is always green. Compare its `timeoutSeconds` (default 10) with the time the case really runs (`durationSeconds` in the report), not with the case's timeout.
- **Replace the default assertion list.** A new case starts with a list made for wave-defense games. In any other game the case can fail within seconds, for a reason that has nothing to do with it.
- **A new check needs no enum slot and no package release.** Register a string ID with `AutoTestAssertionRegistry.Register(id, creator, descriptor)` in the host glue and set `assertionId` on the assertion. An unknown ID fails the case with a clear message.
- **All timeouts count real seconds.** A case's `timeScale` is 2 by default, so game time runs faster than the timeout. The case clock starts before `Prepare`.
- **A state shorter than the snapshot interval (0.25 s by default) is missed.** Check it every frame in the executor, from the first frame of the wait, and keep what you saw.
- **Every failure message prints the state that separates its possible causes:** positions, distances, phase, counts. `expected true` costs another run.

## Input and waits

- **Unity drops fake input when the Editor is not in front,** and may switch the devices off. The package does not handle this. In the executor, for the time of the run:
  - set `InputSystem.settings.backgroundBehavior` to `IgnoreFocus`;
  - set `InputSystem.settings.editorInputBehaviorInPlayMode` to `AllDeviceInputAlwaysGoesToGameView`;
  - call `InputSystem.EnableDevice` on your own fake devices;
  - put both settings back in `Cleanup`.
- **What a scenario may yield:** `null`, a nested `IEnumerator`, `WaitForSeconds`, `WaitForSecondsRealtime` and any other `CustomYieldInstruction`, `AsyncOperation`. `StartCoroutine(...)` and `WaitForFixedUpdate` fail the case. Yield the `IEnumerator` itself; to wait for physics, wait until `Time.fixedTime` has changed.

## Clean up

- **Undo everything in the executor's `Cleanup`.** Every case that reaches its executor passes through it, also after a failure. That includes input settings, fake devices, debug switches, time scale and spawned objects.
- **Red in the suite and green alone** means that an earlier case left something behind. Run the pair, not the whole suite, to find it.

## Prove it can fail

Do this once for each important case: switch the rule off, see red, switch it back, see green. Check that the switch really worked, because a switch that did nothing looks exactly like a case that cannot fail. The red must come from the assertion you mean, not from a timeout or from setup.
