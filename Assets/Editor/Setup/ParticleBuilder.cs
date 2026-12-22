using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Builds the four ParticleSystems used by the game (run dust, coin sparkle,
    /// death burst, new-best confetti). All of them are authored in the scene or
    /// prefab, so gameplay only calls Play()/Emit() and never instantiates effects.
    /// </summary>
    public static class ParticleBuilder
    {
        // ---------------------------------------------------------------- Dust

        /// <summary>Soft dust puffs that trail behind the runner while grounded.</summary>
        public static ParticleSystem CreateDust(Transform parent, string name, Vector3 localPosition, Material material)
        {
            ParticleSystem ps = CreateBase(parent, name, localPosition, material, SortingLayers.World, 2);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.96f, 0.92f, 0.84f, 0.55f),
                new Color(0.84f, 0.8f, 0.73f, 0.4f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(18f);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.06f;
            shape.rotation = Vector3.zero;

            // Drift left with the scrolling ground so puffs are left behind naturally.
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // All three axes must use the same curve mode (x, y AND z).
            velocity.x = new ParticleSystem.MinMaxCurve(-1.9f, -0.9f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.05f, 0.45f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ApplyFade(ps, (0f, 1f), (0.25f, 0.85f), (1f, 0f));
            ApplySizeCurve(ps, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.3f)));

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // ---------------------------------------------------------- Coin burst

        /// <summary>Quick golden sparkle when a coin is collected.</summary>
        public static ParticleSystem CreateCoinBurst(Transform parent, string name, Vector3 localPosition, Material material)
        {
            ParticleSystem ps = CreateBase(parent, name, localPosition, material, SortingLayers.World, 8);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.19f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.82f, 0.25f, 1f),
                new Color(1f, 0.96f, 0.72f, 1f));
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;

            ConfigureBurst(ps, 12, 0.09f);
            ApplyFade(ps, (0f, 1f), (0.5f, 0.9f), (1f, 0f));
            ApplySizeCurve(ps, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // --------------------------------------------------------- Death burst

        /// <summary>Green and white impact burst when the player hits an obstacle.</summary>
        public static ParticleSystem CreateDeathBurst(Transform parent, string name, Vector3 localPosition, Material material)
        {
            ParticleSystem ps = CreateBase(parent, name, localPosition, material, SortingLayers.World, 9);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 6.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.42f, 0.86f, 0.45f, 1f),
                new Color(1f, 0.96f, 0.9f, 1f));
            main.gravityModifier = 1.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;

            ConfigureBurst(ps, 26, 0.16f);
            ApplyFade(ps, (0f, 1f), (0.55f, 0.9f), (1f, 0f));
            ApplySizeCurve(ps, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // ------------------------------------------------------------ Confetti

        /// <summary>Multi-coloured confetti for setting a new high score.</summary>
        public static ParticleSystem CreateConfetti(Transform parent, string name, Vector3 localPosition, Material material)
        {
            ParticleSystem ps = CreateBase(parent, name, localPosition, material, SortingLayers.World, 10);

            Gradient colors = new Gradient();
            colors.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.82f, 0.27f), 0f),
                    new GradientColorKey(new Color(1f, 0.47f, 0.56f), 0.25f),
                    new GradientColorKey(new Color(0.4f, 0.88f, 0.54f), 0.5f),
                    new GradientColorKey(new Color(0.45f, 0.72f, 1f), 0.75f),
                    new GradientColorKey(new Color(1f, 0.96f, 0.86f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.24f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 70;

            ConfigureBurst(ps, 42, 0.2f);
            ApplyFade(ps, (0f, 1f), (0.65f, 1f), (1f, 0f));
            ApplySizeCurve(ps, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.55f)));

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // -------------------------------------------------------------- Helpers

        private static ParticleSystem CreateBase(Transform parent, string name, Vector3 localPosition, Material material, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            // AddComponent starts a playable system. Stop it and make sure it waits
            // for gameplay code instead of auto-playing when the scene loads.
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
                renderer.sortingLayerName = sortingLayer;
                renderer.sortingOrder = sortingOrder;
                renderer.maxParticleSize = 1f;
            }

            return ps;
        }

        private static void ConfigureBurst(ParticleSystem ps, short count, float radius)
        {
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.rotation = Vector3.zero;
        }

        private static void ApplyFade(ParticleSystem ps, params (float time, float alpha)[] keys)
        {
            Gradient gradient = new Gradient();
            GradientColorKey[] colorKeys =
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            };

            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                alphaKeys[i] = new GradientAlphaKey(keys[i].alpha, keys[i].time);
            }

            gradient.SetKeys(colorKeys, alphaKeys);

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void ApplySizeCurve(ParticleSystem ps, AnimationCurve curve)
        {
            curve.preWrapMode = WrapMode.Clamp;
            curve.postWrapMode = WrapMode.Clamp;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }
    }
}
