using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 목표 카드에 붙는 갈래 칸 — 카드와 같은 폭, 틈 없이 이어 붙어 한 덩어리로 보인다.
    /// 위에서부터: 같은 폭 3분할 탭(그림 + 짧은 글) · 그 갈래의 현재 목표 한 줄 · 진행 막대. 이야기 목표가 큰 글, 갈래는 작은 글.
    /// </summary>
    public sealed class BranchPicker : MonoBehaviour {
        public const float MinWidth = 156f;   // 탭 하나가 52 이상이어야 그림 + 글이 들어간다
        private const float Height = 54f;
        private const float Margin = 4f;
        private const float TabGap = 2f;
        private const float TabHeight = 18f;
        private const float IconSize = 11f;
        private const int TabFontSize = 10;
        private const int LineFontSize = 10;

        private GameObject panel;
        private RectTransform box;
        private Text line;
        private Image bar;
        private Button[] buttons;
        private BranchId[] ids;

        /// <summary>count 개 탭 중 index 번째가 차지하는 가로 비율(0~1) — 항상 같은 폭.</summary>
        public static (float min, float max) TabSpan(int count, int index) {
            return (index / (float)count, (index + 1) / (float)count);
        }

        /// <summary>진행 막대 비율. 목표 수가 0 이하면 0, 넘치면 1.</summary>
        public static float Ratio(int done, int count) {
            return count <= 0 ? 0f : Mathf.Clamp01(done / (float)count);
        }

        /// <summary>카드가 좁아도 탭이 읽히는 폭.</summary>
        public static float PanelWidth(float cardWidth) {
            return Mathf.Max(cardWidth, MinWidth);
        }

        public static void Ensure(Hud hud) {
            var card = (RectTransform)hud.questTitle.transform.parent;
            if (card.GetComponent<BranchPicker>() == null) {
                card.gameObject.AddComponent<BranchPicker>().Build(card);
            }
        }

        private void Build(RectTransform card) {
            box = card;
            // 카드 아래에 틈 없이 이어 붙인다: 가로로 카드 폭만큼 늘어난다
            var img = UiKit.Box(card, "Branches", new Vector2(0f, 0f), Vector2.zero, new Vector2(0f, Height), UiKit.Panel);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, Height);
            panel = img.gameObject;

            var specs = Game.I.Data.Branches;
            buttons = new Button[specs.Count];
            ids = new BranchId[specs.Count];
            for (int i = 0; i < specs.Count; i++) {
                var id = specs[i].Id;
                ids[i] = id;
                buttons[i] = MakeTab(panel.transform, id, specs[i].Name, i, specs.Count);
            }
            line = UiKit.Label(panel.transform, "Goal", new Vector2(0f, 1f), new Vector2(Margin + 2f, -(Margin + TabHeight + 3f)),
                new Vector2(0f, 13f), LineFontSize, TextAnchor.MiddleLeft, UiKit.Paper, "");
            Stretch(line.rectTransform, Margin + 2f, Margin + 2f);
            line.resizeTextForBestFit = true;
            line.resizeTextMinSize = 8;
            line.resizeTextMaxSize = LineFontSize;
            line.verticalOverflow = VerticalWrapMode.Truncate;

            bar = UiKit.Bar(panel.transform, "Progress", new Vector2(0f, 0f), new Vector2(Margin + 2f, 4f), new Vector2(0f, 5f), UiKit.Good);
            Stretch((RectTransform)bar.transform.parent, Margin + 2f, Margin + 2f);
        }

        private Button MakeTab(Transform parent, BranchId id, string text, int index, int count) {
            var span = TabSpan(count, index);
            var button = UiKit.MakeButton(parent, id.ToString(), new Vector2(0f, 1f), new Vector2(0f, -Margin), new Vector2(0f, TabHeight), text, () => Game.I.SelectBranch(id));
            var rt = (RectTransform)button.transform;
            rt.anchorMin = new Vector2(span.min, 1f);
            rt.anchorMax = new Vector2(span.max, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(index == 0 ? Margin : TabGap / 2f, rt.offsetMin.y);
            rt.offsetMax = new Vector2(index == count - 1 ? -Margin : -TabGap / 2f, rt.offsetMax.y);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, TabHeight);
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = TabFontSize;
            label.alignment = TextAnchor.MiddleCenter;
            // 그림은 글 왼쪽에 — 글은 오른쪽으로 조금 밀어 겹치지 않게
            var labelRect = label.rectTransform;
            labelRect.offsetMin = new Vector2(IconSize + 4f, labelRect.offsetMin.y);
            var icon = UiKit.Picture(button.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(IconSize, IconSize), IconOf(id));
            icon.raycastTarget = false;
            return button;
        }

        private static Sprite IconOf(BranchId id) {
            switch (id) {
                case BranchId.Farm: return WorldArt.Item(ItemId.Strawberry);
                case BranchId.Battle: return HeroArt.WeaponIdle("sword");
                default: return WorldArt.Pickup("gold");
            }
        }

        private static void Stretch(RectTransform r, float left, float right) {
            r.anchorMin = new Vector2(0f, r.anchorMin.y);
            r.anchorMax = new Vector2(1f, r.anchorMax.y);
            r.offsetMin = new Vector2(left, r.offsetMin.y);
            r.offsetMax = new Vector2(-right, r.offsetMax.y);
        }

        private void LateUpdate() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            panel.SetActive(g.IsBranchUnlocked);
            if (!panel.activeSelf) {
                return;
            }
            // Hud 가 글에 맞춰 카드 폭을 정한 뒤, 탭이 안 읽히게 좁으면 넓힌다
            float width = PanelWidth(box.rect.width);
            if (width > box.rect.width) {
                box.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
            line.text = g.BranchLine(out float ratio);
            bar.fillAmount = ratio;
            for (int i = 0; i < buttons.Length; i++) {
                UiKit.Highlight(buttons[i], g.Branch.Selected == ids[i]);
            }
        }
    }
}
