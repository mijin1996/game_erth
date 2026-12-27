using System.Collections.Generic;
using Erth.EditorTools;
using NUnit.Framework;

namespace Erth.Tests.Setup {
    public class HudClickDiagnosisTests {
        private const string Button = "HudCanvas/Top/Mail";

        private static List<RayHit> Hits(params (string path, bool active, string kind)[] items) {
            var list = new List<RayHit>();
            foreach (var i in items) {
                list.Add(new RayHit(i.path, i.active, i.kind));
            }
            return list;
        }

        [Test]
        public void 맨_위가_버튼_자신이면_눌린다() {
            var hits = Hits((Button, true, "Image"), ("HudCanvas/Top", true, "Image"));

            Assert.IsTrue(HudClickDiagnosis.IsClickable(Button, hits));
            Assert.IsNull(HudClickDiagnosis.Blocker(Button, hits));
            StringAssert.Contains("눌림", HudClickDiagnosis.Describe("편지", Button, hits));
        }

        [Test]
        public void 맨_위가_버튼의_자식_그림이어도_눌린다() {
            var hits = Hits((Button + "/Envelope", true, "Image"), (Button, true, "Image"));

            Assert.IsTrue(HudClickDiagnosis.IsClickable(Button, hits));
        }

        [Test]
        public void 다른_패널이_맨_위면_가리는_것의_경로를_알려_준다() {
            var hits = Hits(("StoryCanvas/Story Book/Dim", true, "Image"), (Button, true, "Image"));

            Assert.IsFalse(HudClickDiagnosis.IsClickable(Button, hits));
            Assert.AreEqual("StoryCanvas/Story Book/Dim", HudClickDiagnosis.Blocker(Button, hits));
            StringAssert.Contains("가리는 것: StoryCanvas/Story Book/Dim", HudClickDiagnosis.Describe("편지", Button, hits));
        }

        [Test]
        public void 이름이_앞부분만_같은_다른_물체는_버튼으로_보지_않는다() {
            var hits = Hits((Button + "Ghost", true, "Image"));

            Assert.IsFalse(HudClickDiagnosis.IsClickable(Button, hits));
        }

        [Test]
        public void 아무것도_안_맞으면_눌리지_않고_이유를_적는다() {
            var hits = Hits();

            Assert.IsFalse(HudClickDiagnosis.IsClickable(Button, hits));
            Assert.AreEqual("", HudClickDiagnosis.Blocker(Button, hits));
            StringAssert.Contains("아무것도 맞지 않음", HudClickDiagnosis.Describe("편지", Button, hits));
        }

        [Test]
        public void 맞은_것은_위에서_세_개까지만_적는다() {
            var hits = Hits(("A", true, "Image"), ("B", false, "Text"), ("C", true, "RawImage"), ("D", true, "Image"));

            var text = HudClickDiagnosis.Describe("달력", Button, hits);

            StringAssert.Contains("3. C", text);
            StringAssert.DoesNotContain("4. D", text);
            StringAssert.Contains("B · 꺼짐 · Text", text);
        }

        [Test]
        public void 전체화면_패널_목록은_없으면_없다고_적는다() {
            StringAssert.Contains("없음", HudClickDiagnosis.DescribeFullScreen(new string[0]));
            StringAssert.Contains("2개", HudClickDiagnosis.DescribeFullScreen(new[] { "X", "Y" }));
        }
    }
}
