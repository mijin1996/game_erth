using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Erth.Data.Dto;
using Erth.Domain.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// erth-data.json 을 탭으로 나눠 고치는 화면 조각. 데이터 편집기 창과 GameBootstrap 인스펙터가 같이 쓴다.
    /// 파일이 원본이며, 다른 곳(맵 표식 저장 등)에서 파일이 바뀌면 고친 것이 없을 때 자동으로 다시 읽는다.
    /// </summary>
    public sealed class GameDataPanel {
        private const int TabsPerRow = 6;

        // JSON 항목 이름 → 탭 이름 (목록에 없는 새 항목은 원래 이름으로 보임 — 데이터가 늘어도 코드 수정 없이)
        private static readonly Dictionary<string, string> TabLabels = new Dictionary<string, string> {
            { "version", "버전" }, { "world", "맵" }, { "player", "주인공" }, { "rules", "규칙" },
            { "weapons", "무기" }, { "enemies", "괴물" }, { "buildings", "건물" }, { "story", "이야기" },
            { "look", "외형" }, { "daynight", "낮밤" }, { "magic", "마법" },
        };

        // 저장 후 다시 플레이: Play 를 끈 뒤 편집 모드로 돌아오면 다시 켬 (도메인 리로드를 지나도 남게 SessionState)
        private const string ReplayKey = "Erth.DataEditor.Replay";

        private readonly Action repaint;
        private readonly bool useScroll;
        private GameDataHolder holder;
        private SerializedObject serialized;
        private readonly List<string> sections = new List<string>();
        private int selected;
        private Vector2 scroll;
        private string message = "";
        private MessageType messageType = MessageType.None;
        private bool hasChanges;
        private DateTime loadedWriteTime;

        public GameDataPanel(Action repaint, bool useScroll) {
            this.repaint = repaint;
            this.useScroll = useScroll;
        }

        [InitializeOnLoadMethod]
        private static void ListenPlayMode() {
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ReplayKey, false)) {
                    SessionState.SetBool(ReplayKey, false);
                    EditorApplication.isPlaying = true;
                }
            };
        }

        public void Dispose() {
            if (holder != null) {
                UnityEngine.Object.DestroyImmediate(holder);
            }
            holder = null;
            serialized = null;
        }

        public void Reload() {
            Dispose();
            hasChanges = false;
            if (!File.Exists(GameDataDocument.DataPath)) {
                Show("데이터 파일이 없어요: " + GameDataDocument.DataPath, MessageType.Error);
                return;
            }
            loadedWriteTime = File.GetLastWriteTimeUtc(GameDataDocument.DataPath);
            var parsed = GameDataDocument.Parse(File.ReadAllText(GameDataDocument.DataPath));
            if (parsed is Result<GameDataDto, string>.Failure failure) {
                Show(failure.Error, MessageType.Error);
                return;
            }
            holder = ScriptableObject.CreateInstance<GameDataHolder>();
            holder.hideFlags = HideFlags.DontSave;
            holder.data = ((Result<GameDataDto, string>.Success)parsed).Data;
            serialized = new SerializedObject(holder);
            CollectSections();
            Show("", MessageType.None);
        }

        // DTO 의 최상위 칸을 탭으로 (순서는 JSON 모양 그대로)
        private void CollectSections() {
            sections.Clear();
            var it = serialized.FindProperty("data").Copy();
            var end = it.GetEndProperty();
            if (!it.NextVisible(true)) {
                return;
            }
            do {
                if (SerializedProperty.EqualContents(it, end)) {
                    break;
                }
                sections.Add(it.name);
            } while (it.NextVisible(false));
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, sections.Count - 1));
        }

        public void Draw() {
            WatchFile();
            DrawButtons();
            if (!string.IsNullOrEmpty(message)) {
                EditorGUILayout.HelpBox(message, messageType);
            }
            if (serialized == null || sections.Count == 0) {
                return;
            }
            if (EditorApplication.isPlaying) {
                EditorGUILayout.HelpBox("플레이 중에 고친 값은 [저장하고 ▶ 다시 플레이]로 반영돼요.", MessageType.Info);
            }
            var labels = sections.ConvertAll(LabelOf).ToArray();
            selected = GUILayout.SelectionGrid(selected, labels, TabsPerRow);
            EditorGUILayout.Space();

            serialized.Update();
            if (useScroll) {
                scroll = EditorGUILayout.BeginScrollView(scroll);
            }
            var prop = serialized.FindProperty("data." + sections[selected]);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(prop, new GUIContent(LabelOf(sections[selected])), true);
            if (EditorGUI.EndChangeCheck()) {
                serialized.ApplyModifiedProperties();
                hasChanges = true;
            }
            if (useScroll) {
                EditorGUILayout.EndScrollView();
            }
        }

        // 맵 표식 저장 · 다른 창 저장으로 파일이 바뀌면 따라간다 (고친 것이 있으면 덮어쓰지 않고 알림)
        private void WatchFile() {
            if (!File.Exists(GameDataDocument.DataPath) || File.GetLastWriteTimeUtc(GameDataDocument.DataPath) == loadedWriteTime) {
                return;
            }
            if (!hasChanges) {
                Reload();
                return;
            }
            Show("데이터 파일이 다른 곳에서 바뀌었어요. [고친 것 버리기]로 새로 읽거나, 저장하면 지금 화면 값으로 덮어써요.", MessageType.Warning);
        }

        private void DrawButtons() {
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(serialized == null || !hasChanges)) {
                if (GUILayout.Button("저장")) {
                    Save();
                }
            }
            using (new EditorGUI.DisabledScope(serialized == null)) {
                if (GUILayout.Button(EditorApplication.isPlaying ? "저장하고 ▶ 다시 플레이" : "저장하고 ▶ 플레이")) {
                    if (Save()) {
                        Play();
                    }
                }
            }
            if (GUILayout.Button(hasChanges ? "고친 것 버리기" : "다시 읽기")) {
                Reload();
            }
            if (GUILayout.Button("파일 위치")) {
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(GameDataDocument.DataPath));
            }
            EditorGUILayout.EndHorizontal();
            if (hasChanges) {
                EditorGUILayout.LabelField("● 저장하지 않은 변경이 있어요", EditorStyles.miniBoldLabel);
            }
        }

        // 게임이 읽을 수 있는 데이터일 때만 파일에 씀 (틀린 값으로 게임이 멈추지 않게)
        private bool Save() {
            string json = GameDataDocument.ToJson(holder.data);
            if (GameDataDocument.Parse(json) is Result<GameDataDto, string>.Failure failure) {
                Show("저장하지 않았어요 — " + failure.Error, MessageType.Error);
                return false;
            }
            File.WriteAllText(GameDataDocument.DataPath, json + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(GameDataDocument.DataPath);
            loadedWriteTime = File.GetLastWriteTimeUtc(GameDataDocument.DataPath);
            hasChanges = false;
            Show("저장했어요. ▶ 를 누르면 바로 반영돼요.", MessageType.Info);
            return true;
        }

        private static void Play() {
            if (EditorApplication.isPlaying) {
                // 설정은 게임 시작 때 한 번 읽으므로, 끄고 다시 켜야 반영됨
                SessionState.SetBool(ReplayKey, true);
                EditorApplication.isPlaying = false;
                return;
            }
            // 시작 씬은 ProjectSetup.UseStartSceneForPlay 가 정한다 (기본: 타이틀부터)
            EditorApplication.isPlaying = true;
        }

        private void Show(string text, MessageType type) {
            message = text;
            messageType = type;
            repaint?.Invoke();
        }

        private static string LabelOf(string section) {
            return TabLabels.TryGetValue(section, out var label) ? label + " (" + section + ")" : section;
        }
    }
}
