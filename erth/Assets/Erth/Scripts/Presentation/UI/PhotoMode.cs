using System;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Photo;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>화면 조작을 숨기고 마을을 PNG 로 남긴다. 게임은 멈춰 있다.</summary>
    public sealed class PhotoMode : MonoBehaviour {
        private const int PixelHeight = 180;   // 카메라 Size 5.625 × 2 × 16 = 도트 1칸이 1픽셀
        private const int PhotoFactor = 6;

        public IPhotoStore store;
        public Canvas canvas;
        public Button shotButton, cardButton, closeButton;
        public Text status;

        private Action onClose;

        public bool IsOpen { get; private set; }

        public int ClosedFrame { get; private set; } = -10;

        public void Build() {
            if (canvas != null) {
                return;
            }
            canvas = UiKit.MakeCanvas(transform, "PhotoCanvas", 130);
            CreateLayout(canvas.transform);
            shotButton.onClick.AddListener(TakePhoto);
            cardButton.onClick.AddListener(TakeCard);
            closeButton.onClick.AddListener(Close);
            if (Application.isPlaying) {
                UiKit.FitDevice(canvas);
                SafeAreaFitter.Fit(canvas);
            }
            canvas.gameObject.SetActive(false);
        }

        public void CreateLayout(Transform t) {
            var bottom = new Vector2(0.5f, 0f);
            var size = new Vector2(100f, 42f);
            shotButton = UiKit.MakeButton(t, "Shot", bottom, new Vector2(-108f, 10f), size, "찍기", null);
            cardButton = UiKit.MakeButton(t, "Card", bottom, new Vector2(0f, 10f), size, "마을 카드", null);
            closeButton = UiKit.MakeButton(t, "Close", bottom, new Vector2(108f, 10f), size, "X", null);
            status = UiKit.Label(t, "Status", bottom, new Vector2(0f, 56f), new Vector2(520f, 30f), 12, TextAnchor.MiddleCenter, UiKit.Paper);
            UiKit.SetOutline(status, true);
        }

        /// <summary>closed: 닫은 뒤 돌아갈 곳.</summary>
        public void Open(Action closed) {
            Build();
            onClose = closed;
            IsOpen = true;
            status.text = "";
            var g = Game.I;
            g.RequestPause(this);
            g.Hud.Show(false);
            g.TouchControls.Show(false);
            canvas.gameObject.SetActive(true);
            UiKit.Select(shotButton);
        }

        public void Close() {
            if (!IsOpen) {
                return;
            }
            IsOpen = false;
            ClosedFrame = Time.frameCount;
            canvas.gameObject.SetActive(false);
            var g = Game.I;
            g.Hud.Show(true);
            g.TouchControls.Show(true);
            g.ReleasePause(this);
            onClose?.Invoke();
        }

        private void TakePhoto() {
            var camera = Camera.main;
            if (camera == null) {
                return;
            }
            var picture = Shoot(camera, Mathf.RoundToInt(PixelHeight * camera.aspect), PixelHeight, PhotoFactor);
            Game.I.Sfx.Play(Erth.Fx.SoundBank.Shutter);
            Save("photo", picture);
        }

        private void TakeCard() {
            var camera = Camera.main;
            if (camera == null) {
                return;
            }
            var g = Game.I;
            var card = VillageCardService.Make(g.PlayerName, g.DayNight.Clock.Day, g.Village.VillageLevel, g.Village.Charm,
                g.Story.Gray, g.Village.Buildings, g.Data);
            var picture = Shoot(camera, VillageCardArt.PictureWidth, VillageCardArt.PictureHeight, 1);
            var image = VillageCardArt.Draw(card, picture);
            PhotoCapture.Release(picture);
            g.Sfx.Play(Erth.Fx.SoundBank.Shutter);
            Save("card", image);
        }

        // 머리 위 글자를 빼고, 카메라를 도트 칸에 맞춰 찍은 뒤 되돌린다
        private static Texture2D Shoot(Camera camera, int width, int height, int factor) {
            var names = FindObjectsByType<TextMesh>(FindObjectsInactive.Exclude);
            var shown = new bool[names.Length];
            for (int i = 0; i < names.Length; i++) {
                var renderer = names[i].GetComponent<MeshRenderer>();
                shown[i] = renderer.enabled;
                renderer.enabled = false;
            }
            var home = camera.transform.position;
            camera.transform.position = new Vector3(Mathf.Round(home.x / Map.Px) * Map.Px, Mathf.Round(home.y / Map.Px) * Map.Px, home.z);
            try {
                return PhotoCapture.Take(camera, width, height, factor);
            } finally {
                camera.transform.position = home;
                for (int i = 0; i < names.Length; i++) {
                    names[i].GetComponent<MeshRenderer>().enabled = shown[i];
                }
            }
        }

        private void Save(string kind, Texture2D picture) {
            var png = picture.EncodeToPNG();
            PhotoCapture.Release(picture);
            Report(store.Save(PhotoFile.Name(kind, DateTime.Now), png));
        }

        public void Report(Result<string, PhotoError> result) {
            status.text = result is Result<string, PhotoError>.Success saved
                ? "저장했어요 · " + saved.Data
                : "저장하지 못했어요 · 저장 공간과 권한을 확인해 주세요";
        }

        private void Update() {
            if (!IsOpen) {
                return;
            }
            var keyboard = Keyboard.current;
            bool close = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            foreach (var pad in Gamepad.all) {
                close |= pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            }
            if (close) {
                Close();
            }
        }
    }
}
