# Escape the Flooded Building

> **Game Development Final Project, Group 3 (CADT)**  
> **Genre:** 3D Vertical Survival Platformer  
> **Platform:** PC standalone (Windows `.exe` & macOS `.app`)  
> **Engine:** Unity 6 (`6000.3.8f1`) with the Universal Render Pipeline (URP)  
> **Input:** Unity New Input System (`com.unity.inputsystem`)

---

## 🔗 Project Links & Deliverables

| Resource | Link / Location | Notes |
| :--- | :--- | :--- |
| **GitHub Repository** | [github.com/Ryuo-chhi/Escape_The_Flood](https://github.com/Ryuo-chhi/Escape_The_Flood) | Source code, Unity project, scripts, and assets |
| **Gameplay Video** | [YouTube demo (final)](https://youtu.be/XhofLBn3Lks?si=Zf-yEC3UO37UXpfH) | Final gameplay walkthrough ([midterm demo](https://youtu.be/4WPPljLfnKM)) |
| **Playable Build** | [GitHub Release `v1.0-final`](https://github.com/Ryuo-chhi/Escape_The_Flood/releases/tag/v1.0-final) | Standalone Windows (`.exe`) and macOS (`.app`) builds |
| **Design Docs** | [`docs/`](./docs) | Final proposal (GDD), roadmap, and folder structure guide |

---

## 👥 Team & Responsibilities

| Member | Name | Role | Owns |
| :--- | :--- | :--- | :--- |
| **1** | **Mr. Kheng Sokthearith** | Leader, Game Core & Integration | `GameManager`, `PlayerMovement`, player animations, cameras, scene flow, `AudioManager`, builds |
| **2** | **Mr. Yeat David** | Environment & Level Platforms | Five-floor building interior, furniture, materials, lighting, climb route, moving, floating and crumbling platforms |
| **3** | **Mr. Thang Saoly** | Water System & Visuals | `WaterBody`, `IWaterSubmergible`, `CartoonWater` shader, flood pacing, underwater visuals, splash and bubble effects |
| **4** | **Mr. Tiek Chhunhour** | Enemy AI & Rescue | `SharkAI` and its modules, rigged shark animations, Finish Pad and `WinTrigger` |

---

## 🌊 Game Overview

A storm pushes a nearby river over its banks. Floodwater bursts through the basement doors of a five-floor house and carries a shark inside. You play the homeowner trapped inside.

The water rises room by room. You climb furniture, stairs, and moving, floating and crumbling platforms, swim when you have to, and avoid the shark. The goal is the rescue pad on the roof.

---

## 🎯 Objectives & Rules

### Win Condition
Reach the roof and touch the rescue trigger (`WinTrigger`) on the Finish Pad. The victory screen shows your clear time.

### Lose Conditions
* **Drowning:** Breath hits `0%` underwater. Drowning damage (`15 HP/s`) then drains health to `0`.
* **Shark Attack:** Each bite deals `25` damage. Four bites take you from `100 HP` to `0`.
* **Big Falls:** Dropping more than `7.5 m` costs `20` health.

### Key Numbers (from the current level)

| Value | Setting |
| :--- | :--- |
| Move speed | `6.5 m/s` (sprint `8.45 m/s`) |
| Jump height | `2.8 m` |
| Health | `100 HP` |
| Breath underwater | `10%` per second (10 seconds of air) |
| Breath refill | `30%` per second (about 3.3 seconds to full) |
| Shark bite | `25` damage, 2 second cooldown |
| Shark detection | Chases within `10 m`, gives up beyond `14 m` |
| Flood speed | `0.16 m/s` at first, `1.5x` in the middle floors, `2.2x` near the top (about 3 minutes to fill the building) |

---

## 🗺️ Level Progression

```
+-------------------------------------------------------------+
|                    ROOFTOP & RESCUE PAD                     |
|                   [WIN CONDITION TRIGGER]                   |
+-------------------------------------------------------------+
                              ▲
| FLOOR 5: Attic                                              |
                              ▲
| FLOOR 4: Kids' Room & Bathroom                              |
                              ▲
| FLOOR 3: Bedroom & Office                                   |
                              ▲
| FLOOR 2: Kitchen & Living Room                              |
                              ▲
| FLOOR 1: Garage                                             |
+-------------------------------------------------------------+
```

* Moving, floating and crumbling platforms connect the climb route.
* Three sharks patrol the flooded rooms.
* The flood rises faster as it climbs, so dry space runs out near the top.

---

## 🎮 Controls

| Action | Keyboard & Mouse | Gamepad |
| :--- | :--- | :--- |
| **Move / Swim Direction** | `W` `A` `S` `D` or arrow keys | Left Stick |
| **Sprint** | `Left Shift` | Left Stick click |
| **Jump / Swim Up** | `Space` | South button (`A` / `Cross`) |
| **Dive (in water)** | `Left Ctrl` or `C` | Left Trigger or East button (`B` / `Circle`) |
| **Camera** | Mouse | Right Stick |
| **Pause / Resume** | `Esc` or `P` | Start / Options |

---

## 🔁 Gameplay Flow

```mermaid
flowchart LR
    Menu["Main Menu<br/>(GameMenu.unity)<br/>Play / How to Play / Credits / Quit"] --> Play["Gameplay<br/>(Main_Parkour.unity)<br/>HUD: health, breath, timer"]
    Play <--> Pause["Pause (Esc / P)<br/>Resume / Restart / Menu"]
    Play -->|Reach the rescue pad| Win["Victory<br/>Clear time, Replay / Menu"]
    Play -->|Health reaches 0| Lose["Game Over<br/>Retry / Menu"]
    Win --> Menu
    Lose --> Play
    Lose --> Menu
```

---

## 🏗️ System Architecture

### Main Scripts

```mermaid
classDiagram
    class GameManager {
        +GameState State
        +float ElapsedTime
        +PauseGame()
        +ResumeGame()
        +TriggerGameOver(reason)
        +TriggerVictory()
        +RestartLevel()
        +LoadMainMenu()
        +OnStateChanged
    }
    class PlayerMovement {
        +float Health
        +float Breath
        +bool IsUnderwater
        +TakeDamage(amount)
        +OnHealthChanged
        +OnBreathChanged
        +OnJumped
        +OnPlayerDied
    }
    class IWaterSubmergible {
        <<interface>>
        +OnEnterWater(water)
        +OnStayWater(water, surfaceY)
        +OnExitWater(water)
    }
    class WaterBody {
        +float CurrentWaterY
        +float RiseSpeed
        +Rise(deltaTime)
        +OnWaterLevelChanged
    }
    class SharkAI {
        +SharkState CurrentState
        +IsPlayerInWater()
    }
    class SharkModules {
        SharkPlayerSensor
        SharkWaterNavigator
        SharkObstacleAvoidance
        SharkLocomotion
        SharkRigSetup
    }
    class AudioManager {
        +PlayUIClick()
        +PlayOneShot(clip, volume)
    }
    class WinTrigger {
        +bool HasWon
    }
    class PlayerHUD {
        +UpdateHealthBar(current, max)
        +UpdateBreathBar(current, max)
    }

    PlayerMovement ..|> IWaterSubmergible
    WaterBody --> IWaterSubmergible : notifies
    GameManager --> PlayerMovement : listens for death
    PlayerHUD --> PlayerMovement : reads vitals
    SharkAI *-- SharkModules
    SharkAI --> WaterBody : stays inside
    SharkAI ..> PlayerMovement : bites
    GameManager --> WinTrigger : checks HasWon
    AudioManager --> GameManager : listens for state
    AudioManager --> PlayerMovement : footsteps, jump, swim
    AudioManager --> WaterBody : flood volume
```

### Game Loop

```mermaid
flowchart TD
    Start([Start Level]) --> Loop[Each Frame]
    Loop --> Water[WaterBody rises]
    Water --> Shark[SharkAI: Patrol / Chase / Attack]
    Shark --> Input[Read player input]
    Input --> InWater{Head underwater?}
    InWater -- Yes --> Drain[Breath drains 10%/s<br/>At 0%: lose 15 HP/s]
    InWater -- No --> Refill[Breath refills 30%/s]
    Drain --> Bite{Bitten by shark?}
    Refill --> Bite
    Bite -- Yes --> Dmg[Lose 25 HP]
    Bite -- No --> Roof
    Dmg --> Roof{On the rescue pad?}
    Roof -- Yes --> Victory([VICTORY])
    Roof -- No --> Dead{Health = 0?}
    Dead -- Yes --> GameOver([GAME OVER])
    Dead -- No --> Loop
```

---

## 📁 Repository Structure

```
Escape_The_Flood/
├── Assets/
│   ├── Project/                     # Our own game files
│   │   ├── Scenes/
│   │   │   ├── GameMenu.unity       # Main menu (build index 0)
│   │   │   ├── Main_Parkour.unity   # Game level, 5 floors (build index 1)
│   │   │   ├── Main.unity           # Old midterm level
│   │   │   └── TestScenes/          # Per-member test scenes (not in the build)
│   │   ├── Scripts/
│   │   │   ├── GameCore/            # GameManager
│   │   │   ├── Player/              # PlayerMovement, ThirdPersonCamera, SimpleFollowCamera
│   │   │   ├── Audio/               # AudioManager
│   │   │   ├── Environment/         # MovingPlatform, FloatingPlatform, CrumblingPlatform
│   │   │   ├── Water/               # WaterBody, IWaterSubmergible, underwater visuals, water VFX
│   │   │   ├── Enemy/               # SharkAI, Modules/
│   │   │   ├── Rescue/              # WinTrigger
│   │   │   └── UI/                  # MainMenuController, PlayerHUD, Editor/ builders
│   │   ├── Audio/                   # Ambient/, SFX/, Music/
│   │   ├── Prefabs/                 # Player/, Water/, Enemy/, Environment/, Rescue/
│   │   ├── Materials/               # Environment/, Water/, Enemy/ (incl. shader graphs)
│   │   ├── Models/                  # Characters/ (shark)
│   │   ├── Textures/                # Environment/
│   │   └── UI/
│   ├── LowPolyInteriorsFree/        # Third-party furniture pack (keep this path: its editor scripts use it)
│   ├── Male3/                       # Third-party player character
│   ├── Settings/                    # URP and graphics settings
│   └── InputSystem_Actions.inputactions
├── docs/                            # GDD, roadmap, folder guide
├── Packages/
├── ProjectSettings/
└── README.md
```

---

## 🚀 Getting Started

### Option 1: Play the Build

Download the latest standalone build from [GitHub Release `v1.0-final`](https://github.com/Ryuo-chhi/Escape_The_Flood/releases/tag/v1.0-final):

- **Windows:** Download `Escape_The_Flood-Windows.zip`, extract it, and run `Escape_The_Flood-Windows/Escape_The_Flood.exe`.
- **macOS:** Download `Escape_The_Flood-Mac.zip`, extract it, and open `Mac.app`. If macOS blocks the unsigned app, run `chmod +x Mac.app/Contents/MacOS/Escape_The_Flood && xattr -dr com.apple.quarantine Mac.app` in Terminal first.

### Option 2: Run in the Unity Editor

1. **Requirements:**
   * Unity **6000.3.8f1** (or a compatible Unity 6 release) with URP
   * Git LFS (`git lfs install`) so models and textures download correctly
   * Visual Studio 2022, JetBrains Rider, or VS Code with C# Dev Kit
2. **Open the project:** In Unity Hub, click **Add → Add project from disk** and select the `Escape_The_Flood` folder.
3. **Play:** Open `Assets/Project/Scenes/GameMenu.unity` to play from the menu, or `Main_Parkour.unity` to jump into the level. Press **Play** (`Ctrl+P` / `Cmd+P`).

---

## 🛣️ Project Status

### ✅ Done

| Feature | Details |
| :--- | :--- |
| Level | Five floors and a rooftop, with lighting and materials |
| Player | Walk, sprint, jump, swim, dive, fall damage, animations |
| Platforms | Moving, floating and crumbling |
| Rising flood | `WaterBody`, speeds up as it climbs |
| Underwater effects | Blue tint and fog, low-breath warning, splashes, bubbles |
| Shark AI | Patrol, chase, attack, obstacle avoidance, rigged animations |
| UI | Main menu, How to Play, credits, HUD, pause, victory, game over |
| Audio | Storm, flood, footsteps, jump, splashes, swimming, heartbeat, gasp, shark, menu, victory, game over |
| Standalone builds | Windows (`.exe`) and macOS (`.app`) published in [Release `v1.0-final`](https://github.com/Ryuo-chhi/Escape_The_Flood/releases/tag/v1.0-final) |
| Demo video | Final walkthrough uploaded and linked at the top of this page |

### ⏳ Not done yet

| Task | Details |
| :--- | :--- |
| Full playtest | Play the merged game from menu to victory and fix any bugs found |
| Presentation slides | Finish and export as PDF |
| Shark model credit | Add the source link and license below |

---

## 🎨 Asset Credits

| Asset | Source | Used For |
| :--- | :--- | :--- |
| LowPolyInteriorsFree | Unity Asset Store (free) | Building structure, stairs, furniture |
| Male3 | Free character pack | Player (homeowner) model |
| [Mixamo](https://www.mixamo.com) animations | Adobe Mixamo (free) | Player run, jump, and swim animations |
| Rigged great white shark (`Shark_GreatWhite.fbx`) | Source link to be added | Shark model and animations |
| `CartoonWater` shader graph | Original (Group 3) | Water surface |
| Menu and HUD UI, prefabs, materials | Original (Group 3) | UI and level setup |
| [Custom Version of Jaws Theme Cinematic SFX](https://pixabay.com/sound-effects/sfx-custom-version-of-jaws-theme-cinematic-sound-effect-461780/) (`fronbondi_skegs`) | Pixabay (Pixabay Content License) | Shark chase tension/pursuit audio (`Shark_ThreatDrone.mp3`) |
| [Crunchy bite](https://opengameart.org/content/crunchy-bite) (`fvcalderan`) | OpenGameArt.org (CC0) | Shark bite crunch SFX (`Shark_BiteCrunch.ogg`) |
| [Victory Fanfare Short](https://opengameart.org/content/victory-fanfare-short) (`cynicmusic`) | OpenGameArt.org (CC0) | Rooftop victory fanfare (`UI_VictoryFanfare.wav`) |
| [Click](https://opengameart.org/content/click) (`qubodup`) | OpenGameArt.org (CC0) | Button click (`ui_click.wav`) |
| [Game Over](https://opengameart.org/content/game-over-8) (`Umplix`) | OpenGameArt.org (CC0) | Game over sound, trimmed (`sfx_gameover.ogg`) |
| [Main Menu](https://opengameart.org/content/main-menu-0) (`hothxcc`) | OpenGameArt.org (CC0) | Menu music, trimmed (`music_menu_loop.ogg`) |
| [Different steps on wood, stone, leaves, gravel and mud](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) (`TinyWorlds`) | OpenGameArt.org (CC0) | Player footsteps (`sfx_step_wood_01..04.ogg`) |
| [Jump / Land SFX (`land2-43790`)](https://pixabay.com/sound-effects/search/jump/) (`freesound_community`) | Pixabay (Pixabay Content License) | Player jump takeoff SFX (`sfx_jump.mp3`) |
| [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) (`rubberduck`) | OpenGameArt.org (CC0) | Water entry/exit splash (`sfx_splash_in.ogg`, `sfx_splash_out.ogg`), rising flood loop (`amb_flood_loop.ogg`), swim stroke (`sfx_swim_01.ogg`) |
| [Rain (loopable)](https://opengameart.org/content/rain-loopable) (`Snabisch`) | OpenGameArt.org (CC0) | Storm rain ambience loop (`amb_storm_loop.ogg`) |
| [Rain + Long Thunder](https://opengameart.org/content/rain-long-thunder) (`WuxiaScrub`) | OpenGameArt.org (CC0) | Thunder one-shot, trimmed (`sfx_thunder.ogg`) |
| [Heartbeat sounds](https://opengameart.org/content/heartbeat-sounds) (`bart`) | OpenGameArt.org (CC0) | Low-breath warning heartbeat loop (`sfx_heartbeat_loop.wav`) |
| [Breathing Tired](https://opengameart.org/content/breathing-tired) (`mikeask`) | OpenGameArt.org (CC0) | Surfacing low-breath gasp, trimmed (`sfx_gasp.ogg`) |

The game has no real-money or chance-based mechanics.
