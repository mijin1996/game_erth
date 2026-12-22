using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>건설 막대의 한 칸. 씬에서 옮기거나 그림을 바꿔도 id 로 건물을 찾는다.</summary>
    public sealed class BuildSlot : MonoBehaviour {
        public string buildingId;
        public Image icon;
        public Text label;
        public Text level;
    }
}
