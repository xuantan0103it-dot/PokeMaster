using UnityEngine;

namespace PokeMaster.Map
{
    /// <summary>Lion dance: the head bobs and shakes, the cloth follows in a wave, the dancers step in time.</summary>
    public class LionDance : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform jaw;
        [SerializeField] private Transform tail;
        [SerializeField] private Transform[] body;
        [SerializeField] private Transform[] legs;
        [SerializeField] private float tempo = 1.6f;
        [SerializeField] private float phase;

        private Vector3 _headPos;
        private Vector3[] _bodyPos;
        private Vector3[] _legPos;

        public void Configure(Transform headPart, Transform jawPart, Transform tailPart, Transform[] bodyParts, Transform[] legParts, float startPhase)
        {
            head = headPart;
            jaw = jawPart;
            tail = tailPart;
            body = bodyParts;
            legs = legParts;
            phase = startPhase;
        }

        private void Awake()
        {
            _headPos = head.localPosition;
            _bodyPos = System.Array.ConvertAll(body, b => b.localPosition);
            _legPos = System.Array.ConvertAll(legs, l => l.localPosition);
        }

        private void Update()
        {
            float t = Time.time * tempo * Mathf.PI + phase;
            // Every few bars the lion rears up and shakes its head
            float rear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.9f, Mathf.Sin(Time.time * 0.8f + phase)));

            head.localPosition = _headPos + new Vector3(Mathf.Sin(t * 0.5f) * 0.12f, Mathf.Abs(Mathf.Sin(t)) * 0.16f + rear * 0.45f, 0f);
            head.localRotation = Quaternion.Euler(Mathf.Sin(t) * 8f - rear * 16f, Mathf.Sin(t * 0.5f) * 20f + rear * Mathf.Sin(t * 3f) * 9f, Mathf.Sin(t * 0.5f + 0.7f) * 9f);
            if (jaw != null) jaw.localRotation = Quaternion.Euler(12f + 12f * Mathf.Sin(t * 2f), 0f, 0f);
            if (tail != null) tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.5f) * 32f, 0f);
            for (int i = 0; i < body.Length; i++)
            {
                float lag = t - (i + 1) * 0.55f, fade = 1f - (i + 1f) / body.Length;
                body[i].localPosition = _bodyPos[i] + new Vector3(Mathf.Sin(lag * 0.5f) * 0.10f, Mathf.Abs(Mathf.Sin(lag)) * 0.10f + rear * 0.32f * fade, 0f);
                body[i].localRotation = Quaternion.Euler(-rear * 9f, Mathf.Sin(lag * 0.5f) * 5f, 0f);
            }
            for (int i = 0; i < legs.Length; i++)
                legs[i].localPosition = _legPos[i] + Vector3.up * (Mathf.Max(0f, Mathf.Sin(t + (i % 2) * Mathf.PI)) * 0.20f);
        }
    }
}
