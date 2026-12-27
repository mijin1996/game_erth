using System;
using System.Collections.Generic;

namespace Erth.Domain.Model {
    // 순수 도메인 모델: 외부 라이브러리·Unity에 의존하지 않는 불변 record (개념편 5.2 (4)).
    // JSON 모양은 Data 계층의 DTO가 맡고, Mapper가 이 모델로 바꿔 준다.

    public sealed record GridPoint(float X, float Y);

    public sealed record GridArea(int X0, int Y0, int X1, int Y1) {
        public bool Contains(int x, int y, int size) {
            return x >= X0 && y >= Y0 && x + size <= X1 && y + size <= Y1;
        }
    }

    public sealed record Cost(string Res, int Amount);

    public sealed record WorldSpec(int Tile, int Width, int Height, int GateX, int BossX, int GateVillageLevel,
        GridArea Village, GridPoint Fire, GridPoint Ruin, GridPoint Cave, IReadOnlyList<GridPoint> Rifts);

    public sealed record PlayerSpec(int MaxHp, float WalkSpeed, float RunSpeed, float RunAfterSeconds, float RollSpeed,
        float RollSeconds, float RollCooldown, float JumpVelocity, float Gravity, float InvulnAfterHit, int BaseDamage);

    public sealed record RulesSpec(float BleedSeconds, float ReviveSeconds, float RespawnGoldLoss, float WipeGoldKeep,
        float GrazeRadius, float HitRadius, int GrazeGold, int NightGrazeMultiplier, float SpawnInterval,
        int SpawnCapDay, int SpawnCapNight, int SpawnCapAfterClose, float NightShootMultiplier, float NightDarkness,
        float GrayStart, float GrayAfterBloom, float GrayPerPage,
        float RedSlimeChanceBase, float RedSlimeChancePerVillageLevel, float RedSlimeChanceMax);

    public sealed record WeaponSpec(string Id, string Name, string Label, float Cooldown, int DamageBonus, float Range,
        float ProjectileSpeed, string UnlockBuilding, float LineWidth = 0f, bool UnlockAfterStory = false,
        float ManaOnHit = 0f, int MagicDamageBonus = 0,
        float RollBonusSeconds = 0f, int RollBonusDamage = 0, string UnlockVolume = "") {
        public bool IsRanged => ProjectileSpeed > 0f;
        /// <summary>앞으로 길게 찌르는 무기(창): 폭이 있으면 사거리까지 선 위의 모두를 맞힌다.</summary>
        public bool IsLine => LineWidth > 0f;
    }

    public sealed record EnemySpec(string Id, string Name, int Hp, float Speed, float AggroRange, float LoseRange,
        float ShootRange, float ShootInterval, float ChargeSeconds, BulletPattern Pattern, float BulletSpeed,
        int ContactDamage, int Gold, string WeakTo = "", float WeakScale = 1f, string BulletArt = "") {
        public bool IsBoss => Pattern == BulletPattern.BossCycle || IsSeaBoss || IsMarketBoss || IsFestivalBoss || IsFinalBoss || IsCaveBoss;
        /// <summary>틈새 동굴의 중간 보스(거대 잿방울 · 쌍둥이 도깨비불): 지역 보스가 아니라 방을 끝낸다.</summary>
        public bool IsCaveBoss => Pattern == BulletPattern.CaveCycle;
        public bool IsSeaBoss => Pattern == BulletPattern.TurtleCycle;
        public bool IsMarketBoss => Pattern == BulletPattern.ScaleCycle;
        public bool IsFestivalBoss => Pattern == BulletPattern.ClownCycle;
        public bool IsFinalBoss => Pattern == BulletPattern.AshCycle;
        /// <summary>섬 밖 지역의 보스(거북 · 저울 도깨비): 이기면 그 지역 완료 표식이 남는다.</summary>
        public bool IsRegionBoss => IsSeaBoss || IsMarketBoss || IsFestivalBoss || IsFinalBoss;
    }

    public sealed record BuildingSpec(string Id, string Name, int Size, IReadOnlyList<Cost> BaseCost, int MaxLevel,
        BuildingEffect Effect, string Produces, float Value, float Interval, float Range, int Charm, string Desc) {
        public bool IsDeco => Effect == BuildingEffect.Deco;

        /// <summary>현재 레벨에서 한 단계 올릴 때(또는 새로 지을 때 level=0) 드는 비용.</summary>
        public IReadOnlyList<Cost> CostAt(int currentLevel) {
            var list = new Cost[BaseCost.Count];
            for (int i = 0; i < list.Length; i++) {
                list[i] = new Cost(BaseCost[i].Res, BaseCost[i].Amount * (currentLevel + 1));
            }
            return list;
        }
    }

    public sealed record DialogueLine(string Speaker, string Text);

