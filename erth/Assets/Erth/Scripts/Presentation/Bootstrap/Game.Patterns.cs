using Erth.UI;
using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 축제 주민 말 걸기 · 무늬(콘) (명세 add-volume-4-festival-story).</summary>
    public sealed partial class Game {
        private const string PipiId = "pipi";
        private const string ConId = "con";
        private const float BadgeHeight = 0.55f;
        private const int BadgeOrder = 5;

        private PatternState pattern = PatternState.None;
        private SpriteRenderer badge;
        private readonly Dictionary<int, Sprite> badgeSprites = new Dictionary<int, Sprite>();

        public PatternState Pattern => pattern;

        private void RestorePattern(PatternState state) {
            pattern = state ?? PatternState.None;
        }

        /// <summary>축제 주민이면 말을 받아 true. 콘은 무늬를 바꾼다.</summary>
        private bool TalkFestivalNpc(string id) {
            switch (id) {
                case ConId:
                    CyclePattern();
                    return true;
                case PipiId:
                    Hud.Toast("삐삐: 축제 신호는 내가 불어요!");
                    return true;
                case "dudu":
                    Hud.Toast("두두: 서리무는 눈 속에서 더 달아요");
                    return true;
                case "byeol":
                    Hud.Toast("별: 등불 하나가 별 하나만큼 소중해요");
                    return true;
                default:
                    return false;
            }
        }

        // 말을 걸 때마다 다음 무늬(없음 포함). 안 산 무늬는 값을 낸다
        private void CyclePattern() {
            if (!PatternService.IsOpen(regions)) {
                Hud.Toast(PatternService.Notice(PatternError.Locked), ToastKind.Warn);
                return;
            }
            int next = PatternService.NextIndex(pattern, Data.Patterns.Count);
            var result = PatternService.Wear(Data.Patterns, pattern, next, Wallet.Get("gold"), regions);
            if (result is Result<PatternWear, PatternError>.Failure fail) {
                Hud.Toast(PatternService.Notice(fail.Error), ToastKind.Warn);
                return;
            }
            var wear = ((Result<PatternWear, PatternError>.Success)result).Data;
            if (wear.Paid > 0) {
                Wallet.Spend(new[] { new Cost("gold", wear.Paid) });
                Sfx.Play("coin");
            }
            pattern = wear.State;
            Hud.Toast(next == PatternState.NoneWorn ? "콘: 무늬를 지웠어요" : $"콘: {Data.Patterns[next].Name} 무늬예요!" + (wear.Paid > 0 ? $" (-{wear.Paid}골드)" : ""));
            Save();
        }

        /// <summary>입은 무늬를 주인공 가슴에 작은 표식으로 보인다.</summary>
        private void UpdatePatternBadge() {
            var p = Players[0];
            if (p == null) {
                return;
            }
            if (badge == null) {
                var go = new GameObject("PatternBadge");
                go.transform.SetParent(p.transform, false);
                go.transform.localPosition = new Vector3(0f, BadgeHeight, 0f);
                badge = go.AddComponent<SpriteRenderer>();
                badge.sortingOrder = BadgeOrder;
            }
            bool isWorn = pattern.Worn >= 0 && !p.Hidden;
            badge.enabled = isWorn;
            if (isWorn) {
                badge.sprite = BadgeSprite(pattern.Worn);
            }
        }

        private Sprite BadgeSprite(int index) {
            if (!badgeSprites.TryGetValue(index, out var sprite) || sprite == null) {
                badgeSprites[index] = sprite = DrawBadge(index);
            }
            return sprite;
        }

        // 줄무늬 · 물방울 · 별 · 체크 순 (데이터 순서). 네 개를 넘으면 처음부터 되풀이
        private static Sprite DrawBadge(int index) {
            var c = new PixelCanvas(8, 6);
            var ink = new Color32(255, 255, 255, 230);
            switch (index % 4) {
                case 0:
                    for (int y = 0; y < 6; y += 2) {
                        c.Rect(0, y, 8, 1, ink);
                    }
                    break;
                case 1:
                    foreach (var (x, y) in new[] { (1, 1), (5, 1), (3, 3), (1, 5), (5, 5) }) {
                        c.Rect(x, y, 2, 1, ink);
                    }
                    break;
                case 2:
                    c.Rect(3, 0, 2, 6, ink);
                    c.Rect(1, 2, 6, 2, ink);
                    break;
                default:
                    for (int y = 0; y < 6; y++) {
                        for (int x = 0; x < 8; x++) {
                            if ((x / 2 + y / 2) % 2 == 0) {
                                c.Rect(x, y, 1, 1, ink);
                            }
                        }
                    }
                    break;
            }
            return c.ToSprite(new Vector2(0.5f, 0.5f));
        }
    }
}
