using UnityEngine;

namespace NiniaPrototype
{
    public enum MovementKind { Straight, Zigzag, Mole, Charger }

    /// <summary>
    /// How an enemy moves toward the ninja. One instance per enemy (it may keep state).
    /// The enemy handles knockback, stun, contact attacks and separation; the movement only decides
    /// where to go, and whether the enemy can be hit or attack right now.
    /// Movement is combined with the rest of the enemy type (HP, speed, shield), so a "fast armored mole"
    /// is just data.
    /// </summary>
    public abstract class EnemyMovement
    {
        /// <summary>False while the enemy can't be hit (e.g. a mole underground).</summary>
        public virtual bool CanBeHit => true;
        /// <summary>False while touching the ninja should not hurt it.</summary>
        public virtual bool CanContactAttack => true;
        /// <summary>0 = normal. Above 0: the body is hidden and a dirt mound this big is shown instead.</summary>
        public virtual float MoundScale => 0f;

        public virtual void Attach(ProtoEnemy enemy) { }

        /// <summary>One frame of free movement (not stunned or knocked back). Returns the new position.</summary>
        public abstract Vector2 Step(ProtoEnemy e, Vector2 pos, Vector2 target, float contact, float dt);

        /// <summary>The enemy was stunned or knocked back.</summary>
        public virtual void Interrupt(ProtoEnemy e) { }

        public static EnemyMovement Create(MovementKind kind) => kind switch
        {
            MovementKind.Zigzag => new ZigzagMovement(),
            MovementKind.Mole => new MoleMovement(),
            MovementKind.Charger => new ChargerMovement(),
            _ => new StraightMovement(),
        };

        /// <summary>Moves toward target, stopping at the contact distance.</summary>
        protected static Vector2 Approach(Vector2 pos, Vector2 target, float contact, float maxStep)
        {
            Vector2 to = target - pos;
            float dist = to.magnitude;
            if (dist <= contact + 0.01f) return pos;
            return pos + to / dist * Mathf.Min(maxStep, dist - contact);
        }
    }

    /// <summary>Walks straight at the ninja.</summary>
    public class StraightMovement : EnemyMovement
    {
        public override Vector2 Step(ProtoEnemy e, Vector2 pos, Vector2 target, float contact, float dt) =>
            Approach(pos, target, contact, e.Type.speed * dt);
    }

    /// <summary>Weaves left and right on the way in, so it's harder to aim at. Goes straight when close.</summary>
    public class ZigzagMovement : EnemyMovement
    {
        public float weaveSpeed = 3f;
        public float weaveFrequency = 4f; // radians per second
        float phase = Random.Range(0f, Mathf.PI * 2f);

        public override Vector2 Step(ProtoEnemy e, Vector2 pos, Vector2 target, float contact, float dt)
        {
            phase += weaveFrequency * dt;
            Vector2 to = target - pos;
            float dist = to.magnitude;
            float closeness = Mathf.Clamp01((dist - contact) / 1.5f); // 0 next to the ninja
            if (closeness <= 0f) return Approach(pos, target, contact, e.Type.speed * dt);

            Vector2 dir = to / dist;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 next = pos + (dir * e.Type.speed + side * (Mathf.Sin(phase) * weaveSpeed * closeness)) * dt;
            // Never step inside the contact distance.
            return (target - next).magnitude < contact ? Approach(pos, target, contact, e.Type.speed * dt) : next;
        }
    }

    /// <summary>
    /// Digs underground (can't be hit, shown as a moving dirt mound) to a spot next to the ninja, pops up
    /// with a short warning, fights for a while, then digs again and comes up somewhere else.
    /// </summary>
    public class MoleMovement : EnemyMovement
    {
        public float undergroundSpeedMult = 2.5f;
        public float surfaceRadius = 1.6f;
        public float emergeTime = 0.5f;
        public float surfaceTime = 3f;
        public float burrowTime = 0.3f;

        enum State { Underground, Emerging, Surface, Burrowing }
        State state = State.Underground;
        float timer;
        Vector2 surfaceSpot;
        bool hasSpot;

        public override bool CanBeHit => state == State.Surface;
        public override bool CanContactAttack => state == State.Surface;
        public override float MoundScale => state switch
        {
            State.Underground => 0.6f,
            State.Emerging => 0.6f + 0.25f * Mathf.Abs(Mathf.Sin(timer * 30f)), // shaking: about to pop up
            State.Burrowing => 0.6f,
            _ => 0f,
        };

