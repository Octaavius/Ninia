using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// The player. Strikes in any direction, with a wedge-shaped hit area that depends on the weapon.
    /// Heavy strike: hold, then swipe. More damage, knockback, stun and shield breaking, but it has a
    /// cooldown and makes normal strikes slower for a moment afterwards.
    /// Combos (within comboWindow after a strike that hit something):
    ///  - same direction again   -> "Repeat", damage grows with each repeat
    ///  - opposite direction     -> "Reverse", bonus damage and no cooldown
    ///  - turn about 90 degrees  -> "Throw", swings the last enemy you hit around you into the others
    /// Every swipe strikes where it points: combos add to a strike, they never replace it.
    /// A swipe made shortly before the cooldown ends is remembered and runs as soon as it ends.
    /// </summary>
    public class ProtoNinja : MonoBehaviour
    {
        [Header("Body")]
        public float maxHp = 100f;
        public float radius = 0.5f;
        public float spriteSize = 1.4f;

        [Header("Weapons (button or keys 1-4 to switch)")]
        public StrikeShape[] weapons = StrikeShape.Defaults();
        public int weaponIndex;

        [Header("Strike")]
        [Tooltip("Extra degrees outside the strike area in which the strike snaps to the nearest enemy.")]
        public float aimAssistDegrees = 20f;
        public float normalKnockback = 0.4f;
        [Tooltip("A swipe made this many seconds or less before the cooldown ends is remembered instead of dropped.")]
        public float inputBuffer = 0.2f;

        [Header("Heavy strike")]
        public float heavyDamageMult = 3f;
        public float heavyRangeMult = 1.25f;
        public float heavyKnockback = 2.5f;
        public float heavyStun = 0.8f;
        [Tooltip("Seconds before the next heavy strike.")]
        public float heavyCooldown = 2f;
        [Tooltip("For this long after a heavy strike, normal strikes are slower.")]
        public float heavyRecovery = 1f;
        public float heavyRecoveryCooldownMult = 3f;

        [Header("Combos")]
        public float comboWindow = 0.8f;
        public float repeatBonusPerStep = 0.15f;
        public int maxRepeatSteps = 5;
        public float reverseDamageMult = 1.3f;
        public float throwDamage = 15f;
        public float throwDuration = 0.25f;

        public float Hp { get; private set; }
        public StrikeShape Weapon => weapons[weaponIndex];
        public float HeavyCooldownLeft => Mathf.Max(0f, heavyReadyAt - Time.time);
        public bool InRecovery => Time.time < recoveryUntil;

        ProtoGame game;
        SpriteRenderer body;
        LineRenderer ring;
        float nextStrikeAt;
        float heavyReadyAt;
        float recoveryUntil;
        float lastStrikeTime = -10f;
        Vector2 lastStrikeDir;
        bool lastStrikeHit;
        ProtoEnemy lastPrimary;
        int repeatSteps;
        float hurtFlash;
        bool hasBufferedSwipe;
        Vector2 bufferedDir;

        const int RingSegments = 48;

        public void Init(ProtoGame g)
        {
            game = g;
            transform.position = Vector3.zero;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(transform, false);
            body = bodyGo.AddComponent<SpriteRenderer>();
            body.sprite = g.ninjaSprite != null ? g.ninjaSprite : g.CircleSprite;
            if (g.ninjaSprite == null) body.color = new Color(0.9f, 0.9f, 0.9f);
            body.sortingOrder = 11;
            float size = Mathf.Max(body.sprite.bounds.size.x, body.sprite.bounds.size.y);
            bodyGo.transform.localScale = Vector3.one * (spriteSize / size);

            var ringGo = new GameObject("ChargeRing");
            ringGo.transform.SetParent(transform, false);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = RingSegments;
            ring.sharedMaterial = g.SpriteMaterial;
            ring.sortingOrder = 15;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (radius + 0.45f));
            }
            ring.enabled = false;

            ResetState();
        }

        public void ResetState()
        {
            Hp = maxHp;
            nextStrikeAt = heavyReadyAt = recoveryUntil = 0f;
            lastStrikeTime = -10f;
            lastPrimary = null;
            repeatSteps = 0;
            hasBufferedSwipe = false;
        }

        public void NextWeapon() => weaponIndex = (weaponIndex + 1) % weapons.Length;

        void Update()
        {
            if (hasBufferedSwipe && !game.IsOver && Time.time >= nextStrikeAt)
            {
                hasBufferedSwipe = false;
                NormalStrike(bufferedDir);
            }
            UpdateChargeRing();
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.deltaTime * 4f);
            body.color = Color.Lerp(game.ninjaSprite != null ? Color.white : new Color(0.9f, 0.9f, 0.9f), Color.red, hurtFlash);
        }

        void UpdateChargeRing()
        {
            ProtoInput input = game.PlayerInput;
            bool show = !game.IsOver && input.IsHoldingStill && HeavyCooldownLeft <= 0f;
            ring.enabled = show;
            if (!show) return;

            float charge = input.HeavyCharge01;
            bool ready = charge >= 1f;
            Color c = ready ? new Color(1f, 0.55f, 0.1f) : Color.Lerp(new Color(1f, 1f, 1f, 0.15f), new Color(1f, 0.9f, 0.3f, 0.8f), charge);
            ring.startColor = ring.endColor = c;
            ring.widthMultiplier = ready ? 0.14f : 0.05f + 0.05f * charge;
        }

        public void OnSwipe(Vector2 dir, bool heavy)
        {
            if (game.IsOver) return;

            if (heavy && HeavyCooldownLeft > 0f) heavy = false; // not ready: falls back to a normal strike

            if (heavy)
            {
                hasBufferedSwipe = false;
                repeatSteps = 0;
                Strike(dir, true, 1f, "HEAVY!");
                return;
            }

            float wait = nextStrikeAt - Time.time;
            if (wait > 0f)
            {
                if (wait <= inputBuffer)
                {
                    hasBufferedSwipe = true; // runs from Update when the cooldown ends
                    bufferedDir = dir;
                }
                else
                {
                    // Too early: show a faint slash so the swipe never looks ignored.
                    ProtoFx.Wedge(transform.position, dir, Weapon.arcDegrees, Weapon.range * 0.6f, new Color(0.5f, 0.5f, 0.5f), 0.12f);
                }
                return;
            }

            NormalStrike(dir);
        }

        void NormalStrike(Vector2 dir)
        {
            float mult = 1f;
            string label = null;
            bool ignoreCooldown = false;
            bool inCombo = lastStrikeHit && Time.time - lastStrikeTime <= comboWindow;

            if (inCombo)
            {
                float angle = Vector2.Angle(lastStrikeDir, dir);
                if (angle >= 60f && angle <= 120f && lastPrimary != null && !lastPrimary.IsDead && !lastPrimary.IsSwinging)
                {
                    // Throw the last enemy around, and still strike where the player swiped.
                    float sign = Mathf.Sign(lastStrikeDir.x * dir.y - lastStrikeDir.y * dir.x); // + is counter-clockwise
                    Throw(lastPrimary, sign);
                    repeatSteps = 0;
                }
                else if (angle < 35f)
                {
                    repeatSteps = Mathf.Min(repeatSteps + 1, maxRepeatSteps);
                    mult = 1f + repeatBonusPerStep * repeatSteps;
                    label = $"x{repeatSteps + 1}";
                }
                else if (angle > 145f)
                {
                    repeatSteps = 0;
                    mult = reverseDamageMult;
                    label = "REVERSE";
                    ignoreCooldown = true;
                }
                else
                {
                    repeatSteps = 0;
                }
            }
            else
            {
                repeatSteps = 0;
            }

            Strike(dir, false, mult, label);
            if (ignoreCooldown) nextStrikeAt = Time.time;
        }

        void Strike(Vector2 dir, bool heavy, float mult, string label)
        {
            StrikeShape w = Weapon;
            float range = w.range * (heavy ? heavyRangeMult : 1f);
            Vector2 origin = transform.position;

            dir = AimAssist(origin, dir, w.arcDegrees, range);
            List<ProtoEnemy> hits = FindTargets(origin, dir, w.arcDegrees, range, w.maxTargets);

            float damage = w.damage * mult * (heavy ? heavyDamageMult : 1f);
            float knockback = heavy ? heavyKnockback : normalKnockback;
            float stun = heavy ? heavyStun : 0f;

            ProtoEnemy primary = null;
            foreach (ProtoEnemy e in hits)
            {
                Vector2 away = ((Vector2)e.transform.position - origin).normalized;
                e.TakeHit(damage, away, knockback, stun, heavy, false);
                if (primary == null && !e.IsDead) primary = e;
            }

            ProtoFx.Wedge(origin, dir, w.arcDegrees, range, heavy ? new Color(1f, 0.55f, 0.1f) : w.color, heavy ? 0.3f : 0.15f);

            float cooldown = w.cooldown * (InRecovery ? heavyRecoveryCooldownMult : 1f);
            nextStrikeAt = Time.time + cooldown;

            if (heavy)
            {
                heavyReadyAt = Time.time + heavyCooldown;
                recoveryUntil = Time.time + heavyRecovery;
                game.Shake(0.25f);
                if (hits.Count > 0) game.Hitstop(0.07f);
            }

            if (label != null && hits.Count > 0)
                game.FloatText(origin + dir * 1.2f, label, heavy ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.95f, 0.4f), 26f);

            lastStrikeDir = dir;
            lastStrikeTime = Time.time;
            lastStrikeHit = hits.Count > 0;
            lastPrimary = primary;
        }

        void Throw(ProtoEnemy enemy, float sign)
        {
            enemy.Swing(transform.position, sign * 90f, throwDamage, throwDuration);
            game.FloatText(enemy.transform.position, "THROW!", new Color(0.5f, 1f, 1f), 28f);
            game.Shake(0.12f);
        }

        Vector2 AimAssist(Vector2 origin, Vector2 dir, float arc, float range)
        {
            if (arc >= 360f) return dir;

            ProtoEnemy best = null;
            float bestAngle = float.MaxValue;
            Vector2 bestTo = Vector2.zero;
            foreach (ProtoEnemy e in game.Enemies)
            {
                if (e.IsDead || e.IsSwinging) continue;
                Vector2 to = (Vector2)e.transform.position - origin;
                if (to.magnitude - e.Radius > range) continue;
                float angle = Vector2.Angle(dir, to);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = e;
                    bestTo = to;
                }
            }

            if (best == null) return dir;
            if (bestAngle <= arc / 2f + AngularTolerance(bestTo.magnitude, best.Radius)) return dir; // already a hit
            if (bestAngle <= arc / 2f + aimAssistDegrees) return bestTo.normalized;
            return dir;
        }

        List<ProtoEnemy> FindTargets(Vector2 origin, Vector2 dir, float arc, float range, int maxTargets)
        {
            var result = new List<ProtoEnemy>();
            foreach (ProtoEnemy e in game.Enemies)
            {
                if (e.IsDead || e.IsSwinging) continue;
                Vector2 to = (Vector2)e.transform.position - origin;
                float dist = to.magnitude;
                if (dist - e.Radius > range) continue;
                if (arc < 360f && Vector2.Angle(dir, to) > arc / 2f + AngularTolerance(dist, e.Radius)) continue;
                result.Add(e);
            }

            result.Sort((a, b) =>
                ((Vector2)a.transform.position - origin).sqrMagnitude.CompareTo(((Vector2)b.transform.position - origin).sqrMagnitude));
            if (maxTargets > 0 && result.Count > maxTargets) result.RemoveRange(maxTargets, result.Count - maxTargets);
            return result;
        }

        /// <summary>How many degrees an enemy's body adds to either side of the wedge.</summary>
        static float AngularTolerance(float dist, float enemyRadius) =>
            dist > enemyRadius ? Mathf.Asin(enemyRadius / dist) * Mathf.Rad2Deg : 180f;

        public void TakeContactDamage(float damage)
        {
            if (game.IsOver) return;
            Hp -= damage;
            hurtFlash = 1f;
            game.Shake(0.1f);
            game.FloatText((Vector2)transform.position + Vector2.up * 0.9f, $"-{damage:0}", new Color(1f, 0.35f, 0.35f), 22f);
            if (Hp <= 0f)
            {
                Hp = 0f;
                game.GameOver();
            }
        }
    }
}
