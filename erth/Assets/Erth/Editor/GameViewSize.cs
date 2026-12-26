using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>Game 창 크기를 정한다 (편집기 내부 API). 안 되면 아무것도 하지 않고 false — 호출한 쪽이 캔버스 크기로 다시 확인한다.</summary>
    public static class GameViewSize {
        public static bool Set(int width, int height) {
            try {
                var editor = typeof(EditorWindow).Assembly;
                var sizesType = editor.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = singleton.GetProperty("instance").GetValue(null);
                var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });   // 0 = 독립 실행형
                var sizeType = editor.GetType("UnityEditor.GameViewSize");
                var kindType = editor.GetType("UnityEditor.GameViewSizeType");
                var size = Activator.CreateInstance(sizeType, Enum.ToObject(kindType, 1), width, height, "erth 16:9");   // 1 = 고정 해상도
                var groupType = group.GetType();
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                int index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                var view = EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"), false, null, true);
                view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, index);
                view.Repaint();
                return true;
            } catch (Exception e) {
                Debug.LogWarning("[erth] Game 창 크기를 바꾸지 못했습니다: " + e.Message);
                return false;
            }
        }
    }
}
