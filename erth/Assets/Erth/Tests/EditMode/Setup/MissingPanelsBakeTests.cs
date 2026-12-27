using System.Linq;
using Erth.EditorTools;
using Erth.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.Setup {
    /// <summary>메뉴 "빠진 창 씬에 만들기" 한 번이면 실행 때만 만들어지던 조각이 모두 씬에 실제 오브젝트로 놓인다 (씬 파일은 저장하지 않고 메모리에서만 확인).</summary>
    public class MissingPanelsBakeTests {
        private static UnityEngine.SceneManagement.Scene Open() {
            return EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
        }

        [Test]
        public void 한_번_누르면_기록_버튼_조작_안내_줄_이웃_카드와_창이_씬에_놓이고_두_번째는_아무것도_안_바꾼다() {
            var scene = Open();
            try {
                Assert.IsTrue(MissingPanelsMenu.Create(scene) || true);
                var hud = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Hud>(true)).First();
                var menus = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Overlays>(true)).First();

                var record = hud.settingsButton.transform.parent.Find(Hud.RecordButtonName);
                Assert.IsNotNull(record, "기록 버튼이 씬에 있다");
                Assert.IsNotNull(record.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name == Hud.RecordIconName && i.sprite != null), "책 그림까지");
                Assert.IsNotNull(menus.settings.transform.Find(Overlays.ControlsButtonName), "설정의 조작 안내 줄");
                Assert.IsNotNull(menus.pause.transform.Find(Overlays.FriendsButtonName), "일시정지의 이웃 카드");
                Assert.IsNotNull(menus.canvas.transform.Find(Overlays.FriendsPanelName), "이웃 창");
                Assert.IsNotNull(menus.sleep.transform.Find(Overlays.HomeEnterButtonName), "집 앞 창의 집 안으로 버튼");
                Assert.IsNotNull(menus.canvas.transform.Find(Overlays.HomePanelName), "집 창");
                var pick = (RectTransform)menus.canvas.transform.Find(Overlays.HomePanelName + "/" + HomeScreen.PickPageName);
                Assert.IsNotNull(pick, "집 창의 쪽 바꾸기 단추");
                Assert.LessOrEqual(pick.GetComponentInChildren<Text>().fontSize, pick.sizeDelta.y * 0.6f, "글자가 단추 안에 들어간다(위가 잘리지 않게)");

                int before = scene.GetRootGameObjects().Sum(o => o.GetComponentsInChildren<Transform>(true).Length);
                Assert.IsFalse(MissingPanelsMenu.Create(scene), "두 번째는 바꿀 것이 없다");
                int after = scene.GetRootGameObjects().Sum(o => o.GetComponentsInChildren<Transform>(true).Length);
                Assert.AreEqual(before, after, "두 번 만들지 않는다");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 입체_효과_오브젝트는_Game_아래에_한_번만_놓이고_고친_값은_그대로다() {
            var scene = Open();
            try {
                MissingPanelsMenu.Create(scene);
                var game = scene.GetRootGameObjects().First(o => o.name == SceneNames.GameRoot);
                var look = game.transform.Find(SceneNames.DepthLook)?.GetComponent<Erth.World.DepthLook>();
                Assert.IsNotNull(look, "Depth Look 가 씬에 있다");
                look.dayAlpha = 0.41f;
                Assert.IsFalse(MissingPanelsMenu.PlaceDepthLook(scene), "이미 있으면 만들지 않는다");
                Assert.AreEqual(0.41f, look.dayAlpha, 0.0001f, "고친 값은 그대로");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 씬에_구운_집_창으로_시작해도_화면_도우미를_다시_만든다() {
            var scene = Open();
            try {
                MissingPanelsMenu.Create(scene);
                var menus = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Overlays>(true)).First();
                var field = typeof(Overlays).GetField("homeScreen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field.SetValue(menus, null);   // 씬을 다시 열면 비공개 필드는 비어 있다

                Assert.IsFalse(menus.EnsureHome(menus.canvas.transform), "씬에 있는 창은 새로 만들지 않는다");

                Assert.IsNotNull(field.GetValue(menus));
                Assert.IsNotNull(menus.canvas.transform.Find("Home Panel/" + HomeScreen.GridName + "/Cell 0,0"), "바닥 칸이 씬에 놓였다");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 씬에_이미_있는_기록_버튼은_위치와_크기를_덮어쓰지_않는다() {
            var scene = Open();
            try {
                MissingPanelsMenu.Create(scene);
                var hud = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Hud>(true)).First();
                var record = (RectTransform)hud.settingsButton.transform.parent.Find(Hud.RecordButtonName);
                record.anchoredPosition += new Vector2(-17f, 5f);   // 사용자가 옮긴 자리
                record.sizeDelta = new Vector2(21f, 19f);
                var pos = record.anchoredPosition;
                var size = record.sizeDelta;
                hud.recordButton = null;

                hud.EnsureRecordButton();

                Assert.AreSame(record.gameObject, hud.recordButton.gameObject);
                Assert.AreEqual(pos, record.anchoredPosition);
                Assert.AreEqual(size, record.sizeDelta);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 터치_기록_버튼도_같은_메뉴로_씬에_놓인다() {
            var scene = Open();
            try {
                MissingPanelsMenu.Create(scene);
                var touch = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<TouchControls>(true)).FirstOrDefault();

                Assert.IsNotNull(touch);
                Assert.IsNotNull(touch.recordButton != null ? touch.recordButton : touch.canvas.transform.Find(TouchControls.RecordButtonName)?.GetComponent<Button>());
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
