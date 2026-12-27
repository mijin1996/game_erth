using Erth.Combat;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.Enemies {
    /// <summary>데이터의 pattern 이름에 맞는 탄막. spread3 · ring8 · bossCycle.</summary>
    public static class BulletPatterns {
        private const float SporeSpread = 0.45f;
        private const float SporeSeconds = 3f;

        public static void Fire(Enemy e, Vector2 target, float time, int phase, bool rage) {
            float speed = e.Def.BulletSpeed * Map.Px;
            Vector2 origin = e.Position + Vector2.up * (2f * Map.Px);
            float aim = Mathf.Atan2(target.y - origin.y, target.x - origin.x);
            switch (e.Def.Pattern) {
                case BulletPattern.Ring8:
                    Ring(origin, 8, time, speed, e.Palette, e.Def.BulletArt);
                    break;
                case BulletPattern.Spores:
                    for (int i = -1; i <= 1; i++) {   // 느린 포자 3개가 3초 머문다
                        float a = aim + i * SporeSpread;
                        EnemyBullet.Spawn(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, e.Palette, e.Def.BulletArt, SporeSeconds);
                    }
                    break;
                case BulletPattern.Lightning:
                    break;   // 번개는 예고선 뒤에 SeaStrikes 가 친다
                case BulletPattern.TurtleCycle:
                    Ring(origin, rage ? 16 : 12, time, speed, e.Palette, e.Def.BulletArt);
                    break;
                case BulletPattern.CaveCycle:
                    CaveBoss(e, origin, aim, time, phase, rage, speed);
                    break;
                case BulletPattern.AshCycle:
                    switch (FinalService.AttackOf(phase)) {
                        case FinalAttack.Fan:
                            Fan(origin, aim, 7, 0.17f, speed * 1.5f, e.Palette, e.Def.BulletArt);
                            break;
                        case FinalAttack.Ring:
                            Ring(origin, rage ? 20 : 16, time, speed, e.Palette, e.Def.BulletArt);
                            break;
                        case FinalAttack.Spin:
                            for (int r = 0; r < FestivalCombatService.VolleyRings; r++) {
                                Ring(origin, FestivalCombatService.RingCount(rage), FestivalCombatService.SpinOffset(r), speed * (0.9f + 0.1f * r), e.Palette, e.Def.BulletArt);
                            }
                            break;
                    }
                    break;
                case BulletPattern.ClownCycle:
                    Ring(origin, FestivalCombatService.RingCount(rage), FestivalCombatService.SpinOffset(phase), speed, e.Palette, e.Def.BulletArt);
                    break;
                case BulletPattern.BossCycle:
                    if (phase % 3 == 1) {
                        Ring(origin, rage ? 20 : 16, time, speed, e.Palette, e.Def.BulletArt);
                    } else if (phase % 3 == 2) {
                        Fan(origin, aim, 7, 0.17f, speed * 1.5f, e.Palette, e.Def.BulletArt);
                    } else {
                        for (int w = 0; w < 3; w++) {
                            Ring(origin, 8, w * 0.25f, speed * 0.9f + w * 14f * Map.Px, e.Palette, e.Def.BulletArt);
                        }
                    }
                    break;
                default:
                    Fan(origin, aim, 3, 0.28f, speed, e.Palette, e.Def.BulletArt);
                    break;
            }
        }

        // 동굴 보스: 거대 잿방울은 큰 고리 ↔ 부채꼴, 쌍둥이 도깨비불은 빠른 부채꼴 ↔ 8방향 (화나면 더 많이)
        private static void CaveBoss(Enemy e, Vector2 origin, float aim, float time, int phase, bool rage, float speed) {
            bool isFirst = phase % 2 == 0;
            if (e.Def.Id == TwinWispId) {
                if (isFirst) {
                    Fan(origin, aim, rage ? 5 : 3, 0.22f, speed * 1.4f, e.Palette, e.Def.BulletArt);
                } else {
                    Ring(origin, rage ? 10 : 8, time, speed, e.Palette, e.Def.BulletArt);
                }
                return;
            }
            if (isFirst) {
                Ring(origin, rage ? 18 : 14, time, speed, e.Palette, e.Def.BulletArt);
            } else {
                Fan(origin, aim, rage ? 9 : 7, 0.17f, speed * 1.3f, e.Palette, e.Def.BulletArt);
            }
        }

        private const string TwinWispId = "twinwisp";

        private static void Ring(Vector2 origin, int count, float offset, float speed, int palette, string art) {
            for (int i = 0; i < count; i++) {
                float a = offset + i * Mathf.PI * 2f / count;
                EnemyBullet.Spawn(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, palette, art);
            }
        }

        private static void Fan(Vector2 origin, float aim, int count, float spread, float speed, int palette, string art) {
            int half = count / 2;
            for (int i = -half; i <= half; i++) {
                float a = aim + i * spread;
                EnemyBullet.Spawn(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, palette, art);
            }
        }
    }
}
