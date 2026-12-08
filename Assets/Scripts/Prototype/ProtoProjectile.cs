using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// A shot from a ranged weapon. Flies in a straight line at the weapon's speed, so moving targets need
    /// leading. Hits up to the weapon's maxTargets enemies (0 = every enemy in its path) until it reaches the
    /// weapon's range, then disappears. Enemies that can't be hit (moles underground, thrown ones) are flown over.
    /// </summary>
    public class ProtoProjectile : MonoBehaviour
    {
        const float TrailLength = 0.6f;

        ProtoGame game;
        StrikeShape weapon;
        Vector2 dir;
        float damage, maxDistance, travelled;
        int hitsLeft; // 0 = unlimited
        readonly HashSet<ProtoEnemy> alreadyHit = new();
        LineRenderer line;

        public static void Fire(ProtoGame g, Vector2 origin, Vector2 dir, StrikeShape weapon, float damage, float range)
        {
            var go = new GameObject($"Shot ({weapon.name})");
            go.transform.position = origin;
            var p = go.AddComponent<ProtoProjectile>();
            p.game = g;
            p.weapon = weapon;
            p.dir = dir.normalized;
            p.damage = damage;
            p.maxDistance = range;
            p.hitsLeft = weapon.maxTargets;

            p.line = go.AddComponent<LineRenderer>();
            p.line.useWorldSpace = true;
            p.line.positionCount = 2;
            p.line.sharedMaterial = g.SpriteMaterial;
            p.line.sortingOrder = 18;
            p.line.widthMultiplier = weapon.projectileRadius * 2f;
            p.line.startColor = new Color(weapon.color.r, weapon.color.g, weapon.color.b, 0.1f);
            p.line.endColor = weapon.color;
            p.line.numCapVertices = 4;
            p.UpdateLine();
        }

        void Update()
        {
            if (game.IsOver)
            {
                Destroy(gameObject);
                return;
            }

            float step = weapon.projectileSpeed * Time.deltaTime;
            Vector2 pos = (Vector2)transform.position + dir * step;
            travelled += step;
            transform.position = pos;
            UpdateLine();

            foreach (ProtoEnemy e in game.Enemies.ToArray())
            {
                if (e == null || !e.CanBeHit || e.IsSwinging || alreadyHit.Contains(e)) continue;
                if (Vector2.Distance(pos, e.transform.position) > e.Radius + weapon.projectileRadius) continue;
                alreadyHit.Add(e);
                Hit(e);
                if (weapon.maxTargets > 0 && --hitsLeft <= 0)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            if (travelled >= maxDistance) Destroy(gameObject);
        }

        void Hit(ProtoEnemy e)
        {
            if (damage > 0f) e.TakeHit(damage, dir, 0.3f, 0f, weapon.breaksShield, false);
            if (e.IsDead) return;
            if (weapon.effect == ShotEffect.Sleep) e.Sleep(weapon.effectDuration);
            game.Shake(0.05f);
        }

        void UpdateLine()
        {
            Vector2 pos = transform.position;
            line.SetPosition(0, pos - dir * Mathf.Min(TrailLength, travelled + 0.01f));
            line.SetPosition(1, pos);
        }
    }
}
