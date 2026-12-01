# Game build version

Ordinary Unity Build / Build And Run prepares the version automatically. The existing Demo/Full build commands are unchanged; they also pass through Unity's build callbacks.

Set the version in Player Settings > Version as three non-negative numbers (major.minor.patch).
- A new Git HEAD increments patch once; rebuilding that HEAD preserves it.
- Changing major or minor manually resets patch to 0 on the next build, even when HEAD changes.
- The initial baseline is 0.9.91. Without manual edits, the first build assigns 0.9.92.
- Failed build attempts retain the assigned identity, so retrying does not increment it again.

A persistent bottom-right label shows version, platform, short commit, and dirty when the build has uncommitted changes. In Editor Play Mode it shows current Player Settings version, platform, and Editor; commit metadata is captured only for player builds.

Keep ProjectSettings/GameBuildVersion.json with ProjectSettings/ProjectSettings.asset in version control to preserve the last version/commit mapping across checkouts. Build metadata in Assets/StreamingAssets/game-build-version.json is generated automatically and ignored by Git. Version-only settings changes and generated identity do not produce dirty markers; other working-tree changes do.

Git must be installed and the project must be inside a repository with a commit. Missing Git or an invalid numeric version stops the build with an explanatory error.

Run policy checks:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/GameVersionPolicy.Tests.ps1
```
