# Debug Console Implementation Plan

> Execute inline using superpowers:executing-plans.

**Goal:** Expose the existing console from Canvas Debug and add polaroid film replenishment.
**Architecture:** A debug-only prefab component registers the command and opens the singleton. SaveService publishes film changes; CameraActionService updates its view.
**Tech Stack:** Unity 6000.6, C#, Unity UI, IngameDebugConsole.
**Spec:** ../specs/2026-12-01-debug-console-design.md

## Constraints and review focus

Reuse the installed plugin without editing vendor code. Preserve existing debug buttons.
Validate positive amounts and integer overflow. Refresh a camera previously disabled
at zero film. Avoid duplicate consoles. Unsubscribe and unregister on disposal.

## Tasks

- [x] Add DebugConsoleService with command registration, help and singleton fallback.
- [x] Add film-change notification and camera view subscription.
- [x] Add a serialized Open Console button and console prefab reference to Canvas Debug.
- [x] Verify compilation, prefab references and command edge cases; report any runtime checks unavailable.

## Verification results

- Roslyn compiled the complete Assembly-CSharp source set plus the new component against the project's Unity/plugin references: exit 0 (existing warnings remain).
- Nine isolated checks of the actual command and camera service source passed using lightweight Unity/save adapters: positive addition, zero/negative rejection, overflow, exact maximum, UI enabling, final-shot disabling, disposal and command removal. These do not test persistence or rendering in Unity.
- Serialized prefab IDs/references and preserved existing button callbacks checked; scoped git diff --check passed.
- Unity batch startup exited before compilation while editor processes were active. Play Mode visual interaction remains unverified.
