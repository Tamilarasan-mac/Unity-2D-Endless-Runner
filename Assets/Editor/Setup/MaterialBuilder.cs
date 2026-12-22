using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Creates the game's materials. Every sprite uses the unlit built-in
    /// "Sprites/Default" shader so the game does not depend on 2D lights and renders
    /// identically on low-end mobile GPUs. Materials enable GPU instancing to cut
    /// draw-call overhead for repeated sprites (coins, obstacles, background tiles).
    /// </summary>
    public static class MaterialBuilder
    {
        public static void CreateAll()
        {
            CreateSpriteMaterial(SetupPaths.WorldMaterialPath, null);
            CreateSpriteMaterial(SetupPaths.PlayerMaterialPath, null);
            CreateSpriteMaterial(SetupPaths.BackgroundMaterialPath, null);

            Texture2D particleTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(SetupPaths.ParticleDotPath);
            if (particleTexture == null)
            {
                Debug.LogError($"[EndlessRunner] Particle texture missing at {SetupPaths.ParticleDotPath}. Run art generation first.");
            }
            CreateSpriteMaterial(SetupPaths.ParticleMaterialPath, particleTexture);

            AssetDatabase.SaveAssets();
        }

        private static Material CreateSpriteMaterial(string assetPath, Texture2D texture)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("[EndlessRunner] Could not find the built-in 'Sprites/Default' shader.");
                return null;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, assetPath);
            }
            else
            {
                material.shader = shader;
            }

            material.color = Color.white;
            if (texture != null) material.mainTexture = texture;
            material.enableInstancing = true;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
