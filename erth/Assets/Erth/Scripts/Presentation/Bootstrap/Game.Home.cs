using System.Linq;
using Erth.Domain.Model;
using Erth.Player;
using UnityEngine;

namespace Erth {
    /// <summary>잠자기는 집 앞에서. 집이 없을 때만 모닥불(모모)에서 잔다.</summary>
    public sealed partial class Game {
        private const string HouseId = "house";
        private const float DoorReach = 2.2f;          // 문 앞에서 (칸)
        private const float HouseClickRadius = 1.6f;   // 클릭으로 열 때 집 가운데에서 (칸)

        public bool HasHouse => Village.Find(HouseId) != null;

        /// <summary>pos 가 문 앞인 집. 없으면 null.</summary>
        public PlacedBuilding HouseNear(Vector2 pos) {
            int size = Data.FindBuilding(HouseId).Size;
            return Village.Buildings.FirstOrDefault(b => b.Id == HouseId
                && Vector2.Distance(pos, Map.Tile(b.X, b.Y + size) + new Vector2(size / 2f, -0.3f)) <= DoorReach);
        }

        public bool TrySleepAtHome(PlayerController p, Vector2? click) {
            var house = HouseNear(p.Position);
            if (house == null) {
                return false;
            }
            float half = Data.FindBuilding(HouseId).Size / 2f;
            if (!Input.PointerTarget.Hits(click, Map.Tile(house.X + half, house.Y + half), HouseClickRadius)) {
                return false;
            }
            bool together = Mode == GameMode.Solo || Players.All(x => HouseNear(x.Position) == house);
            Overlays.ShowSleep(together, null);
            return true;
        }
    }
}
