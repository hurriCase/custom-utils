using System;
using UnityEngine;

namespace CustomUtils.Runtime.UI.Halftone
{
    internal readonly struct HalftoneMaterialKey : IEquatable<HalftoneMaterialKey>
    {
        internal Material BaseMaterial { get; }

        private readonly Vector2 _patternOffset;
        private readonly Vector2 _patternScale;
        private readonly float _patternOpacity;
        private readonly HalftoneBlendMode _blendMode;
        private readonly float _patternRotation;
        private readonly float _aspectRatio;

        internal HalftoneMaterialKey(Material baseMaterial, HalftoneProperties halftoneProperties, float aspectRatio)
        {
            BaseMaterial = baseMaterial;
            _patternOffset = halftoneProperties.PatternOffset;
            _patternScale = halftoneProperties.PatternScale;
            _patternOpacity = halftoneProperties.PatternOpacity;
            _blendMode = halftoneProperties.BlendMode;
            _patternRotation = halftoneProperties.PatternRotation;
            _aspectRatio = aspectRatio;
        }

        public bool Equals(HalftoneMaterialKey other)
            => BaseMaterial == other.BaseMaterial
               && _patternOffset.Equals(other._patternOffset)
               && _patternScale.Equals(other._patternScale)
               && _patternOpacity.Equals(other._patternOpacity)
               && _blendMode == other._blendMode
               && _patternRotation.Equals(other._patternRotation)
               && _aspectRatio.Equals(other._aspectRatio);

        public override bool Equals(object obj)
            => obj is HalftoneMaterialKey other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(
                BaseMaterial,
                _patternOffset,
                _patternScale,
                _patternOpacity,
                _blendMode,
                _patternRotation,
                _aspectRatio);
    }
}
