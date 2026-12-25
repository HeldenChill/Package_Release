# Update com.hung packages to a newer release

Use when you move `com.hung.*` pins in `Packages/manifest.json` to another release, or when a project does not resolve or compile after such a move. To replace a project's own code with a package for the first time, start with [adopt-packages.md](adopt-packages.md).

```mermaid
flowchart LR
    A[Compare two releases] --> B[Move the pins and resolve]
    B --> C[Compile]
    C --> D[Prove it in the game]
    D --> E[Commit manifest and lock]
```

## Before the change

- **Packages ask for each other by exact version.** After the change, the version of every installed package must be the one that the others ask for. So move a package together with those it needs and those that need it. Tags may differ inside one project; the versions behind them must fit.
- **Every needed package stands in the project's own `manifest.json`.** Unity does not follow Git addresses that a package names.
- **Pin only release tags of the public repository.** `main` changes without notice, a `file:` path exists on one PC, and a private repository is cloned once per package.
- **The tag must be on the server first:** `git ls-remote --tags <address> <tag>`. With one bad tag no `com.hung.*` package resolves, and the console fills with `CS0246` for code that is fine.
- **Compare your own tag with the new one,** not the last release with the new one: a release carries everything since yours. Clone the address from your pins outside the project, then in Git Bash:

```bash
OLD=<your tag> NEW=<new tag>
git diff --name-only $OLD $NEW -- Packages | cut -d/ -f2 | sort | uniq -c    # changed files per package
PKG=com.hung.ui                                        # then for each changed package that you use
git diff --stat $OLD $NEW -- Packages/$PKG             # empty: this package does not change
git diff $OLD $NEW -- Packages/$PKG/CHANGELOG.md       # read Breaking, Removed, Migration, Changed
git show $NEW:Packages/$PKG/package.json               # which versions it asks for
types() { git grep -hoE 'public (static |sealed |abstract |partial |readonly )*(class|struct|enum|interface) \w+' $1 -- "Packages/$PKG/*.cs" | awk '{print $NF}' | sort -u; }
comm -23 <(types $OLD) <(types $NEW)                   # public types that are gone: search your project for them
```

- The last command does not see removed methods and properties; the CHANGELOG and the compiler do. A common word such as `Trigger` gives false hits in your project: look only at files that use the package's namespace.
- **Look for new clashes before you move anything:** check out the new tag in the clone and run `node .claude/tools/pkg-framework-check-packages.mjs --packages <clone>/Packages`. A new version can bring an asset whose ID your project already uses.
- **A type that moved to another package keeps its script ID,** so prefabs survive. Your code may need a new asmdef reference; the namespace can be the same as before.
- **Some changes compile and behave differently.** Example: an empty slot for ads, purchases, audio, analytics or items returns a stand-in, so `Locator.Ads != null` is always true. Ask `ServiceSlots.TryGet` whether a real service is there.
- **Write down what is red now:** console errors, and the names of the tests that already fail. Afterwards the same names may fail, no others.

## Change and resolve

1. Change the pins in `Packages/manifest.json`. Leave `packages-lock.json` alone, Unity rewrites it.
2. Run `UnityEditor.PackageManager.Client.Resolve();` through `execute_code`. `refresh_unity` does not resolve packages.
3. The bridge drops while Unity resolves, compiles and reloads, up to 10 minutes for a large move. Wait for the new tag in `Packages/packages-lock.json` instead of calling the Editor again and again.
4. Check the lock file: only the packages you moved changed, and each `hash` is the commit of its tag. In the clone: `git rev-parse "<tag>^{commit}"`.
5. When Unity has finished compiling, run `node .claude/tools/pkg-framework-check-packages.mjs`: it finds versions that do not fit, missing packages, and shared IDs. Earlier it can stop with `ENOENT`, because Unity still moves the package folders.

To go back, restore both files from Git and resolve again.

## Compile

- **The Unity console decides.** It shows the errors of one failing assembly at a time, so expect new ones after the first fix. `Editor.log` mixes all compiles since the start.
- **Do not judge a package assembly by `dotnet build`.** Its project file can be weeks old, and can even compile another folder. `CS2001` with a path in `Library/PackageCache` is one sign. Run `Unity.CodeEditor.CodeEditor.CurrentEditor.SyncAll();`, then build your own assemblies only.
- **Never edit `Library/PackageCache`,** the next resolve overwrites it. A bug or a missing ability is fixed in the package and released, not worked around in the game.
- **When the project cannot follow yet,** pin the last release that still has what you need:

```bash
for t in $(git tag --sort=creatordate); do git grep -q 'enum OLD_TYPE' $t -- 'Packages/*.cs' && last=$t; done; echo $last
```

## Prove and record

- Ask by reflection for a type or member that is new in this release. Without one, read the loaded version: `UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SomePackageType).Assembly).version`.
- Start the game once from its first scene. Check that the services it uses are registered: `ServiceSlots.OwnerOf<IAudioService>()` names an assembly, or null for an empty slot.
- **A test that turned red may expect the old behaviour.** Find the CHANGELOG line before you change the test or the package.
- **Prefabs show missing scripts although every file is right:** after refreshes during a broken compile, package scripts can lose their class. `MonoScript.GetClass()` is null then. Outside Play Mode run `AssetDatabase.ImportAsset("Packages/<name>", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate)`.
- **Commit `manifest.json` and `packages-lock.json` together, and add files by name.** Unity rewrites fonts, settings and SDK files on its own; leave those out.
- Write the new tags and what you had to change into the project's adoption note.
