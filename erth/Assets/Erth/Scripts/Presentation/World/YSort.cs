using UnityEngine;
using UnityEngine.Rendering;

namespace Erth.World {
    /// <summary>아래쪽에 있는 것이 앞에 보이도록 그리기 순서를 y로 정한다.</summary>
    [RequireComponent(typeof(SortingGroup))]
    public sealed class YSort : MonoBehaviour {
        public bool isStatic;
        private SortingGroup group;

        private void Awake() {
            group = GetComponent<SortingGroup>();
            Apply();
        }

        private void LateUpdate() {
            if (!isStatic) {
                Apply();
            }
        }

        public void Apply() {
            group.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100f);
        }
    }
}
