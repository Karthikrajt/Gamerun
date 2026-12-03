using UnityEngine;

namespace WildRun
{
    /// <summary>
    /// Placeholder Bengal tiger built from primitives with procedural gallop, jump, slide, stumble and crash poses.
    /// It exists so Milestone 1 is playable without imported art; Milestone 5 replaces it with a rigged model.
    /// </summary>
    public sealed class ProceduralTigerVisual : RunnerVisual
    {
        private const float StrideLength = 2.6f;

        private Transform _root;
        private Transform _body;
        private Transform _head;
        private Transform _tailBase;
        private readonly Transform[] _tail = new Transform[4];
        private readonly Transform[] _legs = new Transform[4]; // FL, FR, BL, BR

        private float _phase;
        private float _crouch;      // 0 standing, 1 sliding
        private float _airBlend;    // 0 grounded, 1 airborne
        private float _lean;
        private float _idleTime;
        private readonly System.Collections.Generic.Dictionary<Transform, MeshComposer> _composers =
            new System.Collections.Generic.Dictionary<Transform, MeshComposer>();

        public override void Build(MaterialLibrary materials)
        {
            Material fur = materials.Lit("TigerFur", Color.white, 0.25f, 0f, ProceduralTextures.TigerFur);
            Material cream = materials.Lit("TigerCream", new Color(0.96f, 0.92f, 0.84f), 0.2f);
            Material dark = materials.Lit("TigerDark", new Color(0.05f, 0.04f, 0.04f), 0.6f);
            Material eye = materials.Emissive("TigerEye", new Color(0.95f, 0.75f, 0.2f), new Color(0.3f, 0.2f, 0.02f), 0.9f);
            Material pink = materials.Lit("TigerNose", new Color(0.75f, 0.45f, 0.45f), 0.5f);

            _root = new GameObject("TigerRig").transform;
            _root.SetParent(transform, false);

            _body = Node("Body", _root, new Vector3(0f, 0.95f, 0f));
            Part(_body, ProceduralMeshes.Capsule, fur, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.68f, 0.85f, 0.62f));
            Part(_body, ProceduralMeshes.Sphere, fur, new Vector3(0f, 0.04f, 0.5f), Quaternion.identity, new Vector3(0.74f, 0.72f, 0.78f));
            Part(_body, ProceduralMeshes.Sphere, cream, new Vector3(0f, -0.2f, 0.1f), Quaternion.identity, new Vector3(0.5f, 0.32f, 1.2f));
            Part(_body, ProceduralMeshes.Sphere, fur, new Vector3(0f, 0.02f, -0.55f), Quaternion.identity, new Vector3(0.66f, 0.62f, 0.66f));

            _head = Node("Head", _body, new Vector3(0f, 0.3f, 0.95f));
            Part(_head, ProceduralMeshes.Sphere, fur, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.56f, 0.5f, 0.5f));
            Part(_head, ProceduralMeshes.Sphere, cream, new Vector3(0f, -0.1f, 0.24f), Quaternion.identity, new Vector3(0.36f, 0.24f, 0.3f));
            Part(_head, ProceduralMeshes.Sphere, cream, new Vector3(-0.2f, -0.05f, 0.12f), Quaternion.identity, new Vector3(0.22f, 0.22f, 0.22f));
            Part(_head, ProceduralMeshes.Sphere, cream, new Vector3(0.2f, -0.05f, 0.12f), Quaternion.identity, new Vector3(0.22f, 0.22f, 0.22f));
            Part(_head, ProceduralMeshes.Sphere, pink, new Vector3(0f, -0.02f, 0.38f), Quaternion.identity, new Vector3(0.12f, 0.08f, 0.08f));
            Part(_head, ProceduralMeshes.Sphere, eye, new Vector3(-0.13f, 0.09f, 0.21f), Quaternion.identity, new Vector3(0.09f, 0.07f, 0.06f));
            Part(_head, ProceduralMeshes.Sphere, eye, new Vector3(0.13f, 0.09f, 0.21f), Quaternion.identity, new Vector3(0.09f, 0.07f, 0.06f));
            Part(_head, ProceduralMeshes.Sphere, dark, new Vector3(-0.13f, 0.09f, 0.235f), Quaternion.identity, new Vector3(0.035f, 0.06f, 0.03f));
            Part(_head, ProceduralMeshes.Sphere, dark, new Vector3(0.13f, 0.09f, 0.235f), Quaternion.identity, new Vector3(0.035f, 0.06f, 0.03f));
            Part(_head, ProceduralMeshes.Sphere, fur, new Vector3(-0.2f, 0.25f, -0.02f), Quaternion.identity, new Vector3(0.16f, 0.17f, 0.07f));
            Part(_head, ProceduralMeshes.Sphere, fur, new Vector3(0.2f, 0.25f, -0.02f), Quaternion.identity, new Vector3(0.16f, 0.17f, 0.07f));
            Part(_head, ProceduralMeshes.Sphere, dark, new Vector3(-0.2f, 0.26f, -0.05f), Quaternion.identity, new Vector3(0.1f, 0.1f, 0.03f));
            Part(_head, ProceduralMeshes.Sphere, dark, new Vector3(0.2f, 0.26f, -0.05f), Quaternion.identity, new Vector3(0.1f, 0.1f, 0.03f));

