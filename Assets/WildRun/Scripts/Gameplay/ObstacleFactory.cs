using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>
    /// Builds placeholder 3D obstacles from merged primitives. Hitboxes are tuned against the runner's hitbox:
    /// colliders come from <see cref="ObstacleGeometry"/> so the fairness simulation tests use the same numbers.
    /// Replace the visuals with modelled prefabs in Milestone 5 while keeping the same collider sizes.
    /// </summary>
    public sealed class ObstacleFactory
    {
        private readonly MaterialLibrary _materials;
        private readonly float _laneWidth;
        private readonly float _pathHalfWidth;
        private readonly Transform _root;

        public ObstacleFactory(MaterialLibrary materials, float laneWidth, Transform root)
        {
            _materials = materials;
            _laneWidth = laneWidth;
            _pathHalfWidth = ObstacleGeometry.PathHalfWidth(laneWidth);
            _root = root;
        }

        private Material RockMat => _materials.Lit("Rock", new Color(0.78f, 0.76f, 0.72f), 0.1f, 0f, ProceduralTextures.Rock);
        private Material MossMat => _materials.Lit("Moss", new Color(0.45f, 0.62f, 0.30f), 0.05f, 0f, ProceduralTextures.Grass);
        private Material BarkMat => _materials.Lit("Bark", Color.white, 0.1f, 0f, ProceduralTextures.Bark, new Vector2(2f, 2f));
        private Material PlankMat => _materials.Lit("Planks", Color.white, 0.15f, 0f, ProceduralTextures.Planks);
        private Material LeafMat => _materials.Lit("Leaves", Color.white, 0.2f, 0f, ProceduralTextures.Leaves);
        private Material VineMat => _materials.Lit("Vine", new Color(0.20f, 0.36f, 0.12f), 0.2f);
        private Material HoleMat => _materials.Lit("Hole", new Color(0.02f, 0.015f, 0.01f), 0f);
        private Material RopeMat => _materials.Lit("Rope", new Color(0.55f, 0.45f, 0.28f), 0.1f);
        private Material EmberMat => _materials.Emissive("Embers", new Color(0.3f, 0.08f, 0.02f), new Color(2.5f, 0.7f, 0.1f));

        public ObstacleView Create(ObstacleKind kind)
        {
            var go = new GameObject("Obstacle_" + kind);
            go.transform.SetParent(_root, false);
            var view = go.AddComponent<ObstacleView>();
            view.Initialize(kind);
            var composer = new MeshComposer();

            switch (kind)
            {
                case ObstacleKind.Rock: BuildRock(go, composer); break;
                case ObstacleKind.WoodenBarrier: BuildBarrier(go, composer); break;
                case ObstacleKind.Fire: BuildFire(go, composer); break;
                case ObstacleKind.Pit: BuildPit(go, composer); break;
                case ObstacleKind.HangingVines: BuildVines(go, composer); break;
                case ObstacleKind.FallenTree: BuildFallenTree(go, composer); break;
                case ObstacleKind.BrokenBridge: BuildBrokenBridge(go, composer); break;
            }

            Box hitbox = ObstacleGeometry.LocalHitbox(kind, _laneWidth);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(hitbox.CenterX, hitbox.CenterY, hitbox.CenterZ);
            box.size = new Vector3(hitbox.SizeX, hitbox.SizeY, hitbox.SizeZ);

            composer.Build(go.transform, kind.ToString());
            go.SetActive(false);
            return view;
        }

        private void BuildRock(GameObject go, MeshComposer c)
        {
            c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(0f, 1.05f, 0f), Quaternion.Euler(10f, 30f, 5f), new Vector3(2.1f, 2.2f, 1.9f));
            c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(-0.55f, 0.55f, -0.3f), Quaternion.Euler(0f, 60f, 20f), new Vector3(1.2f, 1.1f, 1.1f));
            c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(0.6f, 0.45f, 0.35f), Quaternion.Euler(30f, 10f, 0f), new Vector3(1.0f, 0.9f, 1.0f));
            c.Add(ProceduralMeshes.Sphere, MossMat, new Vector3(0.1f, 2.0f, -0.1f), Quaternion.Euler(0f, 20f, 0f), new Vector3(1.3f, 0.45f, 1.2f));
        }

        private void BuildBarrier(GameObject go, MeshComposer c)
        {
            c.Add(ProceduralMeshes.Cube, BarkMat, new Vector3(-1.0f, 0.55f, 0f), new Vector3(0.22f, 1.1f, 0.22f));
            c.Add(ProceduralMeshes.Cube, BarkMat, new Vector3(1.0f, 0.55f, 0f), new Vector3(0.22f, 1.1f, 0.22f));
            c.Add(ProceduralMeshes.Cube, PlankMat, new Vector3(0f, 0.45f, 0.05f), Quaternion.Euler(0f, 0f, 2f), new Vector3(2.3f, 0.24f, 0.1f));
            c.Add(ProceduralMeshes.Cube, PlankMat, new Vector3(0f, 0.85f, 0.05f), Quaternion.Euler(0f, 0f, -3f), new Vector3(2.3f, 0.24f, 0.1f));
            c.Add(ProceduralMeshes.Cube, PlankMat, new Vector3(0f, 0.62f, 0.12f), Quaternion.Euler(0f, 0f, 28f), new Vector3(2.0f, 0.16f, 0.08f));
        }

        private void BuildFire(GameObject go, MeshComposer c)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 45f;
                c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(0f, 0.18f, 0f), Quaternion.Euler(0f, angle, 90f), new Vector3(0.22f, 0.8f, 0.22f));
            }

            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(Mathf.Cos(a) * 0.85f, 0.1f, Mathf.Sin(a) * 0.6f), new Vector3(0.35f, 0.25f, 0.3f));
            }

            c.Add(ProceduralMeshes.Sphere, EmberMat, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 0.25f, 0.7f));
            CreateFlames(go.transform, new Vector3(0f, 0.2f, 0f), 0.55f);
        }

        private void BuildPit(GameObject go, MeshComposer c)
        {
            c.Add(ProceduralMeshes.Cube, HoleMat, new Vector3(0f, 0.012f, 0f), new Vector3(2.3f, 0.02f, 2.5f));
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(Mathf.Lerp(-1.2f, 1.2f, t), 0.06f, -1.3f), new Vector3(0.4f, 0.18f, 0.3f));
                c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(Mathf.Lerp(-1.2f, 1.2f, t), 0.06f, 1.3f), new Vector3(0.4f, 0.18f, 0.3f));
            }
        }

        private void BuildVines(GameObject go, MeshComposer c)
        {
            float half = _laneWidth * 0.5f;
            c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(0f, 3.4f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.28f, half + 0.3f, 0.28f));
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Lerp(-half + 0.2f, half - 0.2f, i / 6f);
                float bottom = ObstacleGeometry.VinesBottom + (i % 3) * 0.08f;
                float length = 3.4f - bottom;
                c.Add(ProceduralMeshes.Cylinder, VineMat, new Vector3(x, bottom + length * 0.5f, (i % 2) * 0.12f), new Vector3(0.07f, length * 0.5f, 0.07f));
                c.Add(ProceduralMeshes.Sphere, LeafMat, new Vector3(x, bottom + 0.05f, (i % 2) * 0.12f), new Vector3(0.3f, 0.22f, 0.3f));
                c.Add(ProceduralMeshes.Sphere, LeafMat, new Vector3(x + 0.1f, bottom + length * 0.45f, 0f), new Vector3(0.25f, 0.18f, 0.25f));
            }
        }

        private void BuildFallenTree(GameObject go, MeshComposer c)
        {
            float half = _pathHalfWidth + 0.8f;
            c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(0f, 0.5f, 0f), Quaternion.Euler(4f, 0f, 90f), new Vector3(0.95f, half, 0.95f));
            c.Add(ProceduralMeshes.Sphere, BarkMat, new Vector3(half, 0.75f, 0f), new Vector3(1.6f, 1.6f, 1.4f));
            c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(-1.6f, 0.95f, 0.2f), Quaternion.Euler(40f, 0f, 20f), new Vector3(0.18f, 0.5f, 0.18f));
            c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(2.2f, 0.9f, -0.15f), Quaternion.Euler(-35f, 0f, -15f), new Vector3(0.15f, 0.45f, 0.15f));
            c.Add(ProceduralMeshes.Sphere, MossMat, new Vector3(-0.8f, 0.95f, 0f), new Vector3(1.6f, 0.25f, 0.8f));
            c.Add(ProceduralMeshes.Sphere, LeafMat, new Vector3(-half + 0.3f, 1.0f, 0f), new Vector3(1.8f, 1.4f, 1.8f));
        }

        private void BuildBrokenBridge(GameObject go, MeshComposer c)
        {
            float width = _pathHalfWidth * 2f;
            c.Add(ProceduralMeshes.Cube, HoleMat, new Vector3(0f, 0.012f, 0f), new Vector3(width + 1f, 0.02f, 3.2f));
            // Splintered planks on the near and far edges.
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f + 0.4f, width * 0.5f - 0.4f, i / 8f);
                float nearLength = 0.4f + (i * 37 % 5) * 0.12f;
                c.Add(ProceduralMeshes.Cube, PlankMat, new Vector3(x, 0.03f, -1.6f + nearLength * 0.5f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.8f, 0.08f, nearLength));
                float farLength = 0.3f + (i * 53 % 4) * 0.15f;
                c.Add(ProceduralMeshes.Cube, PlankMat, new Vector3(x, 0.03f, 1.6f - farLength * 0.5f), Quaternion.Euler(8f, 0f, 0f), new Vector3(0.8f, 0.08f, farLength));
            }

            // Rope posts at the sides.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (width * 0.5f + 0.5f);
                c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(x, 0.8f, -1.7f), new Vector3(0.22f, 0.8f, 0.22f));
                c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(x, 0.8f, 1.7f), new Vector3(0.22f, 0.8f, 0.22f));
                c.Add(ProceduralMeshes.Cylinder, RopeMat, new Vector3(x, 1.1f, -1.1f), Quaternion.Euler(70f, 0f, 0f), new Vector3(0.05f, 0.6f, 0.05f));
                c.Add(ProceduralMeshes.Cylinder, RopeMat, new Vector3(x, 1.1f, 1.1f), Quaternion.Euler(-70f, 0f, 0f), new Vector3(0.05f, 0.6f, 0.05f));
            }
        }

        private void CreateFlames(Transform parent, Vector3 localPosition, float radius)
        {
            var flames = new GameObject("Flames");
            flames.transform.SetParent(parent, false);
            flames.transform.localPosition = localPosition;
            flames.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = flames.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.95f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.2f), new Color(1f, 0.4f, 0.05f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 38f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = radius;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.05f), 0.6f), new GradientColorKey(new Color(0.4f, 0.1f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var renderer = flames.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _materials.Particle("Flame", ProceduralTextures.SoftDot, Color.white);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = 1f;
            ps.Play();
        }
    }
}
