using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// 메뉴 erth → 문서 (OpenSpec): Assets 밖에 있어 Project 창에 안 보이는 README · docs · openspec 문서를
    /// Unity 안에서 고르고 읽는다. 원본은 그 파일 하나 (복사하지 않음) — 고칠 때는 [파일 열기].
    /// </summary>
    public sealed class DocsWindow : EditorWindow {
        private const float ListWidth = 250f;

        private readonly List<(string group, string label, string path)> docs = new List<(string, string, string)>();
        private readonly List<(string text, GUIStyle style)> lines = new List<(string, GUIStyle)>();
        private string selected;
        private Vector2 listScroll;
        private Vector2 textScroll;
        private GUIStyle h1, h2, h3, body, code;

        [MenuItem("erth/문서 (OpenSpec)", false, 2)]
        public static void Open() {
            GetWindow<DocsWindow>("erth 문서");
        }

        private static string Root => Directory.GetParent(Application.dataPath).FullName;

        private void OnEnable() {
            Collect();
        }

        // 읽는 순서대로: 시작 문서 → 인수인계 · 규칙 → 기능 명세 → 진행 중 변경 → 지난 변경
        private void Collect() {
            docs.Clear();
            Add("시작", "README", Path.Combine(Root, "README.md"));
            AddFolder("docs (사업 · 제품 · 규칙)", Path.Combine(Root, "docs"), "*.md", false);
            Add("OpenSpec", "config (프로젝트 규칙)", Path.Combine(Root, "openspec", "config.yaml"));
            var specs = Path.Combine(Root, "openspec", "specs");
            if (Directory.Exists(specs)) {
                foreach (var dir in Sorted(Directory.GetDirectories(specs))) {
                    Add("기능 명세 (specs) — 지금 동작", Path.GetFileName(dir), Path.Combine(dir, "spec.md"));
                }
            }
            var changes = Path.Combine(Root, "openspec", "changes");
            if (Directory.Exists(changes)) {
                foreach (var dir in Sorted(Directory.GetDirectories(changes))) {
                    string name = Path.GetFileName(dir);
                    if (name == "archive") {
                        foreach (var old in Sorted(Directory.GetDirectories(dir))) {
                            Add("지난 변경 (archive)", Path.GetFileName(old) + " · proposal", Path.Combine(old, "proposal.md"));
                        }
                        continue;
                    }
                    string group = "진행 중 변경 — " + name;
                    Add(group, "proposal (왜 · 무엇)", Path.Combine(dir, "proposal.md"));
                    Add(group, "design (어떻게)", Path.Combine(dir, "design.md"));
                    Add(group, "tasks (할 일)", Path.Combine(dir, "tasks.md"));
                    var deltas = Path.Combine(dir, "specs");
                    if (Directory.Exists(deltas)) {
                        foreach (var d in Sorted(Directory.GetDirectories(deltas))) {
                            Add(group, "명세 변경 · " + Path.GetFileName(d), Path.Combine(d, "spec.md"));
                        }
                    }
                }
            }
            if (selected == null && docs.Count > 0) {
                Select(docs[0].path);
            }
        }

        private void AddFolder(string group, string folder, string pattern, bool recursive) {
            if (!Directory.Exists(folder)) {
                return;
            }
            foreach (var f in Sorted(Directory.GetFiles(folder, pattern, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))) {
                Add(group, Path.GetFileNameWithoutExtension(f), f);
            }
        }

        private void Add(string group, string label, string path) {
            if (File.Exists(path)) {
                docs.Add((group, label, path));
            }
        }

        private static string[] Sorted(string[] items) {
            System.Array.Sort(items, string.CompareOrdinal);
            return items;
        }

        private void Select(string path) {
            selected = path;
            textScroll = Vector2.zero;
            lines.Clear();
        }

        private void OnGUI() {
            MakeStyles();
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("다시 읽기", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                Collect();
                lines.Clear();
            }
            using (new EditorGUI.DisabledScope(selected == null)) {
                if (GUILayout.Button("파일 열기", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                    EditorUtility.OpenWithDefaultApp(selected);
                }
                if (GUILayout.Button("폴더 보기", EditorStyles.toolbarButton, GUILayout.Width(70f))) {
                    EditorUtility.RevealInFinder(selected);
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("검사: 터미널에서 npx @fission-ai/openspec validate --all --strict", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawText();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawList() {
            listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.Width(ListWidth));
            string group = null;
            foreach (var d in docs) {
                if (d.group != group) {
                    group = d.group;
                    EditorGUILayout.Space(4f);
                    GUILayout.Label(group, EditorStyles.boldLabel);
                }
                bool on = d.path == selected;
                if (GUILayout.Toggle(on, "  " + d.label, EditorStyles.toolbarButton) && !on) {
                    Select(d.path);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawText() {
            if (selected == null) {
                return;
            }
            if (lines.Count == 0) {
                Parse(File.ReadAllText(selected));
            }
            textScroll = EditorGUILayout.BeginScrollView(textScroll);
            GUILayout.Label(Path.GetRelativePath(Root, selected), EditorStyles.miniLabel);
            foreach (var (text, style) in lines) {
                GUILayout.Label(text, style);
            }
            EditorGUILayout.EndScrollView();
        }

        // 마크다운을 읽기 좋게: 제목은 크게, **굵게** · `코드` 는 리치 텍스트, 코드 블록은 고정폭
        private void Parse(string md) {
            bool inCode = false;
            foreach (var raw in md.Replace("\r", "").Split('\n')) {
                if (raw.StartsWith("```")) {
                    inCode = !inCode;
                    continue;
                }
                if (inCode) {
                    lines.Add((raw, code));
                } else if (raw.StartsWith("### ") || raw.StartsWith("#### ")) {
                    lines.Add((Inline(raw.TrimStart('#', ' ')), h3));
                } else if (raw.StartsWith("## ")) {
                    lines.Add((Inline(raw.Substring(3)), h2));
                } else if (raw.StartsWith("# ")) {
                    lines.Add((Inline(raw.Substring(2)), h1));
                } else if (raw.Trim().Length > 0) {
                    lines.Add((Inline(raw), body));
                }
            }
        }

        private static string Inline(string s) {
            s = s.Replace("<", "‹").Replace(">", "›");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"`([^`]+)`", "<color=#e6c07b>$1</color>");
            return s;
        }

        private void MakeStyles() {
            if (body != null) {
                return;
            }
            body = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = true, fontSize = 12 };
            h1 = new GUIStyle(body) { fontSize = 18, fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 10, 4) };
            h2 = new GUIStyle(body) { fontSize = 15, fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 8, 2) };
            h3 = new GUIStyle(body) { fontSize = 13, fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 6, 2) };
            code = new GUIStyle(EditorStyles.label) { wordWrap = false, richText = false, font = EditorStyles.miniFont };
        }
    }
}
