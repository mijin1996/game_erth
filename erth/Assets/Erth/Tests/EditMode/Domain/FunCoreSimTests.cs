using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    /// <summary>
    /// 재미의 핵심(마을 성장 · 인정 · 이웃) 시뮬레이션. 실제 서비스(건설 · 호감 · 마을 점수 · 편지 · 정산)를 하루씩 돌려
    /// 몇 일째에 무엇이 오는지 본다. 수입 · 주민이 오는 날은 가정값이라 숫자는 "대략의 감"이고, 규칙의 한계(상한)만 확정이다.
    /// 결과는 테스트 출력에 표로 남는다.
    /// </summary>
    public class FunCoreSimTests {
        private const int SimDays = 120;
        private const int ShopSlots = LifeService.StallSlots;
        private const int AverageCropPrice = 10;

        // 건물 자리 (마을 땅 안, 모닥불 칸 밖, 서로 안 겹침)
        private static readonly (string id, int x, int y)[] Plots = {
            ("shop", 4, 9), ("house", 7, 9), ("mill", 13, 9), ("quarry", 4, 14),
            ("smith", 7, 14), ("tower", 10, 14), ("spring", 13, 14), ("library", 4, 18)
        };

        // 가정: 주민이 마을에 오는 날 (구출 · 지역 해금에 걸리는 날수를 6~8일에 한 명 꼴로 어림)
        private static readonly Dictionary<string, int> ArriveDay = new Dictionary<string, int> {
            ["grandma"] = 1, ["momo"] = 1, ["bori"] = 4, ["sue"] = 10, ["sora"] = 16, ["dori"] = 22,
            ["mori"] = 30, ["ruru"] = 30, ["con"] = 38, ["dudu"] = 44, ["byeol"] = 50, ["pipi"] = 56
        };

        private sealed class Profile {
            public readonly string Name;
            public readonly int Wood, Stone, Gold, Gathers, Guests, Talks, Gifts;

            public Profile(string name, int wood, int stone, int gold, int gathers, int guests, int talks, int gifts) {
                Name = name;
                Wood = wood;
                Stone = stone;
                Gold = gold;
                Gathers = gathers;
                Guests = guests;
                Talks = talks;
                Gifts = gifts;
            }
        }

        // 부지런: 하루에 모두에게 말 걸고 둘에게 선물, 손님 6명 · 캐주얼: 둘에게만 말 걸고 선물 없음, 손님 2명
        private static readonly Profile Diligent = new Profile("부지런", 12, 8, 20, 10, 6, 12, 2);
        private static readonly Profile Casual = new Profile("캐주얼", 6, 4, 8, 5, 2, 2, 0);

        private sealed class SimResult {
            public readonly int[] StageDay = new int[4];
            public readonly Dictionary<string, int> TitleDay = new Dictionary<string, int>();
            public readonly Dictionary<string, int> Letters = new Dictionary<string, int>();
            public readonly HashSet<string> LetterTexts = new HashSet<string>();
            public int QuietDays;
            public int EventfulDays;
            public int AllBuiltDay;
            public int MaxDayGuests;
            public readonly Dictionary<int, int> ScoreAt = new Dictionary<int, int>();
            public readonly Dictionary<int, string> DayLines = new Dictionary<int, string>();
            public int FirstFriendDay;
            public int[] AffinityDay = new int[4];
        }

        private static SimResult Run(Profile p, int days) {
            var config = TestConfig.Load();
            var spec = config.Village;
            var village = new VillageService(config);
            var wallet = new WalletService();
            var neighbors = NeighborState.None;
            var log = VillageState.Fresh;
            var result = new SimResult();
            var specs = config.Neighbors;
            var rest = new Dictionary<string, int>();
            int builtCount = 0;

            for (int day = 1; day <= days; day++) {
                var present = specs.Where(n => ArriveDay[n.Id] <= day).ToList();
                var ids = present.Select(n => n.Id).ToList();
                if (day > 1) {
                    log = VillageGrowthService.BeginDay(log, neighbors);
                }
                neighbors = NeighborService.Roll(neighbors, day, ids);
                log = VillageGrowthService.EnsureBaseline(log, neighbors);
                log = Refresh(log, spec, village, neighbors, day, result);
                log = VillageGrowthService.IssueLetter(log, spec, day, present, false);
                string kind = log.Letter.Kind;
                result.Letters[kind] = result.Letters.TryGetValue(kind, out int k) ? k + 1 : 1;
                result.LetterTexts.Add(kind + log.Letter.Pick);

                // 모으기 → 짓기
                int woodGain = p.Wood + village.GatherBonus("wood") * p.Gathers;
                int stoneGain = p.Stone + village.GatherBonus("stone") * p.Gathers;
                wallet.Add("wood", woodGain);
                wallet.Add("stone", stoneGain);
                int guests = village.Find("shop") == null ? 0 : Math.Min(p.Guests, ShopSlots);
                for (int g = 0; g < guests; g++) {
                    log = VillageGrowthService.AddGuest(log);
                }
                wallet.Add("gold", p.Gold + guests * AverageCropPrice * (10 + village.PowerOf("shop")) / 10);
                bool built;
                do {
                    built = false;
                    foreach (var (id, x, y) in Plots.OrderBy(t => village.LevelOf(t.id))) {
                        if (village.Build(id, x, y, wallet) is Result<BuildPlan, BuildRejection>.Success ok) {
                            log = VillageGrowthService.AddBuild(log, id, ok.Data.Target?.Level ?? 1);
                            built = true;
                            builtCount++;
                            break;
                        }
                    }
                } while (built);
                if (result.AllBuiltDay == 0 && Plots.All(t => village.LevelOf(t.id) >= 3)) {
                    result.AllBuiltDay = day;
                }

                // 이웃: 말 걸기 · 선물
                var order = present.OrderBy(n => neighbors.Of(n.Id).Affinity).ThenBy(n => n.Id).ToList();
                int talks = 0;
                foreach (var n in order.OrderBy(n => rest.TryGetValue(n.Id, out int r) ? r : 0).Take(p.Talks)) {
                    var talk = NeighborService.Talk(neighbors, n, day);
                    neighbors = talk.State;
                    rest[n.Id] = day;
                    talks++;
                }
                int gifts = 0;
                foreach (var n in order) {
                    if (gifts >= p.Gifts) {
                        break;
                    }
                    bool isBirthday = NeighborService.IsBirthday(n, day);
                    if (isBirthday && p.Gifts == 0) {
                        continue;
                    }
                    if (neighbors.Of(n.Id).Affinity >= NeighborService.MaxAffinity) {
                        continue;
                    }
                    if (NeighborService.Give(neighbors, n, n.Likes, day) is Result<GiftOutcome, NeighborError>.Success g) {
                        neighbors = g.Data.State;
                        log = VillageGrowthService.AddGift(log);
                        gifts++;
                    }
                }
                log = Refresh(log, spec, village, neighbors, day, result);
                result.MaxDayGuests = Math.Max(result.MaxDayGuests, log.DayGuests);

                // 하루 끝 정산
                int score = VillageGrowthService.Score(village.VillageLevel, neighbors, log.TotalGuests);
                var lines = VillageGrowthService.Settlement(log, spec, score, neighbors, day, id => id, id => id);
                if (lines.Any(l => l.Kind == "quiet")) {
                    result.QuietDays++;
                } else {
                    result.EventfulDays++;
                }
                result.ScoreAt[day] = score;
                result.DayLines[day] = string.Join(" / ", lines.Select(l => l.Text));
                int friends = NeighborService.FriendCount(neighbors);
                if (result.FirstFriendDay == 0 && friends > 0) {
                    result.FirstFriendDay = day;
                }
                for (int s = 1; s < 4; s++) {
                    int need = new[] { 0, 10, 40, 80 }[s];
                    if (result.AffinityDay[s] == 0 && neighbors.Friends.Count(f => f.Affinity >= need) >= 1) {
                        result.AffinityDay[s] = day;
                    }
                }
            }
            return result;
        }

        private static VillageState Refresh(VillageState log, VillageSpec spec, VillageService village, NeighborState neighbors, int day, SimResult result) {
            var up = VillageGrowthService.Refresh(log, spec, village.VillageLevel, neighbors, day, false);
            for (int s = 1; s < up.State.StageDays.Count && s < 4; s++) {
                if (result.StageDay[s] == 0 && up.State.StageDays[s] > 0) {
                    result.StageDay[s] = up.State.StageDays[s];
                }
            }
            foreach (var t in up.NewTitles) {
                result.TitleDay[t.Id] = day;
            }
            return up.State;
        }

        private static string Report(Profile p, SimResult r, int days) {
            var sb = new StringBuilder();
            sb.AppendLine($"## {p.Name} ({days}일)");
            sb.AppendLine($"- 마을 단계 오른 날: 마을 {r.StageDay[1]} · 큰 마을 {r.StageDay[2]} · 도시 {r.StageDay[3]} (0 = 못 오름)");
            sb.AppendLine($"- 점수: 10일 {r.ScoreAt[10]} · 20일 {r.ScoreAt[20]} · 30일 {r.ScoreAt[30]} · 60일 {r.ScoreAt[60]} · {days}일 {r.ScoreAt[days]}");
            sb.AppendLine($"- 칭호 얻은 날: " + string.Join(", ", r.TitleDay.OrderBy(t => t.Value).Select(t => $"{t.Key}={t.Value}")) + " (없는 칭호 = 못 얻음)");
            sb.AppendLine($"- 건물 8개 모두 3단계: {r.AllBuiltDay}일째 (0 = 못 끝냄)");
            sb.AppendLine($"- 주민 호감: 첫 친구(10) {r.AffinityDay[1]}일 · 가까운 친구(40) {r.AffinityDay[2]}일 · 둘도 없는 사이(80) {r.AffinityDay[3]}일");
            sb.AppendLine($"- 하루 손님 최대 {r.MaxDayGuests}명");
            sb.AppendLine($"- 아침 편지 종류: " + string.Join(", ", r.Letters.Select(l => $"{l.Key} {l.Value}")) + $" · 서로 다른 글 {r.LetterTexts.Count}개");
            sb.AppendLine($"- 정산: 변화 있는 날 {r.EventfulDays} · 조용한 날 {r.QuietDays}");
            foreach (int d in new[] { 1, 2, 3, 5, 7, 14, 21 }) {
                sb.AppendLine($"  - {d}일째 정산: {r.DayLines[d]}");
            }
            return sb.ToString();
        }

        [Test]
        public void 부지런한_플레이와_캐주얼_플레이의_마을_성장표를_낸다() {
            var diligent = Run(Diligent, SimDays);
            var casual = Run(Casual, SimDays);
            TestContext.Out.WriteLine(Report(Diligent, diligent, SimDays));
            TestContext.Out.WriteLine(Report(Casual, casual, SimDays));
            Assert.Greater(diligent.StageDay[1], 0, "부지런한 플레이는 마을 단계에 닿아야 한다");
            Assert.LessOrEqual(diligent.StageDay[1], casual.StageDay[1] == 0 ? SimDays : casual.StageDay[1], "더 부지런하면 더 빨리 큰다");
        }

        [Test]
        public void 부지런한_플레이는_큰_마을이_2_3주_도시가_6_8주쯤이고_캐주얼은_더_늦다() {
            var diligent = Run(Diligent, SimDays);
            var casual = Run(Casual, SimDays);
            Assert.That(diligent.StageDay[2], Is.InRange(10, 28), "큰 마을은 2~3주 언저리");
            Assert.That(diligent.StageDay[3], Is.InRange(35, 70), "도시는 6~8주 언저리");
            Assert.Greater(casual.StageDay[2], diligent.StageDay[2], "캐주얼은 더 늦다");
            Assert.Greater(diligent.StageDay[3] - diligent.StageDay[2], 14, "큰 마을과 도시 사이가 2주 넘게 벌어져 커지는 느낌이 이어진다");
        }

        [Test]
        public void 부지런한_플레이는_칭호가_한_달_뒤에도_계속_생긴다() {
            var r = Run(Diligent, SimDays);
            Assert.GreaterOrEqual(r.TitleDay.Count, 14, "120일 안에 칭호 14개 이상 (나루터 개척은 모델에 없음)");
            Assert.IsTrue(r.TitleDay.ContainsKey("four_seasons") && r.TitleDay.ContainsKey("gifts_30"), "사계절 · 선물 칭호도 온다");
            Assert.GreaterOrEqual(r.TitleDay.Values.Count(d => d > 30), 3, "30일 뒤에도 새 칭호가 3개 이상 온다");
        }

        [Test]
        public void 점수와_단계는_하루가_지나도_줄지_않는다() {
            var r = Run(Diligent, SimDays);
            for (int d = 2; d <= SimDays; d++) {
                Assert.GreaterOrEqual(r.ScoreAt[d], r.ScoreAt[d - 1], d + "일째 점수가 줄었다");
            }
        }

        [Test]
        public void 첫_이웃_칭호는_첫_일주일_안에_온다() {
            var r = Run(Casual, SimDays);
            Assert.IsTrue(r.TitleDay.TryGetValue("first_neighbor", out int day), "캐주얼 플레이도 첫 이웃을 얻어야 한다");
            Assert.LessOrEqual(day, 7);
        }

        // ---------- 규칙의 한계 (확정) ----------
        [Test]
        public void 진열대는_6칸이라_하루_손님은_6명이_상한이고_북적이는_마을은_그_안에서_얻는다() {
            var life = LifeService.Empty;
            for (int i = 0; i < 12; i++) {
                life = LifeService.Gain(life, ItemId.Potato);
                life = LifeService.Display(life, ItemId.Potato);
            }
            Assert.AreEqual(ShopSlots, life.Stall.Count, "진열은 6칸까지");
            var log = VillageState.Fresh;
            while (life.Stall.Count > 0) {
                life = LivingService.SellOne(life, 3).state;
                log = VillageGrowthService.AddGuest(log);
            }
            Assert.AreEqual(6, log.DayGuests);
            var spec = TestConfig.Load().Village;
            var busy = spec.Titles.First(t => t.Rule == VillageTitleRules.DayGuests);
            Assert.LessOrEqual(busy.Count, log.DayGuests, "북적이는 마을은 진열 6칸으로 닿는 수여야 한다");
            Assert.IsTrue(VillageGrowthService.Refresh(log, spec, 0, NeighborState.None, 1, false).State.Titles.Any(t => t.Id == busy.Id), "하루 손님이 가득 차면 칭호를 얻는다");
        }

        [Test]
        public void 모두의_집은_주민_열두_명이_모두_와야_가능하다() {
            var spec = TestConfig.Load().Village;
            var everyone = spec.Titles.First(t => t.Id == "everyones_home");
            Assert.AreEqual(TestConfig.Load().Neighbors.Count, everyone.Count, "칭호 기준 인원 = 주민 수");
        }

        [Test]
        public void 대화만_하는_호감은_하루_1_소식_3_이라_친구까지_걸리는_날을_잰다() {
            int alone = DaysToAffinity(NeighborService.FriendAffinity, false);
            int giftDay = DaysToAffinity(NeighborService.FriendAffinity, true);
            TestContext.Out.WriteLine($"혼자 말만 걸 때 친구(10)까지 {alone}일, 좋아하는 선물 매일 {giftDay}일");
            Assert.LessOrEqual(alone, 10);
            Assert.LessOrEqual(giftDay, 3);
        }

        private static int DaysToAffinity(int goal, bool isGift) {
            var config = TestConfig.Load();
            var spec = config.Neighbors.First(n => n.Id == "bori");
            var state = NeighborState.None;
            for (int day = 1; day < 400; day++) {
                state = NeighborService.Roll(state, day, new[] { "grandma", "bori" });
                state = NeighborService.Talk(state, spec, day).State;
                if (isGift && NeighborService.Give(state, spec, spec.Likes, day) is Result<GiftOutcome, NeighborError>.Success ok) {
                    state = ok.Data.State;
                }
                if (state.Of("bori").Affinity >= goal) {
                    return day;
                }
            }
            return -1;
        }
    }
}
