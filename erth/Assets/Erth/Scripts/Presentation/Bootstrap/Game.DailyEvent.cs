using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.World;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 하루 사건: 아침에 정하고, 알리고, 연출과 보상을 잇는다 (규칙은 DailyEventService).</summary>
    public sealed partial class Game {
        private const float RainInterval = 0.12f;
        private const float GlintInterval = 0.6f;
        private const float RainHalfWidth = 170f;    // 픽셀: 화면을 덮는 빗방울 범위
        private const float RainHalfHeight = 100f;
        private const int GoldPerCoin = 3;

        public DailyEventState DailyEvent { get; private set; } = DailyEventState.None;
        private string eventNotice = "";
        private float eventFxTimer;

        public bool IsRaining => DailyEventService.WatersFields(DailyEvent);
        public bool IsGoldenWaiting => DailyEvent.Kind == DailyEventKind.GoldenSlime && !DailyEvent.IsClaimed;

        private void RestoreDailyEvent(DailyEventState saved) {
            DailyEvent = saved ?? DailyEventState.None;
            eventNotice = "";
            eventFxTimer = 0f;
        }

        /// <summary>아침(과 이어 하기) 때 오늘 사건을 정한다. 같은 날이면 바뀌지 않는다.</summary>
        private void RollDailyEvent() {
            int day = DayNight.Clock.Day;
            DailyEvent = DailyEventService.Roll(DailyEvent, day, Data.Events, Village.PowerOf("shop") > 0,
                Village.Count(LifeService.FieldId) > 0, DailyEventService.PickByDay(day));
            eventNotice = (Data.Events.LineOf(DailyEvent.Kind) + "\n" + ScaleNotice()).Trim();
            if (IsRaining) {
                foreach (var plot in Life.Plots) {
                    Life = LifeService.Water(Life, plot.X, plot.Y);
                }
            }
        }

        private void UpdateDailyEvent(float dt) {
            // 정산 · 대화 창에 가려지지 않게 화면이 다시 흐를 때 알린다
            if (eventNotice.Length > 0 && !Dialogue.IsOpen) {
                Hud.Toast(eventNotice);
                eventNotice = "";
            }
            eventFxTimer -= dt;
            if (IsRaining) {
                Rain();
            } else if (DailyEvent.Kind == DailyEventKind.RiftTreasure && !DailyEvent.IsClaimed) {
                UpdateRiftTreasure();
            }
        }

        private void Rain() {
            if (eventFxTimer > 0f) {
                return;
            }
            eventFxTimer = RainInterval;
            var offset = new Vector2(Random.Range(-RainHalfWidth, RainHalfWidth), Random.Range(-RainHalfHeight, RainHalfHeight));
            Fx.Sprinkle((Vector2)Cam.transform.position + offset * Map.Px);
        }

        private void UpdateRiftTreasure() {
            var rifts = Data.World.Rifts;
            int i = DailyEventService.RiftIndex(DailyEvent.Day, rifts.Count);
            if (i < 0) {
                return;
            }
            Vector2 spot = Map.Tile(rifts[i].X, rifts[i].Y);
            if (eventFxTimer <= 0f) {
                eventFxTimer = GlintInterval;
                Fx.Sparkle(spot, Enemy.GoldenGlow);
            }
            var near = NearestActive(spot);
            if (near == null || Vector2.Distance(near.Position, spot) > Data.Events.TreasureRadius * Map.Px) {
                return;
            }
            if (ClaimDailyEvent(DailyEventKind.RiftTreasure)) {
                Wallet.Add("gold", Data.Events.TreasureGold);
                Sfx.Play(Erth.Fx.SoundBank.Reward);
                Hud.Toast($"균열 보물을 찾았어요! 골드 +{Data.Events.TreasureGold}");
                Save();
            }
        }

        /// <summary>황금 잿방울을 잡음: 그날 첫 한 마리만 덤 골드를 흘린다.</summary>
        public void OnGoldenDefeated(Vector2 pos) {
            if (!ClaimDailyEvent(DailyEventKind.GoldenSlime)) {
                return;
            }
            for (int left = Data.Events.GoldenGold; left > 0; left -= GoldPerCoin) {
                Pickup.Spawn(pos, "gold", Mathf.Min(GoldPerCoin, left));
            }
            Hud.Toast("황금 잿방울을 잡았어요!");
            Save();
        }

        private bool ClaimDailyEvent(DailyEventKind kind) {
            if (DailyEventService.Claim(DailyEvent, kind) is not Result<DailyEventState, DailyEventError>.Success ok) {
                return false;
            }
            DailyEvent = ok.Data;
            return true;
        }
    }
}
