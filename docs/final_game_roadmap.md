# Escape the Flooded Building: Final Game Development Roadmap

Mapping our current project state and weekly milestones from the [Final Project Proposal (GDD)](./FINAL_PROJECT_PROPOSAL.md) to the course's **7-Step Project Completion Process**.

- **Course:** Game Development (Final Project — 40% of Final Grade) | **Lecturer:** Dr. VA Hongly
- **Team:** Group 3 (CADT — IDT) | **Engine:** Unity 6 (`6000.3.8f1` LTS — URP)
- **Repository:** https://github.com/Ryuo-chhi/Escape_The_Flood
- **Proposal Deadline:** December 6, 2026 (via [elearning.cadt.edu.kh](https://elearning.cadt.edu.kh/))
- **Final Submission Deadline:** December 23, 2026 | **Final Presentation:** December 24–25, 2026

---

## 📊 Process Progress Status

### 1. Stage Completion Timeline

```mermaid
flowchart LR
    subgraph P1 ["Phase 1: Completed"]
        direction LR
        S1["1. Ideation\nConcept & Mechanics\n(100% Done)"]
        S2["2. GDD / Proposal\nFinal Proposal & Scope\n(Ready — Due Dec 6)"]
        S3["3. Prototype\nMidterm Core Loop\n(100% Done)"]
    end

    subgraph P2 ["Phase 2: Active Working Zone (Dec 2–13)"]
        direction LR
        S4["4. Iteration\nAudio, VFX, Lighting & AI\n(In Progress - CURRENT)"]
    end

    subgraph P3 ["Phase 3: Final Delivery (Dec 14–25)"]
        direction LR
        S5["5. Alpha Build\nPlaytest & Bug Sweep\n(Dec 14–17)"]
        S6["6. Final Build\nPolish & Packaging\n(Dec 18–23)"]
        S7["7. Presentation\nSubmission & Demo\n(Dec 23–25)"]
    end

    S1 --> S2 --> S3 --> S4 --> S5 --> S6 --> S7

    classDef done fill:#2e7d32,stroke:#1b5e20,stroke-width:2px,color:#ffffff;
    classDef active fill:#e65100,stroke:#bf360c,stroke-width:3px,color:#ffffff;
    classDef future fill:#37474f,stroke:#263238,stroke-width:2px,color:#cfd8dc;
    classDef target fill:#4a148c,stroke:#311b92,stroke-width:3px,color:#ffffff;

    class S1,S2,S3 done;
    class S4 active;
    class S5,S6 future;
    class S7 target;
```

---

### 2. Team Workstreams to Delivery

```mermaid
flowchart TD
    subgraph Step4 ["Step 4: Active Team Iterations (Dec 2–13)"]
        M1["Kheng Sokthearith (Leader / Coder)\nAudioManager, Player/Camera & Scene Flow"]
        M2["Yeat David (Designer)\nZones 1–3 Layout, Materials & Lighting Mood"]
        M3["Thang Saoly (Coder / VFX)\nWaterBody, Underwater URP Volume & Particles"]
        M4["Tiek Chhunhour (Coder / Anim / QA)\nSharkAI Polish, Tail Anim & WinTrigger QA"]
    end

    subgraph Step5 ["Step 5: Alpha Build (Dec 14–17)"]
        Alpha["Internal Standalone Playable Build\nEnd-to-End Basement-to-Roof Playtest\nCollision, Camera & UI Bug Sweep"]
    end

    subgraph Step6 ["Step 6: Final Build (Dec 18–23)"]
        Final["Production Polish & Packaging\nPerformance Check & Control Tuning\nWindows (.exe) & macOS (.app) / Linux Builds"]
    end

    subgraph Step7 ["Step 7: Submission & Presentation (Dec 23–25)"]
        Pres["Final Release Package\n1. Compiled Standalone Build & GitHub Repo\n2. Gameplay Demo Video & Updated README\n3. 12-Min Presentation (7m Pitch + Demo + 5m Q&A)"]
    end

    M1 --> Alpha
    M2 --> Alpha
    M3 --> Alpha
    M4 --> Alpha

    Alpha --> Final --> Pres

    classDef team fill:#1565c0,stroke:#0d47a1,stroke-width:2px,color:#ffffff;
    classDef alpha fill:#f57c00,stroke:#e65100,stroke-width:2px,color:#ffffff;
    classDef final fill:#2e7d32,stroke:#1b5e20,stroke-width:2px,color:#ffffff;
    classDef pres fill:#6a1b9a,stroke:#4a148c,stroke-width:3px,color:#ffffff;

    class M1,M2,M3,M4 team;
    class Alpha alpha;
    class Final final;
    class Pres pres;
```

---

## 📅 Actual Milestones Schedule (Dec 2 – Dec 25, 2026)

| Date Window | Process Step | Milestone Focus | Key Deliverables & Team Check-In |
| :--- | :--- | :--- | :--- |
| **Dec 2 – Dec 6 (Current)** | Step 2 & Step 4 | Proposal & Audio Setup | Submit [Final Project Proposal (GDD)](./FINAL_PROJECT_PROPOSAL.md) by **Sun, Dec 6, 2026** via [elearning.cadt.edu.kh](https://elearning.cadt.edu.kh/); source legal/royalty-free SFX & ambience; scaffold `AudioManager.cs`. |
| **Dec 7 – Dec 13** | Step 4 | Iteration — Audio, Underwater VFX, Lighting & AI | Hook up all gameplay/UI SFX; implement `UnderwaterVisualController.cs` (URP blue fog/tint/low-breath vignette) & splash/bubble particles; refine interior-to-rooftop lighting mood, `SharkAI` polish, and water rise speed. |
| **Dec 14 – Dec 17** | Step 5 | Alpha Build & Bug Sweep | Cut internal Alpha standalone build; full basement-to-roof playtests; fix collision, camera, shark, and UI/restart edge cases. |
| **Dec 18 – Dec 20** | Step 6 | Final Build Polish & Packaging | Performance check, control feel tuning, material consistency across Zones 1–3, and package Windows (`.exe`) & macOS (`.app`) / Linux executables. |
| **Dec 21 – Dec 23** | Step 6 & Step 7 | Final Packaging & **Submission (Due Dec 23)** | Update `README.md`, record 2–3 min gameplay demo video, finalize 12-min slides, and submit Slide Deck (PDF/URL + demo video), GitHub URL, and compiled standalone build. |
| **Dec 24 – Dec 25, 2026** | Step 7 | **Final Presentation** | 7-minute team presentation + live/recorded gameplay demo + 5-minute Q&A. |

---

## 🔍 Stage-by-Stage Gap Analysis

### Step 1: Ideation (Status: 100% Complete)
- **Team Formed:** Group 3 (Mr. Kheng Sokthearith, Mr. Yeat David, Mr. Thang Saoly, Mr. Tiek Chhunhour).
- **Core Concept:** 3D vertical survival platformer (*Escape the Flooded Building*) in stylized Low-Poly / Cartoon 3D (Unity URP).
- **Core Loop:** Rising floodwater forces the homeowner up through 3 interior zones (**Zone 1:** Basement & Foyer, **Zone 2:** Living & Dining Rooms, **Zone 3:** Attic & Rooftop) to the rooftop rescue trigger (`WinTrigger` / Finish Pad) while managing health (`100 HP`), breath (`100%`), and evading a patrolling predator shark (`-25 HP` per bite).

### Step 2: Game Design Document / Final Proposal (Status: Ready — Due Dec 6, 2026)
- **Submission Deadline:** **December 6, 2026** via [elearning.cadt.edu.kh](https://elearning.cadt.edu.kh/).
- **Current State:** Finalized in [FINAL_PROJECT_PROPOSAL.md](./FINAL_PROJECT_PROPOSAL.md), supported by [README.md](../README.md) and [Escape_the_Flood_Unity_Project_Folder_Structure.md](./Escape_the_Flood_Unity_Project_Folder_Structure.md).
- **Documented Specifications:**
  - Full team role assignments, 3-zone story/setting, core gameplay & controls (Keyboard/Mouse + Gamepad), Mermaid gameplay flow diagram, art direction & legal/free asset attribution, complete audio table, technical script architecture, committed final scope, **Extra Credit Bonus Feature** (`SharkAI`), and weekly milestones.

### Step 3: Prototype (Status: 100% Complete — Midterm Baseline)
- **Current State:**
  - Playable 3-zone vertical level integrated into [Main.unity](../Assets/Project/Scenes/Main.unity) with Main Menu in [GameMenu.unity](../Assets/Project/Scenes/GameMenu.unity).
  - Ground movement, jumping, 3D swimming, and orbit camera ([PlayerMovement.cs](../Assets/Project/Scripts/Player/PlayerMovement.cs), [ThirdPersonCamera.cs](../Assets/Project/Scripts/Player/ThirdPersonCamera.cs)).
  - Rising flood simulation with floor anchoring, wave oscillation, and submerge triggers ([WaterBody.cs](../Assets/Project/Scripts/Water/WaterBody.cs), [IWaterSubmergible.cs](../Assets/Project/Scripts/Water/IWaterSubmergible.cs)).
  - Modular autonomous predator AI (`Patrol`, `Chase`, `Attack`) with 3-layer anti-clipping/obstacle avoidance and procedural tail wave ([SharkAI.cs](../Assets/Project/Scripts/Enemy/SharkAI.cs), [SharkTailWave.cs](../Assets/Project/Scripts/Enemy/SharkTailWave.cs), `Assets/Project/Scripts/Enemy/Modules/*`).
  - Rooftop victory trigger ([WinTrigger.cs](../Assets/Project/Scripts/Rescue/WinTrigger.cs)).

### Step 4: Iteration (Status: In Progress — Dec 2–13 Active Working Zone)
- **What is Already Done:**
  - Main Menu UI ([GameMenu.unity](../Assets/Project/Scenes/GameMenu.unity), [MainMenuController.cs](../Assets/Project/Scripts/UI/MainMenuController.cs)).
  - Real-time Player HUD ([PlayerHUD.cs](../Assets/Project/Scripts/UI/PlayerHUD.cs)) with Health, Breath, and Elapsed Timer.
  - Game state machine ([GameManager.cs](../Assets/Project/Scripts/GameCore/GameManager.cs)) handling `Playing`, `Paused` (`Esc`), `GameOver`, and `Victory` states.
  - Scene Build Pipeline configured in [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset) (Index `0`: `GameMenu.unity`, Index `1`: `Main.unity`).
- **Committed Scope Upgrades to Complete Step 4:**
  1. **Full Audio System (`Assets/Project/Scripts/Audio/AudioManager.cs`):**
     - Source legal royalty-free or credited AI-generated audio assets (per course FAQ Q3).
     - **Ambience:** Storm rain & thunder loop; rising water proximity audio with underwater muffle filter.
     - **Player SFX:** Dry footsteps & jump takeoff; water plunge (`OnEnterWater`) & swim strokes; low-breath heartbeat loop (`< 25%` breath) & surfacing gasp.
     - **Enemy SFX:** Shark low tension threat cue during `Chase`; bite crunch impact on player damage.
     - **Rescue / UI SFX:** 3D spatial rooftop helicopter rotor audio near the roof; crisp UI button, victory, and game-over cues.
  2. **Underwater Visuals & Lighting Polish (`Assets/Project/Scripts/Water/UnderwaterVisualController.cs`):**
     - Dynamic URP Volume switching when the camera submerges (underwater blue tint, depth fog, and low-breath red screen vignette).
     - Entry/exit water splash particles, underwater rising bubbles, and refined `CartoonWater` shader readability.
     - Interior-to-rooftop lighting mood pass (contrasting dark flooded interiors with the storm-lit rooftop to guide the player upward).
  3. **Shark AI Polish & Difficulty Balance (Bonus Feature):**
     - Tune `SharkAI` navigation, line-of-sight detection, pass-through bite attack timing, and procedural tail-wave animation synchronization.
     - Balance water rise speed and platforming spacing across Zones 1–3.

### Step 5: Alpha Build (Status: Scheduled — Dec 14–17)
- **Goal:** Ship an internal playable standalone build for full team QA playtesting.
- **Tasks:**
  - End-to-end basement-to-rooftop playtesting to verify all platforming routes, breath pacing, and shark encounters are fair and completable.
  - Bug sweep: eliminate collision traps (stairs/furniture), shark clipping edge cases, camera wall clipping, and UI/restart state bugs.
  - Cut internal standalone builds for Windows (`.exe`) and macOS (`.app`) / Linux.

### Step 6: Final Build (Status: Scheduled — Dec 18–23)
- **Goal:** Production polish, performance validation, and release packaging.
- **Tasks:**
  - Performance check and URP lighting/shadow optimization for smooth gameplay on target PC hardware.
  - Control feel tuning (jump responsiveness, swim transitions, orbit camera feel) and material consistency across Zones 1–3.
  - Package final Windows (`.exe`) and macOS (`.app`) / Linux standalone executables.
  - Update [README.md](../README.md) with final build instructions, controls, credits, and asset attributions.

### Step 7: Presentation & Submission (Status: Target — Dec 23–25, 2026)
- **Final Submission (December 23, 2026):**
  1. **Compiled Standalone Build:** Zipped release executable(s) ready to run.
  2. **GitHub Repository:** Clean final commit with updated `README.md` and `docs/`.
  3. **Slide Deck (PDF/URL) & Gameplay Demo Video:** Recorded gameplay walkthrough showcasing Start Menu → Zone 1 Basement escape → Zone 2 Swimming & Shark evasion (Bonus Feature) → Zone 3 Attic climb → Rooftop Finish Pad & Victory screen.
- **Final Presentation (December 24–25, 2026):**
  - **12-Minute Session:** 7-minute team presentation + live/recorded gameplay demo + 5-minute Q&A.

---

## ⭐ Bonus Feature Track (Extra Credit — Gameplay)

- **AI and NPC Behavior (`SharkAI`):** Autonomous 3-state predator (`Patrol`, `Chase`, `Attack`) featuring a modular 3-layer anti-clipping and obstacle avoidance system (shrunk safe volume bounds, floor/ceiling slab clamping, and look-ahead SphereCast/Raycast steering), line-of-sight detection, and pass-through bite attacks synchronized with procedural tail-wave animation.

---

## 👥 Member Role Deliverables for Final Game

| Member | Course Role | Final Release Deliverables |
| :--- | :--- | :--- |
| **Mr. Kheng Sokthearith** | **Leader** & Coder / Programmer | • Coordinate tasks, deadlines, and weekly lecturer check-ins<br>• Build and integrate `AudioManager.cs` (ambience, player/enemy/rescue/UI SFX)<br>• Polish `GameManager`, player controller, orbit camera, and scene flow<br>• Package final Windows & macOS / Linux standalone builds |
| **Mr. Yeat David** | **Designer** | • Finalize 3D interior level design & furniture platforming routes (Zones 1–3)<br>• Ensure texture/material consistency across all floors<br>• Execute interior-to-rooftop lighting mood pass to guide vertical progression |
| **Mr. Thang Saoly** | **Coder / Programmer** & VFX | • Tune rising flood simulation (`WaterBody`, `IWaterSubmergible`) and water rise speed<br>• Implement `UnderwaterVisualController.cs` (URP blue tint, depth fog, low-breath vignette)<br>• Add water entry/exit splash & underwater bubble particles; refine `CartoonWater` shader<br>• Maintain GDD, roadmap, and final `README.md` documentation |
| **Mr. Tiek Chhunhour** | **Coder / Programmer**, Animation & Tester | • Polish autonomous `SharkAI` state machine, 3-layer obstacle avoidance, and attack timing<br>• Refine procedural tail animation (`SharkTailWave`, `SharkTailAnimator`)<br>• Verify rooftop rescue zone (`WinTrigger` / `Finish Pad`) & 3D rotor audio trigger<br>• Lead Dec 14–17 Alpha QA playtesting and collision/camera bug sweep |
