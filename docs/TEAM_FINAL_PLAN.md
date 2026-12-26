# Escape the Flood — Team Final Plan (Dec 20 → Dec 25)

**Group 3** · Written Sunday, Dec 20, 2026 · Owner: Kheng Sokthearith (Leader)

This is the one plan for the last days. It is checked against the three things we are graded on:
- the course brief (`docs/Final Project Introduction.pdf`),
- what we promised in `docs/FINAL_PROJECT_PROPOSAL.md`,
- the design doc `docs/FINAL_GAME_DESIGN_DOCUMENT.md`.

Each member has a task list with a clear **"Done when"** line. Tick the boxes as you go and push the update.

---

## 1. Deadlines

| Date | What |
| :--- | :--- |
| **Mon, Dec 21 (night)** | All code and sound files merged into `main` |
| **Tue, Dec 22 (night)** | **Code freeze.** Only bug fixes after this. Final build made. |
| **Wed, Dec 23** | **Submission** (see section 11) |
| **Thu–Fri, Dec 24–25** | **Presentation:** 12 min = 7 min talk + demo, then 5 min Q&A |

---

## 2. Course requirements check

From the course brief. ✅ = already OK, ⚠️ = needs work (section shows where).

### 2.1 Main requirements ("DO" list)

| Requirement | Status | Where in this plan |
| :--- | :--- | :--- |
| Playable 3D game in Unity | ✅ | — |
| Core mechanics | ✅ | Climb, swim, breath, flood, shark |
| UI | ✅ | Menu, HUD, pause, game over, victory |
| **Audio** | ⚠️ **Missing, zero sound files** | Section 7 (biggest job) |
| Win / lose conditions | ✅ | Roof = win; HP 0 (drown/shark) = lose |
| At least 2 scenes (Main Menu + Gameplay) | ✅ | `GameMenu.unity` + `Main.unity` |
| Legal/free assets, credited | ⚠️ Audio credits empty | Section 8 |
| AI-generated art/sound: **credit the tool** (FAQ Q3) | ⚠️ If we use AI sounds | Section 8 |
| Appropriate content, no real-money/chance mechanics | ✅ | — |

### 2.2 Submission checklist (due Dec 23)

| Item | Required? | Status | Owner |
| :--- | :--- | :--- | :--- |
| Slide presentation (PDF or URL) | **Required** | 🔄 HTML draft exists | Saoly |
| Recorded demo of the game | **Required** | ❌ Only midterm video | Chhunhour |
| GitHub URL (assets, scripts, config files) | **Required** | ✅ Repo exists; needs final clean-up | Sokthearith |
| README: installation, project info, setup requirements | **Required** | 🔄 Has the sections; links + status are midterm | Saoly |
| Compiled application (.exe etc.) | Optional, recommended | ❌ `Build.zip` is midterm (Dec 2) | Sokthearith |

### 2.3 Grading rubric → what we do for each part

| Criterion | Weight | What earns the marks | Tasks |
| :--- | :--- | :--- | :--- |
| **Technical Implementation** | **30%** | Working systems, clean scripts, no game-breaking bugs | Audio system, integration, bug sweep, builds |
| **Presentation** | **20%** | Follows the course outline, on time, good demo, good Q&A answers | Section 10, rehearsal Wed |
| Concept & Objective | 15% | Clear idea, goal and why it is fun | Slide 1–2 |
| Design | 15% | Visuals, style, UI, animations, level | David's level/lighting, Saoly's VFX, player + shark animations |
| Development Process | 10% | Show the 7 steps, timeline, roles, Git history/PRs, weekly updates, challenges | Slide "Development Process" |
| Project File | 5% | Clean repo that opens and runs, good README | Section 9 (repo clean-up + fresh clone test) |
| Bonus | 5% + extra | Optional features done right | Section 6 |

### 2.4 Things we promised in our proposal and must deliver (or explain)

