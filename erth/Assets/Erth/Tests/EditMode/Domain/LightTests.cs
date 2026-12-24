using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class LightTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly LightSpec Spec = Config.Light;
        private static readonly RegionSpec Dark = Config.Regions.Find("festival");
        private static readonly RegionSpec Bright = Config.Regions.Find("market");

        private static LanternState Lit(params (float x, float y)[] at) {
            var state = LanternState.None;
            foreach (var (x, y) in at) {
                state = state.With(new Lantern(Dark.Id, new GridPoint(x, y)));
            }
            return state;
        }

        [Test]
        public void 등불_반지름_안은_안전하고_밖은_아니다() {
            var state = Lit((10f, 10f));

            Assert.IsTrue(LightService.IsSafe(Spec, state, Dark.Id, 10f, 10f));
            Assert.IsTrue(LightService.IsSafe(Spec, state, Dark.Id, 10f + Spec.LanternRadius - 0.1f, 10f));
            Assert.IsFalse(LightService.IsSafe(Spec, state, Dark.Id, 10f + Spec.LanternRadius + 0.1f, 10f));
        }

        [Test]
        public void 다른_지역의_등불은_안전하게_하지_않는다() {
            var state = LanternState.None.With(new Lantern("market", new GridPoint(10f, 10f)));

            Assert.IsFalse(LightService.IsSafe(Spec, state, Dark.Id, 10f, 10f));
        }

        [Test]
        public void 등불을_켜면_그_자리가_남는다() {
            var result = LightService.Light(Dark, Spec, LanternState.None, new GridPoint(10f, 10f));

            var ok = result as Result<LanternState, LightError>.Success;
            Assert.IsNotNull(ok);
            Assert.AreEqual(1, ok.Data.Lanterns.Count);
            Assert.AreEqual(1, ok.Data.CountIn(Dark.Id));
            Assert.AreEqual(0, ok.Data.CountIn("market"));
        }

        [Test]
        public void 어둡지_않은_지역에서는_켤_수_없다() {
            var result = LightService.Light(Bright, Spec, LanternState.None, new GridPoint(10f, 10f));

            Assert.AreEqual(LightError.NotDark, ((Result<LanternState, LightError>.Failure)result).Error);
        }

        [Test]
        public void 켠_등불_가까이에는_또_켤_수_없고_경계에서는_켤_수_있다() {
            var state = Lit((10f, 10f));

            var near = LightService.Light(Dark, Spec, state, new GridPoint(10f + Spec.MinGap - 0.1f, 10f));
            var edge = LightService.Light(Dark, Spec, state, new GridPoint(10f + Spec.MinGap, 10f));

            Assert.AreEqual(LightError.TooClose, ((Result<LanternState, LightError>.Failure)near).Error);
            Assert.IsTrue(edge.IsSuccess);
        }

        [Test]
        public void 한_지역_최대_개수를_넘기면_못_켠다() {
            var state = LanternState.None;
            for (int i = 0; i < Spec.MaxPerRegion; i++) {
                state = ((Result<LanternState, LightError>.Success)LightService.Light(Dark, Spec, state, new GridPoint(2f + i * Spec.MinGap, 5f))).Data;
            }

            var over = LightService.Light(Dark, Spec, state, new GridPoint(2f, 25f));

            Assert.AreEqual(Spec.MaxPerRegion, state.CountIn(Dark.Id));
            Assert.AreEqual(LightError.TooMany, ((Result<LanternState, LightError>.Failure)over).Error);
        }

        [Test]
        public void 어둡기는_등불_가운데가_0이고_반지름_밖이_1이다() {
            var state = Lit((10f, 10f));

            Assert.AreEqual(0f, LightService.Darkness(Spec, state, Dark.Id, 10f, 10f, null), 0.001f);
            Assert.AreEqual(1f, LightService.Darkness(Spec, state, Dark.Id, 10f + Spec.LanternRadius, 10f, null), 0.001f);
            Assert.AreEqual(1f, LightService.Darkness(Spec, state, Dark.Id, 40f, 10f, null), 0.001f);
            float mid = LightService.Darkness(Spec, state, Dark.Id, 10f + Spec.LanternRadius * 0.8f, 10f, null);
            Assert.Greater(mid, 0f);
            Assert.Less(mid, 1f);
        }

        [Test]
        public void 주인공_곁의_작은_빛은_보이게_하지만_안전하지_않다() {
            var heroes = new[] { new GridPoint(30f, 10f) };

            float at = LightService.Darkness(Spec, LanternState.None, Dark.Id, 30f, 10f, heroes);
            float far = LightService.Darkness(Spec, LanternState.None, Dark.Id, 30f + Spec.HeroRadius + 1f, 10f, heroes);

            Assert.Less(at, 1f);
            Assert.Greater(at, 0f, "등불만큼 환하지 않다");
            Assert.AreEqual(1f, far, 0.001f);
            Assert.IsFalse(LightService.IsSafe(Spec, LanternState.None, Dark.Id, 30f, 10f));
        }

        [Test]
        public void 등불_빛은_주인공_빛보다_환하다() {
            var heroes = new[] { new GridPoint(10f, 10f) };

            float both = LightService.Darkness(Spec, Lit((10f, 10f)), Dark.Id, 10f, 10f, heroes);

            Assert.AreEqual(0f, both, 0.001f);
        }

        [Test]
        public void 불빛_안에서만_체력이_차고_괴물이_나오지_않는다() {
            var state = Lit((10f, 10f));

            Assert.IsTrue(LightService.IsSpawnBlocked(Spec, state, Dark.Id, 12f, 10f));
            Assert.IsFalse(LightService.IsSpawnBlocked(Spec, state, Dark.Id, 30f, 10f));
        }

        [Test]
        public void 실패_알림은_이유를_말한다() {
            foreach (LightError e in System.Enum.GetValues(typeof(LightError))) {
                Assert.IsNotEmpty(LightService.Notice(e));
            }
        }

        [Test]
        public void 데이터의_등불_수치는_이치에_맞는다() {
            Assert.Greater(Spec.LanternRadius, Spec.HeroRadius);
            Assert.Greater(Spec.MinGap, 0f);
            Assert.Less(Spec.MinGap, Spec.LanternRadius * 2f, "이웃 등불 빛이 이어지게");
            Assert.Greater(Spec.MaxPerRegion, 0);
        }
    }
}
