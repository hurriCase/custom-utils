using System.Collections.Generic;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.UI.Theme.Databases.Base;
using UnityEngine;

#if MULTI_THEME
using CustomUtils.Runtime.Extensions.Observables;
#endif

namespace CustomUtils.Runtime.UI.Theme.ColorModifiers.Base
{
    internal abstract class GenericColorModifierBase<TColor> : ColorModifierBase
    {
        protected abstract IThemeDatabase<TColor> ThemeDatabase { get; }

        [SerializeField, HideInInspector] protected string currentColorName;

        private TColor _currentColor;

        protected virtual void Awake()
        {
#if MULTI_THEME
            ThemeHandler.CurrentThemeType
                .Where(this, static self => self.enabled)
                .SubscribeUntilDestroy(this, static self => self.UpdateColor(self.currentColorName));
#endif
        }

        internal override void UpdateColor(string guid, bool isForce = false)
        {
            if (!ThemeDatabase.TryGetColorByGuid(guid, out var color)
                || (!isForce && EqualityComparer<TColor>.Default.Equals(color, _currentColor)))
                return;

            var isColorNameChanged = currentColorName != guid;

            OnUpdateColor(color);
            currentColorName = guid;
            _currentColor = color;

            if (isColorNameChanged)
                this.MarkAsDirty();
        }

        protected abstract void OnUpdateColor(TColor gradient);
    }
}