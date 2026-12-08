using System;
using System.Collections.Generic;

namespace NiniaPrototype
{
    /// <summary>
    /// Multipliers and bonuses from the buffs picked during one run. A fresh one on every restart.
    /// Also remembers how much of each buff was taken, so buffs stop at their cap.
    /// </summary>
    public class RunModifiers
    {
        public float damage = 1f;
        public float range = 1f;
        public float arc = 1f;
        public float hits = 1f;
        public float reloadSpeed = 1f;
        public float heavyCooldown = 1f;
        public float heavyChargeSpeed = 1f;
        public float throwCooldown = 1f;
        public float throwDamage = 1f;
        public float knockback = 1f;
        public float bonusHp;
        public float healPerKill;

        readonly Dictionary<ProtoBuff, float> taken = new();

        /// <summary>Total strength of this buff taken this run (a normal pick is 1, a strong one more).</summary>
        public float Taken(ProtoBuff buff) => taken.TryGetValue(buff, out float t) ? t : 0f;

        public void AddTaken(ProtoBuff buff, float strength) => taken[buff] = Taken(buff) + strength;
    }

    /// <summary>
    /// A buff offered between waves. Strength scales its effect: 1 for a normal offer, 2 for a strong one
    /// (rarer), so a strong offer of a less fitting buff can compete with the buff you'd normally want.
    /// Effects add up (two +10% range picks make +20%, not +21%) and every buff has a cap (maxStrength):
    /// once reached, it isn't offered any more, so nothing grows forever.
    /// Prototype only: in the real game these become data assets (see "Target architecture" in CLAUDE.md).
    /// </summary>
    public class ProtoBuff
    {
        public string name;
        /// <summary>Description for a strength.</summary>
        public Func<float, string> describe;
        /// <summary>Applies the buff at a strength.</summary>
        public Action<ProtoNinja, float> apply;
        /// <summary>The most total strength a run can take; 0 = no cap (for one-off heals).</summary>
        public float maxStrength;

        public static readonly ProtoBuff[] All =
        {
            new() { name = "Sharp Edge",   maxStrength = 4, describe = k => $"+{15 * k:0}% damage",
                apply = (n, k) => n.Mods.damage += 0.15f * k },
            new() { name = "Long Reach",   maxStrength = 4, describe = k => $"+{10 * k:0}% strike range",
                apply = (n, k) => n.Mods.range += 0.1f * k },
            new() { name = "Wide Swing",   maxStrength = 4, describe = k => $"+{15 * k:0}% strike width",
                apply = (n, k) => n.Mods.arc += 0.15f * k },
            new() { name = "Deep Pockets", maxStrength = 4, describe = k => $"+{20 * k:0}% hits before reloading",
                apply = (n, k) => n.Mods.hits += 0.2f * k },
            new() { name = "Quick Hands",  maxStrength = 4, describe = k => $"Reload {20 * k:0}% faster",
                apply = (n, k) => n.Mods.reloadSpeed += 0.2f * k },
            new() { name = "Heavy Hitter", maxStrength = 3, describe = k => $"Heavy strike cooldown -{15 * k:0}%",
                apply = (n, k) => n.Mods.heavyCooldown -= 0.15f * k },
            new() { name = "Quick Charge", maxStrength = 4, describe = k => $"Heavy strike charges {25 * k:0}% faster",
                apply = (n, k) => n.Mods.heavyChargeSpeed += 0.25f * k },
            new() { name = "Juggler",      maxStrength = 2, describe = k => $"Throw cooldown -{25 * k:0}%, throw damage +{30 * k:0}%",
                apply = (n, k) => { n.Mods.throwCooldown -= 0.25f * k; n.Mods.throwDamage += 0.3f * k; } },
            new() { name = "Shockwave",    maxStrength = 3, describe = k => $"+{30 * k:0}% knockback",
                apply = (n, k) => n.Mods.knockback += 0.3f * k },
            new() { name = "Iron Body",    maxStrength = 5, describe = k => $"+{20 * k:0} max HP and heal {20 * k:0}",
                apply = (n, k) => { n.Mods.bonusHp += 20f * k; n.Heal(20f * k); } },
            new() { name = "Bloodthirst",  maxStrength = 3, describe = k => $"Heal {1 * k:0} HP per kill",
                apply = (n, k) => n.Mods.healPerKill += 1f * k },
            new() { name = "Second Wind",  maxStrength = 0, describe = k => $"Heal {35 * k:0} HP",
                apply = (n, k) => n.Heal(35f * k) },
        };

        /// <summary>How much more of this buff the run can take; float.MaxValue when it has no cap.</summary>
        public float Remaining(RunModifiers mods) => maxStrength <= 0f ? float.MaxValue : maxStrength - mods.Taken(this);

        /// <summary>
        /// Up to count different buffs that aren't at their cap, picked at random. Each is strong
        /// (strongStrength) with probability strongChance, otherwise normal (strength 1); never above what
        /// is left under the cap.
        /// </summary>
        public static List<BuffOffer> PickRandom(int count, float strongChance, float strongStrength, RunModifiers mods)
        {
            var pool = new List<ProtoBuff>();
            foreach (ProtoBuff b in All)
                if (b.Remaining(mods) > 0.01f) pool.Add(b);

            var picked = new List<BuffOffer>();
            while (picked.Count < count && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                float strength = UnityEngine.Random.value < strongChance ? strongStrength : 1f;
                strength = Math.Min(strength, pool[i].Remaining(mods));
                picked.Add(new BuffOffer(pool[i], strength));
                pool.RemoveAt(i);
            }
            return picked;
        }

        /// <summary>Applies the buff and counts it toward its cap.</summary>
        public void Take(ProtoNinja ninja, float strength)
        {
            apply(ninja, strength);
            ninja.Mods.AddTaken(this, strength);
        }
    }

    /// <summary>A buff on a card between waves, at a strength (1 normal, more for a strong offer).</summary>
    public readonly struct BuffOffer
    {
        public readonly ProtoBuff buff;
        public readonly float strength;
        public bool IsStrong => strength > 1f;

        public BuffOffer(ProtoBuff buff, float strength)
        {
            this.buff = buff;
            this.strength = strength;
        }

        public string Description => buff.describe(strength);
    }
}
