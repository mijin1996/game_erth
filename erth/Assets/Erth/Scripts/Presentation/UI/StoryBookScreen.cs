using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>이야기책 창에 채울 값 — 글을 이어 붙이지 않고 구역마다 따로 건넨다.</summary>
    public sealed class StoryBookView {
        public string groupName = "";
        public bool canSwitch;
        public readonly List<(string title, bool done)> pages = new List<(string, bool)>();
        public string nowTitle = "", nowLine = "";
        public bool allDone;
        public readonly int[] talentLevels = new int[GrowthState.TalentCount];
        public string levelText = "";
        public int xpInto, xpNeed;
        public string footer = "", zones = "";
    }

    /// <summary>
    /// 이야기책 창 — 바깥 틀 + 안 틀 안에 쪽 제목 · 이야기 진행 · 지금 할 일 · 능력치 칸 · XP 막대.
    /// 칸 나누기는 StoryBookLayout, 이 클래스는 그리기만 한다. 열 때마다 칸을 다시 채운다.
    /// </summary>
    public sealed class StoryBookScreen {
        private static readonly Color Back = new Color(0.17f, 0.19f, 0.31f, 1f);
        private static readonly Color DoneBack = new Color(0.17f, 0.31f, 0.24f, 1f);
        private static readonly Color SelectEdge = new Color(0.85f, 0.9f, 1f, 0.9f);   // 선택 표시는 1px 밝은 테두리
        private static readonly Color DimLabel = new Color(0.58f, 0.69f, 0.76f, 1f);
        public const string NowLabelName = "Now Label";
        public const string NowLabelText = "지금 할 일";
        private static readonly Color BarBack = new Color(0.07f, 0.08f, 0.14f, 1f);
        private static readonly Color StatChip = new Color(0.48f, 0.84f, 0.76f, 1f);

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public GameObject Root { get; private set; }
        public Button CloseButton { get; private set; }
        public Button SwitchButton { get; private set; }
        public bool IsOpen => Root != null && Root.activeSelf;

        private Text title, progressLabel, progressCount, nowTitle, nowLine, nowLabel, levelLabel, footer, zones;
        private RectTransform progressFill, xpFill;
        private RectTransform pageRow, statRow;

        public const string PanelName = "Story Book Panel";

        /// <summary>씬에 이미 놓인 창이 있으면 그대로 쓰고(자리 · 크기 · 색은 건드리지 않는다), 없을 때만 만든다.</summary>
        public static StoryBookScreen Build(Transform canvasT, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            var screen = new StoryBookScreen();
            var placed = canvasT.Find(PanelName);
            if (placed == null) {
                screen.Create(canvasT, makeButton);
            } else {
                screen.Root = placed.gameObject;
                screen.Bind();
                screen.Root.SetActive(false);
            }
            return screen;
        }

        // 이름으로 조각을 찾아 잇는다 — 방금 만든 창이든 씬에 저장된 창이든 같은 길
        private void Bind() {
            var t = Root.transform;
            title = t.Find("Title").GetComponent<Text>();
            progressLabel = t.Find("Progress Label").GetComponent<Text>();
            progressCount = t.Find("Progress Count").GetComponent<Text>();
            pageRow = (RectTransform)t.Find("Pages");
            progressFill = (RectTransform)t.Find("Progress Bar/Fill");
            nowTitle = t.Find("Now Card/Now Title").GetComponent<Text>();
            nowLine = t.Find("Now Card/Now Line").GetComponent<Text>();
            CalmNowCard((RectTransform)t.Find("Now Card"));
            statRow = (RectTransform)t.Find("Stats");
            levelLabel = t.Find("Level Label").GetComponent<Text>();
            xpFill = (RectTransform)t.Find("Xp Bar/Fill");
            footer = t.Find("Footer").GetComponent<Text>();
            zones = t.Find("Zones").GetComponent<Text>();
            CloseButton = t.Find("Close").GetComponent<Button>();
            SwitchButton = t.Find("Switch").GetComponent<Button>();
        }

        private void Create(Transform canvasT, Func<Transform, string, Vector2, Vector2, string, Button> makeButton) {
            Root = UiKit.Fill(canvasT, PanelName, new Color(0.06f, 0.06f, 0.1f, 0.85f)).gameObject;
            var t = Root.transform;
            UiKit.Box(t, "Window Frame", Center, Vector2.zero, StoryBookLayout.WindowSize, Pal.Hex("#7a4a2a")).raycastTarget = false;
            UiKit.Box(t, "Window Inner", Center, Vector2.zero, StoryBookLayout.InnerSize, Pal.Hex("#1b1e36")).raycastTarget = false;
            var heading = Line(t, "Title", StoryBookLayout.TitlePos, StoryBookLayout.TitleSize, 18, TextAnchor.MiddleCenter, UiKit.Gold, "이야기");
            UiKit.SetOutline(heading, true);
            Divider(t, StoryBookLayout.DividerY);

            Line(t, "Progress Label", StoryBookLayout.ProgressLabelPos, StoryBookLayout.LabelSize, 11, TextAnchor.MiddleLeft, UiKit.Paper, "이야기 진행");
            Line(t, "Progress Count", StoryBookLayout.ProgressLabelPos, StoryBookLayout.LabelSize, 11, TextAnchor.MiddleRight, UiKit.Gold, "");
            UiKit.Area(t, "Pages", Center, StoryBookLayout.PageRowPos, Vector2.zero);
            Bar(t, "Progress Bar", StoryBookLayout.ProgressBarPos, new Color(0.65f, 0.94f, 0.44f, 1f));

            // 정보 칸이라 다른 칸과 같은 어두운 카드 — 노란 테두리 · 갈색 채움 없이 작은 라벨 + 흰 내용 글
            var now = UiKit.Box(t, "Now Card", Center, StoryBookLayout.NowPos, StoryBookLayout.NowSize, Back);
            now.raycastTarget = false;
            Line(now.transform, "Now Title", new Vector2(0f, 5f), new Vector2(StoryBookLayout.NowSize.x - 20f, 16f), 13, TextAnchor.MiddleCenter, Color.white, "");
            Line(now.transform, "Now Line", new Vector2(0f, -12f), new Vector2(StoryBookLayout.NowSize.x - 20f, 20f), 11, TextAnchor.UpperCenter, Color.white, "");
            Line(now.transform, NowLabelName, new Vector2(0f, 18f), new Vector2(StoryBookLayout.NowSize.x - 20f, 12f), 9, TextAnchor.MiddleCenter, DimLabel, NowLabelText);

            UiKit.Area(t, "Stats", Center, StoryBookLayout.StatRowPos, Vector2.zero);
            Line(t, "Level Label", StoryBookLayout.XpLabelPos, StoryBookLayout.LabelSize, 11, TextAnchor.MiddleCenter, UiKit.Paper, "");
            Bar(t, "Xp Bar", StoryBookLayout.XpBarPos, new Color(0.37f, 0.71f, 0.91f, 1f));
            Line(t, "Footer", StoryBookLayout.FooterPos, StoryBookLayout.FooterSize, 10, TextAnchor.MiddleCenter, UiKit.Paper, "");
            Line(t, "Zones", StoryBookLayout.ZonesPos, StoryBookLayout.FooterSize, 10, TextAnchor.MiddleCenter, UiKit.Paper, "");

            makeButton(t, "Close", StoryBookLayout.ClosePos, StoryBookLayout.CloseSize, "X");
            var switchButton = makeButton(t, "Switch", StoryBookLayout.SwitchPos, StoryBookLayout.SwitchSize, "");
            CardButton.ApplyPlain(switchButton);
            Bind();
            Root.SetActive(false);
        }

        /// <summary>값을 칸마다 채운다 (열 때마다 부른다).</summary>
        public void Show(StoryBookView view) {
            title.text = "이야기";
            progressLabel.text = "이야기 진행  ·  " + view.groupName;
            int done = view.pages.FindAll(p => p.done).Count;
            progressCount.text = $"{done}/{view.pages.Count}";
            SetFill(progressFill, StoryBookLayout.Fill(done, view.pages.Count));
            FillPages(view);

            nowLabel.gameObject.SetActive(!view.allDone);
            nowTitle.text = view.allDone ? "이야기를 다 읽었어요" : view.nowTitle;
            nowLine.text = view.allDone ? "" : view.nowLine;
            FillStats(view);
            // 레벨 · XP 는 화면 위 Lv 에 이미 있어 이야기 탭에서는 보이지 않는다
            levelLabel.gameObject.SetActive(false);
            xpFill.parent.gameObject.SetActive(false);
            footer.text = view.footer;
            zones.text = view.zones;
            zones.gameObject.SetActive(!string.IsNullOrEmpty(view.zones));

            SwitchButton.gameObject.SetActive(view.canSwitch);
            if (view.canSwitch) {
                UiKit.SetButtonText(SwitchButton, "다른 이야기 ▶");
                SwitchButton.GetComponentInChildren<Text>().fontSize = 11;
            }
        }

        // 씬에 구워진 옛 '지금 할 일' 칸도 같은 모습으로: 노란 테두리를 끄고 어두운 카드 색, 작은 라벨 + 흰 글
        private void CalmNowCard(RectTransform card) {
            card.GetComponent<Image>().color = Back;
            foreach (Transform child in card) {
                if (child.name == "Edge") {
                    child.gameObject.SetActive(false);
                }
            }
            var label = card.Find(NowLabelName);
            nowLabel = label != null ? label.GetComponent<Text>()
                : Line(card, NowLabelName, new Vector2(0f, 18f), new Vector2(StoryBookLayout.NowSize.x - 20f, 12f), 9, TextAnchor.MiddleCenter, DimLabel, NowLabelText);
            nowTitle.color = Color.white;
            nowLine.color = Color.white;
            nowTitle.rectTransform.anchoredPosition = new Vector2(0f, 5f);
            nowLine.rectTransform.anchoredPosition = new Vector2(0f, -12f);
        }

        public void Open() {
            Root.SetActive(true);
        }

        public void Close() {
            Root.SetActive(false);
        }

        private void FillPages(StoryBookView view) {
            Clear(pageRow);
            var cells = StoryBookLayout.PageCells(view.pages.Count);
            bool nowMarked = false;
            for (int i = 0; i < cells.Count; i++) {
                bool done = view.pages[i].done;
                bool isNow = !done && !nowMarked;
                nowMarked |= isNow;
                var card = UiKit.Box(pageRow, "Page " + (i + 1), Center, cells[i].pos - StoryBookLayout.PageRowPos, cells[i].size, done ? DoneBack : Back);
                card.raycastTarget = false;
                if (isNow) {
                    Edge(card.rectTransform);   // 지금 이야기 = 1px 밝은 테두리
                }
                // 번호는 두지 않는다 — 끝낸 이야기만 ✓, 이름은 칸 가운데
                if (done) {
                    var check = Line(card.transform, "Check", new Vector2(0f, cells[i].size.y * 0.5f - 11f), new Vector2(cells[i].size.x, 16f), 14, TextAnchor.MiddleCenter, UiKit.Good, "✓");
                    UiKit.SetOutline(check, false);
                }
                float nameTop = done ? -8f : 0f;
                Line(card.transform, "Name", new Vector2(0f, nameTop), new Vector2(cells[i].size.x - 8f, cells[i].size.y - (done ? 24f : 8f)), 10, done ? TextAnchor.UpperCenter : TextAnchor.MiddleCenter, UiKit.Paper, view.pages[i].title);
            }
        }

        private void FillStats(StoryBookView view) {
            Clear(statRow);
            var cells = StoryBookLayout.StatCells();
            for (int i = 0; i < cells.Count; i++) {
                var card = UiKit.Box(statRow, "Stat " + i, Center, cells[i].pos - StoryBookLayout.StatRowPos, cells[i].size, Back);
                card.raycastTarget = false;
                var id = (TalentId)i;
                var sprite = FileArt.Talent(id);
                var icon = UiKit.Picture(card.transform, "Icon", Center, new Vector2(-cells[i].size.x * 0.5f + 16f, 6f), new Vector2(16f, 16f), sprite);
                icon.raycastTarget = false;
                if (sprite == null) {
                    icon.sprite = WorldArt.Pixel();
                    icon.color = StatChip;
                    icon.rectTransform.sizeDelta = new Vector2(8f, 8f);
                }
                var level = Line(card.transform, "Level", new Vector2(8f, 6f), new Vector2(cells[i].size.x - 32f, 20f), 16, TextAnchor.MiddleCenter, UiKit.Paper, view.talentLevels[i].ToString());
                UiKit.SetOutline(level, false);
                Line(card.transform, "Name", new Vector2(0f, -12f), new Vector2(cells[i].size.x, 14f), 10, TextAnchor.MiddleCenter, UiKit.Gold, GrowthService.NameOf(id));
            }
        }

        private static void Clear(RectTransform row) {
            for (int i = row.childCount - 1; i >= 0; i--) {
                UnityEngine.Object.Destroy(row.GetChild(i).gameObject);
            }
        }

        private static Text Line(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color, string text) {
            var label = UiKit.Label(parent, name, Center, pos, size, fontSize, align, color, text);
            UiKit.SetOutline(label, false);
            return label;
        }

        private static void Divider(Transform parent, float y) {
            UiKit.Line(parent, "Divider", new Vector2(0f, y), new Vector2(StoryBookLayout.ContentWidth, 2f), Pal.Hex("#3a3d5c"));
        }

        // 막대: 어두운 바탕 위에 왼쪽부터 채우는 색 조각
        private static RectTransform Bar(Transform parent, string name, Vector2 pos, Color fill) {
            var back = UiKit.Box(parent, name, Center, pos, StoryBookLayout.BarSize, BarBack);
            back.raycastTarget = false;
            var bar = UiKit.Fill(back.transform, "Fill", fill);
            bar.raycastTarget = false;
            return bar.rectTransform;
        }

        private static void SetFill(RectTransform fill, float amount) {
            fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
        }

        // 지금 칸을 알리는 금색 테두리 (네 변)
        private static void Edge(RectTransform card) {
            const float w = 1f;
            var gold = SelectEdge;
            var sides = new[] { (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -w), Vector2.zero), (new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, w)),
                (new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w, 0f)), (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-w, 0f), Vector2.zero) };
            foreach (var (min, max, offMin, offMax) in sides) {
                var edge = UiKit.Fill(card, "Edge", gold);
                edge.raycastTarget = false;
                edge.rectTransform.anchorMin = min;
                edge.rectTransform.anchorMax = max;
                edge.rectTransform.offsetMin = offMin;
                edge.rectTransform.offsetMax = offMax;
            }
        }
    }
}
