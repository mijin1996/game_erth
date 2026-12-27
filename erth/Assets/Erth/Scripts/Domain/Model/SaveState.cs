using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>저장된 건물 하나 (불변 값).</summary>
    public sealed record PlacedBuildingState(string Id, int X, int Y, int Level, bool IsDamaged = false);

    /// <summary>이야기 진행 상태의 사진 (저장·불러오기·네트워크 전송용).</summary>
    public sealed record StorySnapshot(StoryStage Stage, bool[] Pages, float NightSeconds, bool BoriFound, bool BoriHome,
        bool Guardian, float Gray);

    /// <summary>한 판의 저장 내용. 어디에 어떻게 쓰는지는 Data 계층(ISaveRepository)이 안다.</summary>
    public sealed record SaveState(string PlayerName, Look Look, int Wood, int Stone, int Gold,
        IReadOnlyList<PlacedBuildingState> Buildings, StorySnapshot Story, bool HaruJoined, float PlayTime,
        int MaxHp0, int MaxHp1, int Kills, int Combos, IReadOnlyList<string> FoundCombos,
        ClockState Clock = null, DayTally Today = null, ThreatLevel Threat = ThreatLevel.Calm, bool HaruResting = false,
        OwnedLooks Owned = null, DailyRequestState Requests = null, LifeState Life = null,
        int Guide = 0, int GuideDay = 1, int DayWood = 0, int DayStone = 0,
        int Found = 0, int DeliveredDay = 0, IReadOnlyList<int> DaySold = null, int DaySoldGold = 0,
        DailyEventState Event = null, BranchState Branch = null, int Keepsakes = 0,
        DifficultyId Difficulty = DifficultyId.Normal, NeighborState Neighbors = null, ZoneState Zones = null,
        RegionState Regions = null, GrowthState Growth = null, VolumeState Volumes = null, LanternState Light = null, PatternState Pattern = null, ForgeState Forge = null,
        HomeState Home = null, CaveRecord CaveLog = null, VillageState Village = null);
}
