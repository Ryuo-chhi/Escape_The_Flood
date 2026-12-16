**ESCAPE THE FLOODED BUILDING**

**Final Game Design & Technical Specification Document (GDD)**

> **Note:** Initial working specification (Draft v1.0) for the Final Game phase. Subject to iterative updates as features, platform calibration, and audio integration progress.

### Project Information

- **Course / Milestone:** Final Game Project Submission
- **Development Team:** Group 3
- **Genre:** 3D Vertical Survival Platformer
- **Target Platform:** PC (Windows / Linux Standalone)
- **Engine & Version:** Unity 6 (6000.3.8f1) LTS — Universal Render Pipeline (URP)
- **Input System:** Unity New Input System (com.unity.inputsystem)
- **Git Repository:** Ryuo-chhi/Escape\_The\_Flood

## Development Team & Role Allocation

| Team Member | Primary Responsibility | Delivered & Owned Modules |
| --- | --- | --- |
| **Mr. Kheng Sokthearith** | **Lead / Game Core & Integration** | • `GameManager.cs` (state flow: Playing, Paused, GameOver, Victory) • `PlayerMovement.cs` ground locomotion, jumping, and input binding • Camera systems (`ThirdPersonCamera.cs`, [`SimpleFollowCamera.cs`](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Player/SimpleFollowCamera.cs)) • Scene integration and build pipeline |
| **Mr. Yeat David** | **Environment & Level Platforms** | • Multi-zone interior building architecture (Zone1, Zone2, Zone3) • Furniture 3D models, textures, materials, and colliders • Vertical climbing routes, stairs, and jumping platforms • Attic rafters and environmental obstacle placement |
| **Mr. Thang Saoly** | **Water System & Visual Simulation** | • WaterBody.cs continuous rising flood simulation engine• IWaterSubmergible.cs interface contract • Dynamic mesh anchoring (bottom pinned to floorY) • Spatial queries (IsPositionUnderwater, GetWaterBounds) • Underwater camera post-processing and particle effects |
| **Mr. Tiek Chhunhour** | **Enemy AI & Rescue System** | • SharkAI.cs autonomous state machine (Patrol, Chase, Attack) • 3-layer anti-clipping & obstacle avoidance system • SharkTailWave.cs procedural swimming animation • Rooftop helicopter model and WinTrigger.cs victory sequence |

## 1. Executive Summary & Core Gameplay Loop

### High Concept

**Escape the Flooded Building** is a high-tension 3D vertical survival platformer. Players assume the role of a homeowner trapped inside a multi-story residential building during an extreme flash flood. As floodwater rises, submerging room after room and carrying a predatory shark into the lower levels, the player must climb unstable furniture, navigate floating obstacles, and manage underwater breath limits to reach the rooftop rescue helicopter.

### Core Gameplay Loop

1. **Ascend Vertically:** Traverse from the basement floor upward across furniture, shelves, stairs, and rafters.
1. **Survive the Flood:** Outrun the rising water level; manage the breath gauge whenever forced into the water to reach higher ledges.
1. **Evade the Apex Hazard:** Avoid or break line-of-sight with the patrolling shark when navigating submerged rooms.
1. **Achieve Extraction:** Reach the rooftop landing zone and make physical contact with the helicopter rescue trigger.

### Win & Lose Conditions

- **Win Condition:** Player reaches the rooftop and collides with the helicopter rescue trigger volume (WinTrigger), activating the victory screen.
- **Lose Conditions:**
    - **Asphyxiation (Drowning):** Breath meter reaches 0% while submerged underwater, causing rapid continuous drowning damage until health reaches 0.
    - **Shark Fatality:** Shark successfully executes bite attacks (25 HP per bite) reducing player health from 100 to 0.


## 2. Storyline, Setting & Zone Progression

### Narrative Context

A torrential storm causes a nearby river to breach its banks. Within minutes, flash floodwaters burst through the basement doors of a 3-story residential home. Cut off from ground exits and without power, the homeowner's only hope is emergency aerial extraction signaled on the roof.

