using UnityEngine;

namespace MatPom.Materials.Editor
{
    [CreateAssetMenu(menuName = "Materials/Artistic Surface Preset")]
    public sealed class MaterialPreset : ScriptableObject
    {
        public Color baseColor = Color.gray;
        [Range(0, 1)] public float metallic = 0, smoothness = 0.4f;
        public Texture2D baseMap, metallicGlossMap, normalMap, occlusionMap, emissionMap;
        [Range(0, 2)] public float normalStrength = 1;
        [Range(0, 1)] public float occlusionStrength = 1;
        [ColorUsage(false, true)] public Color emissionColor = Color.black;
    }
}
