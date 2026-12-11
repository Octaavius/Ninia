using System;
using System.Collections;
using UnityEngine;

namespace NiniaPrototype
{
    [Serializable]
    public class ProtoEnemyType
    {
        public string name = "Slime";
        public Sprite sprite;
        [Tooltip("Used when there is no sprite.")]
        public Color fallbackColor = Color.green;
        [Tooltip("Multiplies the sprite's colour, so one sprite can make several enemies.")]
        public Color tint = Color.white;
        public MovementKind movement = MovementKind.Straight;
        public float hp = 20f;
        public float speed = 1f;
        public float radius = 0.45f;
        public float contactDamage = 8f;
        public float attackInterval = 1f;
        [Tooltip("Blocks normal strikes. Heavy strikes and throws (the thrown enemy and whatever it hits) break it.")]
        public bool shield;
        public int score = 10;
        [Tooltip("Coins for killing it, kept between runs. Most enemies give none: coins come from clearing waves, " +
                 "the boss and golden runners.")]
        public int coins;
        [Tooltip("How much of a wave's budget this enemy uses (a slime is 1).")]
        public float threat = 1f;
        [Tooltip("Multiplies knockback this enemy takes (bosses take little).")]
        public float knockbackTaken = 1f;
        [Tooltip("Multiplies stun this enemy takes.")]
        public float stunTaken = 1f;
        [Tooltip("Can be thrown (press on it and drag sideways).")]
        public bool throwable = true;
        public float spriteSize = 1.1f;
    }

    /// <summary>
    /// Comes at the ninja from any angle and hits it on contact. How it moves is up to its EnemyMovement
    /// (ProtoMovement.cs): straight, zigzag, mole, charger, boss, or runner (golden: crosses the screen and escapes).
    /// </summary>
    public class ProtoEnemy : MonoBehaviour
    {
        const float KnockDecel = 10f;

