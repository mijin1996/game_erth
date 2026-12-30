using System;

namespace Erth.Data.Dto {
    // DTO: 공유 JSON(erth-data.json)의 모양을 1:1로 담는 직렬화 전용 껍데기 (개념편 5.2 (2)).
    // JsonUtility가 채우므로 필드는 public·소문자. 게임 로직은 절대 이 타입을 쓰지 않는다.

    [Serializable]
    public class GameDataDto {
        public int version;
        public WorldDto world;
        public PlayerDto player;
        public RulesDto rules;
        public WeaponDto[] weapons;
        public EnemyDto[] enemies;
        public BuildingDto[] buildings;
        public StoryDto story;
        public LookDto look;
        public DayNightDto daynight;
        public MagicDto magic;
        public InvasionDto invasion;
        public DailyEventsDto dailyEvents;
        public BranchDto[] goalBranches;
        public DifficultyDto[] difficulties;
        public NeighborDto[] neighbors;
        public ZonesDto zones;
        public RegionDto[] regions;
        public VolumeDto[] volumes;
        public ScaleDto scale;
        public LightDto light;
        public PatternDto[] patterns;
        public FinaleDto finale;
        public HomeDto home;
        public FurnitureDto[] furniture;
        public CaveDto cave;
        public VillageDto village;
    }

    [Serializable]
    public class VillageDto {
        public VillageStageDto[] stages;
        public VillageTitleDto[] titles;
        public VillageLetterDto[] letters;
    }

    [Serializable]
    public class VillageStageDto {
        public string name;
        public int minScore;
    }

    [Serializable]
    public class VillageTitleDto {
        public string id;
        public string name;
        public string rule;
        public int need;
        public int count;
        public string note;
    }

    [Serializable]
    public class VillageLetterDto {
        public string kind;
        public string text;
    }

    [Serializable]
    public class CaveDto {
        public float trapOnSeconds;
        public float trapOffSeconds;
        public int trapDamage;
        public float darkness;   // 동굴 안 어둠(0~1). 밤 어둠(rules.nightDarkness)보다 약하게 쓴다
        public CaveRewardDto[] rewards;
        public CaveRoomDto[] rooms;
    }

    [Serializable]
    public class CaveRewardDto {
        public string level;
        public int monsters;
        public int gold;
        public int rare;
        public bool blueprint;
    }

    [Serializable]
    public class CaveRoomDto {
        public string id;
        public string name;
        public string kind;
        public string rule;
        public int width;
        public int height;
        public Vec2Dto entry;
        public Vec2Dto door;
        public RectDto[] land;
        public Vec2Dto[] spawns;
        public string[] enemies;
        public RectDto[] traps;
        public Vec2Dto[] spots;
        public string boss;
        public int bossCount;
    }

    [Serializable]
    public class HomeDto {
        public int width;
        public int height;
        public int maxFurniture;
        public int storageCapacity;
    }

    [Serializable]
    public class FurnitureDto {
        public string id;
        public string name;
        public int width;
        public int height;
        public CostDto[] cost;
        public string giftOf;   // 호감 80 보상으로 주는 주민 id (비면 만들 수 있는 가구)
    }

    [Serializable]
    public class FinaleDto {
        public float emberX;
        public float emberY;
        public int emberHp;
        public float drainSeconds;
        public float emberReach;
        public WaveDto[] waves;
        public float standSeconds;
        public float shieldOffSeconds;
        public float walkEvery;
        public float walkSeconds;
    }

    [Serializable]
    public class WaveDto {
        public string enemy;
        public int count;
    }

    [Serializable]
    public class PatternDto {
        public string id;
        public string name;
        public int price;
    }

    [Serializable]
    public class LightDto {
        public float lanternRadius;
        public float heroRadius;
        public float minGap;
        public int maxPerRegion;
    }

    [Serializable]
    public class ScaleDto {
        public int highPercent;
        public int midPercent;
        public int lowPercent;
    }

    [Serializable]
    public class VolumeDto {
        public string id;
        public string name;
        public string opensAfter;
        public PageDto[] pages;
    }

