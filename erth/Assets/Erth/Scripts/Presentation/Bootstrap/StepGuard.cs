using System;
using System.Collections.Generic;
using UnityEngine;

namespace Erth {
    /// <summary>
    /// 매 프레임 도는 갱신 한 줄이 예외를 던져도 나머지 갱신 · 대화 · UI 가 멈추지 않게 한다.
    /// 예외는 삼키지 않고 이름별로 처음 한 번만 로그에 남긴다 (같은 오류가 프레임마다 쏟아지지 않게).
    /// </summary>
    public sealed class StepGuard {
        private readonly HashSet<string> reported = new HashSet<string>();

        /// <summary>step 을 돌린다. 예외가 나면 처음 한 번만 로그를 남기고 false.</summary>
        public bool Run(string name, Action step) {
            try {
                step();
                return true;
            } catch (Exception e) {
                if (reported.Add(name)) {
                    Debug.LogError($"[erth] 갱신 '{name}' 에서 오류가 났어요 (같은 오류는 다시 안 적어요): {e}");
                }
                return false;
            }
        }

        public bool HasFailed(string name) {
            return reported.Contains(name);
        }
    }
}
