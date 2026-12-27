using System.Collections.Generic;
using UnityEngine;

namespace EjectionSeats
{
    /// <summary>
    /// Holds the seats of one cockpit until the jettisoned canopy is out of their way, and no longer: every physics
    /// step it flies seat and canopy a second ahead and opens as soon as the two never meet. All seats that are due
    /// then fire on the same step.
    /// </summary>
    public class CanopyGate
    {
        const float BodyRadius = 0.42f;            // seat + kerbal, across the escape direction
        const float Above = 0.95f, Below = 0.55f;  // along it, from the kerbal's origin
        const int MaxPoints = 160;

        readonly Part part;
        readonly Rigidbody canopy;
        readonly float maxWait;
        readonly bool together;          // no time between seats: wait until the whole crew is strapped in
        readonly List<Vector3> points = new List<Vector3>();     // canopy outline, in the canopy's space
        readonly List<EjectionSequence> riders = new List<EjectionSequence>();
        int expected = int.MaxValue;     // seats that will report in; known once everyone has left the crew list
        float firstCheck = -1f, lastCheck = -1f;
        public float OpenedAt { get; private set; }

        public CanopyGate(Part part, GameObject debris, float maxWait, bool together)
        {
            OpenedAt = -1f;
            this.part = part;
            this.maxWait = maxWait;
            this.together = together;
            canopy = debris != null ? debris.GetComponent<Rigidbody>() : null;
            if (canopy == null) return;
            var all = new List<Vector3>();
            foreach (var mf in debris.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                Matrix4x4 m = debris.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) all.Add(m.MultiplyPoint3x4(v));
            }
            int step = Mathf.Max(1, all.Count / MaxPoints);
            for (int i = 0; i < all.Count; i += step) points.Add(all[i]);
        }

        public void Expect(int seats) { expected = seats; }

        /// <summary>Called by every strapped-in kerbal on each physics step; true once the seats may fire.</summary>
        public bool Open(EjectionSequence rider)
        {
            if (OpenedAt >= 0f) return true;
            if (!riders.Contains(rider)) riders.Add(rider);
            float now = Time.fixedTime;
            if (firstCheck < 0f) firstCheck = now;
            if (now == lastCheck) return false;
            lastCheck = now;
            bool late = now - firstCheck >= maxWait;
            if (!late && ((together && riders.Count < expected) || !AllClear())) return false;
            OpenedAt = now;
            Log.Dbg("canopy clear after " + (now - firstCheck).ToString("F2") + " s" + (late ? " (longest wait reached)" : ""));
            return true;
        }

