using System;
using System.Collections.Generic;
using Erth.Data.Dto;
using Erth.Domain.Model;

namespace Erth.Data.Mapper {
    /// <summary>
    /// DTO → 도메인 모델 변환 (확장 메서드, 개념편 5.2 (3)).
    /// 방어적 변환: null 배열은 빈 목록, 모르는 문자열 값은 안전한 기본값으로 바꾼다.
    /// </summary>
    public static class GameDataMapper {
        /// <summary>필수 항목이 빠졌으면 그 이름, 다 있으면 null.</summary>
        public static string MissingSection(this GameDataDto d) {
            if (d == null) {
                return "전체";
            }
            if (d.world == null || d.world.village == null || d.world.fire == null) {
                return "world";
            }
            if (d.player == null) {
                return "player";
            }
            if (d.rules == null) {
                return "rules";
            }
            if (d.weapons == null || d.weapons.Length == 0) {
                return "weapons";
            }
            if (d.enemies == null || d.enemies.Length == 0) {
                return "enemies";
            }
            if (d.buildings == null || d.buildings.Length == 0) {
                return "buildings";
            }
            if (d.story == null || d.story.dialogues == null || d.story.pages == null) {
                return "story";
            }
            if (d.look == null || d.look.skins == null || d.look.skins.Length == 0) {
                return "look";
            }
            if (d.daynight == null || d.daynight.morningSeconds <= 0f || d.daynight.noonSeconds <= 0f
                || d.daynight.duskSeconds <= 0f || d.daynight.nightSeconds <= 0f) {
                return "daynight";
            }
            if (d.invasion == null || d.invasion.threats == null || d.invasion.threats.Length != 3) {
                return "invasion";
            }
            if (d.magic == null || d.magic.elements == null || d.magic.combos == null) {
                return "magic";
            }
            return null;
        }

        public static GameConfig ToModel(this GameDataDto d) {
            return new GameConfig(
                d.version,
                d.world.ToModel(),
                d.player.ToModel(),
                d.rules.ToModel(),
                Map(d.weapons, ToModel),
                Map(d.enemies, ToModel),
                Map(d.buildings, ToModel),
                d.story.ToModel(),
                d.look.ToModel(),
                d.daynight.ToModel(),
                d.magic.ToModel(),
                d.invasion.ToModel());
        }

        private static InvasionSpec ToModel(this InvasionDto d) {
            var threats = new ThreatSpec[d.threats.Length];
            for (int i = 0; i < threats.Length; i++) {
                var t = d.threats[i];
                threats[i] = new ThreatSpec(t.waves, t.perWave, t.eliteWaves, t.reward);
            }
            return new InvasionSpec(d.firstWaveDelay, d.waveGap, d.damagedCount, d.repairRate, d.eliteHpMultiplier, threats);
        }

        private static DayNightSpec ToModel(this DayNightDto d) {
            return new DayNightSpec(d.dawnStart, d.dayStart, d.duskStart, d.nightStart,
                new DayClockSpec(d.morningHour, d.noonHour, d.duskHour, d.nightHour,
                    d.morningSeconds, d.noonSeconds, d.duskSeconds, d.nightSeconds));
        }

        private static WorldSpec ToModel(this WorldDto w) {
            return new WorldSpec(w.tile, w.width, w.height, w.gateX, w.bossX, w.gateVillageLevel,
                new GridArea(w.village.x0, w.village.y0, w.village.x1, w.village.y1),
                Point(w.fire), Point(w.ruin), Point(w.cave), Map(w.rifts, Point));
        }

        private static GridPoint Point(Vec2Dto v) {
            return v == null ? new GridPoint(0f, 0f) : new GridPoint(v.x, v.y);
        }

        private static PlayerSpec ToModel(this PlayerDto p) {
            return new PlayerSpec(p.maxHp, p.walkSpeed, p.runSpeed, p.runAfterSeconds, p.rollSpeed, p.rollSeconds,
                p.rollCooldown, p.jumpVelocity, p.gravity, p.invulnAfterHit, p.baseDamage);
        }

        private static RulesSpec ToModel(this RulesDto r) {
            return new RulesSpec(r.bleedSeconds, r.reviveSeconds, r.respawnGoldLoss, r.wipeGoldKeep, r.grazeRadius,
                r.hitRadius, r.grazeGold, r.nightGrazeMultiplier, r.spawnInterval, r.spawnCapDay, r.spawnCapNight,
                r.spawnCapAfterClose, r.nightShootMultiplier, r.nightDarkness, r.grayStart, r.grayAfterBloom,
                r.grayPerPage, r.redSlimeChanceBase, r.redSlimeChancePerVillageLevel, r.redSlimeChanceMax);
        }

