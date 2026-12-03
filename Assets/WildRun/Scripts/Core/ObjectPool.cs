using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildRun
{
    /// <summary>Minimal allocation-free pool for components whose GameObject is toggled on and off.</summary>
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly Stack<T> _free = new Stack<T>();
        private readonly Func<T> _create;

        public ComponentPool(Func<T> create, int prewarm = 0)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            for (int i = 0; i < prewarm; i++)
            {
                T item = _create();
                item.gameObject.SetActive(false);
                _free.Push(item);
            }
        }

        public int CountFree => _free.Count;
        public int CountCreated { get; private set; }

        public T Get()
        {
            T item = _free.Count > 0 ? _free.Pop() : Create();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            _free.Push(item);
        }

        private T Create()
        {
            CountCreated++;
            return _create();
        }
    }
}