| **Zone** | **Location / Name** | **Key Characteristics & Hazards** |
| --- | --- | --- |
| Zone 1 | Basement & Foyer (Tutorial & Introduction) | • Sturdy starting platforms (wide sofas, heavy workbenches, concrete stairs)• Slow initial flood rise (0.35 m/s) allowing players to learn controls• Safe introduction to jumping and basic swim ascension |
| Zone 2 | Living Room & Dining Hall (Hazard Zone) | • Patrolling shark enters through broken lower windows/doors• Floating dining chairs, drifting tables, and tilting storage units• Required swimming sections forcing breath timer management |
| Zone 3 | Attic to Rooftop (High Tension) | • Fast water rise velocity (0.6 - 0.75 m/s)• Narrow rafters, swinging chandeliers, crumbling wooden floorboards• High-precision platforming; falling means long drops into rising deep water |
| Finish | Rooftop & Helicopter | • Rescue finish trigger |


## 3. Character Mechanics & Vitals System

### Locomotion & Physics

- **Ground Movement:** Camera-relative directional movement using Unity's New Input System. Speed: 6.5 m/s.
- **Vertical Jump:** Single-frame vertical impulse resulting in a 2.8 m peak jump height, scaled for a double-sized character mesh.
- **3D Swimming:**
    - Seamless transition upon entering water volume (swimTriggerDepth = 0.3 m).
    - Omnidirectional horizontal swimming with camera pitch steering.
    - Dedicated ascension (Space key) and diving (Ctrl / C key).
    - Procedural swimming tilt animation: player model pitches 65° forward with subtle sinusoidal stroke wobble.

### Vitals & Health Model

- **Health Points (HP):** 100 / 100. Depleted by shark bites (-25 HP) and drowning tick damage (-15 HP/s).
- **Breath Capacity:** 100%.
    - **Depletion:** When head height is below the water surface (headHeightOffset = 1.4 m), breath depletes at 10%/s (10 seconds total underwater endurance).
    - **Recovery:** When head breaks the surface, breath replenishes at 25%/s (fully restored in 4 seconds).
- **User Interface (HUD):**
    - Top-left anchoring displaying a real-time Health bar (Green → Red gradient) and a Breath bar (Cyan).
    - Central elapsed run timer (MM:SS).

## 4. System Architecture & Technical Specifications

### UML Class Hierarchy

```mermaid
classDiagram
    class GameManager {
        +GameState State
        +float ElapsedTime
        +PauseGame()
        +ResumeGame()
        +TriggerGameOver(string reason)
        +TriggerVictory()
        +RestartGame()
        +LoadMainMenu()
    }

    class PlayerMovement {
        -float moveSpeed
        -float jumpHeight
        -float currentHealth
        -float currentBreath
        -bool isUnderwater
        +TakeDamage(float damage)
        +SetUnderwater(bool submerged)
        +UpdateOxygen()
    }

    class IWaterSubmergible {
        <<interface>>
        +OnEnterWater(WaterBody waterBody)
        +OnStayWater(WaterBody waterBody, float waterSurfaceY)
        +OnExitWater(WaterBody waterBody)
    }

    class WaterBody {
        +static WaterBody Instance
        -float floorY
        -float maxHeight
        -float riseSpeed
        -float currentHeight
        +float CurrentWaterY
        +Rise(float deltaTime)
        +ApplyWaterHeight(float height)
        +GetWaterBounds() Bounds
        +IsPositionUnderwater(Vector3 pos) bool
    }

    class SharkAI {
        -SharkState currentState
        -float cruiseSpeed
        -float biteDamage
        -float detectionRadius
        +UpdatePatrol()
        +UpdateChase()
        +ExecuteBite()
        +AvoidObstacles()
    }

    class WinTrigger {
        -bool hasWon
        +OnTriggerEnter(Collider other)
    }

    class PlayerHUD {
        -Slider healthSlider
        -Slider breathSlider
        -Text timerText
        +UpdateHealth(float cur, float max)
        +UpdateBreath(float cur, float max)
    }

    PlayerMovement ..|> IWaterSubmergible
    GameManager --> PlayerMovement : observes
    GameManager --> WinTrigger : observes
    WaterBody --> IWaterSubmergible : notifies via triggers
    SharkAI --> WaterBody : queries bounds & surface
    PlayerMovement --> PlayerHUD : updates via events
```


## 5. Subsystem Details

### 5.1 Water System & Flood Simulation (Member 3)

