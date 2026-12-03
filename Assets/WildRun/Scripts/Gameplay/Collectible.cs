using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>A pooled coin or gem.</summary>
    public sealed class Collectible : MonoBehaviour
    {
        public CollectibleKind Kind { get; private set; }
        public bool IsCollected { get; private set; }
        public Transform Visual { get; private set; }

        internal float CollectTimer;
        internal Vector3 CollectStart;

        public void Initialize(CollectibleKind kind, Transform visual)
        {
            Kind = kind;
            Visual = visual;
        }

        internal void Activate(Vector3 position)
        {
            IsCollected = false;
            CollectTimer = 0f;
            transform.position = position;
            Visual.localScale = Vector3.one;
        }

        internal void MarkCollected()
        {
            IsCollected = true;
            CollectTimer = 0f;
            CollectStart = transform.position;
        }
    }
}
