# Member 4 Task Tracker — Enemy AI, Animation, Rescue & QA

> **Owner:** Mr. Tiek Chhunhour (Member 4 — Coder / Programmer, Animation & Tester)  
> **Project:** Escape the Flooded Building (`Unity 6000.3.8f1` LTS — URP)  
> **Last Updated:** December 8, 2026 (Current Phase: **Step 4 — Iteration, Dec 7–13**)  
> **Source Docs:** [Final Project Proposal](./FINAL_PROJECT_PROPOSAL.md) · [Final Game Roadmap](./final_game_roadmap.md) · [Final GDD](./FINAL_GAME_DESIGN_DOCUMENT.md) · [Project Folder Structure](./Escape_the_Flood_Unity_Project_Folder_Structure.md) · [Final Project Introduction](./Final%20Project%20Introduction.pdf)

---

## Role Summary & Ownership

- **Owned Systems:**
  - **Predator AI (`SharkAI` — Extra Credit Bonus Feature):** Autonomous 3-state predator (`Patrol`, `Chase`, `Attack`), 3-layer anti-clipping & obstacle avoidance, line-of-sight sensing, and pass-through bite lunge.
  - **Procedural Tail Animation:** `SharkTailWave.cs`, `SharkTailAnimator.cs`, and `SharkSwimShader.shadergraph`.
  - **Rooftop Rescue Zone:** `WinTrigger.cs` and `Finish Pad.prefab` (plus 3D spatial helicopter rotor audio & victory audio).
  - **Alpha QA Lead:** End-to-end basement-to-rooftop playtesting and bug sweep (Dec 14–17).
- **Owned Folders:**
  - `Assets/Project/Scripts/Enemy/` (including `Modules/`)
  - `Assets/Project/Scripts/Rescue/`
  - `Assets/Project/Prefabs/Enemy/`
  - `Assets/Project/Prefabs/Rescue/`
  - `Assets/Project/Materials/Enemy/`
  - `Assets/Project/Models/Characters/`
- **Key Deadlines:**
  - **Dec 13, 2026:** Step 4 Iteration freeze (Audio, VFX, Lighting & AI polish)
  - **Dec 14–17, 2026:** Step 5 Alpha Build playtest & bug sweep
  - **Dec 23, 2026:** Final Submission (GitHub URL, Slide Deck, 2–3 min Demo Video, Standalone Build)
  - **Dec 24–25, 2026:** Final Presentation (7-min pitch/demo + 5-min Q&A)

---

## Completed Tasks

- [x] **Autonomous `SharkAI` State Machine & Modular Refactor**
  - Implemented `Patrol`, `Chase`, and `Attack` states in [`Assets/Project/Scripts/Enemy/SharkAI.cs`](../Assets/Project/Scripts/Enemy/SharkAI.cs) and refactored subsystems into 7 focused modules under `Assets/Project/Scripts/Enemy/Modules/` (`SharkRigSetup.cs`, `SharkWaterNavigator.cs`, `SharkObstacleAvoidance.cs`, `SharkLocomotion.cs`, `SharkPlayerSensor.cs`, `SharkTailAnimator.cs`, `SharkDiagnostics.cs`).
  - Implemented 3-layer anti-clipping & obstacle avoidance (shrunk safe water volume margins, floor/ceiling slab clamping, and look-ahead SphereCast/Raycast steering).
  - Implemented dormant-until-deep-water activation (`minActiveWaterDepth`), line-of-sight detection, and `-25 HP` pass-through bite lunge.
  - Integrated into [`Assets/Project/Scenes/Main.unity`](../Assets/Project/Scenes/Main.unity) via [`Assets/Project/Prefabs/Enemy/Shark_Root.prefab`](../Assets/Project/Prefabs/Enemy/Shark_Root.prefab).
- [x] **Procedural Tail Swimming Animation**
  - Implemented CPU vertex-wave deformation ([`SharkTailWave.cs`](../Assets/Project/Scripts/Enemy/SharkTailWave.cs)), gait-driven animator ([`SharkTailAnimator.cs`](../Assets/Project/Scripts/Enemy/Modules/SharkTailAnimator.cs)), and Shader Graph coupling ([`SharkSwimShader.shadergraph`](../Assets/Project/Materials/Enemy/SharkSwimShader.shadergraph)) scaled across `Patrol`, `Chase`, and `Attack`.
- [x] **Rooftop Victory Trigger (`WinTrigger`)**
  - Implemented [`Assets/Project/Scripts/Rescue/WinTrigger.cs`](../Assets/Project/Scripts/Rescue/WinTrigger.cs), wired onto [`Assets/Project/Prefabs/Rescue/Finish Pad.prefab`](../Assets/Project/Prefabs/Rescue/Finish%20Pad.prefab) in [`Main.unity`](../Assets/Project/Scenes/Main.unity), and connected with [`GameManager.cs`](../Assets/Project/Scripts/GameCore/GameManager.cs).

