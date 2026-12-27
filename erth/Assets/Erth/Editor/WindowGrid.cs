using System.Collections.Generic;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>편집 화면에서 창을 겹치지 않게 펼칠 자리 계산 — 이미 펼친 창들 맨 오른쪽에 격자로 놓는다 (Unity 씬 없이 검증).</summary>
    public static class WindowGrid {
        public const float CellWidth = 640f, CellHeight = 360f, Gap = 40f;
        public const int ColumnsPerBlock = 4;
        public const float StepX = CellWidth + Gap, StepY = CellHeight + Gap;
        private const float HomeTolerance = 1f;

        /// <summary>제자리(0,0) = 게임 화면 위에 겹쳐 있어 아직 펼치지 않은 창.</summary>
        public static bool IsHome(Vector2 position) {
            return position.sqrMagnitude < HomeTolerance * HomeTolerance;
        }

        /// <summary>한 칸(창 크기)이 다른 자리와 겹치는가.</summary>
        public static bool Overlaps(Vector2 position, IReadOnlyList<Vector2> others) {
            foreach (var other in others) {
                if (Mathf.Abs(position.x - other.x) < CellWidth && Mathf.Abs(position.y - other.y) < CellHeight) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>occupied(이미 펼친 창과 게임 화면 자리) 오른쪽 끝 바깥부터, 윗줄 높이에서 가로 4칸씩 아래로 채운다.</summary>
        public static List<Vector2> Plan(IReadOnlyList<Vector2> occupied, int count) {
            float right = 0f, top = 0f;
            foreach (var p in occupied) {
                right = Mathf.Max(right, p.x);
                top = Mathf.Max(top, p.y);
            }
            var cells = new List<Vector2>(count);
            for (int i = 0; i < count; i++) {
                cells.Add(new Vector2(right + StepX * (1 + i % ColumnsPerBlock), top - StepY * (i / ColumnsPerBlock)));
            }
            return cells;
        }
    }
}
