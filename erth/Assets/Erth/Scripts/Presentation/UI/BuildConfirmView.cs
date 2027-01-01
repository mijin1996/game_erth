using System.Collections.Generic;
using Erth.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 배치 모드의 ✓ 짓기 · ✗ 취소 단추 — 건물 옆에 붙어 따라다닌다. 씬에 놓인 "Build Confirm" 이 있으면 단추를 이름으로 찾아 그대로 쓰고
    /// (크기는 인스펙터 값, 44 기준 단위보다 작으면 44 로), 없는 조각만 만든다. 코드가 매 프레임 정하는 것은 자리뿐이다.
    /// 자리 계산은 BuildConfirmPlacer, 여기서는 화면 픽셀을 캔버스 좌표로 옮겨 놓고 모양만 바꾼다.
    /// </summary>
    public sealed class BuildConfirmView {
        public const string RootName = "Build Confirm";
        private const string ConfirmName = "Confirm Button", CancelName = "Cancel Button", MarkName = "Mark";
        public const float DefaultUnits = 48f;   // 한 변 (기준 단위) — 눌림 판정 44 이상
        private const float GapUnits = 5f;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public RectTransform Root { get; private set; }
        public Button Confirm { get; private set; }
        public Button Cancel { get; private set; }
        private Image confirmFace, confirmMark;

        public bool IsShown => Root != null && Root.gameObject.activeSelf;

        public static BuildConfirmView Build(Transform canvasT) {
            var view = new BuildConfirmView();
            var found = canvasT.Find(RootName) as RectTransform;
            view.Root = found != null ? found : UiKit.Stretch(canvasT, RootName);
            view.Confirm = Btn(view.Root, ConfirmName, "ui_shop_button_on", "ui_shop_confirm_ok");
            view.Cancel = Btn(view.Root, CancelName, "ui_hud_button", "ui_shop_confirm_no");
            view.confirmFace = view.Confirm.GetComponent<Image>();
            view.confirmMark = view.Confirm.transform.Find(MarkName).GetComponent<Image>();
            view.Root.gameObject.SetActive(false);
            return view;
        }

        private static Button Btn(Transform parent, string name, string faceKey, string markKey) {
            var found = parent.Find(name);
            RectTransform r;
            if (found != null) {
                r = (RectTransform)found;
            } else {
                r = UiKit.Area(parent, name, Center, Vector2.zero, new Vector2(DefaultUnits, DefaultUnits));
                var face = r.gameObject.AddComponent<Image>();
                face.sprite = SpriteStore.Find(faceKey);
                face.type = Image.Type.Sliced;
                face.pixelsPerUnitMultiplier = 1f;
            }
            var img = r.GetComponent<Image>();
            img.raycastTarget = true;
            var button = r.GetComponent<Button>();
            if (button == null) {
                button = r.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.transition = Selectable.Transition.None;
            }
            if (r.Find(MarkName) == null) {
                var mark = UiKit.Area(r, MarkName, Center, Vector2.zero, new Vector2(24f, 22f));
                var markImg = mark.gameObject.AddComponent<Image>();
                markImg.sprite = SpriteStore.Find(markKey);
                markImg.raycastTarget = false;
            }
            return button;
        }

        /// <summary>지을 수 있는 자리면 초록 ✓, 없으면 회색 ✓ (누르면 이유만 안내).</summary>
        public void SetLook(bool canBuild) {
            confirmFace.sprite = SpriteStore.Find(canBuild ? "ui_shop_button_on" : "ui_shop_button_off");
            confirmMark.sprite = SpriteStore.Find(canBuild ? "ui_shop_confirm_ok" : "ui_shop_confirm_off");
        }

        /// <summary>건물이 화면에서 차지한 사각형(픽셀) 옆에 단추를 놓고 보인다.</summary>
        public void Show(Rect buildingScreen, bool canBuild, Canvas canvas, Vector2 screenSize, Rect safe, IReadOnlyList<Rect> avoid) {
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            float units = Mathf.Max(BuildConfirmPlacer.MinUnits, Mathf.Max(Size(Confirm).x, Size(Confirm).y), Mathf.Max(Size(Cancel).x, Size(Cancel).y));
            float side = BuildConfirmPlacer.SidePixels(units, scale);
            var spot = BuildConfirmPlacer.Place(buildingScreen, side, GapUnits * scale, safe, avoid);
            Put(Confirm, spot.Confirm, units, screenSize, scale);
            Put(Cancel, spot.Cancel, units, screenSize, scale);
            SetLook(canBuild);
            Root.gameObject.SetActive(true);
        }

        public void Hide() {
            if (Root != null) {
                Root.gameObject.SetActive(false);
            }
        }

        /// <summary>화면 픽셀(왼쪽 아래 기준) → 화면 가득 펼친 캔버스의 가운데 기준 좌표(기준 단위).</summary>
        public static Vector2 ToLocal(Vector2 screenPoint, Vector2 screenSize, float scale) {
            return (screenPoint - screenSize * 0.5f) / scale;
        }

        private static Vector2 Size(Button b) {
            return ((RectTransform)b.transform).sizeDelta;
        }

        private static void Put(Button b, Rect screenRect, float units, Vector2 screenSize, float scale) {
            var r = (RectTransform)b.transform;
            r.sizeDelta = new Vector2(units, units);
            r.anchoredPosition = ToLocal(screenRect.center, screenSize, scale);
        }
    }
}
