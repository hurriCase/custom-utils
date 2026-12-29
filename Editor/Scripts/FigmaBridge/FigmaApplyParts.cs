using System;

namespace CustomUtils.Editor.Scripts.FigmaBridge
{
    /// <summary>
    /// Parts of a Figma toolkit payload that <see cref="FigmaPayloadApplier"/> writes to a target.
    /// </summary>
    [Flags]
    public enum FigmaApplyParts
    {
        /// <summary>Applies nothing.</summary>
        None = 0,

        /// <summary>Size, position, rotation and anchors of the RectTransform.</summary>
        Rect = 1,

        /// <summary>Corner offsets and corner radius of a ProceduralImage.</summary>
        Shape = 2,

        /// <summary>Theme style of the fill: colour, gradient and halftone.</summary>
        Fill = 4,

        /// <summary>Outline of a ProceduralImage.</summary>
        Outline = 8,

        /// <summary>Shadow of a ProceduralImage.</summary>
        Shadow = 16,

        /// <summary>Characters of a text.</summary>
        Text = 32,

        /// <summary>Every part.</summary>
        All = Rect | Shape | Fill | Outline | Shadow | Text
    }
}
