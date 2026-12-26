using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>건설 막대의 한 칸. 씬에서 옮기거나 그림을 바꿔도 id 로 건물을 찾는다.</summary>
    public sealed class BuildSlot : MonoBehaviour {
        public string buildingId;
        public Image icon;
        public Text label;
        public Text level;
        public Text ability;   // 이름 아래 능력 한 줄
        public Button move;    // 이미 지은 건물 칸에만 보이는 작은 옮기기 표시

        public const string SelectEdgeName = UiKit.SelectEdgeName;

        /// <summary>고른 칸 표시: 한 단계 밝은 같은 색 + 1px 연한 테두리 (노란 채움 없음).</summary>
        public void SetSelected(bool on) {
            UiKit.Highlight(GetComponent<Button>(), on);
        }

        /// <summary>칸의 글을 채운다. 옮기기는 이미 지은 건물(레벨이나 개수가 있을 때)만 보인다.</summary>
        public void Show(string name, string abilityText, string levelText, bool isBuilt) {
            label.text = name;
            level.text = levelText;
            if (ability != null) {
                ability.text = abilityText;
            }
            if (move != null) {
                move.gameObject.SetActive(isBuilt);
            }
        }
    }
}
