namespace Erth.Domain.Model {
    /// <summary>하루 사건 종류. 값 순서는 저장에 쓰이므로 뒤에만 더한다.</summary>
    public enum DailyEventKind { None, Merchant, GoldenSlime, Rain, RiftTreasure }

    /// <summary>그날의 사건 (불변). Day = 정해진 일차 (0이면 아직 없음), IsClaimed = 보상을 받았나.</summary>
    public sealed record DailyEventState(int Day, DailyEventKind Kind, bool IsClaimed) {
        public static readonly DailyEventState None = new DailyEventState(0, DailyEventKind.None, false);

        public DailyEventState Claimed() {
            return this with { IsClaimed = true };
        }
    }

    /// <summary>사건 수치와 문구. TreasureRadius 는 픽셀.</summary>
    public sealed record DailyEventSpec(int FirstDay, int MerchantPricePercent, int GoldenHpRate, int GoldenGold,
        int TreasureGold, float TreasureRadius, string MerchantLine, string GoldenLine, string RainLine,
        string TreasureLine) {
        /// <summary>데이터에 dailyEvents 가 없던 옛 파일용.</summary>
        public static readonly DailyEventSpec Default = new DailyEventSpec(2, 150, 2, 15, 25, 24f,
            "떠돌이 상인이 왔어요! 오늘 판 값은 1.5배예요",
            "어딘가에 황금 잿방울이 나타났어요",
            "비가 와요. 오늘은 밭에 물을 주지 않아도 돼요",
            "균열 한 곳이 반짝여요. 가까이 가 보세요");

        public string LineOf(DailyEventKind kind) {
            switch (kind) {
                case DailyEventKind.Merchant:
                    return MerchantLine;
                case DailyEventKind.GoldenSlime:
                    return GoldenLine;
                case DailyEventKind.Rain:
                    return RainLine;
                case DailyEventKind.RiftTreasure:
                    return TreasureLine;
                default:
                    return "";
            }
        }
    }
}
