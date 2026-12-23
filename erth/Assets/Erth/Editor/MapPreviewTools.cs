using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Dto;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Player;
using Erth.UI;
using Erth.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 편집 미리보기(MapPreview)를 Main 씬에 자동으로 두고, 마커 위치를 erth-data.json 에 저장한다.
    /// 저장 시점: 인스펙터 버튼 · 씬 저장(Ctrl+S) · ▶ 누를 때. 데이터 파일이 바뀌면 마커도 따라 옮긴다.
    /// </summary>
    [InitializeOnLoad]
    public static class MapPreviewTools {
        public const string RootName = SceneNames.Map;

        // 표식 이름은 영어 (종류마다 하나). 균열 · 나무 · 바위는 번호를 붙인다
        private static readonly (MapMarkerKind kind, string name)[] Singles = {
            (MapMarkerKind.Fire, "Campfire (Start)"),
            (MapMarkerKind.Ruin, "Ruin (Meet Haru)"),
            (MapMarkerKind.Cave, "Cave"),
            (MapMarkerKind.VillageTopLeft, "Village Corner TopLeft"),
            (MapMarkerKind.VillageBottomRight, "Village Corner BottomRight"),
            (MapMarkerKind.Gate, "Rock Gate"),
            (MapMarkerKind.Boss, "Boss Zone Line"),
            (MapMarkerKind.Grandma, "Grandma"),
            (MapMarkerKind.Bori, "Bori (Hiding)"),
            (MapMarkerKind.BossSpawn, "Guardian (Boss)"),
        };

        private static readonly (MapMarkerKind kind, string prefix)[] Numbered = {
            (MapMarkerKind.Rift, "Rift "), (MapMarkerKind.Tree, "Tree "), (MapMarkerKind.Rock, "Rock "),
        };

        static MapPreviewTools() {
            // 바닥 · 도감(보기용, 하이어라키에 숨김)은 클릭되지 않게 — 그 아래 표식을 고르기 쉽게
            MapPreview.Rebuilt += root => SceneVisibilityManager.instance.DisablePicking(root, true);
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneSaving += (scene, path) => SaveIfChanged(scene, false);
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += () => {
                if (!Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode) {
                    EnsureIn(SceneManager.GetActiveScene(), false);
                }
            };
        }

        // Main 씬이 이미 열려 있으면 다시 불러오지 않는다 (고치던 것이 사라진 것처럼 보이지 않게) — 씬 뷰만 맵에 맞춤
        [MenuItem("erth/맵 전체 보기 (플레이 씬)", false, 1)]
        public static void OpenFromMenu() {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != SetupPaths.MainScene) {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                    return;
                }
                scene = EditorSceneManager.OpenScene(SetupPaths.MainScene);
            }
            var preview = EnsureIn(scene, false);
            if (preview != null) {
                FrameSceneView(preview);
            }
        }

        // 테스트가 씬을 덧붙여 열 때(Additive)는 건드리지 않는다
        private static void OnSceneOpened(Scene scene, OpenSceneMode mode) {
            if (mode == OpenSceneMode.Single && !Application.isBatchMode) {
                EnsureIn(scene, false);
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (state != PlayModeStateChange.ExitingEditMode) {
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                SaveIfChanged(SceneManager.GetSceneAt(i), true);
            }
            RebakeGroundIfStale();
        }

        // ---------- 씬에 두기 ----------
        /// <summary>Main 씬이면 미리보기와 빠진 마커를 만든다. 다른 씬은 그대로 둔다.</summary>
        public static MapPreview EnsureIn(Scene scene, bool frame) {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != SetupPaths.MainScene) {
                return null;
            }
            bool renamed = RenameOldObjects(scene);
            var preview = Find(scene);
            bool created = false;
            if (preview == null) {
                var go = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(go, scene);
                preview = go.AddComponent<MapPreview>();
                created = true;
            }
            if (preview.Config == null) {
                preview.Rebuild();
            }
            if (preview.Config == null) {
                Debug.LogWarning("[erth] 맵 미리보기: 데이터 파일을 읽지 못했어요 — " + preview.LoadError);
                return preview;
            }
            // 자식이 많아(표식 · 나무 · 도감) 맨 아래에 둔다 — 카메라 · 게임 오브젝트가 위에 보이게
            if (preview.transform.parent == null && preview.transform.GetSiblingIndex() != scene.rootCount - 1) {
                preview.transform.SetAsLastSibling();
                renamed = true;
            }
            // 예전 버전은 EditorOnly(빌드 제외)였지만, 나무 · 바위 표식을 게임이 읽으므로 빌드에 넣는다
            if (preview.CompareTag("EditorOnly")) {
                preview.tag = "Untagged";
                renamed = true;
            }
            bool added = AddMissingMarkers(preview) | renamed;
            added |= NormalizeMarkerNames(preview);
            added |= EnsureCameraRig(scene, preview);
            added |= EnsureGameObjects(scene, preview);
            if (created || added) {
                preview.Rebuild();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[erth] Main 씬에 맵 편집 미리보기를 준비했어요. 하이어라키의 '" + RootName + "' 아래 표식을 끌어 옮기세요.");
            }
            if (created || frame) {
                FrameSceneView(preview);
            }
            return preview;
        }

        // Main Camera 에 CameraRig(따라가기 · 타격감 설정)를 붙이고, 처음 한 번은 시작 지점을 비추게 둔다
        private static bool EnsureCameraRig(Scene scene, MapPreview preview) {
            Camera cam = null;
            foreach (var root in scene.GetRootGameObjects()) {
                cam = root.GetComponentInChildren<Camera>(true);
                if (cam != null) {
                    break;
                }
            }
            if (cam == null || cam.GetComponent<CameraRig>() != null) {
                return false;
            }
            cam.gameObject.AddComponent<CameraRig>();
            MoveCameraToStart(cam, preview);
            return true;
        }

        // ▶ 때 게임이 쓰는 오브젝트를 씬에 미리 둔다: Game(시스템 자리) · Player1 · Player2 — GameBootstrap 에 연결
        private static readonly (string name, string note)[] SystemSlots = {
            (SceneNames.Fx, "타격 · 폭발 · 마법 이펙트 (파티클) — Scripts/Presentation/Fx/FxSystem.cs"),
            (SceneNames.Sound, "효과음 · 배경음악 — Fx/Sfx.cs"),
            (SceneNames.DayNight, "게임 시계 낮밤 · 조명 · 회색 세상 — World/DayNight.cs"),
            (SceneNames.World, "바닥 · 나무 · 바위 · 폐허 · 동굴 · 균열 · 모닥불 (배치는 '맵 편집' 표식) — World/WorldView.cs"),
            (SceneNames.Village, "지은 건물 그림 — Village/VillageView.cs"),
            (SceneNames.Build, "건설 모드 (Z) — Village/BuildMode.cs"),
            (SceneNames.Enemies, "괴물 생성 · 보스 — Enemies/EnemySpawner.cs"),
            (SceneNames.Story, "할머니 · 모모 · 보리 · 이야기 진행 — Story/StoryDirector.cs"),
            (SceneNames.Dialogue, "대화 상자 — UI/DialogueBox.cs"),
            (SceneNames.Hud, "자원 · 체력 · 시계 · 목표 표시 — UI/Hud.cs"),
            (SceneNames.Touch, "휴대폰 · 태블릿 터치 조작 (GameBootstrap 의 기기 설정) — UI/TouchControls.cs"),
            (SceneNames.Menus, "타이틀 · 일시정지 · 게임오버 · 엔딩 화면 — UI/Overlays.cs"),
            (SceneNames.Wardrobe, "상점 앞에서 여는 상점 화면 (골드로 외모 사기 · 갈아입기, 조각은 하이어라키에서 수정) — UI/WardrobeScreen.cs"),
            (SceneNames.Life, "모닥불 요리 · 상점 진열 화면 (하이어라키에서 수정) — UI/LifeScreen.cs"),
            (SceneNames.Guide, "처음 플레이 조작 익히기 (반투명 화면 · 큰 키 하나씩, 인스펙터에서 단계 · 글자 크기 수정, 게임 중 H 로 다시 보기) — UI/ControlsGuide.cs"),
        };

        private static bool EnsureGameObjects(Scene scene, MapPreview preview) {
            GameBootstrap boot = null;
            foreach (var root in scene.GetRootGameObjects()) {
                boot = root.GetComponentInChildren<GameBootstrap>(true);
                if (boot != null) {
                    break;
                }
            }
            if (boot == null) {
                return false;
            }
            bool changed = false;
            if (boot.gameRoot == null) {
                var go = FindRoot(scene, SceneNames.GameRoot) ?? NewRoot(scene, SceneNames.GameRoot);
                Note(go, "▶ 하면 여기에 게임 본체(Game)가 붙고, 아래 자식마다 시스템이 붙어요. 자식 이름은 바꾸지 마세요.");
                boot.gameRoot = go.transform;
                changed = true;
            }
            foreach (var (name, note) in SystemSlots) {
                var child = boot.gameRoot.Find(name);
                if (child == null) {
                    child = new GameObject(name).transform;
                    child.SetParent(boot.gameRoot, false);
                    changed = true;
                }
                changed |= Note(child.gameObject, note);
            }
            // 조작법 카드는 미리 붙여 두어 인스펙터에서 카드 내용을 고칠 수 있게 (UI는 ▶ 뒤 처음 열 때 만들어짐)
            var guide = boot.gameRoot.Find(SceneNames.Guide);
            if (guide != null && guide.GetComponent<ControlsGuide>() == null) {
                guide.gameObject.AddComponent<ControlsGuide>();
                changed = true;
            }
            changed |= EnsureSlot(scene, preview, ref boot.player1, 0, SceneNames.Player1, -14f);
            changed |= EnsureSlot(scene, preview, ref boot.player2, 1, SceneNames.Player2, 14f);
            changed |= EnsureLook(boot);
            if (changed) {
                EditorUtility.SetDirty(boot);
            }
            return changed;
        }

        // 픽셀 글꼴 · UI 테마를 연결 (사용자가 다른 것을 넣었으면 그대로 둔다)
        private static bool EnsureLook(GameBootstrap boot) {
            bool changed = false;
            if (boot.koreanFont == null) {
                boot.koreanFont = UiAssets.LoadFont();
                changed |= boot.koreanFont != null;
            } else {
                UiAssets.LoadFont();
            }
            if (boot.uiTheme == null) {
                boot.uiTheme = UiAssets.EnsureTheme();
                changed = true;
            } else {
                UiAssets.EnsureTheme();
            }
            return changed;
        }

        private static bool EnsureSlot(Scene scene, MapPreview preview, ref PlayerSlot slot, int index, string name, float offsetPx) {
            if (slot != null) {
                return false;
            }
            var go = NewRoot(scene, name);
            slot = go.AddComponent<PlayerSlot>();
            slot.index = index;
            Note(go, index == 0
                ? "1P 주인공 시작 위치. 옮기면 새 게임이 여기서 시작해요. ▶ 하면 이 오브젝트가 주인공이 돼요."
                : "2P 하루 시작 위치 (같은 기기 2인). 혼자 할 때 하루는 이야기 중 폐허에서 만나요.");
            if (preview.Config != null) {
                var fire = new Map(preview.ReadLayout()).Fire;
                go.transform.position = fire + new Vector2(offsetPx, -20f) * Map.Px;
            }
            return true;
        }

        private static GameObject FindRoot(Scene scene, string name) {
            foreach (var root in scene.GetRootGameObjects()) {
                if (root.name == name) {
                    return root;
                }
            }
            return null;
        }

        private static GameObject NewRoot(Scene scene, string name) {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        // 메모 내용이 다를 때만 바꾼다 (사용자가 덧붙인 메모는 그 아래 줄에 쓰면 됨 — 첫 설명만 갱신)
        private static bool Note(GameObject go, string text) {
            var note = go.GetComponent<SceneNote>();
            if (note == null) {
                note = go.AddComponent<SceneNote>();
            }
            if (note.note != null && note.note.StartsWith(text)) {
                return false;
            }
            note.note = string.IsNullOrEmpty(note.note) ? text : text + "\n" + DropOldFirstLine(note.note);
            return true;
        }

        private static string DropOldFirstLine(string s) {
            int nl = s.IndexOf('\n');
            return nl < 0 ? "" : s.Substring(nl + 1);
        }

        /// <summary>카메라를 모닥불(시작 지점) 위로 옮긴다 — ▶ 전에도 Game 창에 시작 화면이 보이게.</summary>
        public static void MoveCameraToStart(Camera cam, MapPreview preview) {
            if (cam == null || preview == null || preview.Config == null) {
                return;
            }
            var w = preview.ReadLayout();
            Vector2 fire = MapLayout.FireToWorld(w);
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float x = Mathf.Clamp(fire.x, halfW, Mathf.Max(halfW, w.Width - halfW));
            float y = Mathf.Clamp(fire.y, halfH, Mathf.Max(halfH, w.Height - halfH));
            Undo.RecordObject(cam.transform, "카메라를 시작 지점으로");
            cam.transform.position = new Vector3(x, y, cam.transform.position.z);
        }

        // 예전 짧은 이름(Fx · Sfx · Game …)을 "하는 일 (클래스)" 이름으로 바꾼다 — SceneNames 한곳에서 관리
        private static bool RenameOldObjects(Scene scene) {
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                    if ((t.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0) {
                        continue;
                    }
                    foreach (var (old, now) in SceneNames.Renamed) {
                        if (t.name == old) {
                            t.name = now;
                            changed = true;
                            break;
                        }
                    }
                }
            }
            return changed;
        }

        public static MapPreview Find(Scene scene) {
            if (!scene.IsValid() || !scene.isLoaded) {
                return null;
            }
            foreach (var root in scene.GetRootGameObjects()) {
                var p = root.GetComponentInChildren<MapPreview>(true);
                if (p != null) {
                    return p;
                }
            }
            return null;
        }

        private static bool AddMissingMarkers(MapPreview preview) {
            bool added = false;
            foreach (var (kind, name) in Singles) {
                if (preview.Markers(kind).Count == 0) {
                    AddMarker(preview, kind, name, preview.DataPosition(kind, 0));
                    added = true;
                }
            }
            // 나무 · 바위: 처음 한 번 게임 기본 자리에 진짜 표식으로 깔아 둔다 (그 뒤로는 씬이 원본)
            if (preview.Markers(MapMarkerKind.Tree).Count == 0 && preview.Markers(MapMarkerKind.Rock).Count == 0) {
                var holder = new GameObject(NodesName).transform;
                holder.SetParent(preview.transform, false);
                int trees = 0, rocks = 0;
                foreach (var spot in WorldView.NodeSpots(new Map(preview.ReadLayout()))) {
                    var m = AddMarker(preview, spot.tree ? MapMarkerKind.Tree : MapMarkerKind.Rock,
                        spot.tree ? "Tree " + (++trees) : "Rock " + (++rocks), spot.pos);
                    m.transform.SetParent(holder, true);
                }
                added = true;
            }
            var rifts = preview.Config.World.Rifts;
            if (preview.Markers(MapMarkerKind.Rift).Count == 0) {
                for (int i = 0; i < rifts.Count; i++) {
                    AddMarker(preview, MapMarkerKind.Rift, "Rift " + (i + 1), preview.DataPosition(MapMarkerKind.Rift, i));
                }
                added = rifts.Count > 0 || added;
            }
            return added;
        }

        public const string NodesName = "TreesAndRocks";

        // 표식 이름을 영어 규칙으로 맞춘다 (예전 한글 이름 · 복제로 생긴 "(1)" 이름 정리)
        private static bool NormalizeMarkerNames(MapPreview preview) {
            bool changed = false;
            foreach (var (kind, name) in Singles) {
                foreach (var m in preview.Markers(kind)) {
                    changed |= SetName(m.gameObject, name);
                }
            }
            foreach (var (kind, prefix) in Numbered) {
                var list = preview.Markers(kind);
                for (int i = 0; i < list.Count; i++) {
                    changed |= SetName(list[i].gameObject, prefix + (i + 1));
                }
            }
            var holder = FindNodesHolder(preview);
            if (holder != null) {
                changed |= SetName(holder.gameObject, NodesName);
            }
            return changed;
        }

        private static Transform FindNodesHolder(MapPreview preview) {
            foreach (Transform child in preview.transform) {
                if (child.GetComponent<MapMarker>() == null && child.GetComponentInChildren<MapMarker>(true) != null) {
                    return child;
                }
            }
            return null;
        }

        private static bool SetName(GameObject go, string name) {
            if (go.name == name) {
                return false;
            }
            go.name = name;
            return true;
        }

        public static MapMarker AddMarker(MapPreview preview, MapMarkerKind kind, string name, Vector2 pos) {
            var go = new GameObject(name);
            go.transform.SetParent(preview.transform, false);
            go.transform.position = pos;
            var marker = go.AddComponent<MapMarker>();
            marker.kind = kind;
            return marker;
        }

        /// <summary>씬 뷰를 맵 + 도감 전체가 보이게 맞춘다.</summary>
        public static void FrameSceneView(MapPreview preview) {
            var view = SceneView.lastActiveSceneView;
            if (view == null || preview.Config == null) {
                return;
            }
            var w = preview.Config.World;
            float bottom = preview.Gallery != null ? preview.GalleryBottom : 0f;
            view.in2DMode = true;
            view.Frame(new Bounds(new Vector3(w.Width / 2f, (w.Height + bottom) / 2f, 0f), new Vector3(w.Width, w.Height - bottom, 1f)), false);
        }

        // ---------- 데이터 ↔ 마커 ----------
        /// <summary>마커 위치를 데이터에 쓴다. 바뀐 것이 없으면 아무것도 하지 않는다.</summary>
        public static bool SaveIfChanged(Scene scene, bool quiet) {
            var preview = scene.IsValid() && scene.isLoaded ? Find(scene) : null;
            if (preview == null || preview.Config == null) {
                return false;
            }
            return Save(preview, quiet, false);
        }

        public static bool Save(MapPreview preview, bool quiet, bool force) {
            if (!File.Exists(GameDataDocument.DataPath)) {
                return false;
            }
            var parsed = GameDataDocument.Parse(File.ReadAllText(GameDataDocument.DataPath));
            if (parsed is Result<GameDataDto, string>.Failure failure) {
                Debug.LogError("[erth] 맵 배치를 저장하지 못했어요 — 데이터 파일 오류: " + failure.Error);
                return false;
            }
            var dto = ((Result<GameDataDto, string>.Success)parsed).Data;
            var layout = preview.ReadLayout();
            if (!force && MapLayout.SameLayout(layout, CurrentWorld(dto, preview.Config.World))) {
                return false;
            }
            WriteLayout(dto.world, layout);
            string json = GameDataDocument.ToJson(dto);
            if (GameDataDocument.Parse(json) is Result<GameDataDto, string>.Failure bad) {
                Debug.LogError("[erth] 맵 배치를 저장하지 않았어요 — " + bad.Error);
                return false;
            }
            File.WriteAllText(GameDataDocument.DataPath, json + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(GameDataDocument.DataPath, ImportAssetOptions.ForceSynchronousImport);
            RebakeGroundIfStale();
            if (!quiet) {
                Debug.Log("[erth] 맵 배치를 erth-data.json 에 저장했어요.");
            }
            return true;
        }

        // 파일의 world 값 (데이터 편집기에서 바뀌었을 수 있어 파일 기준으로 비교)
        private static WorldSpec CurrentWorld(GameDataDto dto, WorldSpec fallback) {
            var w = dto.world;
            if (w == null || w.fire == null || w.ruin == null || w.cave == null || w.village == null || w.rifts == null) {
                return fallback;
            }
            return MapLayout.WithLayout(fallback, new GridPoint(w.fire.x, w.fire.y), new GridPoint(w.ruin.x, w.ruin.y),
                new GridPoint(w.cave.x, w.cave.y), w.rifts.Select(r => new GridPoint(r.x, r.y)).ToList(),
                new GridArea(w.village.x0, w.village.y0, w.village.x1, w.village.y1), w.gateX, w.bossX);
        }

        private static void WriteLayout(WorldDto w, WorldSpec layout) {
            w.fire = new Vec2Dto { x = layout.Fire.X, y = layout.Fire.Y };
            w.ruin = new Vec2Dto { x = layout.Ruin.X, y = layout.Ruin.Y };
            w.cave = new Vec2Dto { x = layout.Cave.X, y = layout.Cave.Y };
            w.rifts = layout.Rifts.Select(r => new Vec2Dto { x = r.X, y = r.Y }).ToArray();
            w.village = new RectDto { x0 = layout.Village.X0, y0 = layout.Village.Y0, x1 = layout.Village.X1, y1 = layout.Village.Y1 };
            w.gateX = layout.GateX;
            w.bossX = layout.BossX;
        }

        /// <summary>erth-data.json 의 world 에 자리가 있는 표식인가. 나무 · 바위 · 할머니 · 보리 · 수호자는 아니다.</summary>
        public static bool StoredInData(MapMarkerKind kind) {
            return kind <= MapMarkerKind.Boss;
        }

        /// <summary>데이터 파일 값으로 마커를 옮긴다 (되돌리기 가능).</summary>
        public static void LoadFromData(MapPreview preview) {
            preview.Rebuild();
            if (preview.Config == null) {
                return;
            }
            var rifts = preview.Config.World.Rifts;
            var riftMarkers = preview.Markers(MapMarkerKind.Rift);
            for (int i = rifts.Count; i < riftMarkers.Count; i++) {
                Undo.DestroyObjectImmediate(riftMarkers[i].gameObject);
            }
            for (int i = riftMarkers.Count; i < rifts.Count; i++) {
                var m = AddMarker(preview, MapMarkerKind.Rift, "Rift " + (i + 1), preview.DataPosition(MapMarkerKind.Rift, i));
                Undo.RegisterCreatedObjectUndo(m.gameObject, "균열 표식");
            }
            bool changed = rifts.Count != riftMarkers.Count;
            foreach (var m in preview.GetComponentsInChildren<MapMarker>(true)) {
                if (!StoredInData(m.kind)) {
                    continue;   // 씬에 놓은 자리가 원본이라 건드리지 않는다
                }
                int index = m.kind == MapMarkerKind.Rift ? preview.Markers(MapMarkerKind.Rift).IndexOf(m) : 0;
                Vector3 pos = preview.DataPosition(m.kind, index);
                if ((m.transform.position - pos).sqrMagnitude > 1e-6f) {
                    Undo.RecordObject(m.transform, "데이터에서 맵 배치 불러오기");
                    m.transform.position = pos;
                    changed = true;
                }
            }
            changed |= AddMissingMarkers(preview);
            preview.Rebuild();
            if (changed) {
                EditorSceneManager.MarkSceneDirty(preview.gameObject.scene);
            }
        }

        // ---------- 바닥 그림 파일 ----------
        /// <summary>바닥 PNG(ground · ground_open)가 지금 데이터와 다르면 다시 굽는다 (게임은 이 파일을 쓴다).</summary>
        public static void RebakeGroundIfStale() {
            var result = new GameConfigRepository(new ResourcesConfigDataSource()).Load();
            if (result is not Result<GameConfig, ConfigFailure>.Success ok) {
                return;
            }
            bool changed = false;
            SetupPaths.EnsureFolder(AssetBaker.ArtFolder);
            foreach (bool open in new[] { false, true }) {
                var sprite = WorldArt.DrawGroundFresh(ok.Data.World, open);
                byte[] png = sprite.texture.EncodeToPNG();
                string path = AssetBaker.ArtFolder + "/" + (open ? "ground_open" : "ground") + ".png";
                bool exists = File.Exists(path);
                if (!exists || !File.ReadAllBytes(path).SequenceEqual(png)) {
                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    if (!exists) {
                        AssetBaker.ApplyPivot(path, sprite);
                    }
                    changed = true;
                }
                Object.DestroyImmediate(sprite.texture);
                Object.DestroyImmediate(sprite);
            }
            if (changed) {
                SpriteStore.Clear();
                Debug.Log("[erth] 맵 배치가 바뀌어 바닥 그림(ground.png · ground_open.png)을 다시 구웠어요.");
            }
        }
    }

    /// <summary>데이터 파일이 바뀌면(데이터 편집기 저장 등) 열린 미리보기의 마커를 따라 옮긴다.</summary>
    public sealed class MapPreviewDataWatcher : AssetPostprocessor {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom) {
            if (!imported.Contains(GameDataDocument.DataPath) || EditorApplication.isPlayingOrWillChangePlaymode) {
                return;
            }
            EditorApplication.delayCall += () => {
                for (int i = 0; i < SceneManager.sceneCount; i++) {
                    var preview = MapPreviewTools.Find(SceneManager.GetSceneAt(i));
                    if (preview != null) {
                        MapPreviewTools.LoadFromData(preview);
                    }
                }
            };
        }
    }
}
