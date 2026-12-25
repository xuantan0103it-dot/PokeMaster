using UnityEngine;

namespace PokeMaster.Map
{
    /// <summary>Gentle swing for lanterns and other hanging things. One component moves all direct children.</summary>
    public class SwayMotion : MonoBehaviour
    {
        [SerializeField] private float angle = 6f;
        [SerializeField] private float speed = 1.4f;

        private Transform[] _items;
        private Quaternion[] _rest;

        public void Configure(float degrees, float rate)
        {
            angle = degrees;
            speed = rate;
        }

        private void Awake()
        {
            _items = new Transform[transform.childCount];
            _rest = new Quaternion[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i] = transform.GetChild(i);
                _rest[i] = _items[i].localRotation;
            }
        }

        private void Update()
        {
            float t = Time.time * speed;
            for (int i = 0; i < _items.Length; i++)
                if (_items[i] != null)
                    _items[i].localRotation = _rest[i] * Quaternion.Euler(Mathf.Sin(t + i * 0.9f) * angle, 0f, Mathf.Sin(t * 0.8f + i * 1.7f) * angle);
        }
    }
}
