using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using Erth.World;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 하는 재미: 획득 연출 · 손님 · 주민 부탁 · 낚시 · 도감 (규칙은 LivingService).</summary>
    public sealed partial class Game {
        private const float CustomerEvery = 25f;
        private const float CustomerSpeed = 2f;
        private const float CustomerTalk = 1.5f;
        private static readonly string[] ResidentNames = { "할머니", "모모", "하루", "보리" };
        private static readonly string[] ResidentIds = { "grandma", "momo", "haru", "bori" };

        public LivingWorld Living { get; private set; }
        public int Found { get; private set; }
        private int deliveredDay, daySoldGold;
        private readonly List<int> daySold = new List<int>();
        private readonly List<ItemId> cooked = new List<ItemId>();

        // 낚시
        private FishingState fishing = FishingState.Idle;
        private Vector2 fishingFrom;

        // 손님: 0 없음 · 1 오는 중 · 2 고르는 중 · 3 가는 중
        private int customerStep;
        private float customerTimer;
        private Vector2 customerDoor, customerGoal;
        private HeroFrames customerFrames;

        private void ResetLiving() {
            Found = 0;
            deliveredDay = 0;
            daySoldGold = 0;
            daySold.Clear();
            cooked.Clear();
            fishing = FishingState.Idle;
            customerStep = 0;
            customerTimer = 0f;
        }

        private void RestoreLiving(SaveState s) {
            Found = s.Found;
            deliveredDay = s.DeliveredDay;
            daySoldGold = s.DaySoldGold;
            daySold.AddRange(s.DaySold ?? new int[0]);
        }

        private void UpdateLiving(float dt) {
            UpdateFishing(dt);
            UpdateCustomer(dt);
        }

        private void HideLivingPieces() {
            Living.bobber.gameObject.SetActive(false);
            Living.bite.gameObject.SetActive(false);
            Living.customer.gameObject.SetActive(false);
        }

        // ---------- 획득 연출 ----------
        private void Collect(ItemId id, Vector2 pos) {
            Found = LivingService.Mark(Found, id);
            Fx.PopItem(WorldArt.Item(id), pos, $"{LifeService.NameOf(id)} +1");
        }

        /// <summary>요리 화면을 닫으면 만든 것을 머리 위로 보여 준다.</summary>
        public void ShowCooked() {
            for (int i = 0; i < cooked.Count; i++) {
                Fx.PopItem(WorldArt.Item(cooked[i]), Players[0].Position + new Vector2(i * 0.5f, 0f), $"{LifeService.NameOf(cooked[i])} +1");
            }
            cooked.Clear();
        }

        // ---------- 낚시 ----------
        private bool IsDark => DayClockService.Phase(DayNight.Clock, Data.DayNight.Clock) >= DayPhase.Dusk;

        private bool fishingAtSea;

        public bool IsFishing => fishing.Phase != FishPhase.Idle;

        /// <summary>공격 버튼: 물가면 던지기 · 당기기. 처리했으면 true.</summary>
        public bool TryFish(PlayerController p) {
            if (!IsFishing) {
                Vector2? sea = SeaWaterSpot(p.Position);
                if ((!Living.NearShore(p.Position) && sea == null) || Invasion.IsActive) {
                    return false;
                }
                fishing = LivingService.Cast(Random.value);
                fishingAtSea = sea.HasValue;
                fishingFrom = p.Position;
                p.FaceTowards(sea.HasValue ? sea.Value - p.Position : Living.PondCenter - p.Position);
                Living.bobber.transform.position = sea ?? Vector2.Lerp(p.Position, Living.PondCenter, 0.6f);
                Living.bobber.gameObject.SetActive(true);
                Fx.Water(Living.bobber.transform.position);
                Sfx.Play(Erth.Fx.SoundBank.FishCast);
                return true;
            }
            var (next, happened) = LivingService.Reel(fishing);
            fishing = next;
            if (happened == FishEvent.Caught) {
                var fish = LivingService.Catch(fishingAtSea, DayClockService.SeasonIndex(DayNight.Clock.Day), IsDark);
                Life = LifeService.Gain(Life, fish);
                if (IsDark) {
                    RecordNightCatch();
                }
                p.Work();
                Fx.Splash(Living.bobber.transform.position);
                Collect(fish, p.Position);
                GainXp(XpSource.Fishing);
                Sfx.Play(Erth.Fx.SoundBank.FishCatch);
                Save();
            } else {
                Hud.Toast("너무 일찍 당겼어요");
                Sfx.Play(Erth.Fx.SoundBank.FishMiss);
            }
            EndFishing();
            return true;
        }

        private void EndFishing() {
            fishing = FishingState.Idle;
            Living.bobber.gameObject.SetActive(false);
            Living.bite.gameObject.SetActive(false);
        }

        private void UpdateFishing(float dt) {
            if (!IsFishing) {
                return;
            }
            if (Vector2.Distance(Players[0].Position, fishingFrom) > 0.3f) {
                EndFishing();
                return;
            }
            var (next, happened) = LivingService.Tick(fishing, dt);
            fishing = next;
            if (Living.bite.gameObject.activeSelf) {
                Living.bite.transform.localScale = Vector3.one * LivingWorld.BiteScale(Time.time);
            }
            if (happened == FishEvent.Bite) {
                Living.bite.transform.position = (Vector2)Living.bobber.transform.position + Vector2.up * 0.8f;
                Living.bite.gameObject.SetActive(true);
                Fx.Splash(Living.bobber.transform.position);
                Sfx.Play("alert");
            } else if (happened == FishEvent.Missed) {
                Hud.Toast("놓쳤어요");
                Sfx.Play(Erth.Fx.SoundBank.FishMiss);
                EndFishing();
            }
        }

        // ---------- 손님 ----------
        private void UpdateCustomer(float dt) {
            var customer = Living.customer;
            if (customerStep == 0) {
                var shop = Village.Find("shop");
                if (shop == null || Life.Stall.Count == 0 || Invasion.IsActive || IsDark || (customerTimer += dt) < CustomerEvery) {
                    return;
                }
                int size = Data.FindBuilding("shop").Size;
                customerGoal = Map.Tile(shop.X + size / 2f, shop.Y + size + 0.4f);
                var v = Data.World.Village;
                customerDoor = Map.Tile((v.X0 + v.X1) / 2f, v.Y1 + 1.5f);
                var look = Look.FromArray(new[] { Random.Range(0, 4), Random.Range(0, 6), Random.Range(0, 6), Random.Range(0, 4),
                    Random.Range(0, 6), Random.Range(0, 3), Random.Range(0, 3), 0, 0 }).Clamped(Data.Look);
                customerFrames = HeroArt.Build(look, Data.Look);
                customer.transform.position = customerDoor;
                customer.gameObject.SetActive(true);
                Living.bubble.font = Font;
                Living.bubble.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
                Living.bubble.text = "";
                customerStep = 1;
                return;
            }
            if (customerStep == 2) {
                customer.sprite = customerFrames.Front.Idle[0];
                if ((customerTimer += dt) >= CustomerTalk) {
                    BuyFromStall();
                    customerStep = 3;
                }
                return;
            }
            Vector2 pos = customer.transform.position;
            Vector2 goal = customerStep == 1 ? customerGoal : customerDoor;
            var way = goal - pos;
            customer.transform.position = Vector2.MoveTowards(pos, goal, CustomerSpeed * dt);
            bool side = Mathf.Abs(way.x) > Mathf.Abs(way.y);
            var frames = side ? customerFrames.Walk : way.y > 0f ? customerFrames.Back.Walk : customerFrames.Front.Walk;
            customer.sprite = frames[Mathf.FloorToInt(Time.time * 8f) % frames.Length];
            customer.flipX = side && way.x < 0f;
            if (way.sqrMagnitude > 0.01f) {
                return;
            }
            if (customerStep == 1) {
                customerStep = 2;
                customerTimer = 0f;
                customer.flipX = false;
                Living.bubble.text = Life.Stall.Count > 0 ? $"{LifeService.NameOf(Life.Stall[0])} 주세요" : "";
            } else {
                customer.gameObject.SetActive(false);
                customerStep = 0;
                customerTimer = 0f;
            }
        }

        private void BuyFromStall() {
            var (next, item, basePrice) = LivingService.SellOne(Life, Village.PowerOf("shop"));
            int gold = item == null ? 0 : DailyEventService.SaleGold(ScaledPrice(item.Value, basePrice), DailyEvent, Data.Events);
            if (item == null) {
                Living.bubble.text = "다음에 올게요";
                return;
            }
            Life = next;
            RecordVillageGuest();
            RecordSale();
            daySold.Add((int)item.Value);
            CountGoal(GoalType.Sell);
            daySoldGold += gold;
            soldToday = true;
            Wallet.Add("gold", gold);
            Living.bubble.text = "고마워요!";
            Fx.PopItem(WorldArt.Item(item.Value), Living.customer.transform.position, $"+{gold}골드");
            Sfx.Play("coin");
            Save();
        }

        // ---------- 주민 부탁 ----------
        private bool TryRequestOfDay(out int who, out ItemId item) {
            who = 0;
            item = 0;
            if (GuideService.IsActive(GuideProgress) || deliveredDay == DayNight.Clock.Day) {
                return false;
            }
            var present = new[] { true, true, Companion.Joined, Story.BoriHome };
            (who, item) = LivingService.RequestOf(DayNight.Clock.Day, DayClockService.SeasonIndex(DayNight.Clock.Day), present);
            return true;
        }

        /// <summary>오늘 부탁한 사람인가 (머리 위 표시).</summary>
        public bool IsRequester(string id) => TryRequestOfDay(out int who, out _) && ResidentIds[who] == id;

        /// <summary>말을 걸 때: 부탁한 것을 가졌으면 건넨다. 건넸으면 true.</summary>
        public bool TryDeliver(string id) {
            if (!TryRequestOfDay(out int who, out var item) || ResidentIds[who] != id) {
                return false;
            }
            if (LifeService.CountOf(Life, item) <= 0) {
                Hud.Toast($"{ResidentNames[who]}: {LifeService.NameOf(item)} 하나만 갖다 줄래?");
                return false;
            }
            int gold = LivingService.RequestReward(item);
            Life = LifeService.Give(Life, item);
            deliveredDay = DayNight.Clock.Day;
            CountGoal(GoalType.Deliver);
            Wallet.Add("gold", gold);
            Hud.Toast($"{ResidentNames[who]}: 고마워! +{gold}골드");
            Fx.PopItem(WorldArt.Item(item), Players[0].Position, $"+{gold}골드");
            Sfx.Play(Erth.Fx.SoundBank.Reward);
            Save();
            return true;
        }
    }
}
