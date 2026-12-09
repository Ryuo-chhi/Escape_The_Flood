# Saoly's Final Project Defense Guide (Water System & VFX)

**Member:** Mr. Thang Saoly (Member 3 — Coder / Programmer & VFX)  
**Game:** Escape the Flooded Building (Unity 6 `6000.3.8f1` URP)  
**Presentation Format:** 7-minute team presentation + 5-minute Q&A (Dec 24–25, 2026)

---

## 1. Your 30-Second Summary (What to Say on Stage)

> "I built the **Water System and Underwater Visual Effects** for the game. My code controls the rising floodwater, keeps track of where the water surface and boundaries are so the Player and Shark know when they are underwater, speeds up the flood across the 3 floors, and adds underwater fog, a blue screen tint, a pulsing red low-breath warning, splash bursts, and rising bubbles."

---

## 2. Exact Files You Own (Only 4 Scripts + 1 Material)

| File | One-Line Purpose | Key Thing to Point Out |
| :--- | :--- | :--- |
| **`Assets/Project/Scripts/Water/WaterBody.cs`** | Core flood simulation (Singleton `WaterBody.Instance`). | Raises `currentHeight` every frame, keeps the bottom pinned to `floorY`, speeds up across Zones 1 → 2 → 3, and provides `CurrentWaterY` + `GetWaterBounds()` for Player and Shark. |
| **`Assets/Project/Scripts/Water/IWaterSubmergible.cs`** | Simple 3-method C# interface (`OnEnterWater`, `OnStayWater`, `OnExitWater`). | Keeps Water decoupled from Player — any object can react to water without `WaterBody` needing to know about `PlayerMovement`. |
| **`Assets/Project/Scripts/Water/UnderwaterVisualController.cs`** | Camera underwater visuals + low-breath warning. | Runs in `LateUpdate()` after the camera moves. Turns on a URP Global Volume (blue tint + fog) when the camera goes below `CurrentWaterY`, and pulses a red vignette when breath `< 25%`. |
| **`Assets/Project/Scripts/Water/WaterVFXController.cs`** | Splash bursts and rising underwater bubbles. | Spawns splash particles at `CurrentWaterY` when entering/leaving water, emits rising bubbles while submerged, and pops bubbles right at `CurrentWaterY` so they never float into dry air. |
| **`Assets/Project/Materials/Water/CartoonWater.mat` & `.shadergraph`** | Stylized double-sided transparent water surface. | Uses Voronoi ripples + wave displacement with double-sided rendering (`RenderFace: Both`) so you can see the water surface from both above and underneath. |

---

## 3. Core Concepts Explained Simply (If Asked "How Did You Code This?")

### A. How does the water rise without floating off the floor?
- In `WaterBody.Rise(Time.deltaTime)`:
  ```csharp
  currentHeight += riseSpeed * GetZoneSpeedMultiplier() * deltaTime;
  ```
- Effective surface height is:
  $$\text{CurrentWaterY} = \text{floorY} + \text{currentHeight} + \text{waveOffset}$$
- `waveOffset` is just a sine wave: `Mathf.Sin(Time.time * waveFrequency) * waveAmplitude`.
- If a 3D cube volume is used, we scale its height and place its center at `floorY + currentHeight * 0.5f` so the bottom stays locked to the floor while only the top rises.

### B. How does Zone 1 → Zone 2 → Zone 3 pacing work?
- We compute `ratio = currentHeight / maxHeight`:
  - **Zone 1 (`< 35%`):** `1.0×` base speed (calm start).
  - **Zone 2 (`35% – 70%`):** `1.5×` base speed (shark pressure).
  - **Zone 3 (`≥ 70%`):** `2.2×` base speed (fast attic-to-roof finish).

### C. Why can't the player or shark swim in mid-air outside the building?
- Checking only `y < CurrentWaterY` would make everything below that height count as water, even outside the building walls.
- `WaterBody.GetWaterBounds()` returns the 3D bounding box (X/Z footprint + `floorY` to `CurrentWaterY`). Both Player, Shark, and Camera check **both** X/Z bounds AND `y < CurrentWaterY`.

### D. How does underwater fog + blue tint + red low-breath warning work?
- In `UnderwaterVisualController.LateUpdate()`:
  - **Camera underwater?** → Smoothly blend `SubmersionBlend` (`0 → 1`) to enable `RenderSettings.fog` (blue exponential fog) + URP `ColorAdjustments` (blue filter) + subtle `ChromaticAberration`.
  - **Player breath `< 25%`?** → Smoothly pulse URP `Vignette` red with a sine wave whose frequency speeds up as breath drops toward `0%`.
  - **On restart/disable:** Always restores the original scene `RenderSettings.fog` so underwater fog never gets stuck after restarting.

### E. How do bubbles stop at the water surface?
- In `WaterVFXController.LateUpdate()`, we read active bubble particles (`GetParticles`) and set `remainingLifetime = 0` for any particle whose `position.y >= CurrentWaterY - 0.03f`. That makes every bubble pop cleanly at the surface.

### F. How does your Water system connect to teammates' systems?
- **Member 1 (Sokthearith — Player/Audio):** Uses `WaterBody.Instance.CurrentWaterY` and `GetWaterBounds()` for swimming & breath; can subscribe to `OnCameraSubmergedChanged`, `OnLowBreathWarningChanged`, and `OnPlayerSplash` for SFX.
- **Member 2 (David — Level):** Water `floorY = 0` and `maxHeight = 26.5` match his building floors up to the rooftop (`Y = 28.45`).
- **Member 4 (Chhunhour — Shark AI):** Uses `WaterBody.GetWaterBounds()`, `IsPositionUnderwater()`, and `ClampPositionToWater()` to keep the shark inside the rising water.

---

## 4. Likely Lecturer Q&A (Short, Confident Answers)

1. **"Why did you use an interface (`IWaterSubmergible`)?"**  
   *Answer:* "So `WaterBody` stays modular and doesn't directly depend on `PlayerMovement`. Any future object like floating furniture can implement `IWaterSubmergible` without changing `WaterBody`."

2. **"Why is `UnderwaterVisualController` in `LateUpdate()` instead of `Update()`?"**  
   *Answer:* "`ThirdPersonCamera` moves the camera in `LateUpdate()`. Putting `[DefaultExecutionOrder(100)]` on `UnderwaterVisualController` guarantees we check the camera's final position for that frame with zero 1-frame lag."

3. **"What bugs did you fix during development?"**  
   *Answer:*
   - *Mid-air swimming bug:* Fixed by adding X/Z perimeter checks via `WaterBody.GetWaterBounds()`.
   - *URP Post-Processing not showing:* Fixed by ensuring `UniversalAdditionalCameraData.renderPostProcessing = true` at runtime.
   - *Stuck fog on restart:* Fixed by saving original `RenderSettings` in `Awake()` and restoring them in `OnDisable()`/`OnDestroy()`.

4. **"If something glitches during live demo?"**  
   *Answer:* Stay calm, show the recorded backup gameplay video (required by Slide 10!), and mention the exact edge case honestly under **Future Improvements** (Slide 9 #05) — lecturers love honest engineering awareness.
