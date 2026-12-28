# Product Requirements Document (PRD): **GRID // LEGACY** — *TRON: Legacy* Light Cycle Battle Game

> **Reference:** *TRON: Legacy* (2010) — Light Cycle Arena Sequence (`https://youtu.be/VVzm8yyHCHE`)  
> **Target Repository:** `Achira621/ProjectT`  
> **Status:** Approved v1.1 (Unity PC + Free-Angle Analog Steering)  

---

## 1. Executive Summary & Vision

**GRID // LEGACY** is a high-speed, 3D vehicular arena combat PC game built in **Unity (C# / URP)**, faithfully recreating the iconic *TRON: Legacy* Light Cycle Battle. Players pilot sleek, glowing Light Cycles with **smooth free-angle analog steering** across a multi-tiered obsidian-and-glass digital arena, carving sweeping curves of lethal **Light Ribbons (Jetwalls)** while weaving at breakneck speeds to trap and "derez" rival riders.

### Core Design Pillars
1. **Fluid Analog Handling & High-Speed Flow:** Responsive free-angle steering with dynamic cycle banking/leaning, speed-sensitive turn radii, and drift/power-slide control—capturing the sweeping, cinematic curves of the 2010 film rather than rigid 90° grid snaps.
2. **Multi-Level Verticality:** The arena features elevated glass ramps, bridges, and drop-offs—allowing players to launch across gaps, cut off opponents from above, and weave between tiers.
3. **Unmistakable *TRON: Legacy* Aesthetic:** Deep obsidian reflective floors (URP planar/SSR reflections), razor-sharp HDR neon bloom, volumetric haze, physics-driven voxel-shatter "derez" explosions, and a driving synth-orchestral audio engine.
4. **Zero-Friction Loop:** Instant match restarts (`R` / Gamepad `Select`) and responsive 60–144+ FPS PC performance.

---

## 2. Target Platform & Tech Stack

- **Target Platform:** Standalone PC (Windows x64 primary, Linux/macOS compatible).
- **Engine:** **Unity 2022.3 LTS / Unity 6** with **Universal Render Pipeline (URP)** for high-contrast HDR Bloom, reflective dark-glass shaders, and GPU-instanced VFX.
- **Input:** Unity Input System supporting **Keyboard**, **Mouse/Analog Stick (Gamepad)**, and **Controller Rumble/Haptics**.
- **Target Performance:** Locked **60–144 FPS** on mid-range PC GPUs (e.g., GTX 1660 / RTX 3050+) with deterministic `FixedUpdate` (`60Hz` or `120Hz`) physics.

---

## 3. Core Gameplay Mechanics

### 3.1 Light Cycle Controls & Analog Physics
| Action | Keyboard | Gamepad (Xbox/PS) | Behavior |
| :--- | :--- | :--- | :--- |
| **Analog Steer** | `A` / `D` or `←` / `→` (smoothed ramp) | Left Stick (Full 360° analog curve) | Smooth continuous turning. Turn rate scales inversely with speed; cycle chassis and rider dynamically lean up to `42°` into turns. |
| **Accelerate / Cruise** | `W` / `↑` (or Auto-Throttle option) | `RT` / `R2` | Maintains high base combat speed (`~180 km/h` equivalent). |
| **Boost (Turbo)** | `Shift` / `Space` | `A` / `Cross` | Surges speed (+45%) and widens camera FOV while draining the **Energy Core** meter. |
| **Brake / Power-Slide** | `S` / `↓` | `LT` / `L2` | Tightens turn radius for sharp hairpins and tactical cut-offs, kicking out rear-wheel sparks. |
| **Light Ribbon Toggle** | `E` (or Mode-Configurable) | `RB` / `R1` | *(Tactical Mode)* Briefly disables ribbon extrusion for `1.5s` max to thread tight gaps. Standard mode keeps ribbon always active. |
| **Camera Toggle** | `C` | `Y` / `Triangle` | Cycles between **Dynamic Chase Cam**, **First-Person Visor**, and **Cinematic Orbit**. |
| **Quick Restart** | `R` | `Select` / `View` | Immediately resets the match after derez or round end. |

### 3.2 Continuous 3D Light Ribbon (Jetwall) System
- **Procedural Mesh Extrusion:** As the cycle moves, it extrudes a continuous, smooth 3D quad-strip ribbon mesh (`~1.8m` tall) behind its rear wheel along its curved trajectory.
- **Ribbon Persistence & Cleanup:** Ribbons remain active until the owning cycle is derezzed, at which point the ribbon flashes white and dissolves/shatters over `0.6s`, opening up the arena.
- **Grazing Mechanic:** Skimming within `1.2m` of an enemy's Light Ribbon without colliding triggers **Graze Sparks**, a crackling audio cue, and rapidly recharges the player's Boost Energy Core.

### 3.3 Multi-Level Arena & Verticality
- **Tier 0 (Main Grid Floor):** Vast `400m × 400m` obsidian-glass expanse with glowing cyan coordinate lines and outer containment walls.
- **Tier 1 (Elevated Glass Ramps & Bridges):** 4 symmetrical sloped ramps leading to interconnected upper catwalks and central cross-bridges.
- **Gap Jumps & Air Control:** Launching off broken bridges at Boost speed clears gaps cleanly; slight mid-air pitch/roll stabilization ensures smooth landings on Tier 0 or Tier 1.

