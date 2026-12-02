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

        public static int Damage(GameConfig c, WeaponSpec weapon, int smithLevel) {
            var smith = c.FindBuilding("smith");
            int perLevel = smith == null ? 1 : (int)Math.Round(smith.Value);
            return c.Player.BaseDamage + smithLevel * perLevel + weapon.DamageBonus;
        }

        public static List<string> UnlockedWeapons(GameConfig c, Func<string, int> levelOf) {
            var list = new List<string>();
            foreach (var w in c.Weapons) {
                if (string.IsNullOrEmpty(w.UnlockBuilding) || levelOf(w.UnlockBuilding) > 0) {
                    list.Add(w.Id);
                }
            }
            return list;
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
