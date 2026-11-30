# Escape the Flooded Building: Final Game Development Roadmap

Mapping our current project state to the course's **7-Step Project Completion Process**.

---

## 📊 Process Progress Status

### 1. Stage Completion Timeline

```mermaid
flowchart LR
    subgraph P1 ["Phase 1: Completed"]
        direction LR
        S1["1. Ideation\nConcept & Mechanics\n(100% Done)"]
        S2["2. GDD\nDesign Doc & Roles\n(90% Done)"]
        S3["3. Prototype\nMidterm Core Loop\n(100% Done)"]
    end

    subgraph P2 ["Phase 2: Active Working Zone"]
        direction LR
        S4["4. Iteration\nAudio, Visuals & UI\n(60% - CURRENT)"]
    end

    subgraph P3 ["Phase 3: Final Delivery"]
        direction LR
        S5["5. Alpha Build\nPlayable Build & Bugs\n(Upcoming)"]
        S6["6. Final Build\nLighting & Performance\n(Upcoming)"]
        S7["7. Presentation\nExecutable, Video & Deck\n(Target)"]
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
    subgraph Step4 ["Step 4: Active Team Iterations"]
        M1["Member 1: Sokthearith (Lead)\nAudio Manager & Loop Flow"]
        M2["Member 2: David\nLevel Platforms & Materials"]
        M3["Member 3: Saoly \nWater VFX & Underwater Fog"]
        M4["Member 4: Chhunhour\nShark AI Polish & Helicopter"]
    end

    subgraph Step5 ["Step 5: Alpha Build"]
        Alpha["Internal Standalone Playable Build\nEnd-to-End Basement-to-Roof Playtest\nCollision & Bug Sweep"]
    end

    subgraph Step6 ["Step 6: Final Build"]
        Final["Production Polish\nURP Lighting Bake & Post-Processing\n60 FPS Performance Optimization"]
    end

    subgraph Step7 ["Step 7: Presentation & Delivery"]
        Pres["Final Release Package\n1. Standalone Executable Build\n2. 2-3 Min Gameplay Video Trailer\n3. Slide Deck & Updated GDD"]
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

## 🔍 Stage-by-Stage Gap Analysis

### Step 1: Ideation (Status: 100% Complete)
- **Team Formed:** Group 3 (in Mid-Term) (Sokthearith, Yeat David, Thang Saoly, Tiek Chhunhour).
- **Core Concept:** 3D vertical survival platformer (*Escape the Flooded Building*).
- **Core Loop:** Rising flood forces player up through 3 interior zones to a rescue helicopter on the roof while dodging drowning and an aggressive shark.

### Step 2: Game Design Document (GDD) (Status: 90% Complete)
- **Current State:** Documented in [README.md](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/README.md), [Escape_the_Flood_Unity_Project_Folder_Structure.md](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/docs/Escape_the_Flood_Unity_Project_Folder_Structure.md), and the team Google Doc.
- **Final Game Needs:**
  - Verify exact numbers against implementation: Shark bite damage (35 HP), Water rise speed (0.5 m/s), Breath depletion (10s), Jump height (2.8m).
  - Add Audio Specification section and final level map diagram.

### Step 3: Prototype (Status: 100% Complete - Midterm Milestone)
- **Current State:**
  - Integrated into [Main.unity](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scences/Main.unity).
  - Player controller with ground movement + 3D swimming ([PlayerMovement.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Player/PlayerMovement.cs)).
  - Flood simulation engine ([WaterBody.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Water/WaterBody.cs)).
  - Shark patrol & chase AI ([SharkAI.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Scripts/Enemy/SharkAI.cs)).
  - Rooftop victory trigger ([WinTrigger.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Rescue/WinTrigger.cs)).

### Step 4: Iteration (Status: ~60% Complete - Current Working Zone)
- **What is Done:**
  - Main Menu UI ([GameMenu.unity](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/UI/GameMenu.unity), [MainMenuController.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/UI/MainMenuController.cs)).
  - Player HUD ([PlayerHUD.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/UI/PlayerHUD.cs)) with Health, Breath, and Elapsed Timer.
  - Game Manager ([GameManager.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/GameCore/GameManager.cs)) with Pause, Game Over, and Victory states.
  - Scene Build Pipeline configured in [EditorBuildSettings.asset](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/ProjectSettings/EditorBuildSettings.asset) (Scene 0: `GameMenu`, Scene 1: `Main`).
- **Critical Gaps to Complete Step 4:**
  1. **Audio System (0% currently):** Currently zero `.wav` / `.mp3` / `.ogg` files in project. We need:
     - Ambient background (storm rain, thunder, water sloshing).
     - Player SFX (footsteps, jump, water plunge/swim, low-breath heartbeat/gasp).
     - Shark SFX (underwater threat rumble, bite crunch).
     - Helicopter SFX (rotor blades whirring on rooftop).
     - UI SFX (button clicks, victory chime).
  2. **Underwater Visual Immersion:**
     - Post-processing / URP Volume for underwater state (blue tint, underwater fog, screen vignette when breath < 25%).
     - Water splash particles on entry/exit.
  3. **Floating & Crumbling Obstacles:**
     - Simple physics or script to make crates/furniture bob up as the water rises.

### Step 5: Alpha Build (Status: Pending Step 4 Completion)
- **Goal:** Ship an internal playable standalone build for the whole team to test.
- **Tasks:**
  - Level route playtesting: run full playthrough from basement to rooftop to verify no jump is impossible.
  - Bug sweep: eliminate edge cases (e.g. getting stuck behind stairs, shark clipping through ceiling slabs, camera clipping outside exterior walls).
  - Generate standalone Linux x86_64 and Windows x86_64 builds.

### Step 6: Final Build (Status: Scheduled)
- **Goal:** Production polish and performance tuning.
- **Tasks:**
  - URP lighting bake / light probes and shadow optimization.
  - Material consistency across all 3 zones.
  - Responsive control feel (jump buffer, swim deceleration).
  - Stable 60 FPS across low-to-mid hardware.

### Step 7: Presentation (Status: Final Deliverable)
- **Deliverables Required:**
  1. **Standalone Build File:** Zipped release executable.
  2. **Gameplay Video Demo:** 2–3 minute edited gameplay video showcasing:
     - Start Menu -> Zone 1 Basement escape -> Zone 2 Shark evasion & swimming -> Zone 3 Attic climb -> Rooftop helicopter rescue & Victory screen.
  3. **Documentation Package:** Updated GDD, architecture diagrams, member contribution breakdown, and presentation slides.

---

## 👥 Member Role Deliverables for Final Game

| Member | Role | Next Key Focus for Final Game |
| :--- | :--- | :--- |
| **Mr. Kheng Sokthearith** | Game Core & Integration (Lead) | • Audio manager & Sound FX integration<br>• Scene transition polish & game loop restarts<br>• Standalone build testing |
| **Mr. Yeat David** | Environment & Platforms | • Zone 1-3 platforming difficulty calibration<br>• Furniture textures & lighting placement<br>• Collapsing rafters / floating platforms |
| **Mr. Thang Saoly (You)** | Water System & VFX | • Underwater camera post-processing (blue tint/fog)<br>• Bubble & splash particle FX<br>• Water level tuning per zone<br>• Floating furniture interaction script |
| **Mr. Tiek Chhunhour** | Enemy AI & Rescue | • Shark bite audio & attack animation polish<br>• Anti-clip boundary verification on upper floors<br>• Rescue helicopter model, rotor spin, and ladder FX |
