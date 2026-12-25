# Drive the real game from an agent (agent link)

A live link to the running game, in the Editor or on a phone over USB. The agent sends one command at a time, reads the answer, and decides the next step, or plays a scenario file. In a player it needs both defines `HUNG_AUTOTEST` and `HUNG_AGENT_LINK`; never put the second one in a store build. It listens on 127.0.0.1 only, and only when `agent-link.txt` is in `Application.persistentDataPath`.

```mermaid
flowchart LR
    Agent --> Script[agent-link.mjs on the PC]
    Script -->|port 17817| Editor[Editor in Play mode]
    Script -->|port 17818, adb forward| Phone[Phone build]
    Editor --> Session[AgentLinkSession]
    Phone --> Session
    Session --> Handler[IAutoTestLinkHandler of the game]
```

## Adopt in a game

1. Implement `IAutoTestLinkHandler`: `Actions` (names for `do`), `Begin` (prepare the run from the JSON args), `Execute` (one action; report problems with `context.AddFailure`), `End` (undo everything `Begin` changed).
2. Set `AgentLinkHost.HandlerFactory` where the game registers its AutoTest glue.
3. While `AgentLinkHost.Armed`, keep analytics local. Test runs must not reach real reports.
4. Set `AgentLinkHost.CloseCovering` if your ad SDK ignores Back. With mediation this differs per network: AdMob closes by Back, AppLovin, ironSource and Unity Ads do not. It closes the ad through the SDK's own close call and returns true when it did. It runs on a link thread attached to Java, because the game stands still.
5. Write a project config and a wrapper that sets `AGENT_LINK_CONFIG` and calls `AI~/tools/agent-link.mjs`. Config fields: `project`, `appId`, `activity`, `apk`, `adb`, `editorData`, `saveFiles`, `unityBridge`, `editorStart`, `editorStop`, `scenarios`, `ignoreLogs`, `testAdsLog`, `workDir` (backups; default `UserSettings/agent-link`, must be git-ignored and never in `Temp`).

Checks are the registered AutoTest assertions. The link does the waiting: it passes `timeoutSeconds = 0` and asks again until the step timeout, so an assertion must answer for the snapshot it gets.

## Commands

| Command | Does |
|---|---|
| `start editor` / `start phone [--install]` | backs up the save, starts the game, waits for the link |
| `send hello` / `state` / `logs` / `ping` | app and action names, snapshot, new errors, is the game covered |
| `send back` | closes what covers the game: `CloseCovering` first, then the Back key |
| `send begin`, `send do <Action> '<json>'`, `send check <assertion> '<json>'`, `send end` | one step by hand |
| `run <scenario> [--levels 5-20] [--ads real --test-device-confirmed]` | plays a file, writes a report |
| `job <target> <scenario>` | start, run, stop |
| `stop` | ends the run, closes the game, restores the save and compares it |

Editor and phone can be open together: add `--on editor` or `--on phone`.

## Scenario file

```json
{"name": "all", "begin": {"initialLives": 5}, "steps": [
 {"levels": "1-20", "onFail": "next", "steps": [
  {"do": "PlayLevel", "args": {"intValue": "$level"}, "timeout": 40},
  {"check": "game.window.open", "args": {"stringParam": "Win"}, "timeout": 10},
  {"check": "game.save.level", "args": {"intParam": "$next"}}
 ]},
 {"ad": "interstitial"}
]}
```

- `$level` is the loop's level, `$next` the one after it. With `onFail: next` a red level does not hide the others.
- `ad` marks where an ad shows. With fake ads it does nothing. With real ads it takes a screenshot, waits, and goes back; it never taps the ad.
- `{"waitForRealAds": 60}` waits that many seconds, only with real ads. An agent plays faster than a person, so the game's minimum time between ads can still be running: put it before the step that triggers the ad.
- `{"measure": "after ad"}` reads the phone's load over 5 s by adb: fps, frames of 50 ms or more, CPU (100 is one core), memory, threads, WebView renderers, battery temperature. The numbers go to `perf` of the step in the report. In the Editor the step is skipped. Measure on a screen below the frame cap, or a slowdown stays hidden, and always on the same screen.
- To repeat steps, use `levels` as a counter: `"levels": "1-10"` plays them ten times.
- Any error the game logs fails the step, unless `ignoreLogs` matches it.
- A failed step outside a loop leaves the game as it is, to look at with `send state` and `shot`. A run that was cut off stays open: `send end` first.

## Traps

- Some phones refuse `adb shell input` (`INJECT_EVENTS`). `send back` therefore lets the game press Back in its own app; it works while an ad covers the game. Bringing the game to the front with adb does not help: the ad comes back.
- A covered game does not run frames. The server still answers `ping` with `paused: true`, and other commands with status `paused`.

### Real ads

Work through this before the first `--ads real` run. A live ad seen by an agent is invalid traffic for the owner's account.

1. Let the test build register the phone as a test device in code, before the ad SDK starts (MAX: `SetTestDeviceAdvertisingIdentifiers`; read the id off the main thread). A switch in the MAX mediation debugger did not survive a restart. Keep this code behind `HUNG_AGENT_LINK`.
2. Keep SDK dashboards closed in agent runs. One that opens by itself covers the game, and the run waits for it.
3. Start the game and read the phone log for `testAdsLog` (MAX: `Test Mode On: true`). The script refuses without it.
4. To test another mediated network, let the test build read its name from a file in the data folder and set it before the SDK starts (MAX: extra parameter `test_mode_network`). A choice in the dashboard is lost at a restart. A no-fill took about 70 s to arrive, a fill 6 to 17 s, so wait long enough, and probe a network that works as a control.
5. Look up the game's time limits between ads and put `waitForRealAds` before each capped ad.
6. No ad covers the game? Read the ad log first: "loaded" plus "skipped" is a pacing rule, "load failed" is no fill.
7. Try two ads before ten: the first shows whether this network's screen can be closed at all.
8. Look at each screenshot: a test ad says that it is one. Never tap an ad, not even its close button by position.

### Checks that lied

- An assertion that reports Passed while its own timeout runs passes everything. The link sends `timeoutSeconds = 0`.
- A check right after an action can read the old state and pass. Fake ads answer at once and hide this; the first real ad showed it. Check the final value, with a timeout that covers the reload.
- "Won" can be true without the win window. Check the window, the saved level and the reward as well.
- A wrong answer must be tried too, or a logic test only proves that the solver works.
- A test that compiles the player with the store defines and searches the dll proves that no test code ships. Reading PlayerSettings does not: build scripts add defines.

### Save and Editor state

- Keep backups out of Unity's `Temp`; Unity empties it at every start.
- Files that the run created must be deleted on restore, or the compare never matches.
- Statics outlive Play mode and break later EditMode tests. Reload scripts after an agent run (`EditorUtility.RequestScriptReload`).
- Temporary grants, such as unlimited lives, must outlast the longest run.
- Do not edit C# while a player build or a Play run is going. Scripts and docs are safe.
- Phone and Editor can work at the same time: run the phone scenario while the Editor runs its tests.
- Lag after many levels: compare the same level after a long run and after a fresh start before you look for a leak.
