using CustomUtils.Editor.Scripts.CustomEditorUtilities.Scopes;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage.Corners;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage.Effects;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage.Modifiers;
using UnityEngine;

namespace CustomUtils.Editor.Scripts.FigmaBridge.ProceduralImages
{
    internal static class ProceduralImageFigmaApplier
    {
        internal static void ApplyEffects(
            ProceduralImage target,
            ProceduralImageFigmaClipboardData clipboardData,
            FigmaApplyParts parts,
            string undoName)
        {
            using var undoScope = new RecordUndoScope(target, undoName);

            if (parts.HasFlag(FigmaApplyParts.Shape))
            {
                ApplyCornerOffsets(target, clipboardData.CornerOffsets);
                ApplyCornerRadius(target, clipboardData.CornerRadius, undoName);
            }

            if (parts.HasFlag(FigmaApplyParts.Outline))
                ApplyOutline(target, clipboardData.Outline);

            if (parts.HasFlag(FigmaApplyParts.Shadow))
                ApplyShadow(target, clipboardData.Shadow);
        }

        private static void ApplyCornerOffsets(ProceduralImage target, CornerOffsetsFigmaClipboardData cornerOffsetsData)
        {
            if (cornerOffsetsData == null)
                return;

            var offsets = new CornerOffsets(
                cornerOffsetsData.TopLeft.Value,
                cornerOffsetsData.TopRight.Value,
                cornerOffsetsData.BottomRight.Value,
                cornerOffsetsData.BottomLeft.Value,
                CornerOffsetMode.Absolute);

            target.SetCornerOffsets(offsets);
        }

        private static void ApplyCornerRadius(Component target, float? cornerRadius, string undoName)
        {
            if (cornerRadius is not { } radius)
                return;

            if (!target.TryGetComponent<UniformCornerModifier>(out var modifier))
            {
                Debug.LogWarning($"[{nameof(ProceduralImageFigmaApplier)}::{nameof(ApplyCornerRadius)}] " +
                                 $"'{target.name}' has no {nameof(UniformCornerModifier)}, radius {radius} skipped");
                return;
            }

            using (new RecordUndoScope(modifier, undoName))
                modifier.SetRadius(radius);
        }

        // No stroke in Figma removes the outline but keeps its style for later.
        private static void ApplyOutline(ProceduralImage target, FigmaOutlineData outlineData)
        {
            var currentOutline = target.Outline;
            if (outlineData == null)
            {
                var hiddenOutline = new ProceduralOutline(0f, currentOutline.Alignment, currentOutline.Style);
                target.SetOutline(hiddenOutline);
                return;
            }

            var style = ThemeStyleFigmaFactory.Create(outlineData.Style, currentOutline.Style);
            var outline = new ProceduralOutline(outlineData.Width, outlineData.Alignment, style);
            target.SetOutline(outline);
        }

        private static void ApplyShadow(ProceduralImage target, FigmaShadowData shadowData)
        {
            var currentShadow = target.Shadow;
            var shadow = shadowData == null
                ? new ProceduralShadow(false, currentShadow.Offset, currentShadow.Color)
                : new ProceduralShadow(true, shadowData.Offset.Value, shadowData.Color.Value);

            target.SetShadow(shadow);
        }
    }
}
