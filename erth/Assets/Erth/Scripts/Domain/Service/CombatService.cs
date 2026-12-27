using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum BulletContact {
        None,
        Hit,
        Graze
    }

    /// <summary>전투·생성 규칙 숫자 계산 (순수 함수). 거리 단위는 데이터와 같은 픽셀.</summary>
    public static class CombatService {
        public static BulletContact Contact(float distance, RulesSpec r, bool invulnerable, bool alreadyGrazed, bool canGraze) {
            if (distance < r.HitRadius && !invulnerable) {
                return BulletContact.Hit;
            }
            if (distance < r.GrazeRadius && !alreadyGrazed && canGraze) {
                return BulletContact.Graze;
            }
            return BulletContact.None;
        }

        public static int GrazeGold(RulesSpec r, bool night) {
            return r.GrazeGold * (night ? r.NightGrazeMultiplier : 1);
        }

        public static int Damage(GameConfig c, WeaponSpec weapon, int smithLevel, int enhanceLevel = 0) {
            var smith = c.FindBuilding("smith");
            int perLevel = smith == null ? 1 : (int)Math.Round(smith.Value);
            return c.Player.BaseDamage + smithLevel * perLevel + weapon.DamageBonus + ForgeService.AttackBonus(enhanceLevel);
        }

        /// <summary>해금 조건: 이야기 완성이 필요한 무기는 그것부터, 건물이 있으면 그 건물을 지어야 한다.</summary>
        public static List<string> UnlockedWeapons(GameConfig c, Func<string, int> levelOf, bool storyDone = false,
            IReadOnlyCollection<string> completedVolumes = null) {
            var list = new List<string>();
            foreach (var w in c.Weapons) {
                bool storyOk = !w.UnlockAfterStory || storyDone;
                bool buildingOk = string.IsNullOrEmpty(w.UnlockBuilding) || levelOf(w.UnlockBuilding) > 0;
                bool volumeOk = string.IsNullOrEmpty(w.UnlockVolume) || (completedVolumes != null && System.Linq.Enumerable.Contains(completedVolumes, w.UnlockVolume));
                if (storyOk && buildingOk && volumeOk) {
                    list.Add(w.Id);
                }
            }
            return list;
        }

        /// <summary>구르기가 끝난 지 secondsSinceRoll 초 안이면 더해지는 공격력 (쌍단검). 구른 적이 없으면(음수) 0.</summary>
        public static int RollBonus(WeaponSpec w, float secondsSinceRoll) {
            return w.RollBonusDamage > 0 && secondsSinceRoll >= 0f && secondsSinceRoll <= w.RollBonusSeconds ? w.RollBonusDamage : 0;
        }

        /// <summary>약점 속성이면 배수만큼 (올림) 더 아프다.</summary>
        public static int WeakDamage(EnemySpec e, string element, int damage) {
            if (string.IsNullOrEmpty(e.WeakTo) || e.WeakTo != element) {
                return damage;
            }
            return (int)Math.Ceiling(damage * e.WeakScale - 0.0001f);
        }

        /// <summary>창 판정: 바라보는 쪽 along(앞 거리) · across(옆 거리)가 사각형 안인지. pad는 큰 몸집의 여유.</summary>
        public static bool InLineReach(WeaponSpec w, float along, float across, float pad) {
            if (!w.IsLine) {
                return false;
            }
            return along >= 0f && along <= w.Range + pad && Math.Abs(across) <= w.LineWidth / 2f + pad;
        }

        /// <summary>지팡이 탄이 맞힌 횟수만큼 돌아오는 마나.</summary>
        public static float ManaOnHit(WeaponSpec w, int hits) {
            return hits <= 0 ? 0f : w.ManaOnHit * hits;
        }

        /// <summary>마법 시전 피해: 기본 + 마법 서재 보너스 + 들고 있는 무기의 마법 보너스.</summary>
        public static int SpellDamage(WeaponSpec held, int spellDamage, int libraryBonus) {
            return spellDamage + libraryBonus + held.MagicDamageBonus;
        }

        public static int SpawnCap(RulesSpec r, bool riftsOpen, bool night) {
            if (!riftsOpen) {
                return r.SpawnCapAfterClose;
            }
            return night ? r.SpawnCapNight : r.SpawnCapDay;
        }

        public static float RedChance(RulesSpec r, int villageLevel) {
            return Math.Min(r.RedSlimeChanceMax, r.RedSlimeChanceBase + villageLevel * r.RedSlimeChancePerVillageLevel);
        }
    }
}
