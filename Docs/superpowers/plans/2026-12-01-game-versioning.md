# Game versioning implementation plan

> Implement inline using executing-plans.

Goal: automatic Git-based versioning on ordinary Unity builds with a persistent version/platform label.
Architecture: pure version policy, Editor build callback, generated StreamingAssets metadata, runtime canvas.
Spec: Docs/superpowers/specs/2026-12-01-game-versioning-design.md

Constraints: keep existing build commands unchanged. Reset patch to zero when major/minor differs from previous build, even when HEAD changed. Same HEAD preserves version. Failed attempts retain assigned identity for retries.

- [x] Add executable C# policy tests via PowerShell Add-Type: new/same commit, manual major/minor reset with same/new commit, invalid version, initial build, overflow.
- [x] Implement Editor/GameVersionPolicy.cs and Editor/GameVersionBuildProcessor.cs. Persist mapping in tracked ProjectSettings/GameBuildVersion.json; embed metadata in ignored Assets/StreamingAssets/game-build-version.json. Detect dirty changes without counting generated files or version-only settings edits. Fail clearly if Git is unavailable.
- [x] Implement GlobalProject/GameVersionDisplay.cs: persistent canvas, readable platform, bottom-right label, no raycasts; runtime loads metadata with UnityWebRequest for StreamingAssets compatibility.
- [x] Run policy tests and compile against installed Unity assemblies; review callback and UI lifecycle. Report limits if live player build/visual inspection cannot run.

Review focus: manual reset precedence, failed-build retry, generated dirty changes, build without Git, duplicate overlays across scenes/play sessions.


Validation: 17 policy cases pass; new scripts compile against Unity 6000.6.4f1 assemblies with zero warnings/errors using a temporary .NET compile project. Independent review completed; saved pending asset changes before Git dirtiness capture. Full Unity player build and visual inspection were not run. Existing user Addressables changes were left untouched.

