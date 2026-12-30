using System;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 기록 책의 자리 — 기준 화면 640×360, 왼쪽 위가 원점이고 아래로 +y (그림 `ui_book_frame` 과 같은 도트 좌표).
    /// 왼쪽 쪽에 제목 · 분류 · 격자(또는 목록), 오른쪽 쪽에 고른 칸의 자세한 내용.
    /// </summary>
    public static class RecordBookLayout {
        public const float Width = 640f, Height = 360f;

        // 책갈피 탭 — 왼쪽 쪽 가장자리에 튀어나온다 (고른 탭이 더 나옴)
        private const float TabTop = 48f, TabPitch = 50f, TabHeight = 42f, TabRight = 82f, TabWidth = 42f, TabWidthChosen = 48f;
        private const float BadgeSize = 14f;

        public static Rect TabRect(int index, bool isChosen) {
            float width = isChosen ? TabWidthChosen : TabWidth;
            return new Rect(TabRight - width, TabTop + index * TabPitch, width, TabHeight);
        }

        /// <summary>탭 칸(자리) — 고른 탭이 들어갈 큰 크기로 고정. 안 고른 탭은 그림의 왼쪽이 비어 있을 뿐 자리는 같다.</summary>
        public static Rect TabSlot(int index) {
            return TabRect(index, true);
        }

        /// <summary>N 배지 — 탭 칸의 왼쪽 위 모서리에 걸친다.</summary>
        public static Rect BadgeRect(int index) {
            var tab = TabSlot(index);
            return new Rect(tab.x - 10f, tab.y - 6f, BadgeSize, BadgeSize);
        }

        // 왼쪽 쪽
        public const float LeftPageMinX = 92f, LeftPageMaxX = 308f;
        public static readonly Rect TitleRect = new Rect(92f, 36f, 140f, 16f);
        public static readonly Rect CountRect = new Rect(228f, 36f, 80f, 16f);
        public const int MaxChips = 4;
        private const float ChipTop = 56f, ChipWidth = 51f, ChipHeight = 16f, ChipPitch = 55f;

        public static Rect ChipRect(int index) {
            return new Rect(LeftPageMinX + index * ChipPitch, ChipTop, ChipWidth, ChipHeight);
        }

        public const int Columns = 5, GridRows = 4, GridPerPage = Columns * GridRows;
        private const float CellTop = 80f, CellWidth = 40f, CellHeight = 46f, CellPitchX = 44f, CellPitchY = 52f;

        public static Rect GridCell(int slot) {
            return new Rect(LeftPageMinX + slot % Columns * CellPitchX, CellTop + slot / Columns * CellPitchY, CellWidth, CellHeight);
        }

        public const int ListPerPage = 6;
        private const float ListTop = 76f, ListHeight = 30f, ListPitch = 34f;

        public static Rect ListCell(int slot) {
            return new Rect(LeftPageMinX, ListTop + slot * ListPitch, LeftPageMaxX - LeftPageMinX, ListHeight);
        }

        /// <summary>한 줄에 columns 칸이면 격자, 1칸이면 목록 — 한 쪽에 올라가는 칸 수.</summary>
        public static int PerPage(int columns) {
            return columns <= 1 ? ListPerPage : GridPerPage;
        }

        public static Rect CellRect(int slot, int columns) {
            return columns <= 1 ? ListCell(slot) : GridCell(slot);
        }

        // 아래 줄: ◀ 이전 쪽 · 쪽 번호 · 다음 쪽 ▶
        public const float FooterY = 292f;
        public static readonly Rect PrevRect = new Rect(92f, FooterY, 74f, 18f);
        public static readonly Rect LeftNumberRect = new Rect(190f, FooterY, 24f, 18f);
        public static readonly Rect NextRect = new Rect(418f, FooterY, 74f, 18f);
        public static readonly Rect RightNumberRect = new Rect(496f, FooterY, 24f, 18f);
        public static readonly Rect CloseRect = new Rect(532f, 36f, 26f, 16f);
        public static readonly Rect HaruRect = new Rect(346f, 266f, 126f, 16f);

        // 오른쪽 쪽
        public static readonly Rect PictureRect = new Rect(346f, 44f, 66f, 68f);
        public static readonly Rect DetailTitleRect = new Rect(424f, 46f, 138f, 16f);
        public static readonly Rect DetailLinesRect = new Rect(424f, 66f, 138f, 48f);
        public const float DividerY = 124f;
        public static readonly Rect DividerRect = new Rect(346f, DividerY, 206f, 1f);
        public static readonly Rect BodyRect = new Rect(346f, 132f, 206f, 88f);
        public static readonly Rect NoteRect = new Rect(346f, 228f, 206f, 54f);

        public static int PageCount(int total, int perPage) {
            return Math.Max(1, (total + perPage - 1) / perPage);
        }

        /// <summary>펼침 번호(0부터) → 왼쪽 · 오른쪽 쪽 번호.</summary>
        public static (int left, int right) PageNumbers(int spread) {
            return (spread * 2 + 1, spread * 2 + 2);
        }

        /// <summary>위 왼쪽 원점 사각형을 UI(가운데 원점, 위로 +y) 위치로: (가운데 x, 가운데 y).</summary>
        public static Vector2 ToCenter(Rect r) {
            return new Vector2(r.center.x - Width * 0.5f, Height * 0.5f - r.center.y);
        }
    }
}
