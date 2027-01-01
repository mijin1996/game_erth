using System.Collections.Generic;
using System.Linq;
using System.Text;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 플레이 씬의 모든 창(전체화면 패널)을 한눈에 보게 펼친다. 이미 펼쳐 둔 창은 그대로, 게임 화면 위에 겹쳐 있는(제자리) 창만
    /// 펼친 창들 맨 오른쪽 격자로 옮긴다. 켜짐 · 꺼짐은 건드리지 않고, 실행 때는 SnapHome 이 제자리로 돌려 놓는다 (플레이 값 불변).
    /// 열려 있는 씬을 고치므로 저장은 직접 하고, 되돌리려면 Ctrl+Z.
    /// </summary>
    public static class SpreadWindowsMenu {
        private const string Menu = "erth/모든 창 펼쳐 놓기 (플레이 씬)";

        /// <summary>창을 담는 캔버스 이름 — HUD · 터치 · 건설 막대 캔버스의 전체화면 그룹은 창이 아니라 제외.</summary>
        public static readonly string[] WindowCanvases = { "OverlayCanvas", "VillageCanvas", "ForgeCanvas", "WardrobeCanvas", "GuideCanvas", "LifeCanvas" };

        [MenuItem(Menu, false, 38)]
        private static void Run() {
            var report = Spread(SceneManager.GetActiveScene());
            Debug.Log(report ?? "[모든 창 펼치기] 플레이 씬을 연 편집 화면에서만 쓸 수 있습니다.");
        }

        [MenuItem(Menu, true)]
        private static bool CanRun() {
            return !Application.isPlaying;
        }

        /// <summary>씬의 모든 창(캔버스 바로 아래 전체화면 패널).</summary>
        public static List<RectTransform> Collect(Scene scene) {
            return CollectFrom(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)));
        }

        public static List<RectTransform> CollectFrom(IEnumerable<Canvas> canvases) {
            var windows = new List<RectTransform>();
            foreach (var canvas in canvases) {
                if (!WindowCanvases.Contains(canvas.name)) {
                    continue;
                }
                foreach (RectTransform child in canvas.transform) {
                    // 마을 창은 전체화면이 아니라 크기가 정해진 창이라 모두 창으로 본다
                    if (canvas.name == VillageScreens.CanvasName || UiKit.IsFullScreen(child.anchorMin, child.anchorMax)) {
                        windows.Add(child);
                    }
                }
            }
            return windows;
        }

        /// <summary>창이 캔버스 좌표에서 차지하는 사각형 (anchoredPosition 이 창 가운데).</summary>
        public static Rect RectOf(RectTransform window) {
            return new Rect(window.anchoredPosition - window.rect.size * 0.5f, window.rect.size);
        }

        /// <summary>제자리에 겹친 창을 펼치고 표를 돌려준다. 열 수 없는 씬이면 null.</summary>
        public static string Spread(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return null;
            }
            var windows = Collect(scene);
            // 제자리에 있거나, 기본 캔버스 · 다른 창에 너무 붙은(옛 격자 포함) 창만 옮긴다 — 넉넉히 떨어져 자리 잡은 창은 그대로
            var rects = windows.Select(RectOf).ToList();
            var movers = new List<RectTransform>();
            var occupied = new List<Rect>();
            for (int i = 0; i < windows.Count; i++) {
                var others = new List<Rect>(rects);
                others.RemoveAt(i);
                if (WindowGrid.IsHome(windows[i].anchoredPosition) || WindowGrid.IsTooClose(rects[i], others)) {
                    movers.Add(windows[i]);
                } else {
                    occupied.Add(rects[i]);
                }
            }
            movers = WindowListModel.Sorted(movers);   // 여는 순서대로 왼쪽 위부터 채운다
            var items = movers.Select(w => new WindowGrid.Item(w.rect.size, WindowListModel.GroupIndex(WindowListModel.Key(w)))).ToList();
            var cells = WindowGrid.Plan(occupied, items);
            var table = new StringBuilder("[모든 창 펼치기] 창 " + windows.Count + "개 중 " + movers.Count + "개를 새로 펼쳤습니다 (Ctrl+S 로 저장)\n");
            for (int i = 0; i < movers.Count; i++) {
                Undo.RecordObject(movers[i], Menu);
                movers[i].anchoredPosition = cells[i];
            }
            foreach (var w in windows) {
                bool moved = movers.Contains(w);
                table.Append("   ").Append(w.parent.name).Append("/").Append(w.name)
                    .Append(w.gameObject.activeSelf ? " · 켜짐" : " · 꺼짐(Scene 뷰에 안 보임 — 인스펙터 체크박스로 켜서 보기)")
                    .Append(moved ? " · 새로 " : " · 그대로 ").Append(w.anchoredPosition).Append('\n');
            }
            if (scene.path.EndsWith("Play.unity") && !windows.Any(w => w.parent.name == VillageScreens.CanvasName)) {
                table.Append("   마을 창(편지 · 정산 · 게시판 · 비석 · 이름)이 씬에 없습니다 — 먼저 erth → 빠진 창 씬에 만들기 를 누르세요.\n");
            }
            if (movers.Count > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return table.ToString();
        }
    }
}
