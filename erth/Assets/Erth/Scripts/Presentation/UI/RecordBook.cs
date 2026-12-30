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
        public Text Title, Count, LeftNumber, RightNumber, DetailTitle, DetailLines, DetailBody, NoteTitle, NoteText;
        private Image picture, pictureIcon, noteBox;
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
            var pageBox = UiKit.Area(root, PageName, Center, Vector2.zero, new Vector2(RecordBookLayout.Width, RecordBookLayout.Height));
            pageBox.pivot = Center;
            return root;
        }

        // 이름으로 조각을 찾고, 없으면 만든다 — 씬에 놓인 책과 새로 만든 책이 같은 길
        private void Bind() {
            var frame = MakeImage("Frame", new Rect(0f, 0f, RecordBookLayout.Width, RecordBookLayout.Height), SpriteStore.Find("ui_book_frame"), Paper);
            frame.transform.SetAsFirstSibling();
            Tabs = new Button[RecordLayout.TabCount];
            Badges = new Image[RecordLayout.TabCount];
            for (int i = 0; i < Tabs.Length; i++) {
                string id = ((RecordTab)i).ToString();
                Tabs[i] = MakeButton("Tab " + id, RecordBookLayout.TabSlot(i), SpriteStore.Find("ui_book_tab"), false);
                MakeLabel(Tabs[i].transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, RecordLayout.TabNames[i], true);
                Badges[i] = MakeImage("Badge " + id, RecordBookLayout.BadgeRect(i), SpriteStore.Find("ui_book_badge"), Color.white);
                var n = MakeLabel(Badges[i].transform, "N", Rect.zero, UiType.Caption, TextAnchor.MiddleCenter, Color.white, "N", true);
                n.fontStyle = FontStyle.Bold;
                Badges[i].transform.SetAsLastSibling();
            }
            Title = MakeLabel(page, "Title", RecordBookLayout.TitleRect, UiType.Title, TextAnchor.MiddleLeft, Ink, "", false);
            Count = MakeLabel(page, "Count", RecordBookLayout.CountRect, UiType.Body, TextAnchor.MiddleRight, Shade, "", false);
            Chips = new Button[RecordBookLayout.MaxChips];
            for (int i = 0; i < Chips.Length; i++) {
                Chips[i] = MakeButton("Chip " + i, RecordBookLayout.ChipRect(i), SpriteStore.Find("ui_book_chip"), true);
                MakeLabel(Chips[i].transform, "Label", Rect.zero, UiType.Body, TextAnchor.MiddleCenter, Ink, "", true);
            }
            Cells = new Button[RecordBookLayout.GridPerPage];
            for (int i = 0; i < Cells.Length; i++) {
                Cells[i] = BindCell(i);
            }
            Prev = FooterButton("Prev", RecordBookLayout.PrevRect, "◀ 이전 쪽", TextAnchor.MiddleLeft);
            Next = FooterButton("Next", RecordBookLayout.NextRect, "다음 쪽 ▶", TextAnchor.MiddleRight);
            LeftNumber = MakeLabel(page, "Left Number", RecordBookLayout.LeftNumberRect, UiType.Body, TextAnchor.MiddleCenter, Shade, "1", false);
            RightNumber = MakeLabel(page, "Right Number", RecordBookLayout.RightNumberRect, UiType.Body, TextAnchor.MiddleCenter, Shade, "2", false);
            Close = FooterButton("Close", RecordBookLayout.CloseRect, "닫기", TextAnchor.MiddleRight);
            Haru = FooterButton("Haru", RecordBookLayout.HaruRect, "", TextAnchor.MiddleLeft);
            Haru.gameObject.SetActive(false);

            picture = MakeImage("Picture", RecordBookLayout.PictureRect, SpriteStore.Find("ui_book_card"), Color.white, true);
            var iconRect = new Rect(RecordBookLayout.PictureRect.x + 11f, RecordBookLayout.PictureRect.y + 12f, 44f, 44f);
            pictureIcon = MakeImage("Picture Icon", iconRect, null, Color.white);
            pictureIcon.preserveAspect = true;
            DetailTitle = MakeLabel(page, "Detail Title", RecordBookLayout.DetailTitleRect, UiType.Name, TextAnchor.MiddleLeft, Ink, "", false);
            DetailLines = MakeLabel(page, "Detail Lines", RecordBookLayout.DetailLinesRect, UiType.Body, TextAnchor.UpperLeft, Shade, "", false);
            var divider = MakeImage("Divider", RecordBookLayout.DividerRect, null, Pal.Hex("#c9ae7a"));
            divider.raycastTarget = false;
            DetailBody = MakeLabel(page, "Detail Body", RecordBookLayout.BodyRect, UiType.Body, TextAnchor.UpperLeft, Ink, "", false);
            noteBox = MakeImage("Note Box", RecordBookLayout.NoteRect, SpriteStore.Find("ui_book_box"), Color.white, true);
            NoteTitle = MakeLabel(noteBox.transform, "Note Title", new Rect(8f, 5f, RecordBookLayout.NoteRect.width - 16f, 14f), UiType.Body, TextAnchor.MiddleLeft, Shade, "", false);
            NoteText = MakeLabel(noteBox.transform, "Note Text", new Rect(8f, 20f, RecordBookLayout.NoteRect.width - 16f, 30f), UiType.Body, TextAnchor.UpperLeft, Ink, "", false);
            foreach (var chip in Chips) {
                chip.navigation = new Navigation { mode = Navigation.Mode.None };   // 방향 키는 탭 · 칸 옮기기에 쓴다
            }
            foreach (var b in new[] { Prev, Next, Close, Haru }) {
                b.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            foreach (var t in Tabs) {
                t.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        private Button BindCell(int index) {
            var rect = RecordBookLayout.GridCell(index);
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
        public void Show(BookPage content, RecordBookState state, bool[] hasNew) {
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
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

        public void Hide() {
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
            var plain = SpriteStore.Find("ui_book_tab");
            var chosen = SpriteStore.Find("ui_book_tab_sel");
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
            for (int slot = 0; slot < Cells.Length; slot++) {
                int index = first + slot;
                bool used = slot < perPage && index < content.Tiles.Length;
                Cells[slot].gameObject.SetActive(used);
                if (used) {
                    FillCell(Cells[slot], slot, content.Tiles[index], index == state.Selected, content.Columns);
                }
            }
        }

        private void FillCell(Button cell, int slot, BookTile tile, bool isSelected, int columns) {
            var rect = RecordBookLayout.CellRect(slot, columns);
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
            labelText.text = tile.Label;
            labelText.color = tile.IsLocked && tile.Label == RecordPages.Mark ? Shade : Ink;
            hintText.text = isList ? tile.Hint : tile.IsLocked ? tile.ShortHint : "";
            hintText.color = Shade;
            check.gameObject.SetActive(tile.IsMarked);
            var sprite = IconOf(tile);
            icon.gameObject.SetActive(!tile.IsLocked && (sprite != null || tile.AccentHex.Length > 0));
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.color = sprite != null ? (tile.IsLocked ? new Color(0.17f, 0.1f, 0.05f, 1f) : Color.white) : tile.AccentHex.Length > 0 ? (Color)Pal.Hex(tile.AccentHex) : Color.white;
            float w = rect.width, h = rect.height;
            if (isList) {
                Set(icon, new Rect(6f, 5f, 20f, 20f), box);
                Set(label, new Rect(32f, 2f, w - 56f, 16f), box);
                Set(hint, new Rect(32f, 16f, w - 44f, 12f), box);
                labelText.alignment = TextAnchor.MiddleLeft;
                labelText.fontSize = UiType.Name;
                hintText.alignment = TextAnchor.MiddleLeft;
                Set(check, new Rect(w - 22f, 3f, 18f, 16f), box);
                bool hasBar = tile.Ratio >= 0f;
                bar.gameObject.SetActive(hasBar);
                if (hasBar) {
                    Set(bar, new Rect(32f, h - 6f, w - 44f, 3f), box);
                    var fill = (RectTransform)bar.Find("Fill");
                    fill.anchorMin = Vector2.zero;
                    fill.anchorMax = new Vector2(Mathf.Clamp01(tile.Ratio), 1f);
                    fill.offsetMin = fill.offsetMax = Vector2.zero;
                }
            } else {
                bool question = tile.IsLocked;
                Set(icon, new Rect(10f, 4f, 20f, 20f), box);
                Set(label, question ? new Rect(0f, 4f, w, 18f) : new Rect(0f, 26f, w, 14f), box);
                Set(hint, new Rect(0f, 25f, w, 14f), box);
                labelText.alignment = TextAnchor.MiddleCenter;
                labelText.fontSize = question ? UiType.Name : UiType.Caption;
                hintText.alignment = TextAnchor.MiddleCenter;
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
            if (tile.Item != null) {
                return WorldArt.Item(tile.Item.Value);
            }
            return tile.Talent != null ? FileArt.Talent(tile.Talent.Value) : null;
        }

        private void ShowDetail(BookPage content, RecordBookState state) {
            bool has = content.Tiles.Length > 0;
            var tile = has ? content.Tiles[Mathf.Clamp(state.Selected, 0, content.Tiles.Length - 1)] : null;
            var d = tile != null ? tile.Detail : new BookDetail();
            DetailTitle.text = d.Title;
            DetailLines.text = string.Join("\n", System.Array.FindAll(d.Lines, l => l.Length > 0));
            DetailBody.text = d.Body;
            NoteTitle.text = d.NoteTitle;
            NoteText.text = d.Note;
            noteBox.gameObject.SetActive(d.Note.Length > 0 || d.NoteTitle.Length > 0);
            var sprite = tile != null ? IconOf(tile) ?? TabArt(content.Tab) : null;
            picture.gameObject.SetActive(has);
            pictureIcon.gameObject.SetActive(has && (sprite != null || tile.AccentHex.Length > 0 && !tile.IsLocked));
            pictureIcon.sprite = sprite;
            pictureIcon.color = sprite != null ? (tile != null && tile.IsLocked ? new Color(0.17f, 0.1f, 0.05f, 1f) : Color.white)
                : tile != null && tile.AccentHex.Length > 0 ? (Color)Pal.Hex(tile.AccentHex) : Color.white;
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
