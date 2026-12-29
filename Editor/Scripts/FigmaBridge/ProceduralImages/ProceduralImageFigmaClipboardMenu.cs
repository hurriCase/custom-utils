using CustomUtils.Editor.Scripts.FigmaBridge.Clipboard;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors;
using CustomUtils.Editor.Scripts.FigmaBridge.Margins;
using CustomUtils.Runtime.UI.CustomComponents.ProceduralUIImage;
using UnityEditor;

namespace CustomUtils.Editor.Scripts.FigmaBridge.ProceduralImages
{
    internal sealed class ProceduralImageFigmaClipboardMenu :
        FigmaClipboardMenuBase<ProceduralImage, ProceduralImageFigmaClipboardData>
    {
        protected override string ExpectedSource => "FigmaProceduralImageBridge";
        protected override string UndoName => "Paste Figma Procedural Image";

        private const string PasteMenuPath = "CONTEXT/" + nameof(ProceduralImage) + "/Paste From Figma";

        private static readonly ProceduralImageFigmaClipboardMenu _menu = new();

        [MenuItem(PasteMenuPath)]
        private static void PasteFromFigma(MenuCommand menuCommand)
        {
            _menu.Paste(menuCommand);
        }

        protected override void Apply(ProceduralImage target, ProceduralImageFigmaClipboardData clipboardData)
        {
            RectTransformFigmaApplier.ApplyWithUndo(target.rectTransform, clipboardData.RectTransform, UndoName);
            ThemeComponentFigmaApplier.Apply(target, clipboardData.Fill, UndoName);
            ProceduralImageFigmaApplier.ApplyEffects(target, clipboardData, FigmaApplyParts.All, UndoName);
        }
    }
}
