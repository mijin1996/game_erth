using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    /// <summary>Game 의 지역 상태: 열린 지역과 지금 있는 지역 (명세 add-regions). 이동 화면은 2권에서 붙인다.</summary>
    public sealed partial class Game {
        private RegionState regions = RegionState.Start;

        public RegionState Regions => regions;

        // 이어하기는 늘 집에서 시작하므로 지금 있는 지역은 저장값을 쓰지 않는다
        private void RestoreRegions(RegionState state) {
            regions = (state ?? RegionState.Start).MoveTo(RegionState.HomeId);
        }

        public void UnlockRegion(string id) {
            regions = RegionService.Unlock(Data.Regions, regions, id);
        }
    }
}
