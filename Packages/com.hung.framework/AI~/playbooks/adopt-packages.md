# Replace a project's own code with com.hung packages

Use when a project installs a `com.hung.*` package for the first time, or still has its own copy of code that a package ships. Pins, resolving and compile errors are in [update-packages.md](update-packages.md); this page does not repeat them.

"Decide" and "Measure first" were followed step by step in a real project. The rest comes from adoptions in several projects.

```mermaid
flowchart TD
    A[Decide what stays] --> B[Measure clashes and use]
    B --> C{Does the package fit}
    C -->|yes| D[Test it beside the old code]
    D --> E[Delete the copy and pin in one commit]
    C -->|no| F[Keep own code under a new name and new IDs]
    E --> G[Prove it in the game]
    F --> G
```

## Decide

- **Pin `com.hung.framework` first, alone.** It has no code, and it brings these guides and the check tool. Before the project has it, run the tool from a clone of the release: `<clone>/Packages/com.hung.framework/AI~/tools/check-packages.mjs`.
- **Ask the owner what must stay:** game flow, saves, look, old data. "Nothing" turns months of migration into a clean start.
- **Go from the lowest layer up.** Each `package.json` has a `layer:N` keyword, the packages it needs, and the oldest `unity` version it supports.
- **Read the asmdefs, not the package name.** `com.hung.base` also ships `Hung.Utilities.Input`, `com.hung.data` also ships `Hung.Common`.
- **Import first what a package cannot bring:** `DOTween.Modules` for character, ui, tutorial, tools and liveops.spinwheel. An SDK adapter compiles only with its define, for example `HUNG_ADS_MAX`; without it the adapter is missing and nothing tells you.

## Measure first

Clone the release outside the project and check out the tag. Nothing is installed yet. Run this in the project, in Git Bash:

```bash
CLONE=<clone>/Packages PKG='com.hung.(designpattern|utilities)'
node .claude/tools/pkg-framework-check-packages.mjs --packages "$CLONE" > clashes.txt    # outside the project, or delete it later
echo "differs assets code file"
grep -E "= $PKG/" clashes.txt | sed -n 's/^ID \(.*\.cs\) = \(.*\)$/\1|\2/p' | while IFS='|' read -r mine theirs; do
  d=$(diff -w <(grep -v '^ *using ' "$mine") <(grep -v '^ *using ' "$CLONE/$theirs") | grep -c '^[<>]')
  id=$(grep -oE '[0-9a-f]{32}' "$mine.meta")
  a=$(git grep --untracked -l "$id" -- 'Assets/*.prefab' 'Assets/*.unity' 'Assets/*.asset' | wc -l)
  c=$(git grep --untracked -lw "$(basename "$mine" .cs)" -- 'Assets/*.cs' | grep -vcF "$mine")
  echo "$d $a $c $mine"
done | sort -n
```

1. **Clashes.** `clashes.txt` lists what the project and the packages both own. With one asset ID twice, Unity ignores one of the two; two asmdefs with one name do not compile. Files, folders and prefabs count, also outside the folder you want to replace.
2. **Map file by file,** not assembly by assembly: a local "Utilities" folder can hold files of several packages. The table shows the files with a shared ID. For the others, search the type name in the clone.
3. **Read the differences.** 0 means equal text, 2 or 3 is usually only a namespace, everything above is a question. The same ID, name or signature does not mean the same behaviour.
4. **Find out who calls it.** `assets` counts prefabs, scenes and assets that hold the script, `code` counts files with that word, so a common name such as `Gradient` counts too much. Look also for who assigns a service. Search assets by ID, their names mislead. Code that nobody uses is deleted, not ported.
5. **What starts by itself.** Search the package for `RuntimeInitializeOnLoadMethod`. Audio, analytics, diagnostics and the save store of data start before the first scene. A service slot belongs to one assembly; the second one is refused with an error in the console.
6. **Versions of Unity packages.** Unity takes the higher version when the project and a package ask for different ones. Check that the package compiles with it.

The result is a list with one word for each local file: delete, swap or keep. Take it to the owner where behaviour differs.

## Keep the data

- **A prefab keeps its values only when script ID, field name and field type all stay the same.** Otherwise the field is empty, without a message. Compare the fields in the saved file with those of the package class.
- **Write down the values of every asset whose script goes away, before the change.** Afterwards some of it cannot be read any more.
- **Data that stores type names as text,** such as Odin dictionaries, comes back empty when a namespace or an assembly changes. Search the assets for the old names.
- **The save store of data imports old `PlayerPrefs` keys on the first load.** An old key can stop the boot. Decide with the owner: import it, or back it up and clear it.

## Replace

1. **First make the changes that compile with both versions,** and test the package next to the old code where that is possible.
2. **Delete the local copy and pin the package in one commit.** In between, one ID has two owners.
3. **Add game fields with a `partial` class,** for example to `GameData` or `DataManager`, in a folder with an asmref to that package's asmdef. Such code sees only what the package sees; it cannot name types of the game.
4. **Register services with `ServiceSlots.Register`,** and unregister them in `OnDestroy`. `Locator` only reads.
5. **Values of the game stay in the game's own enum or ID.** Never change a number that is already saved.
6. **When the package carries another game's content,** keep the local code in an assembly with its own name, with new IDs, and write down why.

## Prove

- **A clean compile and green tests can hide a broken boot.** Start the game from its first scene and open every screen that changed.
- **Compare missing scripts by ID with the commit before.** Some were missing already: `git grep <id> <old commit> -- '*.meta'` finds nothing for those, and no package you had installed holds the ID. A package can also bring an old one back to life.
- Write into the project's adoption note what was deleted, swapped and kept, with the tag.
