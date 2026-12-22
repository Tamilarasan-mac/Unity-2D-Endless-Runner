using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Builds every sprite animation clip and Animator Controller from code:
    /// the player's Idle / Run / Jump / Fall / DoubleJump / Die states plus the
    /// coin's Spinning state. Clips are generated from the sliced source sheets,
    /// so they always match the actual sprites in the project.
    /// </summary>
    public static class AnimationBuilder
    {
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.AnimationsFolder));

            BuildClip(SetupPaths.PlayerIdleClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Idle (32x32).png"), 10f, true);
            BuildClip(SetupPaths.PlayerRunClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Run (32x32).png"), 15f, true);
            // Jump and Fall are single-frame poses; they should hold, not loop.
            BuildClip(SetupPaths.PlayerJumpClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Jump (32x32).png"), 12f, false);
            BuildClip(SetupPaths.PlayerFallClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Fall (32x32).png"), 12f, false);
            BuildClip(SetupPaths.PlayerDoubleJumpClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Double Jump (32x32).png"), 14f, false);
            BuildClip(SetupPaths.PlayerDieClipPath, LoadSprites(SetupPaths.NinjaFrogFolder + "/Hit (32x32).png"), 12f, false);

            BuildClip(SetupPaths.CoinSpinClipPath, LoadCoinFrames(), 12f, true);

            BuildPlayerController();
            BuildCoinController();

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------- Sprites

        /// <summary>Loads every sliced sprite from a sheet, ordered by frame number.</summary>
        public static Sprite[] LoadSprites(string assetPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            List<Sprite> sprites = new List<Sprite>();

            if (assets != null)
            {
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] is Sprite sprite) sprites.Add(sprite);
                }
            }

            sprites.Sort((a, b) => GetFrameIndex(a.name).CompareTo(GetFrameIndex(b.name)));

            if (sprites.Count == 0)
            {
                Debug.LogError($"[EndlessRunner] No sprites found in '{assetPath}'.");
            }

            return sprites.ToArray();
        }

        /// <summary>Reads the trailing number from names like "Run (32x32)_11".</summary>
        public static int GetFrameIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            if (underscore < 0 || underscore == spriteName.Length - 1) return 0;

            string tail = spriteName.Substring(underscore + 1);
            int value;
            return int.TryParse(tail, out value) ? value : 0;
        }

        private static Sprite[] LoadCoinFrames()
        {
            const int frameCount = 8;
            Sprite[] frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(SetupPaths.CoinFramePath(i));
                if (frames[i] == null)
                {
                    Debug.LogError($"[EndlessRunner] Missing coin frame {SetupPaths.CoinFramePath(i)}.");
                }
            }
            return frames;
        }

        // --------------------------------------------------------------- Clips

        private static AnimationClip BuildClip(string clipPath, Sprite[] sprites, float fps, bool loop)
        {
            DeleteAssetIfExists(clipPath);

            AnimationClip clip = new AnimationClip
            {
                frameRate = fps,
                name = Path.GetFileNameWithoutExtension(clipPath)
            };

            if (sprites != null && sprites.Length > 0)
            {
                // Animate SpriteRenderer.sprite on the same GameObject that owns the Animator.
                EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];

                for (int i = 0; i < sprites.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = sprites[i]
                    };
                }

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.loopBlend = false;
            settings.startTime = 0f;
            settings.stopTime = Mathf.Max(1f / fps, (sprites != null ? sprites.Length : 1) / fps);
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        // ----------------------------------------------------------- Controllers

        private static void BuildPlayerController()
        {
            DeleteAssetIfExists(SetupPaths.PlayerControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(SetupPaths.PlayerControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("DoubleJump", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState idle = AddState(machine, "Idle", SetupPaths.PlayerIdleClipPath, new Vector3(260, 0, 0));
            AnimatorState run = AddState(machine, "Run", SetupPaths.PlayerRunClipPath, new Vector3(560, 0, 0));
            AnimatorState jump = AddState(machine, "Jump", SetupPaths.PlayerJumpClipPath, new Vector3(560, 140, 0));
            AnimatorState fall = AddState(machine, "Fall", SetupPaths.PlayerFallClipPath, new Vector3(560, 280, 0));
            AnimatorState doubleJump = AddState(machine, "DoubleJump", SetupPaths.PlayerDoubleJumpClipPath, new Vector3(260, 280, 0));
            AnimatorState die = AddState(machine, "Die", SetupPaths.PlayerDieClipPath, new Vector3(260, 150, 0));

            machine.defaultState = idle;

            // Idle <-> Run.
            AddTransition(idle, run, 0.06f, false, 0f,
                (AnimatorConditionMode.Greater, 0.5f, "Speed"));
            AddTransition(run, idle, 0.06f, false, 0f,
                (AnimatorConditionMode.Less, 0.5f, "Speed"));

            // Take off into the rise pose.
            AddTransition(idle, jump, 0.04f, false, 0f,
                (AnimatorConditionMode.IfNot, 0f, "Grounded"),
                (AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed"));
            AddTransition(run, jump, 0.04f, false, 0f,
                (AnimatorConditionMode.IfNot, 0f, "Grounded"),
                (AnimatorConditionMode.Greater, 0.1f, "VerticalSpeed"));

            // Apex -> falling.
            AddTransition(jump, fall, 0.05f, false, 0f,
                (AnimatorConditionMode.Less, -0.1f, "VerticalSpeed"));

            // Landing straight from the rise pose.
            AddTransition(jump, idle, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Less, 0.5f, "Speed"));
            AddTransition(jump, run, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Greater, 0.5f, "Speed"));

            // Landing from a fall.
            AddTransition(fall, idle, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Less, 0.5f, "Speed"));
            AddTransition(fall, run, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Greater, 0.5f, "Speed"));

            // Landing during the double-jump flip.
            AddTransition(doubleJump, idle, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Less, 0.5f, "Speed"));
            AddTransition(doubleJump, run, 0.05f, false, 0f,
                (AnimatorConditionMode.If, 0f, "Grounded"),
                (AnimatorConditionMode.Greater, 0.5f, "Speed"));

            // Once the flip is mostly done and the player is falling, blend to Fall.
            AddTransition(doubleJump, fall, 0.08f, true, 0.65f,
                (AnimatorConditionMode.Less, -0.1f, "VerticalSpeed"));

            // Double jump can interrupt Jump or Fall (trigger from Any State).
            AnimatorStateTransition doubleJumpTransition = machine.AddAnyStateTransition(doubleJump);
            ConfigureTransition(doubleJumpTransition, 0.03f, false, 0f);
            doubleJumpTransition.AddCondition(AnimatorConditionMode.If, 0f, "DoubleJump");

            // Death wins over everything and has no way out (Rebind resets it).
            AnimatorStateTransition dieTransition = machine.AddAnyStateTransition(die);
            ConfigureTransition(dieTransition, 0.03f, false, 0f);
            dieTransition.AddCondition(AnimatorConditionMode.If, 0f, "Die");

            EditorUtility.SetDirty(controller);
        }

        private static void BuildCoinController()
        {
            DeleteAssetIfExists(SetupPaths.CoinControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(SetupPaths.CoinControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState spin = AddState(machine, "Spin", SetupPaths.CoinSpinClipPath, new Vector3(280, 120, 0));
            machine.defaultState = spin;

            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string stateName, string clipPath, Vector3 position)
        {
            AnimatorState state = machine.AddState(stateName, position);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                Debug.LogError($"[EndlessRunner] Missing animation clip '{clipPath}' for state '{stateName}'.");
            }
            state.motion = clip;
            state.writeDefaultValues = true;
            return state;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, float duration, bool hasExitTime, float exitTime,
            params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            ConfigureTransition(transition, duration, hasExitTime, exitTime);

            for (int i = 0; i < conditions.Length; i++)
            {
                transition.AddCondition(conditions[i].mode, conditions[i].threshold, conditions[i].parameter);
            }
        }

        private static void ConfigureTransition(AnimatorStateTransition transition, float duration, bool hasExitTime, float exitTime)
        {
            transition.hasExitTime = hasExitTime;
            transition.exitTime = exitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.offset = 0f;
            transition.canTransitionToSelf = false;
        }

        private static void DeleteAssetIfExists(string assetPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }
    }
}
