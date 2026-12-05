using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>The area a weapon hits: a wedge of arcDegrees around the swipe, out to range.</summary>
    [Serializable]
    public class StrikeShape
    {
        public string name = "Sword";
        [Range(5f, 360f)] public float arcDegrees = 60f;
        [Min(0.5f)] public float range = 2.6f;
        [Tooltip("0 = hit everything in the area.")]
        [Min(0)] public int maxTargets = 2;
        public float damage = 10f;
        [Tooltip("Seconds before the next normal strike.")]
        public float cooldown = 0.12f;
        public Color color = Color.white;

        public static StrikeShape[] Defaults() => new[]
        {
            new StrikeShape { name = "Sword",      arcDegrees = 60f,  range = 2.6f, maxTargets = 2, damage = 10f, cooldown = 0.12f, color = new Color(1f, 1f, 1f) },
            new StrikeShape { name = "Wide sweep", arcDegrees = 160f, range = 2.0f, maxTargets = 0, damage = 7f,  cooldown = 0.22f, color = new Color(0.6f, 0.9f, 1f) },
            new StrikeShape { name = "Spear",      arcDegrees = 16f,  range = 4.5f, maxTargets = 0, damage = 12f, cooldown = 0.18f, color = new Color(0.8f, 1f, 0.6f) },
            new StrikeShape { name = "Whirlwind",  arcDegrees = 360f, range = 1.8f, maxTargets = 0, damage = 6f,  cooldown = 0.35f, color = new Color(1f, 0.7f, 1f) },
        };
    }
}
