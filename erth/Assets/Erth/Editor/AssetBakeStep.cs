using System.IO;

namespace Erth.EditorTools {
    /// <summary>그림·소리 파일이 아직 없으면 지금 코드 결과로 한 번 구워 둔다.</summary>
    public sealed class AssetBakeStep : ISetupStep {
        public string Name => "그림(PNG)·소리(WAV) 파일 굽기";

        public bool IsDone() {
            return Directory.Exists(AssetBaker.ArtFolder) && Directory.Exists(AssetBaker.AudioFolder);
        }

        public void Apply() {
            AssetBaker.BakeMissing();
        }
    }
}
