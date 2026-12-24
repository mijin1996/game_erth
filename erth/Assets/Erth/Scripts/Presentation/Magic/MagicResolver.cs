using Erth.Domain.Model;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>
    /// 마법이 적에 닿았을 때의 처리: 피해 → 둔화 → 속성 표식 판정(도메인 MagicService) → 조합 발동.
    /// 규칙 판단은 도메인이, 화면 연출은 여기서.
    /// </summary>
    public static class MagicResolver {
        public static void Hit(Enemy e, ElementSpec el, int damage, Vector2 from, int owner) {
            if (e == null || e.Hp <= 0) {
                return;
            }
            var g = Game.I;
            if (el.Slow > 0f) {
                e.Slow(2.5f, el.Slow);
            }
            var combo = g.Magic.Strike(e.Mark, el.Id, Time.time);
            e.TakeDamage(Erth.Domain.Service.CombatService.WeakDamage(e.Def, el.Id, damage), from, el.Knockback, TalentId.Magic);
            if (combo != null) {
                ComboEffects.Trigger(combo, e.Position, owner);
            }
        }

        public static void Area(ElementSpec el, Vector2 center, float radiusPx, int damage, int owner) {
            foreach (var e in Enemy.All.ToArray()) {
                if (e != null && Vector2.Distance(e.Position, center) < (radiusPx + (e.IsBoss ? 12f : 0f)) * Map.Px) {
                    Hit(e, el, damage, center, owner);
                }
            }
        }
    }
}
