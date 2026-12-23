using Erth.Domain.Model;
using Erth.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Photo {
    /// <summary>마을 사진과 카드 글자를 한 장으로 그린다 (잠깐 만든 카메라 · 캔버스, 그린 뒤 지운다).</summary>
    public static class VillageCardArt {
        public const int PictureWidth = 320, PictureHeight = 180;
        private const int Width = 344, Height = 248, Factor = 4;
        private const int UiLayer = 5;
        private const float FarAway = 5000f;   // 게임 세상이 비치지 않는 자리

        public static string Stats(VillageCard card) {
            return $"{card.Day}일째 · 마을 Lv{card.VillageLevel} · 건물 {card.BuildingCount} · 꾸미기 {card.DecoCount}\n"
                + $"매력 {card.Charm} · 되찾은 색 {card.ColorPercent}%";
        }

        public static Texture2D Draw(VillageCard card, Texture picture) {
            var cameraObject = new GameObject("CardCamera");
            var canvasObject = new GameObject("CardCanvas", typeof(RectTransform));
            try {
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = Height / 2f;
                camera.aspect = (float)Width / Height;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = UiKit.Panel;
                camera.cullingMask = 1 << UiLayer;
                cameraObject.transform.position = new Vector3(FarAway, FarAway, -10f);

                var canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var root = (RectTransform)canvasObject.transform;
                root.sizeDelta = new Vector2(Width, Height);
                root.position = new Vector3(FarAway, FarAway, 0f);
                Layout(root, card, picture);
                foreach (var t in canvasObject.GetComponentsInChildren<Transform>(true)) {
                    t.gameObject.layer = UiLayer;
                }
                Canvas.ForceUpdateCanvases();
                return PhotoCapture.Take(camera, Width, Height, Factor);
            } finally {
                PhotoCapture.Release(canvasObject);
                PhotoCapture.Release(cameraObject);
            }
        }

        private static void Layout(RectTransform root, VillageCard card, Texture picture) {
            var top = new Vector2(0.5f, 1f);
            UiKit.Label(root, "Title", top, new Vector2(0f, -6f), new Vector2(Width, 26f), 24, TextAnchor.MiddleCenter, UiKit.Gold, card.Title);
            var image = UiKit.Area(root, "Picture", top, new Vector2(0f, -34f), new Vector2(PictureWidth, PictureHeight)).gameObject.AddComponent<RawImage>();
            image.texture = picture;
            UiKit.Label(root, "Stats", new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(Width, 28f), 12, TextAnchor.MiddleCenter, UiKit.Paper, Stats(card));
        }
    }
}
