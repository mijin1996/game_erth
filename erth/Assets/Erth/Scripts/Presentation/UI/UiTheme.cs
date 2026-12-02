using Erth.Art;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// UI 모양 한곳: 색 · 둥근 도트 모양 · (원하면) 직접 그린 그림. 웹 미리보기(HTML)와 같은 색을 기본으로 한다.
    /// 에셋 `Assets/Erth/Settings/UiTheme.asset` 을 인스펙터에서 고치면 다음 ▶ 부터 모든 화면에 반영된다.
    /// </summary>
    [CreateAssetMenu(menuName = "erth/UI 테마", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject {
        [Header("패널 · 글자")]
        public Color panel = new Color(0.137f, 0.149f, 0.176f, 0.94f);   // #23262d (웹 게임기 하우징)
        public Color panelLight = new Color(0.2f, 0.22f, 0.3f, 0.96f);   // 칸 · 타일
        public Color ink = Pal.Hex("#1a1c2c");
        public Color paper = Pal.Hex("#f4f4f4");
        public Color muted = new Color(0.78f, 0.81f, 0.9f);
        public Color gold = Pal.Hex("#ffd23f");                           // 코인색 (제목 · 강조)

        [Header("버튼")]
        public Color button = Pal.Hex("#ffd23f");
        public Color buttonText = Pal.Hex("#1b1b1b");
        public Color ghostButton = new Color(0.27f, 0.29f, 0.38f, 0.96f);
        public Color ghostText = Pal.Hex("#f4f4f4");

        [Header("상태 색")]
        public Color accent = Pal.Hex("#ef7d57");
        public Color good = Pal.Hex("#7bd36a");
        public Color bad = Pal.Hex("#ff5a6a");
        public Color sky = Pal.Hex("#5aa9e6");

        [Header("터치 버튼 색 (웹과 같은 색)")]
        public Color touchAttack = Pal.Hex("#ff6b5e");
        public Color touchJump = Pal.Hex("#7ccf6a");
        public Color touchRoll = Pal.Hex("#5aa9e6");
        public Color touchMagic = Pal.Hex("#ff8a2a");
        public Color touchElement = Pal.Hex("#2b2d52");
        public Color touchWeapon = Pal.Hex("#c98bff");
        public Color touchBuild = new Color(1f, 1f, 1f, 0.3f);

        [Header("모양")]
        [Tooltip("모서리 둥글기 (도트 칸 수) — 아래 그림 칸이 비어 있을 때 쓰임. 바꾼 뒤 메뉴 erth → UI 모양 다시 굽기")]
        [Range(1, 6)]
        public int cornerRadius = 3;

        [Tooltip("도트 한 칸의 크기 — 클수록 테두리 · 모서리가 굵고 아기자기해요")]
        [Range(1f, 4f)]
        public float pixelScale = 2f;

        [Tooltip("버튼 아래 그림자 (도트 느낌)")]
        public bool buttonShadow = true;

        [Header("직접 그린 그림 (비우면 코드로 그린 둥근 도트) — 9-slice 테두리를 넣은 스프라이트")]
        public Sprite panelSprite;
        public Sprite buttonSprite;
        public Sprite smallSprite;
        public Sprite circleSprite;

        public Sprite Panel => panelSprite != null ? panelSprite : UiSkin.Rounded(cornerRadius);
        public Sprite Button => buttonSprite != null ? buttonSprite : UiSkin.Rounded(cornerRadius);
        public Sprite Small => smallSprite != null ? smallSprite : UiSkin.Rounded(1);
        public Sprite Circle => circleSprite != null ? circleSprite : UiSkin.Circle();
    }

    /// <summary>코드로 그리는 UI 도트 모양 (흰 바탕 + 진한 테두리 + 아래 그늘). 색은 Image.color 로 입힌다.</summary>
    public static class UiSkin {
        // UI 1단위 = 그림 1칸 (캔버스 기준 해상도 640x360 에서). 크기 배율은 Image.pixelsPerUnitMultiplier 로
        private const float UiPixelsPerUnit = 100f;
        private static readonly Color32 Edge = new Color32(26, 28, 44, 255);
        private static readonly Color32 Face = new Color32(255, 255, 255, 255);
        private static readonly Color32 Shade = new Color32(205, 205, 215, 255);
        private static readonly Color32 Shine = new Color32(255, 255, 255, 255);
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> Rounds = new System.Collections.Generic.Dictionary<int, Sprite>();
        private static Sprite circle;

        public static Sprite Rounded(int radius) {
            radius = Mathf.Clamp(radius, 1, 6);
            if (Rounds.TryGetValue(radius, out var cached) && cached != null) {
                return cached;
            }
            int size = radius * 2 + 4;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float d = CornerDistance(x, y, size, radius);
                    Color32 c;
                    if (d > radius + 0.5f) {
                        c = new Color32(0, 0, 0, 0);
                    } else if (d > radius - 0.5f || x == 0 || y == 0 || x == size - 1 || y == size - 1) {
                        c = Edge;
                    } else if (y <= 2) {
                        c = Shade; // 아래쪽 그늘 (y=0 이 아래)
                    } else {
                        c = Face;
                    }
                    pixels[y * size + x] = c;
                }
            }
            int border = radius + 2;
            var sprite = Make(pixels, size, new Vector4(border, border, border, border));
            Rounds[radius] = sprite;
            return sprite;
        }

        public static Sprite Circle() {
            if (circle != null) {
                return circle;
            }
            const int size = 32;
            var pixels = new Color32[size * size];
            float r = size / 2f - 0.5f, c0 = size / 2f - 0.5f;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float d = Mathf.Sqrt((x - c0) * (x - c0) + (y - c0) * (y - c0));
                    Color32 c = d > r ? new Color32(0, 0, 0, 0) : d > r - 1.5f ? Edge : (y < c0 - r * 0.45f ? Shade : (y > c0 + r * 0.5f && x < c0 ? Shine : Face));
                    pixels[y * size + x] = c;
                }
            }
            circle = Make(pixels, size, Vector4.zero);
            return circle;
        }

        // 모서리 칸이면 모서리 원 중심까지의 거리, 아니면 0 (직선 구간)
        private static float CornerDistance(int x, int y, int size, int radius) {
            float cx = x < radius ? radius : x > size - 1 - radius ? size - 1 - radius : x;
            float cy = y < radius ? radius : y > size - 1 - radius ? size - 1 - radius : y;
            if (Mathf.Approximately(cx, x) || Mathf.Approximately(cy, y)) {
                return 0f;
            }
            return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        }

        private static Sprite Make(Color32[] pixels, int size, Vector4 border) {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, !Application.isEditor);
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), UiPixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }
    }
}
