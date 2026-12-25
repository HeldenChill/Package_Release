# Work with the Unity Editor over MCP

Use when you run code, tests or Play Mode in the Unity Editor through Unity MCP, or when a call times out, answers nonsense or reports a stuck test job. The `unity-mcp` rule says when to use the bridge; this page says what goes wrong with it. Facts about the tool itself were checked with MCP for Unity 10.0.0.

## Right Editor, right code

- **Pin the Editor.** With more than one open, call `set_active_instance` with `Name@hash` and check that `Application.dataPath` is your checkout. A test total far from the usual number means that another project answered.
- **Prove that the new code is loaded before a run.** Ask by reflection for a member you just added, or compare a value you just changed. A green `dotnet build` does not prove it: the Editor may still run the old assembly.
- **An Editor in the background compiles and plays very slowly.** Ask the owner to click into it once, instead of repeating calls.

## execute_code

- **Write C# 6** unless you know that Roslyn is installed: no `out var`, no pattern matching, no local functions. No `using` lines: the code is a method body. `System`, `System.Linq`, `System.Reflection`, `UnityEngine` and `UnityEditor` are already imported, so write `UnityEngine.Object`; plain `Object` is ambiguous.
- **The bridge can send one call twice.** Write each call so that a second run does nothing: look for the object first, then create it.
- **A call runs on the Editor's main thread and cannot be stopped.** Keep it under about 10 seconds: no `Thread.Sleep`, no large loops. Split long work over several calls.
- **`replay` runs an entry of the history,** which need not be your last call. To retry, send the code again.
- **`Blocked pattern detected`** comes from a plain text search for words such as `AssetDatabase.DeleteAsset`, `System.IO.File.Delete`, `Process.Start` or `while (true)`. Use the matching tool instead, for example `manage_asset` to delete. `safety_checks: false` switches the search off; use it only when the owner agreed to that action.
- **`read_console` can miss logs from Play Mode.** Return the state from the call itself.
- **UI that is filled in `Start` is empty in the call that opens it.** Read it in the next call.

## Reloads and Play Mode

- **`No Unity Editor instances found` right after play or a compile is a reload,** not a closed Editor. Wait about 10 seconds, then read the state before you repeat an action: the first one may have worked.
- **Leave Play Mode with `manage_editor stop`.** `EditorApplication.ExitPlaymode` is blocked in `execute_code`, because it starts like the blocked `EditorApplication.Exit`.
- **Static values survive between tests and Play Mode when domain reload is off.** After odd results call `EditorUtility.RequestScriptReload()` and run again.

## Test jobs

- **Refresh and `run_tests` never go in the same step.** Wait for the compile in between and check that it is clean.
- **`group_names` is a pattern on the full test name.** For one class write `"\\.MyClassTests\\."`. Then read `total`: 0 means that nothing matched, and still reports Passed; a huge number means that everything started.
- **`Test job failed to initialize` does not stop the run.** Pass `init_timeout` 120000 or more (the default is 15000). Before you start another run, look for the first one: a test run in progress, or a new `TestResults.xml`.
- **`tests_running` with nothing running** is a job that was never closed. Check that Play Mode is off and no test run is active, then clear it. The `run_tests` tool offers no parameter for this in 10.0.0, so use reflection:

```csharp
foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
{
    var type = assembly.GetType("MCPForUnity.Editor.Services.TestJobManager");
    if (type == null) continue;
    var clear = type.GetMethod("ClearStuckJob", BindingFlags.Public | BindingFlags.Static);
    return clear == null ? "no ClearStuckJob in this version" : "cleared: " + clear.Invoke(null, null);
}
return "TestJobManager not found";
```

`cleared: False` means that no running job was recorded.
