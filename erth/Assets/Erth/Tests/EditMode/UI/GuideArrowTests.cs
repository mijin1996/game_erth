using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class GuideArrowTests {
        [Test]
        public void 화면_안이면_가장자리가_아니라_안쪽으로_본다() {
            var spot = FirstMinutesHud.Place(new Vector3(0.5f, 0.6f, 1f));

            Assert.IsTrue(spot.inside);
        }

        [Test]
        public void 화면_밖_오른쪽이면_오른쪽_가장자리_선에_서서_오른쪽을_가리킨다() {
            var spot = FirstMinutesHud.Place(new Vector3(1.4f, 0.5f, 1f));

            Assert.IsFalse(spot.inside);
            Assert.AreEqual(1f - FirstMinutesHud.EdgeInsetRatio, spot.anchor.x, 0.001f);
            Assert.AreEqual(0.5f, spot.anchor.y, 0.001f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(spot.rotation, 90f), 0.001f, "오른쪽을 가리킨다 (아래 향한 그림을 돌린 각)");
        }

        [Test]
        public void 화면_밖_화살표는_화면_가운데에서_대상으로_뻗은_선_위에_선다() {
            var view = new Vector3(-0.3f, 0.9f, 1f);
            var spot = FirstMinutesHud.Place(view);

            var toTarget = new Vector2(view.x - 0.5f, view.y - 0.5f).normalized;
            var toAnchor = (spot.anchor - new Vector2(0.5f, 0.5f)).normalized;
            Assert.AreEqual(toTarget.x, toAnchor.x, 0.001f);
            Assert.AreEqual(toTarget.y, toAnchor.y, 0.001f);
        }

        [Test]
        public void 화면_안_화살표는_그려지는_순서가_아래쪽_캐릭터보다_뒤다() {
            int arrowOrder = FirstMinutesHud.WorldOrder(3.0f);   // 머리 위 높은 자리
            int characterOrder = -Mathf.RoundToInt(2.0f * 100f); // 발 아래 YSort 순서

            Assert.Less(arrowOrder, characterOrder, "높은 자리 화살표가 더 낮은 발 자리 캐릭터 뒤");
        }

        [Test]
        public void 대상이_화면_안_가장자리_띠에_있어도_가장자리_화살표로_겹치지_않는다() {
            var spot = FirstMinutesHud.Place(new Vector3(0.03f, 0.04f, 1f));

            Assert.IsTrue(spot.inside, "화면에 보이면 머리 위 화살표 — 7% 선에 서서 대상을 덮지 않는다");
        }

        [Test]
        public void 화면_밖_화살표는_대상에서_가장자리_띠_폭만큼_떨어져_선다() {
            var view = new Vector3(-0.02f, 0.5f, 1f);
            var spot = FirstMinutesHud.Place(view);

            Assert.IsFalse(spot.inside);
            Assert.GreaterOrEqual(Mathf.Abs(spot.anchor.x - view.x), FirstMinutesHud.EdgeInsetRatio);
        }
    }
}
