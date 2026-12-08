using System.Collections.Generic;

namespace NiniaPrototype
{
    /// <summary>One enemy in a pattern: which type, from which direction and when.</summary>
    public class PatternUnit
    {
        public ProtoEnemyType type;
        /// <summary>Degrees, relative to the pattern's random base direction (a pattern may also be mirrored).</summary>
        public float angle;
        /// <summary>Seconds after the pattern starts.</summary>
        public float delay;

        public PatternUnit(ProtoEnemyType type, float angle, float delay)
        {
            this.type = type;
            this.angle = angle;
            this.delay = delay;
        }
    }

    /// <summary>
    /// A learnable group of enemies: a set formation and timing, and a way to beat it (the hint shown when the
    /// pattern first appears). Waves are made of patterns picked at random, so a player who knows the
    /// patterns can plan. Prototype only: in the real game these become data assets.
    /// </summary>
    public class SpawnPattern
    {
        public string name;
        public string hint;
        public int unlockWave = 1;
        public float weight = 1f;
        public List<PatternUnit> units = new();

        /// <summary>How much of a wave's budget the pattern uses: the sum of its enemies' threat.</summary>
        public float Cost
        {
            get
            {
                float c = 0f;
                foreach (PatternUnit u in units) c += u.type.threat;
                return c;
            }
        }

        /// <summary>Seconds from the first enemy to the last.</summary>
        public float Duration
        {
            get
            {
                float d = 0f;
                foreach (PatternUnit u in units) if (u.delay > d) d = u.delay;
                return d;
            }
        }
    }

    /// <summary>The enemy types the patterns are built from.</summary>
    public class EnemySet
    {
        public ProtoEnemyType slime, skeleton, shark, wasp, mole, charger;
    }

    public static class ProtoPatterns
    {
        static PatternUnit U(ProtoEnemyType type, float angle, float delay) => new(type, angle, delay);

        static SpawnPattern P(string name, int unlockWave, string hint, params PatternUnit[] units) =>
            new() { name = name, unlockWave = unlockWave, hint = hint, units = new List<PatternUnit>(units) };

        /// <summary>
        /// The prototype's patterns. Unlock waves avoid boss waves (multiples of 5), so every new pattern
        /// gets introduced in a normal wave.
        /// </summary>
        public static List<SpawnPattern> Default(EnemySet e)
        {
            var s = e.slime;
            return new List<SpawnPattern>
            {
                P("Scattered", 1, "Strike each one as it comes",
                    U(s, 0f, 0f), U(s, 120f, 0.8f), U(s, 240f, 1.6f)),
                P("Column", 1, "Same direction again: the repeat combo grows damage",
                    U(s, 0f, 0f), U(s, 0f, 0.5f), U(s, 0f, 1f), U(s, 0f, 1.5f)),
                P("Pincer", 1, "One side, then the opposite: reverse bonus",
                    U(s, 0f, 0f), U(s, 180f, 0f)),
                P("Swarm", 2, "Zigzagging group: a wide weapon (Sweep) catches them all",
                    U(e.wasp, -15f, 0f), U(e.wasp, 0f, 0.2f), U(e.wasp, 15f, 0.4f), U(e.wasp, 0f, 0.6f)),
                P("Shield Pair", 3, "Shields block strikes and don't budge: throw one into the other to break both",
                    U(e.skeleton, -12f, 0f), U(e.skeleton, 12f, 0f)),
                P("Escort", 4, "Throw a slime into the skeleton to break its shield",
                    U(e.skeleton, 0f, 0f), U(s, -10f, 0.7f), U(s, 10f, 0.7f)),
                P("Shark Pincer", 4, "Two fast ones from opposite sides at once",
                    U(e.shark, 0f, 0f), U(e.shark, 180f, 0f)),
                P("Ring", 6, "Surrounded: Whirlwind or a heavy strike",
                    U(s, 0f, 0f), U(s, 60f, 0f), U(s, 120f, 0f), U(s, 180f, 0f), U(s, 240f, 0f), U(s, 300f, 0f)),
                P("Ambush", 6, "Moles pop up next to you: wait for them, mounds can't be hit",
                    U(e.mole, 0f, 0f), U(e.mole, 120f, 0.4f), U(e.mole, 240f, 0.8f)),
                P("Ram", 8, "Stun or knock the charger during its red warning to cancel the dash",
                    U(e.charger, 0f, 0f), U(s, -25f, 0.3f), U(s, 25f, 0.3f)),
                P("Shield Wall", 9, "Three shields side by side: one heavy strike breaks them all",
                    U(e.skeleton, -25f, 0f), U(e.skeleton, 0f, 0f), U(e.skeleton, 25f, 0f)),
            };
        }
    }
}
