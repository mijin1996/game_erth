using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>상호작용 대상(모닥불 · 밭 · 상점 같은 곳) 표시는 칠한 노란 사각이 아니라 얇고 연한 테두리.</summary>
    public class LifePromptTests {
        [Test]
        public void 상호작용_대상_테두리는_1px_연한_반투명_흰색이고_노랑이_아니다() {
            var go = new GameObject("life");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var life = go.AddComponent<LifeScreen>();

                life.CreatePrompt(canvas.transform);

                var frame = canvas.transform.Find("Prompt Frame");
                var edges = frame.Cast<Transform>().ToList();
                Assert.AreEqual(4, edges.Count);
                foreach (var edge in edges) {
                    var color = edge.GetComponent<Image>().color;
                    var rect = (RectTransform)edge;
                    Assert.AreEqual(1f, Mathf.Max(rect.sizeDelta.x, rect.sizeDelta.y) > 1f ? Mathf.Min(rect.sizeDelta.x, rect.sizeDelta.y) : Mathf.Max(rect.sizeDelta.x, rect.sizeDelta.y), 0.001f, "테두리 굵기 1px");
                    Assert.Greater(color.b, 0.8f, "노랑(파랑 성분이 낮음)이 아니다");
                    Assert.AreEqual(LifeScreen.PromptEdgeAlpha, color.a, 0.001f);
                    Assert.LessOrEqual(color.a, 0.5f, "반투명");
                }
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 테두리_색은_시간에_따라_깜빡이지_않는다() {
            Assert.AreEqual(LifeScreen.PromptEdgeColor(0f), LifeScreen.PromptEdgeColor(1.234f));
        }
    }
}