---

## Remaining Tasks To Do

### Phase A — Step 4: Iteration (Now – Dec 13, 2026)

- [ ] **1. Shark Audio Hooks & Integration**
  - Add C# events or `AudioManager` calls in [`SharkAI.cs`](../Assets/Project/Scripts/Enemy/SharkAI.cs) for the two required enemy audio cues defined in the [Final GDD](./FINAL_GAME_DESIGN_DOCUMENT.md):
    - **Underwater Threat Drone:** Low-frequency tension cue triggered when the shark enters `Chase` within 8 m of the player.
    - **Bite Crunch SFX:** Heavy impact sound triggered when a bite hit lands in `HandleAttackState`.
  - Coordinate clip assignment and playback routing with Member 1 (`Mr. Kheng Sokthearith`) once `Assets/Project/Scripts/Audio/AudioManager.cs` and `Assets/Project/Audio/` clips are in place.
- [ ] **2. Rooftop Rescue Zone Audio & Verification**
  - Add a **3D spatial helicopter rotor audio** source on the rooftop rescue zone (`Finish Pad.prefab` / Zone 3 roof) so it becomes audible in Zone 3 and loudest on the rooftop.
  - Assign the `victorySound` clip on `WinTrigger` in [`Finish Pad.prefab`](../Assets/Project/Prefabs/Rescue/Finish%20Pad.prefab) and verify the full victory panel, elapsed time display, and restart/menu button flow with [`GameManager.cs`](../Assets/Project/Scripts/GameCore/GameManager.cs).
  - *Scope Note:* Based on the Dec 2 [`FINAL_PROJECT_PROPOSAL.md`](./FINAL_PROJECT_PROPOSAL.md) and [`final_game_roadmap.md`](./final_game_roadmap.md), the required rescue deliverable is `Finish Pad.prefab` + 3D helicopter rotor audio (a full helicopter boarding/ladder mechanic is **not** required).
- [ ] **3. `SharkAI` & Tail Animation Final Polish**
  - Tune `detectionRadius`, `loseSightRadius`, line-of-sight checks, lunge/bite timing, and obstacle avoidance against the final Zone 1–3 furniture layout and the updated 3-zone flood rise pacing.
  - Verify tail-wave animation (`SharkTailWave` / `SharkTailAnimator`) transitions smoothly between `Patrol`, `Chase`, and `Attack` with no visual snaps or clipping.

### Phase B — Step 5: Alpha Build QA & Bug Sweep (Dec 14–17, 2026 — QA Lead)

- [ ] **4. End-to-End Playtesting (Basement to Rooftop)**
  - Playtest the entire Zone 1 → Zone 2 → Zone 3 → Rooftop loop to confirm all platforming routes, breath pacing, and shark encounters are fair and completable.
- [ ] **5. Collision, Camera, Shark & UI Bug Sweep**
  - Check and log/fix furniture & stair collision traps where the player can get stuck.
  - Stress-test `SharkAI` near walls, doorways, stairs, and shallow/rising water surfaces for any remaining clipping or stuck-orbit edge cases.
  - Check third-person camera wall clipping and verify Pause (`Esc`), Game Over (drown vs. shark bite), Victory, and Restart / Main Menu transitions reset cleanly (`Time.timeScale`, cursor lock, water height).
- [ ] **6. Verify Alpha Standalone Builds**
  - Smoke-test the internal Alpha standalone executables (Windows `.exe` and macOS `.app` / Linux) cut for team QA.

### Phase C — Step 7: Final Submission & Presentation (Dec 21–25, 2026)

- [ ] **7. Gameplay Demo Video Support (Due Dec 23)**
  - Assist with recording the 2–3 minute gameplay walkthrough showcasing the Zone 2 shark encounter (**Extra Credit Bonus Feature**) and the Zone 3 / Rooftop `WinTrigger` extraction.
- [ ] **8. Final Presentation Prep & Defense (Dec 24–25)**
  - Prepare your slides and talking points for the **12-minute defense** (7-min presentation + demo + 5-min Q&A), covering:
    - **Technical Implementation (`SharkAI`):** 3-state FSM (`Patrol` / `Chase` / `Attack`), 3-layer anti-clipping & obstacle avoidance, and procedural tail-wave animation.
    - **Rescue & QA:** Rooftop `WinTrigger` flow and playtest stabilization.

---

## Optional Polish (Only If Time Permits)

- [ ] **Rooftop Helicopter Prop:** Place a free low-poly helicopter model (with a simple spinning rotor script) hovering above [`Finish Pad.prefab`](../Assets/Project/Prefabs/Rescue/Finish%20Pad.prefab) to visually match the 3D rotor audio for the final demo.