### 3.4 Collision & "Derez" Mechanics
A cycle is **derezzed** (eliminated) upon colliding with:
1. Any active **Light Ribbon segment** (including its own, outside a small `1.5m` rear-wheel grace buffer so tight turns don't self-clip).
2. The outer **Arena Containment Wall** or structural pillar.
3. Another cycle's chassis (head-on collisions derez both; T-boning derezzes the striker).

**Derez Feedback:**
- Brief `80ms` hit-stop / `Time.timeScale` dip on player-involved crashes.
- Cycle and rider shatter into 150+ glowing HDR physics cubes (`Rigidbody` + emissive material) that bounce across the reflective floor.
- Sub-bass impact + crystalline shatter SFX + gamepad rumble.

---

## 4. Game Modes

| Mode | Description | Roster |
| :--- | :--- | :--- |
| **Team Grid Battle (Signature)** | Faithful recreation of the film's squad battle. Cyan vs. Orange across the multi-tier Grid. Last team with a surviving rider wins. | **4v4** or **5v5** |
| **Free-For-All (Survival)** | Every rider for themselves. Pure high-speed territory control. | **6–8 Cycles** |
| **1v1 Duel (Clu's Challenge)** | High-speed 1v1 on a tighter arena against an elite AI. | **1v1** |
| **Endless Gauntlet** | Solo player vs. escalating waves of AI Sentries; score based on eliminations and survival time. | **1 vs. Waves** |

---

## 5. AI & Opponent Design

- **Steering & Avoidance:** Multi-ray forward fan (`-60°` to `+60°`) + lateral whisker rays probing ribbon segments and arena walls, producing smooth analog steering inputs.
- **Offensive Cut-Offs:** High-tier AI accelerates alongside targets, boosts ahead, and carves a sweeping arc across the player's path.
- **Ramp Navigation:** AI evaluates upper-tier ramps when lower-tier ribbon density exceeds a threshold.
- **Difficulty Tiers:** `Recruit`, `Sentry`, `Clu-Elite`.

---

## 6. Visuals, Camera & Audio Direction

- **Color Palette:** Obsidian Black (`#05070A`), Midnight Slate (`#0B101B`), Electric Cyan (`#00F0FF`), Neon Amber-Orange (`#FF5500`), Pure White (`#FFFFFF`).
- **URP Post-Processing:** HDR Bloom (threshold `0.9`, intensity `1.4`), subtle Chromatic Aberration during Boost, Vignette on near-derez grazes, and ACES Filmic Tonemapping.
- **Dynamic Chase Cam:** Smoothly follows behind the cycle, banks slightly with turn lean, widens FOV (`68° -> 86°`) during Boost, and orbits in slow motion on Derez.
- **Audio:** Pitch-shifting dual-synth engine hum, tire/energy-arc hiss on tight turns, electric crackle on Grazes, sub-bass Derez shatter, and adaptive synthwave/orchestral pulse soundtrack.

---

## 7. Technical Architecture (Unity C#)

### Collision Optimization for Analog Ribbons
Because analog steering produces curved ribbons rather than axis-aligned grid lines, `RibbonCollisionManager` uses a **2D Spatial Hash Grid** (e.g., `8m × 8m` cells per vertical tier). Each ribbon segment `(p0, p1, tier)` is registered into the cells it overlaps. Every `FixedUpdate`, each cycle queries only its immediate 3×3 neighborhood of cells and performs fast **2D capsule/point-to-segment distance checks**—guaranteeing `O(1)` average collision cost even with thousands of ribbon segments.

---

## 8. Phased Roadmap

### Phase 1: Core Grid MVP (Current Scaffolding)
- [x] Unity URP project structure & `.gitignore`.
- [ ] `LightCycleController`: Free-angle analog steering, speed/boost/brake, dynamic lean.
- [ ] `LightRibbonGenerator`: Continuous 3D procedural ribbon mesh extrusion + spatial-hash segment registration.
- [ ] `RibbonCollisionManager`: Fast spatial-hash segment collision + self-clip grace buffer.
- [ ] `DerezVFXController`: Voxel-shatter physics explosion + ribbon dissolution.
- [ ] `LightCycleAI`: Raycast whisker avoidance + pursuit/cut-off steering.
- [ ] `ArenaCameraController`: Dynamic chase cam with FOV boost & turn banking.
- [ ] `GameManager`: 1v3 / 4v4 round loop, HUD, and instant `[R]` restart.

### Phase 2: *TRON: Legacy* Verticality & Audio
- [ ] Multi-level Arena prefab (Tier 0 + Tier 1 ramps, bridges, gap jumps).
- [ ] Grazing mechanic (near-miss sparks + boost recharge).
- [ ] Procedural/adaptive FMOD or Unity AudioMixer synth engine.

### Phase 3: Polish & Multiplayer
- [ ] Online Multiplayer (Netcode for GameObjects / Mirror).
- [ ] Custom Cycle & Suit skins (Flynn White, Rinzler Dual-Orange, Classic 1982).
- [ ] Replay viewer & photo mode.
