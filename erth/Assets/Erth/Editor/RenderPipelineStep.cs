using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Erth.EditorTools {
    /// <summary>
    /// URP + 2D Renderer 에셋을 만들고 Graphics 설정에 연결한다.
    /// DayNight의 Light2D(낮밤 조명)와 Volume(회색 세상·쓰러짐 연출)은 이 파이프라인이 있어야 보인다.
    /// </summary>
    public sealed class RenderPipelineStep : ISetupStep {
        private const string DefaultPostProcessData = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        public string Name => "URP 2D 렌더 파이프라인 연결";

        public bool IsDone() {
            return GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset;
        }

        public void Apply() {
            if (IsDone()) {
                return;
            }
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SetupPaths.Pipeline);
            if (asset == null) {
                asset = CreatePipeline();
            }
            GraphicsSettings.defaultRenderPipeline = asset;
            AssetDatabase.SaveAssets();
        }

        private static UniversalRenderPipelineAsset CreatePipeline() {
            SetupPaths.EnsureFolder(SetupPaths.SettingsFolder);
            var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(renderer, SetupPaths.Renderer2D);
            AssignDefaultPostProcess(renderer);
            var asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, SetupPaths.Pipeline);
            return asset;
        }

        // Renderer2DData.postProcessData는 internal이라 직렬화 필드로 넣는다 (URP 메뉴로 만들 때와 같은 기본값).
        private static void AssignDefaultPostProcess(Renderer2DData renderer) {
            var data = AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessData);
            var so = new SerializedObject(renderer);
            var prop = so.FindProperty("m_PostProcessData");
            if (data == null || prop == null) {
                Debug.LogWarning("[erth] 기본 PostProcessData를 찾지 못했어요. 낮밤 색 보정이 꺼질 수 있어요: " + DefaultPostProcessData);
                return;
            }
            prop.objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
