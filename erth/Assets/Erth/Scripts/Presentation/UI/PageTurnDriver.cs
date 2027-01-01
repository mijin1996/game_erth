using UnityEngine;

namespace Erth.UI {
    /// <summary>책이 열려 있는 동안 매 프레임 책장 넘김 시간을 흘려 보낸다 (멈춤 화면에서도 돌도록 멈추지 않는 시계).</summary>
    public sealed class PageTurnDriver : MonoBehaviour {
        public RecordBook Book;

        private void Update() {
            if (Book != null) {
                Book.Tick(Time.unscaledDeltaTime);
            }
        }
    }
}
