using CustomUtils.Editor.Scripts.CustomEditorUtilities.Scopes;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors.Data;
using CustomUtils.Editor.Scripts.FigmaBridge.Margins;
using CustomUtils.Editor.Scripts.FigmaBridge.ProceduralImages;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;

namespace CustomUtils.Editor.Scripts.FigmaBridge
{
    /// <summary>
    /// Applies a Figma Dev Toolkit payload to a GameObject without the clipboard, for scripted batches.
    /// </summary>
    public static class FigmaPayloadApplier
    {
        private const string SourceKey = "source";
        private const string RectTransformKey = "rectTransform";
        private const string FillKey = "fill";
        private const string TextKey = "text";
        private const string ProceduralImageSource = "FigmaProceduralImageBridge";
        private const string RectTransformSource = "FigmaRectTransformBridge";
        private const string UndoName = "Apply Figma Payload";

        /// <summary>
        /// Writes the chosen parts of a toolkit payload (procedural image, text, rect or colour) to
        /// <paramref name="target"/>'s GameObject. Parts the payload or the GameObject lacks are skipped.
        /// </summary>
        /// <param name="target">Any component on the GameObject that receives the payload.</param>
        /// <param name="payloadJson">Payload as the Dev Toolkit copies it.</param>
        /// <param name="parts">Parts of the payload to write; everything else on the target stays as it is.</param>
        public static void Apply(Component target, string payloadJson, FigmaApplyParts parts)
        {
            var payload = JObject.Parse(payloadJson);
            var source = payload.Value<string>(SourceKey);
            var rectToken = source == RectTransformSource ? payload : payload[RectTransformKey];
            var fillToken = source == ColorFigmaClipboardData.ExpectedSource ? payload : payload[FillKey];

            if (parts.HasFlag(FigmaApplyParts.Rect))
            {
                var rectData = rectToken?.ToObject<RectTransformFigmaClipboardData>();
                RectTransformFigmaApplier.ApplyWithUndo((RectTransform)target.transform, rectData, UndoName);
            }

            if (parts.HasFlag(FigmaApplyParts.Fill))
            {
                var fillData = fillToken?.ToObject<ColorFigmaClipboardData>();
                ThemeComponentFigmaApplier.Apply(target, fillData, UndoName);
            }

            if (source == ProceduralImageSource && target.TryGetComponent<ProceduralImage>(out var image))
            {
                var imageData = payload.ToObject<ProceduralImageFigmaClipboardData>();
                ProceduralImageFigmaApplier.ApplyEffects(image, imageData, parts, UndoName);
            }

            var text = payload.Value<string>(TextKey);
            if (!parts.HasFlag(FigmaApplyParts.Text) || text == null || !target.TryGetComponent<TMP_Text>(out var label))
                return;

            using (new RecordUndoScope(label, UndoName))
                label.text = text;
        }
    }
}
