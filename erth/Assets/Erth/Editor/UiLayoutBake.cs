using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>
    /// 씬에 저장된 칸 값을 실제 플레이 때 값으로 맞춘다 (하이어라키에 보이는 것 = 플레이 화면).
    /// 실행 때 코드가 덮어쓰는 값만 바꾸고, 같은 값은 건드리지 않는다.
    /// 보기 좋게 펼쳐 둔 창의 자리(실행 때 제자리로 돌아가는 것)와 켜짐 · 꺼짐은 굽지 않는다.
    /// </summary>
    public static class UiLayoutBake {
        /// <summary>화면 폭에 맞춰 달라지는 칸(건설 막대 · 터치 버튼 · 안전 영역)을 구울 때 쓰는 기준 해상도.</summary>
        public static readonly Vector2 BakeResolution = new Vector2(640f, 360f);

        public sealed class Change {
            public string path;
            public RectEntry before, after;
            public override string ToString() {
                return $"{path}\n    씬  {UiLayoutSnapshot.Describe(before)}\n    플레이  {UiLayoutSnapshot.Describe(after)}";
            }
        }

        public sealed class CanvasChange {
            public CanvasEntry before, after;
            public override string ToString() {
                return $"{before.path}\n    씬  {before.Describe()}\n    플레이  {after.Describe()}";
            }
        }

        /// <summary>캔버스 설정이 다른 곳 (배율 방식 · 기준 해상도 · 도트 맞춤 · 순서). 지금 캔버스 크기는 화면에 따라 달라 비교하지 않는다.</summary>
        public static List<CanvasChange> CompareCanvases(UiLayoutSnapshot scene, UiLayoutSnapshot play) {
            var found = new List<CanvasChange>();
            foreach (var s in scene.canvases) {
                var p = play.canvases.Find(c => c.path == s.path);
                if (p != null && (s.renderMode != p.renderMode || s.sortingOrder != p.sortingOrder || s.pixelPerfect != p.pixelPerfect
                    || s.scaleMode != p.scaleMode || s.matchMode != p.matchMode || (s.referenceResolution - p.referenceResolution).sqrMagnitude > 0.01f)) {
                    found.Add(new CanvasChange { before = s, after = p });
                }
            }
            return found;
        }

        public static List<CanvasChange> ApplyCanvases(Scene scene, List<CanvasChange> changes) {
            var applied = new List<CanvasChange>();
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) {
                    var change = changes.Find(c => c.before.path == UiLayoutSnapshot.PathOf(canvas.transform));
                    if (change == null) {
                        continue;
                    }
                    var to = change.after;
                    Undo.RecordObject(canvas, "플레이 값으로 맞추기");
                    canvas.sortingOrder = to.sortingOrder;
                    canvas.pixelPerfect = to.pixelPerfect;
                    EditorUtility.SetDirty(canvas);
                    var scaler = canvas.GetComponent<CanvasScaler>();
                    if (scaler != null && to.scaleMode != "-") {
                        Undo.RecordObject(scaler, "플레이 값으로 맞추기");
                        scaler.uiScaleMode = (CanvasScaler.ScaleMode)System.Enum.Parse(typeof(CanvasScaler.ScaleMode), to.scaleMode);
                        scaler.screenMatchMode = (CanvasScaler.ScreenMatchMode)System.Enum.Parse(typeof(CanvasScaler.ScreenMatchMode), to.matchMode);
                        scaler.referenceResolution = to.referenceResolution;
                        EditorUtility.SetDirty(scaler);
                    }
                    applied.Add(change);
                }
            }
            return applied;
        }

        /// <summary>플레이 값 중 펼침 자리(창 뿌리의 anchoredPosition)는 씬 값으로 대신해 차이에서 뺀다.</summary>
        public static UiLayoutSnapshot IgnoreSpread(UiLayoutSnapshot scene, UiLayoutSnapshot play, ISet<string> spreadRoots) {
            var normalized = new UiLayoutSnapshot { canvases = play.canvases };
            foreach (var e in play.rects) {
                var copy = JsonUtility.FromJson<RectEntry>(JsonUtility.ToJson(e));
                var at = spreadRoots.Contains(e.path) ? scene.Find(e.path) : null;
                if (at != null) {
                    copy.anchoredPosition = at.anchoredPosition;
                }
                normalized.rects.Add(copy);
            }
            return normalized;
        }

        /// <summary>씬과 다른 칸의 목록 (굽기 전 보고서도 이걸 쓴다).</summary>
        public static List<Change> Compare(UiLayoutSnapshot scene, UiLayoutSnapshot play, ISet<string> spreadRoots) {
            var fixedPlay = IgnoreSpread(scene, play, spreadRoots);
            return scene.Differences(fixedPlay).Select(d => new Change { path = d.scene.path, before = d.scene, after = d.play }).ToList();
        }

        /// <summary>열려 있는 씬에 차이를 적용한다. 적용한 목록을 돌려준다 (없으면 빈 목록 — 두 번 눌러도 같은 결과).</summary>
        public static List<Change> Apply(Scene scene, List<Change> changes) {
            var byPath = new Dictionary<string, RectTransform>();
            foreach (var root in scene.GetRootGameObjects()) {
                Index(root.transform, byPath);
            }
            var applied = new List<Change>();
            foreach (var change in changes) {
                if (!byPath.TryGetValue(change.path, out var rect)) {
                    continue;
                }
                var to = change.after;
                Undo.RecordObject(rect, "플레이 값으로 맞추기");
                rect.anchorMin = to.anchorMin;
                rect.anchorMax = to.anchorMax;
                rect.pivot = to.pivot;
                rect.sizeDelta = to.sizeDelta;
                rect.anchoredPosition = to.anchoredPosition;
                rect.localScale = to.localScale;
                EditorUtility.SetDirty(rect);
                var text = rect.GetComponent<Text>();
                if (text != null && to.fontSize > 0 && text.fontSize != to.fontSize) {
                    Undo.RecordObject(text, "플레이 값으로 맞추기");
                    text.fontSize = to.fontSize;
                    EditorUtility.SetDirty(text);
                }
                applied.Add(change);
            }
            return applied;
        }

        private static void Index(Transform t, Dictionary<string, RectTransform> into) {
            if (t is RectTransform r) {
                into[UiLayoutSnapshot.PathOf(t)] = r;
            }
            for (int i = 0; i < t.childCount; i++) {
                Index(t.GetChild(i), into);
            }
        }

        /// <summary>실행 때 제자리(0,0)로 돌아가므로 펼쳐 둔 자리를 굽지 않는 창 뿌리들의 길.</summary>
        public static HashSet<string> SpreadRoots(Scene scene) {
            var roots = new HashSet<string>();
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var m in root.GetComponentsInChildren<Overlays>(true)) {
                    foreach (var screen in new[] { m.pause, m.settings, m.codex, m.clear, m.sleep, m.summary, m.bigGoal }) {
                        AddRoot(roots, screen);
                    }
                    if (m.canvas != null) {
                        var book = m.canvas.transform.Find(StoryBookScreen.PanelName);
                        AddRoot(roots, book != null ? book.gameObject : null);
                    }
                }
                foreach (var s in root.GetComponentsInChildren<LifeScreen>(true)) {
                    AddRoot(roots, s.root);
                }
                foreach (var s in root.GetComponentsInChildren<WardrobeScreen>(true)) {
                    AddRoot(roots, s.root);
                }
                foreach (var h in root.GetComponentsInChildren<Hud>(true)) {
                    // 날짜 · 의뢰 · 목표 창: 화면 밖에 펼쳐 두면 실행 때 아이콘 줄 아래로 온다 (Hud.DockPanels)
                    AddRoot(roots, h.lvPanel);
                    AddRoot(roots, h.requestBox);
                    AddRoot(roots, h.questTitle != null ? h.questTitle.transform.parent.gameObject : null);
                }
                foreach (var d in root.GetComponentsInChildren<DialogueBox>(true)) {
                    var panel = d.GetComponentInChildren<Canvas>(true);
                    var box = panel != null ? panel.transform.Find("Panel") : null;
                    AddRoot(roots, box != null ? box.gameObject : null);   // 화면 밖에 둔 대화 상자는 열 때 제자리로
                }
            }
            return roots;
        }

        private static void AddRoot(HashSet<string> roots, GameObject screen) {
            if (screen != null) {
                roots.Add(UiLayoutSnapshot.PathOf(screen.transform));
            }
        }

        /// <summary>구울 캔버스 크기가 기준 해상도와 같은가 — 꺼진 캔버스는 통과 (화면 비율이 16:9 가 아니면 반응형 칸 값이 달라진다).</summary>
        public static bool IsBakeSize(Vector2 canvasSize) {
            return canvasSize.sqrMagnitude < 1f || (canvasSize - BakeResolution).sqrMagnitude < 1f;   // 꺼진 캔버스(0×0)는 크기가 없어 보지 않는다
        }
    }
}
