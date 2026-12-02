namespace Erth.EditorTools {
    /// <summary>프로젝트를 "▶ Play 가능한 상태"로 만드는 한 단계. 멱등: 이미 되어 있으면 Apply는 아무것도 바꾸지 않는다.</summary>
    public interface ISetupStep {
        string Name { get; }

        bool IsDone();

        void Apply();
    }
}
