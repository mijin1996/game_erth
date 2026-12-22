using System.Linq;
using Erth.Input;
using Erth.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;

namespace Erth.Tests.UI {
    public class KeyBindingTests {
        [Test]
        public void 일인_키는_동작마다_하나이고_점프는_스페이스다() {
            var k = KeyScheme.Player1;

            Assert.AreEqual(
                new object[] { Key.W, Key.S, Key.A, Key.D, Key.X, Key.Space, Key.C, Key.Q, Key.Z, Key.V, Key.E },
                new object[] { k.Up, k.Down, k.Left, k.Right, k.Attack, k.Jump, k.Roll, k.Swap, k.Build, k.Cast, k.Element });
        }

        [Test]
        public void 이인_키도_하나씩이고_일인과_겹치지_않는다() {
            var keys = new[] { KeyScheme.Player1, KeyScheme.Player2 }.SelectMany(k =>
                new object[] { k.Up, k.Down, k.Left, k.Right, k.Attack, k.Jump, k.Roll, k.Swap, k.Cast, k.Element }).ToList();

            CollectionAssert.AllItemsAreInstancesOfType(keys, typeof(Key));
            CollectionAssert.AllItemsAreUnique(keys);
        }

        [Test]
        public void 씬의_조작_안내는_키_배치와_같다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var guide = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ControlsGuide>(true)).First();
                foreach (var tiles in new[] { guide.tiles, ControlsGuide.DefaultTiles() }) {
                    CollectionAssert.AreEqual(new[] { "W A S D", "X / 왼클릭", "Space", "C", "V / 오른클릭", "E", "Q", "Z" },
                        tiles.Select(t => t.keys).ToArray());
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