    public sealed record DialogueSpec(string Id, IReadOnlyList<DialogueLine> Lines);

    public sealed record PageSpec(string Title, string Grandma, string Objective, PageType Type, string Target, int Count, float Seconds);

    public sealed record StorySpec(IReadOnlyList<Cost> SeedGift, IReadOnlyList<DialogueSpec> Dialogues,
        IReadOnlyList<PageSpec> Pages, IReadOnlyList<string> MomoTips) {
        public DialogueSpec FindDialogue(string id) {
            return GameConfig.Find(Dialogues, d => d.Id == id);
        }
    }

    public sealed record LookSpec(IReadOnlyList<string> Skins, IReadOnlyList<string> HairColors, IReadOnlyList<string> TopColors,
        IReadOnlyList<string> HairStyles, IReadOnlyList<string> Eyes, IReadOnlyList<string> Tops,
        IReadOnlyList<string> Bottoms, IReadOnlyList<string> Hats, IReadOnlyList<string> Accessories);

    public sealed record DayNightSpec(float DawnStart, float DayStart, float DuskStart, float NightStart, DayClockSpec Clock);

    /// <summary>게임 하루: 구간이 시작하는 게임 시각과 그 구간의 실제 길이(초).</summary>
    public sealed record DayClockSpec(float MorningHour, float NoonHour, float DuskHour, float NightHour,
        float MorningSeconds, float NoonSeconds, float DuskSeconds, float NightSeconds) {
        public float DaySeconds => MorningSeconds + NoonSeconds + DuskSeconds + NightSeconds;
    }

    public sealed record ElementSpec(string Id, string Name, string Label, string Spell, SpellShape Shape,
        IReadOnlyList<string> Colors, int ManaCost, int Damage, float Speed, float Radius, float Range, float Slow,
        float Knockback, UnlockType UnlockType, int UnlockValue, string Desc, string LearnLine);

    public sealed record ComboSpec(string A, string B, string Id, string Name, ComboShape Shape, int Damage,
        float Radius, float Seconds, int Count, IReadOnlyList<string> Colors) {
        public bool Joins(string a, string b) {
            return (A == a && B == b) || (A == b && B == a);
        }
    }

    public sealed record MagicSpec(int ManaBase, int ManaPerElement, float ManaRegen, float MarkSeconds, float CastCooldown,
        float AiCastChance, IReadOnlyList<ElementSpec> Elements, IReadOnlyList<ComboSpec> Combos) {
        public ElementSpec FindElement(string id) {
            return GameConfig.Find(Elements, e => e.Id == id);
        }

        public int IndexOf(string elementId) {
            for (int i = 0; i < Elements.Count; i++) {
                if (Elements[i].Id == elementId) {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>두 속성의 조합. 같은 속성이거나 없으면 null.</summary>
        public ComboSpec FindCombo(string a, string b) {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) {
                return null;
            }
            return GameConfig.Find(Combos, c => c.Joins(a, b));
        }
    }

    /// <summary>게임 전체 설정. 공유 JSON 한 파일이 이 모델 하나가 된다.</summary>
    public sealed record GameConfig(int Version, WorldSpec World, PlayerSpec Player, RulesSpec Rules,
        IReadOnlyList<WeaponSpec> Weapons, IReadOnlyList<EnemySpec> Enemies, IReadOnlyList<BuildingSpec> Buildings,
        StorySpec Story, LookSpec Look, DayNightSpec DayNight, MagicSpec Magic,
        InvasionSpec Invasion, DailyEventSpec Events,
        IReadOnlyList<BranchSpec> Branches, IReadOnlyList<DifficultySpec> Difficulties,
        IReadOnlyList<NeighborSpec> Neighbors, ZonesSpec Zones, RegionsSpec Regions, IReadOnlyList<VolumeSpec> Volumes,
        ScaleSpec Scale, LightSpec Light, IReadOnlyList<PatternSpec> Patterns, FinaleSpec Finale,
        HomeSpec Home, IReadOnlyList<FurnitureSpec> Furniture, CaveSpec Cave, VillageSpec Village) {
        public BuildingSpec FindBuilding(string id) {
            return Find(Buildings, b => b.Id == id);
        }

        public EnemySpec FindEnemy(string id) {
            return Find(Enemies, e => e.Id == id);
        }

        public WeaponSpec FindWeapon(string id) {
            return Find(Weapons, w => w.Id == id);
        }

        public int IndexOfBuilding(string id) {
            for (int i = 0; i < Buildings.Count; i++) {
                if (Buildings[i].Id == id) {
                    return i;
                }
            }
            return -1;
        }

        internal static T Find<T>(IReadOnlyList<T> list, Func<T, bool> match) where T : class {
            if (list == null) {
                return null;
            }
            foreach (var item in list) {
                if (match(item)) {
                    return item;
                }
            }
            return null;
        }
    }
}
