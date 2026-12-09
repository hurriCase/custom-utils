using System.Collections.Generic;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.Other;
using UnityEngine;

namespace CustomUtils.Runtime.UI.Halftone
{
    internal static class SharedHalftoneMaterials
    {
        private const string HalftoneKeywordName = "HALFTONE_ON";
        private const float UnusedAspectRatio = 1f;
        private const float AspectRatioPrecision = 100f;

        private static readonly int _halftoneTextureId = Shader.PropertyToID("_HalftoneTex");

        private static readonly Dictionary<HalftoneMaterialKey, Material> _variants = new();
        private static readonly List<HalftoneMaterialKey> _destroyedKeys = new();

        internal static Material Get(Material baseMaterial, HalftoneProperties halftoneProperties, Vector2 elementSize)
        {
            var aspectRatio = GetAspectRatio(halftoneProperties, elementSize);
            var key = new HalftoneMaterialKey(baseMaterial, halftoneProperties, aspectRatio);
            if (!_variants.TryGetValue(key, out var variant))
                variant = CreateVariant(key);

            variant.CopyMatchingPropertiesFromMaterial(baseMaterial);
            variant.shaderKeywords = baseMaterial.shaderKeywords;
            variant.EnableKeyword(HalftoneKeywordName);
            variant.SetTexture(_halftoneTextureId, ResourceReferences.Instance.HalftoneTexture);
            halftoneProperties.ApplyProperties(variant, aspectRatio);
            return variant;
        }

        // The shader reads the aspect ratio only to rotate the pattern, so unrotated elements of any size share one variant.
        private static float GetAspectRatio(HalftoneProperties halftoneProperties, Vector2 elementSize)
        {
            if (halftoneProperties.PatternRotation == 0f || elementSize.y <= 0f)
                return UnusedAspectRatio;

            var aspectRatio = elementSize.x / elementSize.y;
            return Mathf.Round(aspectRatio * AspectRatioPrecision) / AspectRatioPrecision;
        }

        private static Material CreateVariant(HalftoneMaterialKey key)
        {
            RemoveDestroyedVariants();

            var themeShader = ResourceReferences.Instance.GetThemeShader(key.BaseMaterial.shader);
            var variant = new Material(themeShader) { hideFlags = HideFlags.HideAndDontSave };
            _variants.Add(key, variant);
            return variant;
        }

        private static void RemoveDestroyedVariants()
        {
            foreach (var key in _variants.Keys)
            {
                if (!key.BaseMaterial)
                    _destroyedKeys.Add(key);
            }

            foreach (var key in _destroyedKeys)
            {
                _variants[key].TryDestroy();
                _variants.Remove(key);
            }

            _destroyedKeys.Clear();
        }
    }
}
