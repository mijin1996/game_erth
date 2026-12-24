using Erth.Domain.Service;
using UnityEngine;

namespace Erth {
    public partial class Game {
        private const float CampfireReachPx = 24f;

        private float campfireSeconds;

        /// <summary>숲의 이야기 1페이지를 끝낼 때까지 몬스터가 약하고 적다 (모든 난이도).</summary>
        public bool IsEarlyProtected => EarlyProtectionService.IsActive(Story.IsPageDone(0));

        /// <summary>모닥불 옆에 서 있으면 체력이 조금씩 돌아온다.</summary>
        private void UpdateCampfire(float dt) {
            var p = Players[0];
            bool isNear = !p.IsDown && Vector2.Distance(p.Position, Map.Fire) <= CampfireReachPx * Map.Px;
            var step = CampfireService.Tick(campfireSeconds, isNear, p.Hp < p.MaxHp, dt);
            campfireSeconds = step.seconds;
            if (step.heal) {
                p.Heal(1);
            }
        }
    }
}
