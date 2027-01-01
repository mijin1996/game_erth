using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 기록 창의 책 화면 — 나무 표지 · 크림 두 쪽 · 왼쪽 책갈피 탭 5개(N 배지) · 쪽 넘김. 탭마다 다른 창을 띄우지 않고 이 책 안에서 내용만 바꾼다.
    /// 씬에 놓인 "Record Book" 이 있으면 조각을 이름으로 찾아 그대로 쓰고, 없는 조각만 만든다 (탭 · 분류 · 쪽 넘김 · 설명 자리는 Show 가 덮어쓰지 않는다).
    /// 칸(Cell)의 자리 · 크기만은 격자 / 목록에 따라 열 때마다 정한다. 내용 모양은 RecordPages, 자리는 RecordBookLayout.
    /// </summary>
    public sealed class RecordBook {
        public const string RootName = "Record Book";
        private const string PageName = "Page";
        private static readonly RecordBookLayout Land = RecordBookLayout.Landscape;   // 씬에 놓이는 기본(가로) 자리
        private RecordBookLayout layout = Land;   // 지금 깔린 자리 — 세로 화면이면 Portrait
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Ink = Pal.Hex("#4a2a12");
        private static readonly Color Shade = Pal.Hex("#55321a");
        private static readonly Color Paper = Pal.Hex("#f6e6c4");
        private static readonly Color Good = Pal.Hex("#3f8f3a");

        public RectTransform Root { get; private set; }
        public Button[] Tabs { get; private set; }
        public Image[] Badges { get; private set; }
        public Button[] Chips { get; private set; }
        public Button[] Cells { get; private set; }
        public Button Prev { get; private set; }
        public Button Next { get; private set; }
        public Button Close { get; private set; }
        public Button Haru { get; private set; }
        public Button CornerPrev { get; private set; }
        public Button CornerNext { get; private set; }
        public PageTurn Turn { get; } = new PageTurn();
        public Text Title, Count, LeftNumber, RightNumber, DetailTitle, DetailLines, DetailBody, NoteTitle, NoteText;
        private Image picture, pictureIcon, noteBox, frame, divider, turnImage;
        private BookPage pendingContent;
        private RecordBookState pendingState;
        private bool[] pendingNew;
        private RectTransform page;

        public bool IsShown => Root != null && Root.gameObject.activeSelf;

        public static RecordBook Build(Transform canvasT) {
            var book = new RecordBook();
            var found = canvasT.Find(RootName) as RectTransform;
            book.Root = found != null ? found : CreateRoot(canvasT);
            book.page = (RectTransform)book.Root.Find(PageName);
            book.Bind();
            book.Root.gameObject.SetActive(false);
            return book;
        }

        private static RectTransform CreateRoot(Transform canvasT) {
            var root = UiKit.Stretch(canvasT, RootName);
            var dim = UiKit.Fill(root, "Dim", new Color(0.04f, 0.03f, 0.02f, 0.7f));
            dim.raycastTarget = true;   // 뒤의 게임 화면을 누르지 못하게
            var pageBox = UiKit.Area(root, PageName, Center, Vector2.zero, Land.Window);
            pageBox.pivot = Center;
            return root;
        }

        // 이름으로 조각을 찾고, 없으면 만든다 — 씬에 놓인 책과 새로 만든 책이 같은 길
        private void Bind() {
            frame = MakeImage("Frame", new Rect(0f, 0f, Land.Window.x, Land.Window.y), SpriteStore.Find("ui_book_frame"), Paper);
            frame.transform.SetAsFirstSibling();
            Tabs = new Button[RecordLayout.TabCount];
            Badges = new Image[RecordLayout.TabCount];
            for (int i = 0; i < Tabs.Length; i++) {
                string id = ((RecordTab)i).ToString();
                Tabs[i] = MakeButton("Tab " + id, Land.TabSlot(i), SpriteStore.Find("ui_book_tab"), false);
                MakeLabel(Tabs[i].transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, RecordLayout.TabNames[i], true);
                Badges[i] = MakeImage("Badge " + id, Land.BadgeRect(i), SpriteStore.Find("ui_book_badge"), Color.white);
                var n = MakeLabel(Badges[i].transform, "N", Rect.zero, UiType.Caption, TextAnchor.MiddleCenter, Color.white, "N", true);
                n.fontStyle = FontStyle.Bold;
                Badges[i].transform.SetAsLastSibling();
            }
            Title = MakeLabel(page, "Title", Land.Title, UiType.Title, TextAnchor.MiddleLeft, Ink, "", false);
            Count = MakeLabel(page, "Count", Land.Count, UiType.Body, TextAnchor.MiddleRight, Shade, "", false);
            Chips = new Button[RecordBookLayout.MaxChips];
            for (int i = 0; i < Chips.Length; i++) {
                Chips[i] = MakeButton("Chip " + i, Land.ChipRect(i), SpriteStore.Find("ui_book_chip"), true);
                MakeLabel(Chips[i].transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, "", true);
            }
            Cells = new Button[RecordBookLayout.GridPerPage];
            for (int i = 0; i < Cells.Length; i++) {
                Cells[i] = BindCell(i);
            }
            Prev = FooterButton("Prev", Land.Prev, "◀ 이전 쪽", TextAnchor.MiddleLeft);
            Next = FooterButton("Next", Land.Next, "다음 쪽 ▶", TextAnchor.MiddleRight);
            LeftNumber = MakeLabel(page, "Left Number", Land.LeftNumber, UiType.Body, TextAnchor.MiddleCenter, Shade, "1", false);
            RightNumber = MakeLabel(page, "Right Number", Land.RightNumber, UiType.Body, TextAnchor.MiddleCenter, Shade, "2", false);
            Close = FooterButton("Close", Land.Close, "닫기", TextAnchor.MiddleRight);
            Haru = FooterButton("Haru", Land.Haru, "", TextAnchor.MiddleLeft);
            Haru.gameObject.SetActive(false);
            CornerPrev = CornerButton("Corner Prev", Land.CornerPrev);
            CornerNext = CornerButton("Corner Next", Land.CornerNext);
            turnImage = MakeImage("Turn", Land.PageArea, null, Color.white);
            turnImage.gameObject.SetActive(false);
            AddDriver();

            picture = MakeImage("Picture", Land.Picture, SpriteStore.Find("ui_book_card"), Color.white, true);
            var iconRect = new Rect(Land.Picture.x + 11f, Land.Picture.y + 12f, 44f, 44f);
            pictureIcon = MakeImage("Picture Icon", iconRect, null, Color.white);
            pictureIcon.preserveAspect = true;
            DetailTitle = MakeLabel(page, "Detail Title", Land.DetailTitle, UiType.Name, TextAnchor.MiddleLeft, Ink, "", false);
            DetailLines = MakeLabel(page, "Detail Lines", Land.DetailLines, UiType.Body, TextAnchor.UpperLeft, Shade, "", false);
            divider = MakeImage("Divider", Land.Divider, null, Pal.Hex("#c9ae7a"));
            divider.raycastTarget = false;
            DetailBody = MakeLabel(page, "Detail Body", Land.Body, UiType.Body, TextAnchor.UpperLeft, Ink, "", false);
            noteBox = MakeImage("Note Box", Land.Note, SpriteStore.Find("ui_book_box"), Color.white, true);
            NoteTitle = MakeLabel(noteBox.transform, "Note Title", new Rect(8f, 5f, Land.Note.width - 16f, 14f), UiType.Body, TextAnchor.MiddleLeft, Shade, "", false);
            NoteText = MakeLabel(noteBox.transform, "Note Text", new Rect(8f, 20f, Land.Note.width - 16f, Land.Note.height - 22f), UiType.Body, TextAnchor.UpperLeft, Ink, "", false);
            foreach (var chip in Chips) {
                chip.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향 키는 탭 · 칸 옮기기에 쓴다
            }
            foreach (var b in new[] { Prev, Next, Close, Haru, CornerPrev, CornerNext }) {
                b.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            foreach (var t in Tabs) {
                t.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        private Button BindCell(int index) {
            var rect = Land.GridCell(index);
            var cell = MakeButton("Cell " + index, rect, SpriteStore.Find("ui_book_card"), true);
            var local = new Rect(0f, 0f, rect.width, rect.height);
            MakeLabel(cell.transform, "Label", local, UiType.Caption, TextAnchor.MiddleCenter, Ink, "", false);
            MakeLabel(cell.transform, "Hint", local, UiType.Caption, TextAnchor.MiddleCenter, Shade, "", false);
            MakeLabel(cell.transform, "Check", local, UiType.Name, TextAnchor.UpperRight, Good, "✓", false);
            var icon = MakeImage("Icon", local, null, Color.white, false, cell.transform);
            icon.preserveAspect = true;
            icon.transform.SetAsFirstSibling();
            var bar = MakeImage("Bar", local, null, Pal.Hex("#c9ae7a"), false, cell.transform);
            bar.raycastTarget = false;
            MakeImage("Fill", local, null, Pal.Hex("#3f8f3a"), false, bar.transform).raycastTarget = false;
            cell.navigation = new Navigation { mode = Navigation.Mode.None };
            return cell;
        }

        // 쪽 모서리 누르기 자리 — 그림 없이 누르는 자리만 (말린 모서리 그림은 책 틀에 있다)
        private Button CornerButton(string name, Rect rect) {
            var placed = page.Find(name);
            if (placed != null) {
                return placed.GetComponent<Button>();
            }
            var button = MakeButton(name, rect, null, false);
            button.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            return button;
        }

        private void AddDriver() {
            if (Root.GetComponent<PageTurnDriver>() == null) {
                Root.gameObject.AddComponent<PageTurnDriver>().Book = this;
            } else {
                Root.GetComponent<PageTurnDriver>().Book = this;
            }
        }

        private Button FooterButton(string name, Rect rect, string text, TextAnchor align) {
            var placed = page.Find(name);
            if (placed != null) {
                return placed.GetComponent<Button>();   // 씬에 놓인 단추는 그대로
            }
            var button = MakeButton(name, rect, null, false);
            button.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);   // 그림 없이 누르는 자리만
            var label = MakeLabel(button.transform, "Label", Rect.zero, UiType.Body, align, Ink, text, true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var colors = button.colors;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            button.colors = colors;
            button.targetGraphic = label;   // 못 누르는 때의 흐린 색이 글자에 입혀진다
            button.transition = Selectable.Transition.ColorTint;
            return button;
        }

        // ---------- 조각 만들기 / 찾기 (위 왼쪽 원점 사각형을 가운데 기준 자리로)
        private Transform ParentOf(Transform parent) => parent != null ? parent : page;

        private static void Place(RectTransform r, Rect rect, Transform parent) {
            r.anchorMin = r.anchorMax = Center;
            r.pivot = Center;
            r.sizeDelta = rect.size;
            // 부모 칸 안(위 왼쪽 원점)이면 그 칸 기준, 쪽이면 쪽 기준
            var box = parent as RectTransform;
            r.anchoredPosition = new Vector2(rect.center.x - box.rect.width * 0.5f, box.rect.height * 0.5f - rect.center.y);
        }

        private Image MakeImage(string name, Rect rect, Sprite sprite, Color color, bool sliced = false, Transform parent = null) {
            var p = ParentOf(parent);
            var found = p.Find(name);
            var r = found != null ? (RectTransform)found : UiKit.Area(p, name, Center, Vector2.zero, Vector2.zero);
            Image img = r.GetComponent<Image>();
            if (found == null) {
                Place(r, rect, p);
                img = r.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.color = sprite != null ? Color.white : color == Color.white ? new Color(1f, 1f, 1f, 0f) : color;
                img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                img.pixelsPerUnitMultiplier = 1f;
                img.raycastTarget = false;
            }
            return img;
        }

        private Button MakeButton(string name, Rect rect, Sprite sprite, bool sliced) {
            var img = MakeImage(name, rect, sprite, Color.white, sliced);
            img.raycastTarget = true;
            var button = img.GetComponent<Button>();
            if (button == null) {
                button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.transition = Selectable.Transition.None;
            }
            return button;
        }

        private Text MakeLabel(Transform parent, string name, Rect rect, int size, TextAnchor align, Color color, string text, bool stretch) {
            var found = parent.Find(name);
            if (found != null) {
                return found.GetComponent<Text>();
            }
            var t = UiKit.Label(parent, name, Center, Vector2.zero, Vector2.zero, size, align, color, text);
            UiKit.SetOutline(t, false);   // 크림 종이 위 글자는 윤곽 없이
            var r = t.rectTransform;
            if (stretch || rect == Rect.zero) {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            } else {
                Place(r, rect, parent);
            }
            return t;
        }

        // ---------- 보이기
        /// <summary>
        /// 책을 보인다. kind 가 있고 책이 이미 열려 있으면 책장 넘김 그림이 쪽 위를 덮고, 내용은 쪽이 세워진 한가운데에서 바뀐다.
        /// 넘기는 중에 다시 부르면 (연타) 내용은 곧바로 마지막 목적지가 된다 — 입력은 막지 않는다.
        /// </summary>
        public void Show(BookPage content, RecordBookState state, bool[] hasNew, PageTurnKind kind = PageTurnKind.None) {
            bool wasShown = IsShown;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Fit();
            if (!wasShown || kind == PageTurnKind.None) {
                CancelTurn();
                ShowNow(content, state, hasNew);
                return;
            }
            bool isTab = kind == PageTurnKind.TabNext || kind == PageTurnKind.TabPrev;
            bool isReverse = kind == PageTurnKind.PagePrev || kind == PageTurnKind.TabPrev;
            switch (Turn.Begin(isReverse, isTab ? PageTurn.TabSeconds : PageTurn.PageSeconds)) {
                case TurnBegin.Started:
                    pendingContent = content;
                    pendingState = state;
                    pendingNew = hasNew;
                    ShowTabs(state.Tab, hasNew);   // 탭 색 · 쪽 단추는 곧바로, 칸 · 글은 넘어가는 한가운데에서
                    Prev.interactable = state.CanPrev;
                    Next.interactable = state.CanNext(content.Tiles.Length, RecordBookLayout.PerPage(content.Columns));
                    ShowTurnFrame();
                    break;
                default:   // Joined · Instant
                    pendingContent = null;
                    ShowNow(content, state, hasNew);
                    ShowTurnFrame();
                    break;
            }
        }

        private void ShowNow(BookPage content, RecordBookState state, bool[] hasNew) {
            ShowTabs(state.Tab, hasNew);
            Title.text = content.Title;
            Count.text = content.CountText;
            ShowChips(content, state);
            int perPage = RecordBookLayout.PerPage(content.Columns);
            ShowCells(content, state, perPage);
            ShowDetail(content, state);
            var (left, right) = RecordBookLayout.PageNumbers(state.Page);
            LeftNumber.text = left.ToString();
            RightNumber.text = right.ToString();
            Prev.interactable = state.CanPrev;
            Next.interactable = state.CanNext(content.Tiles.Length, perPage);
        }

        /// <summary>책장 넘김의 시간을 흘려 보낸다 (PageTurnDriver 가 매 프레임 부른다).</summary>
        public void Tick(float deltaSeconds) {
            if (!Turn.IsTurning) {
                return;
            }
            bool isSwap = Turn.Tick(deltaSeconds);
            if (isSwap && pendingContent != null) {
                ShowNow(pendingContent, pendingState, pendingNew);
                pendingContent = null;
            }
            ShowTurnFrame();
        }

        private void CancelTurn() {
            Turn.Cancel();
            pendingContent = null;
            ShowTurnFrame();
        }

        private void ShowTurnFrame() {
            bool isOn = Turn.IsTurning;
            if (isOn) {
                turnImage.sprite = SpriteStore.Find(layout.TurnKey + (Turn.SpriteIndex + 1));
            }
            turnImage.color = Color.white;   // 처음 만들 때는 그림이 없어 투명으로 만들어진다
            turnImage.gameObject.SetActive(isOn && turnImage.sprite != null);
            if (isOn) {
                turnImage.transform.SetAsLastSibling();
                foreach (var badge in Badges) {
                    badge.transform.SetAsLastSibling();
                }
            }
        }

        // 세로 화면이면 두 쪽이 쌓인 자리로 바꾸고 폭에 맞춰 키운다. 가로는 씬에 놓인 값을 그대로 쓴다 (돌아올 때만 다시 깐다)
        private void Fit() {
            var canvasSize = Root.parent is RectTransform canvas ? canvas.rect.size : Land.Window;
            var target = RecordBookLayout.For(canvasSize);
            if (target != layout) {
                ApplyLayout(target);
            }
            if (layout.IsPortrait) {
                float scale = layout.FitScale(canvasSize);
                page.localScale = new Vector3(scale, scale, 1f);
            } else if (page.localScale != Vector3.one) {
                page.localScale = Vector3.one;
            }
        }

        private void ApplyLayout(RecordBookLayout target) {
            layout = target;
            page.sizeDelta = target.Window;
            Place((RectTransform)frame.transform, new Rect(Vector2.zero, target.Window), page);
            frame.sprite = SpriteStore.Find(target.FrameKey);
            for (int i = 0; i < Tabs.Length; i++) {
                Place((RectTransform)Tabs[i].transform, target.TabSlot(i), page);
                Place((RectTransform)Badges[i].transform, target.BadgeRect(i), page);
            }
            for (int i = 0; i < Chips.Length; i++) {
                Place((RectTransform)Chips[i].transform, target.ChipRect(i), page);
            }
            var rects = new (Component c, Rect r)[] {
                (Title, target.Title), (Count, target.Count), (Prev, target.Prev), (Next, target.Next), (LeftNumber, target.LeftNumber),
                (RightNumber, target.RightNumber), (Close, target.Close), (Haru, target.Haru), (picture, target.Picture),
                (CornerPrev, target.CornerPrev), (CornerNext, target.CornerNext), (turnImage, target.PageArea),
                (DetailTitle, target.DetailTitle), (DetailLines, target.DetailLines), (divider, target.Divider), (DetailBody, target.Body), (noteBox, target.Note),
            };
            foreach (var (c, r) in rects) {
                Place((RectTransform)c.transform, r, page);
            }
            var icon = new Rect(target.Picture.x + 11f, target.Picture.y + 12f, 44f, 44f);
            Place((RectTransform)pictureIcon.transform, icon, page);
            Place((RectTransform)NoteTitle.transform, new Rect(8f, 5f, target.Note.width - 16f, 14f), noteBox.transform);
            Place((RectTransform)NoteText.transform, new Rect(8f, 20f, target.Note.width - 16f, target.Note.height - 22f), noteBox.transform);
            var closeText = Close.GetComponentInChildren<Text>();
            if (closeText != null) {
                closeText.alignment = target.IsPortrait ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;   // 세로는 가운데 — 쪽 번호와 붙어 보이지 않게
            }
        }

        public void Hide() {
            CancelTurn();
            Root.gameObject.SetActive(false);
        }

        /// <summary>하루와 함께 단추 — 하루가 합류했을 때만 보인다.</summary>
        public void ShowHaru(bool visible, string text) {
            Haru.gameObject.SetActive(visible);
            if (visible) {
                Haru.GetComponentInChildren<Text>().text = text;
            }
        }

        private void ShowTabs(RecordTab current, bool[] hasNew) {
            var plain = SpriteStore.Find(layout.TabKey);
            var chosen = SpriteStore.Find(layout.TabChosenKey);
            for (int i = 0; i < Tabs.Length; i++) {
                bool isChosen = i == (int)current;
                Tabs[i].image.sprite = isChosen ? chosen : plain;
                Tabs[i].image.color = Tabs[i].image.sprite == null ? (isChosen ? UiKit.SelectFill : Pal.Hex("#e8c88f")) : Color.white;
                Badges[i].gameObject.SetActive(hasNew != null && i < hasNew.Length && hasNew[i]);
            }
            foreach (var badge in Badges) {
                badge.transform.SetAsLastSibling();   // 배지는 탭 위에
            }
        }

        private void ShowChips(BookPage content, RecordBookState state) {
            var plain = SpriteStore.Find("ui_book_chip");
            var chosen = SpriteStore.Find("ui_book_chip_sel");
            for (int i = 0; i < Chips.Length; i++) {
                bool used = i < content.Chips.Length;
                Chips[i].gameObject.SetActive(used);
                if (!used) {
                    continue;
                }
                Chips[i].GetComponentInChildren<Text>().text = content.Chips[i];
                Chips[i].image.sprite = i == state.Chip ? chosen : plain;
            }
        }

        private void ShowCells(BookPage content, RecordBookState state, int perPage) {
            int first = state.Page * perPage;
            float stretch = layout.Stretch(content.Columns, Mathf.Clamp(content.Tiles.Length - first, 0, perPage));
            for (int slot = 0; slot < Cells.Length; slot++) {
                int index = first + slot;
                bool used = slot < perPage && index < content.Tiles.Length;
                Cells[slot].gameObject.SetActive(used);
                if (used) {
                    FillCell(Cells[slot], slot, content.Tiles[index], index == state.Selected, content.Columns, stretch);
                }
            }
        }

        private void FillCell(Button cell, int slot, BookTile tile, bool isSelected, int columns, float stretch) {
            var rect = layout.CellRect(slot, columns, stretch);
            Place((RectTransform)cell.transform, rect, page);
            var box = (RectTransform)cell.transform;
            string key = isSelected || tile.IsNow ? "ui_book_card_sel" : tile.IsLocked ? "ui_book_card_lock" : "ui_book_card";
            cell.image.sprite = SpriteStore.Find(key);
            bool isList = columns <= 1;
            var label = (RectTransform)cell.transform.Find("Label");
            var hint = (RectTransform)cell.transform.Find("Hint");
            var check = (RectTransform)cell.transform.Find("Check");
            var icon = (RectTransform)cell.transform.Find("Icon");
            var bar = (RectTransform)cell.transform.Find("Bar");
            var labelText = label.GetComponent<Text>();
            var hintText = hint.GetComponent<Text>();
            labelText.resizeTextForBestFit = true;   // 긴 이름은 칸 안에 들어오게 줄인다 (9보다 작게는 안 줄임)
            labelText.resizeTextMinSize = UiType.Caption;
            labelText.resizeTextMaxSize = isList ? UiType.Name : UiType.Caption;
            labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
            labelText.verticalOverflow = VerticalWrapMode.Truncate;
            hintText.horizontalOverflow = HorizontalWrapMode.Wrap;   // 격자 칸의 잠긴 글은 두 줄까지
            hintText.verticalOverflow = VerticalWrapMode.Overflow;
            labelText.text = tile.Label;
            labelText.color = Ink;
            hintText.text = isList ? tile.Hint : tile.IsLocked ? tile.ShortHint : "";
            hintText.color = Shade;
            check.gameObject.SetActive(tile.IsMarked);
            var sprite = IconOf(tile);
            icon.gameObject.SetActive(sprite != null || tile.AccentHex.Length > 0);
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.color = sprite != null ? Color.white : tile.AccentHex.Length > 0 ? (Color)Pal.Hex(tile.AccentHex) : Color.white;
            float w = rect.width, h = rect.height;
            float extra = h - (isList ? 32f : 46f);   // 늘어난 칸은 안의 글 · 그림을 가운데 쪽으로
            if (isList) {
                Set(icon, new Rect(6f, 5f + extra * 0.5f, 20f, 20f), box);
                float x = icon.gameObject.activeSelf ? 32f : 10f;   // 그림이 없으면 글을 왼쪽에 붙인다
                Set(label, new Rect(x, 1f + extra * 0.5f, w - x - 24f, 15f), box);
                Set(hint, new Rect(x, 15f + extra * 0.5f, w - x - 12f, 11f), box);
                labelText.alignment = TextAnchor.MiddleLeft;
                labelText.fontSize = UiType.Name;
                hintText.alignment = TextAnchor.MiddleLeft;
                Set(check, new Rect(w - 22f, 3f + extra * 0.5f, 18f, 16f), box);
                bool hasBar = tile.Ratio >= 0f;
                bar.gameObject.SetActive(hasBar);
                if (hasBar) {
                    Set(bar, new Rect(x, h - 5f, w - x - 12f, 3f), box);
                    var fill = (RectTransform)bar.Find("Fill");
                    fill.anchorMin = Vector2.zero;
                    fill.anchorMax = new Vector2(Mathf.Clamp01(tile.Ratio), 1f);
                    fill.offsetMin = fill.offsetMax = Vector2.zero;
                }
            } else {
                Set(icon, new Rect((w - 18f) * 0.5f, 3f + extra * 0.35f, 18f, 18f), box);
                Set(label, new Rect(0f, 24f + extra * 0.7f, w, 14f), box);
                Set(hint, new Rect(1f, 22f + extra * 0.7f, w - 2f, 22f), box);
                hintText.alignment = TextAnchor.UpperCenter;
                labelText.alignment = TextAnchor.MiddleCenter;
                labelText.fontSize = UiType.Caption;
                Set(check, new Rect(w - 14f, 1f, 13f, 13f), box);
                bar.gameObject.SetActive(false);
            }
        }

        // 칸 안 조각의 자리 (칸 왼쪽 위 원점) — 칸이 격자 · 목록으로 바뀔 때마다 정한다
        private static void Set(RectTransform r, Rect rect, RectTransform box) {
            r.anchorMin = r.anchorMax = Center;
            r.pivot = Center;
            r.sizeDelta = rect.size;
            r.anchoredPosition = new Vector2(rect.center.x - box.sizeDelta.x * 0.5f, box.sizeDelta.y * 0.5f - rect.center.y);
        }

        private static Sprite IconOf(BookTile tile) {
            if (tile.IsLocked) {
                return WorldArt.Lock();   // 못 얻은 칸은 그림 대신 자물쇠
            }
            if (tile.Item != null) {
                return WorldArt.Item(tile.Item.Value);
            }
            return tile.Talent != null ? FileArt.Talent(tile.Talent.Value) : null;
        }

        private void ShowDetail(BookPage content, RecordBookState state) {
            bool has = content.Tiles.Length > 0;
            var tile = has ? content.Tiles[Mathf.Clamp(state.Selected, 0, content.Tiles.Length - 1)] : null;
            var d = tile != null ? tile.Detail : new BookDetail();
            DetailTitle.resizeTextForBestFit = true;
            DetailTitle.resizeTextMinSize = UiType.Caption;
            DetailTitle.resizeTextMaxSize = UiType.Name;
            DetailTitle.verticalOverflow = VerticalWrapMode.Truncate;
            DetailTitle.text = d.Title;
            DetailLines.text = string.Join("\n", System.Array.FindAll(d.Lines, l => l.Length > 0));
            DetailBody.text = d.Body;
            NoteTitle.text = d.NoteTitle;
            NoteText.text = d.Note;
            noteBox.gameObject.SetActive(d.Note.Length > 0 || d.NoteTitle.Length > 0);
            var sprite = tile != null ? IconOf(tile) ?? TabArt(content.Tab) : null;
            picture.gameObject.SetActive(has);
            pictureIcon.gameObject.SetActive(has && (sprite != null || tile.AccentHex.Length > 0));
            pictureIcon.sprite = sprite;
            pictureIcon.color = sprite != null ? Color.white : tile != null && tile.AccentHex.Length > 0 ? (Color)Pal.Hex(tile.AccentHex) : Color.white;
        }

        // 그림이 따로 없는 탭(이야기 · 목표 · 재능 없음)은 메뉴 카드 그림을 큰 그림 자리에
        private static Sprite TabArt(RecordTab tab) {
            switch (tab) {
                case RecordTab.Story: return SpriteStore.Find("ui_card_book");
                case RecordTab.Goal: return SpriteStore.Find("ui_card_branch");
                case RecordTab.Talent: return SpriteStore.Find("ui_card_talent");
                default: return null;
            }
        }
    }
}
