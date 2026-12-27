using System.Reflection;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    // 씬에 저장된 재능 버튼은 공개 필드라 살아 있지만, 비공개 아이콘 필드는 저장되지 않는다
    public class TalentButtonSceneTests {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private static Overlays MakeMenusWithSavedTalentButton(bool keepIconChild) {
            var go = new GameObject("menus");
            var menus = go.AddComponent<Overlays>();
            menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            var iconField = typeof(Overlays).GetField("talentIcon", Private);
            if (!keepIconChild) {
                var icon = menus.talentButton.transform.Find(Overlays.TalentIconName);
                if (icon != null) {
                    Object.DestroyImmediate(icon.gameObject);
                }
            }
            iconField.SetValue(menus, null);   // 씬을 다시 열면 비공개 필드는 비어 있다
            return menus;
        }

        private static Image IconField(Overlays menus) {
            return (Image)typeof(Overlays).GetField("talentIcon", Private).GetValue(menus);
        }

        [Test]
        public void 씬에_재능_버튼만_있고_아이콘_칸이_없어도_보충한다() {
            var menus = MakeMenusWithSavedTalentButton(false);
            try {
                menus.EnsureTalentButton();
                Assert.IsNotNull(IconField(menus), "아이콘 칸을 다시 만든다 (일시정지 창을 열 때 예외로 멈추면 안 된다)");
                Assert.IsNotNull(menus.talentButton.transform.Find(Overlays.TalentIconName));
            } finally {
                Object.DestroyImmediate(menus.gameObject);
            }
        }

        [Test]
        public void 씬에_아이콘_칸이_이미_있으면_새로_만들지_않고_이어_쓴다() {
            var menus = MakeMenusWithSavedTalentButton(true);
            try {
                var saved = menus.talentButton.transform.Find(Overlays.TalentIconName);
                Assert.IsNotNull(saved);
                menus.EnsureTalentButton();
                Assert.AreSame(saved.GetComponent<Image>(), IconField(menus));
                int count = 0;
                foreach (Transform child in menus.talentButton.transform) {
                    if (child.name == Overlays.TalentIconName) {
                        count++;
                    }
                }
                Assert.AreEqual(1, count, "같은 이름의 아이콘 칸이 둘이 되지 않는다");
            } finally {
                Object.DestroyImmediate(menus.gameObject);
            }
        }
    }
}
