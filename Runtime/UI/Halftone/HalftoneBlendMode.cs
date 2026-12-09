using JetBrains.Annotations;

namespace CustomUtils.Runtime.UI.Halftone
{
    /// <summary>
    /// Figma paint blend modes the halftone shader supports;
    /// values must match the HALFTONE_BLEND_* defines in HalftoneUtils.hlsl.
    /// </summary>
    [PublicAPI]
    public enum HalftoneBlendMode
    {
        Normal = 0,
        Multiply = 2,
        ColorBurn = 3,
        LinearDodge = 8,
        Overlay = 9
    }
}
