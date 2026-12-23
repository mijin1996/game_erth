using UnityEngine;
using UnityEngine.Rendering;

namespace Erth.Photo {
    /// <summary>카메라가 보는 것만 그린다 (화면 UI 는 Overlay 라 들어가지 않는다).</summary>
    public static class PhotoCapture {
        /// <summary>width × height 로 그린 뒤 factor 배 최근접 확대. 부른 쪽이 Destroy 한다.</summary>
        public static Texture2D Take(Camera camera, int width, int height, int factor) {
            var target = RenderTexture.GetTemporary(width, height, 24);
            target.filterMode = FilterMode.Point;
            var previous = RenderTexture.active;
            try {
                Render(camera, target);
                RenderTexture.active = target;
                var small = new Texture2D(width, height, TextureFormat.RGBA32, false);
                small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                var pixels = PixelScale.Upscale(small.GetPixels32(), width, height, factor);
                Release(small);
                var big = new Texture2D(width * factor, height * factor, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                big.SetPixels32(pixels);
                big.Apply();
                return big;
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>게임 중 · 편집 모드(테스트) 모두에서 지우기.</summary>
        public static void Release(Object thing) {
            if (Application.isPlaying) {
                Object.Destroy(thing);
            } else {
                Object.DestroyImmediate(thing);
            }
        }

        private static void Render(Camera camera, RenderTexture target) {
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) {
                RenderPipeline.SubmitRenderRequest(camera, request);
                return;
            }
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = previous;
        }
    }
}