    [Serializable]
    public class RegionDto {
        public string id;
        public string name;
        public int width;
        public int height;
        public float landingX;
        public float landingY;
        public float dockX;
        public float dockY;
        public int repairWood;
        public float tideHours;
        public RectDto[] land;
        public RectDto[] flats;
        public string spawnEnemy;
        public int spawnCap;
        public float bossX;
        public float bossY;
        public RectDto arena;
        public float npcX;
        public float npcY;
        public float homeDockX;   // 섬에서 이 지역으로 가는 나루터 (0이면 섬의 기본 나루터)
        public float homeDockY;
        public string bossEnemy;   // 이 지역의 보스 몬스터 id
        public int bossPage;       // 이 쪽(0부터)을 끝낸 뒤 보스가 나온다 (0이면 2)
        public RegionNpcDto[] npcs;
        public bool dark;          // 어두운 지역 (등불을 켠 곳만 보인다)
        public string ground;      // 바닥 종류 ("snow" · "ash" · "market", 없으면 모래)
        public RegionPropDto[] props;   // 장식 (가판 · 천막)
    }

    [Serializable]
    public class RegionPropDto {
        public string id;
        public float x;
        public float y;
    }

    [Serializable]
    public class RegionNpcDto {
        public string id;
        public float x;
        public float y;
        public float homeX;   // 0이면 늘 그 지역에 있는 주민
        public float homeY;
    }

    [Serializable]
    public class ZonesDto {
        public ZoneDto[] list;
        public string clothesPart;
        public int clothesIndex;
    }

    [Serializable]
    public class ZoneDto {
        public string id;
        public string name;
        public string goal;
        public int target;
        public int x0, y0, x1, y1;
        public int gold;
    }

    [Serializable]
    public class NeighborDto {
        public string id;
        public string name;
        public int season;   // 0 봄 ~ 3 겨울
        public int day;      // 그 계절의 날
        public string likes;
        public string[] news;
        public int thanksGold;
        public string clothesPart;
        public int clothesIndex;
        public string role;   // 하는 일 (없으면 빈 글)
        public string perk;   // 이 주민이 와서 새로 쓸 수 있게 되는 것 (없으면 빈 글)
    }

    [Serializable]
    public class DifficultyDto {
        public string id;
        public string name;
        public bool damagesBuildings;
        public float goldLossScale;
        public float damageTakenScale;
        public float bulletSpeedScale;
        public float monsterHpScale;
        public float xpScale;
    }

    [Serializable]
    public class Vec2Dto {
        public float x;
        public float y;
    }

    [Serializable]
    public class RectDto {
        public int x0;
        public int y0;
        public int x1;
        public int y1;
    }

    [Serializable]
    public class WorldDto {
        public int tile;
        public int width;
        public int height;
        public int gateX;
        public int bossX;
        public int gateVillageLevel;
        public RectDto village;
        public Vec2Dto fire;
        public Vec2Dto ruin;
        public Vec2Dto cave;
        public Vec2Dto[] rifts;
    }

    [Serializable]
    public class PlayerDto {
        public int maxHp;
        public float walkSpeed;
        public float runSpeed;
        public float runAfterSeconds;
        public float rollSpeed;
        public float rollSeconds;
        public float rollCooldown;
        public float jumpVelocity;
        public float gravity;
        public float invulnAfterHit;
        public int baseDamage;
    }

    [Serializable]
    public class RulesDto {
        public float bleedSeconds;
        public float reviveSeconds;
        public float respawnGoldLoss;
        public float wipeGoldKeep;
        public float grazeRadius;
        public float hitRadius;
        public int grazeGold;
        public int nightGrazeMultiplier;
        public float spawnInterval;
        public int spawnCapDay;
        public int spawnCapNight;
        public int spawnCapAfterClose;
        public float nightShootMultiplier;
        public float nightDarkness;
        public float grayStart;
        public float grayAfterBloom;
        public float grayPerPage;
        public float redSlimeChanceBase;
        public float redSlimeChancePerVillageLevel;
        public float redSlimeChanceMax;
    }

    [Serializable]
    public class WeaponDto {
        public string id;
        public string name;
        public string label;
        public float cooldown;
        public int damageBonus;
        public float range;
        public float projectileSpeed;
        public string unlockBuilding;
        public float lineWidth;
        public bool unlockAfterStory;
        public float manaOnHit;
        public int magicDamageBonus;
        public float rollBonusSeconds;
        public int rollBonusDamage;
        public string unlockVolume;
    }

