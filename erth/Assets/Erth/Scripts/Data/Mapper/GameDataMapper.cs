using System;
using System.Collections.Generic;
using Erth.Data.Dto;
using Erth.Domain.Model;
using Erth.Domain.Service;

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
            var cave = Cave(d.cave);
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
                d.invasion.ToModel(),
                d.dailyEvents.ToModel(),
                Branches(d.goalBranches),
                Difficulties(d.difficulties),
                Neighbors(d.neighbors),
                Zones(d.zones),
                WithCaveRooms(Regions(d.regions, d.world), cave),
                Volumes(d.volumes),
                Scale(d.scale), Light(d.light), Patterns(d.patterns), Finale(d.finale),
                Home(d.home), Furniture(d.furniture), cave, Village(d.village));
        }

        private static InvasionSpec ToModel(this InvasionDto d) {
            var threats = new ThreatSpec[d.threats.Length];
            for (int i = 0; i < threats.Length; i++) {
                var t = d.threats[i];
                threats[i] = new ThreatSpec(t.waves, t.perWave, t.eliteWaves, t.reward);
            }
            var practice = d.practiceCount <= 0 ? PracticeSpec.Default
                : new PracticeSpec(d.practiceCount, d.practiceShootRate, d.practiceDelay, d.practiceReward);
            return new InvasionSpec(d.firstWaveDelay, d.waveGap, d.damagedCount, d.repairRate, d.eliteHpMultiplier, threats, practice);
        }

        // dailyEvents 가 없던 옛 데이터는 기본값 (JsonUtility 는 없는 항목을 0으로 채우기도 한다)
        private static DailyEventSpec ToModel(this DailyEventsDto d) {
            if (d == null || d.firstDay <= 0) {
                return DailyEventSpec.Default;
            }
            return new DailyEventSpec(d.firstDay, d.merchantPricePercent, d.goldenHpRate, d.goldenGold,
                d.treasureGold, d.treasureRadius, d.merchantLine, d.goldenLine, d.rainLine, d.treasureLine);
        }

        // goalBranches 가 없던 옛 데이터는 갈래 없이. 모르는 갈래 · 일은 뺀다
        private static IReadOnlyList<BranchSpec> Branches(BranchDto[] dtos) {
            var list = new List<BranchSpec>();
            foreach (var d in dtos ?? Array.Empty<BranchDto>()) {
                if (!Enum.TryParse(d.id, true, out BranchId id) || id == BranchId.None) {
                    continue;
                }
                var goals = new List<BranchGoal>();
                foreach (var g in d.goals ?? Array.Empty<GoalDto>()) {
                    if (Enum.TryParse(g.type, true, out GoalType type) && type != GoalType.None && g.count > 0) {
                        goals.Add(new BranchGoal(type, g.target ?? "", g.count, g.reward, g.text));
                    }
                }
                list.Add(new BranchSpec(id, d.name, goals));
            }
            return list;
        }

        // 난이도 표가 없던 옛 데이터는 기본 표. 모르는 난이도는 뺀다
        // neighbors 가 없던 옛 데이터는 주민 소식 없이. 모르는 좋아하는 것 · 옷은 기본값
        private static IReadOnlyList<NeighborSpec> Neighbors(NeighborDto[] dtos) {
            return Map(dtos, d => new NeighborSpec(d.id, d.name, d.season, d.day, Parse(d.likes, ItemId.Strawberry),
                d.news ?? Array.Empty<string>(), d.thanksGold,
                Enum.TryParse(d.clothesPart, true, out LookPart part) ? new WardrobeGift(part, d.clothesIndex) : null, d.role ?? "", d.perk ?? ""));
        }

        // village 가 없던 옛 데이터는 단계 · 칭호 · 편지 없이 (마을 성장 기능이 조용히 꺼진다)
        private static VillageSpec Village(VillageDto d) {
            if (d == null) {
                return VillageSpec.None;
            }
            return new VillageSpec(
                Map(d.stages, s => new VillageStageSpec(s.name ?? "", Math.Max(0, s.minScore))),
                Map(d.titles, t => new VillageTitleSpec(t.id, t.name ?? t.id, t.rule ?? "", t.need, Math.Max(1, t.count), t.note ?? "")),
                Map(d.letters, l => new VillageLetterSpec(l.kind ?? "", l.text ?? "")));
        }

        // zones 가 없던 옛 데이터는 구역 없이
        private static ZonesSpec Zones(ZonesDto d) {
            var list = Map(d?.list, z => new ZoneSpec(z.id, z.name, Parse(z.goal, ZoneGoal.Kill), Math.Max(1, z.target),
                z.x0, z.y0, z.x1, z.y1, z.gold));
            var reward = d != null && Enum.TryParse(d.clothesPart, true, out LookPart part) ? new WardrobeGift(part, d.clothesIndex) : null;
            return new ZonesSpec(list, reward);
        }

        // regions 가 없거나 집이 빠진 옛 데이터는 world 크기의 숲 섬 하나
        private static RegionsSpec Regions(RegionDto[] dtos, WorldDto world) {
            var list = Map(dtos, r => new RegionSpec(r.id, r.name, Math.Max(1, r.width), Math.Max(1, r.height),
                new GridPoint(r.landingX, r.landingY), Math.Max(0f, r.tideHours), Map(r.land, Rect), Map(r.flats, Rect),
                new GridPoint(r.dockX, r.dockY), Math.Max(0, r.repairWood), r.spawnEnemy ?? "", Math.Max(0, r.spawnCap),
                r.bossX > 0f ? new GridPoint(r.bossX, r.bossY) : null, r.arena != null && r.arena.x1 > r.arena.x0 ? Rect(r.arena) : null,
                r.npcX > 0f ? new GridPoint(r.npcX, r.npcY) : null,
                r.homeDockX > 0f ? new GridPoint(r.homeDockX, r.homeDockY) : null,
                BossEnemyOf(r), r.bossPage > 0 ? r.bossPage : 2,
                Map(r.npcs, n => new RegionNpc(n.id, new GridPoint(n.x, n.y), n.homeX > 0f ? new GridPoint(n.homeX, n.homeY) : null)),
                r.dark, r.ground ?? "", Map(r.props, p => new RegionProp(p.id, new GridPoint(p.x, p.y)))));
            if (list.Count == 0 || list[0].Id != RegionState.HomeId) {
                var home = new RegionSpec(RegionState.HomeId, "숲 섬", world.width, world.height, new GridPoint(world.fire.x, world.fire.y));
                return new RegionsSpec(new[] { home });
            }
            return new RegionsSpec(list);
        }

        // cave 가 없는 옛 데이터는 동굴 없이
        private static CaveSpec Cave(CaveDto d) {
            if (d == null) {
                return CaveSpec.None;
            }
            var rooms = Map(d.rooms, r => new CaveRoomSpec(r.id, r.name, Parse(r.kind, CaveRoomKind.Fight), r.rule ?? "",
                Math.Max(1, r.width), Math.Max(1, r.height), Point(r.entry), Point(r.door), Map(r.land, Rect),
                Map(r.spawns, Point), r.enemies ?? Array.Empty<string>(), Map(r.traps, Rect), Map(r.spots, Point),
                r.boss ?? "", Math.Max(1, r.bossCount)));
            var rewards = Map(d.rewards, r => new CaveRewardSpec(Parse(r.level, ThreatLevel.Calm), Math.Max(0, r.monsters),
                Math.Max(0, r.gold), Math.Max(0, r.rare), r.blueprint));
            return new CaveSpec(rooms, rewards, d.trapOnSeconds > 0f ? d.trapOnSeconds : 1f, Math.Max(0f, d.trapOffSeconds),
                Math.Max(0, d.trapDamage), Math.Max(0f, Math.Min(1f, d.darkness)));
        }

        // 동굴 방은 지역 목록 뒤에 붙는다: 걷기 · 위치 계산을 다른 지역과 같은 길로 쓰려고
        private static RegionsSpec WithCaveRooms(RegionsSpec regions, CaveSpec cave) {
            var list = new List<RegionSpec>(regions.List);
            foreach (var r in cave.Rooms) {
                list.Add(new RegionSpec(r.Id, r.Name, r.Width, r.Height, r.Entry, Land: r.Land, Ground: CaveGround));
            }
            return new RegionsSpec(list);
        }

        private const string CaveGround = "cave";

        // 보스 자리는 있는데 보스 이름이 없던 옛 데이터(바다)는 파도 거북
        private static string BossEnemyOf(RegionDto r) {
            return !string.IsNullOrEmpty(r.bossEnemy) ? r.bossEnemy : r.bossX > 0f ? "turtle" : "";
        }

        // scale 이 없거나 값이 이상한 옛 데이터는 기본 시세 (비쌈 > 보통 > 쌈 이어야 하루에 고를 거리가 생긴다)
        private static ScaleSpec Scale(ScaleDto d) {
            if (d == null || d.lowPercent <= 0 || d.midPercent <= d.lowPercent || d.highPercent <= d.midPercent) {
                return ScaleSpec.Default;
            }
            return new ScaleSpec(d.highPercent, d.midPercent, d.lowPercent);
        }

        // light 가 없거나 값이 이상한 옛 데이터는 기본 불빛 (등불이 주인공 빛보다 넓어야 한다)
        private static LightSpec Light(LightDto d) {
            if (d == null || d.heroRadius <= 0f || d.lanternRadius <= d.heroRadius || d.minGap <= 0f || d.maxPerRegion <= 0) {
                return LightSpec.Default;
            }
            return new LightSpec(d.lanternRadius, d.heroRadius, d.minGap, d.maxPerRegion);
        }

        // finale 이 없거나 값이 이상한 옛 데이터는 기본 마지막 장 수치
        private static FinaleSpec Finale(FinaleDto d) {
            var waves = new List<WaveSpec>();
            foreach (var w in d?.waves ?? Array.Empty<WaveDto>()) {
                if (w != null && !string.IsNullOrEmpty(w.enemy) && w.count > 0) {
                    waves.Add(new WaveSpec(w.enemy, w.count));
                }
            }
            if (d == null || waves.Count == 0 || d.emberHp <= 0 || d.drainSeconds <= 0f || d.emberReach <= 0f
                || d.standSeconds <= 0f || d.shieldOffSeconds <= 0f || d.walkEvery <= 0f || d.walkSeconds <= 0f) {
                return FinaleSpec.Default;
            }
            return new FinaleSpec(new GridPoint(d.emberX, d.emberY), d.emberHp, d.drainSeconds, d.emberReach, waves,
                d.standSeconds, d.shieldOffSeconds, d.walkEvery, d.walkSeconds);
        }

        // home 이 없거나 값이 이상한 옛 데이터는 기본 10x8 방
        private static HomeSpec Home(HomeDto d) {
            if (d == null || d.width <= 0 || d.height <= 0 || d.maxFurniture <= 0 || d.storageCapacity <= 0) {
                return HomeSpec.Default;
            }
            return new HomeSpec(d.width, d.height, d.maxFurniture, d.storageCapacity);
        }

        // furniture 가 없던 옛 데이터는 가구 없이 (크기가 0 이하이거나 번호가 겹치는 것은 뺀다)
        private static IReadOnlyList<FurnitureSpec> Furniture(FurnitureDto[] dtos) {
            var list = new List<FurnitureSpec>();
            var seen = new HashSet<string>();
            foreach (var f in dtos ?? Array.Empty<FurnitureDto>()) {
                if (f != null && !string.IsNullOrEmpty(f.id) && f.width > 0 && f.height > 0 && seen.Add(f.id)) {
                    list.Add(new FurnitureSpec(f.id, string.IsNullOrEmpty(f.name) ? f.id : f.name, f.width, f.height, Map(f.cost, ToModel), string.IsNullOrEmpty(f.giftOf) ? null : f.giftOf));
                }
            }
            return list;
        }

        // patterns 가 없던 옛 데이터는 무늬 없이 (값이 0 이하이거나 이름이 없는 것은 뺀다)
        private static IReadOnlyList<PatternSpec> Patterns(PatternDto[] dtos) {
            var list = new List<PatternSpec>();
            foreach (var p in dtos ?? Array.Empty<PatternDto>()) {
                if (p != null && !string.IsNullOrEmpty(p.id) && p.price > 0) {
                    list.Add(new PatternSpec(p.id, string.IsNullOrEmpty(p.name) ? p.id : p.name, p.price));
                }
            }
            return list;
        }

        // volumes 가 없던 옛 데이터는 숲 한 권만
        private static IReadOnlyList<VolumeSpec> Volumes(VolumeDto[] dtos) {
            return Map(dtos, v => new VolumeSpec(v.id, v.name ?? v.id, string.IsNullOrEmpty(v.opensAfter) ? VolumeService.FirstId : v.opensAfter,
                Map(v.pages, Page)));
        }

        private static PageSpec Page(PageDto p) {
            return new PageSpec(p.title ?? "", p.grandma ?? "", p.objective ?? "", Parse(p.type, PageType.Unknown), p.target ?? "", p.count, p.seconds);
        }

        private static GridArea Rect(RectDto r) => new GridArea(r.x0, r.y0, r.x1, r.y1);

        private static IReadOnlyList<DifficultySpec> Difficulties(DifficultyDto[] dtos) {
            var list = new List<DifficultySpec>();
            foreach (var d in dtos ?? Array.Empty<DifficultyDto>()) {
                if (Enum.TryParse(d.id, true, out DifficultyId id)) {
                    list.Add(new DifficultySpec(id, d.name, d.damagesBuildings, Math.Max(0f, d.goldLossScale),
                        ScaleOrOne(d.damageTakenScale), ScaleOrOne(d.bulletSpeedScale), ScaleOrOne(d.monsterHpScale), ScaleOrOne(d.xpScale)));
                }
            }
            return list.Count > 0 ? list : Erth.Domain.Service.DifficultyService.Defaults;
        }

        // 배율 칸이 없으면 0 으로 읽힌다 → 데이터 그대로(1배)
        private static float ScaleOrOne(float scale) {
            return scale > 0f ? scale : 1f;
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
                w.projectileSpeed, w.unlockBuilding ?? "", Math.Max(0f, w.lineWidth), w.unlockAfterStory,
                Math.Max(0f, w.manaOnHit), w.magicDamageBonus, Math.Max(0f, w.rollBonusSeconds), Math.Max(0, w.rollBonusDamage),
                w.unlockVolume ?? "");
        }

        private static EnemySpec ToModel(EnemyDto e) {
            return new EnemySpec(e.id, e.name ?? e.id, Math.Max(1, e.hp), e.speed, e.aggroRange, e.loseRange,
                e.shootRange, e.shootInterval, e.chargeSeconds, Parse(e.pattern, BulletPattern.Spread3), e.bulletSpeed,
                e.contactDamage, e.gold, e.weakTo ?? "", e.weakScale > 0f ? e.weakScale : 1f, e.bullet ?? "");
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
