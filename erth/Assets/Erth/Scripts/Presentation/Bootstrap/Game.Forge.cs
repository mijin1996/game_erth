using Erth.UI;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.World;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 대장간과 야간 재료: 밤 채집 지점 · 재료 얻기 · 강화 주문 · 아침 완성 (명세 add-seasonal-monsters-night-materials).</summary>
    public sealed partial class Game {
        private const string SmithId = "smith";
        private const float SmithReach = 2.4f;          // 대장간 앞에서 (칸)
        private const float SmithClickRadius = 1.8f;
        private const float OrderConfirmSeconds = 6f;   // 값을 보여 준 뒤 이 안에 한 번 더 누르면 주문
        private const float SpotAreaX0 = 20f, SpotAreaY0 = 3f, SpotAreaX1 = 35f, SpotAreaY1 = 29f;   // 몬스터가 나오는 숲 영역과 같다

        private ForgeState forge = ForgeState.None;
        private int spotDay;
        private int confirmWeapon = -1;
        private float confirmLeft;

        public ForgeState Forge => forge;
        /// <summary>본섬 달력 계절 번호 (봄 0 ~ 겨울 3).</summary>
        public int CurrentSeason => DayClockService.SeasonIndex(DayNight.Clock.Day);

        private void RestoreForge(ForgeState state) {
            forge = state ?? ForgeState.None;
            spotDay = 0;
            confirmWeapon = -1;
            NightSpot.ClearAll();
        }

        public int EnhanceLevelOf(string weaponId) {
            return forge.LevelOf(WeaponIndex(weaponId));
        }

        private int WeaponIndex(string weaponId) {
            for (int i = 0; i < Data.Weapons.Count; i++) {
                if (Data.Weapons[i].Id == weaponId) {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>야간 재료를 얻는다 (kind = 계절 번호).</summary>
        public void GainNightMaterial(int kind, int count, Vector2 at) {
            forge = forge.WithMaterial(kind, count);
            Fx.Play("page", at, 0f, "+" + count);
            Hud.Toast($"{SeasonMonsterService.MaterialName(kind)} +{count} (모두 {forge.TotalMaterials}개)");
        }

        public void PickNightSpot(int kind, Vector2 at) {
            Sfx.Play("coin");
            GainNightMaterial(kind, 1, at);
        }

        // 밤이 되면 그 계절 재료의 채집 지점 3곳이 생기고, 낮이 되면 남은 것이 사라진다
        private void UpdateNightSpots() {
            bool isNight = Phase == DayPhase.Night && !IsAway;
            if (!isNight) {
                if (NightSpot.Count > 0) {
                    NightSpot.ClearAll();
                }
                return;
            }
            int day = DayNight.Clock.Day;
            if (spotDay == day) {
                return;
            }
            spotDay = day;
            int season = CurrentSeason;
            foreach (var s in SeasonMonsterService.NightSpots(day, SpotAreaX0, SpotAreaY0, SpotAreaX1, SpotAreaY1)) {
                NightSpot.Spawn(Map.Tile(s.X, s.Y), season);
            }
            Hud.Toast($"밤 숲에 {SeasonMonsterService.MaterialName(season)}이(가) 반짝여요");
        }

        private void UpdateForge(float dt) {
            UpdateNightSpots();
            if (confirmLeft > 0f && (confirmLeft -= dt) <= 0f) {
                confirmWeapon = -1;
            }
        }

        private Vector2 SmithFront(PlacedBuilding b) {
            int size = Data.FindBuilding(SmithId).Size;
            return Map.Tile(b.X, b.Y + size) + new Vector2(size / 2f, -0.3f);
        }

        /// <summary>대장간 앞이면 다음 강화와 드는 값을 키 안내로 보여 준다 (클릭하면 TryForge 가 값을 한 번 더 보여 주고 주문).</summary>
        private InteractionPrompt SmithPrompt(Vector2 pos) {
            var smith = Village.Find(SmithId);
            int weapon = smith == null || IsAway ? -1 : WeaponIndex(Players[0].WeaponId);
            if (weapon < 0 || Vector2.Distance(pos, SmithFront(smith)) > SmithReach) {
                return null;
            }
            var (action, info) = RecordStatus.ForgePrompt(Data.Weapons[weapon].Name, forge.LevelOf(weapon), forge.HasOrder, forge.TotalMaterials);
            return AroundBuilding(smith, action, "", info);
        }

        /// <summary>대장간 앞에서 공격 키(클릭): 들고 있는 무기의 다음 강화를 보여 주고, 한 번 더 누르면 주문한다.</summary>
        public bool TryForge(PlayerController p, Vector2? click) {
            var smith = Village.Find(SmithId);
            if (smith == null || IsAway || Vector2.Distance(p.Position, SmithFront(smith)) > SmithReach) {
                return false;
            }
            float half = Data.FindBuilding(SmithId).Size / 2f;
            if (!Input.PointerTarget.Hits(click, Map.Tile(smith.X + half, smith.Y + half), SmithClickRadius)) {
                return false;
            }
            int weapon = WeaponIndex(p.WeaponId);
            if (weapon < 0) {
                return false;
            }
            string name = Data.Weapons[weapon].Name;
            if (forge.HasOrder) {
                Hud.Toast($"대장장이: {Data.Weapons[forge.Pending].Name} +{forge.LevelOf(forge.Pending) + 1} 강화 중이에요 — 내일 아침에 찾아가요");
                return true;
            }
            int next = forge.LevelOf(weapon) + 1;
            if (next > ForgeService.MaxLevel) {
                Hud.Toast($"{name}은(는) 더 올릴 수 없어요 (+{ForgeService.MaxLevel})");
                return true;
            }
            var cost = ForgeService.CostFor(next);
            if (confirmWeapon != weapon) {
                confirmWeapon = weapon;
                confirmLeft = OrderConfirmSeconds;
                string rare = cost.Rare > 0 ? $" · 야간 재료 {cost.Rare}(가진 {forge.TotalMaterials})" : "";
                Hud.Toast($"{name} +{next}: 골드 {cost.Gold} · 돌 {cost.Stone}{rare} — 한 번 더 누르면 주문해요");
                return true;
            }
            confirmWeapon = -1;
            confirmLeft = 0f;
            if (ForgeService.Order(forge, weapon, Wallet) is Result<ForgeState, ForgeError>.Success ok) {
                forge = ok.Data;
                Sfx.Play(Erth.Fx.SoundBank.Upgrade);
                Hud.Toast($"{name} +{next} 주문! 자고 일어나면 완성돼요");
                Save();
            } else {
                Hud.Toast($"{name} +{next}: 골드 · 돌 · 야간 재료가 모자라요", ToastKind.Warn);
            }
            return true;
        }

        /// <summary>다음 날 아침: 주문한 무기가 한 단계 오른다. 알릴 말을 돌려준다(없으면 빈 글자).</summary>
        private string ForgeNewDay() {
            var done = ForgeService.Complete(forge);
            forge = done.State;
            if (done.Weapon < 0) {
                return "";
            }
            return $"대장간: {Data.Weapons[done.Weapon].Name} +{forge.LevelOf(done.Weapon)} 완성!";
        }
    }
}
