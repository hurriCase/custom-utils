using CustomUtils.Editor.Scripts.CustomEditorUtilities.Scopes;
using CustomUtils.Editor.Scripts.FigmaBridge.Colors.Data;
using CustomUtils.Runtime.UI.Theme;
using UnityEngine;

namespace CustomUtils.Editor.Scripts.FigmaBridge.Colors
{
    internal static class ThemeComponentFigmaApplier
    {
        internal static void Apply(Component target, ColorFigmaClipboardData fillData, string undoName)
        {
            if (fillData == null)
                return;

            if (!target.TryGetComponent<ThemeComponent>(out var themeComponent))
            {
                Debug.LogWarning($"[{nameof(ThemeComponentFigmaApplier)}::{nameof(Apply)}] " +
                                 $"'{target.name}' has no {nameof(ThemeComponent)}, fill skipped");
                return;
            }

            var style = ThemeStyleFigmaFactory.Create(fillData, themeComponent.Style);

            using (new RecordUndoScope(themeComponent, undoName))
                themeComponent.UpdateStyle(style);
        }
    }
}
