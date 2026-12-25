# Run AutoTest from the agent

Use when you run AutoTest cases or suites in the Editor, or read their result. This is the recipe behind the `autotest-usage` rule. Everything runs through Unity MCP; nobody presses a button. To write a case, see [write cases you can trust](write-cases.md). For Editor and MCP traps in general, see `unity-over-mcp.md` of `com.hung.framework` in `.cursor/pkg-ai-index.md`, when that package is installed.

## Before play

1. **Author** the case or suite `.asset` (+ `.meta` with a fresh GUID). Hand-written YAML round-trips cleanly. Write files with absolute paths.
2. **Import:** `execute_code` → `AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport)`, then `AssetDatabase.LoadAssetAtPath<AutoTestCaseData>` (or `AutoTestSuiteData`) and assert it is non-null with the expected `assertions.Count` / `scenario`.

- **When the game boots through a chain of scenes, open its first scene alone.** The project says which scene.
- **A run plays the real game and writes its save.** Use the project's save isolation, or back the save up first. Look in `PlayerPrefs` too, not only for files.

## Run

3. **Arm, then enter play once.** If `.claude/rules/project-values.md` § `autotest-usage` defines `AUTOTEST_ARM`, run it in one `execute_code` call first. Then `manage_editor play`. Never enter / stop / re-enter between calls.
4. **Trigger in the very next `execute_code` call.** Find or create a GameObject named exactly `AutoTestRunner`, then start the suite, or a single case with `SetSingleCase(case)` + `RunConfiguredSingleCase()`. If the project's glue sets `AutoTestBootstrapper.BootKick`, the runner starts the game itself; do not wait for a scene first.

```csharp
// C# 6 for execute_code. A second call during the run changes nothing.
if (!UnityEditor.EditorApplication.isPlaying) return "not in Play Mode: check compile errors and play entry";
var suite = UnityEditor.AssetDatabase.LoadAssetAtPath<Hung.AutoTest.AutoTestSuiteData>("Assets/PATH/Suite_X.asset");
if (suite == null) return "suite not found";
var go = UnityEngine.GameObject.Find("AutoTestRunner");
if (go == null) go = new UnityEngine.GameObject("AutoTestRunner");
var runner = go.GetComponent<Hung.AutoTest.AutoTestRunner>();
if (runner == null) runner = go.AddComponent<Hung.AutoTest.AutoTestRunner>();
if (runner.Status == Hung.AutoTest.AutoTestStatus.Running) return "already running";
runner.SetSuite(suite);
runner.RunConfiguredSuite();
return "started " + System.DateTime.Now.ToString("HH:mm:ss");
```

5. **Wait for a new report file** in `<ProjectRoot>/AutoTestReports/`. It is written once, when the run ends, so a wakeup or a file watcher is enough. Read `runner.Status` only when no file appears after the expected time: every `execute_code` call stalls the game and can turn a timing case red.

- **`Timeout receiving Unity response` on the trigger usually means that it started.** Read `runner.Status` before you send it again. A second `Run...` call stops the first run and starts over. Each extra boot can add an `AudioListener`; more than one means that the session is spoiled: stop, play, trigger again.
- **No `.cs` edit and no refresh during a run.** The reload destroys the session.
- **To keep Play Mode open for a probe,** set `runner.AutoStopPlayModeOnFinish = false`. An open Auto Test Runner window overwrites it with its own "Auto Stop" toggle.

### Anti-pattern: babysitting boot

`manage_editor play` → schedule a wakeup "to wait for boot" → poll `isPlaying` or the scene by hand → repeat. Boot readiness is not something to poll for: creating the `AutoTestRunner` GO and requesting a run is what drives boot forward (`BootKick` fires only once a runner exists and a run is requested). Enter play and trigger in back-to-back calls.

## Read the report

- **Accept only the report of your run:** `startedAt` after your trigger, the right `suiteId`, the right number of `cases`. A stopped run writes a report too. The time in the file name is the start of the run. A single case reports as suite `SingleCaseRuntimeSuite` in `AutoTest_SingleCase_*.json`.
- **Fewer cases than the suite has, and the last one red,** is a real result: `stopSuiteOnFirstFailure` is on by default. Later cases did not run; do not count them as green.
- **Status numbers:** 0 Idle, 1 Running, 2 Passed, 3 Failed, 4 Stopped, 5 Error. Status 5 without cases usually means that the game was not ready within 60 seconds (`GAMEPLAY_NEVER_READY`); the reason is in the Console, not in the report.
- Each entry of `cases` has `testId`, `status`, `durationSeconds`, `failureCount`, `failures` (`assertionId`, `message`), `logs` and `finalSnapshot`.
- **Check `isPlaying` after the run** and stop Play Mode when it is your own session.
- **Look at `git status`.** Unity rewrites fonts, materials and settings during play; leave them out of the commit.

## Run less

Run the smallest set that answers the question. For a single case use `SetSingleCase`. For some cases of a suite, or for several suites in one session, use a copy in memory: `UnityEngine.Object.Instantiate(suite)`, change its `testCases`, and give it its own `suiteId` and `reportFileNamePrefix`. Never edit the asset for that.

## Diagnose a red

- **Name the kind of red before you edit anything:** the case never started, wrong setup, wrong tool, timing, or the game. Most first reds of a new case are not the game.
- **`Phase 'Prepare' exceeded realtime deadline` means that the case never ran.** The case clock includes `Prepare`. Look at the load on the PC and rerun that case alone.
- Read the case's `finalSnapshot` first, then its `logs`.
- **For state that changes briefly** (a GO going active, a stack building), install a temporary `EditorApplication.update` sampler and log an aggregate; one snapshot can miss it. Install it in Play Mode before the case starts, because a domain reload on play entry deletes it. Guard it with `Application.isPlaying` and remove it at the end.
- **Observe-once assertions must latch success.** The runner re-evaluates every assertion against one final snapshot and latches only Failed ids, so an assertion that passes on transient state must set an `observed` flag on first sighting (reset in `OnTestStarted`) and return Passed afterwards.
