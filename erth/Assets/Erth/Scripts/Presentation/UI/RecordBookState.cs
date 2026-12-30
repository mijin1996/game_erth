using System;

namespace Erth.UI {
    /// <summary>책이 지금 어디를 펼쳤나 — 탭 · 분류 · 쪽 · 고른 칸. 화면은 모르고 숫자만 다룬다.</summary>
    public sealed class RecordBookState {
        public RecordTab Tab { get; private set; } = RecordLayout.FirstTab;
        public int Chip { get; private set; }
        public int Page { get; private set; }
        public int Selected { get; set; }

        public void SelectTab(RecordTab tab) {
            Tab = tab;
            Chip = 0;
            Page = 0;
            Selected = 0;
        }

        public void SelectChip(int chip) {
            Chip = chip;
            Page = 0;
            Selected = 0;
        }

        public bool CanPrev => Page > 0;

        public bool CanNext(int total, int perPage) {
            return Page < RecordBookLayout.PageCount(total, perPage) - 1;
        }

        public void NextPage(int total, int perPage) {
            if (CanNext(total, perPage)) {
                Page++;
                Selected = Page * perPage;
            }
        }

        public void PrevPage(int perPage) {
            if (CanPrev) {
                Page--;
                Selected = Page * perPage;
            }
        }

        /// <summary>고른 칸을 delta 칸 옮긴다 (끝에서 멈춤). 고른 칸이 있는 쪽으로 쪽도 옮긴다.</summary>
        public void MoveSelection(int delta, int total, int perPage) {
            if (total <= 0) {
                return;
            }
            Selected = Math.Max(0, Math.Min(total - 1, Selected + delta));
            Page = Selected / perPage;
        }
    }
}
