using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests {
    public sealed class ZoneTests {
        private static readonly ZoneSpec Thicket = new ZoneSpec("thicket", "덤불", ZoneGoal.Kill, 10, 19, 17, 27, 27, 20);
        private static readonly ZoneSpec Ruins = new ZoneSpec("ruins", "폐허", ZoneGoal.Elite, 1, 21, 3, 29, 11, 20);
        private static readonly ZoneSpec Spring = new ZoneSpec("spring", "샘", ZoneGoal.Spring, 60, 29, 17, 36, 25, 20);
        private static readonly ZoneSpec[] Specs = { Thicket, Ruins, Spring };
        private static readonly ZoneState Opened = ZoneState.None.With(new ZoneProgress("thicket", 10, true));

        [Test]
        public void 첫_구역만_열려_있고_끝내면_나머지가_열린다() {
            Assert.IsTrue(ZoneService.IsOpen(Specs, ZoneState.None, "thicket"));
            Assert.IsFalse(ZoneService.IsOpen(Specs, ZoneState.None, "ruins"));
            Assert.IsTrue(ZoneService.IsOpen(Specs, Opened, "spring"));
        }

        [Test]
        public void 칸_좌표로_구역을_찾는다() {
            Assert.AreEqual("thicket", ZoneService.At(Specs, 19f, 17f).Id);
            Assert.IsNull(ZoneService.At(Specs, 18.9f, 17f));
        }

        [Test]
        public void 열_마리째에_끝나고_한_번만_끝난다() {
            var nine = ZoneState.None.With(new ZoneProgress("thicket", 9));

            var tenth = ZoneService.Kill(Specs, nine, Thicket, false);
            var more = ZoneService.Kill(Specs, tenth.State, Thicket, false);

            Assert.IsTrue(tenth.IsJustDone);
            Assert.IsFalse(tenth.IsAllDone);
            Assert.IsFalse(more.IsJustDone);
            Assert.AreEqual(10f, more.State.Of("thicket").Value);
        }

        [Test]
        public void 폐허는_엘리트만_세고_닫힌_구역은_세지_않는다() {
            Assert.IsFalse(ZoneService.Kill(Specs, Opened, Ruins, false).IsJustDone);
            Assert.IsTrue(ZoneService.Kill(Specs, Opened, Ruins, true).IsJustDone);
            Assert.IsFalse(ZoneService.Kill(Specs, ZoneState.None, Ruins, true).IsJustDone);
        }

        [Test]
        public void 샘은_육십_초를_채우면_끝나고_쓰러지면_처음부터다() {
            var almost = ZoneService.Hold(Specs, Opened, Spring, 59f);
            var done = ZoneService.Hold(Specs, almost.State, Spring, 1f);

            Assert.IsFalse(almost.IsJustDone);
            Assert.IsTrue(done.IsJustDone);
            Assert.AreEqual(0f, ZoneService.ResetSpring(Specs, almost.State).Of("spring").Value);
            Assert.AreEqual(60f, ZoneService.ResetSpring(Specs, done.State).Of("spring").Value);
        }

        [Test]
        public void 샘의_괴물은_시작과_이십_사십_초에_온다() {
            Assert.IsTrue(ZoneService.IsWaveDue(Spring, 0f, 0.1f));
            Assert.IsFalse(ZoneService.IsWaveDue(Spring, 19f, 19.9f));
            Assert.IsTrue(ZoneService.IsWaveDue(Spring, 19.9f, 20f));
            Assert.IsTrue(ZoneService.IsWaveDue(Spring, 39.9f, 40.1f));
            Assert.IsFalse(ZoneService.IsWaveDue(Spring, 59.9f, 60f));
        }

        [Test]
        public void 세_곳을_끝내면_모두_끝이고_닫힌_이름은_숨긴다() {
            var two = Opened.With(new ZoneProgress("ruins", 1, true));
            var last = ZoneService.Hold(Specs, two, Spring, 60f);

            Assert.IsTrue(last.IsAllDone);
            Assert.AreEqual("구역  덤불 0/10 · 잠긴 곳 · 잠긴 곳", ZoneService.Summary(Specs, ZoneState.None));
            Assert.AreEqual("괴물 4/10", ZoneService.Label(Thicket, 4f));
        }

        [Test]
        public void 데이터의_구역은_숲_안에_있고_겹치지_않는다() {
            var config = TestConfig.Load();
            var zones = config.Zones.List;

            Assert.AreEqual(3, zones.Count);
            foreach (var z in zones) {
                Assert.Greater(z.X0, config.World.Village.X1);
                Assert.Less(z.X1, config.World.GateX);
                foreach (var other in zones) {
                    bool apart = z.X1 <= other.X0 || other.X1 <= z.X0 || z.Y1 <= other.Y0 || other.Y1 <= z.Y0;
                    Assert.IsTrue(z == other || apart, z.Id + " " + other.Id);
                }
            }
            Assert.IsNotNull(config.Zones.Reward);
        }
    }
}
