using System.Collections.Generic;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.World;
using UnityEngine;

namespace Erth.Tests.World {
    /// <summary>편집 미리보기 마커 위치 ↔ 맵 데이터(world) 변환이 값을 잃지 않는지 확인한다.</summary>
    public class MapLayoutTests {
        private static WorldSpec Sample() {
            return new WorldSpec(16, 48, 32, 37, 40, 5, new GridArea(3, 8, 17, 23), new GridPoint(10, 12),
                new GridPoint(24.5f, 8.6f), new GridPoint(31.5f, 27f),
                new List<GridPoint> { new GridPoint(27, 5), new GridPoint(33, 13), new GridPoint(27, 23) });
        }

        private static WorldSpec RoundTrip(WorldSpec w) {
            var rifts = new List<GridPoint>();
            foreach (var r in w.Rifts) {
                rifts.Add(MapLayout.PointFromWorld(w, MapLayout.PointToWorld(w, r)));
            }
            return MapLayout.WithLayout(w,
                MapLayout.FireFromWorld(w, MapLayout.FireToWorld(w)),
                MapLayout.PointFromWorld(w, MapLayout.PointToWorld(w, w.Ruin)),
                MapLayout.PointFromWorld(w, MapLayout.PointToWorld(w, w.Cave)),
                rifts,
                MapLayout.VillageFromWorld(w, MapLayout.VillageTopLeft(w), MapLayout.VillageBottomRight(w)),
                MapLayout.GateFromWorld(w, MapLayout.GateToWorld(w)),
                MapLayout.BossFromWorld(w, MapLayout.BossToWorld(w)));
        }

        [Test]
        public void 데이터를_마커로_옮겼다가_다시_읽으면_배치가_그대로다() {
            // Given
            var w = Sample();
            // When
            var back = RoundTrip(w);
            // Then
            Assert.IsTrue(MapLayout.SameLayout(w, back));
        }

        [Test]
        public void 모닥불은_칸_가운데에_놓이고_칸_단위로_저장된다() {
            // Given
            var w = Sample();
            // When
            var pos = MapLayout.FireToWorld(w);
            var moved = MapLayout.FireFromWorld(w, pos + new Vector2(0.4f, -0.4f));
            // Then
            Assert.AreEqual(new Vector2(10.5f, 19.5f), pos);
            Assert.AreEqual(new GridPoint(10, 12), moved);
        }

        [Test]
        public void 마을_모서리를_거꾸로_끌어도_올바른_사각형이_된다() {
            // Given
            var w = Sample();
            // When (오른쪽 아래 모서리를 왼쪽 위보다 위·왼쪽으로)
            var area = MapLayout.VillageFromWorld(w, new Vector2(17f, 9f), new Vector2(3f, 24f));
            // Then
            Assert.AreEqual(new GridArea(3, 8, 17, 23), area);
        }

        [Test]
        public void 마을이_너무_작거나_맵_밖으로_나가면_경계_안으로_맞춘다() {
            // Given
            var w = Sample();
            // When
            var tiny = MapLayout.VillageFromWorld(w, new Vector2(5f, 20f), new Vector2(5.2f, 19.9f));
            var outside = MapLayout.VillageFromWorld(w, new Vector2(-10f, 99f), new Vector2(99f, -10f));
            // Then
            Assert.GreaterOrEqual(tiny.X1 - tiny.X0, 2);
            Assert.GreaterOrEqual(tiny.Y1 - tiny.Y0, 2);
            Assert.AreEqual(new GridArea(1, 1, 47, 31), outside);
        }

        [Test]
        public void 바위문과_보스_지역은_맵_안쪽으로_제한된다() {
            // Given
            var w = Sample();
            // When
            int gateFar = MapLayout.GateFromWorld(w, new Vector2(500f, 0f));
            int gateNear = MapLayout.GateFromWorld(w, new Vector2(-5f, 0f));
            int boss = MapLayout.BossFromWorld(w, new Vector2(500f, 0f));
            // Then
            Assert.AreEqual(w.Width - 3, gateFar);
            Assert.AreEqual(2, gateNear);
            Assert.AreEqual(w.Width - 2, boss);
        }

        [Test]
        public void 균열_수가_다르면_다른_배치로_본다() {
            // Given
            var w = Sample();
            var fewer = MapLayout.WithLayout(w, w.Fire, w.Ruin, w.Cave, new List<GridPoint> { w.Rifts[0] }, w.Village, w.GateX, w.BossX);
            // Then
            Assert.IsFalse(MapLayout.SameLayout(w, fewer));
            Assert.IsTrue(MapLayout.SameGround(w, fewer));
        }
    }
}
