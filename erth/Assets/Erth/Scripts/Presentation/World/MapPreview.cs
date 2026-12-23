using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Player;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 편집 화면(▶ 전)에서 맵을 보여 주고, 마커(MapMarker)를 끌어 맵 배치(world)를 고치게 한다.
    /// 게임 화면은 GameBootstrap 이 따로 만들므로 Play 중에는 꺼진다 (나무 · 바위 표식은 게임이 읽어 간다).
    /// 씬에는 표식만 저장되고, 바닥 · 캐릭터 · 도감 그림은 매번 다시 그려 저장하지 않는다.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MapPreview : MonoBehaviour {
        public const string GeneratedName = "PreviewArt";
        // 바닥 · 도감 · 표식 그림은 데이터에서 매번 다시 그리는 보기용이라 하이어라키에 숨기고 저장하지 않는다
        // (하이어라키에 보이는 것 = 옮기면 그대로 반영되는 것만). 표식 그림을 클릭하면 표식이 선택된다
        private const HideFlags GeneratedFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
        private const int GroundOrder = -30000;
        private const int FlagOrder = 20000;

        [Tooltip("바닥(마을 땅 · 바위문 · 보스 지역) 보기")]
        public bool showGround = true;

        [Tooltip("나무 · 바위 보기 (게임과 같은 씨앗으로 놓여 위치는 고정)")]
        public bool showNodes = true;

        [Tooltip("1P · 2P 자리에 캐릭터 그림 보기")]
        public bool showCharacters = true;

        [Tooltip("맵 아래에 게임의 모든 그림(건물 · 괴물 · 마법 · 주인공 동작 …)을 종류별로 늘어놓기")]
        public bool showGallery = true;

        public const string GalleryName = "Gallery";
        private const int GalleryColumns = 14;
        private const float GalleryCell = 3f;
        private const float GalleryTop = -2f;

        // 도감 묶음 순서와 그림 이름 → 묶음 (게임 안 쓰는 바닥 · 점 · 그림자 · 깃발은 뺌)
        private static readonly string[] GalleryGroups = {
            "Buildings (Lv 1-3)", "Monsters", "People", "Hero Frames", "Haru Frames", "Magic and Bullets", "Places and Nature", "Items and Weapons"
        };

        /// <summary>도감 루트 (에디터가 이름표를 그린다). 도감을 끄면 null.</summary>
        public Transform Gallery { get; private set; }

        /// <summary>도감 맨 아래 y (씬 뷰를 맵 + 도감에 맞출 때 쓴다).</summary>
        public float GalleryBottom { get; private set; }

        /// <summary>그림을 새로 만든 뒤 (자동 생성 루트). 에디터가 클릭 선택을 막는 데 쓴다.</summary>
        public static event Action<GameObject> Rebuilt;

        public GameConfig Config { get; private set; }
        public string LoadError { get; private set; }

        private Transform generated;
        private SpriteRenderer ground;
        private Sprite groundSprite;
        private Texture2D groundTexture;
        private WorldSpec drawn;
        private bool rebuildRequested;

        private void Awake() {
            if (Application.isPlaying) {
                gameObject.SetActive(false);
            }
        }

        // 켜고 끄는 도중에는 자식 오브젝트를 지울 수 없어(Unity 오류) 한 박자 뒤에 처리한다
        private void OnEnable() {
            if (!Application.isPlaying) {
                Later(() => {
                    if (isActiveAndEnabled && !Application.isPlaying) {
                        Rebuild();
                    }
                });
            }
        }

        private void OnDisable() {
            if (!Application.isPlaying) {
                Later(() => {
                    if (!isActiveAndEnabled) {
                        ClearGenerated();
                    }
                });
            }
        }

        private void Later(Action work) {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => {
                if (this != null) {
                    work();
                }
            };
#endif
        }

        // OnValidate 안에서는 오브젝트를 만들 수 없어 다음 Update 로 미룬다
        private void OnValidate() {
            rebuildRequested = true;
        }

        private void Update() {
            if (Application.isPlaying) {
                return;
            }
            if (rebuildRequested) {
                rebuildRequested = false;
                Rebuild();
                return;
            }
            if (Config == null) {
                return;
            }
            var now = ReadLayout();
            if (MapLayout.SameLayout(now, drawn)) {
                return;
            }
            // 균열 표식을 복제 · 삭제했으면 표식 그림까지 다시
            if (drawn == null || now.Rifts.Count != drawn.Rifts.Count) {
                Rebuild();
                return;
            }
            if (!MapLayout.SameGround(now, drawn) && showGround) {
                DrawGround(now);
            }
            drawn = now;
        }

        // ---------- 데이터 ----------
        /// <summary>erth-data.json 을 다시 읽고 그림을 새로 그린다.</summary>
        public void Rebuild() {
            Config = null;
            LoadError = null;
            switch (SceneServices.LoadConfig()) {
                case Result<GameConfig, ConfigFailure>.Success ok:
                    Config = ok.Data;
                    break;
                case Result<GameConfig, ConfigFailure>.Failure fail:
                    LoadError = fail.Error.ToString();
                    break;
            }
            ClearGenerated();
            if (Config == null) {
                return;
            }
            generated = NewChild(transform, GeneratedName).transform;
            var layout = ReadLayout();
            if (showGround) {
                DrawGround(layout);
            }
            // 나무 · 바위 표식이 씬에 있으면 그것이 원본 (없을 때만 게임 기본 자리를 보여 줌)
            if (showNodes && Markers(MapMarkerKind.Tree).Count == 0 && Markers(MapMarkerKind.Rock).Count == 0) {
                BuildNodes(layout);
            }
            BuildMarkerArt();
            if (showCharacters) {
                BuildSlotArt();
            }
            if (showGallery) {
                BuildGallery();
            }
            drawn = layout;
            Rebuilt?.Invoke(generated.gameObject);
        }

        public List<MapMarker> Markers(MapMarkerKind kind) {
            var list = new List<MapMarker>();
            foreach (var m in GetComponentsInChildren<MapMarker>(true)) {
                if (m.kind == kind) {
                    list.Add(m);
                }
            }
            // 균열 순서 = 하이어라키 순서 (복제 · 삭제로 균열 수를 바꿀 수 있게)
            list.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            return list;
        }

        /// <summary>지금 마커 위치로 만든 세계 배치. 없는 마커는 데이터 값을 그대로 쓴다.</summary>
        public WorldSpec ReadLayout() {
            var w = Config.World;
            Vector2 Pos(MapMarkerKind k, Vector2 fallback) {
                var list = Markers(k);
                return list.Count > 0 ? (Vector2)list[0].transform.position : fallback;
            }
            var fire = MapLayout.FireFromWorld(w, Pos(MapMarkerKind.Fire, MapLayout.FireToWorld(w)));
            var ruin = MapLayout.PointFromWorld(w, Pos(MapMarkerKind.Ruin, MapLayout.PointToWorld(w, w.Ruin)));
            var cave = MapLayout.PointFromWorld(w, Pos(MapMarkerKind.Cave, MapLayout.PointToWorld(w, w.Cave)));
            var riftMarkers = Markers(MapMarkerKind.Rift);
            IReadOnlyList<GridPoint> rifts = w.Rifts;
            if (riftMarkers.Count > 0) {
                var list = new List<GridPoint>();
                foreach (var m in riftMarkers) {
                    list.Add(MapLayout.PointFromWorld(w, m.transform.position));
                }
                rifts = list;
            }
            var village = MapLayout.VillageFromWorld(w, Pos(MapMarkerKind.VillageTopLeft, MapLayout.VillageTopLeft(w)),
                Pos(MapMarkerKind.VillageBottomRight, MapLayout.VillageBottomRight(w)));
            int gate = MapLayout.GateFromWorld(w, Pos(MapMarkerKind.Gate, MapLayout.GateToWorld(w)));
            int boss = MapLayout.BossFromWorld(w, Pos(MapMarkerKind.Boss, MapLayout.BossToWorld(w)));
            return MapLayout.WithLayout(w, fire, ruin, cave, rifts, village, gate, boss);
        }

        /// <summary>데이터 위치를 마커에 넣을 때 쓸 자리 (에디터가 Undo 와 함께 옮긴다).</summary>
        public Vector2 DataPosition(MapMarkerKind kind, int riftIndex) {
            var w = Config.World;
            switch (kind) {
                case MapMarkerKind.Fire: return MapLayout.FireToWorld(w);
                case MapMarkerKind.Ruin: return MapLayout.PointToWorld(w, w.Ruin);
                case MapMarkerKind.Cave: return MapLayout.PointToWorld(w, w.Cave);
                case MapMarkerKind.Rift: return MapLayout.PointToWorld(w, w.Rifts[Mathf.Clamp(riftIndex, 0, w.Rifts.Count - 1)]);
                case MapMarkerKind.VillageTopLeft: return MapLayout.VillageTopLeft(w);
                case MapMarkerKind.VillageBottomRight: return MapLayout.VillageBottomRight(w);
                case MapMarkerKind.Gate: return MapLayout.GateToWorld(w);
                case MapMarkerKind.Boss: return MapLayout.BossToWorld(w);
                // 데이터에 없는 표식의 처음 자리 = 게임 코드의 기본 자리
                case MapMarkerKind.Grandma: return new Map(w).Fire + new Vector2(-28f, -2f) * Map.Px;
                case MapMarkerKind.Bori: return new Map(w).Tile(w.Cave.X, w.Cave.Y) + Vector2.down * 0.6f;
                default: return new Map(w).Tile(44f, 16f);
            }
        }

        // ---------- 그림 ----------
        private void DrawGround(WorldSpec layout) {
            if (generated == null) {
                return;
            }
            if (ground == null) {
                ground = NewChild(generated, "Ground").AddComponent<SpriteRenderer>();
                ground.sortingOrder = GroundOrder;
            }
            DestroyGroundTexture();
            // 파일(ground.png)은 옛 배치일 수 있어 항상 코드로 새로 그린다 (▶ 할 때 파일도 다시 구움)
            var sprite = WorldArt.DrawGroundFresh(layout, false);
            sprite.hideFlags = HideFlags.DontSave;
            sprite.texture.hideFlags = HideFlags.DontSave;
            groundSprite = sprite;
            groundTexture = sprite.texture;
            ground.sprite = sprite;
        }

        private void BuildNodes(WorldSpec layout) {
            var root = NewChild(generated, "DefaultTreesAndRocks").transform;
            foreach (var s in WorldView.NodeSpots(new Map(layout))) {
                Art(root, s.tree ? "Tree" : "Rock", s.tree ? WorldArt.Tree() : WorldArt.Rock(), s.pos);
            }
        }

        // 마커마다 알아보기 쉬운 그림을 붙인다 (그림은 저장 안 됨, 클릭하면 마커가 선택됨)
        private void BuildMarkerArt() {
            foreach (var m in GetComponentsInChildren<MapMarker>(true)) {
                var sprite = MarkerSprite(m.kind);
                var offset = m.kind == MapMarkerKind.Fire ? Vector2.down * 0.4f : Vector2.zero;
                var sr = Art(m.transform, "Art", sprite, (Vector2)m.transform.position + offset);
                sr.transform.localPosition = offset;
                if (IsFlag(m.kind)) {
                    sr.sortingOrder = FlagOrder;
                }
            }
        }

        // 마을 모서리 · 바위문 · 보스 지역 깃발은 다른 그림에 가리지 않게 맨 앞
        private static bool IsFlag(MapMarkerKind kind) {
            return kind == MapMarkerKind.VillageTopLeft || kind == MapMarkerKind.VillageBottomRight
                || kind == MapMarkerKind.Gate || kind == MapMarkerKind.Boss;
        }

        private static Sprite MarkerSprite(MapMarkerKind kind) {
            switch (kind) {
                case MapMarkerKind.Fire: return WorldArt.Campfire(0);
                case MapMarkerKind.Ruin: return WorldArt.Ruin();
                case MapMarkerKind.Cave: return WorldArt.Cave();
                case MapMarkerKind.Rift: return WorldArt.Rift(0);
                case MapMarkerKind.Tree: return WorldArt.Tree();
                case MapMarkerKind.Rock: return WorldArt.Rock();
                case MapMarkerKind.Grandma: return WorldArt.Grandma(0);
                case MapMarkerKind.Bori: return WorldArt.Bori(0, false);
                case MapMarkerKind.BossSpawn: return WorldArt.Boss(0);
                default: return WorldArt.Marker();
            }
        }

        // 1P · 2P 자리에 캐릭터 그림 (그림은 저장 안 됨, 클릭하면 자리가 선택됨)
        private void BuildSlotArt() {
            foreach (var slot in PlayerSlots()) {
                var look = slot.index == 0 ? Look.Default : Look.Haru;
                var frames = HeroArt.Build(look, Config.Look);
                var sr = Art(slot.transform, "Art", frames.Idle[0], slot.transform.position);
                sr.transform.localPosition = Vector3.zero;
            }
        }

        private static List<PlayerSlot> PlayerSlots() {
            return new List<PlayerSlot>(FindObjectsByType<PlayerSlot>(FindObjectsInactive.Include));
        }

        // 맵 아래 도감: 묶음마다 한 줄씩, 그림은 GalleryColumns 칸마다 줄바꿈
        private void BuildGallery() {
            var groups = new List<(string name, List<(string name, Sprite sprite)> items)>();
            foreach (var g in GalleryGroups) {
                groups.Add((g, new List<(string, Sprite)>()));
            }
            var files = new List<Sprite>(Resources.LoadAll<Sprite>(SpriteStore.Folder));
            files.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var sprite in files) {
                int g = GroupOf(sprite.name);
                if (g >= 0) {
                    groups[g].items.Add((sprite.name, sprite));
                }
            }
            AddFrames(groups[3].items, "hero", HeroArt.Build(Look.Default, Config.Look));
            AddFrames(groups[4].items, "haru", HeroArt.Build(Look.Haru, Config.Look));

            var map = new Map(Config.World);
            Gallery = NewChild(generated, GalleryName).transform;
            Gallery.position = new Vector3(map.Tile(0f, 0f).x, map.Tile(0f, Config.World.Height).y + GalleryTop - 1f);
            float y = 0f;
            foreach (var (name, items) in groups) {
                if (items.Count == 0) {
                    continue;
                }
                var group = NewChild(Gallery, name).transform;
                group.localPosition = new Vector3(0f, y);
                for (int i = 0; i < items.Count; i++) {
                    var pos = (Vector2)group.position + new Vector2((i % GalleryColumns) * GalleryCell + 1.5f, -(i / GalleryColumns) * GalleryCell - 1.6f);
                    Art(group, items[i].name, items[i].sprite, pos);
                }
                y -= ((items.Count - 1) / GalleryColumns + 1) * GalleryCell + 1f;
            }
            GalleryBottom = Gallery.position.y + y;
        }

        private static void AddFrames(List<(string, Sprite)> list, string who, HeroFrames f) {
            foreach (HeroPose pose in Enum.GetValues(typeof(HeroPose))) {
                var sprites = f.For(pose);
                if (sprites == null) {
                    continue;
                }
                for (int i = 0; i < sprites.Length; i++) {
                    list.Add((who + "_" + pose.ToString().ToLowerInvariant() + "_" + i, sprites[i]));
                }
            }
        }

        // 그림 이름 → 도감 묶음 번호 (GalleryGroups 순서). 게임 화면에 따로 안 나오는 것은 -1
        private static int GroupOf(string name) {
            if (name.StartsWith("b_")) {
                return 0;
            }
            if (name.StartsWith("slime_") || name.StartsWith("boss_")) {
                return 1;
            }
            if (name.StartsWith("grandma_") || name.StartsWith("bori_")) {
                return 2;
            }
            if (name.StartsWith("spell_") || name.StartsWith("bullet_") || name.StartsWith("mark_") || name == "arrow") {
                return 5;
            }
            if (name.StartsWith("rift") || name.StartsWith("fire_") || name == "tree" || name == "rock" || name == "stump" || name == "ruin" || name == "cave") {
                return 6;
            }
            if (name.StartsWith("pickup_") || name.StartsWith("weapon_")) {
                return 7;
            }
            return -1;
        }

        private static SpriteRenderer Art(Transform parent, string name, Sprite sprite, Vector2 pos) {
            var go = NewChild(parent, name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortOrder(pos);
            return sr;
        }

        // YSort 와 같은 규칙: 아래쪽이 앞
        private static int SortOrder(Vector2 pos) {
            return -Mathf.RoundToInt(pos.y * 100f);
        }

        private static GameObject NewChild(Transform parent, string name) {
            var go = new GameObject(name) { hideFlags = GeneratedFlags };
            go.transform.SetParent(parent, false);
            return go;
        }

        // 스크립트를 다시 불러온 뒤에도 남아 있는 옛 그림까지 지운다 (저장 안 되는 오브젝트만)
        private void ClearGenerated() {
            var doomed = new List<GameObject>();
            var owned = new List<Transform>(GetComponentsInChildren<Transform>(true));
            foreach (var slot in PlayerSlots()) {
                owned.AddRange(slot.GetComponentsInChildren<Transform>(true));
            }
            foreach (var t in owned) {
                bool flagged = (t.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0;
                bool parentFlagged = t.parent != null && (t.parent.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0;
                if (flagged && !parentFlagged) {
                    doomed.Add(t.gameObject);
                }
            }
            DestroyGroundTexture();
            foreach (var go in doomed) {
                if (go != null) {
                    DestroyImmediate(go);
                }
            }
            generated = null;
            ground = null;
            Gallery = null;
        }

        private void DestroyGroundTexture() {
            if (ground != null) {
                ground.sprite = null;
            }
            if (groundSprite != null) {
                DestroyImmediate(groundSprite);
            }
            if (groundTexture != null) {
                DestroyImmediate(groundTexture);
            }
            groundSprite = null;
            groundTexture = null;
        }
    }
}
