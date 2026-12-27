using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>설정의 '입체 효과' 줄 (add-depth-look): 첫 줄(음악) 위에 놓는다. 씬에 있으면 그대로 쓰고, 없을 때만 만든다.</summary>
    public sealed partial class Overlays {
        public const string DepthButtonName = "Depth";
        public Button depthButton;
        private Text depthPill;

        /// <summary>새로 만들었으면 true.</summary>
        public bool EnsureDepthButton() {
            if (settings == null) {
                return false;
            }
            if (depthButton == null) {
                var found = settings.transform.Find(DepthButtonName);
                depthButton = found != null ? found.GetComponent<Button>() : null;
            }
            if (depthButton != null) {
                depthPill = settingsPillOf(depthButton);
                return false;
            }
            depthButton = MenuButton(settings.transform, DepthButtonName, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, "입체 효과", null);
            var rows = SettingsLayout.Rows();
            depthPill = ValueRow(depthButton, rows[0] + SettingsLayout.RowHeight + SettingsLayout.RowGap, UiKit.Good);
            LinkSettingsRows();
            return true;
        }

        private void RefreshDepthRow(Domain.Model.GameSettings s) {
            if (depthPill == null) {
                return;
            }
            UiKit.SetButtonText(depthButton, "입체 효과");
            SetPill(depthPill, s.DepthEffects);
        }
    }
}
