using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// GameBootstrap 인스펙터 = 게임 설정 한곳: 위쪽은 시작 설정, 아래쪽은 erth-data.json 전체(맵 · 주인공 · 규칙 · 무기 ·
    /// 괴물 · 건물 · 이야기 · 외형 · 낮밤 · 마법)를 탭으로 고치고 저장한다.
    /// </summary>
    [CustomEditor(typeof(GameBootstrap))]
    public sealed class GameBootstrapInspector : UnityEditor.Editor {
        private GameDataPanel panel;

        private void OnEnable() {
            panel = new GameDataPanel(Repaint, false);
            panel.Reload();
        }

        private void OnDisable() {
            panel?.Dispose();
        }

        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("게임 데이터 (erth-data.json)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "게임의 모든 수치 · 대사 · 건물 · 괴물 · 마법이 여기 있어요. 탭을 고르고 값을 고친 뒤 [저장] 또는 [저장하고 ▶ 플레이].\n" +
                "· 맵 위치는 하이어라키 '맵 편집 (MapPreview)' 표식을 끌어도 바뀌어요.\n" +
                "· 카메라 따라가기 · 화면 흔들림 · 히트스톱은 Main Camera 의 Camera Rig, 확대 · 축소는 Camera 의 Size.", MessageType.Info);
            panel.Draw();
        }
    }

    /// <summary>Main Camera 의 CameraRig 인스펙터: 값 + 시작 지점으로 옮기기 버튼.</summary>
    [CustomEditor(typeof(CameraRig))]
    public sealed class CameraRigInspector : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            EditorGUILayout.HelpBox("▶ 중에는 플레이어를 따라가요. 지금 위치는 ▶ 전 Game 창에 보이는 화면이에요. 확대 · 축소는 위 Camera 의 Size.", MessageType.Info);
            DrawDefaultInspector();
            var rig = (CameraRig)target;
            if (GUILayout.Button("시작 지점(모닥불)으로 옮기기")) {
                MapPreviewTools.MoveCameraToStart(rig.GetComponent<Camera>(), MapPreviewTools.Find(rig.gameObject.scene));
            }
        }
    }
}
