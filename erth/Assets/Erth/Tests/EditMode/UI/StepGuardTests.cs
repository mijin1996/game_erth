using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Erth.Tests.UI {
    public class StepGuardTests {
        [Test]
        public void 한_줄이_예외를_던져도_밖으로_나가지_않고_다음_줄이_돈다() {
            var guard = new StepGuard();
            int after = 0;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("나쁜 줄"));

            bool ok = guard.Run("나쁜 줄", () => throw new NullReferenceException());
            guard.Run("좋은 줄", () => after++);

            Assert.IsFalse(ok);
            Assert.AreEqual(1, after);
            Assert.IsTrue(guard.HasFailed("나쁜 줄"));
        }

        [Test]
        public void 같은_오류는_로그를_한_번만_남긴다() {
            var guard = new StepGuard();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("반복"));

            for (int i = 0; i < 5; i++) {
                guard.Run("반복", () => throw new InvalidOperationException());
            }

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void 정상인_줄은_true_이고_로그가_없다() {
            var guard = new StepGuard();

            Assert.IsTrue(guard.Run("정상", () => { }));
            Assert.IsFalse(guard.HasFailed("정상"));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
