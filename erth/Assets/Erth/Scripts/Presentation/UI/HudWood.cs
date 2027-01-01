using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 상시 화면(HUD)의 나무 틀: 나무 틀 + 크림 종이 상자, 둥근 나무 버튼, 막대 틀, 목표 리본, 알림 종이.
    /// 위치 · 크기 · 켜짐은 건드리지 않고 그림과 글자색만 입힌다. 옛 어두운 상자 그림을 쓰는 칸에만 입히므로
    /// 하이어라키에서 다른 그림으로 바꾼 칸과 이미 입힌 칸은 그대로다 (메뉴 `erth → HUD 나무 틀 입히기`가 씬에 굽는다).
    /// </summary>
    public static class HudWood {
        public const string FrameKey = "ui_hud_frame", WoodKey = "ui_hud_wood", PaperKey = "ui_hud_paper";
        public const string ButtonKey = "ui_hud_button", RibbonKey = "ui_hud_ribbon", BarKey = "ui_hud_bar";
        public const string RibbonName = "Ribbon";

        // 종이 위 글자 색 (진한 갈색 계열)
        public static readonly Color Ink = Pal.Hex("#4a2a12");
        public static readonly Color InkGold = Pal.Hex("#9a6410");
        public static readonly Color InkGood = Pal.Hex("#2f7a3a");
        public static readonly Color InkBad = Pal.Hex("#c0303f");
        public static readonly Color InkBlue = Pal.Hex("#2d6ec0");
        public static readonly Color InkMuted = Pal.Hex("#9a7a52");

        private static readonly Vector2 RibbonPos = new Vector2(3f, -3f), RibbonSize = new Vector2(58f, 16f);

        /// <summary>어두운 창용 글자색을 종이 위에서 읽히는 색으로. 모르는 색과 투명도는 그대로.</summary>
        public static Color Readable(Color c, bool onPaper) {
            if (!onPaper) {
                return c;
            }
            var mapped = Pick(c);
            return mapped.HasValue ? new Color(mapped.Value.r, mapped.Value.g, mapped.Value.b, c.a) : c;
        }

        private static Color? Pick(Color c) {
            if (Same(c, UiKit.Paper)) { return Ink; }
            if (Same(c, UiKit.Gold)) { return InkGold; }
            if (Same(c, UiKit.Good)) { return InkGood; }
            if (Same(c, UiKit.Bad)) { return InkBad; }
            if (Same(c, Pal.Hex("#73eff7")) || Same(c, Pal.Hex("#bfe8ff"))) { return InkBlue; }
            return null;
        }

        private static bool Same(Color a, Color b) {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;
        }

        public static bool IsSkinned(Image img) {
            return img != null && img.sprite != null && img.sprite.name.StartsWith("ui_hud_");
        }

        // 옛 어두운 상자 · 버튼 · 막대 그림 (테마 그림이거나 코드가 그린 둥근 도트)
        private static bool IsOldLook(Image img) {
            if (img == null || img.sprite == null || IsSkinned(img)) {
                return false;
            }
            var s = img.sprite;
            var theme = UiKit.Theme;
            return s == theme.Panel || s == theme.Button || s == theme.Small || s.name == "ui_round" || s.name == "ui_small";
        }

        /// <summary>옛 그림을 쓰는 칸에만 나무 그림을 입힌다 (9칸 늘림, 도트 1칸 = 캔버스 1칸). 입혔으면 true.</summary>
        public static bool Skin(Image img, string key) {
            if (!IsOldLook(img)) {
                return false;
            }
            var sprite = SpriteStore.Find(key);
            if (sprite == null) {
                return false;
            }
            img.sprite = sprite;
            img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Color.white;
            return true;
        }

        /// <summary>HUD 전체에 나무 틀을 입힌다. 바꾼(만든) 조각 수를 돌려준다. 되풀이해도 0.</summary>
        public static int SkinAll(Hud hud, BuildBarView buildBar) {
            int n = 0;
            foreach (var p in hud.panels) {
                n += Box(p.Root.GetComponent<Image>(), FrameKey);
                n += Skin(p.Hp.transform.parent.GetComponent<Image>(), BarKey) ? 1 : 0;
                n += Skin(p.Mana.transform.parent.GetComponent<Image>(), BarKey) ? 1 : 0;
            }
            n += Skin(hud.bossFill.transform.parent.GetComponent<Image>(), BarKey) ? 1 : 0;
            n += Box(hud.woodText.transform.parent.GetComponent<Image>(), FrameKey);
            n += Box(hud.lvPanel.GetComponent<Image>(), FrameKey);
            n += Box(hud.requestBox.GetComponent<Image>(), FrameKey);
            var goal = (RectTransform)hud.questTitle.transform.parent;
            int goalBox = Box(goal.GetComponent<Image>(), FrameKey);
            n += goalBox + Ribbon(goal, hud.questTitle, goalBox == 1);
            foreach (var b in new[] { hud.settingsButton, hud.recordButton, hud.buildButton, hud.lvToggle, hud.questButton, hud.objectiveButton, hud.objectivePrev, hud.objectiveNext }) {
                n += b != null && Skin(b.GetComponent<Image>(), ButtonKey) ? 1 : 0;
            }
            foreach (var b in goal.GetComponentsInChildren<Button>(true)) {
                n += Skin(b.GetComponent<Image>(), ButtonKey) ? 1 : 0;
            }
            n += ToastBack(hud.toast);
            n += LiftToast(hud.toast);
            if (buildBar != null && buildBar.bar != null) {
                n += Skin(buildBar.bar.GetComponent<Image>(), WoodKey) ? 1 : 0;
            }
            return n;
        }

        /// <summary>위쪽 안내 칸의 처음 높이(-72)는 목표 창 위쪽 끝과 겹쳐서 올린다. 직접 옮겨 둔 자리는 그대로 둔다.</summary>
        private static int LiftToast(Text toast) {
            var area = (RectTransform)toast.transform.parent;
            if (area.anchoredPosition != OldToastPos) {
                return 0;
            }
            area.anchoredPosition = Hud.ToastPos;
            return 1;
        }

        private static readonly Vector2 OldToastPos = new Vector2(0f, -72f);

        // 상자 틀을 입히고, 안의 (버튼이 아닌) 글자를 종이 위 색으로
        private static int Box(Image back, string key) {
            if (!Skin(back, key)) {
                return 0;
            }
            foreach (var t in back.GetComponentsInChildren<Text>(true)) {
                if (t.GetComponentInParent<Button>(true) == null) {
                    Recolor(t);
                }
            }
            return 1;
        }

        private static void Recolor(Text t) {
            t.color = Readable(t.color, true);
            UiKit.SetOutline(t, false);   // 어두운 윤곽은 종이 위에서 지저분하다
        }

        // 목표 창 제목 뒤 빨간 리본 (없을 때만 만든다). 글자는 흰색
        private static int Ribbon(RectTransform goal, Text title, bool reskinned) {
            bool hasPiece = goal.Find(RibbonName) != null;
            if (hasPiece && reskinned) {
                WhiteTitle(title);
            }
            var sprite = SpriteStore.Find(RibbonKey);
            if (hasPiece || sprite == null || !IsSkinned(goal.GetComponent<Image>())) {
                return 0;
            }
            var piece = UiKit.Area(goal, RibbonName, new Vector2(0f, 1f), RibbonPos, RibbonSize);
            var img = piece.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
            piece.SetSiblingIndex(0);
            WhiteTitle(title);
            return 1;
        }

        private static void WhiteTitle(Text title) {
            title.color = Color.white;
            UiKit.SetOutline(title, true);
        }

        // 위쪽 안내 칸 뒤 둥근 종이 (글이 있을 때만 보인다)
        private static int ToastBack(Text toast) {
            var area = toast.transform.parent;
            if (area.GetComponent<Image>() != null) {
                return 0;
            }
            var sprite = SpriteStore.Find(PaperKey);
            if (sprite == null) {
                return 0;
            }
            var img = area.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
            Recolor(toast);
            return 1;
        }

        /// <summary>안내 바탕은 글이 있을 때만, 글과 같은 투명도로.</summary>
        public static void ShowToastBack(Image back, Text toast) {
            if (back == null) {
                return;
            }
            back.enabled = toast.text.Length > 0;
            back.color = new Color(1f, 1f, 1f, toast.color.a);
        }
    }
}
