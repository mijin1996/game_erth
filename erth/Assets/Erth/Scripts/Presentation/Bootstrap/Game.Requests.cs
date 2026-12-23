using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    /// <summary>Game 의 오늘의 의뢰: 아침에 정하고, 한 일을 세고, 끝나면 골드를 준다.</summary>
    public sealed partial class Game {
        public DailyRequestState Requests { get; private set; } = DailyRequestState.None;

        /// <summary>숲의 이야기 1페이지를 끝낸 다음 날 아침부터 의뢰가 있다.</summary>
        private bool RequestsUnlocked => Story.IsPageDone(0);

        /// <summary>아직 만들지 않은 활동(낚시 · 제작 · 선물)은 해금되지 않은 것으로 친다.</summary>
        private bool IsRequestKindUnlocked(RequestKind kind) {
            switch (kind) {
                case RequestKind.Wood:
                case RequestKind.Stone:
                case RequestKind.Purify:
                case RequestKind.Graze:
                    return true;
                case RequestKind.Combo:
                    return foundCombos.Count > 0;
                case RequestKind.Harvest:
                case RequestKind.Cook:
                    return Village.Count(LifeService.FieldId) > 0;
                default:
                    return false;
            }
        }

        private void RollRequests() {
            if (!RequestsUnlocked) {
                return;
            }
            Requests = DailyRequestService.Roll(DayNight.Clock.Day, IsRequestKindUnlocked, Requests.IsCollapsed);
        }

        private void RestoreRequests(DailyRequestState saved) {
            Requests = saved ?? DailyRequestState.None;
        }

        public void ToggleRequestsCollapsed() {
            Requests = Requests.WithCollapsed(!Requests.IsCollapsed);
            Save();
        }

        public void CountRequest(RequestKind kind, int amount = 1) {
            CountGoal(kind, amount);   // 의뢰가 열리기 전에도 갈래는 센다
            if (Requests.Day == 0) {
                return;
            }
            var step = DailyRequestService.Advance(Requests, kind, amount);
            Requests = step.State;
            foreach (var done in step.Completed) {
                Hud.Toast($"의뢰 완료: {DailyRequestService.SpecOf(done).Label} (+{DailyRequestService.SpecOf(done).Reward}골드)");
            }
            if (step.Gold > 0) {
                Wallet.Add("gold", step.Gold);
                Sfx.Play(Erth.Fx.SoundBank.Reward);
            }
            if (step.BonusEarned) {
                // 야간 레어 재료가 생기면 여기서 1개를 준다 (규칙은 daily-requests 명세)
                Hud.Toast("오늘의 의뢰를 모두 끝냈어요!");
            }
        }

        public void CountGraze() {
            Grazes++;
            CountRequest(RequestKind.Graze);
        }
    }
}
