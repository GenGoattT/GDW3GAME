using UnityEngine;
using UnityEngine.Rendering;

namespace Project.Effects
{
    // particle materials
    public static class VFXMaterials
    {
        public static Material CreateParticleMaterial(Texture2D texture, bool additive, string name)
        {
            Material material = new Material(FindShader(additive));
            material.name = name;
            material.mainTexture = texture;
            material.color = Color.white;
            return material;
        }

        private static Shader FindShader(bool additive)
        {
            Shader shader = null;

            if (GraphicsSettings.currentRenderPipeline == null)
            {
                shader = Shader.Find(additive ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended");
            }

            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            return shader;
        }
    }
}
