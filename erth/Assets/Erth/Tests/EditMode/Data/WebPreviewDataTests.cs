using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    /// <summary>웹 미리보기의 DEFAULT_DATA 는 erth-data.json 과 같은 모양이어야 한다 (규칙 8장). 값은 비교하지 않는다.</summary>
    public class WebPreviewDataTests {
        private const string WEB_FILE = "/../../erth 웹 플레이 — 1권 숲의 이야기.html";
        private const string MARKER = "const DEFAULT_DATA = ";

        private static string Web() {
            var html = File.ReadAllText(Application.dataPath + WEB_FILE);
            int start = html.IndexOf(MARKER, StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "DEFAULT_DATA 를 찾지 못함");
            return html.Substring(start + MARKER.Length);
        }

        private static HashSet<string> GameKeys() {
            return new JsonKeys(File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json")).Read();
        }

        [Test]
        public void DEFAULT_DATA_는_JSON_으로_읽힌다() {
            Assert.DoesNotThrow(() => new JsonKeys(Web()).Read());
        }

        [Test]
        public void DEFAULT_DATA_의_키_구조는_게임_데이터와_같다() {
            var game = GameKeys();
            var web = new JsonKeys(Web()).Read();
            var missing = new List<string>(game);
            missing.RemoveAll(web.Contains);
            var extra = new List<string>(web);
            extra.RemoveAll(game.Contains);
            Assert.IsEmpty(missing, "웹에 없음: " + string.Join(", ", missing));
            Assert.IsEmpty(extra, "웹에만 있음: " + string.Join(", ", extra));
        }

        /// <summary>JSON 첫 값을 끝까지 읽으며 키 경로(배열은 [])를 모은다. 문법이 틀리면 예외.</summary>
        private sealed class JsonKeys {
            private readonly string text;
            private readonly HashSet<string> keys = new HashSet<string>();
            private int at;

            public JsonKeys(string text) {
                this.text = text;
            }

            public HashSet<string> Read() {
                Value("$");
                return keys;
            }

            private void Value(string path) {
                char c = Peek();
                if (c == '{') {
                    List('}', () => {
                        Expect('"');
                        var child = path + "." + Text();
                        keys.Add(child);
                        Expect(':');
                        Value(child);
                    });
                } else if (c == '[') {
                    List(']', () => Value(path + "[]"));
                } else if (c == '"') {
                    at++;
                    Text();
                } else {
                    Literal();
                }
            }

            private void List(char close, Action item) {
                at++;
                if (Peek() == close) {
                    at++;
                    return;
                }
                while (true) {
                    item();
                    if (Peek() != ',') {
                        break;
                    }
                    at++;
                }
                Expect(close);
            }

            // 여는 따옴표 다음부터 닫는 따옴표까지
            private string Text() {
                int start = at;
                while (at < text.Length && text[at] != '"') {
                    at += text[at] == '\\' ? 2 : 1;
                }
                var value = text.Substring(start, at - start);
                Expect('"');
                return value;
            }

            private void Literal() {
                int start = at;
                while (at < text.Length && (char.IsLetterOrDigit(text[at]) || "+-.".IndexOf(text[at]) >= 0)) {
                    at++;
                }
                var word = text.Substring(start, at - start);
                if (word != "true" && word != "false" && word != "null" && !double.TryParse(word,
                    System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) {
                    Fail("값");
                }
            }

            private char Peek() {
                while (at < text.Length && (char.IsWhiteSpace(text[at]) || text[at] == '\uFEFF')) {
                    at++;
                }
                if (at >= text.Length) {
                    Fail("끝");
                }
                return text[at];
            }

            private void Expect(char c) {
                if (Peek() != c) {
                    Fail(c.ToString());
                }
                at++;
            }

            private void Fail(string wanted) {
                int from = Math.Max(0, Math.Min(at, text.Length) - 60);
                throw new FormatException($"JSON 오류 ({wanted}) 위치 {at}: {text.Substring(from, Math.Min(90, text.Length - from))}");
            }
        }
    }
}
