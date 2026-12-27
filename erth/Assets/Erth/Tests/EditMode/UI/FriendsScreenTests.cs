using System.Collections.Generic;
using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>이웃 창: 일시정지의 이웃 카드로 열고, 주민마다 카드 한 칸에 이름 · 호감 · 좋아하는 것 · 생일 · 소식이 보인다.</summary>
    public class FriendsScreenTests {
        private static List<FriendCard> Cards(int met, int total) {
            var list = new List<FriendCard>();
            for (int i = 0; i < total; i++) {
                list.Add(i < met
                    ? new FriendCard { Name = "주민" + i, IsMet = true, Stage = i % 4, StageText = "친구", LikesLine = "좋아하는 것: 감자", BirthdayLine = "생일: 봄 3일", NewsLine = "소식: 아주 긴 소식이 두 줄로 이어지는 경우도 있어요" }
                    : new FriendCard { Name = "", LockedLine = FriendCards.DefaultHint });
            }
            return list;
        }

        [Test]
        public void 주민마다_카드_한_칸이_있고_만난_칸에_다섯_줄이_있다() {
            var go = new GameObject("panel", typeof(RectTransform));
            try {
                var grid = FriendsScreen.Fill(go.transform, Cards(8, 11));

                Assert.AreEqual(11, grid.childCount);
                var texts = grid.GetChild(0).GetComponentsInChildren<Text>().Select(t => t.name).ToList();
                CollectionAssert.AreEquivalent(new[] { "Name", "Hearts", "Stage", "Likes", "Birthday", "News" }, texts);
                var lockedCard = grid.GetChild(10);
                CollectionAssert.Contains(lockedCard.GetComponentsInChildren<Text>().Select(t => t.text).ToList(), FriendCards.DefaultHint);
                Assert.IsNotNull(lockedCard.Find(CodexGrid.LockIconName), "자물쇠 그림");
                Assert.IsFalse(lockedCard.GetComponentsInChildren<Text>().Any(t => t.text.Contains("?")));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 만난_카드에_호감_막대와_보상_칸이_있다() {
            var go = new GameObject("panel", typeof(RectTransform));
            try {
                var cards = new List<FriendCard> { new FriendCard {
                    Name = "할머니", IsMet = true, Stage = 2, StageText = "가까운 친구", LikesLine = "좋아하는 것: 감자", BirthdayLine = "생일: 봄 3일", NewsLine = "소식 없음",
                    Affinity = 50, ThanksText = "답례 받음", FurnitureText = "가구 80에서", ThanksStatus = Erth.Domain.Service.RewardStatus.Got, FurnitureStatus = Erth.Domain.Service.RewardStatus.Locked } };
                var card = FriendsScreen.Fill(go.transform, cards).GetChild(0);

                var texts = card.GetComponentsInChildren<Text>().ToDictionary(t => t.name, t => t.text);
                Assert.AreEqual("답례 받음", texts["ThanksReward"]);
                Assert.AreEqual("가구 80에서", texts["FurnitureReward"]);
                var bar = (RectTransform)card.Find(FriendsLayout.BarName);
                Assert.IsNotNull(bar);
                Assert.AreEqual(FriendsLayout.BarWidth / 2f, ((RectTransform)bar.Find(FriendsLayout.BarFillName)).sizeDelta.x, 0.01f, "호감 50 은 막대 절반");
                foreach (var mark in new[] { 10, 40, 80 }) {
                    Assert.IsNotNull(bar.Find("Tick " + mark), "눈금 " + mark);
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 다시_열면_옛_격자를_지우고_새로_그린다() {
            var go = new GameObject("panel", typeof(RectTransform));
            try {
                FriendsScreen.Fill(go.transform, Cards(2, 3));
                FriendsScreen.Fill(go.transform, Cards(3, 3));

                Assert.AreEqual(1, go.transform.Cast<Transform>().Count(c => c.name == FriendsScreen.CardsName));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 카드는_창_안에_들어오고_글_줄이_카드_밖으로_나가지_않는다() {
            var go = new GameObject("panel", typeof(RectTransform));
            try {
                var grid = FriendsScreen.Fill(go.transform, Cards(11, 11));

                Assert.LessOrEqual(FriendsLayout.Top + FriendsLayout.GridHeight(11), 360f - 12f, "아래에 여유");
                foreach (Transform card in grid) {
                    var h = ((RectTransform)card).sizeDelta.y;
                    foreach (var t in card.GetComponentsInChildren<Text>()) {
                        Assert.LessOrEqual(-t.rectTransform.anchoredPosition.y + t.rectTransform.sizeDelta.y, h + 0.01f, card.name + "/" + t.name);
                    }
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 일시정지에_이웃_카드와_이웃_창이_만들어지고_창은_닫혀_있다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);

                Assert.IsNotNull(menus.friendsButton);
                Assert.IsTrue(menus.friendsButton.transform.IsChildOf(menus.pause.transform));
                StringAssert.Contains("이웃", menus.friendsButton.GetComponentInChildren<Text>().text);
                Assert.IsNotNull(menus.friends);
                Assert.AreEqual(Overlays.FriendsPanelName, menus.friends.name);
                Assert.IsFalse(menus.friends.activeSelf);
                Assert.IsFalse(menus.EnsureFriendsButton(), "두 번 만들지 않는다");
                Assert.IsFalse(menus.EnsureFriends(menus.canvas.transform), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
