using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>전체 화면 창의 틀: 나무 테두리 판 · 제목 띠 · 구역 칸. 내용물 뒤에 깔고, 이미 있으면 그대로 둔다.</summary>
    public static class ScreenFrame {
        /// <summary>구역 하나 (이름, 화면 기준점, 위치, 크기).</summary>
        public readonly struct Section {
            public readonly string Name;
            public readonly Vector2 Anchor, Pos, Size;

            public Section(string name, Vector2 anchor, Vector2 pos, Vector2 size) {
                Name = name;
                Anchor = anchor;
                Pos = pos;
                Size = size;
            }
        }

        public static bool Ensure(Transform root, params Section[] sections) {
            if (root.Find("Frame") != null) {
                return false;
            }
            var center = new Vector2(0.5f, 0.5f);
            int order = 0;
            Behind(UiKit.Box(root, "Frame", center, Vector2.zero, new Vector2(628f, 348f), Pal.Hex("#7a4a2a")), order++);
            Behind(UiKit.Box(root, "Frame Inside", center, new Vector2(0f, -18f), new Vector2(612f, 300f), Pal.Hex("#3a2b45")), order++);
            Behind(UiKit.Box(root, "Ribbon", new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(240f, 34f), Pal.Hex("#b13e53")), order++);
            foreach (var s in sections) {
                Behind(UiKit.Box(root, s.Name, s.Anchor, s.Pos, s.Size, Pal.Hex("#22243a")), order++);
            }
            return true;
        }

        private static void Behind(Image piece, int order) {
            piece.raycastTarget = false;
            piece.transform.SetSiblingIndex(order);
        }
    }
}
