using System;
using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>Multipliers and bonuses from the buffs picked during one run. A fresh one on every restart.</summary>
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
    }

    /// <summary>
    /// A buff offered between waves. Prototype only: in the real game these become data assets
    /// (see "Target architecture" in CLAUDE.md).
    /// </summary>
    public class ProtoBuff
    {
        public string name;
        public string description;
        public Action<ProtoNinja> apply;

        public static readonly ProtoBuff[] All =
        {
            new() { name = "Sharp Edge",   description = "+15% damage",                          apply = n => n.Mods.damage *= 1.15f },
            new() { name = "Long Reach",   description = "+10% strike range",                    apply = n => n.Mods.range *= 1.1f },
            new() { name = "Wide Swing",   description = "+15% strike width",                    apply = n => n.Mods.arc *= 1.15f },
            new() { name = "Deep Pockets", description = "+20% hits before reloading",           apply = n => n.Mods.hits *= 1.2f },
            new() { name = "Quick Hands",  description = "Reload 20% faster",                    apply = n => n.Mods.reloadSpeed *= 1.2f },
            new() { name = "Heavy Hitter", description = "Heavy strike cooldown -20%",           apply = n => n.Mods.heavyCooldown *= 0.8f },
            new() { name = "Quick Charge", description = "Heavy strike charges 25% faster",      apply = n => n.Mods.heavyChargeSpeed *= 1.25f },
            new() { name = "Juggler",      description = "Throw cooldown -25%, throw damage +30%", apply = n => { n.Mods.throwCooldown *= 0.75f; n.Mods.throwDamage *= 1.3f; } },
            new() { name = "Shockwave",    description = "+30% knockback",                       apply = n => n.Mods.knockback *= 1.3f },
            new() { name = "Iron Body",    description = "+20 max HP and heal 20",               apply = n => { n.Mods.bonusHp += 20f; n.Heal(20f); } },
            new() { name = "Second Wind",  description = "Heal 35 HP",                           apply = n => n.Heal(35f) },
            new() { name = "Bloodthirst",  description = "Heal 1 HP per kill",                   apply = n => n.Mods.healPerKill += 1f },
        };

        /// <summary>Up to count different buffs, picked at random.</summary>
        public static List<ProtoBuff> PickRandom(int count)
        {
            var pool = new List<ProtoBuff>(All);
            var picked = new List<ProtoBuff>();
            while (picked.Count < count && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                picked.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return picked;
        }
    }
}
