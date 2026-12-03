using System.Collections.Generic;
using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>Spawns, spins, animates and recycles coins and gems.</summary>
    public sealed class CollectibleSpawner : MonoBehaviour
    {
        private const float CollectAnimationTime = 0.28f;

        private readonly List<Collectible> _active = new List<Collectible>(128);
        private ComponentPool<Collectible> _coins;
        private ComponentPool<Collectible> _gems;
        private RunnerConfig _config;
        private float _spin;

        public int ActiveCount => _active.Count;
        public IReadOnlyList<Collectible> Active => _active;

        public void Initialize(RunnerConfig config, MaterialLibrary materials)
        {
            _config = config;
            Material gold = materials.Emissive("Coin", new Color(1f, 0.78f, 0.2f), new Color(0.45f, 0.3f, 0.02f), 0.85f, 0.9f);
            Material goldRim = materials.Emissive("CoinRim", new Color(0.85f, 0.55f, 0.1f), new Color(0.3f, 0.15f, 0.0f), 0.8f, 0.9f);
            Material emerald = materials.Emissive("Gem", new Color(0.1f, 0.9f, 0.45f), new Color(0.05f, 0.7f, 0.3f), 0.95f, 0.2f);

            _coins = new ComponentPool<Collectible>(() => Create(CollectibleKind.Coin, gold, goldRim), prewarm: 60);
            _gems = new ComponentPool<Collectible>(() => Create(CollectibleKind.Gem, emerald, emerald), prewarm: 4);
        }

        private Collectible Create(CollectibleKind kind, Material main, Material rim)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);

            var composer = new MeshComposer();
            if (kind == CollectibleKind.Coin)
            {
                composer.Add(ProceduralMeshes.Cylinder, main, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.72f, 0.04f, 0.72f));
                composer.Add(ProceduralMeshes.Cylinder, rim, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.5f, 0.06f, 0.5f));
            }
            else
            {
                composer.Add(ProceduralMeshes.Octahedron, main, Vector3.zero, Quaternion.identity, new Vector3(1.1f, 1.2f, 1.1f));
            }

            composer.Build(visual, kind.ToString(), castShadows: false);

            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.6f;

            var collectible = go.AddComponent<Collectible>();
            collectible.Initialize(kind, visual);
            go.SetActive(false);
            return collectible;
        }

        public void Spawn(List<CollectiblePlacement> placements)
        {
            float laneWidth = _config.motor.laneWidth;
            for (int i = 0; i < placements.Count; i++)
            {
                CollectiblePlacement p = placements[i];
                Collectible c = p.Kind == CollectibleKind.Gem ? _gems.Get() : _coins.Get();
                c.Activate(new Vector3(LaneMath.LaneToX(p.Lane, laneWidth), p.Height, p.Z));
                _active.Add(c);
            }
        }

        /// <summary>Marks a collectible as picked up. Returns false if it was already collected.</summary>
        public bool TryCollect(Collectible collectible)
        {
            if (collectible == null || collectible.IsCollected || !collectible.gameObject.activeSelf)
            {
                return false;
            }

            collectible.MarkCollected();
            return true;
        }

        public void Tick(float deltaTime, Vector3 playerPosition)
        {
            _spin = (_spin + deltaTime * 180f) % 360f;
            Quaternion spin = Quaternion.Euler(0f, _spin, 0f);
            float recycleZ = playerPosition.z - _config.track.recycleBehind;
            Vector3 collectTarget = playerPosition + new Vector3(0f, 2.2f, 1.5f);

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Collectible c = _active[i];
                if (c.IsCollected)
                {
                    c.CollectTimer += deltaTime;
                    float t = Mathf.Clamp01(c.CollectTimer / CollectAnimationTime);
                    // Pop up, then shrink while flying towards the runner.
                    float pop = Mathf.Sin(t * Mathf.PI) * 0.6f;
                    c.transform.position = Vector3.Lerp(c.CollectStart, collectTarget, t * t) + Vector3.up * pop;
                    c.Visual.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.1f, t);
                    c.Visual.localRotation = Quaternion.Euler(0f, _spin * 3f, 0f);
                    if (t >= 1f)
                    {
                        Release(i);
                    }

                    continue;
                }

                if (c.transform.position.z < recycleZ)
                {
                    Release(i);
                    continue;
                }

                c.Visual.localRotation = spin;
            }
        }

        public void ResetSpawner()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Release(i);
            }
        }

        private void Release(int index)
        {
            Collectible c = _active[index];
            _active.RemoveAt(index);
            if (c.Kind == CollectibleKind.Gem) _gems.Release(c);
            else _coins.Release(c);
        }
    }
}
