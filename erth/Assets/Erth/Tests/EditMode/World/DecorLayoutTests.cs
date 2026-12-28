using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.World;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.World {
    /// <summary>길가 · 마을 가장자리 장식(나무 군락 · 소품) 배치 규칙.</summary>
    public class DecorLayoutTests {
        private static WorldSpec Sample() {
            return new WorldSpec(16, 48, 32, 37, 40, 5, new GridArea(3, 8, 17, 23), new GridPoint(10, 12),
                new GridPoint(24.5f, 8.6f), new GridPoint(31.5f, 27f),
                new List<GridPoint> { new GridPoint(27, 5), new GridPoint(33, 13), new GridPoint(27, 23) });
        }

        private static readonly Vector2[] Avoid = { new Vector2(9f, 4.5f), new Vector2(22f, 13f) };

        private static List<DecorItem> Plan() {
            return DecorLayout.Plan(Sample(), Avoid, 11);
        }

        [Test]
        public void 같은_씨앗은_늘_같은_배치다() {
            CollectionAssert.AreEqual(Plan(), Plan());
        }

        [Test]
        public void 나무는_크기가_두_종류_넘게_섞이고_열_그루_넘는다() {
            var trees = Plan().Where(i => DecorLayout.IsTree(i.Kind)).ToList();

            Assert.GreaterOrEqual(trees.Count, 10);
            Assert.GreaterOrEqual(trees.Select(t => t.Kind).Distinct().Count(), 2);
        }

        [Test]
        public void 소품은_네_가지_종류가_스물_넘게_있다() {
            var props = Plan().Where(i => !DecorLayout.IsTree(i.Kind)).ToList();

            Assert.GreaterOrEqual(props.Count, 20);
            Assert.GreaterOrEqual(props.Select(p => p.Kind).Distinct().Count(), 4);
        }

        [Test]
        public void 나무는_군락을_이룬다() {
            var trees = Plan().Where(i => DecorLayout.IsTree(i.Kind)).ToList();
            int withNeighbor = trees.Count(t => trees.Any(o => o != t && Vector2.Distance(o.Tile, t.Tile) <= 2f));

            Assert.GreaterOrEqual(withNeighbor, trees.Count * 3 / 4);
        }

        [Test]
        public void 길과_마을_안에는_아무것도_없다() {
            var w = Sample();
            foreach (var i in Plan()) {
                bool onPath = i.Tile.y >= 15f && i.Tile.y < 17f;
                bool inVillage = i.Tile.x >= w.Village.X0 && i.Tile.x <= w.Village.X1 && i.Tile.y >= w.Village.Y0 && i.Tile.y <= w.Village.Y1;

                Assert.IsFalse(onPath, "길 위: " + i.Tile);
                Assert.IsFalse(inVillage, "마을 안: " + i.Tile);
            }
        }

        [Test]
        public void 나무는_길에서_한_칸_이상_떨어져_있다() {
            foreach (var i in Plan().Where(i => DecorLayout.IsTree(i.Kind))) {
                Assert.IsTrue(i.Tile.y <= 14f || i.Tile.y >= 18f, "길 가까운 나무: " + i.Tile);
            }
        }

        [Test]
        public void 피할_곳_둘레에는_두지_않는다() {
            var w = Sample();
            var spots = new List<Vector2> { new Vector2(w.Fire.X, w.Fire.Y), new Vector2(w.Ruin.X, w.Ruin.Y), new Vector2(w.Cave.X, w.Cave.Y) };
            spots.AddRange(w.Rifts.Select(r => new Vector2(r.X, r.Y)));
            spots.AddRange(Avoid);
            foreach (var i in Plan()) {
                foreach (var s in spots) {
                    Assert.Greater(Vector2.Distance(i.Tile, s), DecorLayout.AvoidRadius - 0.001f, i.Tile + " ~ " + s);
                }
            }
        }

        [Test]
        public void 바다_가장자리와_관문_뒤쪽에는_두지_않는다() {
            var w = Sample();
            foreach (var i in Plan()) {
                Assert.GreaterOrEqual(i.Tile.x, 2f);
                Assert.GreaterOrEqual(i.Tile.y, 2f);
                Assert.LessOrEqual(i.Tile.x, w.GateX - 1f);
                Assert.LessOrEqual(i.Tile.y, w.Height - 2f);
            }
        }

        [Test]
        public void 서로_너무_가깝게_겹치지_않는다() {
            var list = Plan();
            for (int a = 0; a < list.Count; a++) {
                for (int b = a + 1; b < list.Count; b++) {
                    Assert.Greater(Vector2.Distance(list[a].Tile, list[b].Tile), DecorLayout.MinGap - 0.001f);
                }
            }
        }
    }
}
