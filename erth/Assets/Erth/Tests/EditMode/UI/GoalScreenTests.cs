using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class GoalScreenTests {
        private static BranchSpec Farm() {
            return new BranchSpec(BranchId.Farm, "농사", new List<BranchGoal> {
                new BranchGoal(GoalType.Harvest, "", 3, 10, "작물 수확"),
                new BranchGoal(GoalType.Harvest, "", 5, 20, "작물 더 수확")
            });
        }

        private static Button MakeRow(Transform parent, string name, Vector2 pos, Vector2 size, string text) {
            return UiKit.MakeButton(parent, name, new Vector2(0.5f, 0.5f), pos, size, text, null, false);
        }

        private static IReadOnlyList<BranchSpec> Specs() {
            return new[] {
                Farm(),
                new BranchSpec(BranchId.Battle, "전투", new List<BranchGoal> { new BranchGoal(GoalType.Purify, "", 4, 10, "몬스터 처치") }),
                new BranchSpec(BranchId.Trade, "장사", new List<BranchGoal> { new BranchGoal(GoalType.Sell, "", 2, 10, "물건 팔기") })
            };
        }

        [Test]
        public void 고른_갈래의_줄은_체크가_붙고_지금_목표와_진행이_보인다() {
            var state = BranchState.None.Select(BranchId.Farm).With(BranchId.Farm, new BranchProgress(0, 2));

            var row = GoalScreen.RowOf(Farm(), state, id => 0);

            Assert.AreEqual("농사  ✓", row.Title);
            Assert.AreEqual("작물 수확 2/3", row.Line);
            Assert.AreEqual(2f / 3f, row.Ratio, 0.001f);
            Assert.IsTrue(row.IsSelected);
        }

        [Test]
        public void 고르지_않은_갈래도_자기_진행을_보여_주고_체크는_없다() {
            var state = BranchState.None.Select(BranchId.Battle).With(BranchId.Farm, new BranchProgress(1, 1));

            var row = GoalScreen.RowOf(Farm(), state, id => 0);

            Assert.AreEqual("농사", row.Title);
            Assert.AreEqual("작물 더 수확 1/5", row.Line);
            Assert.IsFalse(row.IsSelected);
        }

        [Test]
        public void 목표를_다_끝낸_갈래는_모두_끝냈어요_가득_찬_막대다() {
            var state = BranchState.None.With(BranchId.Farm, new BranchProgress(2, 0));

            var row = GoalScreen.RowOf(Farm(), state, id => 0);

            Assert.AreEqual("모두 끝냈어요", row.Line);
            Assert.AreEqual(1f, row.Ratio);
        }

        [Test]
        public void 목표_창_아래_카드에_동굴_야간_재료_강화가_보이고_닫힌_동굴은_자물쇠와_조건이다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = GoalScreen.Build(canvas.transform, Specs(), MakeRow);
                var card = canvas.transform.Find(GoalScreen.PanelName + "/" + GoalScreen.StatusName);
                Assert.IsNotNull(card, "상태 카드가 있다");

                screen.ShowStatus(RecordStatus.Cave(false, CaveRecord.None, 5), "달빛 이슬 0", RecordStatus.ForgeNone);
                var lockIcon = card.Find("Lock Icon").gameObject;
                Assert.IsTrue(lockIcon.activeSelf);
                StringAssert.Contains("이야기책 1권", card.Find("Cave Line").GetComponent<Text>().text);

                screen.ShowStatus(RecordStatus.Cave(true, CaveRecord.Restore(4, 1), 5), "달빛 이슬 2", "검 +3");
                Assert.IsFalse(lockIcon.activeSelf);
                StringAssert.Contains("최고 4/5방", card.Find("Cave Line").GetComponent<Text>().text);
                StringAssert.Contains("달빛 이슬 2", card.Find("Material Line").GetComponent<Text>().text);
                StringAssert.Contains("검 +3", card.Find("Forge Line").GetComponent<Text>().text);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 목표_창은_갈래_수만큼_줄을_만들고_고른_갈래가_첫_선택이다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = GoalScreen.Build(canvas.transform, Specs(), MakeRow);
                var state = BranchState.None.Select(BranchId.Trade);

                screen.Show(Specs(), state, id => 0, true);

                Assert.AreEqual(3, screen.Rows.Length);
                Assert.IsTrue(screen.IsOpen);
                Assert.AreEqual(2, screen.FirstRow(state));
                Assert.AreEqual(0, screen.FirstRow(BranchState.None), "고른 갈래가 없으면 첫 줄");
                Assert.AreEqual(BranchId.Battle, screen.IdAt(1));
                StringAssert.Contains("장사", screen.Rows[2].GetComponentInChildren<Text>().text);
                Assert.AreSame(screen.Rows[0], screen.Rows[2].navigation.selectOnDown, "아래 끝에서 아래로 가면 처음");
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 갈래가_잠겨_있으면_줄을_못_누르고_안내가_뜬다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var screen = GoalScreen.Build(canvas.transform, Specs(), MakeRow);

                screen.Show(Specs(), BranchState.None, id => 0, false);

                Assert.AreEqual(GoalScreen.LockedNote, screen.Note.text);
                foreach (var row in screen.Rows) {
                    Assert.IsFalse(row.interactable);
                }
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 씬에_놓은_목표_줄은_다시_만들지_않고_위치를_덮어쓰지_않는다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var first = GoalScreen.Build(canvas.transform, Specs(), MakeRow);
                ((RectTransform)first.Rows[0].transform).anchoredPosition = new Vector2(9f, 9f);

                var again = GoalScreen.Build(canvas.transform, Specs(), MakeRow);
                again.Show(Specs(), BranchState.None, id => 0, true);

                Assert.AreSame(first.Rows[0], again.Rows[0]);
                Assert.AreEqual(new Vector2(9f, 9f), ((RectTransform)again.Rows[0].transform).anchoredPosition);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
