using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>상호작용 대상(모닥불 · 밭 · 상점 같은 곳) 표시는 칠한 노란 사각이 아니라 얇고 연한 테두리.</summary>
    public class LifePromptTests {
        [Test]
        public void 상호작용_대상에는_노란_틀을_그리지_않는다() {
            var go = new GameObject("life");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var life = go.AddComponent<LifeScreen>();

                life.CreatePrompt(canvas.transform);

                Assert.IsNull(canvas.transform.Find("Prompt Frame"), "틀 없이 키 안내 말풍선만 남긴다");
                Assert.IsNotNull(canvas.transform.Find("Prompt Bubble"));
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 예전_씬에_남은_틀은_치운다() {
            var go = new GameObject("life");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var life = go.AddComponent<LifeScreen>();
                new GameObject("Prompt Frame", typeof(RectTransform)).transform.SetParent(canvas.transform, false);

                life.CreatePrompt(canvas.transform);

                Assert.IsNull(canvas.transform.Find("Prompt Frame"));
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
