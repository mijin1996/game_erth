using Erth.Domain.Model;
using UnityEngine;

namespace Erth.UI {
    /// <summary>캐릭터 만들기의 선택지 하나 (색 견본 · 이름 칩). 씬에서 자유롭게 옮겨도 이 표시로 찾는다.</summary>
    public sealed class LookOption : MonoBehaviour {
        public LookPart part;
        public int value;
    }
}
