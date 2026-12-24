using System;
using System.Collections.Generic;
using UnityEngine;

namespace Erth.Art {
    /// <summary>
    /// 모든 도트 스프라이트의 단일 창구. 순서: 메모리 캐시 → Resources/Art/{key}.png → 코드로 그리기.
    /// PNG를 고치거나 바꾸면 그 파일이 쓰이고, 파일이 없을 때만 코드가 그린다.
    /// </summary>
    public static class SpriteStore {
        public const string Folder = "Art";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>false면 파일을 무시하고 항상 코드로 그린다 (PNG 굽기용).</summary>
        public static bool PreferFiles { get; set; } = true;

        /// <summary>코드로 새로 그렸을 때 (키, 스프라이트). 굽기 도구가 듣는다.</summary>
        public static event Action<string, Sprite> Generated;

        public static Sprite Get(string key, Func<Sprite> draw) {
            if (Cache.TryGetValue(key, out var cached) && cached != null) {
                return cached;
            }
            var sprite = PreferFiles ? Resources.Load<Sprite>(Folder + "/" + key) : null;
            if (sprite == null) {
                sprite = draw();
                sprite.name = key;
                Generated?.Invoke(key, sprite);
            }
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>파일 그림만 찾는다. 파일이 없거나 파일을 쓰지 않는 상태면 null (그리는 쪽이 없는 그림용).</summary>
        public static Sprite Find(string key) {
            if (!PreferFiles) {
                return null;
            }
            if (Cache.TryGetValue(key, out var cached) && cached != null) {
                return cached;
            }
            var sprite = Resources.Load<Sprite>(Folder + "/" + key);
            if (sprite != null) {
                Cache[key] = sprite;
            }
            return sprite;
        }

        public static void Clear() {
            Cache.Clear();
        }
    }
}
