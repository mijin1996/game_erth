using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 세로 화면에서 캔버스 기준 해상도를 물리 폭에 맞춰 줄여 UI 를 키운다 (계산은 PortraitScale).
    /// 씬 값은 건드리지 않고 실행 중에만 기준을 바꾸며, 가로로 돌아오면 원래 기준으로 되돌린다.
    /// 배치 폭보다 넓은 한 줄짜리 조각(안내 줄 등)은 캔버스 폭에 맞춰 줄이고, 창이 잘리지 않게 기준 폭을 넓힌다.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class PortraitUiFitter : MonoBehaviour {
        private CanvasScaler scaler;
        private Vector2 baseReference;
        private Vector2 lastSet;
        private bool hasBase;
        private readonly Dictionary<RectTransform, Vector3> shrunk = new Dictionary<RectTransform, Vector3>();
        private readonly Dictionary<RectTransform, Vector2> narrowed = new Dictionary<RectTransform, Vector2>();
        private int frame;

        public static void Attach(CanvasScaler scaler) {
            if (scaler != null && !scaler.TryGetComponent<PortraitUiFitter>(out _)) {
                scaler.gameObject.AddComponent<PortraitUiFitter>();
            }
        }

        private void LateUpdate() {
            if (scaler == null) {
                scaler = GetComponent<CanvasScaler>();
            }
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) {
                return;
            }
            var screen = new Vector2(Screen.width, Screen.height);
            if (!hasBase || scaler.referenceResolution != lastSet) {
                baseReference = scaler.referenceResolution;   // 다른 코드가 바꾼 값이 새 기준
                hasBase = true;
            }
            float content = PortraitScale.IsPortrait(screen.x, screen.y) ? ContentWidth((RectTransform)transform) : 0f;
            float dpi = Application.isEditor ? 0f : Screen.dpi;
            var target = PortraitScale.Reference(screen, dpi, baseReference, content);
            if ((scaler.referenceResolution - target).sqrMagnitude > 0.0001f) {
                scaler.referenceResolution = target;
            }
            lastSet = scaler.referenceResolution;
            float canvasWidth = PortraitScale.IsPortrait(screen.x, screen.y) ? lastSet.x : 0f;
            FitWideItems((RectTransform)transform, canvasWidth);
            // 글자 상자는 수가 많아 몇 프레임에 한 번만 훑는다 (창을 열어 새로 생겨도 곧 맞춰진다)
            if (++frame % TextScanFrames == 0 || canvasWidth <= 0f && (narrowed.Count > 0 || shrunkTexts.Count > 0 || icons.Count > 0)) {
                FitWideTexts(canvasWidth);
                FitButtons(canvasWidth > 0f);
            }
        }

        private struct IconHome {
            public Vector3 scale;
            public Vector2 position;
            public Vector4 padding;
            public Vector3 setScale;
            public Vector2 setPosition;
        }
        private readonly Dictionary<RectTransform, IconHome> icons = new Dictionary<RectTransform, IconHome>();

        /// <summary>
        /// 작은 아이콘 버튼은 눈에 띄게 키우고(서로 붙지 않게 앵커에서의 거리도 같은 배율로), 누르는 자리는 손가락 크기까지 넓힌다.
        /// 게임이 위치 · 크기를 바꾸면 그 값이 새 원래 값이다.
        /// </summary>
        private void FitButtons(bool isPortrait) {
            if (!isPortrait) {
                foreach (var pair in icons) {
                    if (pair.Key != null) {
                        pair.Key.localScale = pair.Value.scale;
                        pair.Key.anchoredPosition = pair.Value.position;
                        SetPadding(pair.Key, pair.Value.padding);
                    }
                }
                icons.Clear();
                return;
            }
            foreach (var button in GetComponentsInChildren<Button>(false)) {
                var r = (RectTransform)button.transform;
                bool isOurs = icons.TryGetValue(r, out var home) && r.localScale == home.setScale && r.anchoredPosition == home.setPosition;
                if (!isOurs) {
                    home = new IconHome { scale = r.localScale, position = r.anchoredPosition, padding = GetPadding(r) };
                }
                float grow = r.anchorMin == r.anchorMax ? PortraitScale.IconGrow(r.rect.width * Mathf.Abs(home.scale.x), r.rect.height * Mathf.Abs(home.scale.y)) : 1f;
                r.localScale = home.scale * grow;
                r.anchoredPosition = new Vector2(
                    PortraitScale.GrowOffset(r.anchorMin.x, home.position.x, grow),
                    PortraitScale.GrowOffset(r.anchorMin.y, home.position.y, grow));
                float padX = PortraitScale.HitPadding(r.rect.width * Mathf.Abs(r.localScale.x)) / Mathf.Max(0.0001f, Mathf.Abs(r.localScale.x));
                float padY = PortraitScale.HitPadding(r.rect.height * Mathf.Abs(r.localScale.y)) / Mathf.Max(0.0001f, Mathf.Abs(r.localScale.y));
                SetPadding(r, new Vector4(home.padding.x - padX, home.padding.y - padY, home.padding.z - padX, home.padding.w - padY));
                home.setScale = r.localScale;
                home.setPosition = r.anchoredPosition;
                icons[r] = home;
            }
        }

        private static Vector4 GetPadding(RectTransform r) {
            return r.TryGetComponent<Graphic>(out var g) ? g.raycastPadding : Vector4.zero;
        }

        private static void SetPadding(RectTransform r, Vector4 padding) {
            if (r.TryGetComponent<Graphic>(out var g)) {
                g.raycastPadding = padding;
            }
        }

        private const int TextScanFrames = 15;
        private readonly Dictionary<RectTransform, Vector3> shrunkTexts = new Dictionary<RectTransform, Vector3>();

        /// <summary>창 안쪽의 넓은 글자 상자: 줄바꿈 글은 상자 폭을 줄여 두 줄로, 한 줄 고정 글은 통째로 줄인다.</summary>
        private void FitWideTexts(float canvasWidth) {
            if (canvasWidth <= 0f) {
                foreach (var pair in narrowed) {
                    if (pair.Key != null) {
                        pair.Key.sizeDelta = pair.Value;
                    }
                }
                foreach (var pair in shrunkTexts) {
                    if (pair.Key != null) {
                        pair.Key.localScale = pair.Value;
                    }
                }
                narrowed.Clear();
                shrunkTexts.Clear();
                return;
            }
            float unit = transform.lossyScale.x;
            foreach (var text in GetComponentsInChildren<Text>(false)) {
                var r = text.rectTransform;
                if (!IsCentered(r) || r.sizeDelta.x <= 0f) {
                    continue;
                }
                bool isWrapped = text.horizontalOverflow == HorizontalWrapMode.Wrap;
                float width = isWrapped && narrowed.TryGetValue(r, out var was) ? was.x : r.sizeDelta.x;
                float scale = shrunkTexts.TryGetValue(r, out var home) ? home.x : r.localScale.x;
                float units = width * scale * r.parent.lossyScale.x / Mathf.Max(0.0001f, unit);
                float factor = PortraitScale.WideScale(units, canvasWidth);
                if (factor >= 1f) {
                    Restore(r);
                    continue;
                }
                if (isWrapped) {
                    if (!narrowed.ContainsKey(r)) {
                        narrowed[r] = r.sizeDelta;
                    }
                    r.sizeDelta = new Vector2(narrowed[r].x * factor, r.sizeDelta.y);
                } else {
                    if (!shrunkTexts.ContainsKey(r)) {
                        shrunkTexts[r] = r.localScale;
                    }
                    r.localScale = shrunkTexts[r] * factor;
                }
            }
        }

        private void Restore(RectTransform r) {
            if (narrowed.TryGetValue(r, out var size)) {
                r.sizeDelta = size;
                narrowed.Remove(r);
            }
            if (shrunkTexts.TryGetValue(r, out var scale)) {
                r.localScale = scale;
                shrunkTexts.Remove(r);
            }
        }

        /// <summary>가운데 기준으로 놓인 보이는 조각들이 좌우로 차지하는 폭 (한 줄짜리 넓은 조각 · 화면 전체 막은 뺀다).</summary>
        private static float ContentWidth(RectTransform root) {
            float half = 0f;
            foreach (RectTransform child in root) {
                if (!IsCentered(child) || !child.gameObject.activeSelf || child.sizeDelta.x <= 0f || child.sizeDelta.x > PortraitScale.WideItemWidth) {
                    continue;
                }
                float scale = Mathf.Abs(child.localScale.x);
                half = Mathf.Max(half, PortraitScale.HalfExtent(child.anchoredPosition.x, child.sizeDelta.x * scale, child.pivot.x));
            }
            return half * 2f;
        }

        private static bool IsCentered(RectTransform r) {
            return Mathf.Approximately(r.anchorMin.x, 0.5f) && Mathf.Approximately(r.anchorMax.x, 0.5f);
        }

        private void FitWideItems(RectTransform root, float canvasWidth) {
            foreach (RectTransform child in root) {
                if (!IsCentered(child) || child.sizeDelta.x <= PortraitScale.WideItemWidth) {
                    continue;
                }
                bool isShrunk = shrunk.TryGetValue(child, out var original);
                if (canvasWidth <= 0f) {
                    if (isShrunk) {
                        child.localScale = original;
                        shrunk.Remove(child);
                    }
                    continue;
                }
                var home = isShrunk ? original : child.localScale;
                float scale = PortraitScale.WideScale(child.sizeDelta.x * Mathf.Abs(home.x), canvasWidth);
                if (scale < 1f) {
                    shrunk[child] = home;
                    child.localScale = home * scale;
                } else if (isShrunk) {
                    child.localScale = original;
                    shrunk.Remove(child);
                }
            }
        }
    }
}
