using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Reads one finger (or the mouse in the editor) and turns it into intents. No swipe strikes: you strike by tapping.
    ///  - tap (released before heavyCommitTime)        -> Tapped, with where the touch began. A finger that slid a
    ///                                                    little (or dragged without grabbing) still counts as a tap.
    ///  - hold still for heavyCommitTime               -> the touch becomes a heavy strike: it charges until
    ///                                                    HeavyReadyTime and aims at the finger (IsAimingHeavy,
    ///                                                    AimDir via AimFromScreen: shown as a preview). Moving
    ///                                                    only re-aims. Release when charged -> HeavyReleased.
    ///                                                    Release before that, or on the ninja: cancelled.
    ///  - drag past dragFraction                       -> Dragged, with where the touch began and the drag's
    ///                                                    direction. The ninja grabs and throws an enemy there;
    ///                                                    if there is none, it handles it like a tap.
    ///  - right mouse button (Editor/PC only)          -> Tapped
    /// </summary>
    public class ProtoInput : MonoBehaviour
    {
        [Tooltip("Drag length that counts as a grab-throw, as a fraction of the screen's short side.")]
        public float dragFraction = 0.06f;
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

        /// <summary>Screen position of a tap (where the touch began). Fires on release.</summary>
        public event Action<Vector2> Tapped;
        /// <summary>A charged heavy strike was released: its normalized direction (screen space equals world space).</summary>
        public event Action<Vector2> HeavyReleased;
        /// <summary>The finger dragged: screen position where the touch began, and the normalized drag direction.</summary>
        public event Action<Vector2, Vector2> Dragged;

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
        /// <summary>The touch has turned into a heavy strike (charging or charged): moving it aims, it never drags.</summary>
        public bool IsChargingHeavy => IsPressed && heavyCommitted;
        public bool IsHeavyReady => ChargeTime >= HeavyReadyTime;
        /// <summary>A heavy strike is being aimed at AimDir; it fires on release if IsHeavyReady.</summary>
        public bool IsAimingHeavy { get; private set; }
        public Vector2 AimDir { get; private set; }

        Vector2 startPos;
        bool moved;
        bool heavyCommitted;
        bool dragDone;

        enum Phase { None, Began, Held, Ended }

        void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            // Testing on PC: right-click is always a tap.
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
                    startPos = pos;
                    moved = false;
                    heavyCommitted = false;
                    dragDone = false;
                    ChargeTime = 0f;
                    IsAimingHeavy = false;
                    break;
                case Phase.Held:
                    if (IsPressed) Track(pos);
                    break;
                case Phase.Ended:
                    if (!IsPressed) break;
                    Track(pos);
                    if (heavyCommitted)
                    {
                        // Heavy strike fires on release once charged; released early or on the ninja: cancelled.
                        if (IsAimingHeavy && IsHeavyReady) HeavyReleased?.Invoke(AimDir);
                    }
                    else if (!dragDone)
                    {
                        Tapped?.Invoke(startPos); // a tap, even if the finger slid a little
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

            if (!dragDone && delta.magnitude >= dragFraction * shortSide)
            {
                dragDone = true;
                Dragged?.Invoke(startPos, delta.normalized);
            }
        }

        void UpdateAim(Vector2 pos)
        {
            Vector2? dir = AimFromScreen?.Invoke(pos);
            IsAimingHeavy = dir.HasValue;
            if (dir.HasValue) AimDir = dir.Value;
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
