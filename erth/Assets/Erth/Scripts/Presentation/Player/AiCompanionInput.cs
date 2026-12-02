using Erth.Combat;
using Erth.Enemies;
using Erth.Input;
using Erth.World;
using UnityEngine;

namespace Erth.Player {
    /// <summary>
    /// 혼자 할 때의 하루. 쓰러진 동료 구하기 → 근처 적 → 근처 자원 → 리더 따라가기 순.
    /// 마법을 배웠으면 적에게 붙은 표식과 다른 속성을 골라 조합을 노린다 (협동의 재미).
    /// </summary>
    public sealed class AiCompanionInput : IPlayerInput {
        private readonly PlayerController self;
        private readonly PlayerController leader;

        public PlayerCommands Current { get; private set; }

        public AiCompanionInput(PlayerController self, PlayerController leader) {
            this.self = self;
            this.leader = leader;
        }

        public void Poll() {
            float px = Map.Px;
            Vector2 me = self.Position;
            Vector2 target = leader.Position;
            float stop = 26f * px;
            bool attack = false, cast = false;
            Enemy enemy = null;
            if (!leader.IsDown) {
                enemy = NearestEnemy(me, 85f * px);
                if (enemy != null) {
                    target = enemy.Position;
                    stop = (enemy.IsBoss ? 24f : 11f) * px;
                    attack = Vector2.Distance(me, target) < (enemy.IsBoss ? 30f : 16f) * px;
                    cast = WantsToCast(enemy, Vector2.Distance(me, target) / px);
                } else {
                    var node = NearestNode(me, 50f * px);
                    if (node != null) {
                        target = node.HitPoint;
                        stop = 9f * px;
                        attack = Vector2.Distance(me, target) < 15f * px;
                    }
                }
            } else {
                stop = 6f * px;
            }
            bool jump = false;
            foreach (var b in EnemyBullet.All) {
                if (Vector2.Distance(b.Position, me) < 16f * px && Random.value < 0.1f) {
                    jump = true;
                    break;
                }
            }
            Vector2 to = target - me;
            var c = new PlayerCommands {
                Move = to.magnitude > stop ? to.normalized : Vector2.zero,
                Aim = enemy != null ? to.normalized : Vector2.zero,
                Attack = attack,
                AttackHeld = attack,
                Jump = jump,
                Cast = cast
            };
            if (attack || cast) {
                self.FaceTowards(to);
            }
            Current = c;
        }

        /// <summary>마나가 있으면 가끔 마법. 표식과 조합되는 속성이 있으면 그걸 고른다.</summary>
        private bool WantsToCast(Enemy enemy, float distPx) {
            var g = Game.I;
            var learned = g.LearnedMagic;
            var caster = self.Caster;
            if (learned.Count == 0 || caster.Cooldown > 0f || distPx > 100f || Random.value > 0.035f * g.Data.Magic.AiCastChance) {
                return false;
            }
            string pick = null;
            bool markOn = enemy.Mark.IsActive(Time.time);
            foreach (var e in learned) {
                if (e.ManaCost > caster.Mana.Current) {
                    continue;
                }
                if (markOn && g.Data.Magic.FindCombo(enemy.Mark.Element, e.Id) != null) {
                    pick = e.Id;
                    break;
                }
                pick ??= e.Id;
            }
            if (pick == null) {
                return false;
            }
            caster.Select(pick);
            return true;
        }

        private static Enemy NearestEnemy(Vector2 from, float range) {
            Enemy best = null;
            float bd = range;
            foreach (var e in Enemy.All) {
                float d = Vector2.Distance(e.Position, from);
                if (d < bd) {
                    bd = d;
                    best = e;
                }
            }
            return best;
        }

        private ResourceNode NearestNode(Vector2 from, float range) {
            ResourceNode best = null;
            float bd = range;
            foreach (var n in ResourceNode.All) {
                if (!n.Active || Vector2.Distance(n.HitPoint, leader.Position) > 90f * Map.Px) {
                    continue;
                }
                float d = Vector2.Distance(n.HitPoint, from);
                if (d < bd) {
                    bd = d;
                    best = n;
                }
            }
            return best;
        }
    }
}
