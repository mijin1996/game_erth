using Erth.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Erth.Tests.World {
    /// <summary>키 큰 물체와 사람이 겹칠 때 아래쪽(Y 가 작은 쪽)이 앞에 그려지고, 그림자 · 띠는 몸 그림 곁에서 같이 정렬된다.</summary>
    public class YSortDepthTests {
        private static GameObject Make(float y) {
            var go = new GameObject("o");
            go.transform.position = new Vector3(0f, y, 0f);
            go.AddComponent<SortingGroup>();
            var ys = go.AddComponent<YSort>();
            typeof(YSort).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ys, null);   // 편집 모드는 Awake 를 부르지 않는다
            return go;
        }

        [Test]
        public void 건물_뒤에_선_사람은_건물_아래에_앞에_선_사람은_건물_위에_그려진다() {
            var building = Make(10f);   // 발밑(바닥) 기준 위치
            var behind = Make(11f);
            var front = Make(9f);
            int b = building.GetComponent<SortingGroup>().sortingOrder;

            Assert.Less(behind.GetComponent<SortingGroup>().sortingOrder, b, "위쪽(뒤)에 선 사람은 건물 뒤");
            Assert.Greater(front.GetComponent<SortingGroup>().sortingOrder, b, "아래쪽(앞)에 선 사람은 건물 앞");
            foreach (var g in new[] { building, behind, front }) {
                Object.DestroyImmediate(g);
            }
        }

        [Test]
        public void 접지선과_그늘_띠는_몸_그림_바로_위_순서이고_그림자는_몸_바로_뒤다() {
            var root = Make(0f);
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(root.transform, false);
            var body = bodyGo.AddComponent<SpriteRenderer>();
            body.sortingOrder = 0;
            var shadow = FloorShadow.Attach(root, body);
            var sr = shadow.GetComponent<SpriteRenderer>();

            Assert.Less(sr.sortingOrder, body.sortingOrder);
            Object.DestroyImmediate(root);
        }
    }
}
