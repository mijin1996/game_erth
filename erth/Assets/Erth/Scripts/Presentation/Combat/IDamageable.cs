using UnityEngine;

namespace Erth.Combat {
    public interface IDamageable {
        Vector2 Position { get; }
        void TakeDamage(int amount, Vector2 from);
    }
}
