using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using Erth.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Erth {
    /// <summary>Game 의 계절 행사와 옷 보상 (명세 add-season-festival).</summary>
    public sealed partial class Game {
        private const float HatPopOffset = 0.9f;   // 기념품 옆에 모자 그림 (칸)
        private const float FestivalReach = 1.8f;
        private static readonly Vector2 FestivalOffset = new Vector2(3.5f, 0f);   // 모닥불 오른쪽 (칸)
        private static readonly string[] SEASON_COLORS = { "#ff8fb1", "#ffd23f", "#e8803a", "#7fb8ff" };

        private GameObject festivalStall;
        private int announcedFestivalDay, stallSeason = -1;

        /// <summary>받은 기념품 (계절마다 1비트).</summary>
        public int Keepsakes { get; private set; }

        private Vector2 FestivalSpot => Map.Fire + FestivalOffset;
        private bool IsFestivalNow => SeasonEventService.IsFestivalTime(DayNight.Clock.Day, Phase);

        private void RestoreFestival(int keepsakes) {
            Keepsakes = keepsakes;
            announcedFestivalDay = 0;
            if (festivalStall != null) {
                festivalStall.SetActive(false);
            }
        }

        private void UpdateFestival() {
            bool on = IsFestivalNow;
            int day = DayNight.Clock.Day;
            if (on) {
                ShowStall(DayClockService.SeasonIndex(day));
            }
            if (festivalStall != null) {
                festivalStall.SetActive(on);
            }
            if (on && announcedFestivalDay != day && !Dialogue.IsOpen) {
                announcedFestivalDay = day;
                string name = SeasonEventService.EventName(DayClockService.SeasonIndex(day));
                Hud.Toast($"오늘은 {name}! 밤이 되기 전에 모닥불 옆 좌판에 들러요");
                Sfx.Play(Erth.Fx.SoundBank.Reward);
                Fx.Play("spawn", FestivalSpot);
            }
        }

        // 계절이 바뀌면 깃발 색만 다시 그린다
        private void ShowStall(int season) {
            if (festivalStall == null) {
                festivalStall = new GameObject("Festival Stall", typeof(SortingGroup), typeof(SpriteRenderer));
                festivalStall.transform.position = FestivalSpot;
                festivalStall.AddComponent<YSort>().isStatic = true;
            }
            if (stallSeason == season) {
                return;
            }
            stallSeason = season;
            // 파일 그림이 있으면 그것을, 없으면 계절 깃발 색으로 그린 좌판을 쓴다
            var picture = FileArt.Stall();
            festivalStall.GetComponent<SpriteRenderer>().sprite = picture != null ? picture : StallSprite(Pal.Hex(SEASON_COLORS[season]));
            // 그림마다 기준점이 달라서, 발이 바닥에 닿게 맞춘다
            float lift = picture != null ? -picture.bounds.min.y : 0f;
            festivalStall.transform.position = FestivalSpot + Vector2.up * lift;
        }

        private static Sprite StallSprite(Color32 flag) {
            var p = new PixelCanvas(40, 32);
            var wood = Pal.Hex("#8a5a2b");
            p.Rect(3, 6, 2, 24, wood);
            p.Rect(35, 6, 2, 24, wood);
            p.Rect(3, 7, 34, 1, wood);
            for (int i = 0; i < 6; i++) {
                p.Rect(5 + i * 5, 8, 4, 3, i % 2 == 0 ? flag : (Color32)Pal.White);
                p.Rect(6 + i * 5, 11, 2, 2, i % 2 == 0 ? flag : (Color32)Pal.White);
            }
            p.Rect(6, 20, 28, 3, Pal.Hex("#c89456"));
            p.Rect(7, 23, 26, 7, wood);
            p.Rect(11, 16, 4, 4, flag);
            p.Rect(18, 14, 5, 6, Pal.Gold);
            p.Rect(27, 17, 4, 3, flag);
            return p.ToSprite(new Vector2(0.5f, 0f));
        }

        private bool NearStall(Vector2 pos) => IsFestivalNow && Vector2.Distance(pos, FestivalSpot) <= FestivalReach;

        /// <summary>공격 버튼: 행사 좌판 앞이면 기념품 받기. 처리했으면 true.</summary>
        public bool TryFestival(PlayerController p) {
            if (!NearStall(p.Position)) {
                return false;
            }
            switch (SeasonEventService.Receive(DayNight.Clock.Day, Phase, Keepsakes)) {
                case Result<Keepsake, FestivalError>.Success ok:
                    Keepsakes = SeasonEventService.With(Keepsakes, ok.Data.Season);
                    string extra = GiveClothes(ok.Data.Gift);
                    if (ok.Data.CompletesYear) {
                        extra += " · 한 해를 다 모았어요!" + GiveClothes(SeasonEventService.YearGift);
                    }
                    Hud.Toast($"행사 기념 — {ok.Data.Name}!{extra}");
                    Fx.Play("spawn", FestivalSpot);
                    if (FileArt.Souvenir(ok.Data.Season) is Sprite souvenir) {
                        Fx.PopItem(souvenir, p.Position, ok.Data.Name);
                    }
                    if (FileArt.SeasonHat(ok.Data.Season) is Sprite hat) {
                        Fx.PopItem(hat, p.Position + Vector2.right * HatPopOffset, "");
                    }
                    Sfx.Play(Erth.Fx.SoundBank.Reward);
                    Save();
                    break;
                default:
                    Hud.Toast("이번 계절 기념품은 이미 받았어요", ToastKind.Warn);
                    break;
            }
            return true;
        }

        /// <summary>옷을 옷장에 넣고 알림에 붙일 글을 돌려준다. 빈 모자 · 소품 자리면 바로 쓴다.</summary>
        private string GiveClothes(WardrobeGift gift) {
            if (gift == null) {
                return "";
            }
            if (Owned.Has(gift.Part, gift.Index)) {
                int gold = WardrobeService.PriceOf(gift.Part);
                Wallet.Add("gold", gold);
                return $" · +{gold}골드";
            }
            BuyLook(gift.Part, gift.Index);
            bool emptySlot = (gift.Part == LookPart.Hat || gift.Part == LookPart.Accessory) && PlayerLook.Get(gift.Part) == 0;
            if (emptySlot) {
                ChangeLook(PlayerLook.With(gift.Part, gift.Index));
            }
            return $" · 옷장에 {CreatorSteps.NameOf(gift.Part, gift.Index, Data.Look)}";
        }
    }
}
