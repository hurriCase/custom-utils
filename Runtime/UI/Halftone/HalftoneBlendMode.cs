using JetBrains.Annotations;

namespace CustomUtils.Runtime.UI.Halftone
{
    /// <summary>
    /// Figma paint blend modes the halftone shader supports, plus <see cref="ColorBurnBlack"/> and
    /// <see cref="ColorBurnBlackInverted"/>; values must match the HALFTONE_BLEND_* defines in HalftoneUtils.hlsl.
    /// </summary>
    [PublicAPI]
    public enum HalftoneBlendMode
    {
        /// <summary>
        /// The pattern is drawn over the color as it is.
        /// </summary>
        Normal = 0,

        /// <summary>
        /// Darkens the color by the pattern; white parts of the pattern change nothing.
        /// </summary>
        Multiply = 2,

        /// <summary>
        /// Darkens the color with stronger contrast and saturation than <see cref="Multiply"/>; pure white and black colors stay.
        /// </summary>
        ColorBurn = 3,

        /// <summary>
        /// Brightens the color with strong contrast; black parts of the pattern change nothing.
        /// </summary>
        ColorDodge = 7,

        /// <summary>
        /// Adds the pattern to the color, so it only gets brighter; Figma's Plus lighter.
        /// </summary>
        LinearDodge = 8,

        /// <summary>
        /// Darkens dark colors and brightens light ones, so contrast grows while the color stays recognizable.
        /// </summary>
        Overlay = 9,

        /// <summary>
        /// Color Burn with the dark part of the pattern treated as pure black, so yellow turns into red there.
        /// Where the pattern has light dots on dark, this gives yellow dots on red.
        /// </summary>
        ColorBurnBlack = 10,

        /// <summary>
        /// <see cref="ColorBurnBlack"/> with light and dark swapped, so light dots on dark give red dots on yellow.
        /// </summary>
        ColorBurnBlackInverted = 11
    }
}