| Promise | Status | Action |
| :--- | :--- | :--- |
| Full audio system | ❌ | Section 7 |
| Underwater tint/fog, low-breath vignette, splash/bubbles | ✅ | Check it works in the build |
| Lighting mood pass (dark inside, bright roof) | ⚠️ Only in David's test scene | David, section 5.2 |
| Shark AI polish + bug sweep | ✅ / 🔄 | Chhunhour playtest |
| Keyboard/mouse **and gamepad** controls | ⚠️ Not tested recently | QA checklist (section 5.4) |
| Windows **and macOS** builds | ⚠️ macOS needs Mac Build Support module | If we can't, say "Windows/Linux" in slides + README |
| Design-doc extras: floating chairs, swinging chandeliers, crumbling floors, helicopter model | ❌ Not in `Main.unity` | Either David brings them in, or move them to **"Future Improvement"** slide (FAQ Q4 allows this) |

---

## 3. Where we are now (checked on `origin/main`, Dec 20)

| Part | Owner | Status | Notes |
| :--- | :--- | :--- | :--- |
| Level, movement, swimming, camera | Sokthearith | ✅ Done | |
| Player Mixamo animations | Sokthearith | ✅ Done | PR #22 merged |
| Menu, pause, game over, victory, HUD | Sokthearith / Saoly | ✅ Done | |
| Rising flood + 3-zone pacing | Saoly | ✅ Done | PR #21 merged |
| Underwater visuals + splash/bubbles | Saoly | ✅ Done | PR #20. `WaterBody` adds `UnderwaterVisualController` and `WaterVFXController` at runtime, so they're not in the scene file. That's expected. |
| Shark AI + rigged shark animator | Chhunhour | ✅ Done | PR #23 merged. **Note:** `SharkTailWave` and `SharkTailAnimator` were deleted; docs still mention them. |
| Shark / rotor / victory **sound slots** | Chhunhour | ✅ Code done | Slots exist in `SharkAI` and `WinTrigger`, but **no sound files** are assigned yet |
| Presentation slides (HTML) | Saoly | 🔄 Draft | `docs/presentations/final_project_presentation.html` |
| Dynamic platforms, lighting, materials | David | ⚠️ **Not merged** | On branch `origin/building`, in `TestingBuilding.unity` only. **None of it is in `Main.unity` yet.** |
| **AudioManager + all sound files** | Sokthearith (+ everyone finds sounds) | ✅ Done | Menu, game over, shark, victory, footsteps, jump, splashes, storm, flood, swim, heartbeat & gasp all wired into `Main_Parkour.unity` |
| Occlusion culling | Sokthearith | ❌ Not baked | README says "Planned". Easy bonus (section 6). |
| Standalone build | Sokthearith | ❌ Old | `Build.zip` (86 MB, in Git LFS) is from Dec 2 |
| Demo video (2–3 min) | Chhunhour | ❌ Old | Only the midterm YouTube video and a Nov 18 recording |

**The two biggest risks:** (1) audio is not started; (2) David's level work is not in the real game scene.

---

## 4. Team rules for the last 3 days

1. **Only one person edits `Main.unity` at a time.** Unity scene files merge badly. Say it in the group chat before you open it ("I'm in Main.unity now" / "Main.unity free"). By default **Sokthearith** owns `Main.unity`. Others send **prefabs**.
2. **Always branch from the newest `main`:** `git checkout main && git pull && git checkout -b feat/<name>`.
3. **Close Unity before `git pull`, `git merge` or switching branch.**
4. **Small PRs, merged fast.** Don't sit on a branch for days. Use clear PR titles. The Git history is part of the "Development Process" grade.
5. **Git LFS must be on** (`git lfs install`) before adding sound files or models.
6. **Every asset must be free to use.** Write its source in the credits table (section 8) when you add it.
7. **Don't commit builds or videos** into the repo. Builds go to a GitHub Release, videos to YouTube/Drive.
8. After Dec 22 code freeze: **bug fixes only**, no new features.

---

## 5. Day-by-day timeline

| Day | Sokthearith (Leader) | David (Environment) | Saoly (Water/VFX/Docs) | Chhunhour (Shark/QA) |
| :--- | :--- | :--- | :--- | :--- |
| **Sun Dec 20** | Clean local repo, new branch `feat/audio-manager`, write `AudioManager.cs` | Decide what from `building` goes in, start making prefabs | Find your sounds (water list) | Find your sounds (shark + rescue list) |
| **Mon Dec 21** | Finish AudioManager + small hooks, put all sounds in, merge. Put David's prefabs into `Main.unity`. Bake occlusion culling (bonus). | Prefabs + lighting, PR by **noon** | Re-tune flood speed in the final level. Start doc clean-up. | Assign shark/rotor/victory sounds in prefabs, PR. Write QA checklist. |
| **Tue Dec 22** | Fix bugs from playtest. **Make final builds** at night, publish GitHub Release. | Fix level bugs | Slides: final screenshots, Future Improvement, export PDF. README + GDD final. | **Full playtest** morning → bug list. **Record demo video** at night on final build. |
| **Wed Dec 23** | Fresh clone test, **submit everything** | Test build on your laptop | Final docs commit | Upload video, add link to README |
| **Wed Dec 23 (evening)** | **Full team rehearsal** with a timer (7 min talk) | ← | ← | ← |
| **Thu–Fri Dec 24–25** | Present | Present | Present | Present |