        public override Vector2 Step(ProtoEnemy e, Vector2 pos, Vector2 target, float contact, float dt)
        {
            timer += dt;
            switch (state)
            {
                case State.Underground:
                    if (!hasSpot)
                    {
                        surfaceSpot = target + Random.insideUnitCircle.normalized * surfaceRadius;
                        hasSpot = true;
                    }
                    pos = Vector2.MoveTowards(pos, surfaceSpot, e.Type.speed * undergroundSpeedMult * dt);
                    if ((pos - surfaceSpot).sqrMagnitude < 0.0001f) Enter(State.Emerging);
                    return pos;
                case State.Emerging:
                    if (timer >= emergeTime) Enter(State.Surface);
                    return pos;
                case State.Surface:
                    if (timer >= surfaceTime) Enter(State.Burrowing);
                    return Approach(pos, target, contact, e.Type.speed * dt);
                default: // Burrowing
                    if (timer >= burrowTime)
                    {
                        hasSpot = false;
                        Enter(State.Underground);
                    }
                    return pos;
            }
        }

        void Enter(State s)
        {
            state = s;
            timer = 0f;
        }
    }

    /// <summary>
    /// Walks slowly; when close enough it stops, shows a red line toward the ninja (the warning), then dashes
    /// and hits hard. A stun or knockback during the warning or the dash cancels it.
    /// </summary>
    public class ChargerMovement : EnemyMovement
    {
        public float chargeRange = 3.5f;
        public float windupTime = 0.8f;
        public float dashSpeed = 9f;
        public float dashDamageMult = 1.8f;
        public float restTime = 1.2f;

        enum State { Walk, Windup, Dash, Rest }
        State state;
        float timer;
        Vector2 dashDir;
        float dashTravelled;
        LineRenderer warning;

        public override bool CanContactAttack => state == State.Walk;

        public override void Attach(ProtoEnemy enemy)
        {
            warning = new GameObject("ChargeWarning").AddComponent<LineRenderer>();
            warning.transform.SetParent(enemy.transform, false);
            warning.useWorldSpace = true;
            warning.positionCount = 2;
            warning.sharedMaterial = enemy.Game.SpriteMaterial;
            warning.sortingOrder = 8;
            warning.enabled = false;
        }

        public override Vector2 Step(ProtoEnemy e, Vector2 pos, Vector2 target, float contact, float dt)
        {
            timer += dt;
            float dist = (target - pos).magnitude;
            switch (state)
            {
                case State.Walk:
                    if (dist <= chargeRange && dist > contact + 0.5f)
                    {
                        dashDir = (target - pos) / dist;
                        Enter(State.Windup);
                        return pos;
                    }
                    return Approach(pos, target, contact, e.Type.speed * dt);

                case State.Windup:
                    float k = timer / windupTime;
                    warning.enabled = true;
                    warning.SetPosition(0, pos);
                    warning.SetPosition(1, target);
                    warning.widthMultiplier = 0.05f + 0.1f * k;
                    warning.startColor = warning.endColor = new Color(1f, 0.2f, 0.2f, 0.25f + 0.5f * k);
                    if (timer >= windupTime)
                    {
                        warning.enabled = false;
                        dashTravelled = 0f;
                        Enter(State.Dash);
                    }
                    return pos;

                case State.Dash:
                    float step = dashSpeed * dt;
                    dashTravelled += step;
                    Vector2 next = pos + dashDir * step;
                    if ((target - next).magnitude <= contact)
                    {
                        e.Game.Ninja.TakeContactDamage(e.Type.contactDamage * dashDamageMult);
                        e.Game.Shake(0.2f);
                        Enter(State.Rest);
                        return Approach(pos, target, contact, step);
                    }
                    if (dashTravelled > chargeRange + 1f) Enter(State.Rest);
                    return next;

                default: // Rest
                    if (timer >= restTime) Enter(State.Walk);
                    return pos;
            }
        }

        public override void Interrupt(ProtoEnemy e)
        {
            if (state != State.Windup && state != State.Dash) return;
            warning.enabled = false;
            Enter(State.Rest);
        }

        void Enter(State s)
        {
            state = s;
            timer = 0f;
        }
    }
}
