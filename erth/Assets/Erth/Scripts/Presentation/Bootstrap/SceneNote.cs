using UnityEngine;

namespace Erth {
    /// <summary>씬 오브젝트에 붙이는 설명 메모 (게임 동작에는 영향 없음). 이 자리가 ▶ 때 무엇이 되는지 적어 둔다.</summary>
    [AddComponentMenu("erth/메모")]
    public sealed class SceneNote : MonoBehaviour {
        [TextArea(2, 8)]
        public string note;
    }
}
