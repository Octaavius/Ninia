using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// The player. Strikes in any direction, with a wedge-shaped hit area that depends on the weapon.
    /// The real hit area is a little bigger than the drawn one (hitArcPadding, hitRangePadding); no auto-aim.
    /// Hit enemies are pushed mostly along the strike direction, so enemies at the sides group up in the middle.
    /// Normal strikes have no cooldown. Weapons work like guns instead: each swing uses one of the weapon's
    /// hits (heavy: heavyHitCost). Empty -> it reloads for its reloadTime and can't strike meanwhile.
    /// Switching is instant and weapons not held reload in the background, so switching beats waiting.
    /// Ranged weapons (Staff, Sniper) fire a projectile instead (ProtoProjectile): it flies at its own speed, so
    /// moving targets need leading. They have no heavy strike.
    /// Heavy strike: hold still briefly and the touch turns into a heavy strike: it charges and aims at the
    /// finger (a preview shows where it will hit; slide to re-aim). Release once charged to strike; release
    /// earlier or on the ninja to cancel.
    /// Hits everything in the area (ignores the weapon's target limit),
    /// more damage, knockback, stun and shield breaking. It has a cooldown (charging only starts once it is
    /// over) and a short pause afterwards with no normal strikes.
    /// Throw, two ways, sharing one cooldown. Swings the enemy around you and flings it into the others:
    ///  - grab: press on an enemy in reach and drag sideways (around the ninja)
    ///  - hit an enemy, then bend the swipe about 90 degrees without lifting the finger; while the finger is
    ///    still down after a hit, a cyan ring marks the enemy the bend would throw.
    /// Any other direction change without lifting is a new strike, so zigzags chain strikes.
    /// Combos (next strike within comboWindow after a strike that hit something):
    ///  - same direction again   -> "Repeat", damage grows with each repeat
    ///  - opposite direction     -> "Reverse", bonus damage and no cooldown
    /// Tap strike (can be switched off): a quick tap strikes toward the tapped point, like a swipe.
    /// Every swipe strikes where it points.
    /// A swipe made during that pause is remembered and runs as soon as it ends.
    /// </summary>
    public class ProtoNinja : MonoBehaviour
    {
        [Header("Body")]
        public float maxHp = 100f;
        public float radius = 0.5f;
        public float spriteSize = 1.4f;

        [Header("Weapons (boxes at the bottom or keys 1-6 to switch)")]
        public StrikeShape[] weapons = StrikeShape.Defaults();
        public int weaponIndex;
        [Tooltip("Hits a heavy strike uses (a normal strike uses 1).")]
        [Min(1)] public int heavyHitCost = 2;

        [Header("Strike")]
        [Tooltip("The real hit area is this many degrees wider on each side than the drawn one.")]
        public float hitArcPadding = 10f;
        [Tooltip("The real hit area reaches this much further than the drawn one.")]
        public float hitRangePadding = 0.25f;
        public float normalKnockback = 0.4f;
        [Tooltip("0 = every hit enemy is pushed along the strike direction, so enemies at the sides move toward its " +
                 "middle and group up. 1 = pushed straight away from the ninja. Whirlwind always pushes straight away.")]
        [Range(0f, 1f)] public float knockbackAwayBlend = 0.2f;
        [Tooltip("A swipe made this many seconds or less before strikes are allowed again is remembered instead of dropped.")]
        public float inputBuffer = 0.3f;

        [Header("Heavy strike")]
        public float heavyDamageMult = 3f;
        public float heavyRangeMult = 1.25f;
        public float heavyKnockback = 2.5f;
        public float heavyStun = 0.8f;
        [Tooltip("Seconds before the next heavy strike.")]
        public float heavyCooldown = 2f;
        [Tooltip("No normal strikes for this long after a heavy strike: its drawback.")]
        public float heavyPause = 0.3f;

        [Header("Combos")]
        public float comboWindow = 0.8f;
        public float repeatBonusPerStep = 0.15f;
        public int maxRepeatSteps = 5;
        public float reverseDamageMult = 1.3f;
        public float throwDamage = 15f;
        public float throwDuration = 0.25f;
        [Tooltip("Speed the thrown enemy keeps flying at after the swing.")]
        public float throwFlingSpeed = 7f;
        public float throwCooldown = 1.5f;
        [Tooltip("A direction change between these angles (degrees) throws, if a throw is possible; otherwise it strikes.")]
        public float throwMinAngle = 55f;
        public float throwMaxAngle = 125f;
        [Tooltip("Grab-throw: a press this far (world units) outside an enemy's body still grabs it.")]
        public float grabPadding = 0.35f;
        [Tooltip("Grab-throw: the drag must be at least this many degrees away from straight out or straight in.")]
        public float grabMinAngle = 45f;
        [Tooltip("Grab-throw reach while holding a ranged weapon (melee weapons use their own range).")]
        public float rangedGrabReach = 2.6f;
        [Tooltip("Releasing a heavy strike this close to the ninja's edge cancels it.")]
        public float heavyCancelPadding = 0.3f;
        [Tooltip("Strikes from bending one swipe without lifting the finger (the first swipe not counted). " +
                 "More bends only show a grey slash, so circling the finger can't strike endlessly. Throws don't count.")]
        [Min(0)] public int maxChainedStrikes = 2;

        public float Hp { get; private set; }
        public StrikeShape Weapon => weapons[weaponIndex];
        public float HeavyCooldownLeft => Mathf.Max(0f, heavyReadyAt - Time.time);
        public float ThrowCooldownLeft => Mathf.Max(0f, throwReadyAt - Time.time);
        public bool InRecovery => Time.time < recoveryUntil;
        public bool IsReloading(int i) => hitsLeft[i] <= 0;
        public int HitsLeft(int i) => hitsLeft[i];
        /// <summary>Buffs picked this run. Reset on restart.</summary>
        public RunModifiers Mods { get; private set; } = new();
        public float MaxHp => maxHp + Mods.bonusHp;
        public int MaxHits(int i) => Mathf.Max(1, Mathf.RoundToInt(weapons[i].maxHits * Mods.hits));
        public float ReloadTime(int i) => weapons[i].reloadTime / Mods.reloadSpeed;
        float ArcOf(StrikeShape w) => w.arcDegrees >= 360f ? 360f : Mathf.Min(359f, w.arcDegrees * Mods.arc);
        float RangeOf(StrikeShape w) => w.range * Mods.range;
        public float Hits01(int i) => (float)hitsLeft[i] / MaxHits(i);
        public float Reload01(int i) => ReloadTime(i) <= 0f ? 1f : Mathf.Clamp01(reloadTimer[i] / ReloadTime(i));

        /// <summary>
        /// The enemy that bending the current swipe would throw, or null: the strike must have come from the
        /// finger that is still on the screen, and must have hit something.
        /// </summary>
        public ProtoEnemy ThrowTarget =>
            ThrowCooldownLeft <= 0f && lastStrikeHit && game.PlayerInput.IsPressed &&
            lastStrikeTouchId == game.PlayerInput.TouchId &&
            lastPrimary != null && lastPrimary.CanBeHit && !lastPrimary.IsSwinging && lastPrimary.Type.throwable
                ? lastPrimary
                : null;

        ProtoGame game;
        SpriteRenderer body;
        LineRenderer ring;
        LineRenderer throwMarker;
        LineRenderer rangeRing;
        float rangeRingRadius = -1f;
        MeshRenderer heavyPreview;
        Mesh heavyPreviewMesh;
        float nextStrikeAt;
        float heavyReadyAt;
        float throwReadyAt;
        float recoveryUntil;
        float lastStrikeTime = -10f;
        Vector2 lastStrikeDir;
        bool lastStrikeHit;
        ProtoEnemy lastPrimary;
        int repeatSteps;
        float hurtFlash;
        bool hasBufferedSwipe;
        Vector2 bufferedDir;
        int bufferedTouchId;
        int swipeTouchId;      // touch the strike being made came from
        int lastStrikeTouchId;
        int chainTouchId;      // touch the chained strikes below were counted for
        int chainedStrikes;
        int[] hitsLeft;
        float[] reloadTimer;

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
            // No charging during the heavy cooldown, and ranged weapons have no heavy strike.
            g.PlayerInput.CanCharge = () => HeavyCooldownLeft <= 0f && !Weapon.IsRanged;
            g.PlayerInput.AimFromScreen = HeavyAimAt;

            // Marks the enemy a 90-degree swipe would throw. Lives in world space and follows that enemy.
            throwMarker = new GameObject("ThrowMarker").AddComponent<LineRenderer>();
            throwMarker.useWorldSpace = false;
            throwMarker.loop = true;
            throwMarker.positionCount = RingSegments;
            throwMarker.sharedMaterial = g.SpriteMaterial;
            throwMarker.sortingOrder = 14;
            throwMarker.enabled = false;

            // Faint circle at the current weapon's reach.
            rangeRing = new GameObject("RangeRing").AddComponent<LineRenderer>();
            rangeRing.transform.SetParent(transform, false);
            rangeRing.useWorldSpace = false;
            rangeRing.loop = true;
            rangeRing.positionCount = RingSegments;
            rangeRing.sharedMaterial = g.SpriteMaterial;
            rangeRing.sortingOrder = 1;
            rangeRing.widthMultiplier = 0.03f;

            // Where an aimed heavy strike will hit.
            var previewGo = new GameObject("HeavyPreview");
            previewGo.transform.SetParent(transform, false);
            heavyPreviewMesh = new Mesh();
            previewGo.AddComponent<MeshFilter>().sharedMesh = heavyPreviewMesh;
            heavyPreview = previewGo.AddComponent<MeshRenderer>();
            heavyPreview.sharedMaterial = g.SpriteMaterial;
            heavyPreview.sortingOrder = 19;
            heavyPreview.enabled = false;

            ResetState();
        }

        public void ResetState()
        {
            Mods = new RunModifiers();
            Hp = MaxHp;
            nextStrikeAt = heavyReadyAt = recoveryUntil = throwReadyAt = 0f;
            lastStrikeTime = -10f;
            lastPrimary = null;
            repeatSteps = 0;
            hasBufferedSwipe = false;
            hitsLeft = new int[weapons.Length];
            reloadTimer = new float[weapons.Length];
            for (int i = 0; i < weapons.Length; i++) hitsLeft[i] = MaxHits(i);
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || Hp >= MaxHp) return;
            float healed = Mathf.Min(amount, MaxHp - Hp);
            Hp += healed;
            game.FloatText((Vector2)transform.position + Vector2.up * 0.9f, $"+{healed:0}", new Color(0.4f, 1f, 0.5f), 22f);
        }

        public void SelectWeapon(int index)
        {
            if (index >= 0 && index < weapons.Length) weaponIndex = index;
        }

        void Update()
        {
            if (hasBufferedSwipe && game.IsFighting && Time.time >= nextStrikeAt)
            {
                hasBufferedSwipe = false;
                swipeTouchId = bufferedTouchId;
                NormalStrike(bufferedDir);
            }
            game.PlayerInput.ChargeSpeed = Mods.heavyChargeSpeed;
            UpdateReloads();
            UpdateChargeRing();
            UpdateThrowMarker();
            UpdateRangeRing();
            UpdateHeavyPreview();
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.deltaTime * 4f);
            body.color = Color.Lerp(game.ninjaSprite != null ? Color.white : new Color(0.9f, 0.9f, 0.9f), Color.red, hurtFlash);
        }

        /// <summary>
        /// An empty weapon reloads, even while held. A weapon that isn't full reloads while not held;
        /// its progress pauses (isn't lost) while it is held with hits left.
        /// </summary>
        void UpdateReloads()
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                if (hitsLeft[i] >= MaxHits(i)) continue;
                if (i == weaponIndex && hitsLeft[i] > 0) continue;
                reloadTimer[i] += Time.deltaTime;
                if (reloadTimer[i] < ReloadTime(i)) continue;
                hitsLeft[i] = MaxHits(i);
                reloadTimer[i] = 0f;
            }
        }

        /// <summary>Empties the weapon so it starts reloading right away (tap its box again, or its key).</summary>
        public void Reload(int i)
        {
            if (i < 0 || i >= weapons.Length || hitsLeft[i] >= MaxHits(i)) return;
            hitsLeft[i] = 0;
        }

        void UpdateRangeRing()
        {
            rangeRing.enabled = !Weapon.IsRanged; // a ranged weapon's reach is most of the screen
            if (Weapon.IsRanged) return;
            float r = RangeOf(Weapon);
            if (!Mathf.Approximately(r, rangeRingRadius))
            {
                rangeRingRadius = r;
                for (int i = 0; i < RingSegments; i++)
                {
                    float a = i * Mathf.PI * 2f / RingSegments;
                    rangeRing.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
                }
            }
            Color c = Weapon.color;
            c.a = 0.18f;
            rangeRing.startColor = rangeRing.endColor = c;
        }

        void UpdateHeavyPreview()
        {
            ProtoInput input = game.PlayerInput;
            bool show = game.IsFighting && input.IsAimingHeavy && HeavyCooldownLeft <= 0f;
            heavyPreview.enabled = show;
            if (!show) return;
            // Faint yellow while charging (releasing now cancels), orange once ready, grey if the weapon is empty.
            Color c = IsReloading(weaponIndex) ? new Color(0.5f, 0.5f, 0.5f)
                : input.IsHeavyReady ? new Color(1f, 0.55f, 0.1f)
                : new Color(1f, 0.9f, 0.3f, 0.45f);
            ProtoFx.FillWedge(heavyPreviewMesh, input.AimDir, ArcOf(Weapon), RangeOf(Weapon) * heavyRangeMult, c,
                input.IsHeavyReady ? 0.3f : 0.15f);
        }

        void UpdateChargeRing()
        {
            ProtoInput input = game.PlayerInput;
            // Appears when the touch turns into a heavy strike (heavyCommitTime), so quick taps don't flash it.
            bool show = game.IsFighting && input.IsChargingHeavy && HeavyCooldownLeft <= 0f;
            ring.enabled = show;
            if (!show) return;

            bool ready = input.IsHeavyReady;
            // 0 when the ring first appears, 1 when the heavy strike is ready: starts fully transparent.
            float fade = input.HeavyReadyTime > input.heavyCommitTime
                ? Mathf.InverseLerp(input.heavyCommitTime, input.HeavyReadyTime, input.ChargeTime)
                : 1f;
            Color c = ready ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.9f, 0.3f, 0.8f * fade);
            ring.startColor = ring.endColor = c;
            ring.widthMultiplier = ready ? 0.14f : 0.05f + 0.05f * fade;
        }

        void UpdateThrowMarker()
        {
            ProtoEnemy target = !game.IsFighting ? null : ThrowTarget;
            throwMarker.enabled = target != null;
            if (target == null) return;

            throwMarker.transform.position = target.transform.position;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
            float r = target.Radius + 0.2f + 0.05f * pulse;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                throwMarker.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
            }
            throwMarker.startColor = throwMarker.endColor = new Color(0.4f, 1f, 1f, 0.95f);
            throwMarker.widthMultiplier = 0.06f;
        }

        public void OnSwipe(Vector2 dir, bool heavy)
        {
            if (!game.IsFighting) return;
            swipeTouchId = game.PlayerInput.TouchId;

            if (heavy && (HeavyCooldownLeft > 0f || Weapon.IsRanged)) heavy = false; // falls back to a normal strike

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
                    hasBufferedSwipe = true; // runs from Update when strikes are allowed again
                    bufferedDir = dir;
                    bufferedTouchId = swipeTouchId;
                }
                else
                {
                    // Too early: show a faint slash so the swipe never looks ignored.
                    DrySlash(dir);
                }
                return;
            }

            NormalStrike(dir);
        }

        void NormalStrike(Vector2 dir)
        {
            float mult = 1f;
            string label = null;
            bool inCombo = lastStrikeHit && Time.time - lastStrikeTime <= comboWindow;

            if (inCombo)
            {
                float angle = Vector2.Angle(lastStrikeDir, dir);
                if (angle < 35f)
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
        }

        /// <summary>A faint grey slash for a swipe that does nothing, so it never looks ignored.</summary>
        void DrySlash(Vector2 dir) =>
            ProtoFx.Wedge(transform.position, dir, ArcOf(Weapon), RangeOf(Weapon) * 0.6f, new Color(0.5f, 0.5f, 0.5f), 0.12f);

        void Strike(Vector2 dir, bool heavy, float mult, string label)
        {
            StrikeShape w = Weapon;
            float range = RangeOf(w) * (heavy ? heavyRangeMult : 1f);
            float arc = ArcOf(w);
            Vector2 origin = transform.position;

            if (IsReloading(weaponIndex))
            {
                // Empty: a faint grey slash, nothing else (a heavy strike keeps its charge for later).
                DrySlash(dir);
                return;
            }

            if (w.IsRanged)
            {
                Shoot(w, dir, mult);
                return;
            }

            int maxTargets = heavy ? 0 : w.maxTargets; // heavy strikes hit everything in the area
            float hitArc = arc >= 360f ? 360f : arc + 2f * hitArcPadding;
            List<ProtoEnemy> hits = FindTargets(origin, dir, hitArc, range + hitRangePadding, maxTargets);

            float damage = w.damage * Mods.damage * mult * (heavy ? heavyDamageMult : 1f);
            float knockback = (heavy ? heavyKnockback : normalKnockback) * Mods.knockback;
            float stun = heavy ? heavyStun : 0f;

            ProtoEnemy primary = null;
            foreach (ProtoEnemy e in hits)
            {
                Vector2 away = ((Vector2)e.transform.position - origin).normalized;
                // Pushing along the strike direction moves enemies at the sides toward its middle line.
                Vector2 knockDir = w.arcDegrees >= 360f ? away : Vector2.Lerp(dir, away, knockbackAwayBlend).normalized;
                e.TakeHit(damage, knockDir, knockback, stun, heavy, false);
                if (primary == null && !e.IsDead) primary = e;
            }

            Color wedgeColor = heavy ? new Color(1f, 0.55f, 0.1f) : w.color;
            ProtoFx.Wedge(origin, dir, arc, range, wedgeColor, heavy ? 0.3f : 0.15f);

            // Every swing uses up hits, whether it hits something or not.
            hitsLeft[weaponIndex] = Mathf.Max(0, hitsLeft[weaponIndex] - (heavy ? heavyHitCost : 1));
            if (hitsLeft[weaponIndex] == 0)
                game.FloatText(origin + Vector2.up * 1.2f, $"{w.name}: RELOAD", new Color(0.6f, 0.8f, 1f), 24f);

            nextStrikeAt = Time.time + w.cooldown;

            if (heavy)
            {
                heavyReadyAt = Time.time + heavyCooldown * Mods.heavyCooldown;
                recoveryUntil = nextStrikeAt = Time.time + heavyPause;
                game.Shake(0.25f);
                if (hits.Count > 0) game.Hitstop(0.07f);
            }

            if (label != null && hits.Count > 0)
                game.FloatText(origin + dir * 1.2f, label, heavy ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.95f, 0.4f), 26f);

            lastStrikeDir = dir;
            lastStrikeTime = Time.time;
            lastStrikeHit = hits.Count > 0;
            lastPrimary = primary;
            lastStrikeTouchId = swipeTouchId;
        }

        /// <summary>Ranged weapon: fires a projectile (ProtoProjectile) and uses a hit. Combos still multiply damage.</summary>
        void Shoot(StrikeShape w, Vector2 dir, float mult)
        {
            Vector2 origin = (Vector2)transform.position + dir * radius;
            ProtoProjectile.Fire(game, origin, dir, w, w.damage * Mods.damage * mult, RangeOf(w));

            hitsLeft[weaponIndex] = Mathf.Max(0, hitsLeft[weaponIndex] - 1);
            if (hitsLeft[weaponIndex] == 0)
                game.FloatText((Vector2)transform.position + Vector2.up * 1.2f, $"{w.name}: RELOAD", new Color(0.6f, 0.8f, 1f), 24f);
            nextStrikeAt = Time.time + w.cooldown;

            // A shot never "hits" at once: no combo or throw follows from it.
            lastStrikeDir = dir;
            lastStrikeTime = Time.time;
            lastStrikeHit = false;
            lastPrimary = null;
            lastStrikeTouchId = swipeTouchId;
        }

        /// <summary>Heavy strike direction toward a finger at this screen position; null on the ninja (release cancels).</summary>
        Vector2? HeavyAimAt(Vector2 screenPos)
        {
            Vector2 to = game.ScreenToWorld(screenPos) - (Vector2)transform.position;
            return to.magnitude < radius + heavyCancelPadding ? (Vector2?)null : to.normalized;
        }

        /// <summary>
        /// First swipe of a touch. Starting on an enemy in reach and dragging sideways (around the ninja)
        /// grabs and throws it, if a throw is ready. Anything else is a normal strike in the swipe's direction.
        /// </summary>
        public void OnSwipeStart(Vector2 startScreen, Vector2 dir)
        {
            if (!game.IsFighting) return;
            ProtoEnemy grabbed = GrabTarget(startScreen);
            if (grabbed != null)
            {
                Vector2 radial = ((Vector2)grabbed.transform.position - (Vector2)transform.position).normalized;
                float angle = Vector2.Angle(radial, dir);
                if (angle >= grabMinAngle && angle <= 180f - grabMinAngle)
                {
                    swipeTouchId = game.PlayerInput.TouchId;
                    Throw(grabbed, Mathf.Sign(radial.x * dir.y - radial.y * dir.x)); // + is counter-clockwise
                    repeatSteps = 0;
                    return;
                }
            }
            OnSwipe(dir, false);
        }

        /// <summary>The throwable enemy under this screen position and within the weapon's reach, or null.</summary>
        ProtoEnemy GrabTarget(Vector2 screenPos)
        {
            if (ThrowCooldownLeft > 0f) return null;
            Vector2 world = game.ScreenToWorld(screenPos);
            Vector2 origin = transform.position;
            float reach = (Weapon.IsRanged ? rangedGrabReach : RangeOf(Weapon)) + hitRangePadding;
            ProtoEnemy best = null;
            float bestDist = float.MaxValue;
            foreach (ProtoEnemy e in game.Enemies)
            {
                if (!e.CanBeHit || e.IsSwinging || !e.Type.throwable) continue;
                Vector2 pos = e.transform.position;
                float dist = Vector2.Distance(pos, world);
                if (dist > e.Radius + grabPadding || dist >= bestDist) continue;
                if (Vector2.Distance(pos, origin) - e.Radius > reach) continue;
                best = e;
                bestDist = dist;
            }
            return best;
        }

        /// <summary>Quick tap: strike toward the tapped point, exactly like a swipe in that direction.</summary>
        public void OnTap(Vector2 screenPos)
        {
            if (!game.IsFighting) return;
            Vector2 world = game.ScreenToWorld(screenPos);
            Vector2 toTap = world - (Vector2)transform.position;
            if (toTap.magnitude < 0.3f) return; // tapped on the ninja itself: no direction
            OnSwipe(toTap.normalized, false);
        }

        /// <summary>
        /// The finger changed direction without lifting. About 90 degrees after a hit, with throw ready: throw.
        /// Anything else: a normal strike in the new direction, so a zigzag chains strikes, up to
        /// maxChainedStrikes per touch; after that only a grey slash until the finger lifts.
        /// </summary>
        public void OnTurn(Vector2 previousDir, Vector2 newDir)
        {
            if (!game.IsFighting) return;
            int touch = game.PlayerInput.TouchId;
            if (touch != chainTouchId)
            {
                chainTouchId = touch;
                chainedStrikes = 0;
            }

            float angle = Vector2.Angle(previousDir, newDir);
            ProtoEnemy target = ThrowTarget;
            if (target != null && angle >= throwMinAngle && angle <= throwMaxAngle)
            {
                float sign = Mathf.Sign(previousDir.x * newDir.y - previousDir.y * newDir.x); // + is counter-clockwise
                Throw(target, sign);
                repeatSteps = 0;
                return;
            }

            if (chainedStrikes >= maxChainedStrikes)
            {
                // Out of chained strikes: lift the finger to strike again.
                DrySlash(newDir);
                return;
            }
            chainedStrikes++;
            OnSwipe(newDir, false);
        }

        void Throw(ProtoEnemy enemy, float sign)
        {
            enemy.Swing(transform.position, sign * 90f, throwDamage * Mods.throwDamage, throwDuration, throwFlingSpeed);
            throwReadyAt = Time.time + throwCooldown * Mods.throwCooldown;
            game.FloatText(enemy.transform.position, "THROW!", new Color(0.5f, 1f, 1f), 28f);
            game.Shake(0.12f);
        }

        List<ProtoEnemy> FindTargets(Vector2 origin, Vector2 dir, float arc, float range, int maxTargets)
        {
            var result = new List<ProtoEnemy>();
            foreach (ProtoEnemy e in game.Enemies)
            {
                if (!e.CanBeHit || e.IsSwinging) continue;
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
            if (!game.IsFighting) return;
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
