using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Reads one finger (or the mouse in the editor) and turns it into strikes. Tap-first:
    ///  - tap (released without moving, before heavyCommitTime) -> Tapped, with the tap's screen position
    ///  - hold still for heavyCommitTime               -> the touch becomes a heavy strike: it charges until
    ///                                                    HeavyReadyTime and aims at the finger (IsAimingHeavy,
    ///                                                    AimDir via AimFromScreen: shown as a preview). Moving
    ///                                                    only re-aims. Release when charged -> Swiped, heavy = true.
    ///                                                    Release before that, or on the ninja: cancelled.
    ///  - swipe in any direction                       -> SwipeStarted, with where the touch began (the ninja
    ///                                                    decides: grab-and-throw an enemy, or a normal strike)
    ///  - after a swipe, change direction without
    ///    lifting the finger                           -> Turned (the ninja decides: throw or another strike).
    ///                                                    Can repeat, so zigzags chain strikes.
    ///  - short flick that never reached swipe length  -> SwipeStarted on release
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
        [Tooltip("Seconds to hold still before the touch turns into a heavy strike. Releasing earlier is a tap.")]
        public float heavyCommitTime = 0.15f;
        [Tooltip("Seconds of charging (from the start of the touch) before the heavy strike can be released, " +
                 "before buffs. (Renamed from heavyHoldTime on purpose, so old scenes pick up the new default.)")]
        public float heavyChargeTime = 0.7f;

        /// <summary>Charge speed multiplier from buffs, set by the ninja.</summary>
        [NonSerialized] public float ChargeSpeed = 1f;
        /// <summary>Seconds from the start of the touch until the heavy strike is ready, with buffs.</summary>
        public float HeavyReadyTime => Mathf.Max(heavyCommitTime, heavyChargeTime / Mathf.Max(0.01f, ChargeSpeed));

        [Header("Tap strike (strike toward where you tap)")]
        public bool tapToStrike = true;

        [Header("Direction change without lifting")]
        [Tooltip("Length of the new part, as a fraction of the screen's short side.")]
        public float minTurnFraction = 0.06f;
        [Tooltip("Smaller direction changes are treated as the same swipe curving.")]
        public float minTurnAngle = 35f;

        /// <summary>Normalized direction (screen space equals world space for this camera) and whether it is heavy.
        /// Only fired for heavy strikes; normal swipes come as SwipeStarted.</summary>
        public event Action<Vector2, bool> Swiped;
        /// <summary>First swipe of a touch: screen position where the touch began, and the normalized direction.</summary>
        public event Action<Vector2, Vector2> SwipeStarted;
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
        /// <summary>Turns a screen position into the heavy strike's direction, or null when it's too close to aim
        /// (on the ninja). Set by the ninja.</summary>
        [NonSerialized] public Func<Vector2, Vector2?> AimFromScreen;

        public bool IsPressed { get; private set; }
        /// <summary>Hold time that counts toward the heavy strike: only while CanCharge allows it.</summary>
        public float ChargeTime { get; private set; }
        /// <summary>Goes up by one with every new touch, so others can tell which touch a swipe came from.</summary>
        public int TouchId { get; private set; }
        /// <summary>The touch has turned into a heavy strike (charging or charged): moving it aims, it never swipes.</summary>
        public bool IsChargingHeavy => IsPressed && heavyCommitted;
        public bool IsHeavyReady => ChargeTime >= HeavyReadyTime;
        /// <summary>A heavy strike is being aimed at AimDir; it fires on release if IsHeavyReady.</summary>
        public bool IsAimingHeavy { get; private set; }
        public Vector2 AimDir { get; private set; }

        Vector2 startPos;
        bool moved;
        bool heavyCommitted;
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
                    heavyCommitted = false;
                    swipeDone = false;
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
                    if (heavyCommitted)
                    {
                        // Heavy strike fires on release once charged; released early or on the ninja: cancelled.
                        if (IsAimingHeavy && IsHeavyReady) Swiped?.Invoke(AimDir, true);
                    }
                    else if (!moved)
                    {
                        if (tapToStrike) Tapped?.Invoke(startPos);
                    }
                    else if (!swipeDone && delta.magnitude >= minFlickFraction * shortSide)
                    {
                        SwipeStarted?.Invoke(startPos, delta.normalized); // short flick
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

            if (heavyCommitted)
            {
                if (CanCharge == null || CanCharge()) ChargeTime += Time.unscaledDeltaTime;
                UpdateAim(pos); // moving the finger only re-aims
                return;
            }

            if (!moved)
            {
                if (delta.magnitude > holdDeadzoneFraction * shortSide)
                {
                    moved = true;
                }
                else
                {
                    if (CanCharge == null || CanCharge()) ChargeTime += Time.unscaledDeltaTime;
                    if (ChargeTime >= heavyCommitTime)
                    {
                        heavyCommitted = true;
                        UpdateAim(pos);
                    }
                    return;
                }
            }

            if (!swipeDone)
            {
                if (delta.magnitude >= minSwipeFraction * shortSide)
                {
                    swipeDone = true;
                    StartSegment(delta.normalized, pos);
                    SwipeStarted?.Invoke(startPos, lastDir);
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

        void UpdateAim(Vector2 pos)
        {
            Vector2? dir = AimFromScreen?.Invoke(pos);
            IsAimingHeavy = dir.HasValue;
            if (dir.HasValue) AimDir = dir.Value;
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
