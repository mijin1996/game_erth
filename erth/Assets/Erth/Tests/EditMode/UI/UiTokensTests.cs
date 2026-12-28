using System.IO;
using System.Text.RegularExpressions;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    /// <summary>글자 크기 · 카드 색 토큰: 네 단계만 쓰고, 도감 카드 규격을 한 곳에서 가져온다.</summary>
    public class UiTokensTests {
        [Test]
        public void 글자_크기는_네_단계이고_위로_갈수록_크다() {
            Assert.AreEqual(4, UiType.All.Length);
            Assert.Greater(UiType.Title, UiType.Name);
            Assert.Greater(UiType.Name, UiType.Body);
            Assert.Greater(UiType.Body, UiType.Caption);
            Assert.GreaterOrEqual(UiType.Caption, 9, "9보다 작은 글자는 읽기 어렵다");
        }

        [Test]
        public void 눈금_막대는_값을_눈금_칸_수로_바꾸고_범위_밖은_끝으로_붙인다() {
            Assert.AreEqual(0, UiCard.FilledCells(0f, 10));
            Assert.AreEqual(5, UiCard.FilledCells(0.5f, 10));
            Assert.AreEqual(10, UiCard.FilledCells(1f, 10));
            Assert.AreEqual(0, UiCard.FilledCells(-1f, 10));
            Assert.AreEqual(10, UiCard.FilledCells(3f, 10));
        }

        [Test]
        public void 눈금_색은_찬_칸만_밝다() {
            Assert.AreEqual(UiCard.BarOn, UiCard.CellColor(1, 2));
            Assert.AreEqual(UiCard.BackDim, UiCard.CellColor(2, 2));
        }

        [Test]
        public void 도감_카드가_쓰는_파일에는_카드_바탕색_복사본이_없다() {
            var dir = Path.Combine(Application.dataPath, "Erth/Scripts/Presentation/UI");
            var copy = new Regex(@"new Color\(0\.17f, 0\.19f, 0\.31f");
            foreach (var file in Directory.GetFiles(dir, "*.cs")) {
                if (Path.GetFileName(file) == "UiCard.cs") {
                    continue;
                }
                Assert.IsFalse(copy.IsMatch(File.ReadAllText(file)), Path.GetFileName(file) + " 에 카드 바탕색을 복사해 두었다 — UiCard.Back 을 쓴다");
            }
        }
    }
}
