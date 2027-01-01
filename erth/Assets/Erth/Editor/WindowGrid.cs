using System.Collections.Generic;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>편집 화면에서 창을 서로 · 기본 캔버스와 떨어뜨려 펼칠 자리 계산 — 묶음마다 띠로 쌓고 띠 안은 가로 4칸씩 (Unity 씬 없이 검증).</summary>
    public static class WindowGrid {
        public const float CellWidth = 640f, CellHeight = 360f;   // 기본 캔버스(게임 화면) 크기 = 전체화면 창 한 장
        public const int ColumnsPerBlock = 4;
        public const float GapRatio = 0.2f;   // 창 사이 간격 = 그 열 폭(줄 높이)의 20%
        public const float GroupGapRatio = 0.6f;   // 묶음 사이는 더 크게
        public const float MinGapRatio = 0.15f;   // 이보다 붙어 있으면 다시 펼칠 대상
        public const float BaseMargin = CellWidth * 0.75f;   // 새 창은 기본 캔버스 변에서 창 폭의 0.75배 바깥부터
        private const float KeepFromBase = CellWidth * 0.5f;   // 기본 캔버스에서 이만큼도 안 떨어졌으면 다시 펼친다
        private const float HomeTolerance = 1f;

        public readonly struct Item {
            public readonly Vector2 Size;
            public readonly int Group;

            public Item(Vector2 size, int group) {
                Size = size;
                Group = group;
            }
        }

        /// <summary>한가운데 기본 캔버스(게임 화면 자리)의 사각형.</summary>
        public static Rect BaseCanvas => new Rect(-CellWidth * 0.5f, -CellHeight * 0.5f, CellWidth, CellHeight);

        /// <summary>제자리(0,0) = 게임 화면 위에 겹쳐 있어 아직 펼치지 않은 창.</summary>
        public static bool IsHome(Vector2 position) {
            return position.sqrMagnitude < HomeTolerance * HomeTolerance;
        }

        /// <summary>두 사각형 사이 가장 짧은 거리 (겹치면 0).</summary>
        public static float Gap(Rect a, Rect b) {
            float dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
            float dy = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>두 창이 최소한 떨어져 있어야 하는 거리 — 더 작은 창 변의 15%.</summary>
        public static float MinGap(Rect a, Rect b) {
            return MinGapRatio * Mathf.Min(Mathf.Min(a.width, a.height), Mathf.Min(b.width, b.height));
        }

        /// <summary>기본 캔버스나 다른 창에 너무 붙어 있는가 (옛 격자 · 손으로 붙여 놓은 자리).</summary>
        public static bool IsTooClose(Rect window, IReadOnlyList<Rect> others) {
            if (Gap(window, BaseCanvas) < KeepFromBase) {
                return true;
            }
            foreach (var other in others) {
                if (Gap(window, other) < MinGap(window, other)) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// occupied(이미 자리 잡은 창) 오른쪽 끝과 기본 캔버스 바깥 BaseMargin 부터, 윗줄 높이에서 묶음마다 띠로 아래에 쌓는다.
        /// 띠 안은 가로 4칸씩, 열 폭은 그 열에서 가장 큰 창 · 줄 높이는 그 줄에서 가장 큰 창 기준. 돌려주는 것은 창 가운데 자리(items 순서대로).
        /// </summary>
        public static List<Vector2> Plan(IReadOnlyList<Rect> occupied, IReadOnlyList<Item> items) {
            float right = BaseCanvas.xMax, top = BaseCanvas.yMax;
            foreach (var r in occupied) {
                right = Mathf.Max(right, r.xMax);
                top = Mathf.Max(top, r.yMax);
            }
            var centers = new List<Vector2>(new Vector2[items.Count]);
            float left = right + BaseMargin;
            float y = top;
            int start = 0;
            float lastRow = 0f;
            bool first = true;
            while (start < items.Count) {
                int end = start;
                while (end < items.Count && items[end].Group == items[start].Group) {
                    end++;
                }
                if (!first) {
                    y -= GroupGapRatio * lastRow;
                }
                first = false;
                y = PlaceBand(items, centers, start, end, left, y, out lastRow);
                start = end;
            }
            return centers;
        }

        // 한 묶음을 띠로 놓고 다음 띠가 시작할 y 를 돌려준다
        private static float PlaceBand(IReadOnlyList<Item> items, List<Vector2> centers, int start, int end, float left, float top, out float lastRow) {
            int count = end - start;
            var columnWidth = new float[ColumnsPerBlock];
            for (int i = 0; i < count; i++) {
                columnWidth[i % ColumnsPerBlock] = Mathf.Max(columnWidth[i % ColumnsPerBlock], items[start + i].Size.x);
            }
            var columnLeft = new float[ColumnsPerBlock];
            float x = left;
            for (int c = 0; c < ColumnsPerBlock; c++) {
                columnLeft[c] = x;
                x += columnWidth[c] * (1f + GapRatio);
            }
            float y = top;
            lastRow = 0f;
            for (int rowStart = 0; rowStart < count; rowStart += ColumnsPerBlock) {
                float rowHeight = 0f;
                for (int i = rowStart; i < Mathf.Min(count, rowStart + ColumnsPerBlock); i++) {
                    rowHeight = Mathf.Max(rowHeight, items[start + i].Size.y);
                }
                for (int i = rowStart; i < Mathf.Min(count, rowStart + ColumnsPerBlock); i++) {
                    int c = i % ColumnsPerBlock;
                    centers[start + i] = new Vector2(columnLeft[c] + columnWidth[c] * 0.5f, y - rowHeight * 0.5f);
                }
                lastRow = rowHeight;
                y -= rowHeight * (1f + GapRatio);
            }
            return y;
        }
    }
}
