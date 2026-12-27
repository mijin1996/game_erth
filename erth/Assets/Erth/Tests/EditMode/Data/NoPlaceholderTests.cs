using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    /// <summary>화면에 보이는 글자에는 물음표만으로 된 자리표시(?, ??, ???)가 없다 (문장 끝의 물음표는 괜찮다).</summary>
    public class NoPlaceholderTests {
        private static readonly Regex Placeholder = new Regex(@"^[\s?？]*[?？][\s?？]*$");

        // JSON 글자 값 자리(키 뒤, 배열 안)에 물음표만 든 글자
        private static readonly Regex JsonValue = new Regex("(?<=[:\\[,]\\s*)\"[\\s?？]*[?？][\\s?？]*\"(?=\\s*[,}\\]])");

        [Test]
        public void 값_정규식은_JSON_글자_값_자리의_물음표만_잡는다() {
            Assert.IsTrue(JsonValue.IsMatch("\"speaker\": \"???\","));
            Assert.IsTrue(JsonValue.IsMatch("[\"?\", \"a\"]"));
            Assert.IsFalse(JsonValue.IsMatch("\"text\": \"잠잘까요?\","));
        }

        [Test]
        public void 정규식은_물음표만_있는_글자만_잡는다() {
            Assert.IsTrue(Placeholder.IsMatch("???"));
            Assert.IsTrue(Placeholder.IsMatch("?"));
            Assert.IsTrue(Placeholder.IsMatch(" ?? "));
            Assert.IsFalse(Placeholder.IsMatch("잠잘까요?"));
            Assert.IsFalse(Placeholder.IsMatch("…괴물이 아니네. 사람이야?"));
            Assert.IsFalse(Placeholder.IsMatch(""));
        }

        [Test]
        public void 게임_데이터의_모든_글자에_물음표_자리표시가_없다() {
            var json = File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json");
            var found = new List<string>();
            foreach (Match m in JsonValue.Matches(json)) {
                found.Add(json.Substring(Mathf.Max(0, m.Index - 60), Mathf.Min(120, json.Length - Mathf.Max(0, m.Index - 60))).Replace("\n", " "));
            }

            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void 웹_미리보기_DEFAULT_DATA_에도_자리표시가_없다() {
            var path = Application.dataPath + "/../../erth 웹 플레이 — 1권 숲의 이야기.html";
            if (!File.Exists(path)) {
                Assert.Ignore("웹 미리보기 파일이 없는 환경");
            }
            var html = File.ReadAllText(path);
            var matches = JsonValue.Matches(html);
            Assert.AreEqual(0, matches.Count, matches.Count > 0 ? matches[0].Value : "");
            StringAssert.DoesNotContain("???", html, "웹 화면 글자에도 ??? 가 없다");
        }

        [Test]
        public void 코드의_글자_상수에도_물음표만_든_자리표시가_없다() {
            var literal = new Regex("(?<![\\w\"])\"[\\s?？]*[?？][\\s?？]*\"");
            var found = new List<string>();
            foreach (var file in Directory.GetFiles(Application.dataPath + "/Erth/Scripts", "*.cs", SearchOption.AllDirectories)) {
                foreach (var line in File.ReadAllLines(file)) {
                    var code = line.Split(new[] { "//" }, System.StringSplitOptions.None)[0];
                    if (literal.IsMatch(code)) {
                        found.Add(Path.GetFileName(file) + ": " + line.Trim());
                    }
                }
            }

            Assert.IsEmpty(found, string.Join("\n", found));
        }
    }
}
