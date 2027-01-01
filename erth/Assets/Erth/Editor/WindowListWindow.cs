using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 편집 화면에서 창을 하나씩 켜 보며 고치는 목록. 씬의 캔버스 창을 모아 두고 「이것만 보기」로 한 창만 켜 Scene 뷰에 맞춘다.
    /// 켜짐 · 꺼짐은 굽는 값이 아니고(실행 때는 게임이 정한다), 저장은 직접 한다. 되돌리려면 Ctrl+Z.
    /// </summary>
    public sealed class WindowListWindow : EditorWindow {
        private const string Menu = "erth/창 목록 (편집 화면에서 창 보기)";
        private readonly List<RectTransform> windows = new List<RectTransform>();
        private Vector2 scroll;

        [MenuItem(Menu, false, 35)]
        private static void Open() {
            GetWindow<WindowListWindow>("erth 창 목록").Refresh();
        }

        [MenuItem(Menu, true)]
        private static bool CanOpen() {
            return !Application.isPlaying;
        }

        private void OnFocus() {
            Refresh();
        }

        private void OnHierarchyChange() {
            Refresh();
            Repaint();
        }

        private void Refresh() {
            windows.Clear();
            var scene = SceneManager.GetActiveScene();
            if (scene.isLoaded && !Application.isPlaying) {
                windows.AddRange(WindowListModel.Gather(scene));
            }
        }

        private void OnGUI() {
            if (Application.isPlaying) {
                EditorGUILayout.HelpBox("플레이를 멈춘 편집 화면에서만 씀", MessageType.Info);
                return;
            }
            if (windows.Count == 0 && !SceneManager.GetActiveScene().path.EndsWith("Play.unity")) {
                EditorGUILayout.HelpBox("창이 없습니다 — 플레이 · 타이틀 · 캐릭터 씬을 열어 주세요 (플레이 씬에 빠진 창은 erth → 빠진 창 씬에 만들기)", MessageType.Info);
                return;
            }
            var missing = SceneManager.GetActiveScene().path.EndsWith("Play.unity") ? WindowListModel.MissingFrom(windows.Where(w => w != null).Select(WindowListModel.Key)) : null;
            if (missing != null && missing.Count > 0) {
                EditorGUILayout.HelpBox("씬에 없는 창 " + missing.Count + "개: " + string.Join(", ", missing) + "\n메뉴 " + WindowListModel.CreateMenuName + " 를 누르고 Ctrl+S 로 저장하세요", MessageType.Warning);
            }
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("모두 켜기")) {
                    SetAll(true);
                }
                if (GUILayout.Button("모두 끄기")) {
                    SetAll(false);
                }
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            string lastGroup = null;
            for (int i = 0; i < windows.Count; i++) {
                var w = windows[i];
                if (w == null) {
                    continue;
                }
                string group = WindowListModel.GroupTitle(WindowListModel.Key(w));
                if (group != lastGroup) {
                    EditorGUILayout.LabelField(group, EditorStyles.miniBoldLabel);
                    lastGroup = group;
                }
                using (new EditorGUILayout.HorizontalScope()) {
                    bool isOn = EditorGUILayout.ToggleLeft(WindowListModel.Label(w.parent.name, w.name), w.gameObject.activeSelf);
                    if (isOn != w.gameObject.activeSelf) {
                        SetActive(w, isOn);
                    }
                    if (GUILayout.Button("이것만 보기", GUILayout.Width(90f))) {
                        ShowOnly(i);
                    }
                    if (GUILayout.Button("선택", GUILayout.Width(50f))) {
                        Focus(w);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void ShowOnly(int index) {
            var states = WindowListModel.OnlyThis(windows.Count, index);
            for (int i = 0; i < windows.Count; i++) {
                if (windows[i] != null) {
                    SetActive(windows[i], states[i]);
                }
            }
            Focus(windows[index]);
        }

        private void SetAll(bool isOn) {
            foreach (var w in windows) {
                if (w != null) {
                    SetActive(w, isOn);
                }
            }
        }

        private static void SetActive(RectTransform w, bool isOn) {
            Undo.RecordObject(w.gameObject, Menu);
            w.gameObject.SetActive(isOn);
            EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
        }

        private static void Focus(RectTransform w) {
            Selection.activeGameObject = w.gameObject;
            EditorGUIUtility.PingObject(w.gameObject);
            if (SceneView.lastActiveSceneView != null) {
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }
    }
}
