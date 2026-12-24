namespace Erth.Domain.Repository {
    /// <summary>
    /// 업적을 플랫폼에 알리는 창구 (Steam · Google Play 게임즈 · 오프라인).
    /// 게임은 "어떤 업적을 땄다"만 말하고, 어디로 보내는지는 구현체가 정한다 (DIP).
    /// </summary>
    public interface IAchievementRepository {
        bool IsUnlocked(string id);

        void Unlock(string id);
    }

    /// <summary>게임에서 쓰는 업적 id 목록 (스토어 콘솔에도 같은 id로 등록).</summary>
    public static class AchievementIds {
        public const string FirstFlower = "first_flower";
        public const string MeetHaru = "meet_haru";
        public const string FirstMagic = "first_magic";
        public const string FirstCombo = "first_combo";
        public const string AllCombos = "all_combos";
        public const string GateOpen = "gate_open";
        public const string BookOne = "book_one";
        public const string Ending = "ending";
    }
}
