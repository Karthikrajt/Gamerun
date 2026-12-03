using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>
    /// Builds Jungle Kingdom track segments. Each configuration has the same walkable path and different scenery,
    /// so obstacle generation is independent of which configuration is shown.
    /// </summary>
    public sealed class JungleSegmentBuilder
    {
        public const int ConfigurationCount = 4;
        public static readonly string[] ConfigurationNames = { "Jungle Trail", "Dense Canopy", "River Bank", "Ancient Ruins" };

        private readonly MaterialLibrary _materials;
        private readonly float _pathHalfWidth;
        private int _buildCounter;

        public JungleSegmentBuilder(MaterialLibrary materials, float laneWidth)
        {
            _materials = materials;
            _pathHalfWidth = ObstacleGeometry.PathHalfWidth(laneWidth);
        }

        private Material PathMat => _materials.Lit("Path", Color.white, 0.05f, 0f, ProceduralTextures.Dirt, new Vector2(2f, 8f));
        private Material GrassMat => _materials.Lit("Grass", Color.white, 0.05f, 0f, ProceduralTextures.Grass, new Vector2(4f, 4f));
        private Material BarkMat => _materials.Lit("Bark", Color.white, 0.1f, 0f, ProceduralTextures.Bark, new Vector2(2f, 2f));
        private Material LeafMat => _materials.Lit("Leaves", Color.white, 0.2f, 0f, ProceduralTextures.Leaves);
        private Material DarkLeafMat => _materials.Lit("DarkLeaves", new Color(0.6f, 0.75f, 0.6f), 0.2f, 0f, ProceduralTextures.Leaves);
        private Material RockMat => _materials.Lit("Rock", new Color(0.78f, 0.76f, 0.72f), 0.1f, 0f, ProceduralTextures.Rock);
        private Material RuinMat => _materials.Lit("RuinStone", new Color(0.75f, 0.72f, 0.6f), 0.1f, 0f, ProceduralTextures.Rock);
        private Material MossMat => _materials.Lit("Moss", new Color(0.45f, 0.62f, 0.30f), 0.05f, 0f, ProceduralTextures.Grass);
        private Material WaterMat => _materials.Lit("Water", new Color(0.12f, 0.32f, 0.36f), 0.92f, 0.1f);
        private Material FlowerMat => _materials.Emissive("Flower", new Color(0.95f, 0.3f, 0.45f), new Color(0.25f, 0.05f, 0.08f), 0.3f);

        public TrackSegmentView Build(int configuration, float length, Transform parent)
        {
            var go = new GameObject("Segment_" + ConfigurationNames[configuration]);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TrackSegmentView>();
            view.Initialize(configuration, length);

            var random = new SeededRandom(9173 + configuration * 1000 + _buildCounter++);
            var ground = new MeshComposer();
            var scenery = new MeshComposer();

            BuildGround(ground, length, configuration);
            switch (configuration)
            {
                case 0: BuildTrail(scenery, length, random); break;
                case 1: BuildCanopy(scenery, length, random); break;
                case 2: BuildRiverBank(scenery, ground, length, random); break;
                default: BuildRuins(scenery, length, random); break;
            }

            ground.Build(go.transform, "Ground", castShadows: false);
            scenery.Build(go.transform, "Scenery", castShadows: true);
            go.SetActive(false);
            return view;
        }

        private void BuildGround(MeshComposer c, float length, int configuration)
        {
            float mid = length * 0.5f;
            c.Add(ProceduralMeshes.Cube, PathMat, new Vector3(0f, -0.5f, mid), new Vector3(_pathHalfWidth * 2f, 1f, length));

            float bankWidth = 26f;
            float bankX = _pathHalfWidth + bankWidth * 0.5f;
            c.Add(ProceduralMeshes.Cube, GrassMat, new Vector3(-bankX, -0.42f, mid), new Vector3(bankWidth, 1f, length));
            if (configuration != 2)
            {
                c.Add(ProceduralMeshes.Cube, GrassMat, new Vector3(bankX, -0.42f, mid), new Vector3(bankWidth, 1f, length));
            }

            // Root/stone kerb along both path edges.
            for (float z = 1f; z < length; z += 2.5f)
            {
                c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(-_pathHalfWidth - 0.1f, 0.05f, z), new Vector3(0.7f, 0.35f, 1.6f));
                c.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(_pathHalfWidth + 0.1f, 0.05f, z + 1.2f), new Vector3(0.7f, 0.35f, 1.6f));
            }
        }

        private void AddTree(MeshComposer c, Vector3 basePos, float height, float canopy, IRandom r)
        {
            float trunk = Mathf.Lerp(0.5f, 0.9f, r.Value());
            c.Add(ProceduralMeshes.Cylinder, BarkMat, basePos + new Vector3(0f, height * 0.5f, 0f), Quaternion.Euler(r.Range(-3f, 3f), r.Range(0f, 360f), r.Range(-3f, 3f)), new Vector3(trunk, height * 0.5f, trunk));
            // Buttress roots.
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f + r.Range(0f, 40f);
                Quaternion rot = Quaternion.Euler(0f, a, 0f);
                c.Add(ProceduralMeshes.Cube, BarkMat, basePos + rot * new Vector3(0f, 0.4f, trunk * 0.6f), rot * Quaternion.Euler(35f, 0f, 0f), new Vector3(0.18f, 1.0f, 0.6f));
            }

            Vector3 top = basePos + new Vector3(0f, height, 0f);
            int blobs = 3 + r.Range(0, 3);
            for (int i = 0; i < blobs; i++)
            {
                Vector3 offset = new Vector3(r.Range(-1f, 1f), r.Range(-0.4f, 0.8f), r.Range(-1f, 1f)) * canopy * 0.6f;
                float s = canopy * r.Range(0.7f, 1.1f);
                c.Add(ProceduralMeshes.Sphere, i % 2 == 0 ? LeafMat : DarkLeafMat, top + offset, new Vector3(s, s * 0.7f, s));
            }
        }

        private void AddBush(MeshComposer c, Vector3 pos, float size, IRandom r)
        {
            c.Add(ProceduralMeshes.Sphere, LeafMat, pos + new Vector3(0f, size * 0.35f, 0f), new Vector3(size, size * 0.7f, size));
            c.Add(ProceduralMeshes.Sphere, DarkLeafMat, pos + new Vector3(size * 0.4f, size * 0.25f, r.Range(-0.3f, 0.3f)), new Vector3(size * 0.7f, size * 0.5f, size * 0.7f));
            if (r.Chance(0.35f))
            {
                c.Add(ProceduralMeshes.Sphere, FlowerMat, pos + new Vector3(r.Range(-0.3f, 0.3f), size * 0.7f, r.Range(-0.3f, 0.3f)), Vector3.one * 0.22f);
            }
        }

        private void AddFern(MeshComposer c, Vector3 pos, IRandom r)
        {
            for (int i = 0; i < 5; i++)
            {
                Quaternion rot = Quaternion.Euler(-55f, i * 72f + r.Range(0f, 30f), 0f);
                c.Add(ProceduralMeshes.Sphere, LeafMat, pos + rot * new Vector3(0f, 0f, 0.5f) + Vector3.up * 0.25f, rot, new Vector3(0.35f, 0.08f, 1.2f));
            }
        }

        private float SideX(IRandom r, float near, float far)
        {
            float x = _pathHalfWidth + r.Range(near, far);
            return r.Chance(0.5f) ? -x : x;
        }

        private void BuildTrail(MeshComposer c, float length, IRandom r)
        {
            for (float z = 2f; z < length; z += r.Range(5f, 8f))
            {
                AddTree(c, new Vector3(SideX(r, 3f, 14f), 0f, z), r.Range(7f, 11f), r.Range(3f, 4.5f), r);
            }

            for (float z = 1f; z < length; z += r.Range(2.5f, 4f))
            {
                AddBush(c, new Vector3(SideX(r, 0.9f, 3f), 0f, z), r.Range(0.9f, 1.6f), r);
                if (r.Chance(0.5f)) AddFern(c, new Vector3(SideX(r, 0.8f, 4f), 0f, z + 1f), r);
            }
        }

        private void BuildCanopy(MeshComposer c, float length, IRandom r)
        {
            for (float z = 1f; z < length; z += r.Range(3.5f, 5.5f))
            {
                AddTree(c, new Vector3(-_pathHalfWidth - r.Range(1.5f, 8f), 0f, z), r.Range(9f, 13f), r.Range(3.5f, 5f), r);
                AddTree(c, new Vector3(_pathHalfWidth + r.Range(1.5f, 8f), 0f, z + 2f), r.Range(9f, 13f), r.Range(3.5f, 5f), r);
            }

            // Overhead arch of leaves well above jump height, giving a tunnel feel.
            for (float z = 4f; z < length; z += 10f)
            {
                c.Add(ProceduralMeshes.Cylinder, BarkMat, new Vector3(0f, 8.5f, z), Quaternion.Euler(0f, 0f, 90f + r.Range(-8f, 8f)), new Vector3(0.6f, _pathHalfWidth + 3f, 0.6f));
                for (int i = 0; i < 4; i++)
                {
                    c.Add(ProceduralMeshes.Sphere, DarkLeafMat, new Vector3(r.Range(-_pathHalfWidth, _pathHalfWidth), 9.2f, z + r.Range(-1.5f, 1.5f)), new Vector3(3.2f, 1.4f, 3.2f));
                }

                // Decorative vines hanging well above head height.
                for (int i = 0; i < 4; i++)
                {
                    float x = r.Range(-_pathHalfWidth, _pathHalfWidth);
                    c.Add(ProceduralMeshes.Cylinder, MossMat, new Vector3(x, 7.4f, z), new Vector3(0.06f, 1.1f, 0.06f));
                }
            }

            for (float z = 0.5f; z < length; z += r.Range(1.8f, 3f))
            {
                AddFern(c, new Vector3(SideX(r, 0.8f, 2.5f), 0f, z), r);
            }
        }

        private void BuildRiverBank(MeshComposer scenery, MeshComposer ground, float length, IRandom r)
        {
            float mid = length * 0.5f;
            // River on the right-hand side, a low bank and the far shore.
            ground.Add(ProceduralMeshes.Cube, WaterMat, new Vector3(_pathHalfWidth + 9f, -0.35f, mid), new Vector3(16f, 0.2f, length));
            ground.Add(ProceduralMeshes.Cube, GrassMat, new Vector3(_pathHalfWidth + 0.8f, -0.45f, mid), new Vector3(1.6f, 1f, length));
            ground.Add(ProceduralMeshes.Cube, GrassMat, new Vector3(_pathHalfWidth + 24f, -0.2f, mid), new Vector3(14f, 1f, length));

            for (float z = 2f; z < length; z += r.Range(6f, 9f))
            {
                AddTree(scenery, new Vector3(-_pathHalfWidth - r.Range(3f, 12f), 0f, z), r.Range(8f, 11f), r.Range(3f, 4.5f), r);
                AddTree(scenery, new Vector3(_pathHalfWidth + r.Range(18f, 26f), 0f, z + 3f), r.Range(8f, 12f), r.Range(3.5f, 5f), r);
            }

            for (float z = 1f; z < length; z += r.Range(2f, 3.5f))
            {
                // Reeds and rocks at the water's edge.
                float x = _pathHalfWidth + r.Range(1.2f, 2.2f);
                for (int i = 0; i < 3; i++)
                {
                    scenery.Add(ProceduralMeshes.Cylinder, MossMat, new Vector3(x + r.Range(-0.3f, 0.3f), 0.5f, z + r.Range(-0.4f, 0.4f)), Quaternion.Euler(r.Range(-10f, 10f), 0f, r.Range(-10f, 10f)), new Vector3(0.05f, 0.6f, 0.05f));
                }

                if (r.Chance(0.4f))
                {
                    scenery.Add(ProceduralMeshes.Sphere, RockMat, new Vector3(_pathHalfWidth + r.Range(3f, 12f), -0.2f, z), new Vector3(r.Range(0.8f, 2f), 0.6f, r.Range(0.8f, 2f)));
                }

                AddBush(scenery, new Vector3(-_pathHalfWidth - r.Range(0.9f, 3f), 0f, z), r.Range(0.9f, 1.5f), r);
            }
        }

        private void BuildRuins(MeshComposer c, float length, IRandom r)
        {
            for (float z = 3f; z < length; z += 8f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (_pathHalfWidth + 1.6f);
                    bool broken = r.Chance(0.4f);
                    float h = broken ? r.Range(1.5f, 3f) : r.Range(4.5f, 6f);
                    c.Add(ProceduralMeshes.Cube, RuinMat, new Vector3(x, 0.25f, z), new Vector3(1.6f, 0.5f, 1.6f));
                    c.Add(ProceduralMeshes.Cylinder, RuinMat, new Vector3(x, h * 0.5f + 0.5f, z), new Vector3(1.0f, h * 0.5f, 1.0f));
                    if (!broken)
                    {
                        c.Add(ProceduralMeshes.Cube, RuinMat, new Vector3(x, h + 0.75f, z), new Vector3(1.5f, 0.5f, 1.5f));
                    }
                    else
                    {
                        c.Add(ProceduralMeshes.Cube, RuinMat, new Vector3(x + side * 1.4f, 0.3f, z + 1.2f), Quaternion.Euler(r.Range(0f, 30f), r.Range(0f, 90f), 10f), new Vector3(1.1f, 0.6f, 1.1f));
                    }

                    c.Add(ProceduralMeshes.Sphere, MossMat, new Vector3(x, 0.6f, z), new Vector3(1.7f, 0.4f, 1.7f));
                }
            }

            // Crumbling walls further back.
            for (float z = 0f; z < length; z += r.Range(7f, 11f))
            {
                float x = SideX(r, 5f, 10f);
                c.Add(ProceduralMeshes.Cube, RuinMat, new Vector3(x, 1.2f, z), Quaternion.Euler(0f, r.Range(-10f, 10f), 0f), new Vector3(0.8f, r.Range(1.6f, 3f), r.Range(3f, 6f)));
            }

            for (float z = 2f; z < length; z += r.Range(9f, 13f))
            {
                AddTree(c, new Vector3(SideX(r, 9f, 16f), 0f, z), r.Range(9f, 12f), r.Range(3.5f, 5f), r);
            }

            for (float z = 1f; z < length; z += r.Range(3f, 5f))
            {
                AddFern(c, new Vector3(SideX(r, 0.8f, 3f), 0f, z), r);
            }
        }
    }
}
