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

        /// <summary>그림이 놓인 자리(origin = 그림 기준점의 월드 위치)에서 그린 사각형 전체. 건물 · 주민을 어디를 눌러도 열리게 한다.</summary>
        public static Rect SpriteRect(Vector2 origin, Sprite sprite) {
            var b = sprite.bounds;
            return new Rect(origin + (Vector2)b.min, b.size);
        }

        public static bool HitsRect(Vector2? click, Rect rect) {
            return click == null || rect.Contains(click.Value);
        }

        public static bool Hits(Vector2? click, Vector2 target, float radius) {
            return click == null || Vector2.Distance(click.Value, target) <= radius;
        }
    }
}
