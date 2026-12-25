using System;
using System.Collections.Generic;
using System.IO;
using PokeMaster.Map;
using PokeMaster.Player;
using PokeMaster.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokeMaster.EditorTools
{
    /// <summary>
    /// Builds the Lunar New Year map (scene TetFestival) on top of the Center City plaza and repairs the
    /// Research Lab streets. Everything decorative is modelled here, so the map can be rebuilt from the menu.
    /// </summary>
    public static class TetFestivalMapBuilder
    {
        private const string Root = "Assets/Game/Maps/TetFestival";
        private const string ScenePath = "Assets/Game/Scenes/TetFestival.unity";
        private const string CityScene = "Assets/Game/Scenes/CenterCity.unity";
        private const string LabScene = "Assets/Game/Scenes/ResearchLab.unity";
        private const string MapTitle = "Hội Xuân Đinh Mùi 2027";

        // The plaza of Center City: round paving, its middle and its floor height
        private static readonly Vector3 Plaza = new Vector3(-2.5f, -1.07f, 4f);

        [MenuItem("PokeMaster/Build Tet Festival Map")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Meshes");
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            FixLabStreets();
            BuildScene();
            AddEntrance(CityScene, new Vector3(-15.6f, -1.07f, -1.8f), 110f);
            AddEntrance(LabScene, new Vector3(-12.6f, 2.68f, 1.6f), 135f);
            RegisterScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[TetFestivalMapBuilder] DONE");
        }

        public static void RegisterScene()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!File.Exists(ScenePath) || list.Exists(s => s.path == ScenePath)) return;
            list.Insert(Mathf.Min(2, list.Count), new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        #region Street repair

        /// <summary>
        /// The lab streets share one material with the cliffs, so the cliff picture was tiled over the flat road.
        /// Flat triangles get paving laid out in world space; the steep ones keep the rock.
        /// </summary>
        public static void FixLabStreets()
        {
            const string map = "Assets/Game/Maps/ResearchLab";
            string prefabPath = $"{map}/ResearchLab_Map.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var ground = root.transform.Find("Ground_Walkable");
                var mr = ground.GetComponent<MeshRenderer>();
                var mats = new List<Material>(mr.sharedMaterials);
                int rock = mats.FindIndex(m => m != null && m.name.IndexOf("DiBiao", StringComparison.OrdinalIgnoreCase) >= 0);
                if (rock < 0 || mats.Exists(m => m != null && m.name == "Town_Paving")) return;

                var mesh = ground.GetComponent<MeshFilter>().sharedMesh;
                var v = new List<Vector3>(mesh.vertices);
                var n = new List<Vector3>(mesh.normals);
                var uv = new List<Vector2>(mesh.uv);
                var subs = new List<int[]>();
                for (int i = 0; i < mesh.subMeshCount; i++) subs.Add(mesh.GetTriangles(i));
                var keep = new List<int>();
                var flat = new List<int>();
                var moved = new Dictionary<int, int>();
                var src = subs[rock];
                for (int i = 0; i < src.Length; i += 3)
                {
                    var face = Vector3.Cross(v[src[i + 1]] - v[src[i]], v[src[i + 2]] - v[src[i]]).normalized;
                    bool level = Mathf.Abs(face.y) > 0.8f;
                    for (int k = 0; k < 3; k++)
                    {
                        int a = src[i + k];
                        if (!level) { keep.Add(a); continue; }
                        if (!moved.TryGetValue(a, out int b))
                        {
                            b = v.Count;
                            moved[a] = b;
                            v.Add(v[a]);
                            n.Add(Vector3.up);
                            uv.Add(new Vector2(v[a].x, v[a].z) * 0.25f);
                        }
                        flat.Add(b);
                    }
                }
                subs[rock] = keep.ToArray();
                subs.Add(flat.ToArray());
                mesh.Clear();
                mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = subs.Count;
                for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                mats.Add(Lit("Town_Paving", "Town_Paving", Color.white));
                mr.sharedMaterials = mats.ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[TetFestivalMapBuilder] Lab streets: {flat.Count / 3} flat, {keep.Count / 3} rock triangles");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        #endregion

        #region Palette, materials, meshes

        private enum C
        {
            Red, DeepRed, Gold, Yellow, Mai, Pink, White, Black, Bark, Leaf, DarkLeaf, Green,
            Orange, Cream, Blue, Porcelain, Wood, Terracotta, Glow, Bamboo, Purple, Stamen, Pale, Grey
        }

        private static readonly Color[] Colours =
        {
            new Color(.86f,.10f,.10f), new Color(.55f,.03f,.06f), new Color(1f,.76f,.20f), new Color(1f,.90f,.25f), new Color(1f,.85f,.10f), new Color(1f,.55f,.70f), Color.white, new Color(.07f,.06f,.08f),
            new Color(.42f,.27f,.17f), new Color(.50f,.76f,.20f), new Color(.16f,.42f,.14f), new Color(.20f,.62f,.26f), new Color(1f,.50f,.10f), new Color(1f,.93f,.76f), new Color(.14f,.32f,.72f), new Color(.92f,.95f,1f),
            new Color(.52f,.30f,.15f), new Color(.72f,.34f,.18f), new Color(1f,.36f,.16f), new Color(.60f,.74f,.30f), new Color(.52f,.24f,.62f), new Color(.92f,.42f,.06f), new Color(1f,.97f,.68f), new Color(.55f,.55f,.58f)
        };

        private static Material _palette, _petalMat, _glow;

        private static Texture2D Tex(string name)
        {
            string p = $"{Root}/Textures/{name}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp == null) { Debug.LogError("[TetFestivalMapBuilder] Missing " + p); return null; }
            bool cut = name == "Tet_TrongDong" || name == "Tet_CanhHoa" || name == "Tet_Glow";
            if (imp.textureType != TextureImporterType.Default || imp.alphaIsTransparency != cut || !imp.mipmapEnabled)
            {
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = cut;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        private static Material Lit(string name, string tex, Color tint, bool cutout = false, float glow = 0f, bool twoSided = false)
        {
            string p = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, p);
            }
            var t = tex == null ? null : Tex(tex);
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            m.doubleSidedGI = twoSided;
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetTexture("_EmissionMap", t);
                m.SetColor("_EmissionColor", Color.white * glow);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>One small picture with a dark-to-light ramp per colour, so all props share a material.</summary>
        private static void MakePalette()
        {
            string p = $"{Root}/Textures/Tet_Palette.png";
            const int cell = 16, h = 64;
            var t = new Texture2D(cell * 32, h, TextureFormat.RGB24, false);
            for (int x = 0; x < t.width; x++)
                for (int y = 0; y < h; y++)
                {
                    var c = Colours[Mathf.Min(x / cell, Colours.Length - 1)];
                    float k = Mathf.Lerp(0.62f, 1.08f, y / (h - 1f));
                    t.SetPixel(x, y, new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k)));
                }
            File.WriteAllBytes(p, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(p);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            _palette = Paletted("Tet_Palette", 0f, 0.12f);
            _petalMat = Paletted("Tet_Blossom", 0.28f, 0.05f);
            _glow = Paletted("Tet_Lantern", 0.75f, 0.2f);
        }

        private static Material Paletted(string name, float glow, float smooth)
        {
            string p = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, p);
            }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/Tet_Palette.png");
            m.SetTexture("_BaseMap", t);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.SetFloat("_Cull", 0f);
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetTexture("_EmissionMap", t);
                m.SetColor("_EmissionColor", Color.white * glow);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Collects simple shapes into one mesh. The matrix M places whatever is added next.</summary>
        private class Shape
        {
            public Matrix4x4 M = Matrix4x4.identity;
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Vector3> _n = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int> _t = new List<int>();

            public Shape At(float x, float y, float z, float yaw = 0f, float pitch = 0f, float roll = 0f, float s = 1f)
            {
                M = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), Vector3.one * s);
                return this;
            }

            private static Vector2 Uv(C c, float shade) => new Vector2(((int)c + 0.5f) / 32f, Mathf.Lerp(0.03f, 0.97f, Mathf.Clamp01(shade)));

            private int Vert(Vector3 p, Vector3 n, C c, float shade)
            {
                _v.Add(M.MultiplyPoint3x4(p));
                _n.Add(M.MultiplyVector(n).normalized);
                _uv.Add(Uv(c, shade));
                return _v.Count - 1;
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, C col, float s0, float s1)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                _t.AddRange(new[] { Vert(a, n, col, s0), Vert(b, n, col, s1), Vert(c, n, col, s1) });
            }

            /// <summary>Turned shape: radius/height pairs from bottom to top. sx/sz squash it into an oval.</summary>
            public void Lathe(C c, int sides, float sx, float sz, params float[] rh)
            {
                int rings = rh.Length / 2;
                float lo = rh[1], hi = rh[rh.Length - 1];
                int start = _v.Count;
                for (int r = 0; r < rings; r++)
                {
                    int p = Mathf.Max(0, r - 1), q = Mathf.Min(rings - 1, r + 1);
                    float dr = rh[q * 2] - rh[p * 2], dh = rh[q * 2 + 1] - rh[p * 2 + 1];
                    for (int i = 0; i <= sides; i++)
                    {
                        float a = i * Mathf.PI * 2f / sides, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                        var n = new Vector3(cs * dh / sx, -dr, sn * dh / sz);
                        if (n.sqrMagnitude < 1e-8f) n = Vector3.up;
                        Vert(new Vector3(cs * rh[r * 2] * sx, rh[r * 2 + 1], sn * rh[r * 2] * sz), n, c, Mathf.InverseLerp(lo, hi, rh[r * 2 + 1]));
                    }
                }
                for (int r = 0; r < rings - 1; r++)
                    for (int i = 0; i < sides; i++)
                    {
                        int a = start + r * (sides + 1) + i, b = a + sides + 1;
                        _t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
            }

            public void Ball(C c, Vector3 at, float rx, float ry, float rz, int sides = 10)
            {
                var keep = M;
                M = M * Matrix4x4.Translate(at);
                var rh = new float[14];
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.PI * (i / 6f - 0.5f);
                    rh[i * 2] = Mathf.Max(0.001f, Mathf.Cos(a));
                    rh[i * 2 + 1] = Mathf.Sin(a) * ry;
                }
                Lathe(c, sides, rx, rz, rh);
                M = keep;
            }

            public void Box(C c, Vector3 at, float x, float y, float z)
            {
                Vector3 h = new Vector3(x, y, z) * 0.5f;
                foreach (var n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u);
                    Vector3 P(float a, float b) => at + Vector3.Scale(n + u * a + w * b, h);
                    float S(Vector3 p) => n.y > 0.5f ? 1f : Mathf.InverseLerp(at.y - h.y, at.y + h.y, p.y) * 0.8f;
                    Vector3 p0 = P(-1, -1), p1 = P(-1, 1), p2 = P(1, 1), p3 = P(1, -1);
                    int i0 = Vert(p0, n, c, S(p0)), i1 = Vert(p1, n, c, S(p1)), i2 = Vert(p2, n, c, S(p2)), i3 = Vert(p3, n, c, S(p3));
                    _t.AddRange(new[] { i0, i2, i1, i0, i3, i2 });
                }
            }

            /// <summary>Round bar between two points with its own thickness at each end.</summary>
            public void Rod(C c, Vector3 a, Vector3 b, float ra, float rb, int sides = 6)
            {
                var keep = M;
                M = M * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
                float len = Vector3.Distance(a, b);
                Lathe(c, sides, 1f, 1f, ra, 0f, rb, len, 0.001f, len + rb * 0.4f);
                M = keep;
            }

            /// <summary>Five cupped petals around a small eye, facing the given way.</summary>
            public void Blossom(C c, Vector3 at, Vector3 face, float r, float spin)
            {
                var keep = M;
                M = M * Matrix4x4.TRS(at, Quaternion.LookRotation(face) * Quaternion.Euler(0f, 0f, spin), Vector3.one * r);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 0.4f;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)), s = new Vector3(-d.y, d.x);
                    Vector3 tip = d + Vector3.forward * 0.28f, l = d * 0.62f + s * 0.42f + Vector3.forward * 0.22f, q = d * 0.62f - s * 0.42f + Vector3.forward * 0.22f;
                    var n = (Vector3.forward - d * 0.25f).normalized;
                    int o = Vert(Vector3.zero, n, c, 0.25f), i1 = Vert(l, n, c, 0.85f), i2 = Vert(tip, n, c, 1f), i3 = Vert(q, n, c, 0.85f);
                    _t.AddRange(new[] { o, i2, i1, o, i3, i2 });
                }
                Vector3 e = Vector3.forward * 0.34f;
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f, b = a + Mathf.PI * 0.5f;
                    Tri(e, new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * 0.22f + Vector3.forward * 0.1f, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.22f + Vector3.forward * 0.1f, C.Stamen, 1f, 0.6f);
                }
                M = keep;
            }

            public void Leaf(C c, Vector3 at, Vector3 dir, float len)
            {
                var side = Vector3.Cross(dir, Vector3.up).normalized * len * 0.24f;
                Vector3 mid = at + dir * len * 0.5f, tip = at + dir * len;
                Tri(at, mid + side, tip, c, 0.4f, 1f);
                Tri(at, tip, mid - side, c, 0.4f, 1f);
            }

            public Mesh Save(string name)
            {
                string p = $"{Root}/Meshes/{name}.asset";
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                bool fresh = m == null;
                if (fresh) m = new Mesh();
                m.Clear();
                m.name = name;
                m.indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetUVs(0, _uv);
                m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                if (fresh) AssetDatabase.CreateAsset(m, p);
                EditorUtility.SetDirty(m);
                return m;
            }
        }

        private static GameObject Put(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, float yaw = 0f, float scale = 1f, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (mesh != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return go;
        }

        /// <summary>Upright or lying picture. Unity quads look along -Z, so yaw 180 faces +Z.</summary>
        private static GameObject Picture(Transform parent, string name, Material mat, Vector3 pos, Vector3 euler, float w, float h, Vector2? tiles = null)
        {
            Vector2 t = tiles ?? Vector2.one;
            string p = $"{Root}/Meshes/Quad_{t.x:0.#}x{t.y:0.#}.asset".Replace(',', '_');
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (m == null)
            {
                m = new Mesh
                {
                    vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) },
                    normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                    uv = new[] { Vector2.zero, new Vector2(t.x, 0f), t, new Vector2(0f, t.y) },
                    triangles = new[] { 0, 2, 1, 0, 3, 2 }
                };
                m.RecalculateBounds();
                AssetDatabase.CreateAsset(m, p);
            }
            var go = Put(parent, name, m, mat, pos, 0f, 1f, false);
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = new Vector3(w, h, 1f);
            return go;
        }

        /// <summary>Solid for walking, but on the layer that taps on the ground pass through.</summary>
        private static void Solid(GameObject go, float radius, float height)
        {
            var hold = new GameObject("Solid") { layer = 2 };
            hold.transform.SetParent(go.transform, false);
            var c = hold.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = Mathf.Max(height, radius * 2f);
            c.center = Vector3.up * height * 0.5f;
        }

        #endregion

        #region Props

        private struct Kit
        {
            public Mesh bigWood, bigBloom, maiWood, maiBloom, daoWood, daoBloom, potMaiWood, potMaiBloom, potDaoWood, potDaoBloom;
            public Mesh lantern, bigLantern, arch, pole, stage, chung, melon, tray, drum, sticks, crackers, neu, petals, envelope;
        }

        /// <summary>Tree with real branches; blossoms sit on the thin twigs. wood and bloom are separate for their materials.</summary>
        private static void Tree(string name, C petal, int seed, float height, int blossoms, float size, bool pot, out Mesh wood, out Mesh bloom)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var w = new Shape();
            var f = new Shape();
            float foot = 0f;
            if (pot)
            {
                w.Lathe(C.Porcelain, 14, 1f, 1f, .30f, 0f, .42f, .10f, .52f, .34f, .46f, .56f, .54f, .62f, .54f, .68f, .44f, .68f);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2f / 7f;
                    w.Blossom(C.Blue, new Vector3(Mathf.Cos(a) * .53f, .34f, Mathf.Sin(a) * .53f), new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)), .13f, 18f);
                }
                w.Lathe(C.Gold, 14, 1f, 1f, .55f, .60f, .56f, .64f, .55f, .69f);
                w.Lathe(C.Bark, 10, 1f, 1f, .46f, .62f, .001f, .66f);
                foot = .62f;
            }
            else
            {
                w.Lathe(C.Bark, 8, 1f, 1f, height * .085f, -.1f, height * .05f, height * .06f, height * .042f, height * .1f);
            }

            var twigs = new List<Vector3[]>();
            void Grow(Vector3 from, Vector3 dir, float len, float thick, int depth)
            {
                Vector3 bend = (dir + new Vector3(R(-.28f, .28f), R(-.02f, .16f), R(-.28f, .28f))).normalized;
                Vector3 mid = from + dir * len * .5f, end = mid + bend * len * .5f;
                w.Rod(C.Bark, from, mid, thick, thick * .8f, depth > 2 ? 7 : 5);
                w.Rod(C.Bark, mid, end, thick * .8f, thick * .58f, depth > 2 ? 7 : 5);
                if (depth <= 1) twigs.Add(new[] { from, mid, end });
                if (depth == 0) return;
                int kids = depth >= 3 ? 4 : 3;
                float turn = R(0f, 360f);
                for (int i = 0; i < kids; i++)
                {
                    var side = Quaternion.AngleAxis(turn + i * 360f / kids + R(-22f, 22f), Vector3.up) * Vector3.right;
                    var d = (bend * R(.45f, .75f) + side * R(.65f, .95f) + Vector3.up * .22f).normalized;
                    Grow(Vector3.Lerp(mid, end, i == 0 ? 1f : R(.35f, 1f)), d, len * R(.62f, .80f), thick * .56f, depth - 1);
                }
            }
            Grow(new Vector3(0f, foot, 0f), new Vector3(R(-.08f, .08f), 1f, R(-.08f, .08f)).normalized, (height - foot) * .42f, height * .040f, 3);

            for (int i = 0; i < blossoms; i++)
            {
                var t = twigs[rnd.Next(twigs.Count)];
                float k = R(0f, 1f);
                var p = k < .5f ? Vector3.Lerp(t[0], t[1], k * 2f) : Vector3.Lerp(t[1], t[2], k * 2f - 1f);
                var outward = new Vector3(R(-1f, 1f), R(-.25f, 1.2f), R(-1f, 1f)).normalized;
                p += outward * size * R(.3f, 1.3f);
                f.Blossom(petal, p, outward, size * R(.75f, 1.15f), R(0f, 72f));
                if (i % 7 == 0) f.Leaf(C.Leaf, p, new Vector3(R(-1f, 1f), R(.1f, 1f), R(-1f, 1f)).normalized, size * 1.9f);
                if (i % 11 == 0) f.Ball(petal, p - outward * size * .6f, size * .24f, size * .3f, size * .24f, 5);
            }
            // Red envelopes and little gold charms hung for luck
            for (int i = 0; i < (pot ? 5 : 16); i++)
            {
                var t = twigs[rnd.Next(twigs.Count)];
                w.Rod(C.Gold, t[2], t[2] + Vector3.down * size * .8f, .006f, .006f, 3);
                w.Box(C.Red, t[2] + Vector3.down * size * 1.6f, size * .9f, size * 1.5f, .015f);
                w.Box(C.Gold, t[2] + Vector3.down * size * 1.5f, size * .4f, size * .4f, .03f);
            }
            wood = w.Save(name + "_Wood");
            bloom = f.Save(name + "_Bloom");
        }

        private static Mesh Lantern(string name, float s)
        {
            var b = new Shape();
            b.At(0f, 0f, 0f, 0f, 0f, 0f, s);
            b.Rod(C.Gold, Vector3.zero, Vector3.down * .22f, .012f, .012f, 4);
            b.Lathe(C.Gold, 12, 1f, 1f, .16f, -.32f, .19f, -.28f, .17f, -.22f, .02f, -.20f);
            b.Lathe(C.Glow, 16, 1f, 1f, .16f, -.98f, .33f, -.90f, .45f, -.76f, .49f, -.64f, .45f, -.50f, .33f, -.37f, .16f, -.30f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Rod(C.Gold, d * .17f + Vector3.down * .31f, d * .46f + Vector3.down * .50f, .012f, .012f, 3);
                b.Rod(C.Gold, d * .46f + Vector3.down * .50f, d * .46f + Vector3.down * .77f, .012f, .012f, 3);
                b.Rod(C.Gold, d * .46f + Vector3.down * .77f, d * .17f + Vector3.down * .97f, .012f, .012f, 3);
            }
            b.Lathe(C.Gold, 12, 1f, 1f, .02f, -1.10f, .17f, -1.07f, .19f, -1.02f, .16f, -.97f);
            b.Lathe(C.Red, 8, 1f, 1f, .10f, -1.62f, .07f, -1.30f, .03f, -1.10f);
            b.Ball(C.Gold, Vector3.down * 1.18f, .06f, .06f, .06f, 6);
            return b.Save(name);
        }

        /// <summary>Welcome gate: red columns, two tiled roofs with raised corners, gold trim. Opening faces +Z.</summary>
        private static Mesh Arch()
        {
            var b = new Shape();
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                b.At(x, 0f, 0f);
                b.Lathe(C.Grey, 12, 1f, 1f, .62f, 0f, .62f, .18f, .46f, .34f);
                b.Lathe(C.Red, 14, 1f, 1f, .30f, .3f, .28f, 4.6f);
                b.Lathe(C.Gold, 14, 1f, 1f, .33f, .5f, .36f, .58f, .33f, .66f);
                b.Lathe(C.Gold, 14, 1f, 1f, .31f, 3.9f, .35f, 3.98f, .31f, 4.06f);
                b.Box(C.Gold, new Vector3(0f, 4.55f, 0f), .9f, .16f, .9f);
            }
            b.At(0f, 0f, 0f);
            b.Box(C.DeepRed, new Vector3(0f, 4.30f, 0f), 7.6f, .26f, .36f);
            b.Box(C.Red, new Vector3(0f, 4.75f, 0f), 8.0f, .24f, .5f);
            void Roof(float y, float half, float deep, float rise)
            {
                const int seg = 14;
                for (int i = 0; i < seg; i++)
                {
                    float u0 = i / (float)seg * 2f - 1f, u1 = (i + 1) / (float)seg * 2f - 1f;
                    float L(float u) => rise * .55f * u * u * u * u;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 T(float u) => new Vector3(u * half * .82f, y + rise + L(u) * .6f, 0f);
                        Vector3 E(float u) => new Vector3(u * half, y + L(u), side * deep);
                        b.Tri(T(u0), E(u0), E(u1), i % 2 == 0 ? C.Orange : C.Terracotta, 1f, .45f);
                        b.Tri(T(u0), E(u1), T(u1), i % 2 == 0 ? C.Orange : C.Terracotta, 1f, .8f);
                        b.Rod(C.Gold, E(u0), E(u1), .055f, .055f, 5);
                    }
                    b.Rod(C.Gold, new Vector3(u0 * half * .82f, y + rise + L(u0) * .6f, 0f), new Vector3(u1 * half * .82f, y + rise + L(u1) * .6f, 0f), .10f, .10f, 6);
                }
                foreach (float e in new[] { -1f, 1f })
                    b.Ball(C.Gold, new Vector3(e * half * .84f, y + rise * 1.42f, 0f), .16f, .24f, .16f, 8);
            }
            Roof(7.05f, 4.7f, 1.05f, .75f);
            Roof(4.88f, 5.0f, 1.0f, .30f);
            b.Lathe(C.Gold, 10, 1f, 1f, .10f, 7.8f, .30f, 8.05f, .16f, 8.3f, .001f, 8.6f);
            b.Box(C.DeepRed, new Vector3(0f, 5.98f, .55f), 6.7f, 1.55f, .16f);
            foreach (float x in new[] { -3f, 3f }) b.Box(C.Red, new Vector3(x, 6.0f, 0f), .3f, 2.3f, .3f);
            return b.Save("Tet_Gate");
        }

        private static Mesh Drum()
        {
            var b = new Shape();
            foreach (float x in new[] { -.5f, .5f })
                foreach (float z in new[] { -.5f, .5f })
                    b.Rod(C.Wood, new Vector3(x, 0f, z), new Vector3(x * .7f, .55f, z * .7f), .07f, .06f, 6);
            b.Lathe(C.Red, 20, 1f, 1f, .56f, .45f, .72f, .75f, .76f, 1.0f, .72f, 1.25f, .58f, 1.5f);
            b.Lathe(C.Cream, 20, 1f, 1f, .60f, 1.50f, .60f, 1.55f, .001f, 1.57f);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10f;
                b.Ball(C.Gold, new Vector3(Mathf.Cos(a) * .61f, 1.44f, Mathf.Sin(a) * .61f), .045f, .045f, .045f, 5);
                b.Ball(C.Gold, new Vector3(Mathf.Cos(a) * .59f, .52f, Mathf.Sin(a) * .59f), .045f, .045f, .045f, 5);
            }
            return b.Save("Tet_Drum");
        }

        private static Kit MakeKit()
        {
            var k = new Kit();
            Tree("Tet_MaiLon", C.Mai, 7, 6.4f, 1700, .19f, false, out k.bigWood, out k.bigBloom);
            Tree("Tet_MaiVuon", C.Mai, 21, 4.6f, 560, .19f, false, out k.maiWood, out k.maiBloom);
            Tree("Tet_DaoVuon", C.Pink, 33, 4.6f, 560, .19f, false, out k.daoWood, out k.daoBloom);
            Tree("Tet_MaiChau", C.Mai, 45, 2.5f, 190, .125f, true, out k.potMaiWood, out k.potMaiBloom);
            Tree("Tet_DaoChau", C.Pink, 58, 2.5f, 190, .125f, true, out k.potDaoWood, out k.potDaoBloom);
            k.lantern = Lantern("Tet_DenLong", .62f);
            k.bigLantern = Lantern("Tet_DenLongLon", 1.05f);
            k.arch = Arch();
            k.drum = Drum();

            var b = new Shape();
            b.Lathe(C.Grey, 12, 1f, 1f, .30f, 0f, .30f, .14f, .14f, .22f);
            b.Lathe(C.Red, 10, 1f, 1f, .085f, .2f, .075f, 3.9f);
            for (int i = 0; i < 4; i++) b.Lathe(C.Gold, 10, 1f, 1f, .09f, .8f + i * .85f, .11f, .84f + i * .85f, .09f, .88f + i * .85f);
            b.Ball(C.Gold, Vector3.up * 4.0f, .16f, .18f, .16f, 10);
            k.pole = b.Save("Tet_CotDen");

            // Round red stage that hides the machine in the middle of the plaza
            b = new Shape();
            b.Lathe(C.DeepRed, 40, 1f, 1f, 5.1f, 0f, 5.1f, .86f, 4.95f, .88f);
            b.Lathe(C.Gold, 40, 1f, 1f, 5.1f, .80f, 5.2f, .88f, 5.1f, .96f, 4.7f, .96f);
            b.Lathe(C.Cream, 40, 1f, 1f, 4.9f, .945f, .001f, .95f);
            b.Lathe(C.Red, 40, 1f, 1f, 3.55f, .9f, 3.55f, 1.95f, 3.4f, 1.98f);
            b.Lathe(C.Gold, 40, 1f, 1f, 3.55f, 1.88f, 3.68f, 1.98f, 3.55f, 2.08f, 3.2f, 2.08f);
            b.Lathe(C.DarkLeaf, 32, 1f, 1f, 3.4f, 2.02f, 2f, 2.22f, .001f, 2.3f);
            var bed = new System.Random(9);
            for (int i = 0; i < 230; i++) // marigolds and leaves planted around the trunk
            {
                float a = (float)bed.NextDouble() * Mathf.PI * 2f, r = .7f + 2.45f * Mathf.Sqrt((float)bed.NextDouble());
                var spot = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(2.32f, 2.06f, r / 3.4f), Mathf.Sin(a) * r);
                var up = new Vector3((float)bed.NextDouble() - .5f, 1.6f, (float)bed.NextDouble() - .5f).normalized;
                b.Blossom(i % 5 == 0 ? C.Red : i % 2 == 0 ? C.Orange : C.Yellow, spot + Vector3.up * .16f, up, .17f, i * 31f);
                b.Leaf(i % 2 == 0 ? C.Leaf : C.Green, spot, new Vector3(Mathf.Cos(i * 2f), .9f, Mathf.Sin(i * 2f)).normalized, .34f);
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Blossom(i % 2 == 0 ? C.Gold : C.Pale, d * 3.58f + Vector3.up * 1.42f, d, .30f, 18f);
                b.Blossom(C.Gold, d * 5.13f + Vector3.up * .42f, d, .24f, 18f);
            }
            k.stage = b.Save("Tet_SanKhau");

            // Bánh chưng: square green parcels tied with red string, stacked three high
            b = new Shape();
            for (int i = 0; i < 6; i++)
            {
                if (i < 3) b.At((i - 1) * .92f, .25f, 0f, i * 6f - 4f); else if (i < 5) b.At((i - 3.5f) * .94f, .73f, 0f, 9f - i * 3f); else b.At(0f, 1.21f, 0f, 12f);
                b.Box(C.DarkLeaf, Vector3.zero, .84f, .44f, .84f);
                b.Box(C.Green, Vector3.up * .20f, .80f, .06f, .80f);
                foreach (float o in new[] { -.16f, .16f })
                {
                    b.Box(C.Red, Vector3.right * o, .05f, .49f, .87f);
                    b.Box(C.Red, Vector3.forward * o, .87f, .49f, .05f);
                }
            }
            k.chung = b.Save("Tet_BanhChung");

            b = new Shape();
            b.Ball(C.Green, Vector3.up * .48f, .52f, .48f, .52f, 16);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                for (int j = 0; j < 6; j++)
                {
                    float p = -1.2f + j * .4f, q = p + .4f;
                    Vector3 S(float e) => new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * .525f, .48f + Mathf.Sin(e) * .485f, Mathf.Sin(a) * Mathf.Cos(e) * .525f);
                    b.Rod(C.DarkLeaf, S(p), S(q), .035f, .035f, 4);
                }
            }
            b.Lathe(C.Gold, 12, 1f, 1f, .36f, 0f, .42f, .06f, .36f, .12f);
            k.melon = b.Save("Tet_DuaHau");

            // Five-fruit tray
            b = new Shape();
            b.Lathe(C.Red, 16, 1f, 1f, .40f, 0f, .16f, .10f, .13f, .42f, .74f, .58f, .82f, .66f, .70f, .64f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * .42f - 1.7f;
                b.Rod(C.Green, new Vector3(Mathf.Sin(a) * .35f, .70f, -.38f), new Vector3(Mathf.Sin(a) * .85f, 1.05f, -.05f), .10f, .06f, 6);
            }
            b.Ball(C.Yellow, new Vector3(0f, 1.0f, -.05f), .30f, .34f, .30f);
            foreach (var p in new[] { new Vector3(-.38f, .82f, .25f), new Vector3(.38f, .82f, .25f), new Vector3(0f, .80f, .45f), new Vector3(-.2f, 1.15f, .22f), new Vector3(.24f, 1.12f, .20f) })
                b.Ball(p.x < 0f ? C.Orange : p.x > .3f ? C.Red : C.Orange, p, .20f, .19f, .20f, 9);
            b.Leaf(C.Leaf, new Vector3(0f, 1.32f, -.05f), new Vector3(.4f, .8f, 0f).normalized, .4f);
            b.Leaf(C.Leaf, new Vector3(0f, 1.32f, -.05f), new Vector3(-.5f, .7f, .1f).normalized, .4f);
            k.tray = b.Save("Tet_NguQua");

            b = new Shape();
            foreach (float x in new[] { -.28f, .28f })
            {
                b.Rod(C.Wood, new Vector3(x, 1.75f, -.2f), new Vector3(x * .5f, 1.6f, .45f), .035f, .035f, 5);
                b.Ball(C.Red, new Vector3(x * .5f, 1.6f, .45f), .07f, .07f, .07f, 6);
            }
            k.sticks = b.Save("Tet_DuiTrong");

            // String of firecrackers
            b = new Shape();
            b.Rod(C.Gold, Vector3.zero, Vector3.down * 2.6f, .015f, .015f, 4);
            b.Ball(C.Gold, Vector3.down * .1f, .12f, .12f, .12f, 8);
            for (int i = 0; i < 38; i++)
            {
                float a = i * 2.4f, y = -.25f - i * .06f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Rod(C.Red, d * .03f + Vector3.up * y, d * .22f + Vector3.up * (y - .10f), .045f, .045f, 6);
                b.Ball(C.Gold, d * .225f + Vector3.up * (y - .102f), .04f, .04f, .04f, 5);
            }
            b.Lathe(C.Red, 8, 1f, 1f, .13f, -3.0f, .03f, -2.55f);
            k.crackers = b.Save("Tet_DayPhao");

            // Cây nêu: tall bamboo with a hoop of charms and a streamer
            b = new Shape();
            var at = Vector3.zero;
            for (int i = 0; i < 11; i++)
            {
                var to = at + new Vector3(i * i * .009f, .82f, 0f);
                b.Rod(C.Bamboo, at, to, .10f - i * .007f, .094f - i * .007f, 7);
                b.Ball(C.Leaf, to, .115f - i * .008f, .04f, .115f - i * .008f, 7);
                at = to;
                if (i > 6) for (int j = 0; j < 7; j++) b.Leaf(j % 2 == 0 ? C.Leaf : C.Green, to, new Vector3(Mathf.Cos(j * .9f + i), .35f, Mathf.Sin(j * .9f + i)).normalized, .75f);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, a1 = a + Mathf.PI / 8f;
                var o = at + Vector3.down * .9f;
                b.Rod(C.Red, o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .6f, o + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * .6f, .035f, .035f, 5);
                if (i % 4 == 0) b.Rod(C.Red, at, o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .6f, .012f, .012f, 3);
                if (i % 2 == 0) b.Box(i % 4 == 0 ? C.Gold : C.Red, o + new Vector3(Mathf.Cos(a) * .6f, -.32f, Mathf.Sin(a) * .6f), .14f, .42f, .04f);
            }
            k.neu = b.Save("Tet_CayNeu");

            // Fallen petals scattered over a ring of paving
            b = new Shape();
            var rnd = new System.Random(5);
            for (int i = 0; i < 520; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 5.4f + (float)rnd.NextDouble() * 10.4f, t = (float)rnd.NextDouble() * 6.28f, s = .09f + (float)rnd.NextDouble() * .07f;
                float y = r < 9.9f ? .10f : .035f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), u = new Vector3(Mathf.Cos(t), .12f, Mathf.Sin(t)) * s, q = new Vector3(-Mathf.Sin(t), 0f, Mathf.Cos(t)) * s * .55f;
                b.Tri(p - u, p + q, p + u, i % 3 == 0 ? C.Pink : C.Mai, .7f, 1f);
                b.Tri(p - u, p + u, p - q, i % 3 == 0 ? C.Pink : C.Mai, .7f, 1f);
            }
            k.petals = b.Save("Tet_CanhHoaRoi");
            return k;
        }

        /// <summary>Lion for two dancers, looking along +Z. Parts stay separate so LionDance can move them.</summary>
        private static GameObject Lion(Transform parent, string name, Vector3 pos, float yaw, C main, C second, float phase)
        {
            var root = Put(parent, name, null, null, pos, yaw, 1.18f);
            var b = new Shape();
            // Head: crown, brow ridge, snout, eyes, horn, ears and a lot of white fur
            b.Ball(main, new Vector3(0f, .30f, 0f), .72f, .62f, .62f, 18);
            b.Ball(second, new Vector3(0f, .16f, .42f), .56f, .30f, .40f, 16);
            b.Ball(C.Green, new Vector3(0f, .30f, .80f), .19f, .14f, .14f, 10);
            b.Ball(C.Gold, new Vector3(-.10f, .28f, .90f), .06f, .06f, .06f, 6);
            b.Ball(C.Gold, new Vector3(.10f, .28f, .90f), .06f, .06f, .06f, 6);
            b.Lathe(C.Gold, 10, 1f, 1f, .15f, .84f, .10f, 1.05f, .001f, 1.32f);
            b.Ball(C.Pale, new Vector3(0f, .74f, .44f), .15f, .15f, .06f, 12);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                b.Ball(C.Gold, new Vector3(Mathf.Cos(a) * .19f, .74f + Mathf.Sin(a) * .19f, .42f), .05f, .05f, .05f, 5);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                b.Ball(C.White, new Vector3(s * .33f, .50f, .50f), .20f, .20f, .13f, 12);
                b.Ball(C.Black, new Vector3(s * .32f, .49f, .60f), .105f, .115f, .06f, 10);
                b.Ball(C.White, new Vector3(s * .28f, .54f, .655f), .035f, .035f, .02f, 6);
                for (int i = 0; i < 7; i++) // brow fur
                {
                    float a = Mathf.Lerp(.1f, Mathf.PI - .1f, i / 6f);
                    b.Ball(C.White, new Vector3(s * .33f + Mathf.Cos(a) * .24f, .54f + Mathf.Sin(a) * .22f, .50f), .075f, .075f, .075f, 6);
                }
                b.Ball(second, new Vector3(s * .74f, .58f, -.08f), .12f, .26f, .20f, 8);
                b.Ball(C.Pink, new Vector3(s * .79f, .58f, .02f), .07f, .17f, .12f, 8);
                b.Ball(C.White, new Vector3(s * .80f, .86f, -.08f), .10f, .10f, .10f, 7);
                b.Ball(C.Pink, new Vector3(s * .47f, .16f, .66f), .11f, .11f, .06f, 8);
                b.Ball(C.Red, new Vector3(s * .30f, .98f, .16f), .13f, .13f, .13f, 9); // pompoms
                b.Rod(C.Gold, new Vector3(s * .28f, .75f, .16f), new Vector3(s * .30f, .92f, .16f), .02f, .02f, 4);
            }
            for (int i = 0; i < 20; i++) // mane around the back of the head
            {
                float a = Mathf.Lerp(-.45f, Mathf.PI + .45f, i / 19f);
                b.Ball(i % 2 == 0 ? C.White : C.Pale, new Vector3(Mathf.Cos(a) * .80f, .28f + Mathf.Sin(a) * .70f, -.26f), .14f, .14f, .16f, 7);
            }
            for (int i = 0; i < 9; i++) // upper teeth fringe
                b.Ball(C.White, new Vector3((i - 4) * .11f, -.05f, .72f - Mathf.Abs(i - 4) * .035f), .055f, .075f, .05f, 6);
            var head = Put(root.transform, "Head", b.Save("Tet_Lan_Dau_" + main), _palette, new Vector3(0f, 1.28f, 1.0f));

            b = new Shape();
            b.Ball(second, new Vector3(0f, -.06f, .34f), .46f, .12f, .36f, 14);
            b.Ball(C.Red, new Vector3(0f, .02f, .36f), .32f, .05f, .28f, 10);
            for (int i = 0; i < 11; i++) // beard
            {
                float x = (i - 5) * .085f;
                b.Rod(i % 2 == 0 ? C.White : C.Pale, new Vector3(x, -.08f, .62f - Mathf.Abs(x) * .3f), new Vector3(x * 1.25f, -.52f + Mathf.Abs(x) * .4f, .66f - Mathf.Abs(x) * .3f), .055f, .02f, 5);
            }
            var jaw = Put(head.transform, "Jaw", b.Save("Tet_Lan_Ham_" + main), _palette, new Vector3(0f, -.08f, .06f));

            // Cloth: six overlapping hoops, scales on top, fur along the hem
            var body = new Transform[6];
            for (int seg = 0; seg < 6; seg++)
            {
                b = new Shape();
                float w = Mathf.Lerp(.66f, .52f, seg / 5f), hgt = Mathf.Lerp(.98f, .86f, seg / 5f);
                const int arc = 14;
                Vector3 H(int i, float z, float o)
                {
                    float a = Mathf.PI * i / arc;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .65f) * (w + o), Mathf.Pow(s, .75f) * (hgt + o), z);
                }
                for (int i = 0; i < arc; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        float z0 = .30f - j * .22f, z1 = z0 - .24f;
                        C c = (i + j) % 2 == 0 ? main : j == 1 ? C.Gold : second;
                        Vector3 p0 = H(i, z0, .02f), p1 = H(i + 1, z0, .02f), p2 = H(i + 1, z1, .06f), p3 = H(i, z1, .06f);
                        b.Tri(p0, p1, p2, c, .55f, 1f);
                        b.Tri(p0, p2, p3, c, .55f, .9f);
                    }
                for (int i = 0; i < 4; i++)
                    foreach (float s in new[] { -1f, 1f })
                        b.Ball(C.White, new Vector3(s * (w + .04f), .0f, .24f - i * .18f), .09f, .13f, .11f, 6);
                for (int i = 0; i < 3; i++)
                    b.Ball(i % 2 == 0 ? C.White : C.Pale, new Vector3(0f, hgt + .08f, .20f - i * .22f), .11f, .12f, .13f, 7);
                body[seg] = Put(root.transform, "Body" + seg, b.Save($"Tet_Lan_Than{seg}_{main}"), _palette, new Vector3(0f, .52f, .55f - seg * .52f)).transform;
            }
            b = new Shape();
            b.Rod(second, Vector3.zero, new Vector3(0f, .42f, -.42f), .13f, .08f, 7);
            for (int i = 0; i < 9; i++)
                b.Ball(i % 2 == 0 ? C.White : C.Gold, new Vector3(Mathf.Cos(i * .7f) * .13f, .50f + (i % 3) * .09f, -.50f + Mathf.Sin(i * .7f) * .13f), .12f, .15f, .12f, 6);
            var tail = Put(root.transform, "Tail", b.Save("Tet_Lan_Duoi_" + main), _palette, new Vector3(0f, 1.02f, -2.25f));

            b = new Shape();
            b.Lathe(main, 9, 1f, 1f, .17f, .16f, .21f, .45f, .19f, .85f);
            b.Lathe(C.White, 9, 1f, 1f, .19f, .14f, .25f, .22f, .20f, .32f);
            b.Lathe(C.Gold, 9, 1f, 1f, .19f, .50f, .23f, .55f, .20f, .60f);
            b.Ball(C.Black, new Vector3(0f, .08f, .07f), .13f, .10f, .22f, 9);
            var legMesh = b.Save("Tet_Lan_Chan_" + main);
            var legs = new Transform[4];
            for (int i = 0; i < 4; i++)
                legs[i] = Put(root.transform, "Leg" + i, legMesh, _palette, new Vector3(i % 2 == 0 ? -.30f : .30f, 0f, i < 2 ? .55f : -1.75f)).transform;

            root.AddComponent<LionDance>().Configure(head.transform, jaw.transform, tail.transform, body, legs, phase);
            var box = new GameObject("Solid") { layer = 2 };
            box.transform.SetParent(root.transform, false);
            var bc = box.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, .9f, -.3f);
            bc.size = new Vector3(1.5f, 1.8f, 3.8f);
            return root;
        }

        #endregion

        #region Scene

        private static Vector3 Ring(float degrees, float radius, float y = 0f)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        private static void PlaceTree(Transform p, string name, Mesh wood, Mesh bloom, Vector3 pos, float yaw, float scale, float radius)
        {
            var t = Put(p, name, wood, _palette, pos, yaw, scale);
            Put(t.transform, "Hoa", bloom, _petalMat, Vector3.zero);
            if (radius > 0f) Solid(t, radius, 2.4f);
        }

        private static void Gate(Transform p, Kit k, Vector3 pos, float yaw)
        {
            var g = Put(p, "CongChao", k.arch, _palette, pos, yaw);
            Picture(g.transform, "Bien", Lit("Tet_Banner", "Tet_Banner", Color.white, false, .35f), new Vector3(0f, 5.98f, .645f), new Vector3(0f, 180f, 0f), 6.3f, 1.42f);
            // Read from the visitor's right to left, the first line hangs on their right
            Picture(g.transform, "CauDoi_1", Lit("Tet_CauDoi_Trai", "Tet_CauDoi_Trai", Color.white, false, .25f), new Vector3(-3.5f, 2.3f, .34f), new Vector3(0f, 180f, 0f), .72f, 2.9f);
            Picture(g.transform, "CauDoi_2", Lit("Tet_CauDoi_Phai", "Tet_CauDoi_Phai", Color.white, false, .25f), new Vector3(3.5f, 2.3f, .34f), new Vector3(0f, 180f, 0f), .72f, 2.9f);
            var hang = Put(g.transform, "Treo", null, null, Vector3.zero);
            hang.AddComponent<SwayMotion>().Configure(5f, 1.2f);
            foreach (float x in new[] { -2.3f, 2.3f }) Put(hang.transform, "DenLong", k.bigLantern, _glow, new Vector3(x, 4.2f, .1f));
            foreach (float x in new[] { -4.5f, 4.5f }) Put(hang.transform, "DayPhao", k.crackers, _palette, new Vector3(x, 4.85f, .3f), 0f, .95f);
            foreach (float x in new[] { -3.5f, 3.5f }) Solid(Put(g.transform, "Chan", null, null, new Vector3(x, 0f, 0f)), .6f, 3f);
        }

        /// <summary>Hanging rope of lanterns between two points, given in decoration space.</summary>
        private static void Garland(Transform p, Kit k, Vector3 a, Vector3 b, int count, float sag, int id)
        {
            var g = Put(p, "DayDen_" + id, null, null, Vector3.zero);
            var rope = new Shape();
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t));
            for (int i = 0; i < 12; i++) rope.Rod(C.DeepRed, At(i / 12f), At((i + 1) / 12f), .022f, .022f, 4);
            // Little pennants between the lanterns
            var along = (b - a).normalized;
            for (int i = 0; i < count * 3; i++)
            {
                var q = At((i + .5f) / (count * 3f));
                rope.Tri(q - along * .13f, q + along * .13f, q + Vector3.down * .34f, i % 2 == 0 ? C.Gold : C.Red, 1f, .8f);
            }
            Put(g.transform, "Day", rope.Save("Tet_Day_" + id), _palette, Vector3.zero, 0f, 1f, false);
            var hang = Put(g.transform, "Den", null, null, Vector3.zero);
            hang.AddComponent<SwayMotion>().Configure(7f, 1.5f);
            for (int i = 0; i < count; i++) Put(hang.transform, "DenLong", k.lantern, _glow, At((i + 1f) / (count + 1f)), i * 40f);
        }

        private static ParticleSystem Particles(Transform p, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        private static Material ParticleMat(string name, string tex, Color c, bool add)
        {
            string p = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, p);
            }
            m.SetTexture("_BaseMap", tex.StartsWith("Assets") ? AssetDatabase.LoadAssetAtPath<Texture2D>(tex) : Tex(tex));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Effects(Transform deco)
        {
            var petals = Particles(deco, "CanhHoaBay", ParticleMat("Tet_CanhHoaBay", "Tet_CanhHoa", Color.white, false));
            petals.gameObject.AddComponent<FollowPlayerAbove>();
            var m = petals.main;
            m.startLifetime = 9f;
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(.14f, .26f);
            m.startRotation3D = true;
            m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .84f, .16f), new Color(1f, .62f, .74f));
            m.maxParticles = 220;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.prewarm = true;
            var e = petals.emission;
            e.rateOverTime = 20f;
            var sh = petals.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(34f, 1f, 34f);
            var v = petals.velocityOverLifetime;
            v.enabled = true;
            v.x = new ParticleSystem.MinMaxCurve(-.9f, .3f);
            v.y = new ParticleSystem.MinMaxCurve(-1.35f, -.95f);
            v.z = new ParticleSystem.MinMaxCurve(-.4f, .5f);
            var rot = petals.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            petals.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Mesh;
            petals.GetComponent<ParticleSystemRenderer>().mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Meshes/Quad_1x1.asset");

            // Fireworks burst above the far side of the plaza, spark fountains stand by the gates
            var glow = ParticleMat("Tet_PhaoHoa", "Tet_Glow", Color.white, true);
            Color[] tone = { new Color(1f, .35f, .25f), new Color(1f, .85f, .3f), new Color(.45f, 1f, .55f), new Color(1f, .5f, .9f) };
            for (int i = 0; i < 4; i++)
            {
                var f = Particles(deco, "PhaoHoa_" + i, glow);
                f.transform.localPosition = Ring(160f - i * 23f, 19f, 9.5f + i % 2 * 1.6f);
                var fm = f.main;
                fm.duration = 4.4f + i * .7f;
                fm.startDelay = i * 1.1f;
                fm.startLifetime = new ParticleSystem.MinMaxCurve(.9f, 1.6f);
                fm.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 5.4f);
                fm.startSize = new ParticleSystem.MinMaxCurve(.22f, .42f);
                fm.startColor = new ParticleSystem.MinMaxGradient(tone[i], Color.Lerp(tone[i], Color.white, .5f));
                fm.gravityModifier = .22f;
                fm.maxParticles = 160;
                var fe = f.emission;
                fe.rateOverTime = 0f;
                fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
                var fs = f.shape;
                fs.shapeType = ParticleSystemShapeType.Sphere;
                fs.radius = .1f;
                var l = f.limitVelocityOverLifetime;
                l.enabled = true;
                l.dampen = .09f;
                l.limit = 1f;
                Fade(f);
            }
            foreach (var at in new[] { new Vector3(-5.6f, 0f, 14.6f), new Vector3(5.6f, 0f, 14.6f), new Vector3(-14.6f, 0f, 5.6f) })
            {
                var f = Particles(deco, "PhaoBong", glow);
                f.transform.localPosition = at + Vector3.up * .25f;
                f.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var fm = f.main;
                fm.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .95f);
                fm.startSpeed = new ParticleSystem.MinMaxCurve(3.4f, 5f);
                fm.startSize = new ParticleSystem.MinMaxCurve(.08f, .2f);
                fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .8f, .3f), new Color(1f, .97f, .75f));
                fm.gravityModifier = .8f;
                fm.maxParticles = 90;
                var fe = f.emission;
                fe.rateOverTime = 70f;
                var fs = f.shape;
                fs.shapeType = ParticleSystemShapeType.Cone;
                fs.angle = 11f;
                fs.radius = .04f;
                Fade(f);
            }
        }

        private static void Fade(ParticleSystem f)
        {
            var c = f.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .55f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
        }

        /// <summary>New Year Pokémon and the goat of the year, taken from the original models.</summary>
        private static void Guests(Transform deco)
        {
            void Pokemon(string file, Vector3 pos, float yaw, float height)
            {
                string path = $"{Root}/Models/{file}.glb";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) { Debug.LogWarning("[TetFestivalMapBuilder] No model " + path); return; }
                var hold = Put(deco, "Khach_" + file, null, null, pos, yaw);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, hold.transform);
                AnimationClip idle = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is AnimationClip c && c.name == "Idle_A") idle = c;
                Fit(go, height);
                if (idle == null) return;
                foreach (var old in go.GetComponentsInChildren<Animation>()) UnityEngine.Object.DestroyImmediate(old);
                // A looping copy, because clips inside a model file cannot be edited
                string cp = $"{Root}/Models/{file}_Idle.anim", kp = $"{Root}/Models/{file}.controller";
                var loop = UnityEngine.Object.Instantiate(idle);
                loop.legacy = false;
                var set = AnimationUtility.GetAnimationClipSettings(loop);
                set.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(loop, set);
                AssetDatabase.DeleteAsset(cp);
                AssetDatabase.CreateAsset(loop, cp);
                AssetDatabase.DeleteAsset(kp);
                var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(kp, loop);
                var an = go.GetComponent<Animator>();
                if (an == null) an = go.AddComponent<Animator>();
                an.runtimeAnimatorController = ctrl;
                an.applyRootMotion = false;
                Solid(hold, height * .35f, height);
            }
            void Prefab(string file, Vector3 pos, float yaw, float height)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Characters/ProfileModels/{file}.prefab");
                if (pf == null) { Debug.LogWarning("[TetFestivalMapBuilder] No prefab " + file); return; }
                var hold = Put(deco, "Khach_" + file, null, null, pos, yaw);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, hold.transform);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Fit(go, height);
                Solid(hold, .5f, height);
            }
            // Front lawn of the island, all turned to the camera side
            Pokemon("1090_HT_M_YanTuErXinNian", Ring(-74f, 6.9f, .08f), 150f, 1.7f);
            Pokemon("0947_HT_M_NuanNuanZhuXinNian", Ring(-58f, 7.1f, .08f), 140f, 1.3f);
            Pokemon("0471_HT_M_XinNianKaDiGou", Ring(-31f, 7.1f, .08f), 125f, 1.5f);
            Pokemon("0387_HT_M_MiChunJie", Ring(-15f, 6.9f, .08f), 115f, 1.9f);
            Prefab("HT_ZQ_ZuoQiShanYang", Ring(124f, 11.4f), 140f, 2.3f);
            Prefab("HT_ZJ_XinNianShiZhuangNv", Ring(-104f, 10.9f), 160f, 1.95f);
        }

        private static void Fit(GameObject go, float height)
        {
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            Bounds b = default;
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!any) b = r.bounds; else b.Encapsulate(r.bounds);
                any = true;
            }
            if (!any || b.size.y < .001f) return;
            float s = height / b.size.y;
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(0f, -(b.min.y - go.transform.position.y) * s, 0f);
        }

        private static void BuildScene()
        {
            MakePalette();
            var k = MakeKit();
            var scene = EditorSceneManager.OpenScene(CityScene, OpenSceneMode.Single);
            // Saved under the new name first, so the city itself is never touched
            EditorSceneManager.SaveScene(scene, ScenePath, false);

            // The city has its own gate to the festival, which must not come along
            var cityGate = GameObject.Find("Tet_CongVaoHoiXuan");
            if (cityGate != null) UnityEngine.Object.DestroyImmediate(cityGate);
            PlacePlayer(Plaza + Ring(-45f, 9f, .16f), 135f);

            RepaintGround();
            var deco = new GameObject("Tet_TrangTri").transform;
            deco.position = Plaza;

            // Middle: stage with the great mai tree
            var stage = Put(deco, "SanKhau", k.stage, _palette, Vector3.zero);
            Solid(stage, 5.1f, 30f); // tall, so its rounded ends are out of reach and nobody climbs up
            stage.GetComponentInChildren<CapsuleCollider>().center = Vector3.zero;
            PlaceTree(stage.transform, "CayMaiLon", k.bigWood, k.bigBloom, new Vector3(0f, 2.2f, 0f), 0f, .92f, 0f);
            for (int i = 0; i < 6; i++)
                Put(stage.transform, "DuaHau", k.melon, _palette, Ring(i * 60f + 30f, 4.25f, .95f), i * 60f, .8f);
            string[] words = { "Tet_Phuc", "Tet_Loc", "Tet_Tho" };
            for (int i = 0; i < 3; i++) // the three wishes stand on the side the camera sees
            {
                var d = Ring(-73f + i * 28f, 3.75f, 1.46f);
                var sign = Picture(stage.transform, words[i], Lit(words[i], words[i], Color.white, false, .3f), d, Vector3.zero, .95f, .95f);
                sign.transform.localRotation = Quaternion.LookRotation(-new Vector3(d.x, 0f, d.z)) * Quaternion.Euler(0f, 0f, 45f);
            }

            // Floor: bronze-drum medallions where the stairs come down, carpets towards the stage
            var drumMat = Lit("Tet_TrongDong", "Tet_TrongDong", Color.white, true);
            var carpet = Lit("Tet_Tham", "Tet_Tham", Color.white);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                Picture(deco, "TrongDong", drumMat, Ring(a, 13.1f, .045f), new Vector3(90f, -a, 0f), 5.4f, 5.4f);
                Picture(deco, "Tham", carpet, Ring(a, 7.55f, .115f), new Vector3(90f, 90f - a, 0f), 2.2f, 4.9f, new Vector2(1f, 1.2f));
            }
            Put(deco, "CanhHoaRoi", k.petals, _petalMat, Vector3.zero, 0f, 1f, false);

            // Gates on the two far stairs; the near stairs stay open so nothing blocks the view
            Gate(deco, k, new Vector3(0f, 0f, 16.3f), 180f);
            Gate(deco, k, new Vector3(-16.5f, 0f, 0f), 90f);

            // Lanterns around the ring
            float[] posts = { 109f, 135f, 161f, 199f, 225f, 254f, 286f, 315f, 344f, 16f, 45f, 71f };
            for (int i = 0; i < posts.Length; i++)
                if (i != 7) Solid(Put(deco, "CotDen", k.pole, _palette, Ring(posts[i], 15.7f)), .28f, 3f);
            int id = 0;
            for (int i = 0; i < posts.Length; i += 3)
            {
                if (i == 6) continue; // keep the view of the lions open
                Garland(deco, k, Ring(posts[i], 15.7f, 3.95f), Ring(posts[i + 1], 15.7f, 3.95f), 4, .55f, id++);
                Garland(deco, k, Ring(posts[i + 1], 15.7f, 3.95f), Ring(posts[i + 2], 15.7f, 3.95f), 4, .55f, id++);
            }

            // Lions and their drum, right where visitors arrive
            Lion(deco, "Lan_Do", Ring(-72f, 13.6f), 100f, C.Red, C.Gold, 0f);
            Lion(deco, "Lan_Vang", Ring(-30f, 13.4f), 165f, C.Orange, C.Red, 1.9f);
            var drum = Put(deco, "Trong", k.drum, _palette, Ring(-46f, 11.2f), 40f, 1.05f);
            Put(drum.transform, "Dui", k.sticks, _palette, Vector3.zero);
            Solid(drum, .8f, 1.6f);

            // Potted trees by every stair and gate
            float[] inner = { 115f, 137f, 159f, 203f, 225f, 247f };
            float[] pots = { 98f, 82f, 172f, 188f, 262f, 278f, 352f, 8f };
            for (int i = 0; i < pots.Length; i++)
            {
                bool mai = i % 2 == 0;
                PlaceTree(deco, mai ? "ChauMai" : "ChauDao", mai ? k.potMaiWood : k.potDaoWood, mai ? k.potMaiBloom : k.potDaoBloom, Ring(pots[i], i < 4 ? 14.4f : 15.4f), i * 53f, 1f, .5f);
            }
            for (int i = 0; i < 6; i++)
                PlaceTree(deco, "ChauMai", i % 2 == 0 ? k.potMaiWood : k.potDaoWood, i % 2 == 0 ? k.potMaiBloom : k.potDaoBloom, Ring(inner[i], 6.6f, .06f), i * 70f, .8f, .42f);

            // Trees on the lawns; the corner nearest the camera gets low things only
            var lawn = new (Vector3 p, bool mai, float s)[]
            {
                (new Vector3(-10.4f, .05f, 15.4f), true, 1f), (new Vector3(-17.6f, .05f, 9.4f), false, .95f), (new Vector3(-17.4f, .05f, 16.6f), true, 1.05f),
                (new Vector3(10.2f, .05f, 15.6f), false, 1f), (new Vector3(17.6f, .05f, 10f), true, .95f), (new Vector3(17.2f, .05f, 16.8f), false, 1.05f),
                (new Vector3(-17.6f, .05f, -9.4f), true, .95f), (new Vector3(-10.4f, .05f, -16.8f), false, .9f)
            };
            for (int i = 0; i < lawn.Length; i++)
                PlaceTree(deco, lawn[i].mai ? "CayMai" : "CayDao", lawn[i].mai ? k.maiWood : k.daoWood, lawn[i].mai ? k.maiBloom : k.daoBloom, lawn[i].p, i * 47f, lawn[i].s, .5f);
            Solid(Put(deco, "CayNeu", k.neu, _palette, new Vector3(-13.6f, .02f, 13.4f), 200f), .3f, 3f);

            // Offerings
            Solid(Put(deco, "BanhChung", k.chung, _palette, Ring(-45f, 6.9f, .08f), 45f, .95f), 1f, 1.4f);
            Solid(Put(deco, "NguQua", k.tray, _palette, Ring(-107f, 6.7f, .08f), 170f, 1.1f), .6f, 1.4f);
            Solid(Put(deco, "NguQua", k.tray, _palette, Ring(19f, 6.8f, .08f), 100f, 1.1f), .6f, 1.4f);

            Guests(deco);
            Effects(deco);
            foreach (var r in deco.GetComponentsInChildren<MeshRenderer>())
                if (r.GetComponentInParent<SwayMotion>() == null && r.GetComponentInParent<LionDance>() == null)
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);

            Atmosphere();
            Portal(deco.parent, k, new Vector3(-15.6f, -1.07f, -1.8f), 110f, "CenterCity", false);
            var hud = UnityEngine.Object.FindAnyObjectByType<MainGameHUDController>(FindObjectsInactive.Include);
            if (hud != null)
            {
                var so = new SerializedObject(hud);
                so.FindProperty("currentMapDisplayName").stringValue = MapTitle;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Visitors arrive on the plaza, between the lions and the great mai tree.</summary>
        private static void PlacePlayer(Vector3 pos, float yaw)
        {
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerMapController>();
            if (player == null) { Debug.LogError("[TetFestivalMapBuilder] No player in the scene"); return; }
            player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var cam = UnityEngine.Object.FindAnyObjectByType<PokeMaster.CameraSystem.OriginalGameCamera>();
            if (cam != null) cam.SnapToTarget();
        }

        /// <summary>Warm terracotta plaza and lighter roads. Only this scene's copy of the renderer changes.</summary>
        private static void RepaintGround()
        {
            foreach (var name in new[] { "Ground_Walkable", "Buildings_Structures" })
            {
                var go = GameObject.Find("CenterCity_Map/" + name);
                if (go == null) continue;
                var r = go.GetComponent<MeshRenderer>();
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (n.Contains("GuangChangDiBiao02")) mats[i] = Tint(mats[i], "Tet_San_Do", new Color(.96f, .80f, .76f), "Tet_GachDo", 2f);
                    else if (n.Contains("GuangChangDiBiao")) mats[i] = Tint(mats[i], "Tet_San_Vang", new Color(.96f, .90f, .80f), "Town_Paving", 2f);
                    else if (n.Contains("ZhuCheng_DiBiao")) mats[i] = Tint(mats[i], "Tet_Duong", new Color(1.55f, 1.42f, 1.30f), null, 1f);
                    else if (n.Contains("ZhuCheng_Cao_Mat")) mats[i] = Tint(mats[i], "Tet_Co", new Color(1.18f, 1.12f, .95f), null, 1f);
                }
                r.sharedMaterials = mats;
            }
        }

        private static Material Tint(Material from, string name, Color c, string tex, float tiles)
        {
            string p = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                m = new Material(from);
                AssetDatabase.CreateAsset(m, p);
            }
            else m.CopyPropertiesFromMaterial(from);
            m.SetColor("_BaseColor", c);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", Tex(tex));
                m.SetTextureScale("_BaseMap", Vector2.one * tiles);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Atmosphere()
        {
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, .91f, .74f);
                    l.intensity = 1.45f;
                }
            RenderSettings.ambientSkyColor = new Color(.80f, .74f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.72f, .60f, .56f);
            RenderSettings.ambientGroundColor = new Color(.42f, .32f, .28f);
            RenderSettings.fogColor = new Color(1f, .84f, .72f);
        }

        /// <summary>Small red gate with a glowing doorway. Walking in changes the map.</summary>
        private static void Portal(Transform parent, Kit k, Vector3 pos, float yaw, string target, bool sign)
        {
            var g = Put(parent, sign ? "Tet_CongVaoHoiXuan" : "Tet_CongVe", k.arch, _palette, pos, yaw, .52f);
            Picture(g.transform, "Bien", Lit(sign ? "Tet_HoiXuan" : "Tet_VeThanh", sign ? "Tet_HoiXuan" : "Tet_VeThanh", Color.white, false, .35f), new Vector3(0f, 5.98f, .645f), new Vector3(0f, 180f, 0f), 6.2f, 1.42f);
            var hang = Put(g.transform, "Treo", null, null, Vector3.zero);
            hang.AddComponent<SwayMotion>().Configure(6f, 1.3f);
            foreach (float x in new[] { -4.5f, 4.5f }) Put(hang.transform, "DenLong", k.bigLantern, _glow, new Vector3(x, 4.8f, .2f), 0f, 1.2f);
            Picture(g.transform, "AnhSang", ParticleMat("Tet_CuaSang", "Tet_Glow", new Color(1f, .78f, .30f, .85f), true), new Vector3(0f, 2.1f, 0f), new Vector3(0f, 180f, 0f), 7.4f, 5.6f);
            foreach (float x in new[] { -3.5f, 3.5f }) Solid(Put(g.transform, "Chan", null, null, new Vector3(x, 0f, 0f)), .7f, 4f);
            var t = Put(g.transform, "Portal_To_" + target, null, null, new Vector3(0f, 1.8f, 0f));
            var box = t.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4.6f, 4f, 1.6f);
            t.AddComponent<MapPortalTrigger>().Configure(target);
        }

        private static void AddEntrance(string scenePath, Vector3 pos, float yaw)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var old = GameObject.Find("Tet_CongVaoHoiXuan");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var k = new Kit
            {
                arch = AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Meshes/Tet_Gate.asset"),
                bigLantern = AssetDatabase.LoadAssetAtPath<Mesh>($"{Root}/Meshes/Tet_DenLongLon.asset")
            };
            Portal(null, k, pos, yaw, "TetFestival", true);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        #endregion
    }
}
