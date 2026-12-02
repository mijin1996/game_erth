using Erth.Data.Dto;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// 데이터 편집기용 그릇: ScriptableObject 에 담아야 Unity 가 모든 칸(숫자 · 글자 · 목록)을 자동으로 그려 준다.
    /// 에셋으로 저장하지 않는 임시 객체 (원본은 erth-data.json 하나).
    /// </summary>
    public sealed class GameDataHolder : ScriptableObject {
        public GameDataDto data;
    }
}
