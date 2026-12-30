using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 주민 소식 · 생일 · 선물 (명세 update-neighbor-news-gifts).</summary>
    public sealed partial class Game {
        private const float GiftConfirmSeconds = 3f;

        private NeighborState neighbors = NeighborState.None;
        private int announcedNeighborDay;
        private string armedGift;
        private float armedUntil;

        private bool NeighborsOpen => Story.Stage >= StoryStage.Book;   // 하루를 만난 뒤부터

        /// <summary>이웃 창을 열 수 있는 때 (하루를 만난 뒤부터).</summary>
        public bool HasNeighbors => NeighborsOpen;

        /// <summary>이웃 창의 카드들 — 모든 주민, 아직 못 만난 주민은 가려서.</summary>
        public List<FriendCard> FriendCardList() {
            var here = PresentNeighbors();
            int day = DayNight.Clock.Day;
            return Data.Neighbors.Select(n => FriendCards.Of(n, here.Contains(n.Id), neighbors, day, RegionNameOf, HomeService.GiftFor(Data.Furniture, n.Id) != null)).ToList();
        }

        private string RegionNameOf(string id) {
            return Data.Regions.Find(id)?.Name;
        }

        private void RestoreNeighbors(NeighborState state) {
            neighbors = state ?? NeighborState.None;
            announcedNeighborDay = 0;
            armedGift = null;
        }

        private List<string> PresentNeighbors() {
            return Data.Neighbors.Where(n => IsNeighborHome(n.Id)).Select(n => n.Id).ToList();
        }

        // 구해야 사는 주민(수 · 도리)은 구한 뒤부터, 시장에 사는 모리 · 루루는 시장 나루터를 고친 뒤부터
        private bool IsNeighborHome(string id) {
            switch (id) {
                case "bori": return Story.BoriHome;
                case "sue":
                case DoriId: return regions.HasCleared(id);
                case SoraId: return regions.Contains(SeaId);
                case PipiId: return regions.HasCleared(id);
                case "con":
                case "dudu":
                case "byeol": return regions.Contains(PatternService.RegionId);
                case "mori":
                case RuruId: return regions.Contains(MarketService.RegionId);
                default: return true;
            }
        }

        private NeighborSpec PresentSpec(string id) {
            return NeighborsOpen && PresentNeighbors().Contains(id) ? Data.Neighbors.First(n => n.Id == id) : null;
        }

        // 마을에 새로 온 이웃의 도착 장면 — 한 번에 한 명, 다른 대사가 끝난 뒤 (명세 add-resident-arrival)
        private void UpdateWelcome() {
            if (!NeighborsOpen || Dialogue.IsOpen) {
                return;
            }
            foreach (var spec in Data.Neighbors.Where(n => IsNeighborHome(n.Id))) {
                if (!NeighborService.IsWelcomePending(neighbors, spec)) {
                    continue;
                }
                neighbors = NeighborService.Welcome(neighbors, spec);
                Dialogue.Show(NeighborService.WelcomeLines(spec).Select(t => new DialogueLine(spec.Name, t)).ToArray(), null);
                if (NeighborService.PerkToast(spec) is string perk) {
                    Hud.Toast(perk);
                }
                Sfx.Play(Erth.Fx.SoundBank.Reward);
                Save();
                return;
            }
        }

        // 이웃집을 짓고 집 없는 이웃이 있으면 한 명이 이사한다 — 호감 +10 (명세 add-neighbor-house)
        private void UpdateMoveIn() {
            if (!NeighborsOpen || Dialogue.IsOpen) {
                return;
            }
            var spec = NeighborService.NextToHouse(neighbors, Data.Neighbors, PresentNeighbors(), Village.Count(NeighborService.HouseId));
            if (spec == null) {
                return;
            }
            neighbors = NeighborService.MoveIn(neighbors, spec);
            Dialogue.Show(NeighborService.MoveInLines(spec).Select(t => new DialogueLine(spec.Name, t)).ToArray(), null);
            Hud.Toast($"{spec.Name}이(가) 이웃집에 이사했어요 · 호감 +{NeighborService.HouseAffinity}");
            Sfx.Play(Erth.Fx.SoundBank.Reward);
            Save();
        }

        private void UpdateNeighbors() {
            UpdateWelcome();
            UpdateMoveIn();
            int day = DayNight.Clock.Day;
            if (!NeighborsOpen || announcedNeighborDay == day || Dialogue.IsOpen) {
                return;
            }
            announcedNeighborDay = day;
            var present = PresentNeighbors();
            neighbors = NeighborService.Roll(neighbors, day, present);
            var today = NeighborService.BirthdayOf(day, Data.Neighbors, present);
            var tomorrow = NeighborService.BirthdayOf(day + 1, Data.Neighbors, present);
            if (today != null) {
                Hud.Toast($"오늘은 {today.Name}의 생일이에요 — 곁에서 선물해 보세요");
                if (Players[0] != null && FileArt.Cake() is Sprite cake) {
                    Fx.PopItem(cake, Players[0].Position, "생일");
                }
            }
            if (tomorrow != null) {
                Hud.Toast($"내일은 {tomorrow.Name}의 생일이에요");
            }
            int waiting = NeighborService.WaitingCount(neighbors, Data.Neighbors, present);
            if (waiting > 0) {
                Hud.Toast($"집을 기다리는 이웃이 {waiting}명 있어요 — 이웃집을 지어 주세요");
            }
            if (!neighbors.IsNewsHeard && PresentSpec(neighbors.News) is NeighborSpec news) {
                Hud.Toast($"{news.Name}에게 소식이 있어요");
            }
        }

        /// <summary>머리 위 표시: 생일인 주민.</summary>
        public bool IsBirthday(string id) => PresentSpec(id) is NeighborSpec s && NeighborService.IsBirthday(s, DayNight.Clock.Day);

        /// <summary>머리 위 표시: 안 들은 소식이 있는 주민.</summary>
        public bool HasNews(string id) {
            return neighbors.News == id && !neighbors.IsNewsHeard && neighbors.Day == DayNight.Clock.Day && PresentSpec(id) != null;
        }

        /// <summary>말을 걸 때: 안 들은 소식이 있으면 들려주고 true. 그날 첫 대화는 호감만 오른다.</summary>
        public bool TryNeighborNews(string id) {
            var spec = PresentSpec(id);
            if (spec == null) {
                return false;
            }
            if (TryNeighborReward(spec)) {
                return true;
            }
            var talk = NeighborService.Talk(neighbors, spec, DayNight.Clock.Day);
            neighbors = talk.State;
            if (talk.News == null) {
                return false;
            }
            Dialogue.Show(new[] { new DialogueLine(spec.Name, talk.News) }, null);
            Hud.Toast($"{spec.Name} 호감 +{NeighborService.NewsAffinity} ({neighbors.Of(id).Affinity}/{NeighborService.MaxAffinity})");
            Save();
            return true;
        }

        // 곁에 있는 주민에게 지금 줄 수 있는 것. 오늘 이미 줬거나 가진 것이 없으면 false (속성 버튼은 원래대로)
        private bool GiftAt(Vector2 pos, out NeighborSpec spec, out ItemId item, out Vector2 at) {
            item = 0;
            string who = Director.NpcNear(pos, out at);
            if (who == null && RegionView.NpcNear(pos) is Erth.Story.Npc regionNpc) {   // 수 · 도리 · 모리 · 루루
                who = regionNpc.Id;
                at = regionNpc.transform.position;
            }
            spec = PresentSpec(who);
            if (spec == null || neighbors.Of(spec.Id).GiftDay == DayNight.Clock.Day) {
                return false;
            }
            var choice = NeighborService.GiftChoice(spec, id => LifeService.CountOf(Life, id));
            item = choice ?? 0;
            return choice != null;
        }

        private InteractionPrompt GiftPrompt(Vector2 pos) {
            if (!GiftAt(pos, out var spec, out var item, out var at)) {
                return null;
            }
            bool armed = armedGift == spec.Id && Time.time < armedUntil;
            string label = armed ? $"한 번 더: {LifeService.NameOf(item)} 드리기" : $"{LifeService.NameOf(item)} 선물";
            return new InteractionPrompt(at + new Vector2(0f, 0.7f), new Vector2(1.2f, 1.6f), "", label);
        }

        /// <summary>속성 버튼: 주민 곁이면 선물. 잘못 누르지 않게 두 번 눌러야 건넨다. 처리했으면 true.</summary>
        public bool TryGift(PlayerController p) {
            if (!GiftAt(p.Position, out var spec, out var item, out _)) {
                return false;
            }
            if (armedGift != spec.Id || Time.time >= armedUntil) {
                armedGift = spec.Id;
                armedUntil = Time.time + GiftConfirmSeconds;
                return true;
            }
            armedGift = null;
            if (NeighborService.Give(neighbors, spec, item, DayNight.Clock.Day) is Result<GiftOutcome, NeighborError>.Success ok) {
                neighbors = ok.Data.State;
                RecordVillageGift();
                Life = LifeService.Give(Life, item);
                string extra = "";
                if (ok.Data.IsFavorite) {
                    Wallet.Add("gold", spec.ThanksGold);
                    extra += $" · 감사 {spec.ThanksGold}골드";
                }
                if (ok.Data.IsFirstBirthday) {
                    extra += GiveClothes(spec.Clothes);
                }
                Hud.Toast($"{spec.Name} 호감 +{ok.Data.Gain} ({neighbors.Of(spec.Id).Affinity}/{NeighborService.MaxAffinity}){extra}");
                Fx.PopItem(WorldArt.Item(item), p.Position, $"+{ok.Data.Gain}");
                Sfx.Play(Erth.Fx.SoundBank.Reward);
                Save();
            }
            return true;
        }
    }
}
