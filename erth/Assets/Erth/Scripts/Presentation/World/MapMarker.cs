using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.World {
    public enum MapMarkerKind {
        Fire,
        Ruin,
        Cave,
        Rift,
        VillageTopLeft,
        VillageBottomRight,
        Gate,
        Boss,
        Tree,
        Rock,
        Grandma,
        Bori,
        BossSpawn
    }

    /// <summary>
    /// 편집 화면에서 끌어 옮기는 맵 표식. 모닥불 · 폐허 · 동굴 · 균열 · 마을 · 바위문 · 보스 지역선은 erth-data.json 의 world 값이 되고,
    /// 나무 · 바위 · 할머니 · 보리 · 수호자는 씬에 놓인 자리 그대로 게임에 나온다.
    /// 그림을 클릭해도 이 오브젝트가 선택되도록 SelectionBase.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class MapMarker : MonoBehaviour {
        public MapMarkerKind kind;

        /// <summary>열린 씬들에서 이 종류의 표식 (꺼진 오브젝트 포함 — 플레이 중 맵 편집은 꺼져 있다).</summary>
        public static List<MapMarker> FindAll(MapMarkerKind kind) {
            var list = new List<MapMarker>();
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) {
                    continue;
                }
                foreach (var root in scene.GetRootGameObjects()) {
                    foreach (var m in root.GetComponentsInChildren<MapMarker>(true)) {
                        if (m.kind == kind) {
                            list.Add(m);
                        }
                    }
                }
            }
            return list;
        }

        /// <summary>표식이 있으면 그 자리, 없으면 기본 자리.</summary>
        public static Vector2 PositionOr(MapMarkerKind kind, Vector2 fallback) {
            var list = FindAll(kind);
            return list.Count > 0 ? (Vector2)list[0].transform.position : fallback;
        }
    }
}
