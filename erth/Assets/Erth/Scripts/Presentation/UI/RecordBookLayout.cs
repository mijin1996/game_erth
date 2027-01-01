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
        /// <summary>아래 줄 단추끼리 · 닫기와 쪽 번호 사이 최소 간격 (붙어 보이거나 눌림이 겹치지 않게).</summary>
        public const float MinButtonGap = 8f;
        private const float ListMaxStretch = 1.8f, GridMaxStretch = 1.6f;   // 칸이 적은 쪽의 늘림 한도
        private const float PortraitFill = 0.97f;   // 세로 화면은 폭을 거의 꽉 채워 키운다

        public bool IsPortrait { get; private set; }
        public Vector2 Window { get; private set; }
        public string FrameKey { get; private set; }
        public string TabKey { get; private set; }
        public string TabChosenKey { get; private set; }
        public Rect Title, Count, Close, Prev, Next, LeftNumber, RightNumber, Haru, CornerPrev, CornerNext;
        /// <summary>쪽 넘김 그림 6장의 이름 앞부분 (뒤에 1~6). 쪽 자리(PageArea) 크기의 투명 그림이다.</summary>
        public string TurnKey { get; private set; }
        public Rect Picture, DetailTitle, DetailLines, Divider, Body, Note;
        public float ContentMinX, ContentMaxX, GridBottom;
        /// <summary>종이가 보이는 자리 — 바깥은 붉은 표지와 종이 단면이라 글 · 단추는 이 안에 둔다 (탭 · 배지는 표지 위로 걸쳐도 된다).</summary>
        public Rect PageArea { get; private set; }
        public const int TurnFrames = 6;
        private Vector2 tabOrigin, tabSize, tabPlainInset, chipOrigin, gridOrigin, gridSize, gridPitch, listOrigin;
        private Vector2 badgeOffset;
        private float tabPitch, chipPitch, listHeight, listPitch;
        private bool isTabsOnTop;

        public static readonly RecordBookLayout Landscape = new RecordBookLayout {
            IsPortrait = false, Window = new Vector2(640f, 360f), FrameKey = "ui_book_frame", TabKey = "ui_book_tab", TabChosenKey = "ui_book_tab_sel",
            tabOrigin = new Vector2(6f, 48f), tabSize = new Vector2(48f, 42f), tabPitch = 50f, tabPlainInset = new Vector2(6f, 0f), badgeOffset = new Vector2(-6f, -6f),
            Title = new Rect(92f, 36f, 132f, 16f), Count = new Rect(228f, 36f, 80f, 16f),
            chipOrigin = new Vector2(92f, 56f), chipPitch = 55f,
            gridOrigin = new Vector2(92f, 80f), gridSize = new Vector2(40f, 44f), gridPitch = new Vector2(44f, 49f),
            listOrigin = new Vector2(92f, 76f), listHeight = 31f, listPitch = 32f,
            ContentMinX = 92f, ContentMaxX = 308f, GridBottom = 274f, PageArea = new Rect(56f, 21f, 548f, 279f),
            Prev = new Rect(92f, 278f, 74f, 18f), LeftNumber = new Rect(170f, 278f, 24f, 18f), Close = new Rect(232f, 278f, 60f, 18f),
            Next = new Rect(418f, 278f, 74f, 18f), RightNumber = new Rect(496f, 278f, 24f, 18f),
            CornerPrev = new Rect(58f, 272f, 26f, 26f), CornerNext = new Rect(576f, 272f, 26f, 26f), TurnKey = "ui_book_turn_",
            Haru = new Rect(346f, 265f, 126f, 12f),
            Picture = new Rect(346f, 44f, 66f, 68f), DetailTitle = new Rect(424f, 44f, 138f, 18f), DetailLines = new Rect(424f, 66f, 138f, 48f),
            Divider = new Rect(346f, 124f, 206f, 1f), Body = new Rect(346f, 130f, 206f, 82f), Note = new Rect(346f, 216f, 206f, 46f),
        };

        public static readonly RecordBookLayout Portrait = new RecordBookLayout {
            IsPortrait = true, isTabsOnTop = true, Window = new Vector2(344f, 590f), FrameKey = "ui_book_frame_tall", TabKey = "ui_book_tab_top", TabChosenKey = "ui_book_tab_top_sel",
            tabOrigin = new Vector2(18f, 0f), tabSize = new Vector2(60f, 32f), tabPitch = 62f, tabPlainInset = new Vector2(0f, 6f), badgeOffset = new Vector2(46f, -2f),
            Title = new Rect(26f, 50f, 130f, 16f), Count = new Rect(170f, 50f, 100f, 16f),
            chipOrigin = new Vector2(26f, 70f), chipPitch = 55f,
            gridOrigin = new Vector2(26f, 92f), gridSize = new Vector2(46f, 46f), gridPitch = new Vector2(55f, 50f),
            listOrigin = new Vector2(26f, 92f), listHeight = 32f, listPitch = 34f,
            ContentMinX = 26f, ContentMaxX = 314f, GridBottom = 296f, PageArea = new Rect(18f, 46f, 308f, 506f),
            Prev = new Rect(46f, 530f, 58f, 18f), LeftNumber = new Rect(106f, 530f, 16f, 18f), Close = new Rect(136f, 530f, 60f, 18f),
            RightNumber = new Rect(210f, 530f, 16f, 18f), Next = new Rect(228f, 530f, 62f, 18f),
            CornerPrev = new Rect(20f, 524f, 26f, 26f), CornerNext = new Rect(298f, 524f, 26f, 26f), TurnKey = "ui_book_turn_tall_",
            Haru = new Rect(26f, 511f, 126f, 11f),
            Picture = new Rect(26f, 310f, 66f, 68f), DetailTitle = new Rect(104f, 310f, 210f, 18f), DetailLines = new Rect(104f, 332f, 210f, 48f),
            Divider = new Rect(26f, 388f, 288f, 1f), Body = new Rect(26f, 394f, 288f, 76f), Note = new Rect(26f, 472f, 288f, 38f),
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

        public Rect GridCell(int slot, float stretch = 1f) {
            return new Rect(gridOrigin.x + slot % Columns * gridPitch.x, gridOrigin.y + slot / Columns * gridPitch.y * stretch, gridSize.x, gridSize.y * stretch);
        }

        public Rect ListCell(int slot, float stretch = 1f) {
            return new Rect(listOrigin.x, listOrigin.y + slot * listPitch * stretch, ContentMaxX - ContentMinX, listHeight * stretch);
        }

        /// <summary>
        /// 세로 화면에서 한 쪽에 칸이 적으면 칸을 세로로 늘려 위 쪽의 빈 곳을 줄인다 (자세히는 아래 쪽이라 접힘선을 넘어 올라갈 수 없다).
        /// 가로는 1. count 는 이 쪽에 올라간 칸 수.
        /// </summary>
        public float Stretch(int columns, int count) {
            if (!IsPortrait) {
                return 1f;
            }
            bool isList = columns <= 1;
            int rows = isList ? ListPerPage : GridRows;
            int used = Math.Max(1, Math.Min(rows, (Math.Max(0, count) + Math.Max(1, columns) - 1) / Math.Max(1, columns)));
            return Mathf.Min(isList ? ListMaxStretch : GridMaxStretch, (float)rows / used);
        }

        public Rect CellRect(int slot, int columns, float stretch = 1f) {
            return columns <= 1 ? ListCell(slot, stretch) : GridCell(slot, stretch);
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
