using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 음량 줄 한 칸 (이름 · ◀ ▶ · 눈금 10칸 · 퍼센트). 플레이 설정 창과 타이틀 음량 창이 같은 모양을 쓰도록 한 곳에 둔다.
    /// </summary>
    public static class VolumeRow {
        public const string PipPrefix = "Pip ";
        private static readonly Color PipOn = UiCard.BarOn;
        private static readonly Color PipOff = UiCard.BackDim;

        /// <summary>줄 카드를 만들고 ◀ ▶ · 퍼센트 글자를 그 안으로 옮긴다. 눈금 칸을 돌려준다.</summary>
        public static Image[] Build(Transform parent, string label, float y, Button down, Button up, Text percent) {
            var center = new Vector2(0.5f, 0.5f);
            var rowSize = new Vector2(SettingsLayout.RowWidth, SettingsLayout.RowHeight);
            var row = UiKit.Box(parent, label + " Row", center, new Vector2(0f, y), rowSize, UiCard.Back);
            row.raycastTarget = false;
            row.transform.SetAsFirstSibling();
            var name = UiKit.Label(row.transform, "Name", center, new Vector2(SettingsLayout.NameX, 0f), new Vector2(SettingsLayout.NameWidth, 20f), UiType.Name, TextAnchor.MiddleLeft, UiKit.Paper, label);
            name.alignment = TextAnchor.MiddleLeft;
            Place(down, row.transform, SettingsLayout.DownX);
            Place(up, row.transform, SettingsLayout.UpX);
            percent.transform.SetParent(row.transform, false);
            var pr = percent.rectTransform;
            pr.anchorMin = pr.anchorMax = center;
            pr.anchoredPosition = new Vector2(SettingsLayout.PercentX, 0f);
            pr.sizeDelta = new Vector2(SettingsLayout.PercentWidth, 20f);
            percent.fontSize = UiType.Name;
            percent.alignment = TextAnchor.MiddleRight;
            var pips = new Image[SettingsLayout.PipCount];
            for (int i = 0; i < pips.Length; i++) {
                pips[i] = UiKit.Box(row.transform, PipPrefix + (i + 1), center, new Vector2(SettingsLayout.PipX(i), 0f), new Vector2(SettingsLayout.PipWidth, 14f), PipOff);
                pips[i].raycastTarget = false;
            }
            return pips;
        }

        /// <summary>이미 만들어진 줄에서 눈금 칸을 이름으로 찾는다.</summary>
        public static Image[] PipsOf(Transform row) {
            var pips = new Image[SettingsLayout.PipCount];
            for (int i = 0; i < pips.Length; i++) {
                pips[i] = row.Find(PipPrefix + (i + 1)).GetComponent<Image>();
            }
            return pips;
        }

        /// <summary>0~1 음량만큼 눈금을 밝힌다.</summary>
        public static void Fill(Image[] pips, float value) {
            int filled = SettingsLayout.FilledPips(value);
            for (int i = 0; i < pips.Length; i++) {
                pips[i].color = i < filled ? PipOn : PipOff;
            }
        }

        private static void Place(Button b, Transform row, float x) {
            b.transform.SetParent(row, false);
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, 0f);
            r.sizeDelta = new Vector2(SettingsLayout.StepSize, SettingsLayout.StepSize);
            var label = b.GetComponentInChildren<Text>();
            if (label != null) {
                label.fontSize = 10;
            }
        }
    }
}
