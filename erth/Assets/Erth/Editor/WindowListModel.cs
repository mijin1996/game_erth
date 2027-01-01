using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>창 목록(erth → 창 목록)이 보여 줄 창을 모으고 켜짐 · 꺼짐을 정하는 순수 계산.</summary>
    public static class WindowListModel {
        /// <summary>창을 여는 순서대로 묶은 표 — 창 목록 · 모든 창 펼치기 · 빠진 창 확인이 모두 이 표를 본다. 창 이름은 「캔버스/창」.</summary>
        public static readonly (string title, string[] windows)[] Groups = {
            ("타이틀 · 캐릭터 · 프롤로그", new[] { "Screen (Canvas)/Login Notice", "Screen (Canvas)/Volume Panel", "Screen (Canvas)/Choice Panel" }),
            ("HUD 버튼으로 여는 창 (건설 Z · 기록 · 깃발 · 설정)", new[] { "OverlayCanvas/Build Shop", "OverlayCanvas/Build Confirm", "OverlayCanvas/Record Book", "OverlayCanvas/Big Goal Panel", "OverlayCanvas/Pause Panel" }),
            ("일시정지 창에서 여는 창", new[] { "OverlayCanvas/Settings Panel", "OverlayCanvas/Codex Panel", "OverlayCanvas/Friends Panel", "OverlayCanvas/Story Book Panel", "OverlayCanvas/Talent Panel" }),
            ("마을 창 (편지 · 정산 · 게시판 · 비석 · 이름)", new[] { "VillageCanvas/Letter Panel", "VillageCanvas/Growth Panel", "VillageCanvas/Board Panel", "VillageCanvas/Monument Panel", "VillageCanvas/Naming Panel" }),
            ("집 · 생활 · 대장간 · 안내", new[] { "OverlayCanvas/Sleep Panel", "OverlayCanvas/Home Panel", "OverlayCanvas/Day Summary Panel", "LifeCanvas/Life", "WardrobeCanvas/Wardrobe", "ForgeCanvas/Forge Panel", "GuideCanvas/Guide" }),
            ("이야기 · 끝 (대화 · 장 끝)", new[] { "DialogueCanvas/Panel", "OverlayCanvas/Clear Panel" })
        };

        /// <summary>플레이 씬에 놓여 있어야 하는 창 (타이틀 묶음 제외) — 메뉴 「빠진 창 씬에 만들기」 한 번이면 모두 생긴다.</summary>
        public static readonly string[] RequiredPlayWindows = Groups.Skip(1).SelectMany(g => g.windows).ToArray();

        /// <summary>창의 여는 순서 번호. 표에 없으면 맨 뒤(int.MaxValue).</summary>
        public static int Rank(string key) {
            int at = 0;
            foreach (var group in Groups) {
                int i = System.Array.IndexOf(group.windows, key);
                if (i >= 0) {
                    return at + i;
                }
                at += group.windows.Length;
            }
            return int.MaxValue;
        }

        /// <summary>창이 든 묶음 제목. 표에 없는 창은 「그 밖의 창」.</summary>
        public static string GroupTitle(string key) {
            foreach (var group in Groups) {
                if (System.Array.IndexOf(group.windows, key) >= 0) {
                    return group.title;
                }
            }
            return OtherTitle;
        }

        /// <summary>창이 든 묶음 번호 (표 순서). 표에 없는 창은 맨 뒤 「그 밖의 창」 묶음.</summary>
        public static int GroupIndex(string key) {
            for (int i = 0; i < Groups.Length; i++) {
                if (System.Array.IndexOf(Groups[i].windows, key) >= 0) {
                    return i;
                }
            }
            return Groups.Length;
        }

        public const string OtherTitle = "그 밖의 창";

        /// <summary>여는 순서로 — 표 번호 먼저, 표에 없는 창은 뒤에서 이름순. 같은 입력이면 늘 같은 순서.</summary>
        public static List<RectTransform> Sorted(IEnumerable<RectTransform> windows) {
            return windows.OrderBy(w => Rank(Key(w))).ThenBy(w => Key(w), System.StringComparer.Ordinal).ToList();
        }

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
            return Sorted(windows);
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
