using UnityEngine;
using UnityEngine.InputSystem;

namespace Erth.Input {
    /// <summary>클릭으로 창을 여는 것은 대상을 눌렀을 때만 — 빈 곳 클릭은 공격이다.</summary>
    public static class PointerTarget {
        /// <summary>이번 프레임에 왼쪽 클릭을 했으면 누른 월드 위치, 아니면(키 · 패드 · 터치) null.</summary>
        public static Vector2? Clicked() {
            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse == null || cam == null || !mouse.leftButton.wasPressedThisFrame) {
                return null;
            }
            Vector2 screen = mouse.position.ReadValue();
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
        }

        public static bool Hits(Vector2? click, Vector2 target, float radius) {
            return click == null || Vector2.Distance(click.Value, target) <= radius;
        }
    }
}
