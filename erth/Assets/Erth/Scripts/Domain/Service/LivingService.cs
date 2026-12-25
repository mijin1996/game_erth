using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum FishPhase { Idle, Waiting, Biting }
    public enum FishEvent { None, Bite, Missed, Caught, Early }

    /// <summary>낚시 한 번의 진행 (불변 값).</summary>
    public sealed record FishingState(FishPhase Phase, float Time, float BiteAt) {
        public static readonly FishingState Idle = new FishingState(FishPhase.Idle, 0f, 0f);
    }

    /// <summary>손님 · 주민 부탁 · 낚시 · 도감 규칙 (명세 add-living-village).</summary>
    public static class LivingService {
        public const float BiteWindow = 0.9f;
        public const int ResidentCount = 4;
        public const int CollectionSize = 22;
        private const float MinWait = 2f;
        private const float WaitSpread = 3f;

        /// <summary>진열한 것 하나를 판다. 없으면 item 이 null.</summary>
        public static (LifeState state, ItemId? item, int gold) SellOne(LifeState s, int shopLevel) {
            if (s.Stall.Count == 0) {
                return (s, null, 0);
            }
            var rest = new List<ItemId>(s.Stall);
            var item = rest[0];
            rest.RemoveAt(0);
            return (s with { Stall = rest }, item, LifeService.SellPrice(item, shopLevel));
        }

        public static FishingState Cast(float roll) => new FishingState(FishPhase.Waiting, 0f, MinWait + WaitSpread * Math.Clamp(roll, 0f, 1f));

        public static (FishingState state, FishEvent happened) Tick(FishingState s, float dt) {
            if (s.Phase == FishPhase.Idle) {
                return (s, FishEvent.None);
            }
            float t = s.Time + dt;
            if (s.Phase == FishPhase.Waiting) {
                return t < s.BiteAt ? (s with { Time = t }, FishEvent.None) : (s with { Phase = FishPhase.Biting, Time = 0f }, FishEvent.Bite);
            }
            return t <= BiteWindow ? (s with { Time = t }, FishEvent.None) : (FishingState.Idle, FishEvent.Missed);
        }

        public static (FishingState state, FishEvent happened) Reel(FishingState s) {
            return (FishingState.Idle, s.Phase == FishPhase.Biting ? FishEvent.Caught : s.Phase == FishPhase.Waiting ? FishEvent.Early : FishEvent.None);
        }

        /// <summary>낚싯줄을 당겨 잡은 것: 바다 물가면 바다 물고기, 연못이면 계절 · 낮밤 물고기.</summary>
        public static ItemId Catch(bool isSea, int season, bool isDark) => isSea ? ItemId.Seafish : FishOf(season, isDark);

        public static ItemId FishOf(int season, bool isDark) => (ItemId)((int)ItemId.Minnow + season * 2 + (isDark ? 1 : 0));

        /// <summary>그날 부탁하는 사람(0 할머니 · 1 모모 · 2 하루 · 3 보리)과 물건. present 에서 없는 사람은 건너뛴다.</summary>
        public static (int who, ItemId item) RequestOf(int day, int season, bool[] present) {
            int who = day % ResidentCount;
            for (int i = 0; i < ResidentCount && !present[who]; i++) {
                who = (who + 1) % ResidentCount;
            }
            var crops = LifeService.CropsOf(season);
            var item = day % 3 == 0 ? crops[0] : day % 3 == 1 ? crops[1] : FishOf(season, false);
            return (who, item);
        }

        public static int RequestReward(ItemId item) => LifeService.SellPrice(item, 0) * 2;

        public static int Mark(int found, ItemId item) => found | 1 << (int)item;
        public static bool Has(int found, ItemId item) => (found & 1 << (int)item) != 0;

        public static int CountFound(int found) {
            int n = 0;
            for (; found != 0; found &= found - 1) {
                n++;
            }
            return n;
        }
    }
}
