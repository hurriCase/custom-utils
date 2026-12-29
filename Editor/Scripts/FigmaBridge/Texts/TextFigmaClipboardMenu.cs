using CustomUtils.Editor.Scripts.FigmaBridge.Clipboard;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors;
using CustomUtils.Editor.Scripts.FigmaBridge.Margins;
using TMPro;
using UnityEditor;

namespace CustomUtils.Editor.Scripts.FigmaBridge.Texts
{
    internal sealed class TextFigmaClipboardMenu : FigmaClipboardMenuBase<TextMeshProUGUI, TextFigmaClipboardData>
    {
        protected override string ExpectedSource => "FigmaTextBridge";
        protected override string UndoName => "Paste Figma Text";

        private const string PasteMenuPath = "CONTEXT/" + nameof(TextMeshProUGUI) + "/Paste From Figma";

        private static readonly TextFigmaClipboardMenu _menu = new();

        [MenuItem(PasteMenuPath)]
        private static void PasteFromFigma(MenuCommand menuCommand)
        {
            _menu.Paste(menuCommand);
        }

        protected override void Apply(TextMeshProUGUI target, TextFigmaClipboardData clipboardData)
        {
            RectTransformFigmaApplier.ApplyWithUndo(target.rectTransform, clipboardData.RectTransform, UndoName);
            ThemeComponentFigmaApplier.Apply(target, clipboardData.Fill, UndoName);
            target.text = clipboardData.Text;
        }
    }
}
