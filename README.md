# GRID // LEGACY — TRON: Legacy Light Cycle Battle (Unity PC)

A high-speed 3D vehicular arena combat PC game built in **Unity (URP + C#)** featuring **free-angle analog steering**, continuous 3D **Light Ribbon** extrusion, spatial-hash collision detection, voxel **Derez** explosions, and AI Sentry opponents.

See [PRD.md](PRD.md) for the full Product Requirements Document.

## Quick Start (Opening in Unity)

1. Open **Unity Hub** and click **Add > Add project from disk**.
2. Select this repository folder (`ProjectT`).
3. Open with **Unity 2022.3 LTS** (or Unity 6). Unity will automatically resolve URP, Input System, and TextMeshPro from `Packages/manifest.json`.
4. In the Unity Editor top menu bar, click:
   **`GRID // LEGACY > Create Playable Grid Scene`**
   This automatically generates `Assets/Prefabs/LightCycle.prefab`, `Assets/Scenes/GridArena.unity`, URP HDR Bloom, the multi-level Arena, HUD, and GameManager.
5. Press **Play**!

## Controls (Phase 1)
- **Steer (Analog):** `A` / `D` or `←` / `→` or Gamepad Left Stick
- **Boost:** `Shift` / `Space` or Gamepad `RT` / `A`
- **Brake / Tight Turn:** `S` / `↓` or Gamepad `LT`
- **Quick Restart:** `R`
