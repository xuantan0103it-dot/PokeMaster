using System.Collections;
using System.Collections.Generic;
using PokeMaster.UI;
using UnityEngine;

namespace PokeMaster.Battle
{
    /// <summary>The battlefield: floor, backdrop, up to six Pokémon and the light effects, drawn into a texture.</summary>
    public class BattleStage : MonoBehaviour
    {
        public class Body
        {
            public Transform root;
            public Vector3 home, offset;
            public float yaw, scale = 1f, height = 1.8f, grey;
            public GameObject model;
        }

        private const int Layer = 30;
        private static int _made;
        private readonly Vector3 Origin = new Vector3(320f + 120f * (_made++ % 5), -120f, 0f);
        private static readonly Vector3[] Places = { new Vector3(-2.1f, 0f, 0.3f), new Vector3(-3.9f, 0f, 2.3f), new Vector3(-4.2f, 0f, -1.5f) };
        // The original region pictures are painted from above, so they make good battlegrounds; 0 is the stadium
        private static readonly string[] Fields = { null, "983756486", "1412690115", "345342588", "1329993540", "3536767293", "2634412539", "3681633581", "3712589288" };
        public static int FieldCount => Fields.Length;

        public RenderTexture Texture { get; private set; }
        public float Speed = 1f;
        public readonly Dictionary<BattleUnit, Body> bodies = new Dictionary<BattleUnit, Body>();
        private Transform _root;
        private Camera _cam;
        private float _shake;
        private bool _show;
        private readonly List<Transform> _rays = new List<Transform>();
        private readonly List<Object> _owned = new List<Object>();
        private Texture2D _orb, _ring, _star;

        /// <summary>A battlefield, or with a negative number the golden stage a new Pokémon is shown on.</summary>
        public void Setup(int field)
        {
            _show = field < 0;
            _root = new GameObject("BattleStage").transform;
            _root.position = Origin;
            var cam = new GameObject("BattleCamera");
            cam.transform.SetParent(_root, false);
            _cam = cam.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.05f, 0.08f, 0.16f);
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 60f;
            _cam.cullingMask = 1 << Layer;
            Light("Key", new Vector3(38f, -28f, 0f), new Color(1f, 0.98f, 0.93f), 1.3f);
            Light("Rim", new Vector3(20f, 150f, 0f), new Color(0.6f, 0.8f, 1f), 0.7f);
            _orb = Resources.Load<Texture2D>("GameData/ProfileStage/stage_core_orb");
            _ring = Resources.Load<Texture2D>("GameData/ProfileStage/stage_ring_glow");
            _star = Resources.Load<Texture2D>("GameData/Activities/VFX/act_vfx_star") ?? _orb;

            if (_show)
            {
                _cam.backgroundColor = new Color(0.10f, 0.04f, 0.01f);
                var rays = Resources.Load<Texture2D>("GameData/MainHUD_Ref/hud_fx_sunburst") ?? _orb;
                for (int i = 0; i < 3; i++)
                {
                    var q = Quad("Rays", new Vector3(0f, 1.5f, 4f + i * 0.1f), Vector3.one * (i == 2 ? 15f : 13f), Quaternion.identity);
                    var m = Glow(i == 2 ? SoftLight() : rays, i == 0 ? new Color(1f, 0.55f, 0.12f, 0.55f) : i == 1 ? new Color(0.25f, 0.75f, 1f, 0.22f) : new Color(1f, 0.66f, 0.22f, 0.75f));
                    m.renderQueue = 1900;
                    q.GetComponent<Renderer>().sharedMaterial = m;
                    _rays.Add(q.transform);
                }
                for (int i = 0; i < 2; i++)
                {
                    var q = Quad("Ring", new Vector3(0f, 0.02f, 0.6f), Vector3.one * (i == 0 ? 7f : 4.6f), Quaternion.Euler(90f, 0f, 0f));
                    var m = Glow(_ring, new Color(1f, 0.62f, 0.18f, 0.9f));
                    m.renderQueue = 1901;
                    q.GetComponent<Renderer>().sharedMaterial = m;
                }
                Resize();
                return;
            }
            string f = Fields[Mathf.Abs(field) % Fields.Length];
            var floor = Quad("Floor", new Vector3(0f, 0f, 5f), new Vector3(44f, 30f, 1f), Quaternion.Euler(90f, 0f, 0f));
            floor.GetComponent<Renderer>().sharedMaterial = Flat(f == null ? CourtTexture() : Resources.Load<Texture2D>("GameData/Windows/" + f), f == null ? Color.white : new Color(0.78f, 0.78f, 0.82f));
            var ring = Quad("Arena", new Vector3(0f, 0.02f, 0.4f), new Vector3(13f, 8.5f, 1f), Quaternion.Euler(90f, 0f, 0f));
            ring.GetComponent<Renderer>().sharedMaterial = Glow(_ring, new Color(0.55f, 0.85f, 1f, 0.30f));
            Resize();
        }

