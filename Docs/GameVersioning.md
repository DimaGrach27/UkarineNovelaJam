# Game build version

Ordinary Unity Build / Build And Run prepares the version automatically. The existing Demo/Full build commands are unchanged; they also pass through Unity's build callbacks.

Set the version in Player Settings > Version as three non-negative numbers (major.minor.patch).
- A new Git HEAD increments patch once; rebuilding that HEAD preserves it.
- Changing major or minor manually resets patch to 0 on the next build, even when HEAD changes.
- The initial baseline is 0.9.91. Without manual edits, the first build assigns 0.9.92.
- Failed build attempts retain the assigned identity, so retrying does not increment it again.

A persistent bottom-right label shows version, platform, short commit, and dirty when the build has uncommitted changes. In Editor Play Mode it shows current Player Settings version, platform, and Editor; commit metadata is captured only for player builds.

Keep ProjectSettings/GameBuildVersion.json with ProjectSettings/ProjectSettings.asset in version control to preserve the last version/commit mapping across checkouts. Build metadata in Assets/StreamingAssets/game-build-version.json is generated automatically and ignored by Git. The entire ProjectSettings directory and generated build artifacts do not contribute to the dirty marker. ProjectSettings remains tracked by Git; this exclusion applies only to the in-game build label. Source and content changes still produce dirty markers.

Git must be installed and the project must be inside a repository with a commit. Missing Git or an invalid numeric version stops the build with an explanatory error.

Run policy checks:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/GameVersionPolicy.Tests.ps1
```

## Generated build files

- `Assets/AddressableAssetsData/<platform>/addressables_content_state.bin` and `.meta`: generated Addressables baseline for content updates. Ignored by Git; archive the state with published builds if using content-only updates.
- `Assets/AddressableAssetsData/link.xml` and `.meta`: generated linker preservation rules. Only this generated link.xml is ignored; authored linker files elsewhere remain tracked.
- `Assets/StreamingAssets/game-build-version.json` and `.meta`: generated identity packaged with the player.
- `Assets/StreamingAssets.meta`: generated folder metadata; currently contains only build identity. Other files under StreamingAssets remain tracked and affect dirty detection.
- `ProjectSettings/ProjectSettings.asset`: Unity player settings; the build changes bundleVersion. Remains tracked.
- `ProjectSettings/GameBuildVersion.json`: last assigned version/commit; remains tracked to preserve numbering across checkouts.

The dirty snapshot precedes identity/version writes. Version assignment still happens before the player build so Application.version and analytics match the displayed version. Assigning it after the build would leave the shipped Application.version at its old value.

Run Git integration checks against a temporary repository:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/GameBuildGit.Tests.ps1
```
