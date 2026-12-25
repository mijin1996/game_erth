using System.Collections.Generic;
using UnityEngine;

namespace Erth {
    /// <summary>
    /// 일시정지를 건 주인들의 목록 (대화 · 메뉴 · 옷장 …). 하나라도 있으면 게임이 멈춘다.
    /// 풀지 못한 요청이 남아 영원히 멈추는 일을 막으려고, 꺼졌거나 사라진 창이 쥔 요청은 치울 수 있다.
    /// </summary>
    public sealed class PauseRequests {
        /// <summary>정지가 아닌데 시간이 이만큼(실시간 초) 0이면 걸린 것으로 본다. 타격 멈춤(0.2초 안쪽)보다 훨씬 길게.</summary>
        public const float StuckSeconds = 1.5f;

        private readonly List<object> owners = new List<object>();

        public bool Any => owners.Count > 0;

        public void Add(object who) {
            if (!owners.Contains(who)) {
                owners.Add(who);
            }
        }

        public void Remove(object who) {
            owners.Remove(who);
        }

        public void Clear() {
            owners.Clear();
        }

        /// <summary>꺼진 창(GameObject)이나 사라진 오브젝트가 쥔 요청을 치우고, 치운 주인들을 돌려준다.</summary>
        public IReadOnlyList<object> PruneStale() {
            var removed = owners.FindAll(IsStale);
            owners.RemoveAll(IsStale);
            return removed;
        }

        private static bool IsStale(object who) {
            if (who is GameObject window) {
                return window == null || !window.activeInHierarchy;
            }
            return who is Object unity && unity == null;
        }

        /// <summary>멈춤 요청이 없는데 시간이 0인 채 오래 갔나 (타격 멈춤이 끝나지 못하고 끊긴 경우 따위).</summary>
        public static bool IsTimeStuck(bool paused, float timeScale, float zeroSeconds) {
            return !paused && timeScale <= 0f && zeroSeconds >= StuckSeconds;
        }
    }
}