        bool AllClear()
        {
            if (canopy == null || part == null || part.rb == null) return true;
            foreach (var r in riders)
            {
                if (r == null) continue;
                Vector3 origin, dir;
                if (!r.EscapePath(out origin, out dir)) continue;
                Vector3 vel = canopy.velocity - part.rb.GetPointVelocity(canopy.position);
                float vUp = Vector3.Dot(vel, dir);
                Vector3 vSide = vel - dir * vUp;
                foreach (var lp in points)
                {
                    Vector3 d = canopy.transform.TransformPoint(lp) - origin;
                    float h = Vector3.Dot(d, dir);
                    Vector3 side = d - dir * h;
                    for (float t = 0f; t < 1f; t += 0.025f)
                    {
                        float gap = h + vUp * t - r.TravelAfter(t);
                        if (gap < -Below) break;             // the seat is past this bit of canopy
                        if (gap < Above && (side + vSide * t).sqrMagnitude < BodyRadius * BodyRadius) return false;
                    }
                }
            }
            return true;
        }
    }

    /// <summary>
    /// The hull and canopy meshes are only an outer skin, so a piece cut from one is invisible from below. This gives
    /// jettisoned pieces an inner skin and closes the edge between the two.
    /// </summary>
    public static class CanopyLining
    {
        const float Thickness = 0.014f;   // metres
        static readonly Dictionary<Material, Material> insides = new Dictionary<Material, Material>();
        static Material rim;

        public static void Apply(GameObject debris)
        {
            foreach (var mf in debris.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                try { Line(mf, r, mf.transform); }
                catch (System.Exception e) { Log.Warn("canopy lining failed on " + mf.name + ": " + e.Message); }
            }
        }

        static Material Inside(Material m)
        {
            Material i;
            if (m == null) return null;
            if (insides.TryGetValue(m, out i) && i != null) return i;
            i = new Material(m);
            if (i.renderQueue < 2500 && i.HasProperty("_Color")) { Color c = i.color; i.color = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, c.a); }   // unlit cabin side
            insides[m] = i;
            return i;
        }

        /// <summary>The same for the hull a hole was cut in. Not a child of the part, so nothing takes it for its outer hull.</summary>
        public static void Hull(MeshFilter mf, MeshRenderer r, Part part)
        {
            var go = new GameObject("EjectionSeat_HullLining");
            go.AddComponent<EjectionGenerated>();
            go.transform.position = mf.transform.position; go.transform.rotation = mf.transform.rotation;
            go.transform.localScale = mf.transform.lossyScale;
            go.AddComponent<FollowPart>().target = mf.transform;
            var l = go.AddComponent<HullLining>();
            l.mf = mf; l.r = r;
        }

        class HullLining : MonoBehaviour
        {
            public MeshFilter mf; public MeshRenderer r;
            Renderer[] made;

            System.Collections.IEnumerator Start()
            {
                yield return null; yield return null;   // not on top of the cutting itself
                if (mf == null || r == null) yield break;
                try { Line(mf, r, transform); }
                catch (System.Exception e) { Log.Warn("hull lining failed on " + mf.name + ": " + e.Message); }
                made = GetComponentsInChildren<Renderer>();
            }

            void Update()
            {
                if (made == null) return;
                // from a seat inside, the hull has to stay see-through or it would cover the windows
                bool show = r != null && r.enabled && (CameraManager.Instance == null ||
                    (CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.IVA && CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Internal));
                foreach (var m in made) if (m != null && m.enabled != show) m.enabled = show;
            }
        }

        static void Line(MeshFilter mf, MeshRenderer r, Transform parent)
        {
            Mesh src = mf.sharedMesh;
            Vector3[] p = src.vertices, n = src.normals; Vector4[] tan = src.tangents; Vector2[] uv = src.uv;
            if (n.Length != p.Length) return;
            Vector3 sc = mf.transform.lossyScale;
            float thick = Thickness / Mathf.Max(1e-4f, (Mathf.Abs(sc.x) + Mathf.Abs(sc.y) + Mathf.Abs(sc.z)) / 3f);
            float cell = thick * 0.1f;

            // vertices at the same place share one direction, so the inner skin stays in one piece
            var weld = new Dictionary<Vector3, int>(); var id = new int[p.Length]; var sum = new List<Vector3>();
            for (int i = 0; i < p.Length; i++)
            {
                var key = new Vector3(Mathf.Round(p[i].x / cell), Mathf.Round(p[i].y / cell), Mathf.Round(p[i].z / cell));
                int w;
                if (!weld.TryGetValue(key, out w)) { w = sum.Count; weld[key] = w; sum.Add(Vector3.zero); }
                id[i] = w; sum[w] += n[i];
            }
            var vp = new List<Vector3>(); var vn = new List<Vector3>(); var vt = new List<Vector4>(); var vu = new List<Vector2>();
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 d = sum[id[i]].sqrMagnitude > 1e-6f ? sum[id[i]].normalized : n[i];
                vp.Add(p[i] - d * thick); vn.Add(-n[i]);
                vt.Add(tan.Length == p.Length ? new Vector4(tan[i].x, tan[i].y, tan[i].z, -tan[i].w) : new Vector4(1f, 0f, 0f, 1f));
                vu.Add(uv.Length == p.Length ? uv[i] : Vector2.zero);
            }
            var subs = new List<List<int>>(); var mats = new List<Material>();
            var edges = new Dictionary<long, int[]>();   // edges used by one triangle only: the rim
            var own = r.sharedMaterials;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                if (src.GetTopology(s) != MeshTopology.Triangles || own.Length == 0) continue;
                int[] t = src.GetTriangles(s);
                if (t.Length == 0) continue;
                var back = new List<int>(t.Length);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    back.Add(t[i]); back.Add(t[i + 2]); back.Add(t[i + 1]);
                    for (int e = 0; e < 3; e++)
                    {
                        int a = t[i + e], b = t[i + (e + 1) % 3], ia = id[a], ib = id[b];
                        if (ia == ib) continue;
                        long k = ia < ib ? ((long)ia << 32) | (uint)ib : ((long)ib << 32) | (uint)ia;
                        edges[k] = edges.ContainsKey(k) ? null : new[] { a, b };
                    }
                }
                subs.Add(back); mats.Add(Inside(own[Mathf.Min(s, own.Length - 1)]));
            }
            var rimTris = new List<int>();
            foreach (var e in edges.Values)
            {
                if (e == null) continue;
                Vector3 a = p[e[0]], b = p[e[1]], a2 = vp[e[0]], b2 = vp[e[1]];
                Vector3 o = Vector3.Cross(b - a, n[e[0]]).normalized;
                for (int side = 0; side < 2; side++)      // seen from both sides
                {
                    int q = vp.Count; Vector3 nn = side == 0 ? o : -o;
                    vp.Add(a); vp.Add(b); vp.Add(b2); vp.Add(a2);
                    for (int i = 0; i < 4; i++) { vn.Add(nn); vt.Add(new Vector4(1f, 0f, 0f, 1f)); vu.Add(Vector2.zero); }
                    if (side == 0) rimTris.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); else rimTris.AddRange(new[] { q, q + 2, q + 1, q, q + 3, q + 2 });
                }
            }
            if (rimTris.Count > 0)
            {
                if (rim == null) rim = MatLib.Solid(new Color(0.24f, 0.25f, 0.26f), 0.3f);
                subs.Add(rimTris); mats.Add(rim);
            }
            var m = new Mesh { name = src.name + "_lining" };
            if (vp.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(vp); m.SetNormals(vn); m.SetTangents(vt); m.SetUVs(0, vu);
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds();
            var go = new GameObject("lining"); go.layer = mf.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var lr = go.AddComponent<MeshRenderer>();
            lr.sharedMaterials = mats.ToArray();
            var none = new MaterialPropertyBlock(); none.SetColor("_EmissiveColor", Color.black); lr.SetPropertyBlock(none);   // no cabin lights
        }
    }
}
