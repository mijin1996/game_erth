using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class VillageGrowthTests {
        private static VillageSpec Spec() {
            var stages = new[] { new VillageStageSpec("오두막 마을", 0), new VillageStageSpec("마을", 40), new VillageStageSpec("큰 마을", 120), new VillageStageSpec("도시", 260) };
            var titles = new[] {
                new VillageTitleSpec("first", "첫 이웃", VillageTitleRules.Affinity, 10, 1, ""),
                new VillageTitleSpec("trusted", "이웃이 믿는 사람", VillageTitleRules.Affinity, 40, 3, ""),
                new VillageTitleSpec("busy", "북적이는 마을", VillageTitleRules.DayGuests, 0, 10, ""),
                new VillageTitleSpec("face", "마을의 얼굴", VillageTitleRules.Stage, 0, 2, ""),
                new VillageTitleSpec("home", "모두의 집", VillageTitleRules.Affinity, 40, 12, "")
            };
            var letters = new[] {
                new VillageLetterSpec(VillageLetterKinds.Stage, "{마을}이 {단계}이 됐어, {이름}!"),
                new VillageLetterSpec(VillageLetterKinds.Away, "{이름}, 잘 지냈어?"),
                new VillageLetterSpec(VillageLetterKinds.Guest, "어제 손님이 {손님}명 왔어, {이름}."),
                new VillageLetterSpec(VillageLetterKinds.Build, "{건물}이 멋져졌어, {이름}."),
                new VillageLetterSpec(VillageLetterKinds.Daily, "좋은 아침이야, {이름}."),
                new VillageLetterSpec(VillageLetterKinds.Daily, "{마을}은 오늘도 평화로워.")
            };
            return new VillageSpec(stages, titles, letters);
        }

        private static NeighborState Neighbors(params int[] affinities) {
            var friends = affinities.Select((a, i) => new Friend("n" + i, a)).ToList();
            return new NeighborState(1, null, false, friends);
        }

        private static readonly IReadOnlyList<NeighborSpec> Residents = new[] {
            new NeighborSpec("n0", "쿰", 0, 1, ItemId.Jam, new string[0], 5, null),
            new NeighborSpec("n1", "모모", 0, 2, ItemId.Jam, new string[0], 5, null)
        };

        private static string Building(string id) => id == "bakery" ? "빵집" : id;
        private static string Person(string id) => id == "n0" ? "쿰" : id;

        // ---------- 점수 · 단계 ----------
        [Test]
        public void 점수는_건물_레벨_5배와_호감_합_4분의_1_내림과_누적_손님을_더한다() {
            int score = VillageGrowthService.Score(6, Neighbors(60, 40), 20);
            Assert.AreEqual(30 + 25 + 20, score);
        }

        [Test]
        public void 호감_합이_4로_나누어떨어지지_않으면_내린다() {
            Assert.AreEqual(2, VillageGrowthService.Score(0, Neighbors(3, 6), 0));
        }

        [TestCase(0, 0)]
        [TestCase(39, 0)]
        [TestCase(40, 1)]
        [TestCase(119, 1)]
        [TestCase(120, 2)]
        [TestCase(260, 3)]
        [TestCase(9999, 3)]
        public void 점수에_맞는_단계를_고른다(int score, int stage) {
            Assert.AreEqual(stage, VillageGrowthService.StageOf(score, Spec()));
        }

        [Test]
        public void 진행률은_지금_단계_시작에서_다음_단계까지의_비율이다() {
            var p = VillageGrowthService.Progress(80, Spec());
            Assert.AreEqual(50, p.Percent);
            Assert.AreEqual("큰 마을", p.NextName);
            Assert.IsFalse(p.IsMax);
        }

        [Test]
        public void 도시이면_진행률_대신_최고_단계다() {
            var p = VillageGrowthService.Progress(300, Spec());
            Assert.IsTrue(p.IsMax);
        }

        [Test]
        public void 단계가_오르면_오른_날을_적는다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 24, Neighbors(), 7, false);
            Assert.AreEqual(2, up.State.Stage);
            Assert.AreEqual(7, up.State.StageDay(2));
            Assert.IsTrue(up.IsStageUp);
        }

        [Test]
        public void 점수가_줄어도_단계는_내려가지_않는다() {
            var s = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 24, Neighbors(), 7, false).State;
            var after = VillageGrowthService.Refresh(s, Spec(), 0, Neighbors(), 8, false);
            Assert.AreEqual(2, after.State.Stage);
            Assert.IsFalse(after.IsStageUp);
        }

        // ---------- 칭호 ----------
        [Test]
        public void 호감_10인_주민이_생기면_첫_이웃을_얻는다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(10), 3, false);
            Assert.IsTrue(up.State.Has("first"));
            CollectionAssert.AreEqual(new[] { "first" }, up.NewTitles.Select(t => t.Id).ToArray());
        }

        [Test]
        public void 호감_40_이상_주민이_세_명이_되면_믿는_사람을_얻는다() {
            var two = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(40, 40), 3, false);
            Assert.IsFalse(two.State.Has("trusted"));
            var three = VillageGrowthService.Refresh(two.State, Spec(), 0, Neighbors(40, 40, 45), 4, false);
            Assert.IsTrue(three.State.Has("trusted"));
        }

        [Test]
        public void 이미_얻은_칭호는_다시_생기지_않는다() {
            var first = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(10), 3, false);
            var again = VillageGrowthService.Refresh(first.State, Spec(), 0, Neighbors(50), 4, false);
            Assert.AreEqual(1, again.State.Titles.Count(t => t.Id == "first"));
            Assert.IsFalse(again.NewTitles.Any(t => t.Id == "first"));
        }

        [Test]
        public void 하루_손님_10명이면_북적이는_마을을_얻는다() {
            var s = VillageState.Fresh;
            for (int i = 0; i < 10; i++) {
                s = VillageGrowthService.AddGuest(s);
            }
            var up = VillageGrowthService.Refresh(s, Spec(), 0, Neighbors(), 3, false);
            Assert.IsTrue(up.State.Has("busy"));
        }

        private static VillageSpec WithTitle(string rule, int need, int count) {
            var spec = Spec();
            return spec with { Titles = new[] { new VillageTitleSpec("t", "칭호", rule, need, count, "") } };
        }

        [Test]
        public void 건물_레벨_합이_기준에_닿으면_건물_칭호를_얻는다() {
            var spec = WithTitle(VillageTitleRules.BuildingLevels, 0, 24);
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, spec, 23, Neighbors(), 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh, spec, 24, Neighbors(), 3, false).State.Has("t"));
        }

        [Test]
        public void 누적_손님이_기준에_닿으면_손님_칭호를_얻고_하루_수와는_별개다() {
            var spec = WithTitle(VillageTitleRules.TotalGuests, 0, 100);
            var s = VillageState.Fresh with { TotalGuests = 99, DayGuests = 6 };
            Assert.IsFalse(VillageGrowthService.Refresh(s, spec, 0, Neighbors(), 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(s with { TotalGuests = 100 }, spec, 0, Neighbors(), 3, false).State.Has("t"));
        }

        [Test]
        public void 둘도_없는_사이는_호감_80_이상_주민_수로_센다() {
            var spec = WithTitle(VillageTitleRules.Affinity, 80, 2);
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, spec, 0, Neighbors(80, 79), 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh, spec, 0, Neighbors(80, 100), 3, false).State.Has("t"));
        }

        [Test]
        public void 답례와_가구를_받은_주민_수로_칭호를_얻는다() {
            var thanks = WithTitle(VillageTitleRules.Thanks, 0, 2);
            var furniture = WithTitle(VillageTitleRules.Furniture, 0, 1);
            var one = new NeighborState(1, null, false, new[] { new Friend("n0", 40, IsThanksGot: true), new Friend("n1", 40, IsFurnitureGot: true) });
            var two = new NeighborState(1, null, false, new[] { new Friend("n0", 40, IsThanksGot: true), new Friend("n1", 40, IsThanksGot: true) });
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, thanks, 0, one, 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh, thanks, 0, two, 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh, furniture, 0, one, 3, false).State.Has("t"));
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, furniture, 0, two, 3, false).State.Has("t"));
        }

        [Test]
        public void 선물을_건넬_때마다_센다() {
            var s = VillageGrowthService.AddGift(VillageGrowthService.AddGift(VillageState.Fresh));
            Assert.AreEqual(2, s.GiftCount);
        }

        [Test]
        public void 선물_칭호는_기준_횟수에_닿으면_얻는다() {
            var spec = WithTitle(VillageTitleRules.Gifts, 0, 30);
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh with { GiftCount = 29 }, spec, 0, Neighbors(), 3, false).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh with { GiftCount = 30 }, spec, 0, Neighbors(), 3, false).State.Has("t"));
        }

        [Test]
        public void 날이_바뀌어_Refresh_를_부르면_그_계절을_겪은_것으로_적는다() {
            var spec = WithTitle(VillageTitleRules.Seasons, 0, 4);
            var s = VillageState.Fresh;
            foreach (int day in new[] { 1, 3, 8, 15, 22 }) {
                s = VillageGrowthService.Refresh(s, spec, 0, Neighbors(), day, false).State;
                Assert.AreEqual(day == 22, s.Has("t"), day + "일째");
            }
            Assert.AreEqual(4, s.SeasonsSeen);
        }

        [Test]
        public void 같은_계절은_한_번만_세고_옛_저장의_소급도_센다() {
            var s = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(), 2, false).State;
            s = VillageGrowthService.Refresh(s, Spec(), 0, Neighbors(), 5, false).State;
            Assert.AreEqual(1, s.SeasonsSeen);
            Assert.AreEqual(1, VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(), 9, true).State.SeasonsSeen);
        }

        [Test]
        public void 고친_나루터_수가_기준에_닿으면_개척_칭호를_얻는다() {
            var spec = WithTitle(VillageTitleRules.Regions, 0, 3);
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, spec, 0, Neighbors(), 3, false, 2).State.Has("t"));
            Assert.IsTrue(VillageGrowthService.Refresh(VillageState.Fresh, spec, 0, Neighbors(), 3, false, 3).State.Has("t"));
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, spec, 0, Neighbors(), 3, false).State.Has("t"), "지역 수를 안 넘기면 0");
        }

        [Test]
        public void 모르는_조건의_칭호는_얻지_못한다() {
            var spec = WithTitle("unknown", 0, 0);
            Assert.IsFalse(VillageGrowthService.Refresh(VillageState.Fresh, spec, 99, Neighbors(100), 3, false).State.Has("t"));
        }

        [Test]
        public void 큰_마을이_되면_마을의_얼굴을_얻는다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 24, Neighbors(), 7, false);
            Assert.IsTrue(up.State.Has("face"));
        }

        [Test]
        public void 옛_저장은_조건을_채운_칭호를_소급해_주고_새_칭호_날은_0이다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 0, Neighbors(40, 40, 40), 9, true);
            Assert.IsTrue(up.State.Has("trusted"));
            Assert.IsTrue(up.State.Titles.All(t => t.Day == 0));
            Assert.AreEqual(0, up.State.StageDay(up.State.Stage));
        }

        [Test]
        public void 최근_칭호는_가장_나중에_얻은_세_개다() {
            var s = VillageState.Fresh with {
                Titles = new[] { new EarnedTitle("a", 1), new EarnedTitle("b", 2), new EarnedTitle("c", 3), new EarnedTitle("d", 4) }
            };
            CollectionAssert.AreEqual(new[] { "d", "c", "b" }, VillageGrowthService.RecentTitles(s, 3).Select(t => t.Id).ToArray());
        }

        // ---------- 이름 ----------
        [Test]
        public void 이름은_앞뒤_공백을_떼고_8자까지만_넣는다() {
            Assert.AreEqual("달빛", VillageGrowthService.CleanName("  달빛  "));
            Assert.AreEqual("가나다라마바사아", VillageGrowthService.CleanName("가나다라마바사아자차"));
            Assert.AreEqual("", VillageGrowthService.CleanName("   "));
            Assert.AreEqual("", VillageGrowthService.CleanName(null));
        }

        [Test]
        public void 지은_이름은_마을을_붙이고_건너뛰면_닉네임의_마을이다() {
            Assert.AreEqual("달빛 마을", VillageGrowthService.DisplayName(VillageState.Fresh with { Name = "달빛" }, "하루"));
            Assert.AreEqual("하루의 마을", VillageGrowthService.DisplayName(VillageState.Fresh, "하루"));
            Assert.AreEqual("우리 마을", VillageGrowthService.DisplayName(VillageState.Fresh, ""));
        }

        [Test]
        public void 마을로_끝나는_이름은_마을을_또_붙이지_않는다() {
            Assert.AreEqual("달빛마을", VillageGrowthService.DisplayName(VillageState.Fresh with { Name = "달빛마을" }, "하루"));
        }

        [Test]
        public void 이름을_바꾸면_정리해서_저장한다() {
            var s = VillageGrowthService.Rename(VillageState.Fresh, " 달빛 ");
            Assert.AreEqual("달빛", s.Name);
        }

        // ---------- 이름 바꿔 쓰기 ----------
        [Test]
        public void 이름과_마을을_바꿔_쓴다() {
            Assert.AreEqual("어서 와, 하루!", VillageGrowthService.Fill("어서 와, {이름}!", "하루", "달빛 마을"));
            Assert.AreEqual("달빛 마을에 어서 와", VillageGrowthService.Fill("{마을}에 어서 와", "하루", "달빛 마을"));
        }

        [Test]
        public void 바꿀_값이_없으면_너와_우리_마을로_대신한다() {
            Assert.AreEqual("어서 와, 너!", VillageGrowthService.Fill("어서 와, {이름}!", "", ""));
            Assert.AreEqual("우리 마을", VillageGrowthService.Fill("{마을}", null, null));
        }

        // ---------- 아침 편지 ----------
        private static VillageState WithPrev(int guests, params string[] builds) {
            return VillageState.Fresh with { PrevGuests = guests, PrevBuilds = builds };
        }

        private static VillageLetter Letter(VillageState s, int day, bool away = false) {
            return VillageGrowthService.IssueLetter(s, Spec(), day, Residents, away).Letter;
        }

        [Test]
        public void 어제_단계가_올랐으면_단계_편지가_먼저다() {
            var s = WithPrev(3, "bakery:1") with { StageDays = new[] { 0, 0, 4 } };
            Assert.AreEqual(VillageLetterKinds.Stage, Letter(s, 5, true).Kind);
        }

        [Test]
        public void 오래만이면_안부_편지가_손님_편지보다_먼저다() {
            Assert.AreEqual(VillageLetterKinds.Away, Letter(WithPrev(3, "bakery:1"), 5, true).Kind);
        }

        [Test]
        public void 어제_손님이_왔으면_손님_편지다() {
            var l = Letter(WithPrev(3, "bakery:1"), 5);
            Assert.AreEqual(VillageLetterKinds.Guest, l.Kind);
            Assert.AreEqual("3", l.Arg);
        }

        [Test]
        public void 손님이_없고_새_건물이_있으면_건물_편지다() {
            var l = Letter(WithPrev(0, "bakery:2"), 5);
            Assert.AreEqual(VillageLetterKinds.Build, l.Kind);
            Assert.AreEqual("bakery:2", l.Arg);
        }

        [Test]
        public void 어제도_손님_편지였으면_오늘은_건물_편지로_돌린다() {
            var s = WithPrev(3, "bakery:1") with { Letter = new VillageLetter(4, VillageLetterKinds.Guest, "n0", 0, "3", true) };
            Assert.AreEqual(VillageLetterKinds.Build, Letter(s, 5).Kind);
        }

        [Test]
        public void 어제도_손님_편지였고_건물이_없으면_일상_편지로_돌린다() {
            var s = WithPrev(3) with { Letter = new VillageLetter(4, VillageLetterKinds.Guest, "n0", 0, "3", true) };
            Assert.AreEqual(VillageLetterKinds.Daily, Letter(s, 5).Kind);
        }

        [Test]
        public void 이틀_전_손님_편지였으면_오늘은_다시_손님_편지다() {
            var s = WithPrev(3, "bakery:1") with { Letter = new VillageLetter(3, VillageLetterKinds.Guest, "n0", 0, "3", true) };
            Assert.AreEqual(VillageLetterKinds.Guest, Letter(s, 5).Kind);
        }

        [Test]
        public void 아무것도_없으면_일상_한마디다() {
            Assert.AreEqual(VillageLetterKinds.Daily, Letter(WithPrev(0), 5).Kind);
        }

        [Test]
        public void 같은_날_다시_불러도_편지는_한_통이다() {
            var first = VillageGrowthService.IssueLetter(WithPrev(3), Spec(), 5, Residents, false);
            var again = VillageGrowthService.IssueLetter(first with { Letter = first.Letter with { IsRead = true } }, Spec(), 5, Residents, false);
            Assert.AreEqual(first.Letter.Day, again.Letter.Day);
            Assert.IsTrue(again.Letter.IsRead, "이미 받은 편지를 새 편지로 바꾸지 않는다");
        }

        [Test]
        public void 편지는_이웃_한_명이_보낸다() {
            var l = Letter(WithPrev(0), 5);
            Assert.IsTrue(Residents.Any(r => r.Id == l.Sender));
        }

        [Test]
        public void 이웃이_하나도_없어도_편지는_온다() {
            var s = VillageGrowthService.IssueLetter(WithPrev(0), Spec(), 5, new NeighborSpec[0], false);
            Assert.IsNotNull(s.Letter);
        }

        [Test]
        public void 편지_글에_이름과_손님_수가_들어간다() {
            var s = VillageGrowthService.IssueLetter(WithPrev(3), Spec(), 5, Residents, false);
            Assert.AreEqual("어제 손님이 3명 왔어, 하루.", VillageGrowthService.LetterText(s.Letter, Spec(), s, "하루", Building));
        }

        [Test]
        public void 편지에_건물_이름이_들어간다() {
            var s = VillageGrowthService.IssueLetter(WithPrev(0, "bakery:2"), Spec(), 5, Residents, false);
            StringAssert.Contains("빵집", VillageGrowthService.LetterText(s.Letter, Spec(), s, "하루", Building));
        }

        [Test]
        public void 안부는_3일_이상_비웠을_때만이고_처음_켠_저장은_아니다() {
            Assert.IsTrue(VillageGrowthService.IsAway(100, 103));
            Assert.IsFalse(VillageGrowthService.IsAway(100, 102));
            Assert.IsFalse(VillageGrowthService.IsAway(0, 500), "기록 없는 옛 저장은 안부 대상이 아님");
        }

        [Test]
        public void 안_읽은_편지가_있으면_알림이다() {
            var s = VillageGrowthService.IssueLetter(WithPrev(0), Spec(), 5, Residents, false);
            Assert.IsTrue(VillageGrowthService.HasUnread(s));
            Assert.IsFalse(VillageGrowthService.HasUnread(VillageGrowthService.ReadLetter(s)));
        }

        // ---------- 하루 끝 정산 ----------
        private static IReadOnlyList<VillageLine> Lines(VillageState s, int score, NeighborState n, int day = 5) {
            return VillageGrowthService.Settlement(s, Spec(), score, n, day, Building, Person);
        }

        [Test]
        public void 변화가_있는_하루는_손님_건물_호감_진행률을_보여_준다() {
            var s = VillageState.Fresh with {
                DayGuests = 3, DayBuilds = new[] { "bakery:2" }, Baseline = new[] { new AffinityMark("n0", 4), new AffinityMark("n1", 10) }
            };
            var lines = Lines(s, 80, Neighbors(10, 10));
            var texts = lines.Select(l => l.Text).ToList();
            Assert.IsTrue(texts.Any(t => t.Contains("+3")), "새 손님 +3");
            Assert.IsTrue(texts.Any(t => t.Contains("빵집") && t.Contains("2단계")));
            Assert.IsTrue(texts.Any(t => t.Contains("쿰") && t.Contains("+6")));
            Assert.AreEqual(50, lines.Last().Percent);
            Assert.IsFalse(texts.Contains("조용한 하루였어요"));
        }

        [Test]
        public void 어제와_같은_수의_손님이면_짧게_누적_손님과_함께_적는다() {
            var s = VillageState.Fresh with { DayGuests = 4, PrevGuests = 4, TotalGuests = 4 };
            var texts = Lines(s, 10, Neighbors(10)).Select(l => l.Text).ToList();
            CollectionAssert.Contains(texts, "손님 4명 · 모두 4명");
        }

        [Test]
        public void 어제보다_손님이_늘면_늘어난_수를_덧붙인다() {
            var s = VillageState.Fresh with { DayGuests = 5, PrevGuests = 2 };
            var texts = Lines(s, 10, Neighbors(10)).Select(l => l.Text).ToList();
            CollectionAssert.Contains(texts, "새 손님 +5명 (어제보다 +3)");
        }

        [Test]
        public void 어제보다_손님이_줄거나_어제가_없으면_새_손님_줄만_나온다() {
            var fewer = Lines(VillageState.Fresh with { DayGuests = 1, PrevGuests = 3 }, 10, Neighbors(10)).Select(l => l.Text).ToList();
            var first = Lines(VillageState.Fresh with { DayGuests = 2, PrevGuests = 0 }, 10, Neighbors(10)).Select(l => l.Text).ToList();
            CollectionAssert.Contains(fewer, "새 손님 +1명");
            CollectionAssert.Contains(first, "새 손님 +2명");
        }

        [Test]
        public void 변화가_없으면_조용한_하루와_진행률만_나온다() {
            var s = VillageState.Fresh with { Baseline = new[] { new AffinityMark("n0", 10) } };
            var lines = Lines(s, 10, Neighbors(10));
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("조용한 하루였어요", lines[0].Text);
            Assert.GreaterOrEqual(lines[1].Percent, 0);
        }

        [Test]
        public void 값이_0인_줄은_늘어놓지_않는다() {
            var lines = Lines(VillageState.Fresh, 10, Neighbors());
            Assert.IsFalse(lines.Any(l => l.Text.Contains("+0") || l.Text.Contains("0명")));
        }

        [Test]
        public void 도시이면_진행률_막대_대신_가장_큰_마을이에요가_나온다() {
            var lines = Lines(VillageState.Fresh with { Stage = 3 }, 300, Neighbors());
            Assert.AreEqual("가장 큰 마을이에요", lines.Last().Text);
            Assert.AreEqual(-1, lines.Last().Percent);
        }

        [Test]
        public void 새_칭호가_있으면_새_칭호_줄이_나온다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh with { Baseline = new[] { new AffinityMark("n0", 0) } },
                Spec(), 0, Neighbors(12), 3, false);
            var lines = Lines(up.State, 3, Neighbors(12), 3);
            Assert.IsTrue(lines.Any(l => l.Kind == "title" && l.Text.Contains("첫 이웃")));
        }

        [Test]
        public void 단계가_오른_날은_단계_오름_줄이_나온다() {
            var up = VillageGrowthService.Refresh(VillageState.Fresh, Spec(), 24, Neighbors(), 7, false);
            var lines = Lines(up.State, 120, Neighbors(), 7);
            Assert.IsTrue(lines.Any(l => l.Kind == "stage" && l.Text.Contains("큰 마을")));
        }

        // ---------- 하루 넘기기 ----------
        [Test]
        public void 하루를_넘기면_오늘이_어제가_되고_오늘_기록은_비며_호감_기준이_새로_잡힌다() {
            var s = VillageState.Fresh with { DayGuests = 4, DayBuilds = new[] { "bakery:1" } };
            var next = VillageGrowthService.BeginDay(s, Neighbors(7, 9));
            Assert.AreEqual(4, next.PrevGuests);
            Assert.AreEqual(0, next.DayGuests);
            CollectionAssert.AreEqual(new[] { "bakery:1" }, next.PrevBuilds.ToArray());
            Assert.AreEqual(0, next.DayBuilds.Count);
            Assert.AreEqual(9, next.BaselineOf("n1"));
        }

        [Test]
        public void 손님은_하루와_누적에_함께_센다() {
            var s = VillageGrowthService.AddGuest(VillageGrowthService.AddGuest(VillageState.Fresh));
            Assert.AreEqual(2, s.DayGuests);
            Assert.AreEqual(2, s.TotalGuests);
        }

        [Test]
        public void 같은_건물을_같은_레벨로_두_번_적지_않는다() {
            var s = VillageGrowthService.AddBuild(VillageGrowthService.AddBuild(VillageState.Fresh, "bakery", 2), "bakery", 2);
            Assert.AreEqual(1, s.DayBuilds.Count);
        }

        [Test]
        public void 오늘_오른_호감이_가장_큰_주민을_고른다() {
            var s = VillageState.Fresh with { Baseline = new[] { new AffinityMark("n0", 4), new AffinityMark("n1", 8) } };
            var best = VillageGrowthService.TopAffinityGain(s, Neighbors(10, 9));
            Assert.AreEqual("n0", best.Id);
            Assert.AreEqual(6, best.Gain);
        }

        // ---------- 오랜만에 켠 날 ----------
        [Test]
        public void 오랜만에_켠_날은_오늘_받은_편지가_안부가_아니면_안부_한_통으로_바꾼다() {
            var first = VillageGrowthService.IssueLetter(WithPrev(3), Spec(), 5, Residents, false);
            var back = VillageGrowthService.IssueLetter(first, Spec(), 5, Residents, true);
            Assert.AreEqual(VillageLetterKinds.Away, back.Letter.Kind);
            Assert.AreEqual(5, back.Letter.Day);
            var again = VillageGrowthService.IssueLetter(back, Spec(), 5, Residents, true);
            Assert.AreSame(back.Letter, again.Letter, "안부도 한 통만");
        }

        // ---------- 게시판 · 비석 ----------
        [Test]
        public void 게시판은_늘_네_줄이고_정산과_같은_손님_수를_쓴다() {
            var s = VillageState.Fresh with { DayGuests = 3, Stage = 1 };
            var lines = VillageGrowthService.Board(s, Spec(), 4, Neighbors(10, 20), new[] { "n0", "n1" });
            Assert.AreEqual(4, lines.Count);
            StringAssert.Contains("3명", lines[1].Text);
            StringAssert.Contains("4개", lines[2].Text);
            StringAssert.Contains("15", lines[3].Text);
            var settle = Lines(s, 10, Neighbors(10, 20));
            StringAssert.Contains("+3명", settle.First(l => l.Kind == "guest").Text);
        }

        [Test]
        public void 게시판은_주민이_없어도_네_줄이다() {
            Assert.AreEqual(4, VillageGrowthService.Board(VillageState.Fresh, Spec(), 0, Neighbors(), new string[0]).Count);
        }

        [Test]
        public void 비석은_칭호가_없으면_기다리는_한_줄이다() {
            var lines = VillageGrowthService.Monument(VillageState.Fresh, Spec());
            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual("첫 칭호를 기다리고 있어요", lines[0].Text);
        }

        [Test]
        public void 비석은_칭호_네_개를_얻었어도_최근_세_개만_새긴다() {
            var s = VillageState.Fresh with {
                Titles = new[] { new EarnedTitle("first", 1), new EarnedTitle("trusted", 2), new EarnedTitle("busy", 3), new EarnedTitle("face", 4) },
                StageDays = new[] { 0, 3, 4 }, Stage = 2
            };
            var lines = VillageGrowthService.Monument(s, Spec());
            var titles = lines.Where(l => l.Kind == "title").Select(l => l.Text).ToList();
            CollectionAssert.AreEqual(new[] { "마을의 얼굴", "북적이는 마을", "이웃이 믿는 사람" }, titles);
            Assert.IsTrue(lines.Any(l => l.Kind == "stageDay" && l.Text.Contains("큰 마을") && l.Text.Contains("4일")));
        }
    }
}