        public ProtoEnemyType Type { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        /// <summary>Type's speed and contact damage, scaled for the wave it spawned in.</summary>
        public float Speed { get; private set; }
        public float ContactDamage { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsSwinging { get; private set; }
        public bool HasShield { get; private set; }
        public float Radius => Type.radius;
        /// <summary>False while the enemy can't be hit, e.g. a mole underground.</summary>
        public bool CanBeHit => !IsDead && movement.CanBeHit;
        public ProtoGame Game => game;
        /// <summary>Asleep: doesn't move or attack until the time runs out or it takes damage.</summary>
        public bool IsAsleep => Time.time < sleepUntil;

        ProtoGame game;
        SpriteRenderer body, shieldRenderer, hpBack, hpFill, mound;
        EnemyMovement movement;
        Transform hpFillTransform;
        Vector2 knockVelocity;
        float stunUntil;
        float sleepUntil;
        float nextAttackAt;
        bool inContact;
        float flash;
        Color flashColor = Color.white;

        public void Init(ProtoGame g, ProtoEnemyType type, Vector2 position,
            float hpMultiplier = 1f, float speedMultiplier = 1f, float damageMultiplier = 1f)
        {
            game = g;
            Type = type;
            MaxHp = type.hp * hpMultiplier;
            Speed = type.speed * speedMultiplier;
            ContactDamage = type.contactDamage * damageMultiplier;
            Hp = MaxHp;
            HasShield = type.shield;
            transform.position = position;
            movement = EnemyMovement.Create(type.movement);

            body = CreateSprite("Body", type.sprite != null ? type.sprite : g.CircleSprite, 10);
            float size = Mathf.Max(body.sprite.bounds.size.x, body.sprite.bounds.size.y);
            body.transform.localScale = Vector3.one * (type.spriteSize / size);

            shieldRenderer = CreateSprite("Shield", g.CircleSprite, 9);
            shieldRenderer.color = new Color(0.4f, 0.7f, 1f, 0.45f);
            shieldRenderer.transform.localScale = Vector3.one * (type.radius * 2.8f);
            shieldRenderer.enabled = HasShield;

            float barY = type.spriteSize * 0.5f + 0.2f;
            hpBack = CreateSprite("HpBack", g.WhiteSprite, 12);
            hpBack.color = new Color(0f, 0f, 0f, 0.6f);
            hpBack.transform.localPosition = new Vector3(0f, barY, 0f);
            hpBack.transform.localScale = new Vector3(0.8f, 0.1f, 1f);

            hpFill = CreateSprite("HpFill", g.WhiteSprite, 13);
            hpFill.color = new Color(0.9f, 0.25f, 0.25f);
            hpFillTransform = hpFill.transform;
            hpFillTransform.localPosition = new Vector3(0f, barY, 0f);
            hpFillTransform.localScale = new Vector3(0.8f, 0.1f, 1f);

            mound = CreateSprite("Mound", g.CircleSprite, 9);
            mound.color = new Color(0.45f, 0.3f, 0.18f);
            mound.enabled = false;

            movement.Attach(this);
            UpdateVisuals();
        }

        SpriteRenderer CreateSprite(string objectName, Sprite sprite, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        void Update()
        {
            if (!IsDead && !IsSwinging && game.IsFighting) Move();
            UpdateVisuals();
        }

        void Move()
        {
            float dt = Time.deltaTime;
            Vector2 pos = transform.position;
            Vector2 ninjaPos = game.Ninja.transform.position;

            pos += knockVelocity * dt;
            knockVelocity = Vector2.MoveTowards(knockVelocity, Vector2.zero, KnockDecel * dt);

            Vector2 toNinja = ninjaPos - pos;
            float dist = toNinja.magnitude;
            float contact = Radius + game.Ninja.radius;

            if (Time.time >= stunUntil && !IsAsleep && knockVelocity.sqrMagnitude < 0.01f)
            {
                pos = movement.Step(this, pos, ninjaPos, contact, dt);
                if (movement.HasEscaped)
                {
                    Destroy(gameObject); // left the screen: gone, no score or coins
                    return;
                }
                dist = (ninjaPos - pos).magnitude;
                if (dist > contact + 0.02f || !movement.CanContactAttack)
                {
                    inContact = false;
                }
                else
                {
                    if (!inContact)
                    {
                        inContact = true;
                        nextAttackAt = Time.time + 0.4f; // short wind-up gives the player a chance
                    }
                    if (Time.time >= nextAttackAt)
                    {
                        nextAttackAt = Time.time + Type.attackInterval;
                        game.Ninja.TakeContactDamage(ContactDamage);
                    }
                }
            }
            else
            {
                inContact = false;
                movement.Interrupt(this);
            }

            // Keep enemies from stacking on top of each other (underground moles pass under everyone).
            foreach (ProtoEnemy other in game.Enemies)
            {
                if (!movement.CanBeHit || other == this || other.IsDead || other.IsSwinging || !other.movement.CanBeHit) continue;
                Vector2 diff = pos - (Vector2)other.transform.position;
                float minDist = Radius + other.Radius;
                float d = diff.magnitude;
                if (d > 0.0001f && d < minDist) pos += diff / d * (minDist - d) * 0.5f;
            }

            transform.position = pos;
        }

        void UpdateVisuals()
        {
            float ninjaX = game.Ninja != null ? game.Ninja.transform.position.x : 0f;
            body.flipX = transform.position.x > ninjaX; // creature sprites face right
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 6f);
            Color baseColor = Type.sprite != null ? Type.tint : Type.fallbackColor;
            if (Time.time < stunUntil) baseColor *= new Color(0.75f, 0.75f, 1f);
            if (IsAsleep) baseColor *= new Color(0.55f, 0.5f, 1f, 0.8f);
            body.color = Color.Lerp(baseColor, flashColor, flash);

            float moundScale = movement.MoundScale;
            bool hidden = moundScale > 0f;
            body.enabled = hpBack.enabled = hpFill.enabled = !hidden;
            shieldRenderer.enabled = HasShield && !hidden;
            mound.enabled = hidden;
            if (hidden) mound.transform.localScale = Vector3.one * (moundScale * Radius / 0.45f); // bigger enemy, bigger mound

            float fill = Mathf.Clamp01(Hp / MaxHp);
            hpFillTransform.localScale = new Vector3(0.8f * fill, 0.1f, 1f);
            hpFillTransform.localPosition = new Vector3(-0.4f * (1f - fill), hpFillTransform.localPosition.y, 0f);
        }

        /// <summary>Returns true if the hit killed the enemy.</summary>
        public bool TakeHit(float damage, Vector2 direction, float knockDistance, float stun, bool breaksShield, bool fromThrow)
        {
            if (!CanBeHit) return false;
            Vector2 pos = transform.position;
            knockDistance *= Type.knockbackTaken;
            stun *= Type.stunTaken;

            if (HasShield && !breaksShield && !fromThrow)
            {
                AddKnock(direction, knockDistance * 0.5f);
                Flash(new Color(0.5f, 0.8f, 1f));
                game.FloatText(pos + Vector2.up * 0.6f, "BLOCK", new Color(0.6f, 0.8f, 1f), 20f);
                return false;
            }

            if (HasShield && breaksShield)
            {
                HasShield = false;
                shieldRenderer.enabled = false;
                game.FloatText(pos + Vector2.up * 0.9f, "SHIELD BREAK", new Color(0.6f, 0.8f, 1f), 22f);
            }

            Hp -= damage;
            if (damage > 0f) sleepUntil = 0f; // damage wakes it up
            AddKnock(direction, knockDistance);
            stunUntil = Mathf.Max(stunUntil, Time.time + stun);
            Flash(Color.white);
            game.FloatText(pos + Vector2.up * 0.4f, damage.ToString("0"), Color.white, 20f);

            if (Hp <= 0f)
            {
                Die();
                return true;
            }
            return false;
        }

        /// <summary>Falls asleep for this long (shortened by stunTaken); damage wakes it up.</summary>
        public void Sleep(float duration)
        {
            if (IsDead) return;
            sleepUntil = Mathf.Max(sleepUntil, Time.time + duration * Type.stunTaken);
            game.FloatText((Vector2)transform.position + Vector2.up * 0.6f, "Zzz", new Color(0.75f, 0.7f, 1f), 22f);
        }

        void AddKnock(Vector2 direction, float distance)
        {
            if (distance <= 0f) return;
            // Speed that covers 'distance' while slowing down at KnockDecel.
            knockVelocity += direction.normalized * Mathf.Sqrt(2f * KnockDecel * distance);
        }

        void Flash(Color c)
        {
            flashColor = c;
            flash = 1f;
        }

        void Die()
        {
            IsDead = true;
            game.OnEnemyKilled(this);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (game != null) game.Enemies.Remove(this);
        }

        /// <summary>
        /// Swing around 'center' by 'degrees', then keep flying along the swing direction at 'flingSpeed'
        /// until it slows down. Hits every enemy it touches on the way, at the moment it touches them.
        /// </summary>
        public void Swing(Vector2 center, float degrees, float damage, float duration, float flingSpeed)
        {
            StartCoroutine(SwingRoutine(center, degrees, damage, duration, flingSpeed));
        }

        const float FlingDecel = 14f;

        IEnumerator SwingRoutine(Vector2 center, float degrees, float damage, float duration, float flingSpeed)
        {
            IsSwinging = true;
            knockVelocity = Vector2.zero;
            var alreadyHit = new System.Collections.Generic.HashSet<ProtoEnemy>();

            Vector2 offset = (Vector2)transform.position - center;
            float r = Mathf.Max(offset.magnitude, Radius + game.Ninja.radius + 0.3f);
            Vector2 start = offset.sqrMagnitude > 0.0001f ? offset.normalized * r : Vector2.up * r;

            // Swing at constant speed, so there is no pause between the swing and the fling.
            Vector2 p = transform.position;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                Vector2 next = center + (Vector2)(Quaternion.Euler(0f, 0f, degrees * k) * start);
                Vector2 moveDir = (next - p).sqrMagnitude > 0f ? (next - p).normalized : Vector2.zero;
                p = next;
                transform.position = p;
                HitOthers(p, moveDir, damage, alreadyHit);
                yield return null;
            }

            // Fling: continue along the tangent of the swing.
            Vector2 radial = (p - center).normalized;
            Vector2 tangent = degrees > 0f ? new Vector2(-radial.y, radial.x) : new Vector2(radial.y, -radial.x);
            Vector2 velocity = tangent * flingSpeed;
            while (velocity.magnitude > 0.5f)
            {
                p += velocity * Time.deltaTime;
                velocity = Vector2.MoveTowards(velocity, Vector2.zero, FlingDecel * Time.deltaTime);
                transform.position = p;
                HitOthers(p, tangent, damage, alreadyHit);
                yield return null;
            }

            IsSwinging = false;
            TakeHit(damage * 0.5f, tangent, 0f, 0.6f, true, true); // the landing breaks its own shield too
        }

        void HitOthers(Vector2 p, Vector2 moveDir, float damage, System.Collections.Generic.HashSet<ProtoEnemy> alreadyHit)
        {
            foreach (ProtoEnemy other in game.Enemies.ToArray())
            {
                if (other == this || !other.CanBeHit || alreadyHit.Contains(other)) continue;
                Vector2 diff = (Vector2)other.transform.position - p;
                if (diff.magnitude < Radius + other.Radius + 0.15f)
                {
                    alreadyHit.Add(other);
                    // Knock them along the throw, slightly away from the impact point.
                    Vector2 knockDir = (moveDir + diff.normalized * 0.5f).normalized;
                    other.TakeHit(damage, knockDir, 1.5f, 0.5f, true, true); // a thrown enemy breaks shields
                    game.Shake(0.08f);
                }
            }
        }
    }
}
