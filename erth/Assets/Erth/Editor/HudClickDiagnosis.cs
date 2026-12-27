using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Erth.EditorTools {
    /// <summary>레이캐스트로 맞은 것 하나 — 경로 · 켜짐 · 그림 종류만 담아 가짜로도 검증한다.</summary>
    public readonly struct RayHit {
        public readonly string path;
        public readonly bool isActive;
        public readonly string kind;

        public RayHit(string path, bool isActive, string kind) {
            this.path = path;
            this.isActive = isActive;
            this.kind = kind;
        }
    }

    /// <summary>HUD 아이콘(깃발 · 편지 · 달력)이 안 눌릴 때 누가 가리는지를 한 줄로 풀어 쓴다 (Unity 참조 없이 글만 만든다).</summary>
    public static class HudClickDiagnosis {
        private const int ShownHits = 3;

        /// <summary>맨 위 맞은 것이 버튼 자신(또는 그 자식 그림)이면 눌린다.</summary>
        public static bool IsClickable(string buttonPath, IReadOnlyList<RayHit> hits) {
            return hits.Count > 0 && BelongsTo(hits[0].path, buttonPath);
        }

        /// <summary>눌리지 않는다면 맨 위에서 가로채는 것의 경로 (눌린다면 null, 아무것도 안 맞으면 빈 글).</summary>
        public static string Blocker(string buttonPath, IReadOnlyList<RayHit> hits) {
            if (hits.Count == 0) {
                return "";
            }
            return BelongsTo(hits[0].path, buttonPath) ? null : hits[0].path;
        }

        public static string Describe(string label, string buttonPath, IReadOnlyList<RayHit> hits) {
            var text = new StringBuilder("[HUD 클릭 진단] " + label + " (" + buttonPath + ")");
            if (hits.Count == 0) {
                return text.Append(" → 아무것도 맞지 않음 (버튼 그림의 raycastTarget 이 꺼졌거나 캔버스 GraphicRaycaster 가 꺼짐)").ToString();
            }
            for (int i = 0; i < hits.Count && i < ShownHits; i++) {
                var h = hits[i];
                text.Append("\n   ").Append(i + 1).Append(". ").Append(h.path)
                    .Append(h.isActive ? " · 켜짐" : " · 꺼짐").Append(" · ").Append(h.kind);
            }
            var blocker = Blocker(buttonPath, hits);
            text.Append(blocker == null ? "\n   → 눌림: 버튼이 맨 위" : "\n   → 가리는 것: " + blocker);
            return text.ToString();
        }

        /// <summary>화면 대부분을 덮고 raycast 를 받는 켜진 패널 목록 — 아이콘 위를 가로챌 후보.</summary>
        public static string DescribeFullScreen(IEnumerable<string> paths) {
            var list = paths.ToList();
            return list.Count == 0
                ? "[HUD 클릭 진단] 켜져 있는 전체화면 raycast 패널: 없음"
                : "[HUD 클릭 진단] 켜져 있는 전체화면 raycast 패널 " + list.Count + "개:\n   " + string.Join("\n   ", list);
        }

        private static bool BelongsTo(string path, string buttonPath) {
            return path == buttonPath || path.StartsWith(buttonPath + "/");
        }
    }
}
