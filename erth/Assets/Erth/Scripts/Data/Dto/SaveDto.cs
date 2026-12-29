using System;

namespace Erth.Data.Dto {
    /// <summary>저장 파일 JSON 모양 (버전 2: 마법 통계 추가).</summary>
    [Serializable]
    public class ZoneProgressDto {
        public string id;
        public float value;
        public bool done;
    }

    [Serializable]
    public class FriendDto {
        public string id;
        public int affinity;
        public int talkedDay;
        public int giftDay;
        public bool birthdayGifted;
        public bool thanksGot;      // 호감 30 답례를 받았나
        public bool furnitureGot;   // 호감 80 전용 가구를 받았나
        public bool welcomed;       // 마을에 처음 온 도착 장면을 봤나
        public bool housed;         // 이웃집에 이사했나
    }

    [Serializable]
    public class SaveDto {
        public int version;
        public string playerName;
        public int[] look;
        public int wood;
        public int stone;
        public int gold;
        public PlacedBuildingDto[] buildings;
        public int stage;
        public bool[] pages;
        public float nightSeconds;
        public bool boriFound;
        public bool boriHome;
        public bool guardian;
        public bool haruJoined;
        public bool haruResting;
        public float gray;
        public float playTime;
        public int maxHp0;
        public int maxHp1;
        public int kills;
        public int combos;
        public string[] foundCombos;
        public int day;
        public float daySeconds;
        public int dayKills;
        public int dayGold;
        public int dayBuilt;
        public int threat;
        public int difficulty;   // 0 = 보통 (옛 저장에는 칸이 없음)
        public long[] ownedLooks;   // 옷장에서 산 것 (없으면 기본만)
        // 오늘의 의뢰 (requestDay 0 = 없음)
        public int requestDay;
        public int[] requestKinds;
        public int[] requestProgress;
        public bool[] requestDone;
        public bool requestBonus;
        public bool requestCollapsed;
        // 생활: 밭 · 가진 것 · 진열대 · 먹은 음식 (없으면 빈 상태)
        public int[] plotX;
        public int[] plotY;
        public int[] plotCrop;
        public int[] plotDays;
        public bool[] plotWatered;
        public int[] items;
        public int[] stall;
        public int buff;
        // 첫 1시간 목표 (0 = 없음) · 정산에 보여 줄 오늘 얻은 것
        public int guide;
        public int guideDay;
        public int dayWood;
        public int dayStone;
        // 도감(비트) · 부탁을 들어준 날 · 오늘 판 것과 값
        public int found;
        public int deliveredDay;
        public int[] daySold;
        public int daySoldGold;
        // 하루 사건 (eventDay 0 = 없음)
        public int eventDay;
        public int eventKind;
        public bool eventClaimed;
        // 목표 갈래 (branch 0 = 고르지 않음). 칸은 농사 · 전투 · 장사 순서
        public int branch;
        public int[] branchSteps;
        public int[] branchCounts;
        // 주민 (newsDay 0 = 아직 소식 없음)
        public int newsDay;
        public string news;
        public bool newsHeard;
        public FriendDto[] friends;
        public ZoneProgressDto[] zones;
        public int keepsakes;   // 행사 기념품 (계절마다 1비트)
        // 성장: 누적 XP · 재능 행동 횟수(검술 · 궁술 · 마법 · 농사 · 제작) · 주력 재능 + 1 (0 = 없음, 칸이 없는 옛 저장도 없음)
        public int xp;
        public int[] talentActions;
        public int talentFocus;
        public string[] regionsUnlocked;   // 열린 지역 (집 제외). 없으면 집만
        public string[] regionsCleared;    // 지역에서 끝낸 일 (바다 보스 · 수 구출). 없으면 없음
        public VolumeProgressDto[] volumes;   // 2권부터의 진행. 없으면 모두 시작 전
        public int patternOwned;             // 4권: 산 무늬(비트)
        public int patternWorn;              // 입은 무늬 번호 + 1 (0 = 없음)
        public LanternDto[] lanterns;         // 4권: 켠 등불. 없으면 없음
        // 개인 집 (없으면 빈 방): 놓은 가구 · 내 가구 · 보관 창고(ItemId 순서 개수)
        public string[] homeFurnitureId;
        public int[] homeFurnitureX;
        public int[] homeFurnitureY;
        public string[] homeStockId;
        public int[] homeStockCount;
        public int[] homeStorage;
        public int[] forgeMaterials;          // 야간 재료 4종 개수(봄~겨울). 없으면 0
        public int[] forgeLevels;             // 무기별 강화 단계(무기 목록 순서). 없으면 0
        public int forgeOrder;                // 주문한 무기 번호 + 1 (0 = 없음)
        public int caveBestRooms;             // 동굴 최고 방 수. 없으면 0
        public int caveClears;                // 동굴 끝까지 간 횟수. 없으면 0
        // 마을 성장 (villageSaved 가 false 이면 옛 저장 — 불러올 때 현재 상태로 계산한다)
        public bool villageSaved;
        public string villageName;
        public int villageStage;
        public int[] villageStageDays;
        public string[] villageTitleIds;
        public int[] villageTitleDays;
        public int villageGuests;
        public int villageDayGuests;
        public int villagePrevGuests;
        public int villageGifts;              // 선물 건넨 횟수. 옛 저장은 필드가 없어 0
        public int villageSeasons;            // 겪은 계절 비트 (0 봄 ~ 3 겨울). 옛 저장은 0
        public string[] villageDayBuilds;
        public string[] villagePrevBuilds;
        public string[] villageBaseIds;
        public int[] villageBaseAffinity;
        public int villageLetterDay;          // 0 = 편지 없음
        public string villageLetterKind;
        public string villageLetterSender;
        public int villageLetterPick;
        public string villageLetterArg;
        public bool villageLetterRead;
        public int villageSeenReal;           // 마지막 저장의 현실 날짜 번호(안부 편지에만 쓴다)
    }

    [Serializable]
    public class LanternDto {
        public string region;
        public float x;
        public float y;
    }

    [Serializable]
    public class VolumeProgressDto {
        public string id;
        public bool[] pages;
        public int catches;
        public bool opened;
        public int sold;      // 3권: 판 수
        public int dishes;    // 3권: 만든 요리 종류(비트)
    }

    [Serializable]
    public class PlacedBuildingDto {
        public string id;
        public int x;
        public int y;
        public int level;
        public bool damaged;
    }
}
