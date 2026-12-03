using UnityEngine;

namespace WildRun
{
    /// <summary>
    /// Third-person chase camera: smooth follow, partial lateral/vertical tracking, speed-based field of view and
    /// trauma-based shake. In showcase mode it frames the tiger from the front for the menu.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        private CameraSettings _settings;
        private Transform _target;
        private UnityEngine.Camera _camera;
        private Vector3 _smoothedFocus;
        private float _trauma;
        private float _showcase;
        private float _showcaseTarget;
        private float _speed01;
        private float _time;

        public UnityEngine.Camera Camera => _camera;
        public float Trauma => _trauma;

        public static FollowCamera Create(CameraSettings settings, Transform target, Transform parent)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = EnvironmentSetup.FogColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 170f;
            cam.fieldOfView = settings.baseFieldOfView;
            go.AddComponent<AudioListener>();
            var follow = go.AddComponent<FollowCamera>();
            follow._camera = cam;
            follow._settings = settings;
            follow._target = target;
            follow.Snap();
            return follow;
        }

        public void SetShowcase(bool showcase, bool instant = false)
        {
            _showcaseTarget = showcase ? 1f : 0f;
            if (instant) _showcase = _showcaseTarget;
        }

        /// <param name="speed01">0 at start speed, 1 at max speed.</param>
        public void SetSpeedFactor(float speed01)
        {
            _speed01 = Mathf.Clamp01(speed01);
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void Snap()
        {
            if (_target == null) return;
            _smoothedFocus = FocusPoint();
            _trauma = 0f;
            _showcase = _showcaseTarget;
            Place(1f);
        }

        private Vector3 FocusPoint()
        {
            Vector3 p = _target.position;
            return new Vector3(p.x * _settings.lateralFollow, p.y * _settings.verticalFollow, p.z);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            float dt = Time.unscaledDeltaTime;
            _time += dt;

            float paused = Time.timeScale <= 0f ? 0f : 1f;
            float follow = 1f - Mathf.Exp(-_settings.followSharpness * dt * paused);
            Vector3 focus = FocusPoint();
            // Forward motion is tracked exactly to avoid lag at high speed; sideways/vertical motion is smoothed.
            _smoothedFocus = new Vector3(
                Mathf.Lerp(_smoothedFocus.x, focus.x, follow),
                Mathf.Lerp(_smoothedFocus.y, focus.y, follow),
                focus.z);

            _showcase = Mathf.MoveTowards(_showcase, _showcaseTarget, dt * 1.2f);
            _trauma = Mathf.Max(0f, _trauma - _settings.traumaDecay * dt * paused);
            Place(dt);
        }

        private void Place(float dt)
        {
            float distance = _settings.distance * (1f + _speed01 * 0.08f);
            Vector3 chasePos = _smoothedFocus + new Vector3(0f, _settings.height, -distance);
            Vector3 chaseLook = _smoothedFocus + new Vector3(0f, _settings.lookHeight, _settings.lookAhead);

            Vector3 tigerPos = _target.position;
            float orbit = Mathf.Sin(_time * 0.25f) * 0.6f;
            Vector3 showPos = tigerPos + new Vector3(2.6f + orbit, 1.7f, 4.6f);
            Vector3 showLook = tigerPos + new Vector3(0.6f, 0.9f, 0f);

            float s = Mathf.SmoothStep(0f, 1f, _showcase);
            Vector3 position = Vector3.Lerp(chasePos, showPos, s);
            Vector3 look = Vector3.Lerp(chaseLook, showLook, s);

            if (_trauma > 0f)
            {
                float shake = _trauma * _trauma * _settings.shakeMagnitude;
                float t = _time * _settings.shakeFrequency;
                position += new Vector3(
                    (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * shake,
                    (Mathf.PerlinNoise(0.2f, t) - 0.5f) * 2f * shake,
                    0f);
            }

            transform.position = position;
            transform.rotation = Quaternion.LookRotation(look - position, Vector3.up);
            float fov = Mathf.Lerp(_settings.baseFieldOfView, _settings.maxSpeedFieldOfView, _speed01);
            _camera.fieldOfView = Mathf.Lerp(fov, 45f, s);
        }
    }
}
