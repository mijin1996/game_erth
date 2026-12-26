using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 끝(완성) 창 · 설정 창을 씬 값대로: 씬에 "Layout Baked" 표시가 있으면 코드는 위치 · 크기를 다시 정하지 않는다 (열 때마다 덮어쓰지 않음).
    /// 표시가 없는 옛 씬은 예전처럼 코드가 자리를 잡는다. 표시는 편집기 메뉴(빠진 창 씬에 만들기)가 자리를 구울 때 함께 둔다.
    /// </summary>
    public sealed partial class Overlays {
        public const string BakedMarker = "Layout Baked";
        private const string SettingsPillName = "Value";

        private static bool IsBaked(GameObject screen) {
            return screen != null && screen.transform.Find(BakedMarker) != null;
        }

        private static void MarkBaked(GameObject screen) {
            if (IsBaked(screen)) {
                return;
            }
            var marker = new GameObject(BakedMarker, typeof(RectTransform));
            marker.transform.SetParent(screen.transform, false);
            marker.SetActive(false);
        }

        /// <summary>끝 창의 계속 버튼 · 타이틀 버튼 · 안내 글 자리를 코드 기본값으로 둔다. 씬에 구워져 있으면 건드리지 않고 false.</summary>
        public bool ApplyClearLayout() {
            foreach (var button in new[] { keepButton, clearTitleButton }) {
                CardButton.ApplyPlain(button);
            }
            if (IsBaked(clear)) {
                return false;
            }
            ((RectTransform)keepButton.transform).anchoredPosition = new Vector2(0f, -100f);
            ((RectTransform)clearTitleButton.transform).anchoredPosition = new Vector2(0f, -132f);
            var clearMessage = clearText.rectTransform;
            clearMessage.anchoredPosition = new Vector2(0f, -45f);
            clearMessage.sizeDelta = new Vector2(500f, 60f);
            return true;
        }

        /// <summary>씬의 설정 창을 구워진 대로 쓴다: 줄 안의 칸 · 글 조각을 이름으로 찾아 잇는다 (위치 · 크기는 그대로).</summary>
        private void AdoptSettings() {
            musicPips = PipsOf(settings.transform.Find("음악 Row"));
            sfxPips = PipsOf(settings.transform.Find("효과음 Row"));
            shakePill = settingsPillOf(shakeButton);
            fullPill = settingsPillOf(fullButton);
            difficultyPill = settingsPillOf(difficultyButton);
            LinkSettingsRows();
        }

        private static Text settingsPillOf(Button b) {
            var piece = b.transform.Find(SettingsPillName);
            return piece != null ? piece.GetComponent<Text>() : null;
        }

        private static Image[] PipsOf(Transform row) {
            var pips = new Image[SettingsLayout.PipCount];
            for (int i = 0; i < pips.Length; i++) {
                pips[i] = row.Find("Pip " + (i + 1)).GetComponent<Image>();
            }
            return pips;
        }

        /// <summary>끝 창 · 설정 창의 자리를 씬에 굽는다 (편집기 메뉴에서). 이미 구워졌으면 건드리지 않는다. 바꿨으면 true.</summary>
        public bool BakeLayouts() {
            bool changed = false;
            if (!IsBaked(clear)) {
                ApplyClearLayout();
                MarkBaked(clear);
                changed = true;
            }
            if (!IsBaked(settings)) {
                ArrangeSettings();
                MarkBaked(settings);
                changed = true;
            }
            return changed;
        }
    }
}
