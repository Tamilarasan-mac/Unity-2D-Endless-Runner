using System.IO;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Every asset path used by the setup tool lives here so generation is
    /// deterministic and easy to change.
    /// </summary>
    public static class SetupPaths
    {
        // ---- Source art (Pixel Adventure 1 asset pack shipped with the project) ----
        public const string SourceRoot = "Assets/Pixel Adventure 1/Assets";
        public const string NinjaFrogFolder = SourceRoot + "/Main Characters/Ninja Frog";
        public const string SpikesSprite = SourceRoot + "/Traps/Spikes/Idle.png";
        public const string RockHeadSprite = SourceRoot + "/Traps/Rock Head/Idle.png";
        public const string CrateSprite = SourceRoot + "/Items/Boxes/Box1/Idle.png";
        public const string ShadowSprite = SourceRoot + "/Other/Shadow.png";

        // ---- Generated pixel art ----
        public const string BackgroundFolder = "Assets/Sprites/Background";
        public const string SkyPath = BackgroundFolder + "/Sky.png";
        public const string MountainsPath = BackgroundFolder + "/Mountains.png";
        public const string CloudsPath = BackgroundFolder + "/Clouds.png";
        public const string TreesPath = BackgroundFolder + "/Trees.png";

        public const string CoinsFolder = "Assets/Sprites/Coins";
        public const string GroundFolder = "Assets/Sprites/Ground";
        public const string GroundTilePath = GroundFolder + "/GroundTile.png";
        public const string ObstaclesFolder = "Assets/Sprites/Obstacles";
        public const string TreeStumpPath = ObstaclesFolder + "/TreeStump.png";
        public const string UISpritesFolder = "Assets/Sprites/UI";

        public const string ParticleDotPath = UISpritesFolder + "/ParticleDot.png";
        public const string PanelPath = UISpritesFolder + "/Panel.png";
        public const string ButtonPath = UISpritesFolder + "/Button.png";
        public const string CoinIconPath = UISpritesFolder + "/CoinIcon.png";
        public const string PauseIconPath = UISpritesFolder + "/PauseIcon.png";
        public const string PlayIconPath = UISpritesFolder + "/PlayIcon.png";
        public const string HomeIconPath = UISpritesFolder + "/HomeIcon.png";
        public const string RestartIconPath = UISpritesFolder + "/RestartIcon.png";
        public const string JumpIconPath = UISpritesFolder + "/JumpIcon.png";

        // ---- Audio ----
        public const string MusicFolder = "Assets/Audio/Music";
        public const string SfxFolder = "Assets/Audio/SFX";
        public const string MenuMusicPath = MusicFolder + "/MenuTheme.wav";
        public const string GameplayMusicPath = MusicFolder + "/GameplayTheme.wav";
        public const string JumpSfxPath = SfxFolder + "/Jump.wav";
        public const string DoubleJumpSfxPath = SfxFolder + "/DoubleJump.wav";
        public const string LandSfxPath = SfxFolder + "/Land.wav";
        public const string CoinSfxPath = SfxFolder + "/Coin.wav";
        public const string HitSfxPath = SfxFolder + "/Hit.wav";
        public const string GameOverSfxPath = SfxFolder + "/GameOver.wav";
        public const string ButtonClickSfxPath = SfxFolder + "/ButtonClick.wav";

        // ---- Materials ----
        public const string MaterialsFolder = "Assets/Materials";
        public const string WorldMaterialPath = MaterialsFolder + "/WorldSprite.mat";
        public const string PlayerMaterialPath = MaterialsFolder + "/PlayerSprite.mat";
        public const string BackgroundMaterialPath = MaterialsFolder + "/BackgroundSprite.mat";
        public const string ParticleMaterialPath = MaterialsFolder + "/ParticleDot.mat";
        public const string ZeroFrictionMaterialPath = MaterialsFolder + "/ZeroFriction.physicsMaterial2D";

        // ---- Animations ----
        public const string AnimationsFolder = "Assets/Animations";
        public const string PlayerIdleClipPath = AnimationsFolder + "/Player_Idle.anim";
        public const string PlayerRunClipPath = AnimationsFolder + "/Player_Run.anim";
        public const string PlayerJumpClipPath = AnimationsFolder + "/Player_Jump.anim";
        public const string PlayerFallClipPath = AnimationsFolder + "/Player_Fall.anim";
        public const string PlayerDoubleJumpClipPath = AnimationsFolder + "/Player_DoubleJump.anim";
        public const string PlayerDieClipPath = AnimationsFolder + "/Player_Die.anim";
        public const string CoinSpinClipPath = AnimationsFolder + "/Coin_Spin.anim";
        public const string PlayerControllerPath = AnimationsFolder + "/Player.controller";
        public const string CoinControllerPath = AnimationsFolder + "/Coin.controller";

        // ---- Prefabs ----
        public const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        public const string CoinPrefabPath = "Assets/Prefabs/Coin.prefab";
        public const string RockPrefabPath = "Assets/Prefabs/Obstacles/Rock.prefab";
        public const string SpikePrefabPath = "Assets/Prefabs/Obstacles/Spike.prefab";
        public const string CratePrefabPath = "Assets/Prefabs/Obstacles/Crate.prefab";
        public const string TreeStumpPrefabPath = "Assets/Prefabs/Obstacles/TreeStump.prefab";

        // ---- Scene ----
        public const string ScenePath = "Assets/Scenes/MainScene.unity";

        // ---- Sprite Atlases ----
        public const string GameplayAtlasPath = "Assets/Sprites/GameplayAtlas.spriteatlas";
        public const string UIAtlasPath = "Assets/Sprites/UIAtlas.spriteatlas";

        /// <summary>
        /// Resolves a project-relative asset path ("Assets/...") to an absolute path.
        /// Keeps file writes correct even when the editor is launched from another
        /// working directory (for example in batch mode).
        /// </summary>
        public static string Absolute(string projectRelativePath)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.GetFullPath(Path.Combine(projectRoot, projectRelativePath));
        }

        /// <summary>Full path for generated coin spin frame (0..7).</summary>
        public static string CoinFramePath(int index)
        {
            return CoinsFolder + "/Coin_" + index + ".png";
        }
    }
}
