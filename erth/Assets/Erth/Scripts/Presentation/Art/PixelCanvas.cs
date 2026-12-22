using System.Collections.Generic;
using UnityEngine;

namespace Erth.Art {
    /// <summary>웹 미리보기처럼 "왼쪽 위 기준 사각형 칠하기"로 도트를 그려 스프라이트로 만든다.</summary>
    public sealed class PixelCanvas {
        public const int PixelsPerUnit = 16;

        private readonly Color32[] pixels;
        public readonly int Width;
        public readonly int Height;

        /// <summary>켜면 빈 칸에 칠한 반투명 색을 그대로 둔다 (겹쳐 쓸 부품 그림용).</summary>
        public bool Straight { get; set; }

        public Color32[] Pixels => pixels;

        public PixelCanvas(int width, int height) {
            Width = width;
            Height = height;
            pixels = new Color32[width * height];
        }

        public void Rect(int x, int y, int w, int h, Color32 c) {
            for (int yy = y; yy < y + h; yy++) {
                if (yy < 0 || yy >= Height) {
                    continue;
                }
                for (int xx = x; xx < x + w; xx++) {
                    if (xx < 0 || xx >= Width) {
                        continue;
                    }
                    int i = (Height - 1 - yy) * Width + xx;
                    pixels[i] = c.a == 255 || (Straight && pixels[i].a == 0) ? c : Blend(pixels[i], c);
                }
            }
        }

        public void Rect(float x, float y, int w, int h, Color32 c) {
            Rect(Mathf.RoundToInt(x), Mathf.RoundToInt(y), w, h, c);
        }

        /// <summary>pivot: 0~1, 아래 왼쪽 기준 (유니티 스프라이트 규칙).</summary>
        public Sprite ToSprite(Vector2 pivot) {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            // 에디터에서는 읽을 수 있게 둔다 (PNG 굽기). 실행 파일에서는 메모리를 아끼려고 GPU에만 둔다.
            tex.Apply(false, !Application.isEditor);
            return Sprite.Create(tex, new Rect(0, 0, Width, Height), pivot, PixelsPerUnit);
        }

        private static Color32 Blend(Color32 dst, Color32 src) {
            float a = src.a / 255f;
            return new Color32(
                (byte)Mathf.Lerp(dst.r, src.r, a),
                (byte)Mathf.Lerp(dst.g, src.g, a),
                (byte)Mathf.Lerp(dst.b, src.b, a),
                (byte)Mathf.Max(dst.a, src.a));
        }
    }

    public static class Pal {
        private static readonly Dictionary<string, Color32> Cache = new Dictionary<string, Color32>();

        public static Color32 Hex(string hex) {
            if (Cache.TryGetValue(hex, out var c)) {
                return c;
            }
            if (!ColorUtility.TryParseHtmlString(hex, out var col)) {
                col = Color.magenta;
            }
            c = col;
            Cache[hex] = c;
            return c;
        }

        public static Color32 Alpha(Color32 c, float a) {
            return new Color32(c.r, c.g, c.b, (byte)(255 * Mathf.Clamp01(a)));
        }

        public static readonly Color32 Ink = Hex("#17181c");
        public static readonly Color32 Shadow = new Color32(0, 0, 0, 64);
        public static readonly Color32 Gold = Hex("#ffd23f");
        public static readonly Color32 White = Hex("#ffffff");
    }
}
