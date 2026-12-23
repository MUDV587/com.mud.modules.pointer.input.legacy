using UnityEngine;

namespace MUD.Modules.Pointer.Input.Legacy
{
    public sealed class LegacySelectionBoxInputSource : IPointerSource
    {
        public int MouseButton { get; set; } = 0;
        public bool AllowTouch { get; set; } = true;
        public bool CancelOnEscape { get; set; } = true;
        public bool CancelOnRightMouseButton { get; set; } = true;

        private int _activeTouchId = int.MinValue;
        private Vector2 _lastMouse;
        private bool _hasLastMouse;

        private static PointerModifiers CurrentModifiers()
        {
            var m = PointerModifiers.None;
            if (UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift)) m |= PointerModifiers.Shift;
            if (UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)) m |= PointerModifiers.Ctrl;
            if (UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt)) m |= PointerModifiers.Alt;
            return m;
        }

        public bool TryGetPointer(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;

            if (CancelOnEscape && UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                pointer = new PointerSnapshot
                {
                    IsPresent = true,
                    CancelRequested = true,
                    DeviceType = PointerDeviceType.Unknown,
                    PointerId = -1,
                };
                return true;
            }

            if (CancelOnRightMouseButton && UnityEngine.Input.GetMouseButtonDown(1))
            {
                pointer = new PointerSnapshot
                {
                    IsPresent = true,
                    CancelRequested = true,
                    DeviceType = PointerDeviceType.Mouse,
                    PointerId = -1,
                };
                return true;
            }

            // Prefer touch when present (mobile/tablet). Fall back to mouse.
            if (AllowTouch && UnityEngine.Input.touchCount > 0)
            {
                if (TryGetTouch(out pointer)) return true;
            }

            if (UnityEngine.Input.mousePresent || UnityEngine.Input.GetMouseButton(MouseButton) || UnityEngine.Input.GetMouseButtonUp(MouseButton) || UnityEngine.Input.GetMouseButtonDown(MouseButton))
            {
                var mouse = (Vector2)UnityEngine.Input.mousePosition;
                var delta = _hasLastMouse ? mouse - _lastMouse : Vector2.zero;
                _lastMouse = mouse;
                _hasLastMouse = true;
                pointer = new PointerSnapshot
                {
                    PointerId = -1,
                    ScreenPosition = mouse,
                    Delta = delta,
                    ScrollDelta = UnityEngine.Input.mouseScrollDelta,
                    IsPresent = true,
                    Button = PointerButton.Primary,
                    IsDown = UnityEngine.Input.GetMouseButtonDown(MouseButton),
                    IsHeld = UnityEngine.Input.GetMouseButton(MouseButton),
                    IsUp = UnityEngine.Input.GetMouseButtonUp(MouseButton),
                    DeviceType = PointerDeviceType.Mouse,
                    Modifiers = CurrentModifiers(),
                };
                return true;
            }

            return false;
        }

        private bool TryGetTouch(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;
            if (UnityEngine.Input.touchCount <= 0) return false;

            // Track active finger if any; otherwise pick first began/finger.
            Touch touch = default;
            bool found = false;
            if (_activeTouchId != int.MinValue)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    var t = UnityEngine.Input.GetTouch(i);
                    if (t.fingerId == _activeTouchId) { touch = t; found = true; break; }
                }
            }

            if (!found)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    var t = UnityEngine.Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began) { touch = t; found = true; break; }
                }
                if (!found)
                {
                    touch = UnityEngine.Input.GetTouch(0);
                    found = true;
                }
            }

            if (!found) return false;

            if (touch.phase == TouchPhase.Began)
                _activeTouchId = touch.fingerId;

            bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
            pointer = new PointerSnapshot
            {
                PointerId = touch.fingerId,
                ScreenPosition = touch.position,
                Delta = touch.deltaPosition,
                IsPresent = true,
                Button = PointerButton.Primary,
                IsDown = touch.phase == TouchPhase.Began,
                IsHeld = touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary || touch.phase == TouchPhase.Began,
                IsUp = ended,
                CancelRequested = touch.phase == TouchPhase.Canceled,
                DeviceType = PointerDeviceType.Touch,
                Modifiers = CurrentModifiers(),
                Pressure = touch.pressure,
            };

            if (ended)
                _activeTouchId = int.MinValue;

            return true;
        }
    }
}
