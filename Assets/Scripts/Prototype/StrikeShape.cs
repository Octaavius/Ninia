using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// A weapon: the area it hits (a wedge of arcDegrees around the swipe, out to range) and its "magazine".
    /// Each swing uses one hit; when none are left the weapon reloads for reloadTime and can't strike meanwhile.
    /// Weapons not held reload in the background.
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
        [Tooltip("Swings before the weapon has to reload.")]
        [Min(1)] public int maxHits = 20;
        [Tooltip("Seconds to reload when empty, or to refill in the background while not held.")]
        [Min(0f)] public float reloadTime = 1.2f;
        public Color color = Color.white;

        // Trade-offs: Spear has few hits but reloads fast; Sweep has many hits but reloads slowly.
        public static StrikeShape[] Defaults() => new[]
        {
            new StrikeShape { name = "Sword",     arcDegrees = 60f,  range = 2.6f, maxTargets = 2, damage = 10f, maxHits = 14, reloadTime = 1.5f, color = new Color(1f, 1f, 1f) },
            new StrikeShape { name = "Sweep",     arcDegrees = 160f, range = 2.0f, maxTargets = 0, damage = 7f,  maxHits = 16, reloadTime = 2.2f, color = new Color(0.6f, 0.9f, 1f) },
            new StrikeShape { name = "Spear",     arcDegrees = 16f,  range = 4.5f, maxTargets = 0, damage = 12f, maxHits = 8,  reloadTime = 1.0f, color = new Color(0.8f, 1f, 0.6f) },
            new StrikeShape { name = "Whirlwind", arcDegrees = 360f, range = 1.8f, maxTargets = 0, damage = 6f,  maxHits = 8,  reloadTime = 2.0f, color = new Color(1f, 0.7f, 1f) },
        };
    }
}
