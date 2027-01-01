using System;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 기록 책의 자리 — 창 안 왼쪽 위가 원점이고 아래로 +y (그림 `ui_book_frame` · `ui_book_frame_tall` 과 같은 도트 좌표).
    /// 가로 화면은 두 쪽이 나란히(640×360), 세로 화면(폭이 높이보다 작을 때)은 두 쪽이 위아래로 쌓이고 탭이 위에 붙는다(344×590).
    /// 위 쪽(가로는 왼쪽 쪽)에 제목 · 분류 · 격자(또는 목록), 아래 쪽(가로는 오른쪽 쪽)에 고른 칸의 자세한 내용.
    /// </summary>
    public sealed class RecordBookLayout {
        public const int Columns = 5, GridRows = 4, GridPerPage = Columns * GridRows, ListPerPage = 6, MaxChips = 4;
        private const float BadgeSize = 14f;
        private const float PortraitFill = 0.97f;   // 세로 화면은 폭을 거의 꽉 채워 키운다

        public bool IsPortrait { get; private set; }
        public Vector2 Window { get; private set; }
        public string FrameKey { get; private set; }
        public string TabKey { get; private set; }
        public string TabChosenKey { get; private set; }
        public Rect Title, Count, Close, Prev, Next, LeftNumber, RightNumber, Haru;
        public Rect Picture, DetailTitle, DetailLines, Divider, Body, Note;
        public float ContentMinX, ContentMaxX, GridBottom;
        private Vector2 tabOrigin, tabSize, tabPlainInset, chipOrigin, gridOrigin, gridSize, gridPitch, listOrigin;
        private Vector2 badgeOffset;
        private float tabPitch, chipPitch, listHeight, listPitch;
        private bool isTabsOnTop;

        public static readonly RecordBookLayout Landscape = new RecordBookLayout {
            IsPortrait = false, Window = new Vector2(640f, 360f), FrameKey = "ui_book_frame", TabKey = "ui_book_tab", TabChosenKey = "ui_book_tab_sel",
            tabOrigin = new Vector2(34f, 48f), tabSize = new Vector2(48f, 42f), tabPitch = 50f, tabPlainInset = new Vector2(6f, 0f), badgeOffset = new Vector2(-10f, -6f),
            Title = new Rect(92f, 36f, 132f, 16f), Count = new Rect(228f, 36f, 80f, 16f),
            chipOrigin = new Vector2(92f, 56f), chipPitch = 55f,
            gridOrigin = new Vector2(92f, 80f), gridSize = new Vector2(40f, 46f), gridPitch = new Vector2(44f, 52f),
            listOrigin = new Vector2(92f, 76f), listHeight = 32f, listPitch = 34f,
            ContentMinX = 92f, ContentMaxX = 308f, GridBottom = 292f,
            Prev = new Rect(92f, 292f, 74f, 18f), LeftNumber = new Rect(170f, 292f, 24f, 18f), Close = new Rect(232f, 292f, 60f, 18f),
            Next = new Rect(418f, 292f, 74f, 18f), RightNumber = new Rect(496f, 292f, 24f, 18f),
            Haru = new Rect(346f, 276f, 126f, 14f),
            Picture = new Rect(346f, 44f, 66f, 68f), DetailTitle = new Rect(424f, 44f, 138f, 18f), DetailLines = new Rect(424f, 66f, 138f, 48f),
            Divider = new Rect(346f, 124f, 206f, 1f), Body = new Rect(346f, 132f, 206f, 88f), Note = new Rect(346f, 228f, 206f, 46f),
        };

        public static readonly RecordBookLayout Portrait = new RecordBookLayout {
            IsPortrait = true, isTabsOnTop = true, Window = new Vector2(344f, 590f), FrameKey = "ui_book_frame_tall", TabKey = "ui_book_tab_top", TabChosenKey = "ui_book_tab_top_sel",
            tabOrigin = new Vector2(18f, 0f), tabSize = new Vector2(60f, 32f), tabPitch = 62f, tabPlainInset = new Vector2(0f, 6f), badgeOffset = new Vector2(46f, -2f),
            Title = new Rect(26f, 50f, 130f, 16f), Count = new Rect(170f, 50f, 100f, 16f),
            chipOrigin = new Vector2(26f, 70f), chipPitch = 55f,
            gridOrigin = new Vector2(26f, 92f), gridSize = new Vector2(46f, 46f), gridPitch = new Vector2(55f, 50f),
            listOrigin = new Vector2(26f, 92f), listHeight = 32f, listPitch = 34f,
            ContentMinX = 26f, ContentMaxX = 314f, GridBottom = 296f,
            Prev = new Rect(26f, 538f, 62f, 16f), LeftNumber = new Rect(90f, 538f, 18f, 16f), Close = new Rect(112f, 538f, 84f, 16f),
            RightNumber = new Rect(198f, 538f, 18f, 16f), Next = new Rect(220f, 538f, 62f, 16f),
            Haru = new Rect(26f, 520f, 126f, 14f),
            Picture = new Rect(26f, 310f, 66f, 68f), DetailTitle = new Rect(104f, 310f, 210f, 18f), DetailLines = new Rect(104f, 332f, 210f, 48f),
            Divider = new Rect(26f, 388f, 288f, 1f), Body = new Rect(26f, 394f, 288f, 76f), Note = new Rect(26f, 474f, 288f, 44f),
        };

        /// <summary>캔버스(화면) 크기에 맞는 자리 — 세로가 더 길면 쌓인 자리.</summary>
        public static RecordBookLayout For(Vector2 canvas) {
            return canvas.x < canvas.y ? Portrait : Landscape;
        }

        /// <summary>책을 캔버스에 넣는 배율. 가로는 1, 세로는 캔버스 폭 · 높이에 맞춰 키운다 — 어느 쪽도 잘리지 않는다.</summary>
        public float FitScale(Vector2 canvas) {
            float fit = Mathf.Min(canvas.x / Window.x, canvas.y / Window.y);
            return IsPortrait ? fit * PortraitFill : Mathf.Min(1f, fit);
        }

        /// <summary>탭 칸(자리) — 고른 탭이 들어갈 큰 크기로 고정. 안 고른 탭은 그림의 한쪽이 비어 있을 뿐 자리는 같다.</summary>
        public Rect TabSlot(int index) {
            return isTabsOnTop ? new Rect(tabOrigin.x + index * tabPitch, tabOrigin.y, tabSize.x, tabSize.y)
                : new Rect(tabOrigin.x, tabOrigin.y + index * tabPitch, tabSize.x, tabSize.y);
        }

        /// <summary>눈에 보이는 탭 — 고른 탭이 더 튀어나온다.</summary>
        public Rect TabRect(int index, bool isChosen) {
            var slot = TabSlot(index);
            return isChosen ? slot : new Rect(slot.x + tabPlainInset.x, slot.y + tabPlainInset.y, slot.width - tabPlainInset.x, slot.height - tabPlainInset.y);
        }

        /// <summary>N 배지 — 탭 칸의 모서리에 걸친다.</summary>
        public Rect BadgeRect(int index) {
            var slot = TabSlot(index);
            return new Rect(slot.x + badgeOffset.x, slot.y + badgeOffset.y, BadgeSize, BadgeSize);
        }

        public Rect ChipRect(int index) {
            return new Rect(chipOrigin.x + index * chipPitch, chipOrigin.y, 51f, 16f);
        }

        public Rect GridCell(int slot) {
            return new Rect(gridOrigin.x + slot % Columns * gridPitch.x, gridOrigin.y + slot / Columns * gridPitch.y, gridSize.x, gridSize.y);
        }

        public Rect ListCell(int slot) {
            return new Rect(listOrigin.x, listOrigin.y + slot * listPitch, ContentMaxX - ContentMinX, listHeight);
        }

        public Rect CellRect(int slot, int columns) {
            return columns <= 1 ? ListCell(slot) : GridCell(slot);
        }

        /// <summary>한 줄에 columns 칸이면 격자, 1칸이면 목록 — 한 쪽에 올라가는 칸 수.</summary>
        public static int PerPage(int columns) {
            return columns <= 1 ? ListPerPage : GridPerPage;
        }

        public static int PageCount(int total, int perPage) {
            return Math.Max(1, (total + perPage - 1) / perPage);
        }

        /// <summary>펼침 번호(0부터) → 위(왼쪽) · 아래(오른쪽) 쪽 번호.</summary>
        public static (int left, int right) PageNumbers(int spread) {
            return (spread * 2 + 1, spread * 2 + 2);
        }
    }
}
