# Endless Runner 2D

A complete, production-ready 2D endless runner for **Unity 6 (6000.7.1f1)** built with
URP 2D, the new Input System and uGUI. Run, jump, double-jump, grab coins and dodge
rocks, spikes, crates and tree stumps while the world speeds up around you. The project
ships with hand-generated pixel art, synthesized music/SFX, animations, prefabs, a fully
wired `MainScene`, an Editor setup/validation tool and a Play Mode test suite.

![Unity](https://img.shields.io/badge/Unity-6000.7.1f1-black) ![Platforms](https://img.shields.io/badge/platforms-Windows%20%7C%20Android-blue) ![Tests](https://img.shields.io/badge/PlayMode%20tests-9%20passing-brightgreen)

---

## Screenshots

| Main Menu | Gameplay |
|:---:|:---:|
| <img src="docs/Screenshots/Main-Menu.png" width="480" alt="Main menu"> | <img src="docs/Screenshots/Running.png" width="480" alt="Gameplay"> |

<p align="center">
  <img src="docs/Screenshots/Game-Over.png" width="640" alt="Game over screen">
</p>

<p align="center">
  <img src="docs/Screenshots/Endless-Runner-Gameplay.gif" width="720" alt="Gameplay preview">
  <br>
  <em>Gameplay preview</em>
</p>

---

## Quick start

1. Open the project folder in **Unity 6 (6000.7.1f1)** through Unity Hub.
2. Open `Assets/Scenes/MainScene.unity` (double-click it in the Project window).
3. Press **Play**.

There is no manual Inspector wiring required. Everything is already referenced in the
scene and prefabs. If the project has never been opened on this machine, the first import
takes a minute while Unity builds its `Library` cache.

> **Rebuilding / regenerating:** the menu **Tools ▸ Endless Runner** contains one-click
> actions for rebuilding everything (art, audio, materials, animations, prefabs, atlases,
> scene, project settings), regenerating art/audio/atlases individually, rebuilding only
> the scene, and validating the whole project. See [Setup & Architecture](SETUP.md).

---

## Features

| Area | What is included |
|------|------------------|
| **Core loop** | Automatic running, one jump + optional double jump, coyote time, jump buffering, variable fall cap. The run ends only when an obstacle is hit. |
| **Obstacles** | Rock, Spike, Crate and Tree Stump. Each has its own prefab, collider, weight and difficulty unlock point. Later, pairs of obstacles can spawn. |
| **Coins** | Animated spinning coins spawned in lines, arcs and high lines; +1 coin and +25 score each. |
| **Difficulty** | Speed ramps 6 → 14 over 1400 m and the obstacle spawn interval shrinks 2.2 s → 0.95 s while new obstacle types unlock. |
| **Scoring** | `score = floor(distance × 5) + coins × 25`. High score and total coins persist in `PlayerPrefs`. |
| **Infinite world** | Nine recycled ground chunks, three-tile parallax background layers (mountains, clouds, trees) plus a static sky, all moved without allocations and aligned to a single ground line (`y = 0`). |
| **UI** | Main Menu, HUD (score, distance, coins, best, pause), Pause, Game Over (final score, coins, best, new-best badge, restart, main menu), Settings (Master / Music / SFX volume sliders) with animated show/hide transitions and safe-area support. |
| **Audio** | Procedurally synthesized menu music and gameplay music with cross-fade, plus 7 SFX (jump, double jump, land, coin, hit, game over, button click). |
| **VFX** | Run dust (particles emitted on jump/land), coin pickup sparkle, death burst, new-best confetti, camera shake on death, button punch scaling and screen slide/scale animations. |
| **Input** | Touch anywhere (outside UI) or on-screen **JUMP** button, mouse click, keyboard (`Space` / `W` / `↑` jump, `Esc` / `P` pause), gamepad (`A`/Cross jump, `Start` pause). |
| **Performance** | Object pooling for coins, obstacles and screen-space particles, position-recycled ground chunks and parallax tiles; Sprite Atlases; unlit `Sprites/Default` materials with GPU instancing; cached component references; throttled HUD text refresh; no per-frame `Find`/`Instantiate`/LINQ in gameplay. |

---

## Controls

| Action | Keyboard | Mouse | Touch | Gamepad |
|--------|----------|-------|-------|---------|
| Jump / Double jump | `Space`, `W`, `↑` | Left click on the game | Tap anywhere on the game | `A` / Cross (South) |
| Pause / Resume | `Esc`, `P` | Pause button | Pause button | `Start` |
| Menus | Mouse / keyboard navigation | Click | Tap | Stick / D-pad + South |

*Double jump:* press jump again while airborne (one extra jump per airtime).
*On-screen Jump button:* shown automatically on mobile (`Application.isMobilePlatform`).
To show it in the Editor or on desktop for testing, tick **Show Touch Controls In Editor**
on the `UIManager` component on the `Canvas` object.

---

## How to play

- You start on the Main Menu; press **PLAY** to begin.
- The world scrolls left and speeds up the longer you survive. The camera follows the
  player with an offset of `(3.5, 2)` so the frog stays left of centre, and a dead zone
  that ignores normal jump heights (the horizon stays still).
- Jump over (or double-jump over) obstacles. Touching any obstacle kills the frog, plays
  the hit sound, shakes the camera and shows **GAME OVER** about a second later.
- Collect coins for bonus points. New best scores display a **NEW BEST!** badge and fire
  confetti.
- Pause at any time for Resume / Restart / Settings / Main Menu. Restart and Main Menu
  reuse the same scene instantly (no scene reload).

### Scoring & persistence

| PlayerPrefs key | Meaning |
|-----------------|---------|
| `EndlessRunner.HighScore` | Best run score |
| `EndlessRunner.TotalCoins` | Coins collected across all runs |
| `EndlessRunner.MasterVolume` | Master volume (0..1, default 1.0) |
| `EndlessRunner.MusicVolume` | Music volume (0..1, default 0.55) |
| `EndlessRunner.SfxVolume` | SFX volume (0..1, default 0.8) |

---

## Scene alignment

Everything in `MainScene` is laid out against one reference: the **ground line at `y = 0`**.
The Main Camera starts at `(1, 2, -10)` with orthographic size `5`, so the visible area is
`y = -3 … +7` (ground fills the bottom 3 units, sky the top 7). On 16:9 the view spans
about `x = -7.9 … +9.9`.

| Object | Position | Why it lines up |
|--------|----------|-----------------|
| `Main Camera` | `(1, 2, -10)`, Ortho size `5` | Player starts at `(-2.5, 0)` + follow offset `(3.5, 2)` = `(1, 2)` |
| `Environment/Ground/GroundChunk_0..8` | `y = 0`, `x = -15, -11, … 17` | 4-unit-wide chunks (top-centre pivot), no gaps |
| `Environment/GroundCollider` | `(0, -1.5)`, box `80 × 3` | Top surface exactly at `y = 0` |
| `Environment/Background/Sky` | `(1, 2)`, 32 × 18 units | Centre-pivoted, covers the whole view |
| `…/Mountains_Tile_0..2` | `y = 0`, `x = -31, 1, 33` | Bottom-left pivot; art rises from the ground to `y ≈ 5.4` |
| `…/Clouds_Tile_0..2` | `y = 0.9`, `x = -31, 1, 33` | Bottom ~2 units of the sprite are transparent; clouds appear at `y ≈ 3 … 7` |
| `…/Trees_Tile_0..2` | `y = 0`, `x = -31, 1, 33` | Bottom-left pivot; trunks meet the grass, tops at `y ≈ 4.3` |
| `Spawners/CoinSpawner` | `(0, 0, 0)` | No visual; coins spawn at the camera's right edge + 3 at heights measured from the ground line (`1.25` line, `1.25–2.7` arc, `3.0` high line) |

Parallax layer Y values are measured from the ground line, **not** the camera centre —
placing them near `y = 4–5` makes them float above the grass and clip the top edge of the
screen. The same values live in `SceneBuilder.cs` (so regenerating the scene keeps the
alignment) and are enforced by `Tools ▸ Endless Runner ▸ Validate Project`.

---

## Project structure

```
Assets/
├── Scenes/MainScene.unity          # The only scene; already in Build Settings
├── Scripts/                        # Runtime code — namespace EndlessRunner
│   ├── EndlessRunner.Runtime.asmdef
│   ├── Camera/                     # CameraFollow, CameraShake
│   ├── Environment/                # GroundScroller, ParallaxLayer, MovingWorldObject,
│   │                               # Obstacle, Coin, ObstacleSpawner, CoinSpawner
│   ├── Managers/                   # GameManager, ScoreManager, DifficultyManager,
│   │                               # AudioManager, ParticleFXManager
│   ├── Player/                     # PlayerController, PlayerAnimator, PlayerShadow
│   ├── UI/                         # UIManager, UIScreen, HUDView, SettingsView,
│   │                               # JumpButton, ButtonPunch, SafeAreaFitter
│   └── Utilities/                  # GameConstants, Singleton, ObjectPool,
│                                   # PooledObject, InputService
├── Editor/
│   ├── EndlessRunner.Editor.asmdef
│   └── Setup/                      # Editor-only generators, scene builder, setup pipeline, validator
├── Tests/PlayMode/                 # Play Mode NUnit tests (EndlessRunner.Tests)
├── Prefabs/                        # Player, Coin, Obstacles/{Rock,Spike,Crate,TreeStump}
├── Animations/                     # Clips + Player.controller / Coin.controller
├── Sprites/                        # Generated art + packed SpriteAtlases
│   ├── Background/ Coins/ Ground/ Obstacles/ UI/
│   ├── GameplayAtlas.spriteatlas   # World sprites (56 sprites)
│   └── UIAtlas.spriteatlas         # UI sprites (8 sprites)
├── Audio/Music/ Audio/SFX/         # Synthesized WAV files
├── Materials/                      # 4 unlit Sprite materials + ZeroFriction physics material
└── Pixel Adventure 1/              # Source art pack (Ninja Frog, traps, crates, shadow)

README.md                           # This file (project root)
SETUP.md                            # Architecture, Inspector values, manual setup guide
```

### Runtime script reference

| Script | Responsibility |
|--------|----------------|
| `GameManager` | State machine (`MainMenu → Playing → Paused / Dying → GameOver`), owns the run lifecycle, connects all systems, commits scores. Execution order −100. |
| `ScoreManager` | Distance, score, coins, high score and total coins; fires `Changed`. |
| `DifficultyManager` | Maps distance to normalized difficulty, scroll speed and spawn interval. |
| `AudioManager` | Music cross-fade, SFX one-shots, master/music/SFX volumes. Execution order −90. |
| `ParticleFXManager` | Plays the pre-built coin, death and confetti particle systems at a position. |
| `InputService` | Reads keyboard/mouse/touch/gamepad directly from the new Input System and raises `JumpRequested` / `PauseRequested`. Execution order −200. |
| `PlayerController` | Physics-based run/jump/double jump, ground check, coyote time, jump buffer, fall cap, obstacle death. |
| `PlayerAnimator` | Drives the Animator parameters (`Speed`, `Grounded`, `VerticalSpeed`, `DoubleJump`, `Die`). |
| `PlayerShadow` | Keeps the ground shadow under the player and fades/shrinks it with height. |
| `GroundScroller` | Moves and recycles the ground chunks, scrolling at the current run speed. |
| `ParallaxLayer` | Scrolls three background tiles at a fraction of the world speed and wraps them seamlessly. |
| `MovingWorldObject` | Base class for pooled obstacles and coins: moves left, despawns off-screen. |
| `Obstacle` | Trigger detection: hitting the player calls `GameManager.HandlePlayerDeath`. |
| `Coin` | Trigger detection: adds coins/score, plays the sparkle and despawns. |
| `ObstacleSpawner` | Weighted, difficulty-gated obstacle spawning with optional pairs. |
| `CoinSpawner` | Spawns coin lines, arcs and high lines ahead of the camera. |
| `ObjectPool` / `PooledObject` | Generic LIFO pool with prewarm, active/inactive counts and `Despawn`. |
| `UIManager` | Wires every button, listens to `GameManager.StateChanged` and `ScoreManager.Changed`, switches screens and updates labels. |
| `UIScreen` | CanvasGroup alpha + scale show/hide animations for a screen. |
| `HUDView` | Formats and refreshes score, distance, coins and best labels. |
| `SettingsView` | Binds Master/Music/SFX sliders to `AudioManager` and shows percentages. |
| `JumpButton` | `OnPointerDown` jump request for the on-screen button (instant response). |
| `ButtonPunch` | Press-scale animation for buttons. |
| `SafeAreaFitter` | Fits the UI root inside mobile safe areas (notches, rounded corners). |
| `CameraFollow` | Smoothed follow with dead zone; only chases the player while `Playing`. |
| `CameraShake` | Trauma-based additive shake/rotation read by `CameraFollow`. |
| `Singleton<T>` | Lightweight singleton base with `Instance` lookup and cleanup in `OnDestroy`. |
| `GameConstants` | Tags, layers, sorting layers, PlayerPrefs keys and `PhysicsSetup.Apply()`. |

---

## Running tests

Play Mode tests cover: initial Main Menu state/music, starting a run and score growth,
jump + double jump, coin pickup and pool recycling, obstacle death → Game Over → high
score commit → restart, pause/resume, audio volume mixing, object pool instance reuse,
and difficulty scaling.

**In the Editor:** `Window ▸ General ▸ Test Runner` → **PlayMode** tab → **Run All**.

**From the command line (macOS/Linux/Windows):**

```bash
Unity -batchmode -projectPath "<project>" \
      -runTests -testPlatform PlayMode \
      -testResults TestResults/playmode.xml
```

`Tools ▸ Endless Runner ▸ Validate Project` runs a read-only scene/asset/Inspector audit
(including the background/ground alignment rules described above) and logs
`[EndlessRunner] Validation PASSED` (or a list of every problem).

---

## Building the game

### Windows (Standalone)

1. `File ▸ Build Profiles` (or `Build Settings`) → select **Windows** → switch platform if needed.
2. Ensure `Scenes/MainScene` is checked (it is the only scene in the list).
3. Click **Build** and choose an output folder (e.g. `Builds/Windows/EndlessRunner2D.exe`).

### Android

1. Install **Android Build Support** (with SDK/NDK and OpenJDK) through Unity Hub for 6000.7.1f1.
2. `File ▸ Build Profiles` → select **Android** → switch platform.
3. Recommended Player Settings:
   - **Orientation:** Landscape Left (portrait is already disabled in `ProjectSettings`).
   - **Minimum API Level:** 26 (already configured).
   - **Scripting Backend:** IL2CPP; **Target Architectures:** ARM64 (mandatory for Play Store).
   - **Package name:** `com.portfolio.endlessrunner2d` (already configured for Android/Standalone).
4. Connect a device or build an `.apk`/`.aab` via **Build**.

> The project uses the **new Input System only** (`activeInputHandler = 1`), which works on
> both Windows and Android. If you add legacy `Input` API calls, change *Active Input
> Handling* in `Project Settings ▸ Player`.

### Notes for other platforms

- **iOS**: same landscape orientation; IL2CPP is already the default.
- **WebGL**: works with the same assets; use WebGL 2 and leave compression to Unity.

---

## Performance notes

- **Object pooling:** obstacles (3 prewarmed / 10 max each), coins (18 / 60), ground chunks
  and all ParticleSystems are created once. Gameplay never calls `Instantiate`/`Destroy`.
- **Sprite Atlases:** `GameplayAtlas.spriteatlas` packs background tiles, ground, generated
  obstacles, coins and the used source sprites (Ninja Frog frames, spike, rock, crate,
  shadow). `UIAtlas.spriteatlas` packs every UI sprite. Both are `Include in Build` and
  packed with Point filtering, no rotation, 4 px padding.
- **Materials:** four `Sprites/Default` (unlit) materials with GPU instancing. No lights,
  no shadows, no post-processing are required by the 2D renderer.
- **Minimal garbage:** cached component references in `Awake`, non-alloc physics queries,
  reusable particle systems (`Emit`/`Play`), HUD labels refreshed ~12×/s with
  `hudRefreshInterval = 0.08`, `Changed` events only fire when values actually change.
- **Frame pacing:** `GameManager` sets `Application.targetFrameRate = 60` (configurable)
  and `vSyncCount = 0` on startup; set `targetFrameRate` to 30 for very low-end devices.
- **Mobile niceties:** auto-pause when the app is backgrounded, screen never sleeps during
  play, safe-area aware HUD.

---

## Tuning quick reference

All values are serialized and editable in the Inspector (or in `SceneBuilder.cs` /
`PrefabBuilder.cs` if you prefer to regenerate):

| Where | Field | Default | Effect |
|-------|-------|---------|--------|
| `Managers/DifficultyManager` | `baseSpeed` / `maxSpeed` | 6 / 14 | Scroll speed at start / max difficulty |
| | `rampDistance` | 1400 | Metres to reach max difficulty |
| | `baseSpawnInterval` / `minSpawnInterval` | 2.2 / 0.95 | Seconds between obstacle spawns |
| `Managers/ScoreManager` | `pointsPerMetre` / `pointsPerCoin` | 5 / 25 | Score formula weights |
| `Managers/GameManager` | `targetFrameRate` | 60 | Mobile frame cap |
| | `gameOverDelay` | 1.0 | Delay before the Game Over screen |
| | `deathShakeTrauma` | 0.7 | Camera shake strength on death |
| `Player` (prefab) | `jumpForce` / `doubleJumpForce` | 11.5 / 9.5 | Jump velocities |
| | `gravityScale` / `maxFallSpeed` | 4 / 24 | Fall feel and terminal velocity |
| | `coyoteTime` / `jumpBufferTime` | 0.1 / 0.12 | Forgiveness timings |
| `Spawners/ObstacleSpawner` | `entries[i].unlockAt` | Rock 0.32, Spike 0, Crate 0.14, TreeStump 0.5 | When each obstacle unlocks |
| | `entries[i].weight` | 1.0, 1.0, 0.95, 0.9 | Relative spawn weight |
| | `doubleObstacleChance` / `doubleObstacleUnlock` | 0.22 / 0.35 | Pair spawns |
| `Main Camera` | `CameraFollow.offset` | (3.5, 2) | Camera position relative to player |
| | `deadZone` | (0.2, 3) | Vertical/horizontal follow dead zone |
| | `CameraShake.maxOffset` / `maxRotation` | 0.45 / 2.5 | Shake magnitudes |
| `Environment/Background` | tile `y` | Mountains `0`, Clouds `0.9`, Trees `0` | Parallax layer height above the ground line |
| `Spawners/CoinSpawner` | `lineHeight` / `arcPeakHeight` / `highLineHeight` | 1.25 / 2.7 / 3.0 | Coin heights above the ground line |
| `Canvas` (`UIManager`) | `showTouchControlsInEditor` | false | Show on-screen JUMP in editor |
| | `hudRefreshInterval` | 0.08 | HUD text refresh period |
| `Managers/AudioManager` | `defaultMasterVolume` / `defaultMusicVolume` / `defaultSfxVolume` | 1.0 / 0.55 / 0.8 | Initial volumes |
| | `crossfadeDuration` | 0.35 | Music cross-fade time |

---

## Setup tool & detailed documentation

See **[SETUP.md](SETUP.md)** for:

- Complete scene hierarchy and every Inspector value.
- Layer, tag, sorting layer, physics, input, animation and audio setup.
- How the generator pipeline works and how to run it from the menu or in batch mode.
- How to add new obstacles, coins, UI screens or sounds.

---

## Credits

- Character, trap, crate and shadow sprites from the **Pixel Adventure 1** pack included
  in the project.
- Backgrounds, ground tile, tree stump, coins, UI panels/icons, particle texture, music
  and sound effects are generated procedurally by the project's own editor scripts
  (`ArtGenerator.cs`, `AudioGenerator.cs`), so the project is self-contained and
  redistributable.
