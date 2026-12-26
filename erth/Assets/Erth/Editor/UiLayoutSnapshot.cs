using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>한 칸(RectTransform)의 모양 · 자리 값. 씬에 저장된 값과 플레이 때 값을 같은 모양으로 비교하려고 쓴다.</summary>
    [Serializable]
    public sealed class RectEntry {
        public string path;
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public Vector3 localScale;
        public bool isActive;
        public int fontSize;   // 글자가 아니면 0

        public bool SameGeometry(RectEntry other) {
            return Near(anchorMin, other.anchorMin) && Near(anchorMax, other.anchorMax) && Near(pivot, other.pivot)
                && Near(anchoredPosition, other.anchoredPosition) && Near(sizeDelta, other.sizeDelta)
                && Near(localScale, other.localScale) && fontSize == other.fontSize;
        }

        private static bool Near(Vector2 a, Vector2 b) {
            return (a - b).sqrMagnitude < UiLayoutSnapshot.Tolerance * UiLayoutSnapshot.Tolerance;
        }

        private static bool Near(Vector3 a, Vector3 b) {
            return (a - b).sqrMagnitude < UiLayoutSnapshot.Tolerance * UiLayoutSnapshot.Tolerance;
        }
    }

    /// <summary>캔버스 설정 한 줄 (배율 방식 · 기준 해상도 · 지금 캔버스 크기).</summary>
    [Serializable]
    public sealed class CanvasEntry {
        public string path;
        public string renderMode;
        public int sortingOrder;
        public bool pixelPerfect;
        public string scaleMode;
        public string matchMode;
        public Vector2 referenceResolution;
        public Vector2 rectSize;

        public string Describe() {
            return $"{renderMode} order {sortingOrder} · {scaleMode}/{matchMode} 기준 {referenceResolution.x:0}×{referenceResolution.y:0} · 지금 {rectSize.x:0.#}×{rectSize.y:0.#}";
        }
    }

    /// <summary>캔버스 아래 모든 칸의 값 묶음. 이름 길(path)로 칸을 찾으므로 같은 이름 형제는 #번호를 붙인다.</summary>
    [Serializable]
    public sealed class UiLayoutSnapshot {
        public const float Tolerance = 0.01f;

        public List<RectEntry> rects = new List<RectEntry>();
        public List<CanvasEntry> canvases = new List<CanvasEntry>();

        public static string PathOf(Transform t) {
            var parts = new List<string>();
            for (var cur = t; cur != null; cur = cur.parent) {
                parts.Add(NameAmongSiblings(cur));
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        // 같은 이름이 앞에 있으면 #번호 (두 번째부터 #1, #2 …)
        private static string NameAmongSiblings(Transform t) {
            int same = 0;
            if (t.parent == null) {
                foreach (var root in t.gameObject.scene.GetRootGameObjects()) {
                    if (root.transform == t) {
                        break;
                    }
                    same += root.name == t.name ? 1 : 0;
                }
            } else {
                for (int i = 0; i < t.GetSiblingIndex(); i++) {
                    same += t.parent.GetChild(i).name == t.name ? 1 : 0;
                }
            }
            return same == 0 ? t.name : t.name + "#" + same;
        }

        /// <summary>roots 와 그 아래(꺼진 것 포함)의 칸을 모두 담는다.</summary>
        public static UiLayoutSnapshot Capture(IEnumerable<Transform> roots) {
            var snap = new UiLayoutSnapshot();
            foreach (var root in roots) {
                snap.Add(root);
            }
            return snap;
        }

        private void Add(Transform t) {
            if (t is RectTransform r) {
                var text = t.GetComponent<Text>();
                rects.Add(new RectEntry {
                    path = PathOf(t), anchorMin = r.anchorMin, anchorMax = r.anchorMax, pivot = r.pivot,
                    anchoredPosition = r.anchoredPosition, sizeDelta = r.sizeDelta, localScale = r.localScale,
                    isActive = t.gameObject.activeSelf, fontSize = text != null ? text.fontSize : 0
                });
                var canvas = t.GetComponent<Canvas>();
                if (canvas != null && canvas.isRootCanvas) {
                    var scaler = t.GetComponent<CanvasScaler>();
                    canvases.Add(new CanvasEntry {
                        path = PathOf(t), renderMode = canvas.renderMode.ToString(), sortingOrder = canvas.sortingOrder, pixelPerfect = canvas.pixelPerfect,
                        scaleMode = scaler != null ? scaler.uiScaleMode.ToString() : "-",
                        matchMode = scaler != null ? scaler.screenMatchMode.ToString() : "-",
                        referenceResolution = scaler != null ? scaler.referenceResolution : Vector2.zero,
                        rectSize = r.rect.size
                    });
                }
            }
            for (int i = 0; i < t.childCount; i++) {
                Add(t.GetChild(i));
            }
        }

        public RectEntry Find(string path) {
            return rects.Find(e => e.path == path);
        }

        /// <summary>(이 스냅샷 − other) 의 모양이 다른 칸들. 양쪽에 모두 있는 칸만 본다.</summary>
        public List<(RectEntry scene, RectEntry play)> Differences(UiLayoutSnapshot play) {
            var found = new List<(RectEntry, RectEntry)>();
            var rootCanvases = new HashSet<string>(canvases.Select(c => c.path));   // 캔버스 뿌리 칸은 캔버스가 정하는 값이라 보지 않는다
            var byPath = new Dictionary<string, RectEntry>();
            foreach (var e in play.rects) {
                byPath[e.path] = e;
            }
            foreach (var e in rects) {
                if (!rootCanvases.Contains(e.path) && byPath.TryGetValue(e.path, out var other) && !e.SameGeometry(other)) {
                    found.Add((e, other));
                }
            }
            return found;
        }

        public List<string> PathsMissingIn(UiLayoutSnapshot other) {
            var have = new HashSet<string>();
            foreach (var e in other.rects) {
                have.Add(e.path);
            }
            var missing = new List<string>();
            foreach (var e in rects) {
                if (!have.Contains(e.path)) {
                    missing.Add(e.path);
                }
            }
            return missing;
        }

        /// <summary>other 에 없는 칸 중 부모는 있는 맨 위 칸들과, 그 아래 딸린 칸 수 (런타임에 만들어지는 덩어리를 한 줄로 보려고).</summary>
        public List<(string path, int count)> MissingRoots(UiLayoutSnapshot other) {
            var missing = new HashSet<string>(PathsMissingIn(other));
            var roots = new List<(string, int)>();
            foreach (var path in missing) {
                int slash = path.LastIndexOf('/');
                if (slash > 0 && missing.Contains(path.Substring(0, slash))) {
                    continue;
                }
                roots.Add((path, missing.Count(m => m == path || m.StartsWith(path + "/"))));
            }
            return roots;
        }

        private static string V(Vector2 v) {
            return $"({v.x:0.##}, {v.y:0.##})";
        }

        public static string Describe(RectEntry e) {
            var sb = new StringBuilder();
            sb.Append($"앵커 {V(e.anchorMin)}~{V(e.anchorMax)} · 기준점 {V(e.pivot)} · 자리 {V(e.anchoredPosition)} · 크기 {V(e.sizeDelta)}");
            if (e.localScale != Vector3.one) {
                sb.Append($" · 배율 {e.localScale.x:0.##}");
            }
            if (e.fontSize > 0) {
                sb.Append($" · 글자 {e.fontSize}");
            }
            return sb.ToString();
        }
    }
}
