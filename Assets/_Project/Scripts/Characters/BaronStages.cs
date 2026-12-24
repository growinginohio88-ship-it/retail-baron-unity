using System.Collections.Generic;
using UnityEngine;

namespace RetailBaron.Characters
{
    /// <summary>
    /// The Baron's career, told by his clothes (WO-03). One rig, one face: each
    /// stage shows, hides or re-dyes parts of the same tailored model, so he is
    /// recognisably the same person from shopkeeper to icon.
    ///   1 shirt sleeves and apron · 2 waistcoat · 3 jacket, first grey, watch
    ///   4 tailcoat, red trousers, monocle · 5 the full icon, untouched
    /// </summary>
    public static class BaronStages
    {
        public const int Count = 5;

        public static int StageForRank(int rank) =>
            rank <= 1 ? 1 : rank <= 3 ? 2 : rank <= 5 ? 3 : rank <= 7 ? 4 : 5;

        static readonly Color Linen = new Color(0.93f, 0.89f, 0.80f);
        static readonly Color Charcoal = new Color(0.13f, 0.12f, 0.13f);
        static readonly Color Walnut = new Color(0.26f, 0.15f, 0.09f);
        static readonly Color CandyRed = new Color(0.76f, 0.06f, 0.10f);
        const float JacketHem = 0.93f; // metres above the floor: no swallowtails before stage 4

        static bool Wears(string part, int stage)
        {
            switch (part)
            {
                case "BaronHat": case "BaronHatBand": case "BaronPocketSquare": return stage >= 5;
                case "BaronMonocle": case "BaronMonocleGlass": return stage >= 4;
                case "BaronLapels": case "BaronGold": return stage >= 3;
                case "BaronWaistcoat": return stage >= 2;
                default: return true;
            }
        }

        /// <summary>Optional runtime colour dye per Baron garment part and career stage (1..5).
        /// RB-B02.3: BaronHair returns null across all five stages so the icon model's warm
        /// espresso-chestnut hair and moustache stay consistent (resolves the 2.9.1 stage 3/4
        /// grey-hair mismatch against stage 5).</summary>
        public static Color? Dye(string part, int stage)
        {
            switch (part)
            {
                case "BaronCoat": return stage <= 2 ? Linen : stage == 3 ? Walnut : (Color?)null; // shirt sleeves, then a brown jacket
                case "BaronWaistcoat": return stage == 2 ? CandyRed : (Color?)null;
                case "BaronLapels": return stage == 3 ? Walnut * 0.75f : (Color?)null;
                case "BaronPants": return stage <= 3 ? Charcoal : (Color?)null;
                case "BaronHair": return null;
                default: return null;
            }
        }

        /// <summary>Dress a spawned cast Baron. Safe to call again as he is promoted.</summary>
        public static void Apply(GameObject baron, int stage)
        {
            if (baron == null) return;
            stage = Mathf.Clamp(stage, 1, Count);
            var mpb = new MaterialPropertyBlock();
            foreach (var r in baron.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int lod = r.name.IndexOf("_LOD", System.StringComparison.Ordinal);
                string part = lod > 0 ? r.name.Substring(0, lod) : r.name;
                if (!part.StartsWith("Baron") || part == "BaronBody") continue;
                r.gameObject.SetActive(Wears(part, stage));
                if (part == "BaronCoat" || part == "BaronGold") Hem(r, stage <= 3);
                var dye = Dye(part, stage);
                if (dye == null) { r.SetPropertyBlock(null); continue; }
                mpb.Clear();
                mpb.SetColor("_BaseColor", dye.Value);
                mpb.SetColor("_SheenColor", Color.Lerp(dye.Value, Color.white, 0.35f));
                r.SetPropertyBlock(mpb);
            }
            Extra(baron, "BaronApron", stage == 1, BuildApron);
            Extra(baron, "BaronPocketWatch", stage == 3, BuildPocketWatch);
        }

        static readonly Dictionary<Mesh, Mesh> _hemmed = new Dictionary<Mesh, Mesh>();

        /// <summary>Take the tails off (or give them back): the same coat mesh with
        /// everything under the waist hem folded away.</summary>
        static void Hem(SkinnedMeshRenderer r, bool shortCoat)
        {
            var mesh = r.sharedMesh;
            if (mesh == null) return;
            if (!shortCoat)
            {
                foreach (var kv in _hemmed) if (kv.Value == mesh) { r.sharedMesh = kv.Key; return; }
                return;
            }
            if (_hemmed.ContainsValue(mesh) || !mesh.isReadable) return;
            if (!_hemmed.TryGetValue(mesh, out var cut) || cut == null)
            {
                cut = Object.Instantiate(mesh); cut.name = mesh.name + "_Hemmed";
                var v = cut.vertices;
                for (int s = 0; s < cut.subMeshCount; s++)
                {
                    var tris = cut.GetTriangles(s); var keep = new List<int>(tris.Length);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        // Sleeves and cuffs hang below the hem too: only the body panel is cut.
                        bool body = Mathf.Abs(v[tris[i]].x) < 0.24f;
                        if (body && v[tris[i]].y < JacketHem && v[tris[i + 1]].y < JacketHem && v[tris[i + 2]].y < JacketHem) continue;
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                    }
                    cut.SetTriangles(keep, s);
                }
                for (int i = 0; i < v.Length; i++) if (Mathf.Abs(v[i].x) < 0.24f && v[i].y < JacketHem) v[i].y = JacketHem;
                cut.vertices = v;
                _hemmed[mesh] = cut;
            }
            r.sharedMesh = cut;
        }

