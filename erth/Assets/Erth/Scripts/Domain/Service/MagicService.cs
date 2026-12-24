using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>마나 통. 현재 값은 0 이상 최대 이하로만 움직인다.</summary>
    public sealed class ManaPool {
        public float Current { get; private set; }
        public int Max { get; private set; }

        public void SetMax(int max, bool refill) {
            Max = Math.Max(0, max);
            Current = refill ? Max : Math.Min(Current, Max);
        }

        public void Regen(float dt, float perSecond) {
            Current = Math.Min(Max, Current + perSecond * dt);
        }

        public bool TrySpend(int amount) {
            if (Current < amount) {
                return false;
            }
            Current -= amount;
            return true;
        }

        /// <summary>조금씩 채운다 (지팡이로 맞힐 때). 음수는 무시.</summary>
        public void Gain(float amount) {
            if (amount > 0f) {
                Current = Math.Min(Max, Current + amount);
            }
        }

        public void Restore(float value) {
            Current = Math.Max(0f, Math.Min(Max, value));
        }
    }

    /// <summary>한 플레이어의 마법 상태 (엔티티): 마나, 고른 속성, 재시전 대기.</summary>
    public sealed class Caster {
        public ManaPool Mana { get; } = new ManaPool();
        public string Element { get; private set; } = "";
        public float Cooldown { get; private set; }

        public void Tick(float dt, float regenPerSecond) {
            Cooldown = Math.Max(0f, Cooldown - dt);
            Mana.Regen(dt, regenPerSecond);
        }

        /// <summary>고른 속성이 배운 목록에 없으면 첫 번째로 맞춘다.</summary>
        public void EnsureElement(IReadOnlyList<ElementSpec> learned) {
            if (learned.Count == 0) {
                Element = "";
                return;
            }
            foreach (var e in learned) {
                if (e.Id == Element) {
                    return;
                }
            }
            Element = learned[0].Id;
        }

        public void Select(string elementId) {
            Element = elementId ?? "";
        }

        public void SelectNext(IReadOnlyList<ElementSpec> learned) {
            if (learned.Count == 0) {
                return;
            }
            int i = 0;
            for (; i < learned.Count; i++) {
                if (learned[i].Id == Element) {
                    break;
                }
            }
            Element = learned[(i + 1) % learned.Count].Id;
        }

        internal void StartCooldown(float seconds) {
            Cooldown = seconds;
        }
    }

    /// <summary>괴물 위에 남는 속성 표식. 유지 시간이 지나면 사라진다.</summary>
    public sealed class ElementMark {
        public string Element { get; private set; } = "";
        public float ExpiresAt { get; private set; }

        public bool IsActive(float now) {
            return Element.Length > 0 && now < ExpiresAt;
        }

        internal void Set(string element, float expiresAt) {
            Element = element;
            ExpiresAt = expiresAt;
        }

        internal void Clear() {
            Element = "";
            ExpiresAt = 0f;
        }
    }

    /// <summary>마법 규칙: 이야기 진행으로 배우기, 마나, 시전 판정, 속성 조합 (도메인 Service).</summary>
    public sealed class MagicService {
        private readonly GameConfig config;

        public MagicService(GameConfig config) {
            this.config = config;
        }

        public MagicSpec Spec => config.Magic;

        public IReadOnlyList<ElementSpec> Learned(StoryService story) {
            var list = new List<ElementSpec>();
            foreach (var e in config.Magic.Elements) {
                bool ok = e.UnlockType == UnlockType.Page ? story.IsPageDone(e.UnlockValue) : (int)story.Stage >= e.UnlockValue;
                if (ok) {
                    list.Add(e);
                }
            }
            return list;
        }

        public int MaxMana(int learnedCount, int libraryLevel) {
            if (learnedCount <= 0) {
                return 0;
            }
            return config.Magic.ManaBase + config.Magic.ManaPerElement * learnedCount + libraryLevel * 2;
        }

        /// <summary>마법 서재 레벨만큼 더해지는 피해.</summary>
        public int DamageBonus(int libraryLevel) {
            foreach (var b in config.Buildings) {
                if (b.Effect == BuildingEffect.Magic) {
                    return libraryLevel * (int)Math.Round(b.Value);
                }
            }
            return 0;
        }

        /// <summary>시전 판정: 성공하면 마나를 쓰고 대기 시간을 건다.</summary>
        public Result<ElementSpec, MagicError> Cast(Caster caster, IReadOnlyList<ElementSpec> learned) {
            if (learned.Count == 0) {
                return Result<ElementSpec, MagicError>.Fail(MagicError.NotLearned);
            }
            if (caster.Cooldown > 0f) {
                return Result<ElementSpec, MagicError>.Fail(MagicError.Cooldown);
            }
            caster.EnsureElement(learned);
            var e = config.Magic.FindElement(caster.Element);
            if (!caster.Mana.TrySpend(e.ManaCost)) {
                return Result<ElementSpec, MagicError>.Fail(MagicError.NotEnoughMana);
            }
            caster.StartCooldown(config.Magic.CastCooldown);
            return Result<ElementSpec, MagicError>.Ok(e);
        }

        /// <summary>
        /// 속성이 괴물에 닿았다. 다른 속성 표식이 살아 있으면 조합을 돌려주고 표식을 지운다.
        /// 아니면 이 속성으로 표식을 새로 남기고 null.
        /// </summary>
        public ComboSpec Strike(ElementMark mark, string elementId, float now) {
            var combo = mark.IsActive(now) ? config.Magic.FindCombo(mark.Element, elementId) : null;
            if (combo != null) {
                mark.Clear();
                return combo;
            }
            mark.Set(elementId, now + config.Magic.MarkSeconds);
            return null;
        }
    }
}
