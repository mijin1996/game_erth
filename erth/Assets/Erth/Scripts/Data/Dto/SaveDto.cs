using System;

namespace Erth.Data.Dto {
    /// <summary>저장 파일 JSON 모양 (버전 2: 마법 통계 추가).</summary>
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
        public float gray;
        public float playTime;
        public int maxHp0;
        public int maxHp1;
        public int kills;
        public int combos;
        public string[] foundCombos;
    }

    [Serializable]
    public class PlacedBuildingDto {
        public string id;
        public int x;
        public int y;
        public int level;
    }
}
