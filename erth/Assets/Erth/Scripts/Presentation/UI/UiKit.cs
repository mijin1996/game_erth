using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Fx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>코드로 uGUI를 만드는 작은 도구 모음. 모든 화면(HUD·대화·메뉴)이 같이 쓴다.</summary>
    public static class UiKit {
        private static UiTheme theme;

        /// <summary>UI 테마 (GameBootstrap 이 넣어 줌). 없으면 기본값으로 만든다.</summary>
        public static UiTheme Theme {
            get {
                if (theme == null) {
                    theme = ScriptableObject.CreateInstance<UiTheme>();
                    theme.hideFlags = HideFlags.DontSave;
                }
                return theme;
            }
            set => theme = value;
        }

        // 색은 테마에서 (예전 코드가 그대로 쓰도록 이름 유지)
        public static Color Ink => Theme.ink;
        public static Color Paper => Theme.paper;
        public static Color Gold => Theme.gold;
        public static Color Panel => Theme.panel;
        public static Color Accent => Theme.accent;
        public static Color Good => Theme.good;
        public static Color Bad => Theme.bad;

        private static Font font;

        /// <summary>UI 기준 해상도 — 작을수록 UI가 크게 보인다 (GameBootstrap 의 기기 설정이 정함).</summary>
        public static Vector2 ReferenceResolution { get; set; } = new Vector2(640f, 360f);

        /// <summary>씬에 놓인 캔버스를 실행 기기의 UI 배율에 맞춘다 (씬 값은 PC 기준).</summary>
        public static void FitDevice(Canvas canvas) {
            if (canvas != null && canvas.TryGetComponent<CanvasScaler>(out var scaler)) {
                Configure(scaler);
            }
        }

        /// <summary>
        /// 기준 해상도가 화면 안에 통째로 들어오게 늘린다 (Expand). 좁은 창 · 세로 창 · 4:3 에서도
        /// 가로 · 세로 어느 쪽도 잘리지 않는다. 배율은 둘 중 작은 쪽이라 도트는 그대로 최근접 확대된다.
        /// </summary>
        public static void Configure(CanvasScaler scaler) {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = ReferenceResolution;
            PortraitUiFitter.Attach(scaler);   // 세로 화면에서 UI 가 작아지지 않게
        }

        public static void SetFont(Font f) {
            font = f;
        }

        /// <summary>지금 게임 글꼴 (테스트가 바꿨다가 되돌릴 때 쓴다).</summary>
        public static Font CurrentFont => font;

        /// <summary>
        /// 글꼴이 비어 저장된 글자(편집 화면에서 글꼴을 정하기 전에 만든 창)에 게임 글꼴을 끼운다.
        /// 글꼴이 없으면 글자가 그려지지 않아 창이 빈 칸으로 보인다. 이미 정해진 글꼴은 그대로 둔다. 바꾼 개수를 돌려준다.
        /// </summary>
        public static int FillMissingFonts(Transform root) {
            if (root == null || font == null) {
                return 0;
            }
            int fixedCount = 0;
            foreach (var text in root.GetComponentsInChildren<Text>(true)) {
                if (text.font == null) {
                    text.font = font;
                    fixedCount++;
                }
            }
            return fixedCount;
        }

        /// <summary>
        /// 열려 있는 모든 씬(꺼진 창 포함)에서 글꼴이 빈 글자에 게임 글꼴을 끼운다 — 게임 시작 때 한 번. 씬 파일은 고치지 않는다.
        /// 이미 정해진 글꼴은 그대로. 바꾼 개수를 돌려준다.
        /// </summary>
        public static int FillAllMissingFonts() {
            if (font == null) {
                return 0;
            }
            int filled = 0;
            foreach (var text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (text.font == null) {
                    text.font = font;
                    filled++;
                }
            }
            return filled;
        }

        public static void EnsureEventSystem() {
            if (EventSystem.current != null) {
                return;
            }
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static Canvas MakeCanvas(Transform parent, string name, int order) {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            c.pixelPerfect = true;
            var s = go.AddComponent<CanvasScaler>();
            Configure(s);
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        /// <summary>anchor(0~1)를 기준으로 붙인 사각형. pos는 anchor에서의 오프셋(px).</summary>
        public static RectTransform Area(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(Transform parent, string name) {
            var r = Area(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            return r;
        }

        /// <summary>둥근 도트 상자 (테마 모양에 color 를 입힘).</summary>
        public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color) {
            var r = Area(parent, name, anchor, pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            Shape(img, Theme.Panel);
            return img;
        }

        /// <summary>9-slice 도트 모양 입히기 (도트 한 칸 크기 = 테마 pixelScale).</summary>
        public static void Shape(Image img, Sprite sprite) {
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.25f, Theme.pixelScale);
        }

        /// <summary>동그란 도트 (터치 버튼 · 스틱).</summary>
        public static Image Circle(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, Color color) {
            var img = Box(parent, name, anchor, pos, new Vector2(size, size), color);
            img.sprite = Theme.Circle;
            img.type = Image.Type.Simple;
            return img;
        }

        /// <summary>모서리 모양 없는 반듯한 색 줄 (구분선).</summary>
        public static Image Line(Transform parent, string name, Vector2 pos, Vector2 size, Color color) {
            var img = Area(parent, name, new Vector2(0.5f, 0.5f), pos, size).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Fill(Transform parent, string name, Color color) {
            var img = Stretch(parent, name).gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color, string text = "") {
            var r = Area(parent, name, anchor, pos, size);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = r.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        /// <summary>코인색 둥근 버튼 (웹 미리보기와 같은 노란 버튼 + 진한 글자). 어두운 버튼은 Ghost(). 누름 소리를 따로 붙이는 화면은 playsClick 을 끈다.</summary>
        public static Button MakeButton(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string text, Action onClick, bool playsClick = true) {
            var img = Box(parent, name, anchor, pos, size, Theme.button);
            Shape(img, Theme.Button);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;   // 꺼진 캔버스 아래에서 만들면 Awake 가 늦어 비어 있다
            // 색 바꿈은 곱하기라 흰색 = 원래 색, 회색 = 눌림
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.selectedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            b.colors = colors;
            if (Theme.buttonShadow) {
                var sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
                sh.effectDistance = new Vector2(0f, -2f);
            }
            var t = Label(img.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, size, 14, TextAnchor.MiddleCenter, Theme.buttonText, text);
            SetOutline(t, false);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            b.onClick.AddListener(() => {
                if (playsClick) {
                    Sfx.Click();
                }
                onClick?.Invoke();
            });
            return b;
        }

        /// <summary>되돌릴 수 없는 버튼: 한 번 누르면 "정말요?", 3초 안에 한 번 더 누르면 실행.</summary>
        public static void ConfirmTwice(Button b, string label, Action action) {
            float armedAt = -99f;
            SetButtonText(b, label);
            b.onClick.AddListener(() => {
                if (Time.unscaledTime - armedAt < 3f) {
                    armedAt = -99f;
                    SetButtonText(b, label);
                    action();
                    return;
                }
                armedAt = Time.unscaledTime;
                SetButtonText(b, "정말요? 한 번 더 누르기");
            });
        }

        public static void SetButtonText(Button b, string text) {
            b.GetComponentInChildren<Text>().text = text;
        }

        /// <summary>어두운 보조 버튼 (밝은 글자).</summary>
        /// <summary>작은 표시 버튼은 정사각형. 이미 정사각형이면 하이어라키에서 고친 크기를 둔다. 바꿨으면 true.</summary>
        public static bool Square(Button b, float side) {
            if (b == null) {
                return false;
            }
            var r = (RectTransform)b.transform;
            if (Mathf.Approximately(r.sizeDelta.x, r.sizeDelta.y)) {
                return false;
            }
            r.sizeDelta = new Vector2(side, side);
            var label = b.GetComponentInChildren<Text>(true);
            if (label != null && label.rectTransform.anchorMin == label.rectTransform.anchorMax) {
                label.rectTransform.sizeDelta = r.sizeDelta;
                label.rectTransform.anchoredPosition = Vector2.zero;
            }
            return true;
        }

        /// <summary>창을 닫는 버튼은 모두 X 로 적는다. 바꿨으면 true.</summary>
        public static bool CloseLabel(Button b) {
            var t = b != null ? b.GetComponentInChildren<Text>(true) : null;
            if (t == null || t.text == "X") {
                return false;
            }
            t.text = "X";
            return true;
        }

        /// <summary>닫기 버튼은 늘 창 오른쪽 위의 X. 이미 거기 있으면 하이어라키에서 고친 값을 그대로 둔다.</summary>
        public static bool DockClose(Button b, float margin = 12f, float size = 28f) {
            if (b == null) {
                return false;
            }
            bool changed = CloseLabel(b);
            var r = (RectTransform)b.transform;
            if (r.anchorMin == Vector2.one && r.anchorMax == Vector2.one) {
                return changed;
            }
            r.anchorMin = Vector2.one;
            r.anchorMax = Vector2.one;
            r.pivot = Vector2.one;
            r.anchoredPosition = new Vector2(-margin, -margin);
            r.sizeDelta = new Vector2(size, size);
            var text = b.GetComponentInChildren<Text>(true);
            if (text != null) {
                var label = text.rectTransform;
                label.anchorMin = Vector2.zero;
                label.anchorMax = Vector2.one;
                label.offsetMin = Vector2.zero;
                label.offsetMax = Vector2.zero;
            }
            return true;
        }

        public static void Ghost(Button b) {
            Highlight(b, false);
        }

        /// <summary>고른 것 = 노란 채움 + 어두운 글 (건설 막대 등). 나머지 = 어두운 버튼.</summary>
        public static void Highlight(Button b, bool on) {
            if (b.image != null) {   // 그림이 비어도 다른 UI 만들기를 막지 않는다
                b.image.color = on ? SelectFill : Theme.ghostButton;
            }
            var t = b.GetComponentInChildren<Text>();
            if (t != null) {
                t.color = on ? SelectText : Theme.ghostText;
                SetOutline(t, !on);   // 어두운 글에는 윤곽을 두지 않는다
            }
        }

        // ---------- 선택 · 진행 중 표시 규칙: 테두리 · 띠 없이 평평한 노란 채움 + 어두운 글 ----------
        public static readonly Color SelectFill = Pal.Hex("#ffd23f");
        public static readonly Color SelectText = Pal.Hex("#2a2210");

        public static void SetOutline(Text t, bool on) {
            var o = t.GetComponent<Outline>();
            if (o != null) {
                o.enabled = on;
            }
        }

        /// <summary>왼쪽부터 채워지는 막대 (HP·부활 게이지).</summary>
        public static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color) {
            var back = Box(parent, name, anchor, pos, size, Ink);
            Shape(back, Theme.Small);
            var fill = Fill(back.transform, "Fill", color);
            float inset = Mathf.Max(1f, Theme.pixelScale);
            fill.rectTransform.offsetMin = new Vector2(inset, inset);
            fill.rectTransform.offsetMax = new Vector2(-inset, -inset);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.sprite = WorldArt.Pixel();
            return fill;
        }

        public static Image Picture(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite) {
            var img = Box(parent, name, anchor, pos, size, Color.white);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Scene 에서 보기 좋게 옮겨 둔 전체 화면 창을 실행할 때 제자리로. 안쪽 조각의 배치는 그대로.</summary>
        /// <summary>캔버스 바로 아래의 전체화면 창들 — 편집 화면에서 펼쳐 둔 자리를 실행 때 제자리로 돌릴 목록.</summary>
        public static GameObject[] FullScreenChildren(Transform canvas) {
            var found = new List<GameObject>();
            foreach (RectTransform child in canvas) {
                if (IsFullScreen(child.anchorMin, child.anchorMax)) {
                    found.Add(child.gameObject);
                }
            }
            return found.ToArray();
        }

        public static bool IsFullScreen(Vector2 anchorMin, Vector2 anchorMax) {
            return anchorMin == Vector2.zero && anchorMax == Vector2.one;
        }

        public static void SnapHome(params GameObject[] screens) {
            foreach (var screen in screens) {
                if (screen != null) {
                    ((RectTransform)screen.transform).anchoredPosition = Vector2.zero;
                }
            }
        }

        public static void Select(Selectable s) {
            if (s != null && EventSystem.current != null) {
                EventSystem.current.SetSelectedGameObject(s.gameObject);
            }
        }
    }
}
