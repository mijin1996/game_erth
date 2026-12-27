using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>플레이 중에 메뉴를 눌러, 깃발 · 편지 · 달력 버튼 한가운데를 실제로 누르면 무엇이 맞는지 콘솔에 적는다.</summary>
    public static class HudClickDiagnosisMenu {
        private const string MenuPath = "erth/HUD 클릭 진단 (플레이 중)";
        private const float FullScreenShare = 0.8f;   // 화면 가로 · 세로의 이만큼 이상 덮으면 전체화면 패널로 본다

        [MenuItem(MenuPath, false, 40)]
        private static void Run() {
            var hud = Object.FindFirstObjectByType<Hud>();
            if (hud == null || EventSystem.current == null) {
                Debug.LogWarning("[HUD 클릭 진단] Hud 또는 EventSystem 이 없습니다 — 게임이 시작된 뒤에 눌러 주세요.");
                return;
            }
            var calendar = hud.lvArrow != null ? hud.lvArrow.transform.parent.GetComponent<Button>() : null;
            Report("깃발", hud.objectiveButton);
            Report("편지", hud.questButton);
            Report("달력", calendar);
            Debug.Log(HudClickDiagnosis.DescribeFullScreen(FullScreenPanels()));
            ClickThenReport(hud, calendar);
        }

        // 세 버튼을 코드로 눌러 보고, 0.5초 뒤 창이 켜졌는지 · 화면 안에 있는지 적는다 (눌렀는데 안 보이는 경우를 가린다)
        private static void ClickThenReport(Hud hud, Button calendar) {
            foreach (var button in new[] { hud.objectiveButton, hud.questButton, calendar }) {
                if (button != null) {
                    ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                }
            }
            double until = EditorApplication.timeSinceStartup + 0.5;
            void Wait() {
                if (EditorApplication.timeSinceStartup < until) {
                    return;
                }
                EditorApplication.update -= Wait;
                var lines = new List<string> { "[HUD 클릭 진단] 세 버튼을 코드로 누른 0.5초 뒤 창 상태 (Game 창 크기 " + Screen.width + "x" + Screen.height + ")" };
                lines.Add(PanelLine("달력 창", hud.lvPanel != null ? hud.lvPanel.GetComponent<RectTransform>() : null));
                lines.Add(PanelLine("편지(의뢰) 창", hud.requestBox != null ? hud.requestBox.GetComponent<RectTransform>() : null));
                lines.Add(PanelLine("목표 창", hud.questTitle != null ? hud.questTitle.transform.parent as RectTransform : null));
                Debug.Log(string.Join("\n", lines));
            }
            EditorApplication.update += Wait;
        }

        private static string PanelLine(string label, RectTransform panel) {
            if (panel == null) {
                return "   " + label + ": 연결 안 됨";
            }
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            bool inside = a.x >= 0f && a.y >= 0f && b.x <= Screen.width && b.y <= Screen.height;
            return "   " + label + ": 켜짐=" + panel.gameObject.activeInHierarchy + " · 화면 좌표 (" + a.x.ToString("0") + "," + a.y.ToString("0") + ")~(" + b.x.ToString("0") + "," + b.y.ToString("0") + ") · " + (inside ? "화면 안" : "화면 밖에 걸침") + " · " + PathOf(panel);
        }

        [MenuItem(MenuPath, true)]
        private static bool CanRun() {
            return Application.isPlaying;
        }

        private static void Report(string label, Button button) {
            if (button == null) {
                Debug.LogWarning("[HUD 클릭 진단] " + label + " 버튼이 연결되어 있지 않습니다.");
                return;
            }
            var path = PathOf(button.transform);
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var screen = RectTransformUtility.WorldToScreenPoint(camera, (corners[0] + corners[2]) / 2f);
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, results);
            var hits = results.Select(r => new RayHit(PathOf(r.gameObject.transform), r.gameObject.activeInHierarchy, KindOf(r.gameObject))).ToList();
            var text = HudClickDiagnosis.Describe(label, path, hits);
            text += "\n   버튼 상태: interactable=" + button.interactable + " · enabled=" + button.enabled
                + " · 연결된 반응 " + button.onClick.GetPersistentEventCount() + "개 · 화면 좌표 " + screen;
            if (HudClickDiagnosis.IsClickable(path, hits)) {
                Debug.Log(text);
            } else {
                Debug.LogWarning(text);
            }
        }

        private static IEnumerable<string> FullScreenPanels() {
            foreach (var g in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude)) {
                if (!g.raycastTarget) {
                    continue;
                }
                var corners = new Vector3[4];
                g.rectTransform.GetWorldCorners(corners);
                var canvas = g.canvas != null ? g.canvas.rootCanvas : null;
                var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
                var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
                if (Mathf.Abs(b.x - a.x) >= Screen.width * FullScreenShare && Mathf.Abs(b.y - a.y) >= Screen.height * FullScreenShare) {
                    yield return PathOf(g.transform) + " · " + KindOf(g.gameObject);
                }
            }
        }

        private static string KindOf(GameObject o) {
            var graphic = o.GetComponent<Graphic>();
            return graphic != null ? graphic.GetType().Name : o.GetComponent<Selectable>() != null ? "Selectable" : "그림 없음";
        }

        private static string PathOf(Transform t) {
            var parts = new Stack<string>();
            for (; t != null; t = t.parent) {
                parts.Push(t.name);
            }
            return string.Join("/", parts);
        }
    }
}
