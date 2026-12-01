# Game versioning

## Intent
Automatically update the Unity game version during an ordinary player build and display build identity at the bottom of the screen in menus and gameplay.

## Requirements
- Use the ordinary Unity build lifecycle. Leave GameBuildCommands.cs and its Demo/Full commands unchanged.
- Compare the current Git HEAD with the commit recorded for the previous version. Increment the patch component once for a new commit; rebuilding the same commit preserves the version.
- Start from the existing PlayerSettings.bundleVersion (currently 0.9.91).
- Display version, readable runtime platform, and short Git commit in a persistent bottom-screen label. Mark builds with uncommitted source changes as dirty.
- Capture build metadata at build time; shipped games do not require Git.

## Approach
Proposed: a separate Unity build callback generates metadata and updates PlayerSettings.bundleVersion. A persistent runtime canvas displays that metadata across scene changes, without intercepting input.
Changing custom build commands would cover only those entry points and conflicts with the requested constraint. A commit-only identifier would be deterministic but would not increment the requested numeric game version.

## Implementation decisions
Persist the version/commit mapping in the project so it survives Editor restarts. Generated metadata must not itself cause a dirty marker. On the first build, treat an absent recorded commit as a new commit and increment the existing patch version. If Git metadata cannot be read, fail with a clear build error instead of publishing misleading identity. Keep the assigned version on failed build attempts so retrying the same commit reuses it.

## Validation
Check new-commit and same-commit behavior, build metadata generation, dirty-state filtering, and the persistent label in menus and gameplay where an executable Unity environment is available. Report any checks that cannot be run.

## Scope
No changes to existing build commands, analytics, saves, or release publishing. Bottom corner, typography, and inset follow existing UI conventions and are implementation choices.

## Approved addition
A manual change to major or minor resets patch to 0 on the next build, before commit comparison. That build remains at patch 0 even for a new commit. Existing build commands must stay unchanged.

Version state is tracked in ProjectSettings/GameBuildVersion.json, initially seeded with 0.9.91 and no commit. This also detects manual major/minor edits before the first build. Commit this state together with PlayerSettings after builds to share the mapping across checkouts. Generated StreamingAssets metadata is ignored.
