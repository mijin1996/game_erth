using UnityEngine;

namespace Erth.Photo {
    /// <summary>정수배 최근접 확대 — 도트가 뭉개지지 않는다.</summary>
    public static class PixelScale {
        public static Color32[] Upscale(Color32[] source, int width, int height, int factor) {
            var result = new Color32[width * factor * height * factor];
            int wide = width * factor;
            for (int y = 0; y < height * factor; y++) {
                for (int x = 0; x < wide; x++) {
                    result[y * wide + x] = source[y / factor * width + x / factor];
                }
            }
            return result;
        }
    }
}