        private static WeaponSpec ToModel(WeaponDto w) {
            return new WeaponSpec(w.id, w.name ?? w.id, w.label ?? w.id, w.cooldown, w.damageBonus, w.range,
                w.projectileSpeed, w.unlockBuilding ?? "");
        }

        private static EnemySpec ToModel(EnemyDto e) {
            return new EnemySpec(e.id, e.name ?? e.id, Math.Max(1, e.hp), e.speed, e.aggroRange, e.loseRange,
                e.shootRange, e.shootInterval, e.chargeSeconds, Parse(e.pattern, BulletPattern.Spread3), e.bulletSpeed,
                e.contactDamage, e.gold);
        }

        private static BuildingSpec ToModel(BuildingDto b) {
            return new BuildingSpec(b.id, b.name ?? b.id, Math.Max(1, b.size), Map(b.cost, ToModel), Math.Max(1, b.maxLevel),
                Parse(b.effect, BuildingEffect.None), b.produces ?? "", b.value, b.interval, b.range, b.charm, b.desc ?? "");
        }

        private static Cost ToModel(CostDto c) {
            return new Cost(c.res ?? "", c.amount);
        }

        private static StorySpec ToModel(this StoryDto s) {
            return new StorySpec(
                Map(s.seedGift, ToModel),
                Map(s.dialogues, d => new DialogueSpec(d.id, Map(d.lines, l => new DialogueLine(l.speaker ?? "", l.text ?? "")))),
                Map(s.pages, p => new PageSpec(p.title ?? "", p.grandma ?? "", p.objective ?? "", Parse(p.type, PageType.Unknown),
                    p.target ?? "", p.count, p.seconds)),
                s.momoTips ?? Array.Empty<string>());
        }

        private static LookSpec ToModel(this LookDto l) {
            return new LookSpec(Strings(l.skins), Strings(l.hairColors), Strings(l.topColors), Strings(l.hairStyles),
                Strings(l.eyes), Strings(l.tops), Strings(l.bottoms), Strings(l.hats), Strings(l.accessories));
        }

        private static MagicSpec ToModel(this MagicDto m) {
            return new MagicSpec(m.manaBase, m.manaPerElement, m.manaRegen, m.markSeconds, m.castCooldown, m.aiCastChance,
                Map(m.elements, e => new ElementSpec(e.id, e.name ?? e.id, e.label ?? e.id, e.spell ?? e.name ?? e.id,
                    Parse(e.shape, SpellShape.Bolt), Colors(e.colors), e.cost, e.damage, e.speed, e.radius, e.range, e.slow,
                    e.knockback, Parse(e.unlockType, UnlockType.Stage), e.unlockValue, e.desc ?? "", e.learnLine ?? "")),
                Map(m.combos, c => new ComboSpec(c.a, c.b, c.id, c.name ?? c.id, Parse(c.shape, ComboShape.Burst), c.damage,
                    c.radius, c.seconds, c.count, Colors(c.colors))));
        }

        private static IReadOnlyList<string> Strings(string[] a) {
            return a ?? Array.Empty<string>();
        }

        /// <summary>색은 밝음→어두움 4칸이 필요하다. 모자라면 마지막 색으로 채운다.</summary>
        private static IReadOnlyList<string> Colors(string[] a) {
            var list = new string[4];
            for (int i = 0; i < 4; i++) {
                list[i] = a != null && a.Length > 0 ? a[Math.Min(i, a.Length - 1)] : "#ffffff";
            }
            if (a != null && a.Length > 4) {
                return a;
            }
            return list;
        }

        /// <summary>"maxHp" 같은 camelCase 문자열을 enum으로. 모르는 값은 기본값.</summary>
        private static T Parse<T>(string s, T fallback) where T : struct {
            return !string.IsNullOrEmpty(s) && Enum.TryParse(s, true, out T v) ? v : fallback;
        }

        private static IReadOnlyList<TOut> Map<TIn, TOut>(TIn[] src, Func<TIn, TOut> f) {
            if (src == null) {
                return Array.Empty<TOut>();
            }
            var list = new TOut[src.Length];
            for (int i = 0; i < src.Length; i++) {
                list[i] = f(src[i]);
            }
            return list;
        }
    }
}
