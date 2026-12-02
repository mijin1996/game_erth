using System.IO;
using System.Linq;
using UnityEditor;

namespace Erth.EditorTools {
    /// <summary>
    /// GameBootstrap 하나만 있는 Main 씬을 만든다. 맵·그림·소리는 GameBootstrap이 실행 중에 코드로 만든다.
    /// 지금 열려 있는 씬을 건드리지 않도록 씬 파일을 직접 쓴 뒤 임포트한다.
    /// </summary>
    public sealed class MainSceneStep : ISetupStep {
        private const string SceneTemplate =
@"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &100
GameObject:
  m_ObjectHideFlags: 0
  serializedVersion: 6
  m_Component:
  - component: {fileID: 101}
  - component: {fileID: 102}
  m_Layer: 0
  m_Name: GameBootstrap
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &101
Transform:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_GameObject: {fileID: 100}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!114 &102
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 100}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: __GUID__, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
";

        public string Name => "Main 씬 만들기 (GameBootstrap)";

        public bool IsDone() {
            return File.Exists(SetupPaths.MainScene);
        }

        public void Apply() {
            if (IsDone()) {
                return;
            }
            SetupPaths.EnsureFolder(SetupPaths.ScenesFolder);
            File.WriteAllText(SetupPaths.MainScene, SceneTemplate.Replace("__GUID__", BootstrapScriptGuid()));
            AssetDatabase.ImportAsset(SetupPaths.MainScene, ImportAssetOptions.ForceSynchronousImport);
        }

        private static string BootstrapScriptGuid() {
            string guid = AssetDatabase.FindAssets("GameBootstrap t:MonoScript").FirstOrDefault(IsBootstrapScript);
            if (guid == null) {
                throw new FileNotFoundException("GameBootstrap.cs를 찾지 못했어요. Assets/Erth/Scripts/Presentation/Bootstrap 를 확인하세요.");
            }
            return guid;
        }

        private static bool IsBootstrapScript(string guid) {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
            return script != null && script.GetClass() == typeof(GameBootstrap);
        }
    }
}
