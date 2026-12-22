# Endless Runner 2D — Setup, Architecture & Inspector Reference

This document explains **exactly how the project is put together**: every project
setting, layer, prefab value, scene object and Inspector reference. Everything listed
here is produced automatically by the one-click setup tool, so you can both verify the
project and rebuild it from the generators if you change the source assets.

- For gameplay, controls, build steps and tuning, see [README.md](README.md).
- All generators live in `Assets/Editor/Setup/` and are exposed under
  **Tools ▸ Endless Runner**.

---

## 1. Requirements

| Item | Version / notes |
|------|-----------------|
| Unity Editor | **6000.7.1f1** (Unity 6.1). Any newer 6000.x should also work. |
| Packages | URP `17.7.0`, Input System `6.7.0`, uGUI `2.7.0`, 2D Sprite `1.0.0`, Test Framework `1.9.0` (all in `Packages/manifest.json`) |
| Input handling | **Input System Package (New) only** (`ProjectSettings.activeInputHandler = 1`) |
| Color space | Linear |
| Render pipeline | URP with the 2D Renderer (camera has `UniversalAdditionalCameraData`) |

No TextMeshPro import is required: the UI uses Unity's built-in legacy `Text` with
`Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.

---

## 2. One-click setup tool

**Menu:** `Tools ▸ Endless Runner`

| Menu item | What it does |
|-----------|--------------|
| **Rebuild Everything** | Runs the full pipeline in dependency order, then validates. |
| **Regenerate Art Only** | Regenerates all generated PNGs, re-imports them, configures the source sheets and repacks the Sprite Atlases. |
| **Regenerate Audio Only** | Regenerates all music/SFX WAV files and re-applies audio import settings. |
| **Rebuild Sprite Atlases Only** | Recreates and repacks `GameplayAtlas` and `UIAtlas`. |
| **Rebuild Scene Only** | Rebuilds `Assets/Scenes/MainScene.unity`, updates build settings and validates. |
| **Validate Project** | Read-only audit of tags, layers, assets, prefabs, scene wiring and UI. Logs `Validation PASSED` or lists every problem. |

### Full pipeline order (`ProjectSetup.BuildAll`)

1. `ProjectConfigurator.ConfigureTagManager()` — tags, physics layers, sorting layers.
2. `ProjectConfigurator.ConfigurePlayerSettings()` — product name, orientation, ids.
3. `ArtGenerator.GenerateAll()` — writes every generated PNG (sky, parallax layers, ground tile, coin frames, tree stump, particle dot, panel, button, icons).
4. `SpriteImportSettings.ConfigureSourceSprites()` — pixel-perfect import settings for the used Pixel Adventure sheets (Ninja Frog 32 PPU; spike/rock/crate/shadow 16 PPU).
5. `AudioGenerator.GenerateAll()` — writes the two music tracks and seven SFX WAVs, then imports them.
6. `MaterialBuilder.CreateAll()` — the four unlit sprite materials + the frictionless `PhysicsMaterial2D`.
7. `AnimationBuilder.BuildAll()` — seven animation clips, `Player.controller`, `Coin.controller`.
8. `PrefabBuilder.BuildAll()` — `Player`, `Coin`, `Rock`, `Spike`, `Crate`, `TreeStump`.
9. `SpriteAtlasBuilder.BuildAll()` — recreates and packs `GameplayAtlas` and `UIAtlas`.
10. `SceneBuilder.BuildScene()` — builds and saves `MainScene.unity`.
11. `ProjectConfigurator.ConfigureBuildSettings()` — sets `MainScene` as the only build scene.
12. `ProjectValidator.Validate()` — verifies the result.

### Command line

```bash
# Rebuild everything + validate (exits 0 on success, 1 on failure)
Unity -batchmode -quit -projectPath "<project>" \
      -executeMethod EndlessRunner.EditorTools.ProjectSetup.BuildAllBatch \
      -logFile build.log

# Validate only
Unity -batchmode -quit -projectPath "<project>" \
      -executeMethod EndlessRunner.EditorTools.ProjectSetup.ValidateBatch \
      -logFile validate.log

# Play Mode tests
Unity -batchmode -projectPath "<project>" \
      -runTests -testPlatform PlayMode \
      -testResults TestResults/playmode.xml -logFile tests.log
