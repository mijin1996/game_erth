using System;
using System.IO;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Photo;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Erth.Tests.Photo {
    public class PhotoTests {
        private static GameConfig config;

        private static PlacedBuilding Placed(BuildingSpec spec, int level) {
            return new PlacedBuilding(spec.Id, 0, 0, level, spec.MaxLevel);
        }

        [SetUp]
        public void LoadConfig() {
            config = TestConfig.Load();
        }

        [Test]
        public void 카드는_건물과_꾸미기를_따로_센다() {
            var house = config.Buildings.First(b => !b.IsDeco);
            var deco = config.Buildings.First(b => b.IsDeco);
            var buildings = new[] { Placed(house, 2), Placed(deco, 1), Placed(deco, 1) };

            var card = VillageCardService.Make("지니", 3, 2, 5, 0.25f, buildings, config);

            Assert.AreEqual(new VillageCard("지니의 마을", 3, 2, 1, 2, 5, 75), card);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void 이름이_없으면_우리_마을이다(string name) {
            var card = VillageCardService.Make(name, 1, 0, 0, 1f, new PlacedBuilding[0], config);

            Assert.AreEqual("우리 마을", card.Title);
            Assert.AreEqual(0, card.BuildingCount);
            Assert.AreEqual(0, card.ColorPercent);
        }

        [Test]
        public void 되찾은_색은_0에서_100_사이다() {
            Assert.AreEqual(100, VillageCardService.Make("a", 1, 0, 0, -0.5f, new PlacedBuilding[0], config).ColorPercent);
            Assert.AreEqual(0, VillageCardService.Make("a", 1, 0, 0, 1.5f, new PlacedBuilding[0], config).ColorPercent);
        }

        [Test]
        public void 파일_이름은_종류와_시각이다() {
            Assert.AreEqual("erth-photo-20261224-053007-042.png", PhotoFile.Name("photo", new DateTime(2026, 12, 24, 5, 30, 7, 42)));
        }

        [Test]
        public void PC는_사진_폴더에_모바일은_앱_폴더에_저장한다() {
            Assert.AreEqual(Path.Combine("pics", "erth"), PhotoFile.Folder(false, "app", "pics"));
            Assert.AreEqual(Path.Combine("app", "photos"), PhotoFile.Folder(true, "app", "pics"));
            Assert.AreEqual(Path.Combine("app", "photos"), PhotoFile.Folder(false, "app", ""));
        }

        [Test]
        public void 확대는_도트를_그대로_복사한다() {
            Color32 red = new Color32(255, 0, 0, 255), blue = new Color32(0, 0, 255, 255);

            var big = PixelScale.Upscale(new[] { red, blue }, 2, 1, 2);

            CollectionAssert.AreEqual(new[] { red, red, blue, blue, red, red, blue, blue }, big);
        }

        [Test]
        public void 저장하면_파일_경로를_돌려준다() {
            var folder = Path.Combine(Path.GetTempPath(), "erth-photo-test-" + Guid.NewGuid().ToString("N"));
            try {
                var result = new FilePhotoStore(folder).Save("a.png", new byte[] { 1, 2 });

                var saved = result as Result<string, PhotoError>.Success;
                Assert.IsNotNull(saved);
                CollectionAssert.AreEqual(new byte[] { 1, 2 }, File.ReadAllBytes(saved.Data));
            } finally {
                if (Directory.Exists(folder)) {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void 쓸_수_없으면_실패를_값으로_돌려준다() {
            var file = Path.GetTempFileName();   // 폴더 자리에 파일이 있어 만들 수 없다
            try {
                var result = new FilePhotoStore(file).Save("a.png", new byte[] { 1 });

                Assert.IsInstanceOf<Result<string, PhotoError>.Failure>(result);
            } finally {
                File.Delete(file);
            }
        }
    }
}

namespace Erth.Tests.Photo {
    public class PhotoScreenTests {
        [Test]
        public void 캡처는_정수배로_커진_그림이다() {
            var go = new GameObject("camera");
            Texture2D picture = null;
            try {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.red;

                picture = PhotoCapture.Take(camera, 32, 18, 3);

                Assert.AreEqual(96, picture.width);
                Assert.AreEqual(54, picture.height);
                Assert.Greater(picture.GetPixel(48, 27).r, 0.9f);
            } finally {
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 카드는_사진과_글자를_한_장에_담는다() {
            var card = new VillageCard("지니의 마을", 3, 4, 3, 2, 5, 40);
            var source = new Texture2D(VillageCardArt.PictureWidth, VillageCardArt.PictureHeight, TextureFormat.RGBA32, false);
            var green = Enumerable.Repeat(new Color32(0, 255, 0, 255), source.width * source.height).ToArray();
            source.SetPixels32(green);
            source.Apply();
            Texture2D image = null;
            try {
                image = VillageCardArt.Draw(card, source);

                Assert.AreEqual(1376, image.width);
                Assert.AreEqual(992, image.height);
                Assert.Greater(image.GetPixel(688, 496).g, 0.9f, "가운데는 마을 사진");
                StringAssert.Contains("건물 3", VillageCardArt.Stats(card));
            } finally {
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void 사진_모드_버튼은_터치하기_충분하고_저장_결과를_알려_준다() {
            var go = new GameObject("photo");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var mode = go.AddComponent<PhotoMode>();
                mode.CreateLayout(canvas.transform);

                foreach (var b in new[] { mode.shotButton, mode.cardButton, mode.closeButton }) {
                    Assert.GreaterOrEqual(((RectTransform)b.transform).sizeDelta.y, 42f, b.name);
                }
                mode.Report(Result<string, PhotoError>.Fail(PhotoError.CannotWrite));
                StringAssert.Contains("저장하지 못했어요", mode.status.text);
                mode.Report(Result<string, PhotoError>.Ok("a.png"));
                StringAssert.Contains("a.png", mode.status.text);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