        static void Extra(GameObject baron, string name, bool worn, System.Action<GameObject, Transform> build)
        {
            Transform have = null;
            foreach (var t in baron.GetComponentsInChildren<Transform>(true)) if (t.name == name) { have = t; break; }
            if (have == null)
            {
                if (!worn) return;
                var animator = baron.GetComponentInChildren<Animator>();
                var bone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
                if (bone == null) return;
                var go = new GameObject(name);
                go.transform.SetPositionAndRotation(baron.transform.position, baron.transform.rotation);
                go.transform.localScale = baron.transform.lossyScale;
                build(go, baron.transform);
                go.transform.SetParent(bone, true);
                have = go.transform;
            }
            have.gameObject.SetActive(worn);
        }

        static readonly Dictionary<(Color32, int, int), Material> _clothCache =
            new Dictionary<(Color32, int, int), Material>();

        static Material Cloth(Color c, float smooth = 0.25f, float metal = 0f)
        {
            var key = ((Color32)c, Mathf.RoundToInt(smooth * 100f), Mathf.RoundToInt(metal * 100f));
            if (_clothCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            _clothCache[key] = m;
            return m;
        }

        /// <summary>A curved cloth panel hung on the torso's front (radii in metres).</summary>
        static void Panel(GameObject parent, string name, float yTop, float yBottom, float halfTop, float halfBottom,
            Vector2 radiusTop, Vector2 radiusBottom, float centreZ, Material mat)
        {
            const int cols = 12, rows = 6;
            var verts = new Vector3[(cols + 1) * (rows + 1)]; var tris = new int[cols * rows * 12];
            int k = 0;
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float v = r / (float)rows, a = Mathf.Lerp(-1f, 1f, c / (float)cols) * Mathf.Lerp(halfTop, halfBottom, v);
                    var rad = Vector2.Lerp(radiusTop, radiusBottom, v);
                    verts[r * (cols + 1) + c] = new Vector3(rad.x * Mathf.Sin(a), Mathf.Lerp(yTop, yBottom, v), centreZ + rad.y * Mathf.Cos(a));
                }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int a = r * (cols + 1) + c, b = a + 1, d = a + cols + 1, e = d + 1;
                    foreach (int i in new[] { a, b, e, a, e, d, a, e, b, a, d, e }) tris[k++] = i; // both faces
                }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            var normals = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) normals[i] = new Vector3(verts[i].x, 0.05f, verts[i].z - centreZ).normalized;
            mesh.normals = normals; mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void BuildApron(GameObject apron, Transform baron)
        {
            var red = Cloth(new Color(0.757f, 0.153f, 0.176f)); // Baron Deco candy red
            var gold = Cloth(new Color(0.851f, 0.643f, 0.255f), 0.55f, 0.45f);
            var cream = Cloth(new Color(0.980f, 0.953f, 0.890f), 0.22f, 0f);
            Panel(apron, "ApronBib", 1.36f, 1.05f, 0.60f, 0.92f, new Vector2(0.205f, 0.175f), new Vector2(0.212f, 0.188f), 0.0f, red);
            // RB-B02.3: tightened waist ribbon arc (1.02 rad, was 1.5 rad) so the gold tie hugs the apron cleanly without floating wings.
            Panel(apron, "ApronTie", 1.072f, 1.036f, 1.02f, 1.02f, new Vector2(0.214f, 0.190f), new Vector2(0.214f, 0.190f), 0.0f, gold);
            Panel(apron, "ApronSkirt", 1.05f, 0.66f, 1.00f, 0.96f, new Vector2(0.213f, 0.189f), new Vector2(0.240f, 0.220f), 0.0f, red);
            // Tailored front pocket with brass lip so the starter apron reads handcrafted at close-up and phone zoom.
            Panel(apron, "ApronPocket", 0.96f, 0.80f, 0.46f, 0.44f, new Vector2(0.225f, 0.201f), new Vector2(0.233f, 0.210f), 0.0f, cream);
            Panel(apron, "ApronPocketTrim", 0.968f, 0.952f, 0.48f, 0.48f, new Vector2(0.227f, 0.203f), new Vector2(0.227f, 0.203f), 0.0f, gold);
        }

        static void BuildPocketWatch(GameObject watch, Transform baron)
        {
            var gold = Cloth(new Color(0.88f, 0.67f, 0.26f), 0.75f, 0.85f);
            void Bit(PrimitiveType type, Vector3 at, Vector3 size, Quaternion rot)
            {
                var go = GameObject.CreatePrimitive(type);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(watch.transform, false);
                go.transform.localPosition = at; go.transform.localRotation = rot; go.transform.localScale = size;
                go.GetComponent<MeshRenderer>().sharedMaterial = gold;
            }
            Bit(PrimitiveType.Cylinder, new Vector3(0.095f, 1.10f, 0.205f), new Vector3(0.050f, 0.006f, 0.050f), Quaternion.Euler(84f, 20f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float u = i / 6f;
                Bit(PrimitiveType.Sphere, new Vector3(Mathf.Lerp(0.09f, 0.005f, u), 1.135f - 0.03f * Mathf.Sin(u * Mathf.PI), Mathf.Lerp(0.203f, 0.213f, u)),
                    Vector3.one * 0.011f, Quaternion.identity);
            }
        }
    }
}