        private void Light(string n, Vector3 angles, Color c, float power)
        {
            var go = new GameObject(n);
            go.transform.SetParent(_root, false);
            go.transform.localRotation = Quaternion.Euler(angles);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = c;
            l.intensity = power;
            l.cullingMask = 1 << Layer;
        }

        private GameObject Quad(string n, Vector3 pos, Vector3 size, Quaternion rot)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = n;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(_root, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = size;
            q.layer = Layer;
            return q;
        }

        private Material Flat(Texture2D tex, Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default"));
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            _owned.Add(m);
            return m;
        }

        private Texture2D SoftLight()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int i = 0; i < px.Length; i++)
            {
                float d = Mathf.Clamp01(1f - new Vector2(i % n - n / 2f + 0.5f, i / n - n / 2f + 0.5f).magnitude / (n / 2f));
                px[i] = new Color(1f, 1f, 1f, d * d);
            }
            t.SetPixels(px);
            t.Apply(false, true);
            _owned.Add(t);
            return t;
        }

        /// <summary>Dark stadium floor with the lines of a battle court.</summary>
        private Texture2D CourtTexture()
        {
            const int w = 1024, h = 698;
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = new Color[w * h];
            Color a = new Color(0.13f, 0.17f, 0.33f), b = new Color(0.45f, 0.72f, 1f), stand = new Color(0.05f, 0.07f, 0.16f);
            Vector2 mid = new Vector2(w / 2f, h * 0.35f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - mid.x), dy = Mathf.Abs(y - mid.y), r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inside = dx < 175f && dy < 108f;
                    Color c = Color.Lerp(a, b, Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.10f);
                    if (!inside) c = Color.Lerp(stand, a, (x / 26 + y / 26) % 2 * 0.35f);
                    if (Mathf.Abs(r - 46f) < 2.2f || Mathf.Abs(r - 16f) < 1.8f || (dx < 1.8f && r > 16f && dy < 100f) || (inside && (dx > 168f || dy > 102f))) c = b;
                    px[y * w + x] = c * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((r - 190f) / 260f));
                }
            t.SetPixels(px);
            t.Apply(true, true);
            _owned.Add(t);
            return t;
        }

        public void Resize()
        {
            int w = Mathf.Clamp(Screen.width, 640, 1920), h = Mathf.Max(360, Mathf.RoundToInt(w * (float)Screen.height / Mathf.Max(1, Screen.width)));
            if (Texture != null && Texture.width == w && Texture.height == h) return;
            var old = Texture;
            Texture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2, name = "BattleRT" };
            _cam.targetTexture = Texture;
            _cam.aspect = w / (float)h;
            // The same width of the field is visible on every screen shape
            float half = Mathf.Tan(31f * Mathf.Deg2Rad);
            _cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(half / Mathf.Clamp(_cam.aspect, 1.3f, 2.1f)) * Mathf.Rad2Deg, 30f, 52f);
            if (_show) _cam.fieldOfView = 48f;
            Place();
            if (old != null) { old.Release(); Destroy(old); }
        }

        private void Place()
        {
            if (_show)
            {
                // Looks at the middle of the Pokémon, whatever its height
                float mid = 1f;
                foreach (var b in bodies.Values) mid = b.height * b.scale * 0.42f;
                _cam.transform.localPosition = new Vector3(0f, mid + 1.3f, -8f);
                _cam.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                for (int i = 0; i < _rays.Count; i++)
                {
                    _rays[i].localPosition = new Vector3(0f, mid - 0.6f, 4f + i * 0.1f);
                    _rays[i].localRotation = Quaternion.Euler(0f, 0f, i == 2 ? 0f : Time.unscaledTime * (i == 0 ? 14f : -9f));
                }
                return;
            }
            _cam.transform.localPosition = new Vector3(0f, 6.9f, -8.6f) + (_shake > 0f ? Random.insideUnitSphere * _shake * 0.16f : Vector3.zero);
            _cam.transform.localRotation = Quaternion.Euler(37f, 0f, 0f);
        }

        public Body Spawn(BattleUnit u)
        {
            Remove(u);
            var go = new GameObject("Unit_" + u.name);
            go.transform.SetParent(_root, false);
            Vector3 at = u.boss ? new Vector3(-3f, 0f, 1.2f) : Places[u.slot % Places.Length];
            if (u.side == 1) at = new Vector3(-at.x, 0f, at.z + 0.35f);
            var b = new Body { root = go.transform, home = at, yaw = u.side == 0 ? -58f : 58f, scale = u.boss ? 1.75f : 1f };
            go.transform.localPosition = at;
            bodies[u] = b;
            var shadow = Quad("Shadow", Vector3.zero, new Vector3(1.9f, 1.9f, 1f), Quaternion.Euler(90f, 0f, 0f));
            shadow.transform.SetParent(go.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.GetComponent<Renderer>().sharedMaterial = Glow(_ring, u.side == 0 ? new Color(0.25f, 0.85f, 1f, 0.75f) : new Color(1f, 0.38f, 0.30f, 0.75f));
            var pdx = Pokedex3DStageController.Instance ?? FindAnyObjectByType<Pokedex3DStageController>();
            if (pdx != null && !string.IsNullOrEmpty(u.modelKey)) b.model = pdx.LoadPokemonIntoExternalParent(u.modelKey, go.transform, Layer, u.rarity, u.elements, 0.95f);
            Apply(b);
            float top = 0f;
            if (b.model != null)
                foreach (var r in b.model.GetComponentsInChildren<Renderer>())
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) top = Mathf.Max(top, r.bounds.max.y - Origin.y);
            b.height = Mathf.Clamp(top, 1.2f, u.boss ? 3.4f : 2.1f);
            return b;
        }

        public void Remove(BattleUnit u)
        {
            if (!bodies.TryGetValue(u, out var b)) return;
            bodies.Remove(u);
            if (b.root != null) Destroy(b.root.gameObject);
        }

        /// <summary>Place of a unit on the picture, 0..1 from the lower left corner.</summary>
        public Vector2 Point(BattleUnit u, float up)
        {
            if (!bodies.TryGetValue(u, out var b) || b.root == null) return new Vector2(-1f, -1f);
            return _cam.WorldToViewportPoint(_root.TransformPoint(b.home + b.offset * 0.6f + Vector3.up * b.height * up));
        }

        private void Apply(Body b)
        {
            b.root.localPosition = b.home + b.offset;
            b.root.localRotation = Quaternion.Euler(0f, b.yaw, 0f);
            b.root.localScale = Vector3.one * Mathf.Max(0.001f, b.scale);
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            foreach (var b in bodies.Values) if (b.root != null) Apply(b);
            _shake = Mathf.Max(0f, _shake - Time.unscaledDeltaTime * 3f);
            Place();
        }

        #region Motion and light

        private Material Glow(Texture2D tex, Color c)
        {
            var m = new Material(Shader.Find("PokeMaster/UIAdditive") ?? Shader.Find("Sprites/Default"));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            _owned.Add(m);
            return m;
        }

        private IEnumerator Over(float time, System.Action<float> step)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * Speed / time) { step(t); yield return null; }
            step(1f);
        }

        /// <summary>Melee: runs up to the target and back; ranged: a short hop.</summary>
        public IEnumerator Lunge(BattleUnit u, BattleUnit at, bool melee)
        {
            if (!bodies.TryGetValue(u, out var b)) yield break;
            Vector3 way = melee && at != null && bodies.TryGetValue(at, out var t) ? (t.home - b.home) * 0.68f : new Vector3(u.side == 0 ? 0.6f : -0.6f, 0f, 0f);
            yield return Over(melee ? 0.24f : 0.2f, k => b.offset = way * k * k + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f);
        }

        public IEnumerator Back(BattleUnit u)
        {
            if (!bodies.TryGetValue(u, out var b)) yield break;
            Vector3 from = b.offset;
            yield return Over(0.22f, k => b.offset = from * (1f - k));
            b.offset = Vector3.zero;
        }

        public IEnumerator Flinch(BattleUnit u, bool hard)
        {
            if (!bodies.TryGetValue(u, out var b)) yield break;
            if (hard) _shake = 1f;
            float side = u.side == 0 ? -1f : 1f;
            yield return Over(0.26f, k => b.offset = new Vector3(side * Mathf.Sin(k * Mathf.PI) * (hard ? 0.7f : 0.35f) + Mathf.Sin(k * 40f) * 0.06f * (1f - k), 0f, 0f));
            b.offset = Vector3.zero;
        }

        public IEnumerator Faint(BattleUnit u)
        {
            if (!bodies.TryGetValue(u, out var b)) yield break;
            StartCoroutine(Burst(u, new Color(1f, 1f, 1f, 0.8f), 2f));
            float s = b.scale;
            yield return Over(0.5f, k => { b.scale = s * (1f - k); b.offset = Vector3.down * k * 0.4f; b.yaw += 14f * k; });
            Remove(u);
        }

        private GameObject Spark(Texture2D tex, Color c, Vector3 at, float size)
        {
            var q = Quad("Fx", at, Vector3.one * size, _cam.transform.localRotation);
            q.GetComponent<Renderer>().sharedMaterial = Glow(tex, c);
            return q;
        }

        private Vector3 Chest(BattleUnit u) => bodies.TryGetValue(u, out var b) ? b.home + b.offset + Vector3.up * b.height * 0.5f + Vector3.back * 0.8f : Vector3.up;

        public IEnumerator Shoot(BattleUnit from, BattleUnit to, Color c)
        {
            Vector3 a = Chest(from), b = Chest(to);
            var orb = Spark(_orb, c, a, 1.1f);
            var tail = new List<GameObject>();
            for (int i = 0; i < 4; i++) tail.Add(Spark(_orb, new Color(c.r, c.g, c.b, 0.5f - i * 0.1f), a, 0.9f - i * 0.15f));
            yield return Over(0.30f, k =>
            {
                Vector3 P(float q) => Vector3.Lerp(a, b, q) + Vector3.up * Mathf.Sin(q * Mathf.PI) * 0.7f;
                orb.transform.localPosition = P(k);
                for (int i = 0; i < tail.Count; i++) tail[i].transform.localPosition = P(Mathf.Max(0f, k - 0.05f * (i + 1)));
            });
            Drop(orb);
            foreach (var t in tail) Drop(t);
        }

        public IEnumerator Burst(BattleUnit u, Color c, float size)
        {
            Vector3 at = Chest(u);
            var ring = Spark(_ring, c, at, 0.2f);
            var core = Spark(_orb, c, at, size);
            var bits = new List<(Transform t, Vector3 v)>();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + Random.value * 0.4f;
                bits.Add((Spark(_star, Color.Lerp(c, Color.white, 0.5f), at, 0.35f).transform, new Vector3(Mathf.Cos(a), Mathf.Sin(a) + 0.3f, 0f) * (0.8f + Random.value) * size * 0.6f));
            }
            yield return Over(0.42f, k =>
            {
                ring.transform.localScale = Vector3.one * size * (0.3f + 1.7f * k);
                core.transform.localScale = Vector3.one * size * (1f - k);
                foreach (var (t, v) in bits) { t.localPosition = at + v * k; t.localScale = Vector3.one * 0.42f * (1f - k); }
                if (k > 0.6f) ring.GetComponent<Renderer>().sharedMaterial.SetColor("_Color", new Color(c.r, c.g, c.b, c.a * (1f - k) * 2.5f));
            });
            Drop(ring);
            Drop(core);
            foreach (var (t, _) in bits) Drop(t.gameObject);
        }

        /// <summary>Light climbing around a Pokémon: heals, boosts and the charge of an ultimate move.</summary>
        public IEnumerator Aura(BattleUnit u, Color c, float time = 0.5f)
        {
            Vector3 at = Chest(u) + Vector3.down * 0.6f;
            var bits = new List<GameObject>();
            for (int i = 0; i < 8; i++) bits.Add(Spark(_star, c, at, 0.4f));
            var ring = Spark(_ring, c, at, 2f);
            yield return Over(time, k =>
            {
                for (int i = 0; i < bits.Count; i++)
                {
                    float q = Mathf.Repeat(k * 1.4f + i * 0.13f, 1f);
                    bits[i].transform.localPosition = at + new Vector3(Mathf.Cos(i * 0.8f + k * 3f) * 0.8f, q * 1.8f, 0f);
                    bits[i].transform.localScale = Vector3.one * 0.5f * Mathf.Sin(q * Mathf.PI);
                }
                ring.transform.localPosition = at + Vector3.up * k * 1.4f;
                ring.transform.localScale = new Vector3(2.2f, 0.9f, 1f) * (1f - k * 0.4f);
            });
            foreach (var b in bits) Drop(b);
            Drop(ring);
        }

        private void Drop(GameObject go)
        {
            if (go == null) return;
            var m = go.GetComponent<Renderer>().sharedMaterial;
            _owned.Remove(m);
            Destroy(m);
            Destroy(go);
        }

        #endregion

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
            foreach (var o in _owned) if (o != null) Destroy(o);
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
        }
    }
}