    [Serializable]
    public class EnemyDto {
        public string id;
        public string name;
        public int hp;
        public float speed;
        public float aggroRange;
        public float loseRange;
        public float shootRange;
        public float shootInterval;
        public float chargeSeconds;
        public string pattern;
        public float bulletSpeed;
        public int contactDamage;
        public int gold;
        public string weakTo;
        public string bullet;   // 탄 그림 종류 (비면 기본 탄). 그림 이름은 bullet_{종류}_{0|1}
        public float weakScale;
    }

    [Serializable]
    public class CostDto {
        public string res;
        public int amount;
    }

    [Serializable]
    public class BuildingDto {
        public string id;
        public string name;
        public int size;
        public CostDto[] cost;
        public int maxLevel;
        public string effect;
        public string produces;
        public float value;
        public float interval;
        public float range;
        public int charm;
        public string desc;
    }

    [Serializable]
    public class LineDto {
        public string speaker;
        public string text;
    }

    [Serializable]
    public class DialogueDto {
        public string id;
        public LineDto[] lines;
    }

    [Serializable]
    public class PageDto {
        public string title;
        public string grandma;
        public string objective;
        public string type;
        public string target;
        public int count;
        public float seconds;
    }

    [Serializable]
    public class StoryDto {
        public CostDto[] seedGift;
        public DialogueDto[] dialogues;
        public PageDto[] pages;
        public string[] momoTips;
    }

    [Serializable]
    public class LookDto {
        public string[] skins;
        public string[] hairColors;
        public string[] topColors;
        public string[] hairStyles;
        public string[] eyes;
        public string[] tops;
        public string[] bottoms;
        public string[] hats;
        public string[] accessories;
    }

    [Serializable]
    public class InvasionDto {
        public float firstWaveDelay;
        public float waveGap;
        public int damagedCount;
        public float repairRate;
        public float eliteHpMultiplier;
        public ThreatDto[] threats;
        public int practiceCount;
        public float practiceShootRate;
        public float practiceDelay;
        public int practiceReward;
    }

    [Serializable]
    public class BranchDto {
        public string id;
        public string name;
        public GoalDto[] goals;
    }

    [Serializable]
    public class GoalDto {
        public string type;
        public string target;
        public int count;
        public int reward;
        public string text;
    }

    [Serializable]
    public class DailyEventsDto {
        public int firstDay;
        public int merchantPricePercent;
        public int goldenHpRate;
        public int goldenGold;
        public int treasureGold;
        public float treasureRadius;
        public string merchantLine;
        public string goldenLine;
        public string rainLine;
        public string treasureLine;
    }

    [Serializable]
    public class ThreatDto {
        public int waves;
        public int perWave;
        public int eliteWaves;
        public int reward;
    }

    [Serializable]
    public class DayNightDto {
        public float dawnStart;
        public float dayStart;
        public float duskStart;
        public float nightStart;
        public float morningHour;
        public float noonHour;
        public float duskHour;
        public float nightHour;
        public float morningSeconds;
        public float noonSeconds;
        public float duskSeconds;
        public float nightSeconds;
    }

    [Serializable]
    public class ElementDto {
        public string id;
        public string name;
        public string label;
        public string spell;
        public string shape;
        public string[] colors;
        public int cost;
        public int damage;
        public float speed;
        public float radius;
        public float range;
        public float slow;
        public float knockback;
        public string unlockType;
        public int unlockValue;
        public string desc;
        public string learnLine;
    }

    [Serializable]
    public class ComboDto {
        public string a;
        public string b;
        public string id;
        public string name;
        public string shape;
        public int damage;
        public float radius;
        public float seconds;
        public int count;
        public string[] colors;
    }

    [Serializable]
    public class MagicDto {
        public int manaBase;
        public int manaPerElement;
        public float manaRegen;
        public float markSeconds;
        public float castCooldown;
        public float aiCastChance;
        public ElementDto[] elements;
        public ComboDto[] combos;
    }
}
