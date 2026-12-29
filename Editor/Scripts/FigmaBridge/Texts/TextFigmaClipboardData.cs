using CustomUtils.Editor.Scripts.FigmaBridge.Clipboard;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors.Data;
using CustomUtils.Editor.Scripts.FigmaBridge.Margins;
using Newtonsoft.Json;

namespace CustomUtils.Editor.Scripts.FigmaBridge.Texts
{
    internal sealed class TextFigmaClipboardData : FigmaClipboardData
    {
        [JsonProperty("rectTransform")] internal RectTransformFigmaClipboardData RectTransform { get; private set; }
        [JsonProperty("fill")] internal ColorFigmaClipboardData Fill { get; private set; }
        [JsonProperty("text")] internal string Text { get; private set; }
    }
}
