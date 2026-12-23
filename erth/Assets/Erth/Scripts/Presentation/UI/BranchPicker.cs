using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>목표 창 바로 아래에 붙는 갈래 고르기 칸. 창을 따라 열리고 닫힌다.</summary>
    public sealed class BranchPicker : MonoBehaviour {
        private const float Width = 230f;
        private const float Height = 42f;
        private const float ButtonWidth = 70f;
        private const float ButtonHeight = 18f;
        private const float Margin = 6f;
        private const float Gap = 4f;

        private GameObject panel;
        private Text label;
        private Button[] buttons;
        private BranchId[] ids;

        public static void Ensure(Hud hud) {
            var box = (RectTransform)hud.questTitle.transform.parent;
            if (box.GetComponent<BranchPicker>() == null) {
                box.gameObject.AddComponent<BranchPicker>().Build(box);
            }
        }

        private void Build(RectTransform box) {
            var img = UiKit.Box(box, "Branches", new Vector2(0f, 0f), Vector2.zero, new Vector2(Width, Height), UiKit.Panel);
            img.rectTransform.pivot = new Vector2(0f, 1f);
            img.rectTransform.anchoredPosition = new Vector2(0f, -Gap);
            panel = img.gameObject;
            var topLeft = new Vector2(0f, 1f);
            label = UiKit.Label(panel.transform, "Goal", topLeft, new Vector2(8f, -3f), new Vector2(Width - 16f, 14f), 11,
                TextAnchor.UpperLeft, UiKit.Paper, "");
            var specs = Game.I.Data.Branches;
            buttons = new Button[specs.Count];
            ids = new BranchId[specs.Count];
            for (int i = 0; i < specs.Count; i++) {
                var id = specs[i].Id;
                ids[i] = id;
                buttons[i] = UiKit.MakeButton(panel.transform, id.ToString(), topLeft,
                    new Vector2(Margin + i * (ButtonWidth + Gap), -20f), new Vector2(ButtonWidth, ButtonHeight),
                    specs[i].Name, () => Game.I.SelectBranch(id));
                buttons[i].GetComponentInChildren<Text>().fontSize = 11;
            }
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
            label.text = g.BranchText();
            for (int i = 0; i < buttons.Length; i++) {
                UiKit.Highlight(buttons[i], g.Branch.Selected == ids[i]);
            }
        }
    }
}
