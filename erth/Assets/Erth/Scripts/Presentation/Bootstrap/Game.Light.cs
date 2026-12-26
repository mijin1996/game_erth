using Erth.UI;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 어둠과 불빛: 등불 켜기 · 불빛 안 회복 · 괴물 막기 (명세 add-volume-4-festival-story).</summary>
    public sealed partial class Game {
        private const string LampBuildingId = "lamp";

        private LanternState light = LanternState.None;
        private float lightHealSeconds;

        public LanternState Light => light;
        public LightSpec LightSpec => Data.Light;

        private void RestoreLight(LanternState state) {
            light = state ?? LanternState.None;
            lightHealSeconds = 0f;
        }

        /// <summary>지역 칸 좌표(위에서 아래로 y)로 바꾼 월드 위치.</summary>
        public GridPoint RegionLocal(Vector2 worldPos) {
            var region = CurrentRegion;
            var local = worldPos - RegionOrigin(region);
            return new GridPoint(local.x, region.Height - local.y);
        }

        /// <summary>어두운 지역에서 건설 키: 서 있는 자리에 등불을 켠다 (가로등 값). 어두운 곳이 아니면 false.</summary>
        public bool TryLight(PlayerController p) {
            if (!IsAway || !CurrentRegion.IsDark) {
                return false;
            }
            var lamp = Data.FindBuilding(LampBuildingId);
            var result = LightService.Light(CurrentRegion, Data.Light, light, RegionLocal(p.Position));
            if (result is Result<LanternState, LightError>.Failure fail) {
                Hud.Toast(LightService.Notice(fail.Error), ToastKind.Warn);
                return true;
            }
            if (Wallet.Spend(lamp.BaseCost) is Result<Unit, WalletError>.Failure) {
                Hud.Toast("등불을 켜려면 돌 " + lamp.BaseCost[0].Amount + "개가 필요해요", ToastKind.Warn);
                return true;
            }
            light = ((Result<LanternState, LightError>.Success)result).Data;
            Fx.Play("page", p.Position, 0f, "LIGHT");
            Sfx.Play("coin");
            Hud.Toast("등불을 켰어요 — 불빛 안은 안전해요");
            Save();
            return true;
        }

        /// <summary>그 월드 위치가 등불 안인가.</summary>
        public bool IsInLight(Vector2 worldPos) {
            var at = RegionLocal(worldPos);
            return LightService.IsSafe(Data.Light, light, regions.CurrentId, at.X, at.Y);
        }

        /// <summary>어두운 지역에서 등불 안에 서 있으면 체력이 조금씩 돌아온다.</summary>
        private void UpdateLight(float dt) {
            if (!CurrentRegion.IsDark) {
                return;
            }
            var p = Players[0];
            var step = CampfireService.Tick(lightHealSeconds, !p.IsDown && IsInLight(p.Position), p.Hp < p.MaxHp, dt);
            lightHealSeconds = step.seconds;
            if (step.heal) {
                p.Heal(1);
            }
        }

        /// <summary>어두운 곳 어둡기 0~1 를 칸 좌표로 (화면 덮개용). 주인공 곁 작은 빛 포함.</summary>
        public float DarknessAt(float tx, float ty, IReadOnlyList<GridPoint> heroes) {
            return LightService.Darkness(Data.Light, light, regions.CurrentId, tx, ty, heroes);
        }
    }
}
