# Final Project Proposal — Game Design Document (GDD)

**Game Title:** Escape the Flooded Building  
**Institution:** Cambodia Academy of Digital Technology (CADT) — Institute of Digital Technology (IDT)  
**Course:** Game Development (Final Project — 40% of Final Grade)  
**Lecturer:** Dr. VA Hongly  
**Team:** Group 3  
**GitHub Repository:** https://github.com/Ryuo-chhi/Escape_The_Flood  
**Proposal Deadline:** December 6, 2026 (via [elearning.cadt.edu.kh](https://elearning.cadt.edu.kh/))  
**Final Submission Deadline:** December 23, 2026 | **Presentation:** December 24–25, 2026

> **Project Continuity Note:** Per course guidelines (FAQ Q5), this final project expands our Midterm prototype (*Escape the Flooded Building*) into a complete, polished 3D game by adding a full audio system, underwater visual effects and lighting polish, and refined enemy AI.

---

## Team Members & Roles

| Member | Course Role | Core Responsibilities |
| :--- | :--- | :--- |
| **Mr. Kheng Sokthearith** | **Leader** & Coder / Programmer | Coordinates tasks, deadlines, and lecturer check-ins; owns `GameManager`, player controller, orbit camera, audio manager integration, scene flow, and final build packaging. |
| **Mr. Yeat David** | **Designer** | Owns 3D interior level design (Zones 1–3), furniture platforming routes, textures/materials, lighting mood, and visual consistency. |
| **Mr. Thang Saoly** | **Coder / Programmer** & VFX | Owns rising flood simulation (`WaterBody`, `IWaterSubmergible`), underwater post-processing (fog/tint/vignette), splash & bubble particle VFX, and documentation. |
| **Mr. Tiek Chhunhour** | **Coder / Programmer**, Animation & Tester | Owns autonomous `SharkAI` state machine and obstacle avoidance, procedural tail animation, rooftop rescue zone (`WinTrigger`), and QA playtesting. |

---

## 1. Game Overview

- **Title:** Escape the Flooded Building
- **Genre:** 3D Vertical Survival Platformer
- **Target Audience:** Casual and action-platformer PC players (ages 12+) who enjoy tense, short-session survival challenges.
- **Game Goal:** Climb from the flooded basement of a 3-story residential building to the rooftop rescue zone before the continuously rising floodwater drowns the player or the patrolling shark eliminates them.

---

## 2. Story & Setting

A severe storm triggers a flash flood that breaches a nearby river, bursting open the basement doors of a multi-story house. Floodwaters rapidly fill the interior from the ground floor upward, carrying an aggressive shark inside. Trapped with no ground exit, the homeowner must leap across interior furniture, staircases, and attic structures to reach the rooftop rescue point.

- **Zone 1 — Basement & Foyer:** Wide, sturdy platforms (sofas, tables, stairs) with slow water rise to teach jumping and basic swimming.
- **Zone 2 — Living & Dining Rooms:** Narrower vertical routes where submerged areas introduce breath management and the patrolling shark hazard.
- **Zone 3 — Attic & Rooftop:** Tight platforming under high flood pressure leading to the rooftop finish pad.

---

## 3. Core Gameplay

### Player Abilities & Interactions
- **Ground Movement & Jumping:** Camera-relative 3D movement (`WASD` / Left Stick) and vertical jumping (`Space`) across household furniture and stairs.
- **3D Swimming:** Automatic swim mode when entering water (`Space` to ascend, `Left Ctrl` / `C` to dive) with procedural body tilt and stroke motion.
- **Vitals Management (HUD):**
  - **Health (`100 HP`):** Reduced by shark bites (`-25 HP` per hit) or continuous drowning damage once breath reaches `0%`.
  - **Breath (`100%`):** Depletes while the player's head is below the water surface and recovers upon surfacing.

### Enemies & Obstacles
- **Rising Floodwater (`WaterBody`):** Continuously rises along the Y-axis while keeping its volume anchored to the building floor, permanently shrinking safe dry space.
- **Predator Shark (`SharkAI`):** Swims inside the flooded perimeter, patrols submerged rooms, detects the player in shallow or deep water, chases, and executes pass-through bite attacks.
- **Vertical Interior Obstacles:** Multi-level furniture, narrow ledges, and stairwell gaps requiring accurate timing and camera control.

### Win & Lose Conditions
- **Win Condition:** Reach the rooftop and enter the rescue trigger (`WinTrigger` / Finish Pad).
- **Lose Conditions:** Player health reaches `0` from either **drowning** (breath depleted to `0%` underwater) or **shark attacks**.

---

## 4. Gameplay Flow

```mermaid
flowchart LR
    Menu["Main Menu\n(GameMenu.unity)\nStart / Quit"] --> Play["Gameplay\n(Main.unity)\nPlaying + HUD"]
    Play <--> Pause["Pause Menu\n(ESC)\nResume / Restart / Menu"]
    Play -->|Reach Rooftop Trigger| Win["Victory Screen\nClear Time + Replay / Menu"]
    Play -->|HP = 0: Drowned or Bitten| Lose["Game Over Screen\nCause + Retry / Menu"]
    Win --> Menu
    Lose --> Play
    Lose --> Menu
```

---

## 5. Art Direction

- **Visual Style:** Stylized **Low-Poly / Cartoon 3D** built on Unity URP for clean readability, strong color contrast between dry interiors and rising blue water, and smooth performance.
- **Visual Polish Planned for Final Release:**
  - **Underwater Post-Processing:** URP Volume switching dynamically when the camera submerges (underwater blue tint, depth fog, and low-breath red screen vignette).
  - **Water & Surface VFX:** Entry/exit water splash particles, underwater rising bubbles, and refined `CartoonWater` shader readability.
  - **Lighting & Mood:** Improved interior vs. storm-lit rooftop contrast to visually guide the player upward.
- **Key Assets List (Legal / Free Assets & Original Creations):**
  - *LowPolyInteriorsFree* (Unity Asset Store — free) — Building structure, stairs, and household furniture.
  - *Male3* (free character pack) — Playable homeowner character model (`Player Variant.prefab`).
  - *Alstra Infinite — Fish PolyPack* (free) & custom `SharkV1.fbx` — Shark enemy model (`Shark_Root.prefab`).
  - *Original Shaders & Prefabs* — `CartoonWater.shadergraph`, `SharkSwimShader.shadergraph`, `Simple Cartoon Water.prefab`, `Finish Pad.prefab`, and custom HUD/Menu UI.

---

## 6. Audio

- **Music & Ambience Style:** Tense atmospheric soundscape combining continuous storm ambience (rain and distant thunder) with rising rushing-water audio that intensifies as the flood climbs.
- **Required Sound Effects (SFX):** *(All audio will use legal royalty-free libraries or credited AI-generated SFX per FAQ Q3.)*

| Category | Sound Asset | Trigger / Behavior |
| :--- | :--- | :--- |
| **Ambience** | Storm Rain & Thunder Loop | Continuous background atmosphere in `Main.unity` |
| **Ambience** | Rising Water / Underwater Muffle | Scales with water proximity; muffled filter when submerged |
| **Player** | Footsteps & Jump | Triggered on dry ground locomotion and jump takeoff |
| **Player** | Water Plunge & Swim Strokes | Triggered on `OnEnterWater` and underwater movement |
| **Player** | Low-Breath Heartbeat & Gasp | Heartbeat loop when breath `< 25%`; gasp upon surfacing |
| **Enemy** | Shark Threat Cue & Bite Crunch | Low tension cue during `Chase`; bite impact on player damage |
| **Rescue / UI** | Rooftop Helicopter Rotor & UI Clicks | 3D spatial rotor audio near roof; crisp button/victory/game-over cues |

---

## 7. Technical Requirements

- **Engine:** Unity 6 (`6000.3.8f1` LTS) — 3D Universal Render Pipeline (URP)
- **Input:** Unity New Input System (`com.unity.inputsystem`)
- **Target Platform:** PC Standalone (Windows `.exe` and macOS `.app` / Linux)
- **Controls:**

| Action | Keyboard & Mouse | Gamepad |
| :--- | :--- | :--- |
| Move / Swim Direction | `W`, `A`, `S`, `D` | Left Stick |
| Jump / Swim Up (Ascend) | `Space` | South Button (`A` / Cross) |
| Dive (Descend in Water) | `Left Ctrl` / `C` | Right Trigger / `B` |
| Camera Orbit / Look | Mouse Movement | Right Stick |
| Pause / Resume | `Esc` | Start / Options |

- **Key Scripts (`Assets/Project/Scripts/`):**
  - `GameCore/GameManager.cs` — Game state machine (`Playing`, `Paused`, `GameOver`, `Victory`), elapsed timer, UI panels, and scene transitions.
  - `Player/PlayerMovement.cs`, `ThirdPersonCamera.cs` — Ground/swim physics, health & breath vitals, and orbit camera.
  - `Water/WaterBody.cs`, `IWaterSubmergible.cs` — Rising water volume, bottom floor anchoring, wave oscillation, perimeter bounds, and submerge triggers.
  - `Enemy/SharkAI.cs`, `SharkTailWave.cs`, `Enemy/Modules/*` — Modular predator AI (sensor, water navigation, obstacle avoidance, locomotion, tail animation).
  - `UI/MainMenuController.cs`, `PlayerHUD.cs` — Menu flow and real-time Health/Breath/Timer HUD.
  - `Rescue/WinTrigger.cs` — Rooftop victory detection.
  - *(New for Final)* `Audio/AudioManager.cs` & `Water/UnderwaterVisualController.cs` — Centralized audio playback and camera submersion post-processing/VFX.

---

## 8. Scope & Bonus Feature

### Project Scope
- **Scenes (Minimum 2 Required — Met):**
  1. `Assets/Project/Scenes/GameMenu.unity` — Main Menu scene (Build Index `0`).
  2. `Assets/Project/Scenes/Main.unity` — Complete 3-zone vertical gameplay level (Build Index `1`).
- **Midterm Baseline (Already Functional):** Playable basement-to-roof level, 3D walking/jumping/swimming, health & breath HUD, rising water simulation, Shark patrol/chase/bite AI, Pause/Victory/Game Over screens.
- **Final Release Upgrades (Committed Scope):**
  1. **Full Audio System:** Complete storm/water ambience, player/water/shark/helicopter SFX, and UI audio feedback.
  2. **Underwater Visuals & Polish:** Dynamic URP underwater blue fog/tint volume, low-breath vignette, water splash/bubble particles, lighting mood pass, and control feel tuning.
  3. **Shark AI Polish & Bug Sweep:** Refined navigation, attack timing, and full playtest across Windows & macOS builds.
- **Requirements Compliance:** 100% academic-appropriate content; legal/free assets only; no real-money or chance-based mechanics.

### Bonus Feature (Extra Credit — Gameplay)
- **AI and NPC Behavior (`SharkAI`):** Autonomous 3-state predator (`Patrol`, `Chase`, `Attack`) featuring a modular 3-layer anti-clipping and obstacle avoidance system (shrunk safe volume bounds, floor/ceiling slab clamping, and look-ahead SphereCast/Raycast steering) plus line-of-sight detection and pass-through bite attacks synchronized with procedural tail-wave animation.

---

## Development Timeline & Actual Milestones (Dec 2 – Dec 25, 2026)

| Date Window | Milestone Focus | Key Deliverables & Team Check-In |
| :--- | :--- | :--- |
| **Dec 2 – Dec 6 (Current)** | Proposal & Audio Setup | Submit Final Proposal (GDD) by **Sun, Dec 6, 2026** via [elearning.cadt.edu.kh](https://elearning.cadt.edu.kh/); source legal SFX/ambience; scaffold `AudioManager.cs`. |
| **Dec 7 – Dec 13** | Iteration — Audio, Underwater VFX, Lighting & AI | Hook up all gameplay/UI SFX; implement `UnderwaterVisualController.cs` (URP blue fog/tint/low-breath vignette) & splash/bubble particles; refine lighting mood, `SharkAI` polish, and water rise pacing. |
| **Dec 14 – Dec 17** | Alpha Build & Bug Sweep | Cut internal Alpha standalone build; full basement-to-roof playtests; fix collision, camera, shark, and UI/restart edge cases. |
| **Dec 18 – Dec 20** | Final Build Polish & Packaging | Performance check, control feel tuning, material consistency across Zones 1–3, and package Windows (`.exe`) & macOS (`.app`) / Linux executables. |
| **Dec 21 – Dec 23** | Final Submission Prep (**Due Dec 23**) | Update `README.md`, record 2–3 min gameplay demo video, finalize 12-min slides, and submit Slide Deck (PDF/URL + demo video), GitHub URL, and compiled build. |
| **Dec 24 – Dec 25, 2026** | **Final Presentation** | 7-minute team presentation + live/recorded demo + 5-minute Q&A. |
