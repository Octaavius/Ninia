using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>What a projectile does to the enemy it hits, on top of its damage.</summary>
    public enum ShotEffect { None, Sleep }

    /// <summary>
    /// A weapon. Melee (projectileSpeed 0): the area it hits (a wedge of arcDegrees around the strike direction, out to range) and its "magazine".
    /// Each swing uses one hit; when none are left the weapon reloads for reloadTime and can't strike meanwhile.
    /// Weapons not held reload in the background.
    /// Ranged (projectileSpeed above 0): each shot fires a projectile toward the strike direction that flies at
    /// its own speed, so moving targets need leading. It hits up to maxTargets enemies (0 = all in its path)
    /// within range. Ranged weapons have no heavy strike and no range ring.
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

        [Header("Ranged")]
        [Tooltip("0 = melee. Otherwise the projectile's speed, in units per second.")]
        [Min(0f)] public float projectileSpeed;
        [Min(0.05f)] public float projectileRadius = 0.2f;
        [Tooltip("Projectile hits break shields.")]
        public bool breaksShield;
        public ShotEffect effect;
        [Tooltip("Seconds the effect lasts (sleep: until this runs out or the enemy takes damage).")]
        public float effectDuration = 4f;

        public bool IsRanged => projectileSpeed > 0f;

        // Trade-offs: Spear has few hits but reloads fast; Sweep has many hits but reloads slowly.
        // Staff: 3 slow sleep bolts. Sniper: one fast, huge shot, then a long reload (switch weapons meanwhile).
        public static StrikeShape[] Defaults() => new[]
        {
            new StrikeShape { name = "Sword",     arcDegrees = 60f,  range = 2.6f, maxTargets = 2, damage = 10f, maxHits = 14, reloadTime = 1.5f, color = new Color(1f, 1f, 1f) },
            new StrikeShape { name = "Sweep",     arcDegrees = 160f, range = 2.0f, maxTargets = 0, damage = 7f,  maxHits = 16, reloadTime = 2.2f, color = new Color(0.6f, 0.9f, 1f) },
            new StrikeShape { name = "Spear",     arcDegrees = 16f,  range = 4.5f, maxTargets = 0, damage = 12f, maxHits = 8,  reloadTime = 1.0f, color = new Color(0.8f, 1f, 0.6f) },
            new StrikeShape { name = "Whirlwind", arcDegrees = 360f, range = 1.8f, maxTargets = 0, damage = 6f,  maxHits = 8,  reloadTime = 2.0f, color = new Color(1f, 0.7f, 1f) },
            new StrikeShape { name = "Staff",     arcDegrees = 10f,  range = 9f,   maxTargets = 1, damage = 0f,  maxHits = 3,  reloadTime = 6f,   color = new Color(0.7f, 0.6f, 1f),
                projectileSpeed = 5f, projectileRadius = 0.25f, effect = ShotEffect.Sleep, effectDuration = 4f },
            new StrikeShape { name = "Sniper",    arcDegrees = 4f,   range = 16f,  maxTargets = 1, damage = 150f, maxHits = 1, reloadTime = 30f,  color = new Color(1f, 0.4f, 0.3f),
                projectileSpeed = 28f, projectileRadius = 0.12f, breaksShield = true },
        };
    }
}
