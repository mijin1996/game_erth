using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 생활: 밭 농사 · 모닥불 요리 · 상점 진열 (규칙은 LifeService).</summary>
    public sealed partial class Game {
        private const float FieldReach = 0.9f;     // 밭 가운데에서 이 안이면 손이 닿는다 (칸)
        private const float KitchenReach = 1.8f;   // 모닥불

        public LifeState Life { get; private set; } = LifeService.Empty;
        public LifeScreen LifeScreen { get; private set; }
        private int seedChoice;   // 지금 계절 작물 2종 중 0 · 1
        private int dayWood, dayStone, lastWood, lastStone;   // 정산에 보여 줄 오늘 얻은 것
        private string soldNote = "", grownNote = "";

        public int AttackBonus => Life.Buff == (int)ItemId.Pie ? 1 : 0;
        public float SpeedBonus => Life.Buff == (int)ItemId.Bread ? 1.1f : 1f;
        public float ManaBonus => Life.Buff == (int)ItemId.Stirfry ? 1.5f : 1f;
        private int HpBonus => Life.Buff == (int)ItemId.Soup ? 1 : 0;

        public ItemId SeedCrop => LifeService.CropsOf(DayClockService.SeasonIndex(DayNight.Clock.Day))[seedChoice];

        /// <summary>손이 닿는 밭 (가장 가까운 것). 없으면 null.</summary>
        public PlacedBuilding FieldNear(Vector2 pos) {
            PlacedBuilding best = null;
            float bd = FieldReach;
            foreach (var b in Village.Buildings) {
                if (b.Id != LifeService.FieldId) {
                    continue;
                }
                float d = Vector2.Distance(pos, Map.TileCenter(b.X, b.Y));
                if (d <= bd) {
                    bd = d;
                    best = b;
                }
            }
            return best;
        }

        public bool NearKitchen(Vector2 pos) => Vector2.Distance(pos, Map.Fire) <= KitchenReach;

        /// <summary>공격 버튼: 밭 앞이면 심기 · 물 주기 · 거두기. 처리했으면 true.</summary>
        public bool TryFarm(PlayerController p) {
            var f = FieldNear(p.Position);
            if (f == null || Invasion.IsActive) {   // 침공 중에는 공격이 먼저
                return false;
            }
            var plot = LifeService.PlotAt(Life, f.X, f.Y);
            if (plot == null) {
                var crop = SeedCrop;
                if (Wallet.Get("gold") < LifeService.SeedPrice(crop)) {
                    Hud.Toast("씨앗 살 골드가 모자라요", ToastKind.Warn);
                    Sfx.Play("nomana");
                    return true;
                }
                Wallet.Add("gold", -LifeService.SeedPrice(crop));
                Life = LifeService.Plant(Life, f.X, f.Y, crop);
                p.Work();
                Fx.Dirt(Map.TileCenter(f.X, f.Y));
                Sfx.Play(Erth.Fx.SoundBank.Plant);
            } else if (LifeService.IsRipe(plot)) {
                Life = LifeService.Harvest(Life, f.X, f.Y);
                p.Work();
                Fx.Dirt(Map.TileCenter(f.X, f.Y));
                Collect(plot.Crop, Map.TileCenter(f.X, f.Y));
                if (GrowthService.HarvestCount(TalentLevelOf(TalentId.Farming), Random.value) > 1) {
                    Life = LifeService.Gain(Life, plot.Crop);
                    Collect(plot.Crop, Map.TileCenter(f.X, f.Y) + new Vector2(0f, 0.4f));
                }
                GainXp(XpSource.Harvest);
                RecordTalent(TalentId.Farming);
                CountRequest(RequestKind.Harvest);
                Sfx.Play(Erth.Fx.SoundBank.Harvest);
            } else if (!plot.Watered) {
                Life = LifeService.Water(Life, f.X, f.Y);
                p.Work();
                Fx.Sprinkle(Map.TileCenter(f.X, f.Y));
                Sfx.Play(Erth.Fx.SoundBank.Water);
            } else {
                return false;   // 오늘은 물을 줬다: 공격은 그대로
            }
            Save();
            return true;
        }

        /// <summary>속성 버튼: 빈 밭 앞이면 씨앗 바꾸기, 모닥불 앞이면 요리. 처리했으면 true.</summary>
        public bool TryLifeAction(PlayerController p) {
            var f = FieldNear(p.Position);
            if (f != null && LifeService.PlotAt(Life, f.X, f.Y) == null) {
                seedChoice = 1 - seedChoice;
                return true;
            }
            if (NearKitchen(p.Position)) {
                LifeScreen.OpenKitchen();
                return true;
            }
            return false;
        }

        /// <summary>지금 누를 수 있는 것 하나 (입력과 같은 우선순위: 상점 → 밭 → 모닥불). 없으면 null.</summary>
        public InteractionPrompt PromptFor(Vector2 pos) {
            if (NearStall(pos)) {
                return new InteractionPrompt(FestivalSpot + new Vector2(0f, 1f), new Vector2(2.7f, 2.2f), "기념품 받기", "");
            }
            if (GiftPrompt(pos) is InteractionPrompt gift) {
                return gift;
            }
            if (PlazaPrompt(pos) is InteractionPrompt plaza) {
                return plaza;
            }
            if (Wardrobe.NearShop(pos)) {
                var shop = Village.Find("shop");
                return AroundBuilding(shop, "옷 사기 · 팔기", "");
            }
            var house = HouseNear(pos);
            if (house != null) {
                return AroundBuilding(house, "잠자기", "");
            }
            if (SmithPrompt(pos) is InteractionPrompt smithPrompt) {
                return smithPrompt;
            }
            var f = Invasion.IsActive ? null : FieldNear(pos);
            if (f != null) {
                var plot = LifeService.PlotAt(Life, f.X, f.Y);
                if (plot == null) {
                    return AroundBuilding(f, $"{LifeService.NameOf(SeedCrop)} 심기 {LifeService.SeedPrice(SeedCrop)}G", "씨앗 바꾸기");
                }
                if (LifeService.IsRipe(plot)) {
                    return AroundBuilding(f, $"{LifeService.NameOf(plot.Crop)} 거두기", "");
                }
                string days = $"{plot.Days}/{LifeService.GrowDays(plot.Crop)}일";
                return AroundBuilding(f, plot.Watered ? "" : $"물 주기 {days}", "", plot.Watered ? $"자라는 중 {days}" : "");
            }
            if (Living.NearShore(pos) || SeaWaterSpot(pos) != null) {
                string fish = fishing.Phase == FishPhase.Biting ? "지금 당기기!" : IsFishing ? "기다리는 중" : "낚시하기";
                return new InteractionPrompt(pos + new Vector2(0f, 0.7f), new Vector2(1f, 1.6f), fish, "");   // 말풍선이 머리 위에 (이웃 말걸기와 같은 높이)
            }
            return NearKitchen(pos) ? new InteractionPrompt(Map.Fire, new Vector2(1.4f, 1.6f), "", "요리하기") : null;
        }

        private InteractionPrompt AroundBuilding(PlacedBuilding b, string attack, string element, string info = "") {
            int size = Data.FindBuilding(b.Id).Size;
            var center = Map.Tile(b.X + size / 2f, b.Y + size / 2f) + new Vector2(0f, 0.2f);
            return new InteractionPrompt(center, new Vector2(size + 0.2f, size + 0.6f), attack, element, info);
        }

        public void Cook(ItemId dish) {
            if (!LifeService.CanCook(Life, dish)) {
                return;
            }
            Life = LifeService.Cook(Life, dish);
            Found = LivingService.Mark(Found, dish);
            RecordDish(dish);
            cooked.Add(dish);
            Sfx.Play(Erth.Fx.SoundBank.Cook);
            GainXp(XpSource.Cook);
            RecordTalent(TalentId.Crafting);
            CountRequest(RequestKind.Cook);
            Save();
        }

        public void Eat(ItemId dish) {
            if (LifeService.CountOf(Life, dish) <= 0) {
                return;
            }
            int before = HpBonus;
            Life = LifeService.Eat(Life, dish);
            Sfx.Play(Erth.Fx.SoundBank.Eat);
            foreach (var p in Players) {
                p.SetMaxHp(p.MaxHp - before + HpBonus, true);
                if (dish == ItemId.Jam) {
                    p.Heal(2);
                }
            }
            Save();
        }

        public void Display(ItemId id) {
            Life = LifeService.Display(Life, id);
            Save();
        }

        public void ClearStall() {
            Life = LifeService.ClearStall(Life);
            Save();
        }

        // 하루가 끝남: 작물이 자라고 진열한 것이 팔리고 음식 버프가 끝난다
        private void LifeNewDay(int endedDay) {
            int hp = HpBonus;
            // 지나간 날의 사건(비 · 상인)으로 정산한다
            bool autoWater = Village.PowerOf("spring") >= 2 || DailyEventService.WatersFields(DailyEvent);
            var (state, baseGold) = LifeService.NextDay(Life, Village.PowerOf("shop"), autoWater,
                IsScaleActive ? (item, price) => ScaleService.Price(price, item, endedDay, Data.Scale) : (System.Func<ItemId, int, int>)null);
            int gold = GrowthService.CraftSaleGold(DailyEventService.SaleGold(baseGold, DailyEvent, Data.Events),
                TalentLevelOf(TalentId.Crafting));
            foreach (var id in Life.Stall) {
                daySold.Add((int)id);
            }
            daySoldGold += gold;
            CountGoal(GoalType.Sell, Life.Stall.Count);
            soldNote = SoldNote(daySold, daySoldGold);
            grownNote = GrownNote(Life, state);
            soldToday = daySoldGold > 0;
            Life = state;
            foreach (var p in Players) {
                p.SetMaxHp(p.MaxHp - hp);
            }
            if (gold > 0) {
                Wallet.Add("gold", gold);
            }
        }

        private static string SoldNote(IReadOnlyList<int> sold, int gold) {
            var counts = new SortedDictionary<ItemId, int>();
            foreach (ItemId id in sold) {
                counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
            }
            var names = new List<string>();
            foreach (var pair in counts) {
                names.Add($"{LifeService.NameOf(pair.Key)} {pair.Value}");
            }
            return names.Count == 0 ? "없음" : $"{string.Join(", ", names)} (+{gold}골드)";
        }

        private static string GrownNote(LifeState before, LifeState after) {
            int grown = 0, ripe = 0;
            foreach (var p in after.Plots) {
                var old = LifeService.PlotAt(before, p.X, p.Y);
                grown += old != null && p.Days > old.Days ? 1 : 0;
                ripe += LifeService.IsRipe(p) ? 1 : 0;
            }
            return $"{grown}칸 (거둘 수 있음 {ripe}칸)";
        }

        private void OnMoved(PlacedBuilding b, int oldX, int oldY) {
            if (b.Id == LifeService.FieldId) {
                Life = LifeService.MovePlot(Life, oldX, oldY, b.X, b.Y);
            }
        }
    }
}
