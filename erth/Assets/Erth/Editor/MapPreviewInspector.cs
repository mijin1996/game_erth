using Erth.Domain.Model;
using Erth.World;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>맵 편집 미리보기 인스펙터: 저장 · 불러오기 · 균열 추가 버튼과 사용법.</summary>
    [CustomEditor(typeof(MapPreview))]
    public sealed class MapPreviewInspector : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            var preview = (MapPreview)target;
            EditorGUILayout.HelpBox(
                "하이어라키에서 이 오브젝트 아래 표식을 씬 뷰에서 끌어 옮기세요. 하이어라키에 보이는 것은 모두 옮기면 그대로 반영돼요.\n" +
                "· 모닥불 · 폐허 · 동굴 · 균열 · 마을 모서리 · 바위문 · 보스 지역선: Ctrl+S 또는 ▶ 때 erth-data.json 에 저장\n" +
                "· 나무 · 바위 · 할머니 · 보리 · 수호자: 놓은 자리 그대로 게임에 나와요 (씬에 저장)\n" +
                "· 균열 · 나무 · 바위는 복제(Ctrl+D)하면 늘고, 지우면 줄어요 (균열은 최소 1개)\n" +
                "· 바닥 · 맵 아래 도감(모든 그림)은 데이터로 그리는 보기용이라 하이어라키에 숨겨져 있고 클릭되지 않아요. 그림 파일은 Assets/Erth/Resources/Art", MessageType.Info);
            if (!string.IsNullOrEmpty(preview.LoadError)) {
                EditorGUILayout.HelpBox("데이터 파일을 읽지 못했어요: " + preview.LoadError, MessageType.Error);
            }
            DrawDefaultInspector();
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(preview.Config == null || EditorApplication.isPlaying)) {
                if (preview.Config != null) {
                    bool same = MapLayout.SameLayout(preview.ReadLayout(), preview.Config.World);
                    EditorGUILayout.LabelField(same ? "데이터와 같은 배치예요" : "● 저장하지 않은 배치 변경이 있어요", EditorStyles.miniBoldLabel);
                }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("배치를 데이터에 저장")) {
                    MapPreviewTools.Save(preview, false, true);
                }
                if (GUILayout.Button("데이터에서 다시 불러오기")) {
                    MapPreviewTools.LoadFromData(preview);
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("균열 추가")) {
                    AddRift(preview);
                }
                if (GUILayout.Button("나무 추가")) {
                    AddNode(preview, MapMarkerKind.Tree);
                }
                if (GUILayout.Button("바위 추가")) {
                    AddNode(preview, MapMarkerKind.Rock);
                }
                if (GUILayout.Button("그림 다시 그리기")) {
                    preview.Rebuild();
                }
                if (GUILayout.Button("전체 보기")) {
                    MapPreviewTools.FrameSceneView(preview);
                }
                if (GUILayout.Button("데이터 편집기")) {
                    GameDataEditorWindow.Open();
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private static void AddRift(MapPreview preview) {
            var w = preview.Config.World;
            int n = preview.Markers(MapMarkerKind.Rift).Count;
            var pos = new Vector2((w.GateX + 20f) / 2f, w.Height / 2f);
            var m = MapPreviewTools.AddMarker(preview, MapMarkerKind.Rift, "Rift " + (n + 1), pos);
            Undo.RegisterCreatedObjectUndo(m.gameObject, "균열 추가");
            preview.Rebuild();
            Selection.activeGameObject = m.gameObject;
        }

        // 맵 가운데(숲)에 하나 놓고 바로 선택 — 끌어서 원하는 곳으로
        private static void AddNode(MapPreview preview, MapMarkerKind kind) {
            var w = preview.Config.World;
            int n = preview.Markers(kind).Count;
            var pos = new Vector2((w.GateX + 20f) / 2f, w.Height / 2f + 2f);
            var m = MapPreviewTools.AddMarker(preview, kind, (kind == MapMarkerKind.Tree ? "Tree " : "Rock ") + (n + 1), pos);
            var holder = preview.transform.Find(MapPreviewTools.NodesName);
            if (holder != null) {
                m.transform.SetParent(holder, true);
            }
            Undo.RegisterCreatedObjectUndo(m.gameObject, kind == MapMarkerKind.Tree ? "나무 추가" : "바위 추가");
            preview.Rebuild();
            Selection.activeGameObject = m.gameObject;
        }

        // 마을 영역 · 바위문 · 보스 지역 · 맵 테두리와 표식 이름을 씬 뷰에 그린다
        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Active)]
        private static void DrawGizmos(MapPreview preview, GizmoType type) {
            if (preview.Config == null || EditorApplication.isPlaying) {
                return;
            }
            var w = preview.ReadLayout();
            var map = new Map(w);
            Handles.color = new Color(1f, 1f, 1f, 0.35f);
            DrawRect(0f, 0f, w.Width, w.Height);
            Handles.color = new Color(1f, 0.82f, 0.25f, 0.9f);
            var tl = map.Tile(w.Village.X0, w.Village.Y0);
            var br = map.Tile(w.Village.X1, w.Village.Y1);
            DrawRect(tl.x, br.y, br.x, tl.y);
            Label(new Vector2(tl.x + 0.2f, tl.y - 0.2f), $"마을(결계) {w.Village.X1 - w.Village.X0}×{w.Village.Y1 - w.Village.Y0}칸", Handles.color);
            Handles.color = new Color(0.75f, 0.75f, 0.8f, 0.9f);
            DrawRect(w.GateX, 1f, w.GateX + 2f, w.Height - 1f);
            Label(new Vector2(w.GateX, w.Height - 1.2f), $"바위문 (마을 Lv {w.GateVillageLevel})", Handles.color);
            Handles.color = new Color(1f, 0.35f, 0.3f, 0.9f);
            Handles.DrawDottedLine(new Vector3(w.BossX, 1f), new Vector3(w.BossX, w.Height - 1f), 4f);
            Label(new Vector2(w.BossX + 0.2f, w.Height - 1.2f), "보스 지역", Handles.color);
            foreach (var m in preview.GetComponentsInChildren<MapMarker>(true)) {
                if (m.kind == MapMarkerKind.Tree || m.kind == MapMarkerKind.Rock) {
                    continue;
                }
                Label((Vector2)m.transform.position + new Vector2(0.3f, 0.9f), m.name, Color.white);
            }
            DrawGalleryLabels(preview);
        }

        // 도감: 묶음 제목 + 그림마다 파일 이름 (Resources/Art 의 이름 = 코드에서 부르는 이름)
        private static void DrawGalleryLabels(MapPreview preview) {
            if (preview.Gallery == null) {
                return;
            }
            var gold = new Color(1f, 0.82f, 0.25f);
            Label((Vector2)preview.Gallery.position + new Vector2(0f, -0.6f), "▼ 도감 · 게임에 쓰이는 모든 그림", gold);
            foreach (Transform group in preview.Gallery) {
                Label((Vector2)group.position + new Vector2(0f, -0.2f), group.name, gold);
                foreach (Transform item in group) {
                    SmallLabel((Vector2)item.position + new Vector2(-1.3f, -0.05f), item.name);
                }
            }
        }

        private static void SmallLabel(Vector2 pos, string text) {
            var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(0.85f, 0.88f, 0.95f) } };
            Handles.Label(pos, text, style);
        }

        private static void DrawRect(float x0, float y0, float x1, float y1) {
            var a = new Vector3(x0, y0);
            var b = new Vector3(x1, y0);
            var c = new Vector3(x1, y1);
            var d = new Vector3(x0, y1);
            Handles.DrawPolyLine(a, b, c, d, a);
        }

        private static void Label(Vector2 pos, string text, Color color) {
            var style = new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = color } };
            Handles.Label(pos, text, style);
        }
    }

    /// <summary>표식 하나를 골랐을 때의 안내.</summary>
    [CustomEditor(typeof(MapMarker))]
    public sealed class MapMarkerInspector : UnityEditor.Editor {
        public override void OnInspectorGUI() {
            var marker = (MapMarker)target;
            EditorGUILayout.HelpBox(Explain(marker.kind) + "\n씬 뷰에서 끌어 옮기고 Ctrl+S 또는 ▶ 를 누르면 반영돼요.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            var kind = (MapMarkerKind)EditorGUILayout.EnumPopup("종류", marker.kind);
            if (EditorGUI.EndChangeCheck()) {
                Undo.RecordObject(marker, "표식 종류 바꾸기");
                marker.kind = kind;
                EditorUtility.SetDirty(marker);
                var preview = marker.GetComponentInParent<MapPreview>();
                if (preview != null) {
                    preview.Rebuild();
                }
            }
        }

        private static string Explain(MapMarkerKind kind) {
            switch (kind) {
                case MapMarkerKind.Fire: return "모닥불: 주인공 시작 · 부활 위치, 할머니는 모닥불 왼쪽에 서요. 칸 단위로 저장돼요.";
                case MapMarkerKind.Ruin: return "폐허: 이야기 3단계에서 하루를 만나는 곳.";
                case MapMarkerKind.Cave: return "동굴: 보리가 숨어 있는 곳.";
                case MapMarkerKind.Rift: return "균열: 괴물이 나오는 곳. 복제하면 늘고 지우면 줄어요.";
                case MapMarkerKind.VillageTopLeft:
                case MapMarkerKind.VillageBottomRight: return "마을(결계) 모서리: 건물을 지을 수 있고 괴물이 못 들어오는 땅.";
                case MapMarkerKind.Gate: return "바위문: 마을 Lv 이 차면 열려요. 가로 위치만 쓰여요.";
                case MapMarkerKind.Tree: return "나무: 공격하면 나무 재료가 나와요. 놓은 자리 그대로 게임에 나와요 (복제 · 삭제 가능).";
                case MapMarkerKind.Rock: return "바위: 공격하면 돌이 나와요. 놓은 자리 그대로 게임에 나와요 (복제 · 삭제 가능).";
                case MapMarkerKind.Grandma: return "할머니: 마을에서 이야기를 들려주는 자리. 놓은 자리 그대로 게임에 나와요.";
                case MapMarkerKind.Bori: return "보리: 동굴에 숨어 있는 자리 (집을 지으면 마을로 이사). 놓은 자리 그대로 게임에 나와요.";
                case MapMarkerKind.BossSpawn: return "숲의 수호자: 바위문이 열리면 나타나는 자리. 놓은 자리 그대로 게임에 나와요.";
                default: return "보스 지역 시작: 이 선을 넘으면 수호자 전투가 시작돼요. 가로 위치만 쓰여요.";
            }
        }
    }
}
