using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Reads one finger (or the mouse in the editor) and turns it into strikes:
    ///  - swipe in any direction                       -> Swiped (normal strike)
    ///  - hold still for heavyHoldTime, then drag      -> aim the heavy strike (IsAimingHeavy, AimDir: shown as a
    ///                                                    preview), release -> Swiped with heavy = true.
    ///                                                    Drag back to the start point and release to cancel.
    ///  - after a swipe, change direction without
    ///    lifting the finger                           -> Turned (the ninja decides: throw or another strike).
    ///                                                    Can repeat, so zigzags chain strikes.
    ///  - quick tap (released without moving)          -> Tapped, with the tap's screen position
    ///  - short flick that never reached swipe length  -> Swiped on release
    ///  - right mouse button (Editor/PC only)          -> Tapped, even when tapToStrike is off
    /// </summary>
    public class ProtoInput : MonoBehaviour
    {
        [Tooltip("Swipe length needed, as a fraction of the screen's short side.")]
        public float minSwipeFraction = 0.06f;
        [Tooltip("A movement this long (fraction of the short side) still counts as a swipe when released early.")]
        public float minFlickFraction = 0.035f;
        [Tooltip("How far the finger may drift while holding, as a fraction of the screen's short side.")]
        public float holdDeadzoneFraction = 0.025f;
        [Tooltip("Seconds to hold still before a swipe becomes a heavy strike.")]
        public float heavyHoldTime = 0.3f;

        [Header("Tap strike (strike toward where you tap)")]
        public bool tapToStrike = true;
        [Tooltip("A press released within this many seconds without moving counts as a tap.")]
        public float maxTapTime = 0.25f;

        [Header("Direction change without lifting")]
        [Tooltip("Length of the new part, as a fraction of the screen's short side.")]
        public float minTurnFraction = 0.06f;
        [Tooltip("Smaller direction changes are treated as the same swipe curving.")]
        public float minTurnAngle = 35f;

        /// <summary>Normalized direction (screen space equals world space for this camera) and whether it is heavy.</summary>
        public event Action<Vector2, bool> Swiped;
        /// <summary>Previous direction and the new one, after the finger changed direction without lifting.</summary>
        public event Action<Vector2, Vector2> Turned;
        /// <summary>Screen position of a quick tap. Fires on release, only when tapToStrike is on.</summary>
        public event Action<Vector2> Tapped;

        /// <summary>Presses that start in this many pixels at the top of the screen belong to the HUD.</summary>
        [NonSerialized] public float IgnoreTopPixels;
        /// <summary>Presses that start in this many pixels at the bottom of the screen belong to the weapon boxes.</summary>
        [NonSerialized] public float IgnoreBottomPixels;

        /// <summary>Asked every frame while the finger holds still; heavy-strike charge only builds while it returns true.</summary>
        [NonSerialized] public Func<bool> CanCharge;

        public bool IsPressed { get; private set; }
        public bool IsHoldingStill => IsPressed && !moved;
        /// <summary>How long the finger has held still (used for taps).</summary>
        public float HoldTime { get; private set; }
        /// <summary>Hold time that counts toward the heavy strike: only while CanCharge allows it.</summary>
        public float ChargeTime { get; private set; }
        public float HeavyCharge01 => heavyHoldTime <= 0f ? 1f : Mathf.Clamp01(ChargeTime / heavyHoldTime);
        /// <summary>Goes up by one with every new touch, so others can tell which touch a swipe came from.</summary>
        public int TouchId { get; private set; }
        /// <summary>A charged heavy strike is being aimed: it fires toward AimDir on release.</summary>
        public bool IsAimingHeavy { get; private set; }
        public Vector2 AimDir { get; private set; }

        Vector2 startPos;
        bool moved;
        bool heavyArmed;
        bool swipeDone;
        Vector2 lastDir;
        Vector2 pivot;      // furthest point along lastDir: where a direction change starts
        float pivotProjection;

        enum Phase { None, Began, Held, Ended }

        void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            // Testing on PC: a left click easily drifts into a swipe, so right-click is always a tap.
            if (Input.touchCount == 0 && Input.GetMouseButtonDown(1))
            {
                Vector2 p = Input.mousePosition;
                if (p.y <= Screen.height - IgnoreTopPixels && p.y >= IgnoreBottomPixels) Tapped?.Invoke(p);
            }
#endif
            switch (ReadPointer(out Vector2 pos))
            {
                case Phase.Began:
                    if (pos.y > Screen.height - IgnoreTopPixels || pos.y < IgnoreBottomPixels) return;
                    IsPressed = true;
                    TouchId++;
                    startPos = pos;
                    moved = false;
                    heavyArmed = false;
                    swipeDone = false;
                    HoldTime = 0f;
                    ChargeTime = 0f;
                    IsAimingHeavy = false;
                    break;
                case Phase.Held:
                    if (IsPressed) Track(pos);
                    break;
                case Phase.Ended:
                    if (!IsPressed) break;
                    Track(pos);
                    float shortSide = Mathf.Min(Screen.width, Screen.height);
                    Vector2 delta = pos - startPos;
                    if (moved && heavyArmed)
                    {
                        if (IsAimingHeavy) Swiped?.Invoke(AimDir, true); // heavy strike fires on release
                    }
                    else if (!moved)
                    {
                        if (tapToStrike && HoldTime <= maxTapTime) Tapped?.Invoke(startPos);
                    }
                    else if (!swipeDone && delta.magnitude >= minFlickFraction * shortSide)
                    {
                        Swiped?.Invoke(delta.normalized, false); // short flick
                    }
                    IsPressed = false;
                    IsAimingHeavy = false;
                    break;
            }
        }

        void Track(Vector2 pos)
        {
            float shortSide = Mathf.Min(Screen.width, Screen.height);
            Vector2 delta = pos - startPos;

            if (!moved)
            {
                if (delta.magnitude > holdDeadzoneFraction * shortSide)
                {
                    moved = true;
                    heavyArmed = ChargeTime >= heavyHoldTime;
                }
                else
                {
                    HoldTime += Time.unscaledDeltaTime;
                    if (CanCharge == null || CanCharge()) ChargeTime += Time.unscaledDeltaTime;
                    return;
                }
            }

            if (heavyArmed)
            {
                // Aiming: no strike yet. Too close to the start point means no direction (release cancels).
                IsAimingHeavy = delta.magnitude >= minFlickFraction * shortSide;
                if (IsAimingHeavy) AimDir = delta.normalized;
                return;
            }

            if (!swipeDone)
            {
                if (delta.magnitude >= minSwipeFraction * shortSide)
                {
                    swipeDone = true;
                    StartSegment(delta.normalized, pos);
                    Swiped?.Invoke(lastDir, false);
                }
                return;
            }

            // While the finger keeps going the same way, move the pivot along with it.
            float projection = Vector2.Dot(pos, lastDir);
            if (projection > pivotProjection)
            {
                pivotProjection = projection;
                pivot = pos;
            }

            Vector2 bend = pos - pivot;
            if (bend.magnitude < minTurnFraction * shortSide) return;
            if (Vector2.Angle(lastDir, bend) < minTurnAngle) return;

            Vector2 previous = lastDir;
            StartSegment(bend.normalized, pos);
            Turned?.Invoke(previous, lastDir);
        }

        void StartSegment(Vector2 dir, Vector2 pos)
        {
            lastDir = dir;
            pivot = pos;
            pivotProjection = Vector2.Dot(pos, dir);
        }

        static Phase ReadPointer(out Vector2 pos)
        {
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                pos = t.position;
                switch (t.phase)
                {
                    case TouchPhase.Began: return Phase.Began;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled: return Phase.Ended;
                    default: return Phase.Held;
                }
            }

            pos = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) return Phase.Began;
            if (Input.GetMouseButtonUp(0)) return Phase.Ended;
            if (Input.GetMouseButton(0)) return Phase.Held;
            return Phase.None;
        }
    }
}
