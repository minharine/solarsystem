using UnityEngine;
using UnityEngine.InputSystem;

namespace SolarSystem
{
    /// <summary>Drag to orbit, wheel to zoom, click a body to travel to it.</summary>
    [RequireComponent(typeof(Camera))]
    public class OrbitCamera : MonoBehaviour
    {
        public SolarSystemSim Sim;
        public SolarHud Hud;
        public float OverviewDistance = 125;

        public Body Target { get; private set; } // null = whole system
        public Camera Cam { get; private set; }

        float _yaw = -25, _pitch = 32, _dist, _yawGoal = -25, _pitchGoal = 32, _distGoal;
        float _lastLongitude;
        Vector3 _pivotOffset;  // decays to zero while travelling to a new target
        Vector3 _pivot;
        Vector2 _pressPos;
        bool _dragging;

        void Awake()
        {
            Cam = GetComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.Skybox;
            Cam.fieldOfView = 45;
            Cam.nearClipPlane = 0.02f;
            Cam.farClipPlane = 3000;
            _distGoal = OverviewDistance;
            _dist = OverviewDistance * 1.6f; // gentle push-in on start
        }

        public void Select(Body b)
        {
            Target = b;
            _pivotOffset = _pivot - TargetPosition;
            if (b == null) { _distGoal = OverviewDistance; _pitchGoal = 32; return; }

            _distGoal = b.Radius * (b == Sim.Sun ? 6 : b.Info != null && b.Info.Ring.y > 0 ? 9 : 5.5f);
            _pitchGoal = 14;
            _lastLongitude = Longitude();
            // Come in from the sunlit side, slightly off-axis so the terminator shows.
            if (b != Sim.Sun) _yawGoal = _yaw + Mathf.DeltaAngle(_yaw, 90 - _lastLongitude - 50);
        }

        Vector3 TargetPosition => Target != null ? Target.Position : Vector3.zero;

        float Longitude()
        {
            var p = TargetPosition;
            return Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
        }

        void LateUpdate()
        {
            ReadInput();

            // Turn with the planet around the Sun so its lit side stays in view.
            if (Target != null && Target != Sim.Sun)
            {
                float lon = Longitude(), d = Mathf.DeltaAngle(_lastLongitude, lon);
                _yaw -= d; _yawGoal -= d; _lastLongitude = lon;
            }

            float dt = Time.unscaledDeltaTime, k = 1 - Mathf.Exp(-dt * 5), travel = Mathf.Exp(-dt * 3.2f);
            if (Target != null) _distGoal = Mathf.Max(_distGoal, Target.Radius * 1.5f);
            _yaw = Mathf.Lerp(_yaw, _yawGoal, k);
            _pitch = Mathf.Lerp(_pitch, _pitchGoal, k);
            _dist = Mathf.Exp(Mathf.Lerp(Mathf.Log(_dist), Mathf.Log(_distGoal), 1 - Mathf.Exp(-dt * 3.5f)));
            _pivotOffset *= travel;
            if (_pivotOffset.sqrMagnitude < 1e-8f) _pivotOffset = Vector3.zero;
            _pivot = TargetPosition + _pivotOffset;

            var rot = Quaternion.Euler(_pitch, _yaw, 0);
            transform.SetPositionAndRotation(_pivot - rot * Vector3.forward * _dist, rot);

            foreach (var b in Sim.Bodies)
                if (b.Parent != null) b.LineRenderer.enabled = Sim.ShowOrbits && Hud.MoonVisible(b);
        }

        void ReadInput()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var pos = mouse.position.ReadValue();
                bool overUi = Hud && Hud.IsOverUi(pos);
                bool pressed = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                if (pressed && !overUi) { _dragging = true; _pressPos = pos; }
                if (_dragging)
                {
                    var d = mouse.delta.ReadValue() * (400f / Mathf.Max(Screen.height, 1));
                    _yawGoal += d.x * 0.55f;
                    _pitchGoal = Mathf.Clamp(_pitchGoal - d.y * 0.55f, -89, 89);
                    if (mouse.leftButton.wasReleasedThisFrame && (pos - _pressPos).magnitude < 5)
                    {
                        var hit = Pick(pos);
                        if (hit != null) Select(hit);
                    }
                    if (!mouse.leftButton.isPressed && !mouse.rightButton.isPressed) _dragging = false;
                }
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0 && !overUi)
                    _distGoal = Mathf.Clamp(_distGoal * Mathf.Exp(-Mathf.Sign(wheel) * 0.18f), Target != null ? Target.Radius * 1.5f : 2, 900);
            }

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) Sim.Paused = !Sim.Paused;
            if (kb.escapeKey.wasPressedThisFrame) Select(null);
            if (kb.hKey.wasPressedThisFrame && Hud) Hud.Visible = !Hud.Visible;
            if (kb.oKey.wasPressedThisFrame) Sim.ShowOrbits = !Sim.ShowOrbits;
            if (kb.rightArrowKey.wasPressedThisFrame) Sim.SpeedIndex = Mathf.Min(Sim.SpeedIndex + 1, SolarSystemSim.Speeds.Length - 1);
            if (kb.leftArrowKey.wasPressedThisFrame) Sim.SpeedIndex = Mathf.Max(Sim.SpeedIndex - 1, 0);
            if (kb.digit0Key.wasPressedThisFrame) Select(Sim.Sun);
            for (int i = 0; i < 9; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) Select(Sim.Bodies.Find(b => b.Info == BodyCatalog.Planets[i]));
        }

        Body Pick(Vector2 screen)
        {
            Body best = null; float bestScore = 1;
            float pxPerUnit = Screen.height / (2 * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            foreach (var b in Sim.Bodies)
            {
                var s = Cam.WorldToScreenPoint(b.Position);
                if (s.z <= 0 || b.Parent != null && !Hud.MoonVisible(b)) continue;
                float reach = Mathf.Max(b.Radius * pxPerUnit / s.z, 16);
                float score = Vector2.Distance(screen, s) / reach;
                if (score < bestScore) { bestScore = score; best = b; }
            }
            return best;
        }
    }
}
