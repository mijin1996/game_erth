using System;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>기록 창의 재능 탭: 집중 재능을 고르는 선택 칸 목록 (집중 없음 + 재능 다섯). 씬에 "Talent Panel" 이 있으면 그것을 쓴다.</summary>
    public sealed class TalentScreen {
        public const string PanelName = "Talent Panel";
        private const float CellWidth = 280f;
        private const float CellHeight = 26f;
        private const float CellGap = 4f;
        private const float FirstCellY = 62f;   // 가운데 기준 위쪽

        public GameObject Root { get; private set; }
        public Button[] Cells { get; private set; }   // 0 = 집중 없음, 1.. = 재능
        public Text Heading { get; private set; }
        public Text Summary { get; private set; }

        public static TalentScreen Build(Transform canvasT, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            var screen = new TalentScreen();
            var found = canvasT.Find(PanelName);
            screen.Root = found != null ? found.gameObject : UiKit.Fill(canvasT, PanelName, new Color(0.06f, 0.06f, 0.1f, 0.94f)).gameObject;
            var t = screen.Root.transform;
            screen.Heading = Piece<Text>(t, "Heading") ?? UiKit.Label(t, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(400f, 30f), 20, TextAnchor.MiddleCenter, UiKit.Gold, "재능");
            screen.Summary = Piece<Text>(t, "Summary") ?? UiKit.Label(t, "Summary", new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(560f, 36f), 11, TextAnchor.UpperCenter, UiKit.Paper, "");
            screen.Cells = new Button[GrowthState.TalentCount + 1];
            for (int i = 0; i < screen.Cells.Length; i++) {
                var piece = t.Find("Cell " + i);
                screen.Cells[i] = piece != null ? piece.GetComponent<Button>()
                    : makeButton(t, "Cell " + i, new Vector2(0f, FirstCellY - i * (CellHeight + CellGap)), new Vector2(CellWidth, CellHeight), "");
                screen.Cells[i].GetComponentInChildren<Text>().fontSize = 12;
            }
            screen.Root.SetActive(false);
            return screen;
        }

        private static T Piece<T>(Transform parent, string name) where T : Component {
            var found = parent.Find(name);
            return found != null ? found.GetComponent<T>() : null;
        }

        /// <summary>칸 글자: 집중 없음 / 재능 이름 · 레벨 (집중 중이면 표시). 집중 재능은 경험이 두 배로 쌓인다.</summary>
        public static string CellText(GrowthState state, int cell) {
            if (cell == 0) {
                return state.Focus == GrowthState.NoFocus ? "집중 없음  ✓" : "집중 없음";
            }
            var id = (TalentId)(cell - 1);
            string mark = state.Focus == (int)id ? "  ✓ 집중" : "";
            return $"{GrowthService.NameOf(id)}  Lv {GrowthService.TalentLevel(state, id)}{mark}";
        }

        /// <summary>집중 칸 번호 (없음 = 0).</summary>
        public static int FocusCell(GrowthState state) {
            return state.Focus == GrowthState.NoFocus ? 0 : state.Focus + 1;
        }

        public void Show(GrowthState state) {
            Root.SetActive(true);
            Summary.text = $"{GrowthService.LevelText(state)}\n집중한 재능은 경험이 두 배로 쌓여요";
            for (int i = 0; i < Cells.Length; i++) {
                UiKit.SetButtonText(Cells[i], CellText(state, i));
                UiKit.Highlight(Cells[i], i == FocusCell(state));
                Cells[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Cells[(i + Cells.Length - 1) % Cells.Length],
                    selectOnDown = Cells[(i + 1) % Cells.Length]
                };
            }
        }

        public void Hide() {
            Root.SetActive(false);
        }

        public bool IsOpen => Root != null && Root.activeSelf;
    }
}
