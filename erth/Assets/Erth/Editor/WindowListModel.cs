using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>창 목록(erth → 창 목록)이 보여 줄 창을 모으고 켜짐 · 꺼짐을 정하는 순수 계산.</summary>
    public static class WindowListModel {
        private static readonly string[] ExtraSuffixes = { "Panel", "Notice" };

        /// <summary>플레이 씬은 펼치기 메뉴와 같은 창, 타이틀 · 캐릭터처럼 다른 씬은 캔버스 바로 아래 이름이 Panel · Notice 로 끝나는 것도 더한다.</summary>
        public static List<RectTransform> Gather(Scene scene) {
            var windows = SpreadWindowsMenu.Collect(scene);
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) {
                    if (!canvas.isRootCanvas) {
                        continue;
                    }
                    foreach (RectTransform child in canvas.transform) {
                        if (IsExtraWindow(child.name) && !windows.Contains(child)) {
                            windows.Add(child);
                        }
                    }
                }
            }
            return windows;
        }

        public static bool IsExtraWindow(string name) {
            return ExtraSuffixes.Any(s => name.EndsWith(s));
        }

        public static string Label(string canvasName, string windowName) {
            return canvasName + " / " + windowName;
        }

        /// <summary>한 창만 켜고 나머지는 끈 켜짐 표. 번호가 범위 밖이면 모두 끈다.</summary>
        public static bool[] OnlyThis(int count, int index) {
            var states = new bool[count];
            if (index >= 0 && index < count) {
                states[index] = true;
            }
            return states;
        }
    }
}
