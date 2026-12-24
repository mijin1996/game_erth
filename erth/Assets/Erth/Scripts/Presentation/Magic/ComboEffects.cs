using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>조합 마법 하나가 터졌을 때의 동작 (전략 패턴).</summary>
    public interface IComboEffect {
        void Apply(ComboSpec combo, Vector2 at, int damage);
    }

    /// <summary>범위 폭발 + 밀쳐내기 (증기 폭발 · 과부하 · 뇌우 폭풍). 밀쳐내는 힘만 다르다.</summary>
    public sealed class BlastEffect : IComboEffect {
        private readonly float knockbackPx;

        public BlastEffect(float knockbackPx) {
            this.knockbackPx = knockbackPx;
        }

        public void Apply(ComboSpec combo, Vector2 at, int damage) {
            foreach (var e in Enemy.All.ToArray()) {
                if (e != null && Vector2.Distance(e.Position, at) < (combo.Radius + (e.IsBoss ? 12f : 0f)) * Map.Px) {
                    e.TakeDamage(damage, at, knockbackPx, TalentId.Magic);
                }
            }
        }
    }

    /// <summary>감전 연쇄: 가까운 적으로 번개가 튀어 count마리까지.</summary>
    public sealed class ChainEffect : IComboEffect {
        public void Apply(ComboSpec combo, Vector2 at, int damage) {
            var done = new HashSet<Enemy>();
            Vector2 cur = at;
            for (int k = 0; k < combo.Count; k++) {
                Enemy next = null;
                float best = combo.Radius * Map.Px;
                foreach (var e in Enemy.All) {
                    if (e == null || done.Contains(e) || e.Hp <= 0) {
                        continue;
                    }
                    float d = Vector2.Distance(e.Position, cur);
                    if (d < best) {
                        best = d;
                        next = e;
                    }
                }
                if (next == null) {
                    break;
                }
                if (k > 0) {
                    Game.I.Fx.MagicZap(cur + Vector2.up * 0.2f, next.Position + Vector2.up * 0.2f);
                }
                done.Add(next);
                cur = next.Position;
                next.Slow(1.2f, 0.8f);
                next.TakeDamage(damage, cur, 4f, TalentId.Magic);
            }
        }
    }

    /// <summary>한동안 남는 장판 (화염 회오리 · 눈보라).</summary>
    public sealed class FieldEffect : IComboEffect {
        public void Apply(ComboSpec combo, Vector2 at, int damage) {
            ComboField.Spawn(combo, at, damage);
        }
    }

    /// <summary>조합 모양 → 효과 (팩토리 겸 등록부). 새 조합 모양은 여기 한 줄만 더하면 된다 (OCP).</summary>
    public static class ComboEffects {
        private static readonly Dictionary<ComboShape, IComboEffect> Effects = new Dictionary<ComboShape, IComboEffect> {
            { ComboShape.Burst, new BlastEffect(12f) },
            { ComboShape.Overload, new BlastEffect(26f) },
            { ComboShape.Storm, new BlastEffect(34f) },
            { ComboShape.Chain, new ChainEffect() },
            { ComboShape.Tornado, new FieldEffect() },
            { ComboShape.Blizzard, new FieldEffect() }
        };

        public static void Trigger(ComboSpec combo, Vector2 at, int owner) {
            var g = Game.I;
            int damage = combo.Damage + g.MagicBonus;
            g.OnComboTriggered(combo);
            bool lightning = combo.Shape == ComboShape.Overload || combo.Shape == ComboShape.Storm || combo.Shape == ComboShape.Chain;
            g.Fx.MagicCombo(at, g.Fx.PaletteOf(combo.Colors), combo.Radius, combo.Name, lightning);
            if (Effects.TryGetValue(combo.Shape, out var effect)) {
                effect.Apply(combo, at, damage);
            }
        }
    }
}
