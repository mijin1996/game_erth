using UnityEngine;

namespace Erth.Player {
    /// <summary>
    /// 씬에 미리 놓는 플레이어 자리. 편집 화면에서 옮긴 위치가 새 게임 시작 위치가 되고,
    /// ▶ 하면 이 오브젝트에 PlayerController 가 붙어 그대로 주인공(1P) · 하루(2P)가 된다.
    /// (쓰러진 뒤 마을 귀환은 모닥불 옆)
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public sealed class PlayerSlot : MonoBehaviour {
        [Tooltip("0 = 1P 주인공, 1 = 2P 하루")]
        [Range(0, 1)]
        public int index;
    }
}
