using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>
    /// 달력 · 편지 · 깃발 버튼의 눌리는 칸을 그림에 맞추고, 창 셋은 아이콘 줄 아래, 화면 오른쪽 끝에 맞춰 놓는다. 그림의 위치는 바꾸지 않는다.
    /// 열려 있는 씬의 지금 배치를 고치므로 저장 전 작업이 남고 Ctrl+Z 로 되돌린다.
    /// </summary>
    public static class HudAlignMenu {
        private const string Menu = "erth/아이콘 누름 칸과 창 맞추기 (플레이 씬)";
        private const float HitSide = 20f, Gap = 2f, RightMargin = 6f;

        [MenuItem(Menu, false, 36)]
        private static void Run() {
            Fit(SceneManager.GetActiveScene());
        }

        public static bool Fit(Scene scene) {
            if (Application.isPlaying || !scene.isLoaded) {
                return false;
            }
            Hud hud = null;
            foreach (var root in scene.GetRootGameObjects()) {
                hud = hud != null ? hud : root.GetComponentInChildren<Hud>(true);
            }
            if (hud == null || hud.canvas == null || hud.questButton == null || hud.objectiveButton == null
                || hud.requestBox == null || hud.lvPanel == null || hud.lvArrow == null || hud.questTitle == null) {
                return false;
            }
            var space = (RectTransform)hud.canvas.transform;
            var calendar = (RectTransform)hud.lvArrow.transform.parent;
            var mail = (RectTransform)hud.questButton.transform;
            var flag = (RectTransform)hud.objectiveButton.transform;

            FitHit(space, calendar, "Calendar Icon");
            FitHit(space, mail, "Mail Icon");
            FitHit(space, flag, "Goal Icon");

            // 창 셋의 윗선은 가장 낮은 버튼 아래, 오른쪽 끝은 화면 기준으로 같게
            float top = Mathf.Min(Bounds(space, calendar).yMin, Bounds(space, mail).yMin, Bounds(space, flag).yMin) - Gap;
            float right = space.rect.xMax - RightMargin;
            Place(space, (RectTransform)hud.lvPanel.transform, right, top);
            Place(space, (RectTransform)hud.requestBox.transform, right, top);
            Place(space, (RectTransform)hud.questTitle.transform.parent, right, top);
            EditorSceneManager.MarkSceneDirty(scene);
            return true;
        }

        // 버튼 칸을 그림 가운데의 정사각형으로 — 자식은 보이던 자리에 둔다. 기준점은 오른쪽 위로 통일
        private static RectTransform FitHit(RectTransform space, RectTransform button, params string[] pictures) {
            var icon = button;
            foreach (var name in pictures) {
                if (Hud.Deep(button, name) is RectTransform picture) {
                    icon = picture;
                    break;
                }
            }
            if (icon == button) {
                return icon;
            }
            var children = new RectTransform[button.childCount];
            var places = new Vector3[children.Length];
            for (int i = 0; i < children.Length; i++) {
                children[i] = (RectTransform)button.GetChild(i);
                places[i] = children[i].position;
                Undo.RecordObject(children[i], "UI 맞추기");
            }
            var center = icon.TransformPoint(icon.rect.center);
            Undo.RecordObject(button, "UI 맞추기");
            button.anchorMin = button.anchorMax = Vector2.one;
            button.sizeDelta = new Vector2(HitSide, HitSide);
            button.position = center + space.TransformVector((button.pivot - new Vector2(0.5f, 0.5f)) * HitSide);
            for (int i = 0; i < children.Length; i++) {
                children[i].position = places[i];
                EditorUtility.SetDirty(children[i]);
            }
            EditorUtility.SetDirty(button);
            foreach (var graphic in button.GetComponentsInChildren<Graphic>(true)) {
                Undo.RecordObject(graphic, "UI 맞추기");
                graphic.raycastPadding = Vector4.zero;
                EditorUtility.SetDirty(graphic);
            }
            // 누름은 버튼 칸 하나만 받는다
            foreach (var graphic in icon.GetComponentsInChildren<Graphic>(true)) {
                graphic.raycastTarget = false;
            }
            return icon;
        }

        private static void Place(RectTransform space, RectTransform window, float right, float top) {
            var now = Bounds(space, window);
            Undo.RecordObject(window, "UI 맞추기");
            window.position += space.TransformVector(new Vector2(right - now.xMax, top - now.yMax));
            EditorUtility.SetDirty(window);
        }

        private static Rect Bounds(RectTransform space, RectTransform r) {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            Vector2 min = space.InverseTransformPoint(c[0]), max = space.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