- **Singleton Engine:** [WaterBody.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Water/WaterBody.cs) provides global access to water metrics without coupling.
- **Dynamic Anchoring:** The surface rises while the bottom stays anchored to floorY by updating position.y = floorY + (height \* 0.5) and localScale.y in unison.
- **Bounding Box Validation:** GetWaterBounds() and IsPositionUnderwater() enforce spatial bounds so entities never swim outside open walls or in mid-air.
- **Trigger Dispatch:** Informs any entity implementing [IWaterSubmergible.cs](file:///home/saoly/Documents/Code/Game/Escape_The_Flood/Assets/Project/Scripts/Water/IWaterSubmergible.cs).

### 5.2 Enemy AI & Predator Behavior (Member 4)

- **Finite State Machine:** Three operational states: Patrol (random roaming in flooded zone), Chase (accelerates toward player upon visual/proximity detection), and Attack (lunges and inflicts 25 damage with pass-through recovery).
- **3-Layer Anti-Clipping:**
    1. Shrunk target boundary inside water volume.
    1. Strict per-frame position clamping between floor slab and ceiling.
    1. Look-ahead SphereCast and Raycasts against SharkObstacle layer for steering.

### 5.3 UI & Game Loop Management (Member 1)

- **Menu System:** Full scene workflow (GameMenu.unity → Main.unity).
- **Game State Machine:** Clean transitions across Playing, Paused (Time.timeScale = 0), GameOver, and Victory.
- **Dynamic HUD:** Procedurally instantiated or pre-baked HUD with health, breath, and timer meters.

## 6. Audio & Sound Design Specification

| Category | Sound Effect | Audio Behavior | Trigger Condition |
| --- | --- | --- | --- |
| **Ambience** | Rain & Thunder Storm | Continuous stereo background loop | Always playing during gameplay |
| **Ambience** | Water Flood Slosh | Low-frequency rushing water ambience | Scales volume with rising water level |
| **Player** | Footsteps | Randomized wood/concrete tap clips | Ground locomotion velocity > 0.1 |
| **Player** | Water Plunge / Splash | High-pass splash sound | Transition from air to water (OnEnterWater) |
| **Player** | Swimming Stroke | Rhythmic underwater swoosh | Swimming movement input while submerged |
| **Player** | Low Breath Heartbeat | Increasing tempo heartbeat loop | currentBreath < 25% |
| **Player** | Surfacing Gasp | Sharp inhale audio clip | Submerged → surfaced transition with low breath |
| **Shark** | Underwater Threat Drone | Deep bass musical tension cue | Shark enters Chase state within 8m |
| **Shark** | Bite Crunch | Heavy fleshy impact sound | Shark executes bite attack on player |
| **Rescue** | Helicopter Rotor Blades | Heavy rhythmic chopping propeller sound | Audible throughout Zone 3; loudest on rooftop |
| **UI** | Button Click / Hover | Crisp mechanical click | Menu navigation and pause button presses |
| **UI** | Victory Fanfare | Uplifting orchestral chord | Contact with WinTrigger on rooftop |

## 7. Visuals, Lighting & URP Post-Processing

1. **Water Surface & Depth Shader:**
    - Universal Render Pipeline (URP) Cartoon Water shader with depth-based color absorption (light blue surface fading to deep ocean blue).
    - Dynamic foam line generated at contact geometry with furniture and walls.
1. **Underwater Visual Effects:**
    - Global Volume with custom underwater profile: blue color grading tint, depth fog starting at 0m and maxing at 15m, and subtle chromatic aberration.
    - Screen-space vignette pulsing red when health drops below 30% or breath drops below 20%.
1. **Lighting & Shadows:**
    - Exterior directional storm lighting filtered through skylights and windows.
    - Interior dim emergency lighting creating dramatic contrast against rising dark water.

## 8. Final Project Milestones & Verification Checklist


| S1 | S2 | S3 | S4 | S5 | S6 | S7 |
| --- | --- | --- | --- | --- | --- | --- |
| Ideation | GDD | Prototype | Iteration | Alpha Build | Final Build | Presentation |
| 99% done | 99% done | 99% done | Active | To Do | To Do | To Do |


### Pre-Submission Verification Checklist

- \[x\] Unity New Input System tested with Keyboard/Mouse and Gamepad.
- \[x\] Character controller vibration/jitter resolved via unified .Move() vector call.
- \[x\] Water volume perimeter bounds tested; mid-air swimming bug resolved.
- \[x\] Shark AI obstacle avoidance verified against interior furniture.
- \[ \] Sound effects and background music integrated into AudioSources.
- \[ \] Underwater post-processing volume enabled on camera submersion.
- \[ \] Standalone build generated and tested on a machine (Windows & Mac / Optional Linux ).
- \[ \] 2-3-minute final gameplay demonstration video recorded.
- \[ \] Presentation slide deck compiled for final defense.


