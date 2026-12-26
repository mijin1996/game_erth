using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    /// <summary>화면 밖에 펼쳐 둔 창(날짜 · 의뢰 · 목표)은 누른 아이콘 아래 왼쪽 정렬로 열리고 화면 안으로 보정된다.</summary>
    public class HudDockTests {
        private static readonly Rect Screen = Rect.MinMaxRect(-320f, -180f, 320f, 180f);
        private static readonly Vector2 Size = new Vector2(124f, 40f);

        [Test]
        public void 창은_아이콘_왼쪽_끝에_맞추고_아이콘_줄_바로_아래에서_열린다() {
            var icon = Rect.MinMaxRect(-300f, 140f, -276f, 164f);

            var at = Hud.DockedTopLeft(icon, 138f, Size, Screen, 6f);

            Assert.AreEqual(-300f, at.x, 0.001f);
            Assert.AreEqual(138f, at.y, 0.001f, "아이콘 줄 아래, 겹치지 않는다");
        }

        [Test]
        public void 왼쪽_가장자리를_넘으면_여백만큼_안쪽으로_보정한다() {
            var icon = Rect.MinMaxRect(-330f, 140f, -306f, 164f);

            var at = Hud.DockedTopLeft(icon, 138f, Size, Screen, 6f);

            Assert.AreEqual(-314f, at.x, 0.001f);
        }

        [Test]
        public void 오른쪽_가장자리를_넘으면_창이_화면_안에_들어오게_당긴다() {
            var icon = Rect.MinMaxRect(300f, 140f, 324f, 164f);

            var at = Hud.DockedTopLeft(icon, 138f, Size, Screen, 6f);

            Assert.AreEqual(320f - 6f - Size.x, at.x, 0.001f);
            Assert.LessOrEqual(at.x + Size.x, 320f - 6f + 0.001f);
        }

        [Test]
        public void 아래로_넘으면_화면_안으로_올린다() {
            var icon = Rect.MinMaxRect(-300f, -170f, -276f, -150f);

            var at = Hud.DockedTopLeft(icon, -172f, Size, Screen, 6f);

            Assert.GreaterOrEqual(at.y - Size.y, -180f + 6f - 0.001f);
        }
    }
}
