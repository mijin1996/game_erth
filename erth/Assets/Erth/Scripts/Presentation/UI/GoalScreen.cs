using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 기록 창의 목표 탭: 갈래(농사 · 전투 · 장사)마다 한 줄 — 이름, 지금 목표, 진행 막대. 누르면 그 갈래를 고른다.
    /// 화면의 '할 일' 트래커(현재 목표 한 줄)는 그대로 두고, 여기서는 모든 갈래를 한눈에 보고 고른다. 씬에 "Goal Panel" 이 있으면 그것을 쓴다.
    /// </summary>
    public sealed class GoalScreen {
        public const string PanelName = "Goal Panel";
        public const string LockedNote = "이야기책이 열리고 첫 안내가 끝나면 갈래를 고를 수 있어요";
        public const string PickNote = "하고 싶은 갈래를 눌러 고르세요 — 화면 위 '할 일' 아래에 그 갈래 목표가 따라와요";
        private const float RowWidth = 300f;
        private const float RowHeight = 48f;
        private const float RowGap = 6f;
        private const float FirstRowY = 52f;
        private const float BarHeight = 5f;
        private const float BarInset = 8f;

        public readonly struct Row {
            public readonly string Title, Line;
            public readonly float Ratio;
            public readonly bool IsSelected;

            public Row(string title, string line, float ratio, bool isSelected) {
                Title = title;
                Line = line;
                Ratio = ratio;
                IsSelected = isSelected;
            }
        }

        public const string StatusName = "Status Card";
        private const float StatusY = -120f, StatusHeight = 68f, StatusInset = 8f, StatusWidth = 440f;   // 갈래 줄 아래 ~ 탭 줄 위의 빈 띠
        private static readonly Color StatusBack = new Color(0.1f, 0.11f, 0.19f, 1f);
        private Text caveLine, materialLine, forgeLine;
        private Image caveLock;

        public GameObject Root { get; private set; }
        public Button[] Rows { get; private set; }
        public Text Heading { get; private set; }
        public Text Note { get; private set; }
        private Image[] bars = new Image[0];
        private BranchId[] ids = new BranchId[0];

        /// <summary>한 갈래 줄의 글: 이름(고른 갈래는 ✓), 지금 목표와 진행, 막대 비율. 다 끝냈으면 "모두 끝냈어요".</summary>
        public static Row RowOf(BranchSpec spec, BranchState state, Func<string, int> built) {
            bool isSelected = state.Selected == spec.Id;
            string title = isSelected ? spec.Name + "  ✓" : spec.Name;
            var goal = BranchService.CurrentGoal(state, new[] { spec }, spec.Id);
            if (goal == null) {
                return new Row(title, "모두 끝냈어요", 1f, isSelected);
            }
            int done = BranchService.Done(state.Of(spec.Id), goal, built);
            return new Row(title, $"{goal.Text} {done}/{goal.Count}", BranchPicker.Ratio(done, goal.Count), isSelected);
        }

        public static GoalScreen Build(Transform canvasT, IReadOnlyList<BranchSpec> specs, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            var screen = new GoalScreen();
            var found = canvasT.Find(PanelName);
            screen.Root = found != null ? found.gameObject : UiKit.Fill(canvasT, PanelName, new Color(0.06f, 0.06f, 0.1f, 0.94f)).gameObject;
            var t = screen.Root.transform;
            screen.Heading = Piece(t, "Heading") ?? UiKit.Label(t, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(400f, 30f), 20, TextAnchor.MiddleCenter, UiKit.Gold, "목표");
            screen.Note = Piece(t, "Note") ?? UiKit.Label(t, "Note", new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(560f, 28f), 11, TextAnchor.UpperCenter, UiKit.Paper, "");
            screen.Rows = new Button[specs.Count];
            screen.bars = new Image[specs.Count];
            screen.ids = new BranchId[specs.Count];
            for (int i = 0; i < specs.Count; i++) {
                screen.ids[i] = specs[i].Id;
                var piece = t.Find("Row " + specs[i].Id);
                screen.Rows[i] = piece != null ? piece.GetComponent<Button>()
                    : makeButton(t, "Row " + specs[i].Id, new Vector2(0f, FirstRowY - i * (RowHeight + RowGap)), new Vector2(RowWidth, RowHeight), "");
                var label = screen.Rows[i].GetComponentInChildren<Text>();
                label.fontSize = 11;
                label.alignment = TextAnchor.MiddleCenter;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(2f, BarHeight + 6f);   // 글은 위쪽, 막대는 아래
                label.rectTransform.offsetMax = new Vector2(-2f, -2f);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var bar = screen.Rows[i].transform.Find("Progress");
                screen.bars[i] = bar != null ? bar.Find("Fill").GetComponent<Image>()
                    : UiKit.Bar(screen.Rows[i].transform, "Progress", new Vector2(0f, 0f), new Vector2(BarInset, 5f), new Vector2(RowWidth - 2f * BarInset, BarHeight), UiKit.Good);
            }
            screen.BuildStatus(t);
            screen.Root.SetActive(false);
            return screen;
        }

        // 동굴 · 야간 재료 · 강화를 갈래 줄 아래 한 카드에. 씬에 "Status Card" 가 있으면 그것을 쓴다
        private void BuildStatus(Transform t) {
            var found = t.Find(StatusName);
            var box = found != null ? found : UiKit.Box(t, StatusName, new Vector2(0.5f, 0.5f), new Vector2(0f, StatusY), new Vector2(StatusWidth, StatusHeight), StatusBack).transform;
            caveLine = StatusLine(box, "Cave Line", 4f, 14f, 10, UiKit.Paper);
            materialLine = StatusLine(box, "Material Line", 20f, 14f, 10, UiKit.Paper);
            forgeLine = StatusLine(box, "Forge Line", 36f, 28f, 9, UiKit.Paper);
            var lockMark = box.Find("Lock Icon");
            caveLock = lockMark != null ? lockMark.GetComponent<Image>()
                : UiKit.Picture(box, "Lock Icon", new Vector2(0f, 1f), new Vector2(StatusInset + 4f, -11f), new Vector2(8f, 10f), Erth.Art.WorldArt.Lock());
            caveLock.raycastTarget = false;
        }

        private static Text StatusLine(Transform box, string name, float top, float height, int size, Color color) {
            var found = box.Find(name);
            if (found != null) {
                return found.GetComponent<Text>();
            }
            var label = UiKit.Label(box, name, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(StatusWidth - 2f * StatusInset, height), size, TextAnchor.UpperLeft, color, "");
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }

        /// <summary>동굴 · 야간 재료 · 강화 글을 갱신한다. 동굴이 잠겼으면 자물쇠와 조건 한 줄.</summary>
        public void ShowStatus(RecordStatus.CaveStatus cave, string materials, string forge) {
            caveLine.text = cave.IsLocked ? "     " + cave.Title + " · " + cave.Line : cave.Title + " · " + cave.Line;
            caveLine.color = cave.IsLocked ? new Color(0.45f, 0.54f, 0.62f, 1f) : UiKit.Paper;
            caveLock.gameObject.SetActive(cave.IsLocked);
            materialLine.text = "야간 재료  " + materials;
            forgeLine.text = "강화  " + forge.Replace("\n", "  ");
        }

        private static Text Piece(Transform parent, string name) {
            var found = parent.Find(name);
            return found != null ? found.GetComponent<Text>() : null;
        }

        public BranchId IdAt(int row) {
            return ids[row];
        }

        public void Show(IReadOnlyList<BranchSpec> specs, BranchState state, Func<string, int> built, bool isUnlocked) {
            Root.SetActive(true);
            Note.text = isUnlocked ? PickNote : LockedNote;
            for (int i = 0; i < Rows.Length; i++) {
                var row = RowOf(specs[i], state, built);
                UiKit.SetButtonText(Rows[i], row.Title + "\n" + row.Line);
                UiKit.Highlight(Rows[i], row.IsSelected);
                Rows[i].interactable = isUnlocked;
                bars[i].fillAmount = row.Ratio;
                Rows[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Rows[(i + Rows.Length - 1) % Rows.Length],
                    selectOnDown = Rows[(i + 1) % Rows.Length]
                };
            }
        }

        /// <summary>처음 선택할 줄 — 고른 갈래, 없으면 첫 줄.</summary>
        public int FirstRow(BranchState state) {
            int found = Array.IndexOf(ids, state.Selected);
            return found < 0 ? 0 : found;
        }

        public void Hide() {
            Root.SetActive(false);
        }

        public bool IsOpen => Root != null && Root.activeSelf;
    }
}
