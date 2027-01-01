using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>창 목록(erth → 창 목록)이 보여 줄 창을 모으고 켜짐 · 꺼짐을 정하는 순수 계산.</summary>
    public static class WindowListModel {
        /// <summary>메뉴 「빠진 창 씬에 만들기」 한 번이면 플레이 씬에 놓여 있어야 하는 창 (캔버스/창 이름). 펼치기 · 창 목록 · 만들기 테스트가 모두 이 목록을 본다.</summary>
        public static readonly string[] RequiredPlayWindows = {
            "OverlayCanvas/Pause Panel", "OverlayCanvas/Settings Panel", "OverlayCanvas/Codex Panel", "OverlayCanvas/Clear Panel",
            "OverlayCanvas/Sleep Panel", "OverlayCanvas/Day Summary Panel", "OverlayCanvas/Big Goal Panel", "OverlayCanvas/Story Book Panel",
            "OverlayCanvas/Friends Panel", "OverlayCanvas/Home Panel", "OverlayCanvas/Talent Panel", "OverlayCanvas/Record Book",
            "OverlayCanvas/Build Shop", "GuideCanvas/Guide", "WardrobeCanvas/Wardrobe", "LifeCanvas/Life",
            "VillageCanvas/Letter Panel", "VillageCanvas/Growth Panel", "VillageCanvas/Board Panel", "VillageCanvas/Monument Panel",
            "VillageCanvas/Naming Panel", "ForgeCanvas/Forge Panel", "DialogueCanvas/Panel"
        };

        public const string CreateMenuName = "erth → 빠진 창 씬에 만들기 (플레이 씬)";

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

        /// <summary>씬에 없는 필수 창 (캔버스/창 이름). present 는 Label 이 아니라 「캔버스/창」 꼴.</summary>
        public static List<string> MissingFrom(IEnumerable<string> present) {
            var have = new HashSet<string>(present);
            return RequiredPlayWindows.Where(name => !have.Contains(name)).ToList();
        }

        public static string Key(RectTransform window) {
            return window.parent.name + "/" + window.name;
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
