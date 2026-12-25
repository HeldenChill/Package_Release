# Name cases and suites

Use when adding, renaming or reviewing AutoTest case and suite assets. A name must say what is tested and what must happen, without opening the asset.

```mermaid
flowchart LR
    Name[One case name] --> File[Asset file]
    Name --> Id[testId]
    Id --> Lookup[Host lookup]
    Id --> Report[Report]
    Name --> Title[displayName] --> Window[Runner window]
```

## Cases

Pattern: `[<Id>_]<Group>_<Subject><Behavior>`, PascalCase parts, ASCII letters, digits and underscores only.

| Field | Rule | Example |
|---|---|---|
| Asset file name | the case name | `D09_Prey_RockScrapeReleasesPrey.asset` |
| `testId` | equals the asset file name | `D09_Prey_RockScrapeReleasesPrey` |
| `displayName` | equals the asset file name | `D09_Prey_RockScrapeReleasesPrey` |
| `description` | readable title, what is checked, limits, bug IDs; never blank | `Scraping a rock knocks the prey off (ticket 123)` |

- `AutoTestCaseData.OnValidate` overwrites `testId` and `displayName` with the asset name, so the file name carries all the information. A custom title belongs in `description`. Suites have no such override.
- `Id` is optional: use it when plans, ledgers or code already refer to short IDs. It stays first and never changes or gets reused.
- `Group` is the feature area or level of coverage: `Smoke`, `Deep`, `Prey`, `Tutorial`.
- State the expected behavior, not only the subject: `Deep_MaxLevelUnitMergeBlocked`, not `Deep_Unit`.
- Name a variant or condition when siblings differ by it: `Deep_HealerAlone` and `Deep_HealerCrowded`.
- Do not add `_TestCase`; the asset type already says it. Keep bug IDs out of the name; put them in the description.
- Mark temporary diagnosis cases with `Probe_` and delete them after use.

## Suites

| Field | Rule | Example |
|---|---|---|
| Asset file name | `Suite_<Scope>_<Group>` | `Suite_Forest_Prey.asset` |
| `suiteId` | lower snake case, `<scope>_<group>` | `forest_prey` |
| `displayName` | scope, group, purpose | `Forest Prey: prey attack and latch` |
| `reportFileNamePrefix` | `<Scope>_<Group>`, unique per suite | `Forest_Prey` |

`Scope` is the game, scene or mode. A single-scope game can use its short name (`abc_smoke`, `Abc_Smoke`).

Case counts in a title go stale unless a builder writes them.

## Rename safely

1. Search host code, tests and scripts for the old `testId` and asset path: equality, `StartsWith` and `Contains` gates, CLI suite paths, report prefix filters. Change them in the same commit.
2. Move with `AssetDatabase.MoveAsset`, never delete and recreate: suites refer to cases by GUID.
3. If a builder generates the assets, change the builder and make it move earlier names. Otherwise the next build creates duplicates.
4. Check afterwards: same set of GUIDs, no null suite entries, every `testId` unique and equal to its file name, every case found by the host.
5. Run one suite and read `testId` in its JSON report. Old reports keep the old names.