```

> `Regenerate Art/Audio` and `Rebuild Scene` overwrite the generated assets and
> `MainScene.unity`. Make manual scene edits either in the builders or accept that the
> next rebuild replaces them.

---

## 3. Project settings

### 3.1 Tags (`Project Settings ▸ Tags and Layers`)

| Tag | Used by |
|-----|---------|
| `Obstacle` | Rock, Spike, Crate, TreeStump prefabs |
| `Coin` | Coin prefab |
| `Ground` | Ground collider (optional tag on the static ground) |
| `Player` | **Built-in Unity tag** (not a custom tag). Applied to the Player prefab. |
| `MainCamera` | Built-in tag on the Main Camera. |

### 3.2 Physics layers

| Index | Name | Used by |
|-------|------|---------|
| 6 | `Player` | Player prefab, PlayerShadow |
| 7 | `Ground` | GroundCollider, Ground chunks |
| 8 | `Obstacle` | All obstacle prefabs |
| 9 | `Coin` | Coin prefab |
| 10 | `Background` | Parallax objects (no colliders) |

Layer constants are in `GameConstants.cs` (`GameLayers`).

### 3.3 Sorting layers (back → front)

| Order | Name | Unique ID |
|-------|------|-----------|
| 0 | `Default` | 0 |
| 1 | `Background` | 1001 |
| 2 | `Ground` | 1002 |
| 3 | `World` | 1003 |
| 4 | `Player` | 1004 |
| 5 | `Foreground` | 1005 |

Renderer sorting used in the scene:

| Object | Sorting layer | Order |
|--------|---------------|-------|
| Sky, Mountains, Clouds, Trees | `Background` | 0, 10, 20, 30 |
| Ground chunks | `Ground` | 0 |
| PlayerShadow | `World` | −2 |
| Rock / Spike / Crate / TreeStump `Visual` | `World` | 4 |
| Coin `Visual` | `World` | 6 |
| Dust, CoinBurst, DeathBurst, Confetti particles | `World` | 2, 8, 9, 10 |
| Player `Visual` | `Player` | 0 |

### 3.4 Physics 2D

`PhysicsSetup.Apply()` (called from `GameManager.OnSingletonAwake`) disables these layer
pairs at startup so the collision matrix is always correct:

| Pair | Collides? |
|------|-----------|
| Obstacle ↔ Obstacle | No |
| Coin ↔ Coin | No |
| Coin ↔ Ground | No |
| Coin ↔ Obstacle | No |
| Ground ↔ Ground | No |
| Player ↔ Ground | Yes (player capsule vs `GroundCollider`) |
| Player ↔ Obstacle | Yes (trigger detection) |
| Player ↔ Coin | Yes (trigger detection) |

Other 2D settings: **Gravity** default (0, −9.81), **Layer Collision Matrix** defaults —
the runtime calls above override the relevant pairs.

### 3.5 Player settings (`ProjectSettings.asset`)

| Setting | Value |
|---------|-------|
| Company Name | `EndlessRunner` |
| Product Name | `Endless Runner 2D` |
| Default screen width × height | 1920 × 1080 |
| Default orientation | `LandscapeLeft` |
| Allowed auto-rotate | Portrait: off, Portrait upside-down: off, Landscape left: on, Landscape right: on |
| Run In Background | On |
| Application identifiers (Standalone, Android, iOS) | `com.portfolio.endlessrunner2d` |
| Android min SDK | 26 |
| Color space | Linear |

Recommended for Android builds (not changed by the script so desktop settings stay
intact): **Scripting Backend = IL2CPP**, **Target Architectures = ARM64**.

### 3.6 Build settings (`EditorBuildSettings.asset`)

| Enabled | Scene |
|---------|-------|
| ✔ | `Assets/Scenes/MainScene.unity` |

---

## 4. Art & audio assets

### 4.1 Generated sprites (`ArtGenerator.cs`)

| Asset | Size | PPU | Pivot | Notes |
|-------|------|-----|-------|-------|
| `Sprites/Background/Sky.png` | 512×288 | 16 | Centre (0.5, 0.5) | 32×18 world units, centred on camera at (1, 2). Gradient mapped to visible rows, sun upper-right at pixel (338,168), stars. |
| `Sprites/Background/Mountains.png` | 512×160 | 16 | Bottom-left | 32×10 units; opaque ridge pixels occupy the bottom ~5.4 units (rows 73–160). |
| `Sprites/Background/Clouds.png` | 512×128 | 16 | Bottom-left | 32×8 units; cloud pixels sit ~2.1–6.1 units above the sprite bottom (rows 34–97 from bottom). |
| `Sprites/Background/Trees.png` | 512×128 | 16 | Bottom-left | 32×8 units; opaque tree pixels occupy the bottom ~4.3 units (rows 59–128). |
| `Sprites/Ground/GroundTile.png` | 64×48 | 16 | Top-centre (0.5, 1) | 4×3 units; grass top row sits exactly at the object's y. |
| `Sprites/Coins/Coin_0..7.png` | 16×16 | 16 | Centre | 8-frame spin. |
| `Sprites/Obstacles/TreeStump.png` | 24×16 | 16 | Centre | Generated stump with rings and moss. |
| `Sprites/UI/Panel.png` | 48×48 | 100 | Centre, 9-slice border 12 | Rounded dark panel. |
| `Sprites/UI/Button.png` | 48×48 | 100 | Centre, 9-slice border 13 | Rounded button with bevel/highlight. |
| `Sprites/UI/{Coin,Pause,Play,Home,Restart,Jump}Icon.png` | 32×32 | 16 | Centre | White icons tinted by the UI. |
| `Sprites/UI/ParticleDot.png` | 16×16 | — (Default texture, bilinear) | — | Soft round particle texture, referenced by `ParticleDot.mat` only (not a Sprite). |

All generated sprites are imported as **Sprite (Single)**, Point filter, uncompressed,
no mipmaps, Full Rect, no fallback physics shape.

### 4.2 Sprite Atlases (`SpriteAtlasBuilder.cs`)

| Atlas | Packables | Sprites | Settings |
|-------|-----------|---------|----------|
| `Sprites/GameplayAtlas.spriteatlas` | Folders `Sprites/Background`, `Sprites/Ground`, `Sprites/Obstacles`, `Sprites/Coins` + the 6 Ninja Frog sheets, spike, rock, crate, shadow | 56 | Include in Build ✔, padding 4, block offset 1, rotation off, tight packing off, alpha dilation off, Point filter, no mipmaps, not readable |
| `Sprites/UIAtlas.spriteatlas` | Folder `Sprites/UI` | 8 | Same settings |

After creation the builder calls `SpriteAtlasUtility.PackAtlases(atlases, activeBuildTarget, false)`.

### 4.3 Source pack import settings (`ImportSettings.cs`)

`Assets/Pixel Adventure 1/...` sheets keep their slicing (`spriteMode: 2` for multi-frame
sheets; single-frame sheets stay `spriteMode: 1`). Applied settings:

- Ninja Frog sheets (Idle, Run, Jump, Fall, Double Jump, Hit): **32 PPU**.
- `Traps/Spikes/Idle.png`, `Traps/Rock Head/Idle.png`, `Items/Boxes/Box1/Idle.png`, `Other/Shadow.png`: **16 PPU**.
- Point filter, uncompressed, no mipmaps, Full Rect, max texture size 2048.

### 4.4 Audio (`AudioGenerator.cs`)

| Clip | Path | Import |
|------|------|--------|
| Menu theme | `Audio/Music/MenuTheme.wav` | Streaming, Vorbis quality 0.65, background load, doesn't preload, mono |
| Gameplay theme | `Audio/Music/GameplayTheme.wav` | same as above |
| Jump, DoubleJump, Land, Coin, Hit, GameOver, ButtonClick | `Audio/SFX/*.wav` | Decompress On Load, PCM, quality 1.0, preload, mono |

All sounds are synthesized at 44.1 kHz, 16-bit mono and written by `AudioGenerator`.

---

## 5. Materials (`MaterialBuilder.cs`)

All four use the built-in unlit **`Sprites/Default`** shader, with **GPU Instancing on**
and render queue Transparent (3000):

| Asset | Texture | Tint |
|-------|---------|------|
| `Materials/WorldSprite.mat` | — (sprites supply their own texture) | white |
| `Materials/PlayerSprite.mat` | — | white |
| `Materials/BackgroundSprite.mat` | — | white |
| `Materials/ParticleDot.mat` | `Sprites/UI/ParticleDot.png` | white |

`Materials/ZeroFriction.physicsMaterial2D`: friction 0, bounciness 0 — assigned to the
Player's `CapsuleCollider2D` so the player never sticks to the ground or walls.

---

## 6. Animations (`AnimationBuilder.cs`)

### 6.1 Clips (`Assets/Animations/`)

All clips animate `SpriteRenderer.m_Sprite` on the same GameObject that holds the Animator.

| Clip | Source sheet | FPS | Frames | Loop |
|------|--------------|-----|--------|------|
| `Player_Idle.anim` | `Ninja Frog/Idle (32x32).png` | 10 | 11 | ✔ |
| `Player_Run.anim` | `Run (32x32).png` | 15 | 12 | ✔ |
| `Player_Jump.anim` | `Jump (32x32).png` | 12 | 1 | ✘ |
| `Player_Fall.anim` | `Fall (32x32).png` | 12 | 1 | ✘ |
| `Player_DoubleJump.anim` | `Double Jump (32x32).png` | 14 | 6 | ✘ |
| `Player_Die.anim` | `Hit (32x32).png` | 12 | 7 | ✘ |
| `Coin_Spin.anim` | `Coin_0..7.png` | 12 | 8 | ✔ |

### 6.2 `Player.controller`

Parameters:

| Name | Type | Set by |
|------|------|--------|
| `Speed` | Float | `PlayerAnimator.SetLocomotion` (1 while running, 0 when idle/dead) |
| `Grounded` | Bool | ground check result |
| `VerticalSpeed` | Float | Rigidbody2D vertical velocity |
| `DoubleJump` | Trigger | `PlayerAnimator.PlayDoubleJump()` |
| `Die` | Trigger | `PlayerAnimator.PlayDeath()` |

States: `Idle` (default), `Run`, `Jump`, `Fall`, `DoubleJump`, `Die`.

Transitions:

| From → To | Duration | Conditions |
|-----------|----------|------------|
| Idle → Run | 0.06 | `Speed > 0.5` |
| Run → Idle | 0.06 | `Speed < 0.5` |
| Idle/Run → Jump | 0.04 | `Grounded == false` **and** `VerticalSpeed > 0.1` |
| Jump → Fall | 0.05 | `VerticalSpeed < -0.1` |
| Jump/Fall/DoubleJump → Idle | 0.05 | `Grounded == true` and `Speed < 0.5` |
| Jump/Fall/DoubleJump → Run | 0.05 | `Grounded == true` and `Speed > 0.5` |
| DoubleJump → Fall | 0.08 | exit time 0.65, `VerticalSpeed < -0.1` |
| Any State → DoubleJump | 0.03 | `DoubleJump` trigger |
| Any State → Die | 0.03 | `Die` trigger |

All transitions have fixed duration, offset 0, `canTransitionToSelf = false`.

### 6.3 `Coin.controller`

Single state `Spin` (default) playing `Coin_Spin.anim`.

---

## 7. Prefabs (`PrefabBuilder.cs`)

### 7.1 `Assets/Prefabs/Player.prefab`

Root `Player` — tag `Player`, layer `Player` (6):

| Component | Settings |
|-----------|----------|
| `Rigidbody2D` | Dynamic, Gravity Scale **4**, Freeze Rotation Z ✔, Collision Detection **Continuous**, Interpolate, Never Sleep |
| `CapsuleCollider2D` | Direction Vertical, Size (0.56, 0.9), Offset (0, 0.47), Material `ZeroFriction` |
| `AudioSource` | Play On Awake ✘, Loop ✘, Spatial Blend 0 |
| `PlayerAnimator` | `animator` → `Visual/Animator` |
| `PlayerController` | see table below |

Children:

| Child | Local position | Components |
|-------|----------------|------------|
| `Visual` | (0, 0.5, 0) | `SpriteRenderer` (first Idle frame, `PlayerSprite.mat`, sorting layer `Player`, order 0), `Animator` (`Player.controller`, Apply Root Motion ✘, Culling Mode Always Animate) |
| `GroundCheck` | (0, 0.03, 0) | Empty transform (overlaps the ground top) |
| `DustParticles` | (−0.32, 0.07, 0) | `ParticleSystem`: looping, Play On Awake ✘, max 60, lifetime 0.35–0.55, speed 0.2–0.6, size 0.13–0.25, world space, emission 18/s, shape Circle r 0.06, Velocity Over Lifetime (x −1.9..−0.9, y 0.05..0.45, z 0 — all Two Constants), fade-out and size curves; `ParticleDot.mat`, World order 2 |

`PlayerController` values:

| Field | Value |
|-------|-------|
| `jumpForce` | 11.5 |
| `doubleJumpForce` | 9.5 |
| `doubleJumpEnabled` | ✔ |
| `gravityScale` | 4 |
| `maxFallSpeed` | 24 |
| `groundCheck` | `GroundCheck` child transform |
| `groundCheckRadius` | 0.14 |
| `groundMask` | `Ground` (layer 7 only) |
| `coyoteTime` | 0.1 |
| `jumpBufferTime` | 0.12 |
| `fallDeathY` | −8 |
| `playerAnimator` | `PlayerAnimator` |
| `dustParticles` | `DustParticles` |

### 7.2 `Assets/Prefabs/Coin.prefab`

Root `Coin` — tag `Coin`, layer `Coin` (9):

| Component | Settings |
|-----------|----------|
| `BoxCollider2D` | Trigger ✔, Size (0.62, 0.62), Offset (0, 0) |
| `Rigidbody2D` | Kinematic, simulated, Gravity Scale 0 |
| `MovingWorldObject` | defaults (uses GameManager speed) |
| `Coin` | `value` 1, `animator` → `Visual/Animator` |

Child `Visual` at (0, 0, 0), scale 0.68: `SpriteRenderer` (`Coin_0`, `WorldSprite.mat`,
sorting layer `World`, order 6), `Animator` (`Coin.controller`).

### 7.3 Obstacle prefabs (`Assets/Prefabs/Obstacles/`)

All four share: tag `Obstacle`, layer `Obstacle` (8), `BoxCollider2D` **trigger**,
`Rigidbody2D` **Kinematic** (gravity 0), `MovingWorldObject`, `Obstacle` with matching
`obstacleType`, and a `Visual` child (Empty at root origin = ground contact point) with
`SpriteRenderer` using `WorldSprite.mat`, sorting layer `World`, order 4.

| Prefab | Sprite | Visual scale | Visual y | Trigger size | Trigger offset Y | `obstacleType` |
|--------|--------|--------------|----------|--------------|------------------|----------------|
| `Rock.prefab` | `Traps/Rock Head/Idle.png` | 0.6 | 0.6 | (1.0, 0.95) | 0.5 | `Rock` (0) |
| `Spike.prefab` | `Traps/Spikes/Idle.png` | 1.0 | 0.5 | (0.8, 0.26) | 0.15 | `Spike` (1) |
| `Crate.prefab` | `Items/Boxes/Box1/Idle.png` | 1.0 | 0.625 | (1.05, 1.05) | 0.55 | `Crate` (2) |
| `TreeStump.prefab` | `Sprites/Obstacles/TreeStump.png` | 1.0 | 0.5 | (0.95, 0.6) | 0.32 | `TreeStump` (3) |

`ObstacleSpawner.entries` must stay in `ObstacleType` order: **Rock, Spike, Crate, TreeStump**.

---

## 8. Scene: `Assets/Scenes/MainScene.unity` (`SceneBuilder.cs` + `UIBuilder.cs`)

> MainScene is **generated**; rebuild it with *Tools ▸ Endless Runner ▸ Rebuild Scene Only*
> or edit `SceneBuilder.cs` / `UIBuilder.cs`.

### 8.1 Hierarchy

```
MainScene
├── Main Camera              (tag MainCamera)
├── Player                   (prefab instance, tag Player, layer Player, pos −2.5, 0, 0)
│   ├── Visual
│   ├── GroundCheck
│   └── DustParticles
├── Environment
│   ├── Background
│   │   ├── Sky
│   │   ├── Mountains  (Mountains_Tile_0..2)
│   │   ├── Clouds     (Clouds_Tile_0..2)
│   │   └── Trees      (Trees_Tile_0..2)
│   ├── Ground         (GroundChunk_0..8)
│   ├── GroundCollider
│   └── PlayerShadow
├── Managers
│   ├── DifficultyManager
│   ├── ScoreManager
│   ├── AudioManager
│   │   ├── MusicSource
│   │   └── SfxSource
│   ├── ParticleFXManager
│   ├── InputService
│   └── GameManager
├── Spawners
│   ├── ObstaclePool_Rock
│   ├── ObstaclePool_Spike
│   ├── ObstaclePool_Crate
│   ├── ObstaclePool_TreeStump
│   ├── CoinPool
│   ├── ObstacleSpawner
│   └── CoinSpawner
├── Effects
│   ├── CoinBurstFX
│   ├── DeathBurstFX
│   └── ConfettiFX
├── Canvas                   (Canvas + CanvasScaler + GraphicRaycaster + UIManager)
│   └── SafeArea             (SafeAreaFitter)
│       ├── MainMenuScreen
│       ├── HUDScreen
│       ├── TouchControls    (JUMP button — inactive unless on mobile / editor toggle)
│       ├── PauseScreen
│       ├── GameOverScreen
│       └── SettingsScreen
└── EventSystem              (EventSystem + InputSystemUIInputModule)
```

### 8.2 Main Camera

Position **(1, 2, −10)**, rotation identity.

| Component | Key values |
|-----------|------------|
| `Camera` | Orthographic ✔, Orthographic Size 5, Near 0.3, Far 100, Clear Flags Solid Color, Background (0.07, 0.05, 0.18), Allow HDR ✘, Allow MSAA ✘ |
| `AudioListener` | default |
| `UniversalAdditionalCameraData` | created via `AddComponent` (URP default) |
| `CameraShake` | `maxOffset` 0.45, `maxRotation` 2.5, `traumaDecay` 1.6, `frequency` 22 |
| `CameraFollow` | `target` → Player, `offset` (3.5, 2), `deadZone` (0.2, 3), `smoothTime` 0.14, `maxSpeed` 40, `cameraShake` → CameraShake |

`CameraFollow` only chases the target while `GameManager.State == Playing`; during
pause, death and Game Over the camera holds its position (shake still applies).

### 8.3 Environment

**Background** (root at 0,0,0):

| Object | Position | Sprite | Sorting order |
|--------|----------|--------|---------------|
| `Sky` | (1, 2, 0) | `Sky.png` (centre pivot, 32×18 units) | Background, 0 |
| `Mountains` (`ParallaxLayer`, `speedMultiplier` 0.12) | children at x = camX + (−32, 0, +32), y = 0 | `Mountains.png` | Background, 10 |
| `Clouds` (`ParallaxLayer`, `speedMultiplier` 0.22) | y = 0.9 | `Clouds.png` | Background, 20 |
| `Trees` (`ParallaxLayer`, `speedMultiplier` 0.5) | y = 0 | `Trees.png` | Background, 30 |

Parallax layer Y values are measured from the **ground line at y = 0**, not from the
camera centre: `Mountains` and `Trees` use a bottom-left pivot and sit their tile origin
on the ground line (art rises to y ≈ 5.4 and y ≈ 4.3, inside the camera's visible
y = −3…7); `Clouds` have ~2 units of transparent padding below their pixels, so y = 0.9
puts the visible clouds at y ≈ 3…7. With the camera at y = 2 and orthographic size 5,
anything placed at y ≥ 4 gets cut off by the top edge of the screen.

Each `ParallaxLayer`: `cameraTransform` → Main Camera, `speedMultiplier` as above,
`tileWidth` 32, `tiles[3]` → its three tile transforms. `ParallaxLayer` shifts tiles by
`speed × multiplier × dt`, wraps them when they fall off the camera, and keeps the layer
seamless.

**Ground** (`GroundScroller`): `cameraTransform` → Main Camera, `chunkWidth` 4,
`recycleMargin` 2, `chunks[9]` → `GroundChunk_0..8` at x = camX − 18 + 4·i + 2, y = 0.
Each chunk has a `SpriteRenderer` with `GroundTile.png` (top-centre pivot, 4×3 units),
`WorldSprite.mat`, sorting layer `Ground`, order 0. Chunks past the left edge are moved
to the right end.

**GroundCollider**: position (0, −1.5, 0), layer `Ground`, `BoxCollider2D` size **(80, 3)**
→ top surface exactly at **y = 0**. No Rigidbody2D (static collider).

**PlayerShadow**: position (player.x, 0.04, 0), scale 1.15, `SpriteRenderer` using
`Other/Shadow.png`, `WorldSprite.mat`, color (0.05, 0.04, 0.12, 0.42), sorting layer
`World`, order −2. `PlayerShadow`: `target` → Player, `feetOffset` 0, `groundY` 0.04,
`fadeHeight` 4.5, `minScale` 0.55, `minAlpha` 0.2.

### 8.4 Managers

**DifficultyManager**: `baseSpeed` 6, `maxSpeed` 14, `rampDistance` 1400,
`baseSpawnInterval` 2.2, `minSpawnInterval` 0.95.

**ScoreManager**: `pointsPerMetre` 5, `pointsPerCoin` 25.

**AudioManager**: `musicSource` → `MusicSource` (loop ✔, playOnAwake ✘, volume 0),
`sfxSource` → `SfxSource` (volume 0.8), clips: `menuMusic` MenuTheme, `gameplayMusic`
GameplayTheme, `jumpClip` Jump, `doubleJumpClip` DoubleJump, `landClip` Land, `coinClip`
Coin, `hitClip` Hit, `gameOverClip` GameOver, `buttonClickClip` ButtonClick;
`defaultMasterVolume` 1, `defaultMusicVolume` 0.55, `defaultSfxVolume` 0.8,
`crossfadeDuration` 0.35.

**ParticleFXManager**: `coinBurst` → `CoinBurstFX`, `deathBurst` → `DeathBurstFX`,
`confettiBurst` → `ConfettiFX`.

**Effects** (all use `ParticleDot.mat`, world simulation, `playOnAwake` ✘, world space,
stopped on load; gameplay calls `Play()`/`Emit()` only):

| Object | Sorting order | Loop | Duration | Burst | Lifetime | Speed | Size | Gravity | Colour |
|--------|---------------|------|----------|-------|----------|-------|------|---------|--------|
| `CoinBurstFX` | 8 | ✘ | 0.2 | 12 @ t=0, r 0.09 | 0.28–0.5 | 1.8–4.8 | 0.09–0.19 | 0.35 | gold → pale gold |
| `DeathBurstFX` | 9 | ✘ | 0.2 | 26 @ t=0, r 0.16 | 0.38–0.78 | 2.4–6.4 | 0.13–0.3 | 1.1 | green → white |
| `ConfettiFX` | 10 | ✘ | 0.2 | 42 @ t=0, r 0.2 | 0.75–1.35 | 3–7.5 | 0.13–0.24 | 0.9 | random 5-colour gradient |

All three fade alpha 1→1→0 and shrink over lifetime; `ConfettiFX` also uses `startColor`
random-colour mode.

**InputService**: no serialized fields.

**GameManager**: `scoreManager`, `difficultyManager`, `audioManager`, `particleFXManager`,
`player` → scene Player, `groundScroller` → Ground, `parallaxLayers[3]` → Mountains,
Clouds, Trees, `obstacleSpawner`, `coinSpawner`, `cameraFollow`, `cameraShake`,
`targetFrameRate` 60, `gameOverDelay` 1, `deathShakeTrauma` 0.7.

### 8.5 Spawners

Object pools (`ObjectPool`): each has a `prefab` (`PooledObject` on the root of the
corresponding prefab), `initialSize`, `maxSize`.

| Pool object | Prefab | Initial | Max |
|-------------|--------|---------|-----|
| `ObstaclePool_Rock` | Obstacles/Rock | 3 | 10 |
| `ObstaclePool_Spike` | Obstacles/Spike | 3 | 10 |
| `ObstaclePool_Crate` | Obstacles/Crate | 3 | 10 |
| `ObstaclePool_TreeStump` | Obstacles/TreeStump | 3 | 10 |
| `CoinPool` | Coin | 18 | 60 |

Pools are **LIFO stacks**: the most recently released instance is the next one handed
out.

**ObstacleSpawner**: `difficulty` → DifficultyManager, `cameraTransform` → Main Camera,
`startDelay` 1.2, `spawnAheadDistance` 2.5, `intervalRandomness` (0.85, 1.15),
`doubleObstacleChance` 0.22, `doubleObstacleUnlock` 0.35, `doubleGapRange` (1.1, 1.9), and:

| `entries[i]` | `pool` | `weight` | `unlockAt` |
|--------------|--------|----------|------------|
| 0 (Rock) | `ObstaclePool_Rock` | 1.0 | 0.32 |
| 1 (Spike) | `ObstaclePool_Spike` | 1.0 | 0.0 |
| 2 (Crate) | `ObstaclePool_Crate` | 0.95 | 0.14 |
| 3 (TreeStump) | `ObstaclePool_TreeStump` | 0.9 | 0.5 |

`ObstacleSpawner.SpawnObstacleAt(typeIndex, x)` is public so other systems/tests can force
a specific obstacle.

**CoinSpawner**: `coinPool` → CoinPool, `difficulty` → DifficultyManager,
`cameraTransform` → Main Camera, `startDelay` 1.5, `minInterval` 1.1, `maxInterval` 2.3,
`spawnAheadDistance` 3, `coinSpacing` 0.8, `lineCoins` 5, `arcCoins` 7, `lineHeight` 1.25,
`arcBaseHeight` 1.25, `arcPeakHeight` 2.7, `highLineHeight` 3.

### 8.6 Canvas & UI (`UIBuilder.cs`, `UIManager.cs`)

**Canvas object**:

| Component | Settings |
|-----------|----------|
| `Canvas` | Screen Space – Overlay |
| `CanvasScaler` | Scale With Screen Size, Reference Resolution 1920×1080, Match Width or Height = 0.5 |
| `GraphicRaycaster` | default |
| `UIManager` | references below |

`UIManager` serialized references (all assigned by `SceneBuilder`):

- Systems: `gameManager`, `scoreManager`, `audioManager`, `canvas`.
- Screens: `mainMenuScreen`, `hudScreen`, `pauseScreen`, `gameOverScreen`, `settingsScreen`.
- HUD: `hudView`, `pauseButton`.
- Main Menu: `playButton`, `menuSettingsButton`, `menuHighScoreText`, `menuTotalCoinsText`.
- Pause: `resumeButton`, `pauseRestartButton`, `pauseSettingsButton`, `pauseMainMenuButton`, `pauseScoreText`.
- Game Over: `gameOverScoreText`, `gameOverCoinsText`, `gameOverBestText`, `newBestBadge`, `gameOverRestartButton`, `gameOverMainMenuButton`.
- Settings: `settingsView`, `settingsCloseButton`.
- Touch controls: `touchControlsRoot` (`TouchControls` object).
- Options: `showTouchControlsInEditor` false, `hudRefreshInterval` 0.08.

Each screen root is a stretched `RectTransform` with a `CanvasGroup` + `UIScreen`.

| Screen object | Starts visible | `UIScreen.scaleTarget` | `popScale` | `duration` | Contents |
|---------------|----------------|------------------------|------------|------------|----------|
| `MainMenuScreen` | ✔ (alpha 1) | Panel | 0.94 | 0.20 | Dim background, `Panel`: title “ENDLESS RUNNER”, subtitle, `PlayButton` (PLAY + play icon), `SettingsButton` (SETTINGS), `BestPill` (BEST + `menuHighScoreText`), `CoinsPill` (TOTAL COINS + `menuTotalCoinsText`), footer controls hint |
| `HUDScreen` | ✘ (alpha 0) | `HUDScreen` root | 0.96 | 0.16 | `ScoreChip` (top-left: SCORE, `scoreText`, `distanceText`), `BestChip` (top-right: BEST + `highScoreText`), `CoinChip` (top-right: coin icon + `coinsText`), `pauseButton` (top-right) |
| `TouchControls` | inactive at start | — | — | — | `JumpButton` at bottom-right (196×196, `JumpButton` + `ButtonPunch`, JUMP label). Shown only while Playing on mobile (or when `showTouchControlsInEditor` is on). |
| `PauseScreen` | ✘ | Panel | 0.94 | 0.18 | `Panel`: “PAUSED”, `pauseScoreText`, `ResumeButton`, `RestartButton`, `SettingsButton`, `MainMenuButton` |
| `GameOverScreen` | ✘ | Panel | 0.94 | 0.20 | `Panel`: “GAME OVER”, `NewBestBadge` (activated only on a new record), `gameOverScoreText`, `gameOverCoinsText`, `gameOverBestText`, `RestartButton`, `MainMenuButton`, double-jump tip |
| `SettingsScreen` | ✘ | Panel | 0.94 | 0.18 | `Panel`: “SETTINGS”, `MasterSlider` (+ `MasterValue`), `MusicSlider` (+ `MusicValue`), `SfxSlider` (+ `SfxValue`), hint, `CloseButton` |

`HUDView` references: `scoreText` (`ScoreChip/Score`), `distanceText` (`ScoreChip/Distance`),
`coinsText` (`CoinChip/Coins`), `highScoreText` (`BestChip/Value`).

`SettingsView` references: `masterSlider`, `masterValueText`, `musicSlider`,
`musicValueText`, `sfxSlider`, `sfxValueText` (sliders 0..1, Left→Right, fillRect /
handleRect / targetGraphic assigned).

Button list (all wired in `UIManager.WireButtons`, click sound added by
`AddClickSoundToAllButtons`, every button has `ButtonPunch` and `Navigation = None`):

| Button | Action |
|--------|--------|
| `MainMenuScreen/.../PlayButton` | `GameManager.StartGame` |
| `MainMenuScreen/.../SettingsButton` | `UIManager.OpenSettings` |
| `HUDScreen/.../PauseButton` | `GameManager.PauseGame` |
| `TouchControls/JumpButton` | `JumpButton.OnPointerDown` → `InputService.RequestJump` |
| `PauseScreen/.../ResumeButton` | `GameManager.ResumeGame` |
| `PauseScreen/.../RestartButton` | `GameManager.RestartGame` |
| `PauseScreen/.../SettingsButton` | `UIManager.OpenSettings` |
| `PauseScreen/.../MainMenuButton` | `GameManager.ReturnToMainMenu` |
| `GameOverScreen/.../RestartButton` | `GameManager.RestartGame` |
| `GameOverScreen/.../MainMenuButton` | `GameManager.ReturnToMainMenu` |
| `SettingsScreen/.../CloseButton` | `UIManager.CloseSettings` |

Button `targetGraphic` is the button's own `Image` (sliced `Button.png`). Text uses the
built-in `LegacyRuntime.ttf`. `SafeAreaFitter` on `SafeArea` keeps the UI clear of
notches/cutouts on phones (it reads `Screen.safeArea` and updates on resolution changes).

### 8.7 EventSystem

Root object `EventSystem` with `EventSystem` + `InputSystemUIInputModule`. **No actions
asset is assigned** — on enable the module automatically installs the Input System's
default UI actions (Point, Click, Submit, Cancel, Navigate, etc.). This is intentional:
menus and sliders work without an `InputActionAsset` in the project.

---

## 9. Runtime flow (what happens when you press Play)

1. `GameManager` (`Awake`, order −100) applies `PhysicsSetup.Apply()`, sets frame rate,
   then in `Start` subscribes to `InputService.PauseRequested`, resets everything and
   enters `MainMenu` (menu music starts with a fade-in; Main Menu shown, HUD hidden).
2. `UIManager.Start` binds `SettingsView` to `AudioManager` and refreshes labels.
3. `StartGame()` → `ResetRun()`, state `Playing`, gameplay music cross-fades in, Main
   Menu fades out, HUD appears, touch controls appear on mobile, `PlayerController`
   starts running.
4. Every frame while playing: `GameManager.Update` ticks `DifficultyManager` with the
   current distance and `ScoreManager` with `speed × dt`; `CameraFollow` chases the
   player; spawners create obstacles/coins ahead of the camera; pooled objects move left.
5. Collision with an obstacle → `Obstacle.OnTriggerEnter2D` → `PlayerController.Die()` →
   `GameManager.HandlePlayerDeath` → state `Dying`, score commit (high score saved to
   PlayerPrefs), camera shake, death burst, hit SFX. After `gameOverDelay` the Game Over
   screen appears (with confetti when a new best was set) and the state becomes `GameOver`.
6. `RestartGame()` or `ReturnToMainMenu()` resets every system in place — **no scene
   reload**.

### Game state machine

```
            StartGame()                     PauseGame()
 MainMenu ─────────────► Playing ◄───────────────────────┐
    ▲                     │  ▲                            │
    │                     │  └──── ResumeGame() ── Paused ┤
    │                     │                            ▲  │
    │                     │ obstacle hit               │  │ RequestPause()
    │                     ▼                            └──┘ / pause button
    │                   Dying ──(gameOverDelay)──► GameOver
    │                     │                            │
    └── ReturnToMainMenu()┴────────────────────────────┘     RestartGame() → Playing
```

`Time.timeScale` is 0 while `Paused` and restored to 1 on resume, restart, return to menu
and whenever a run is reset. Music is paused with `AudioSource.Pause()` while paused.

---

## 10. Input setup

No action asset is required. `InputService` reads `Keyboard.current`,
`Mouse.current`, `Touchscreen.current` and `Gamepad.current` directly (new Input System):

| Device | Control | Action |
|--------|---------|--------|
| Keyboard | `Space`, `W`, `↑` | Jump / double jump |
| Keyboard | `Esc`, `P` | Pause / resume toggle |
| Mouse | Left button (not over UI) | Jump |
| Touch | Any touch not over UI | Jump |
| Gamepad | South button (`A` / Cross) | Jump |
| Gamepad | Start | Pause / resume |
| On-screen | `JumpButton` `OnPointerDown` | Jump |

`IsPointerOverUI` uses `EventSystem.current.IsPointerOverGameObject(pointerId)` so
tapping a UI button never causes an accidental jump. `PlayerController` ignores jump
requests unless `GameManager.State == Playing`.

---

## 11. Collision & gameplay rules

- **Obstacle hit:** `Obstacle` trigger + Player in `Obstacle` layer → `PlayerController.Die()`
  sets `Rigidbody2D.simulated = false`, plays death animation (`Die` trigger), then calls
  `GameManager.HandlePlayerDeath`. One hit ends the run.
- **Coin pickup:** `Coin` trigger + Player → `GameManager.AddCoins(value)`, coin burst FX
  and coin SFX, coin despawns back to `CoinPool`.
- **Fall safety:** if the player somehow falls below `fallDeathY` (−8), they die.
- **Ground check:** `Physics2D.OverlapCircle` at `GroundCheck` (radius 0.14) against
  `groundMask` only. `IsGrounded` is true while overlapping solid ground.
- **Jumping:** a jump request sets `_jumpBufferTimer = jumpBufferTime` (0.12 s). In
  `FixedUpdate` the buffer is consumed when grounded or within `coyoteTime` (0.1 s) of
  leaving the ground (first jump), or when airborne with `doubleJumpEnabled` and fewer
  than 2 jumps used (second jump, plays `DoubleJump` trigger and double-jump SFX).
- **Terminal velocity:** downward speed is clamped to `maxFallSpeed` (24).
- **Landing dust/SFX:** landing with impact speed below −4 emits dust and plays the land
  sound.
- **Score:** `ScoreManager` recomputes `floor(distance × pointsPerMetre) + coins × pointsPerCoin`
  on every tick/coin. `CommitRun()` only runs once at death and saves PlayerPrefs.
- **Difficulty:** `DifficultyManager.Tick(distance)` stores the distance;
  `NormalizedDifficulty = clamp01(distance / 1400)`, `CurrentSpeed = Lerp(6, 14, d)`,
  `CurrentSpawnInterval = Lerp(2.2, 0.95, d)`. Obstacles unlock as `d` passes `unlockAt`.

---

## 12. Validation checklist (`ProjectValidator.cs`)

Run **Tools ▸ Endless Runner ▸ Validate Project** (or `ValidateBatch`) to check:

- Tags (`Obstacle`, `Coin`, `Ground`; no duplicate custom `Player` tag), layers 6–10,
  sorting layer order.
- Player settings and build scene (`MainScene` enabled at index 0).
- Existence of every generated sprite, coin frame, particle texture, audio clip,
  animation clip, controller (parameters/states/default state), material (unlit
  `Sprites/Default` + instancing) and the frictionless physics material.
- Sprite atlases exist, are included in build, have packables and packed sprites.
- Prefabs: tags, layers, physics components, materials, sorting layers, animator
  controllers, ground check, dust particles, `doubleJumpEnabled`.
- Scene: camera (ortho size 5, URP data, AudioListener, CameraFollow/CameraShake refs),
  Player placement and references, PlayerShadow, GroundScroller (9 chunks), static
  `GroundCollider` top surface at y = 0, Sky size 32×18, three ParallaxLayers with 3
  tiles and width 32, managers and every `GameManager` reference, 5 pools and prefab
  assignments, obstacle spawner entries (4 entries in enum order, weights/unlock values,
  at least one obstacle available at start), coin spawner references.
- UI: EventSystem + `InputSystemUIInputModule`, Canvas overlay + scaler 1920×1080,
  SafeAreaFitter, `UIManager` references, visible/hidden initial `CanvasGroup` alpha for
  each screen, `HUDView` and `SettingsView` fields, all labels/buttons, ≥10 buttons with
  `ButtonPunch`, JumpButton, slider ranges/fill/handle.

On success it logs:

```
[EndlessRunner] Validation PASSED - scene, prefabs, animations, UI, audio and project settings are fully wired.
```

---

## 13. Extending the game

### Add a new obstacle type

1. Add the value to `ObstacleType` in `Assets/Scripts/Environment/Obstacle.cs`.
2. Add a sprite path constant in `SetupPaths.cs` (and generate/import the sprite).
3. Add a prefab in `PrefabBuilder.BuildAll()` with `BuildObstaclePrefab(...)`.
4. Add a path constant + pool in `SceneBuilder.BuildScene()` and one more entry in the
   `entries` array (keep enum order), then update `ProjectValidator` array sizes (4 → 5).
5. Run **Rebuild Everything**.

### Add a new sound

Add a generator method in `AudioGenerator.cs`, a path in `SetupPaths.cs`, a clip field in
`AudioManager` + a case in `SfxId`/`GetSfxClip`, wire it in `SceneBuilder.BuildAudioManager`
and validate it in `ProjectValidator`. Then **Rebuild Everything**.

### Change UI layout

Edit `UIBuilder.cs` (screens, text, sizes) and `UIManager.cs` (behaviour), then run
**Rebuild Scene Only**. Any new serialized fields on `UIManager`/`SettingsView`/`HUDView`
must be added to the `SerializedHelper.SetMany(...)` calls in `UIBuilder`.

### Tune gameplay without regenerating

All tuning fields are serialized on the scene objects and prefabs, so you can edit them
directly in the Inspector for experiments. To make a value permanent in a regenerated
project, update the matching call in `SceneBuilder.cs`, `PrefabBuilder.cs` or the script's
field initializer.

---

## 14. Batch-mode notes

- Always run batch mode on a separate copy of the project if the same folder is open in
  the Unity Editor (the Editor locks the project).
- `ArtGenerator`/`AudioGenerator` resolve paths with `SetupPaths.Absolute(...)` so file
  writes are correct regardless of the working directory the process was launched from.
- `EditorBuildSettings` only needs `MainScene`; the Test Framework discovers Play Mode
  tests in `Assets/Tests/PlayMode` via `EndlessRunner.Tests.asmdef` (`TestAssemblies`,
  NUnit `nunit.framework.dll`).
- Exit codes: `BuildAllBatch` / `ValidateBatch` return 0 only when validation passes;
  `-runTests` returns 0 when all tests pass.
