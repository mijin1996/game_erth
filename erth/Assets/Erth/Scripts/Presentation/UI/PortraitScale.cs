using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 세로 화면의 UI 기준 폭 계산. 캔버스가 640×360 기준 Expand 라서 세로에서는 폭(640)이 배율을 정해
    /// 같은 폰을 가로로 들 때보다 UI 가 1.8배쯤 작았다. 세로에서는 기준 폭을 물리 폭에 맞춰 줄여 손가락 크기를 지킨다.
    /// 가로는 기준 그대로. 화면 · 기기 값만 받는 순수 계산이라 테스트로 고정한다.
    /// </summary>
    public static class PortraitScale {
        /// <summary>창 · 버튼 배치가 들어가는 가장 좁은 기준 폭 (기록 책 · 건설 상점의 세로 창이 344).</summary>
        public const float MinReferenceWidth = 360f;
        /// <summary>물리 1mm 에 기준 단위 몇 개를 둘까 — 버튼 44 단위가 약 9mm.</summary>
        public const float UnitsPerMm = 4.9f;
        /// <summary>화면 정보가 없을 때(에디터 · 잘못된 dpi) 세로 화면의 물리 폭 추정: 폰 · 태블릿.</summary>
        public const float PhoneWidthMm = 68f;
        public const float TabletWidthMm = 150f;
        public const float PhoneAspect = 1.6f;
        /// <summary>물리 폭으로 보기에 말이 안 되는 dpi 는 버린다.</summary>
        public const float MinPlausibleWidthMm = 30f;
        public const float MaxPlausibleWidthMm = 400f;
        /// <summary>한 줄짜리 넓은 조각(안내 줄 등)은 이 폭을 넘으면 캔버스 폭에 맞춰 줄이고, 배치 폭 계산에서는 뺀다.</summary>
        public const float WideItemWidth = 340f;
        public const float WideFit = 0.96f;
        /// <summary>창이 안 잘리게 잡는 좌우 여백 비율.</summary>
        public const float ContentMargin = 1.04f;

        /// <summary>손가락으로 누르는 칸의 최소 크기(기준 단위, 약 9mm) · 작은 아이콘 버튼이 눈에 띄게 커질 목표 크기와 한도 배율.</summary>
        public const float MinTouchUnits = 44f;
        public const float IconMaxSize = 24f;
        public const float IconTargetSize = 30f;
        public const float IconMaxGrow = 1.5f;

        /// <summary>작은 정사각 아이콘(한 변 IconMaxSize 이하)을 IconTargetSize 까지 키우는 배율. 그보다 큰 버튼은 1.</summary>
        public static float IconGrow(float width, float height) {
            float side = Mathf.Max(width, height);
            if (side <= 0f || side > IconMaxSize) {
                return 1f;
            }
            return Mathf.Clamp(IconTargetSize / side, 1f, IconMaxGrow);
        }

        /// <summary>
        /// 버튼을 키울 때 앵커에서의 거리도 같이 벌린다 (붙어 있던 아이콘이 겹치지 않게). 가장자리(0 · 1)에 붙고 안쪽으로 떨어진 축만 —
        /// 가운데 앵커나 바깥으로 튀어나온 자리(창 모서리 닫기 단추)는 그대로 둔다.
        /// </summary>
        public static float GrowOffset(float anchor, float offset, float grow) {
            bool isInward = Mathf.Approximately(anchor, 0f) && offset > 0f || Mathf.Approximately(anchor, 1f) && offset < 0f;
            return isInward ? offset * grow : offset;
        }

        /// <summary>눌림 판정이 한 변 MinTouchUnits 에 못 미칠 때 한쪽에 더할 여분 (보이는 크기는 그대로).</summary>
        public static float HitPadding(float shownSize) {
            return Mathf.Max(0f, (MinTouchUnits - shownSize) * 0.5f);
        }

        public static bool IsPortrait(float width, float height) {
            return width > 0f && height > width;
        }

        /// <summary>화면의 물리 폭(mm). dpi 를 못 믿으면 화면비로 폰 · 태블릿을 짐작한다.</summary>
        public static float WidthMm(float width, float height, float dpi) {
            if (dpi > 0f) {
                float mm = width / dpi * 25.4f;
                if (mm >= MinPlausibleWidthMm && mm <= MaxPlausibleWidthMm) {
                    return mm;
                }
            }
            return height / Mathf.Max(1f, width) >= PhoneAspect ? PhoneWidthMm : TabletWidthMm;
        }

        /// <summary>쓸 기준 폭. 가로 = 기준 그대로, 세로 = 물리 폭 기준(최소 360)에 창 폭을 더한 값, 기준 폭을 넘지 않는다.</summary>
        public static float ReferenceWidth(float width, float height, float dpi, float baseWidth, float contentWidth) {
            if (!IsPortrait(width, height)) {
                return baseWidth;
            }
            float floor = Mathf.Min(MinReferenceWidth, baseWidth);
            float wanted = Mathf.Clamp(WidthMm(width, height, dpi) * UnitsPerMm, floor, baseWidth);
            float content = Mathf.Min(contentWidth * ContentMargin, baseWidth);
            return Mathf.Max(wanted, content);
        }

        /// <summary>CanvasScaler 에 넣을 기준 해상도. 세로는 화면비 그대로라 Expand 배율이 폭 기준으로 정해진다.</summary>
        public static Vector2 Reference(Vector2 screen, float dpi, Vector2 baseReference, float contentWidth) {
            if (!IsPortrait(screen.x, screen.y)) {
                return baseReference;
            }
            float refWidth = ReferenceWidth(screen.x, screen.y, dpi, baseReference.x, contentWidth);
            return new Vector2(refWidth, refWidth * screen.y / screen.x);
        }

        /// <summary>화면 픽셀 ÷ 기준 단위 (Expand 배율).</summary>
        public static float PixelsPerUnit(Vector2 screen, Vector2 reference) {
            return Mathf.Min(screen.x / reference.x, screen.y / reference.y);
        }

        /// <summary>가운데 기준 조각이 캔버스 가운데에서 좌우로 얼마나 나가는지 (한쪽 폭).</summary>
        public static float HalfExtent(float anchoredX, float width, float pivotX) {
            float left = anchoredX - width * pivotX;
            float right = anchoredX + width * (1f - pivotX);
            return Mathf.Max(Mathf.Abs(left), Mathf.Abs(right));
        }

        /// <summary>폭이 한도를 넘는 한 줄짜리 조각을 캔버스 폭 안에 들이는 배율 (1 이하).</summary>
        public static float WideScale(float width, float canvasWidth) {
            if (width <= 0f || width * 1f <= canvasWidth * WideFit) {
                return 1f;
            }
            return canvasWidth * WideFit / width;
        }
    }
}
