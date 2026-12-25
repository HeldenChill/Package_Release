# Changelog

## [0.1.4] - 2026-12-25
### Added
- `AI~/playbooks/update-packages.md`: move `com.hung.*` pins to a newer release, from comparing two tags to the proof in the game.
- `AI~/playbooks/adopt-packages.md`: replace a project's own code with packages.
- `AI~/tools/check-packages.mjs`: reads a project and its packages, or a release clone, and reports shared asset IDs, equal assembly names, versions that do not fit and packages that are missing or were not checked. Needs Node and Git.

## [0.1.3] - 2026-12-25
### Added
- `AI~/playbooks/unity-over-mcp.md`: what goes wrong between an agent and the Unity Editor over MCP, and what to do. The `unity-mcp` rule links it. No tool or hook change.

## [0.1.2] - 2026-10-10
### Changed
- validate-bug-ledger.ps1: delegate collection and multi-domain ledger validation to shared validator validate-bug-memory.js when present; add -ProjectPath and -RecordsDirectory parameters while preserving backward compatibility.
- bug-lifecycle-tracking.md: document collection mode, global domain search, and dependency on shared validator for collection hosts.

 - 2026-10-09
### Fixed
- Unity MCP guidance names optional Project rules without Markdown links, so hosts lacking those rules no longer report broken links (BUG-261008-f143). Policy and runtime behavior unchanged.

## [0.1.0] - 2026-10-08
### Added
- Package created (doc-only). Framework rules, tools and skills moved from PetVsMonster.
- AI~: rules compile-verification, unity-mcp, focused-test-runs, bug-lifecycle-tracking, bug-audit-workflow, csharp-style; tools gen-asmdef-matrix, validate-bug-ledger; skills find-bug, unity-csproj-sync.
