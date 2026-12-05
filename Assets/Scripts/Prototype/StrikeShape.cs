using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// A weapon: the area it hits (a wedge of arcDegrees around the swipe, out to range) and how long it lasts.
    /// Each enemy hit uses durability; at 0 the weapon is broken and does much less damage until it repairs
    /// (weapons repair while not held).
    /// </summary>
    [Serializable]
    public class StrikeShape
    {
        public string name = "Sword";
        [Range(5f, 360f)] public float arcDegrees = 60f;
        [Min(0.5f)] public float range = 2.6f;
        [Tooltip("0 = hit everything in the area.")]
        [Min(0)] public int maxTargets = 2;
        public float damage = 10f;
        [Tooltip("Seconds before the next normal strike. 0 = none.")]
        [Min(0f)] public float cooldown;
        [Tooltip("Enemy hits before the weapon breaks.")]
        [Min(1f)] public float maxDurability = 25f;
        public Color color = Color.white;

        public static StrikeShape[] Defaults() => new[]
        {
            new StrikeShape { name = "Sword",     arcDegrees = 60f,  range = 2.6f, maxTargets = 2, damage = 10f, maxDurability = 25f, color = new Color(1f, 1f, 1f) },
            new StrikeShape { name = "Sweep",     arcDegrees = 160f, range = 2.0f, maxTargets = 0, damage = 7f,  maxDurability = 30f, color = new Color(0.6f, 0.9f, 1f) },
            new StrikeShape { name = "Spear",     arcDegrees = 16f,  range = 4.5f, maxTargets = 0, damage = 12f, maxDurability = 20f, color = new Color(0.8f, 1f, 0.6f) },
            new StrikeShape { name = "Whirlwind", arcDegrees = 360f, range = 1.8f, maxTargets = 0, damage = 6f,  maxDurability = 20f, color = new Color(1f, 0.7f, 1f) },
        };
    }
}