            _legs[0] = Leg("LegFL", new Vector3(-0.22f, -0.12f, 0.5f), fur, cream);
            _legs[1] = Leg("LegFR", new Vector3(0.22f, -0.12f, 0.5f), fur, cream);
            _legs[2] = Leg("LegBL", new Vector3(-0.22f, -0.1f, -0.58f), fur, cream);
            _legs[3] = Leg("LegBR", new Vector3(0.22f, -0.1f, -0.58f), fur, cream);

            _tailBase = Node("Tail", _body, new Vector3(0f, 0.15f, -0.85f));
            Transform parent = _tailBase;
            for (int i = 0; i < _tail.Length; i++)
            {
                _tail[i] = Node("Tail" + i, parent, i == 0 ? Vector3.zero : new Vector3(0f, 0f, -0.24f));
                Material m = i == _tail.Length - 1 ? dark : fur;
                Part(_tail[i], ProceduralMeshes.Capsule, m, new Vector3(0f, 0f, -0.12f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.1f, 0.14f, 0.1f));
                parent = _tail[i];
            }

            foreach (System.Collections.Generic.KeyValuePair<Transform, MeshComposer> pair in _composers)
            {
                pair.Value.Build(pair.Key, pair.Key.name);
            }

            _composers.Clear();
            ResetPose();
        }

        private Transform Leg(string name, Vector3 hip, Material fur, Material paw)
        {
            Transform pivot = Node(name, _body, hip);
            Part(pivot, ProceduralMeshes.Capsule, fur, new Vector3(0f, -0.32f, 0f), Quaternion.identity, new Vector3(0.22f, 0.36f, 0.22f));
            Part(pivot, ProceduralMeshes.Sphere, paw, new Vector3(0f, -0.66f, 0.06f), Quaternion.identity, new Vector3(0.2f, 0.12f, 0.26f));
            return pivot;
        }

        private static Transform Node(string name, Transform parent, Vector3 localPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        private void Part(Transform parent, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            // Parts that move together are merged per animated node: about a dozen draw calls for the whole tiger.
            if (!_composers.TryGetValue(parent, out MeshComposer composer))
            {
                composer = new MeshComposer();
                _composers.Add(parent, composer);
            }

            composer.Add(mesh, material, position, rotation, scale);
        }

        public override void ResetPose()
        {
            _phase = 0f;
            _crouch = 0f;
            _airBlend = 0f;
            _lean = 0f;
            _root.localPosition = Vector3.zero;
            _root.localRotation = Quaternion.identity;
            _body.localPosition = new Vector3(0f, 0.95f, 0f);
            _body.localRotation = Quaternion.identity;
            _head.localRotation = Quaternion.identity;
            foreach (Transform leg in _legs) leg.localRotation = Quaternion.identity;
            foreach (Transform t in _tail) t.localRotation = Quaternion.identity;
        }

        public override void Tick(in RunnerVisualState state, float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-14f * deltaTime);
            _crouch = Mathf.Lerp(_crouch, state.IsSliding ? 1f : 0f, blend);
            _airBlend = Mathf.Lerp(_airBlend, state.IsGrounded ? 0f : 1f, blend);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(-state.LateralVelocity * 1.4f, -18f, 18f), blend);

            switch (state.Pose)
            {
                case RunnerPose.Idle:
                    TickIdle(deltaTime);
                    break;
                case RunnerPose.Running:
                    TickRunning(state, deltaTime);
                    break;
                case RunnerPose.Dead:
                    TickDead(state);
                    break;
            }
        }

        private void TickIdle(float deltaTime)
        {
            _idleTime += deltaTime;
            float breathe = Mathf.Sin(_idleTime * 2.2f);
            _root.localRotation = Quaternion.identity;
            _root.localPosition = Vector3.zero;
            _body.localPosition = new Vector3(0f, 0.92f + breathe * 0.015f, 0f);
            _body.localRotation = Quaternion.Euler(-2f, 0f, 0f);
            _head.localRotation = Quaternion.Euler(Mathf.Sin(_idleTime * 0.7f) * 5f - 4f, Mathf.Sin(_idleTime * 0.45f) * 18f, 0f);
            for (int i = 0; i < _legs.Length; i++) _legs[i].localRotation = Quaternion.identity;
            AnimateTail(_idleTime * 2.5f, 0.6f, 25f);
        }

        private void TickRunning(in RunnerVisualState state, float deltaTime)
        {
            _phase += state.Speed / StrideLength * Mathf.PI * 2f * deltaTime * (state.IsGrounded ? 1f : 0.25f);
            float s = Mathf.Sin(_phase);
            float gallop = 1f - _airBlend;
            float amplitude = Mathf.Lerp(38f, 20f, _crouch) * gallop;

            // Rotary gallop: fore pair and hind pair alternate, with a slight offset between left and right.
            float fl = Mathf.Sin(_phase) * amplitude;
            float fr = Mathf.Sin(_phase + 0.5f) * amplitude;
            float bl = Mathf.Sin(_phase + Mathf.PI) * amplitude;
            float br = Mathf.Sin(_phase + Mathf.PI + 0.5f) * amplitude;

            // Airborne: stretch forelegs forward and hind legs back. Sliding: tuck legs flat.
            float rising = state.VerticalVelocity > 0f ? 1f : 0f;
            float airFront = Mathf.Lerp(30f, -55f, rising) * _airBlend;
            float airBack = Mathf.Lerp(-30f, 55f, rising) * _airBlend;
            float slideFront = -75f * _crouch;
            float slideBack = 75f * _crouch;

            _legs[0].localRotation = Quaternion.Euler(fl + airFront + slideFront, 0f, 0f);
            _legs[1].localRotation = Quaternion.Euler(fr + airFront + slideFront, 0f, 0f);
            _legs[2].localRotation = Quaternion.Euler(bl + airBack + slideBack, 0f, 0f);
            _legs[3].localRotation = Quaternion.Euler(br + airBack + slideBack, 0f, 0f);

            float bob = Mathf.Abs(s) * 0.09f * gallop * (1f - _crouch);
            float bodyHeight = Mathf.Lerp(0.95f, 0.42f, _crouch) + bob;
            float pitch = Mathf.Sin(_phase * 2f) * 3f * gallop;
            pitch += Mathf.Clamp(-state.VerticalVelocity * 1.6f, -14f, 14f) * _airBlend;

            float stumbleWobble = state.StumbleTime > 0f ? Mathf.Sin(state.StumbleTime * 40f) * state.StumbleTime * 30f : 0f;

            _root.localPosition = Vector3.zero;
            _root.localRotation = Quaternion.Euler(0f, -_lean * 0.6f, _lean + stumbleWobble);
            _body.localPosition = new Vector3(0f, bodyHeight, 0f);
            _body.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            _head.localRotation = Quaternion.Euler(-pitch * 0.7f + Mathf.Lerp(0f, -12f, _crouch), 0f, 0f);
            AnimateTail(_phase, 1f, 14f);
        }

        private void TickDead(in RunnerVisualState state)
        {
            float t = state.DeathTime;
            if (state.DeathStyle == DeathStyle.Fall)
            {
                float fall = Mathf.Clamp01(t / 0.9f);
                _root.localPosition = new Vector3(0f, -fall * fall * 4f, 0.6f * fall);
                _root.localRotation = Quaternion.Euler(fall * 70f, 0f, Mathf.Sin(t * 6f) * 10f);
            }
            else
            {
                float k = Mathf.Clamp01(t / 0.45f);
                float eased = 1f - (1f - k) * (1f - k);
                _root.localPosition = new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.4f, -eased * 1.2f);
                _root.localRotation = Quaternion.Euler(-eased * 15f, 0f, eased * 85f);
            }

            for (int i = 0; i < _legs.Length; i++)
            {
                _legs[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 3f + i) * 10f, 0f, 0f);
            }

            AnimateTail(t * 1.5f, Mathf.Max(0f, 1f - t), 20f);
        }

        private void AnimateTail(float phase, float strength, float degrees)
        {
            _tailBase.localRotation = Quaternion.Euler(-25f + _crouch * 20f, 0f, 0f);
            for (int i = 0; i < _tail.Length; i++)
            {
                float yaw = Mathf.Sin(phase - i * 0.7f) * degrees * strength;
                float lift = i == 0 ? 0f : 10f;
                _tail[i].localRotation = Quaternion.Euler(lift, yaw, 0f);
            }
        }
    }
}
