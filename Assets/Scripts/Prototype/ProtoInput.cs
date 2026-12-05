using System;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Reads one finger (or the mouse in the editor) and turns it into strikes:
    ///  - swipe in any direction                      -> normal strike
    ///  - hold still for heavyHoldTime, then swipe    -> heavy strike
    /// </summary>
    public class ProtoInput : MonoBehaviour
    {
        [Tooltip("Swipe length needed, as a fraction of the screen's short side.")]
        public float minSwipeFraction = 0.06f;
        [Tooltip("How far the finger may drift while holding, as a fraction of the screen's short side.")]
        public float holdDeadzoneFraction = 0.025f;
        [Tooltip("Seconds to hold still before a swipe becomes a heavy strike.")]
        public float heavyHoldTime = 0.3f;

        /// <summary>Normalized direction (screen space equals world space for this camera) and whether it is heavy.</summary>
        public event Action<Vector2, bool> Swiped;

        /// <summary>Presses that start in this many pixels at the top of the screen belong to the HUD.</summary>
        [NonSerialized] public float IgnoreTopPixels;

        public bool IsPressed { get; private set; }
        public bool IsHoldingStill => IsPressed && !moved;
        public float HoldTime { get; private set; }
        public float HeavyCharge01 => heavyHoldTime <= 0f ? 1f : Mathf.Clamp01(HoldTime / heavyHoldTime);

        Vector2 startPos;
        bool moved;
        bool heavyArmed;
        bool swipeDone;

        enum Phase { None, Began, Held, Ended }

        void Update()
        {
            switch (ReadPointer(out Vector2 pos))
            {
                case Phase.Began:
                    if (pos.y > Screen.height - IgnoreTopPixels) return;
                    IsPressed = true;
                    startPos = pos;
                    moved = false;
                    heavyArmed = false;
                    swipeDone = false;
                    HoldTime = 0f;
                    break;
                case Phase.Held:
                    if (IsPressed) Track(pos);
                    break;
                case Phase.Ended:
                    if (IsPressed) Track(pos);
                    IsPressed = false;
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
                    heavyArmed = HoldTime >= heavyHoldTime;
                }
                else
                {
                    HoldTime += Time.unscaledDeltaTime;
                    return;
                }
            }

            if (!swipeDone && delta.magnitude >= minSwipeFraction * shortSide)
            {
                swipeDone = true;
                Swiped?.Invoke(delta.normalized, heavyArmed);
            }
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
