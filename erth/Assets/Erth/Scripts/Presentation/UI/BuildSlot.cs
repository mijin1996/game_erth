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

        public const string SelectEdgeName = "Select Edge";
        private static readonly Color SelectEdge = new Color(0.9f, 0.94f, 1f, 0.9f);   // 노란 채움 대신 연한 1px 테두리

        /// <summary>고른 칸 표시: 채움은 다른 칸과 같은 어두운 색 그대로, 1px 밝은 테두리만 켠다.</summary>
        public void SetSelected(bool on) {
            var button = GetComponent<Button>();
            UiKit.Highlight(button, false);
            int found = 0;
            foreach (Transform child in transform) {
                if (child.name == SelectEdgeName) {
                    child.gameObject.SetActive(on);
                    found++;
                }
            }
            if (found == 0 && on) {
                const float w = 1f;
                var sides = new[] { (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -w), Vector2.zero), (new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, w)),
                    (new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w, 0f)), (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-w, 0f), Vector2.zero) };
                foreach (var (min, max, offMin, offMax) in sides) {
                    var edge = UiKit.Fill(transform, SelectEdgeName, SelectEdge);
                    edge.raycastTarget = false;
                    edge.rectTransform.anchorMin = min;
                    edge.rectTransform.anchorMax = max;
                    edge.rectTransform.offsetMin = offMin;
                    edge.rectTransform.offsetMax = offMax;
                }
            }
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