---

## 6. Task lists per member

### 6.1 Kheng Sokthearith — Leader, Game Core & Integration

**Before starting**
- [x] Your local branch `feat/player-animations` is already merged (PR #22). Deal with the uncommitted changes in `Packages/manifest.json` / `packages-lock.json` (commit them if they're needed, otherwise `git restore` them).
- [x] `git checkout main && git pull && git checkout -b feat/audio-manager`

**AudioManager** (full design in section 7)
- [x] Create folders `Assets/Project/Audio/Ambient`, `Audio/SFX`, `Audio/Music` and `Assets/Project/Scripts/Audio/`.
- [x] Write `AudioManager.cs` (section 7.2).
- [x] Add small hooks you own:
  - `PlayerMovement`: `public bool IsGrounded`, `public event Action OnJumped`.
  - `GameManager`: `public event Action<GameState> OnStateChanged` (fire it in Pause, Resume, GameOver, Victory).
- [x] Put an `AudioManager` GameObject into the game level (now `Main_Parkour.unity`), with the click and game over sounds.
- [ ] Drag in the storm, flood, splash, swim, heartbeat, gasp, footstep and jump sounds when David and Saoly send them.
- [x] Assign the button-click sound on `MainMenuController` in `GameMenu.unity`.
- [x] Optional: quiet menu music in `GameMenu.unity` (the course brief lists "music style" in the audio section).
- **Done when:** you can hear the storm on start, splashes in and out of water, the heartbeat when breath is low, the shark drone on chase, the rotor on the roof, and the game-over and victory sounds. Pause makes the game quiet.

**Integration**
- [ ] Merge David's PR and put his prefabs into `Main.unity` (you own the scene).
- [ ] Merge everyone's PRs by Mon night.

**Bonus (only after audio works)**
- [ ] **Camera Culling bonus:** mark walls/floors/furniture as *Occluder Static / Occludee Static*, then `Window → Rendering → Occlusion Culling → Bake`. Don't mark water, shark or player. Take a before/after screenshot of the Stats window (batches) for the slides.

**Builds** (Tue night, after playtest fixes)
- [ ] `File → Build Profiles`: scene 0 = `GameMenu`, scene 1 = `Main`. Check *Product Name* and *Company Name* in Player Settings.
- [ ] Windows `.exe` build → zip.
- [ ] Linux build → zip. macOS `.app` only if the Mac Build Support module is installed. If not, change "macOS" to "Windows/Linux" in README + slides.
- [ ] Test each build from start menu to victory, sound on.
- [ ] Publish the zips as a **GitHub Release** (e.g. `v1.0-final`), not committed to the repo.
- **Done when:** a zipped build from the Release starts on another machine and the game can be finished.

**Leader jobs**
- [ ] Post the daily status in the group chat each night (what's merged, what's blocked).
- [ ] If the lecturer asks for a last progress update: Completed / Challenges / Next (the course format).
- [ ] **Wed Dec 23:** fresh clone test (section 9), then submit everything (section 11).

---

### 6.2 Yeat David — Environment & Level Platforms

Your work on `origin/building` (split-room course, `FloatingPlatform`, `CrumblingPlatform`, Stage 2 materials, lighting) is only in `TestingBuilding.unity`. **The real game uses `Main.unity`**, so right now players can't see it, and the "Design" grade (15%) depends a lot on it.

- [x] Decide with Sokthearith **today** which parts go into the final game. Suggestion: materials + lighting = yes. Floating/crumbling platforms = only if they're stable in a playtest (stretch goal). Whatever is left out goes to the "Future Improvement" slide.
- [x] Make a fresh branch from `main` (`feat/environment-final`) and bring only the needed files across. Don't merge the whole `building` branch: it has old test commits and shark test assets.
- [x] Turn your rooms/platforms into **prefabs** in `Assets/Project/Prefabs/Environment/`, so Sokthearith can drop them into `Main.unity` without scene conflicts.
- [x] **Lighting mood pass:** darker flooded interior, brighter storm-lit roof, so the player wants to go up. (Optional "Advanced Lighting" bonus: a reflection probe or two and baked light for static rooms.)
- [x] **Material check:** same style across Zones 1–3, no pink/missing materials.
- [x] Check every jump on the climb route can be made (walk it yourself in Play mode).
- [x] Find sounds: **footsteps (3–4 wood/concrete variants)** and **jump**.
- [ ] Open PR by **Mon Dec 21, noon**.
- [ ] Give Saoly 2–3 screenshots of the zones for the "Design & Art Direction" slide.
- **Done when:** your changes are in `Main.unity` on `main` and the full climb from basement to roof works.

---

### 6.3 Thang Saoly — Water System, VFX & Docs

**Game**
- [ ] After David's level is in `Main.unity`, **re-tune flood rise speed** for the 3 zones (the game should be hard but finishable in ~3–5 min).
- [ ] Check underwater tint, low-breath vignette and splash/bubbles still work in the **built** game, not just the editor.
- [x] Find sounds: **storm rain loop, thunder, flood rushing loop, splash in, splash out, swim stroke, heartbeat loop, gasp** (all CC0 from OpenGameArt, wired into `AudioManager` in `Main_Parkour.unity`).

**Docs (Project File 5% + honesty with the committee)**

Make the docs match the real game:
- [ ] **README:**
  - Update "Project Links": final video link and the GitHub Release build link, replacing the midterm ones.
  - Final Build Status table.
  - Audio credits (section 8).
  - Remove `SharkTailWave` / `SharkTailAnimator` (deleted in PR #23, now a rigged Animator).
  - Platforms: say macOS only if we really build it.
- [ ] **GDD (`FINAL_GAME_DESIGN_DOCUMENT.md`):**
  - Tick the section 8 checklist.
  - Remove the 3 broken `file:///home/saoly/...` links. They only work on your laptop.
  - Fix numbers that differ from the code. Example: breath recovery is **30/s** in `PlayerMovement`, but the GDD says 25%/s. Also, the method is `RestartLevel()`, not `RestartGame()`.
  - Update the shark animation to the rigged Animator.
  - Mark design extras that weren't built (chandeliers, floating chairs, helicopter model) as future work.
- [ ] **Roadmap:** mark steps 4–6 done, remove `SharkTailWave` references.

**Slides** (course outline, section 10)
- [ ] Finish `docs/presentations/final_project_presentation.html`: final screenshots, Development Process slide, Future Improvement slide.
- [ ] Export it to **PDF** for submission.
- **Done when:** slides PDF ready Tue night, README/GDD/roadmap say the truth about what's in the game.

---

### 6.4 Tiek Chhunhour — Shark AI, Rescue & QA

- [x] Find sounds: **shark chase tension (`Shark_ThreatDrone.mp3`), bite crunch (`Shark_BiteCrunch.ogg`), victory fanfare (`UI_VictoryFanfare.wav`)** *(helicopter rotor skipped for now; optional slot ready in `WinTrigger`)*.
- [x] Assign them in the slots you already coded:
  - `Shark_Root.prefab` → `SharkAI`: `threatDroneClip`, `biteCrunchClip`.
  - `Finish Pad.prefab` → `WinTrigger`: `victorySound` *(optional `helicopterRotorClip` left empty)*.
- [ ] Open PR by **Mon Dec 21 night**.

**QA playtest — Tue Dec 22 morning** on merged `main`. Play basement → roof at least 3 times. Post a bug list in the chat (what happened, where, how to repeat it). Check every line:

- [ ] Menu: Play, How to Play, Credits, Back, Quit all work; button click sound plays.
- [ ] Keyboard/mouse: move, jump, swim up (`Space`), dive (`Ctrl`/`C`), camera, pause (`Esc`).
- [ ] **Gamepad** (promised in proposal): left stick, south button jump/ascend, dive (RT/B), right stick camera, Start = pause.
- [ ] Pause menu: Resume, Restart, Main Menu. Sound stops while paused.
- [ ] Drowning → Game Over shows the **cause**; Retry and Menu work.
- [ ] Shark bite (−25 HP) → bite sound; death by shark → Game Over shows the cause.
- [ ] Win → Victory screen shows **clear time**; Menu → Play again works (no leftover state).
- [ ] Underwater: blue tint, muffled sound; low breath: red vignette + heartbeat; surfacing gasp.
- [ ] Not stuck on stairs/furniture; shark doesn't go through walls; camera doesn't go inside walls.
- [ ] HUD health/breath/timer correct.
- [ ] Frame rate OK (Game view **Stats**), and on the slowest laptop in the team.

**Demo video — Tue night** on the final build:
- [ ] 2–3 min, sound on.
- [ ] Order: Menu → Zone 1 basement → Zone 2 swimming + shark → Zone 3 attic → roof → Victory screen.
- [ ] Also record a short death clip (drown or shark) to show the lose condition.
- [ ] Upload (YouTube unlisted or Drive), give the link to Saoly (README) and Sokthearith (submission).
- **Done when:** bug list posted Tue morning, video link ready Wed morning.

---

## 7. Audio plan (detail)

### 7.1 Who plays which sound

Some scripts already play their own sounds. **The AudioManager won't play these again** (no double sounds):

| Sound | Played by | Status |
| :--- | :--- | :--- |
| Shark threat drone | `SharkAI` (own slot) | ✅ Done (`Shark_ThreatDrone.mp3`) |
| Shark bite crunch | `SharkAI` (own slot) | ✅ Done (`Shark_BiteCrunch.ogg`) |
| Helicopter rotor (3D, on roof) | `WinTrigger` (own slot) | Optional slot ready (skipped for now) |
| Victory fanfare | `WinTrigger` (own slot) | ✅ Done (`UI_VictoryFanfare.wav`) |
| Menu button click | `MainMenuController` (own slot) | ✅ Done (`ui_click.wav`) |

**The AudioManager plays everything else:**

| Sound | Type | Trigger (what it listens to) |
| :--- | :--- | :--- |
| Storm rain + thunder | 2D loop | Starts when `Main` loads |
| Flood rushing water | 2D loop | Volume follows `WaterBody.OnWaterLevelChanged` (louder as water rises) |
| Underwater muffle | Low-pass filter | `UnderwaterVisualController.OnCameraSubmergedChanged` |
| Splash in / out | One-shot | `WaterVFXController.OnPlayerSplash(position, isEntry)` |
| Swim stroke | One-shot, repeat | Every ~0.6 s while `PlayerMovement.IsUnderwater` and moving |
| Footsteps (random of 3–4) | One-shot, repeat | Every ~0.35 s while `IsGrounded` and moving (new hook) |
| Jump | One-shot | `PlayerMovement.OnJumped` (new hook) |
| Low-breath heartbeat | 2D loop | `UnderwaterVisualController.OnLowBreathWarningChanged` (< 25 % breath) |
| Surfacing gasp | One-shot | Camera leaves water while breath < 25 % |
| Game over sting | One-shot | `GameManager.OnStateChanged` → `GameOver` (new hook) |
| Pause | Mute | `GameManager.OnStateChanged` → `Paused` / `Playing` |
| Menu music (optional) | 2D loop | In `GameMenu.unity` |

### 7.2 `AudioManager.cs` design

- Namespace `EscapeTheFlood.Audio`, one per scene (`public static AudioManager Instance`).
- **Audio sources:** `ambienceSource` (storm loop), `floodSource` (flood loop), `heartbeatSource` (loop), `sfxSource` (2D one-shots). Splash plays at the splash position (3D).
- **Subscribe in `Start()`, unsubscribe in `OnDestroy()`.**
  - Find the others by their `Instance`: `WaterBody`, `UnderwaterVisualController`, `WaterVFXController`, `PlayerMovement`, `GameManager`.
  - `WaterBody` creates the underwater/VFX controllers at runtime, so they may not exist yet in `Start()`. If one is null, try again next frame.
- **Underwater muffle:** an `AudioLowPassFilter` on the **Main Camera** (next to the AudioListener). Cutoff ~22000 Hz above water, ~800 Hz below. Fade it, don't snap.
- **Pause:** set `AudioListener.pause = true` on pause and `false` on resume. Also set it back to `false` on Restart and Main Menu, in the same places `GameManager` resets `Time.timeScale`.
- **Every clip field is optional:** if a clip is missing, skip it quietly. This means the game never breaks because of a missing file.
- **Inspector volume sliders** for each group (ambience, flood, sfx, heartbeat) so we can balance by ear.

### 7.3 Sound files

- **Where:** `Assets/Project/Audio/Ambient/` (loops), `Audio/SFX/` (one-shots), `Audio/Music/` (menu music, optional).
- **Names:** `amb_storm_loop`, `amb_flood_loop`, `sfx_splash_in`, `sfx_splash_out`, `sfx_swim_01`, `sfx_step_wood_01..04`, `sfx_jump`, `sfx_heartbeat_loop`, `sfx_gasp`, `sfx_shark_drone_loop`, `sfx_shark_bite`, `sfx_heli_rotor_loop`, `sfx_victory`, `sfx_gameover`, `ui_click`, `music_menu_loop`.
- **Format:** `.ogg` or `.wav`. Keep each one-shot short (under 2 s). Trim silence at the start.
- **Import settings:** loops → *Load Type: Streaming* (or Compressed In Memory). Short SFX → *Decompress On Load*. Looping is set on the AudioSource, not in the import settings.
- **Free sources:** Freesound.org (pick **CC0**), Pixabay Sounds, Kenney.nl audio packs (CC0), OpenGameArt (check license). **Write down the link for each file.**
- **AI-generated sounds are allowed** (FAQ Q3), but you must write the tool name in the credits.

### 7.4 Who finds which sounds (send by Mon Dec 21, noon)

| Member | Sounds to find |
| :--- | :--- |
| Sokthearith | `ui_click`, `sfx_gameover`, `music_menu_loop` (optional) |
| David | `sfx_step_wood_01..04`, `sfx_jump` |
| Saoly | `amb_storm_loop`, `amb_flood_loop`, `sfx_splash_in/out`, `sfx_swim_01`, `sfx_heartbeat_loop`, `sfx_gasp` |
| Chhunhour | `sfx_shark_drone_loop`, `sfx_shark_bite`, `sfx_heli_rotor_loop`, `sfx_victory` |

Put your files in the right folder in your PR, **or** send them to Sokthearith with the source links.

---

## 8. Asset credits (fill in → copy into README "Asset Credits")

Existing credits in README: LowPolyInteriorsFree, Male3, Fish PolyPack, our own shaders/UI. **Add any new ones:**

| Asset / file | Source link (or AI tool name) | License | Added by |
| :--- | :--- | :--- | :--- |
| Mixamo player animations | mixamo.com | Free (Adobe Mixamo terms) | Sokthearith |
| `Shark_ThreatDrone.mp3` | https://pixabay.com/sound-effects/sfx-custom-version-of-jaws-theme-cinematic-sound-effect-461780/ (`fronbondi_skegs`) | Pixabay Content License | Chhunhour |
| `Shark_BiteCrunch.ogg` | https://opengameart.org/content/crunchy-bite (`fvcalderan`) | CC0 | Chhunhour |
| `UI_VictoryFanfare.wav` | https://opengameart.org/content/victory-fanfare-short (`cynicmusic`) | CC0 | Chhunhour |
| `ui_click.wav` | https://opengameart.org/content/click (`qubodup`) | CC0 | Sokthearith |
| `sfx_gameover.ogg` | https://opengameart.org/content/game-over-8 (`Umplix`) | CC0 | Sokthearith |
| `music_menu_loop.ogg` | https://opengameart.org/content/main-menu-0 (`hothxcc`) | CC0 | Sokthearith |
| `sfx_step_wood_01..04.ogg` | https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud (`TinyWorlds`) | CC0 | David |
| `sfx_jump.mp3` | https://pixabay.com/sound-effects/search/jump/ (`freesound_community`, `land2-43790`) | Pixabay Content License | David |
| `sfx_splash_in.ogg`, `sfx_splash_out.ogg` | https://opengameart.org/content/40-cc0-water-splash-slime-sfx (`rubberduck`) | CC0 | David |
| `amb_storm_loop.ogg` | https://opengameart.org/content/rain-loopable (`Snabisch`) | CC0 | Saoly |
| `sfx_thunder.ogg` | https://opengameart.org/content/rain-long-thunder (`WuxiaScrub`) | CC0 | Saoly |
| `amb_flood_loop.ogg`, `sfx_swim_01.ogg` | https://opengameart.org/content/40-cc0-water-splash-slime-sfx (`rubberduck`) | CC0 | Saoly |
| `sfx_heartbeat_loop.wav` | https://opengameart.org/content/heartbeat-sounds (`bart`) | CC0 | Saoly |
| `sfx_gasp.ogg` | https://opengameart.org/content/breathing-tired (`mikeask`) | CC0 | Saoly |
| | | | |

---

## 9. Repo clean-up & fresh clone test (Project File 5%) — Wed Dec 23 morning

- [ ] All branches merged or closed. No open PRs left half-done.
- [ ] `Build.zip` (midterm build) removed from the repo; final builds live in the GitHub Release.
- [ ] No junk files committed (crash dumps like `mono_crash*.blob`, recordings, personal test files).
- [ ] Clone the repo into a **new folder** → `git lfs pull` → open in Unity Hub → open `GameMenu.unity` → Play from menu to victory. No pink materials, no missing scripts, no console errors.
- [ ] README "Getting Started" steps work exactly as written.

---

## 10. Presentation (12 min: 7 min talk + demo, 5 min Q&A)

Follow the **course's suggested outline** (it's what the committee expects):

| # | Course outline part | Content | Who | Time |
| :--- | :--- | :--- | :--- | :--- |
| 1 | **Introduction** | Title, concept, genre, story, goal, team roles | Sokthearith | ~1 min |
| 2 | **Gameplay & Core Mechanics** | Climb, swim, breath, flood, shark, win/lose, what makes it unique | Saoly | ~1 min |
| 3 | **Design & Art Direction** | Low-poly style, 3 zones, lighting, UI, player + shark animations, underwater VFX | David | ~1.5 min |
| 4 | **Technical Implementation** | Water system (Saoly), Shark AI **bonus feature** (Chhunhour), GameManager + AudioManager + builds (Sokthearith), occlusion culling (if done) | Saoly / Chhunhour / Sokthearith | ~2 min |
| — | **Development Process** (10% of grade) | 7-step process, timeline, Git/PR workflow, weekly updates, main challenges and how we solved them | Sokthearith | ~0.5 min |
| 5 | **Conclusion & Future Improvement** | What we'd add with more time: anything not finished (platforms, helicopter model, etc.) | Chhunhour | ~0.5 min |
| 6 | **Demo Playthrough** | Recorded video (safer than live), live play only as backup | Chhunhour | ~1.5–2 min |

- [ ] **Rehearse Wed evening with a timer.** The talk + demo must fit in 7 minutes.
- [ ] Bring: slides PDF, video file **offline** (don't rely on Wi-Fi), the build on a USB drive.
- [ ] **Q&A prep:** everyone must be able to explain their own scripts and answer "why did you do it this way?". Saoly's `docs/SAOLY_WATER_DEFENSE_GUIDE.md` is a good model; write a short one for your part if you can.

---

## 11. Final submission checklist (Wed Dec 23)

- [ ] All PRs merged into `main`, final commit pushed
- [ ] Section 9 fresh clone test passed
- [ ] README: links (final video + Release), status table, controls, setup requirements, all credits
- [ ] GDD and roadmap match the real game
- [ ] Windows build `.zip` tested (start → finish), in GitHub Release
- [ ] Linux build `.zip` (macOS only if built)
- [ ] Demo video 2–3 min, with sound, link works when logged out
- [ ] Slide deck PDF (or URL)
- [ ] Submitted on elearning.cadt.edu.kh: **slides (PDF/URL) + demo video + GitHub URL + build**

---

## 12. If we run out of time (cut list, in this order)

1. Occlusion culling / other graphics bonus.
2. Floating / crumbling platforms (keep the static route).
3. Menu music, swim stroke and surfacing gasp sounds.
4. macOS build (Windows + Linux is enough, but update README + slides).
5. Footstep variants (use one footstep clip).

Anything cut → mention it on the **Future Improvement** slide (FAQ Q4).

**Never cut:** storm ambience, splash, heartbeat, shark sounds, victory/game over sounds, a working Windows build, the demo video, the slides PDF, a correct README.
