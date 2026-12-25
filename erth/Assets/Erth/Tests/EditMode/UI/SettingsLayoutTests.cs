using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class SettingsLayoutTests {
        [Test]
        public void 설정_줄은_기준_화면_안에서_세로로_고르게_나뉘고_겹치지_않는다() {
            var rows = SettingsLayout.Rows();
            float half = SettingsLayout.RowHeight * 0.5f;

            Assert.AreEqual(SettingsLayout.RowCount, rows.Length);
            for (int i = 0; i < rows.Length; i++) {
                Assert.LessOrEqual(rows[i] + half, PauseLayout.HalfHeight - SettingsLayout.HeadingSpace);
                Assert.GreaterOrEqual(rows[i] - half, -PauseLayout.HalfHeight);
                if (i > 0) {
                    Assert.AreEqual(SettingsLayout.RowHeight + SettingsLayout.RowGap, rows[i - 1] - rows[i], 0.001f);
                }
            }
            Assert.LessOrEqual(SettingsLayout.RowWidth, PauseLayout.HalfWidth * 2f);
        }

        [TestCase(0f, 0)]
        [TestCase(0.7f, 7)]
        [TestCase(1f, 10)]
        [TestCase(1.4f, 10)]
        [TestCase(-0.2f, 0)]
        [TestCase(0.04f, 0)]
        [TestCase(0.06f, 1)]
        public void 음량은_열_칸_중_몇_칸이_찼는지로_바뀐다(float value, int filled) {
            Assert.AreEqual(filled, SettingsLayout.FilledPips(value));
        }

        [Test]
        public void 칸_안의_조각은_줄_폭_안에_들어간다() {
            float left = SettingsLayout.NameX - SettingsLayout.NameWidth * 0.5f;
            float right = SettingsLayout.PercentX + SettingsLayout.PercentWidth * 0.5f;

            Assert.GreaterOrEqual(left, -SettingsLayout.RowWidth * 0.5f);
            Assert.LessOrEqual(right, SettingsLayout.RowWidth * 0.5f);
            Assert.Less(SettingsLayout.NameX + SettingsLayout.NameWidth * 0.5f, SettingsLayout.DownX - SettingsLayout.StepSize * 0.5f);
            Assert.Less(SettingsLayout.UpX + SettingsLayout.StepSize * 0.5f, SettingsLayout.PercentX - SettingsLayout.PercentWidth * 0.5f);
        }
    }
}
