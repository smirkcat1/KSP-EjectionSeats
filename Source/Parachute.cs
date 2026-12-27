using System;
using System.Collections.Generic;
using UnityEngine;

namespace EjectionSeats
{
    /// <summary>
    /// Parachute = a canopy taken from a real stock parachute part (so ReStock / texture packs restyle it),
    /// hung on custom suspension lines and risers sized for a kerbal.
    /// Local frame: origin at the riser confluence (kerbal's shoulders), +Y toward the canopy.
    ///   root
    ///    |- canopy  (at the hem centre; ChuteRig animates its scale)
    ///    |- lines   (suspension lines + risers; ChuteRig scales X/Z with the canopy)
    /// Falls back to a procedural round canopy if no stock parachute model can be read.
    /// </summary>
    public static class ParachuteModel
    {
        class StockCanopy
        {
            public Mesh mesh;          // hem centre at origin, hem radius 1, dome toward +Y
            public Material[] mats;
        }

        static readonly Dictionary<string, StockCanopy> cache = new Dictionary<string, StockCanopy>();

        public static GameObject Build(SeatVariant v, EjectionSettings S) { return Build(v, S, null); }

        /// <param name="sourceVessel">If it carries a parachute part of the chosen type, that live part's canopy
        /// (with any runtime texture switching - TexturesUnlimited, B9PartSwitch, part variants...) is used.</param>
        public static GameObject Build(SeatVariant v, EjectionSettings S, Vessel sourceVessel)
        {
            float R = S.chuteDiameter * 0.5f;
            float riserLen = 0.75f;
            float lineLen = S.chuteDiameter * 1.05f;
            float hemY = riserLen + Mathf.Sqrt(Mathf.Max(0.1f, lineLen * lineLen - R * R));

            // root origin = riser confluence (top of the risers); canopy hem sits hemY - riserLen above it
            var root = new GameObject("EjectionSeat_Parachute");
            root.AddComponent<EjectionGenerated>();
            var canopy = new GameObject("canopy");
            canopy.transform.SetParent(root.transform, false);
            canopy.transform.localPosition = new Vector3(0f, hemY - riserLen, 0f);

            // canopy: first stock part that works, else procedural
            var candidates = new List<string>();
            if (!string.IsNullOrEmpty(S.chutePart)) candidates.Add(S.chutePart);
            if (!string.IsNullOrEmpty(v.chutePart)) candidates.Add(v.chutePart);
            candidates.AddRange(new[] { "parachuteSingle", "parachuteRadial", "parachuteLarge" });
            StockCanopy sc = null;
            foreach (var name in candidates)
            {
                // 1) a live copy of this parachute on the craft (runtime texture/variant changes)
                Part live = FindLiveParachute(sourceVessel, name);
                if (live != null)
                {
                    sc = GetCanopy("live:" + live.persistentId, live.transform, SpecOf(live));
                    if (sc != null) { Log.Dbg("chute canopy from live part '" + name + "' on " + sourceVessel.vesselName); break; }
                }
                // 2) the part as loaded (ReStock, texture packs, TextureReplacer all apply here)
                sc = GetStock(name);
                if (sc != null) { Log.Dbg("chute canopy from part '" + name + "'"); break; }
            }
            var dome = new GameObject("dome");
            dome.transform.SetParent(canopy.transform, false);
            if (sc != null)
            {
                dome.transform.localScale = Vector3.one * R;
                dome.AddComponent<MeshFilter>().sharedMesh = sc.mesh;
                dome.AddComponent<MeshRenderer>().sharedMaterials = sc.mats;
            }
            else
            {
                dome.AddComponent<MeshFilter>().sharedMesh = ProceduralCanopy(v, R);
                dome.AddComponent<MeshRenderer>().sharedMaterials = new[]
                {
                    MatLib.Solid(v.chuteA, 0.12f, MatLib.Canvas),
                    MatLib.Solid(v.chuteB, 0.12f, MatLib.Canvas),
                };
            }

            // connector links where the suspension lines gather (riser tops); lines/risers are drawn live by ChuteRig
            var kit = new MeshKit(1);
            kit.Sphere(new Vector3(-ChuteRig.LinkSpread, 0f, 0f), 0.022f, 8);
            kit.Sphere(new Vector3(ChuteRig.LinkSpread, 0f, 0f), 0.022f, 8);
            var links = new GameObject("links");
            links.transform.SetParent(root.transform, false);
            links.AddComponent<MeshFilter>().sharedMesh = kit.Build("EjectionSeat_ChuteLinks");
            links.AddComponent<MeshRenderer>().sharedMaterial = MatLib.Solid(new Color(0.35f, 0.35f, 0.37f), 0.6f);

            var rig = root.AddComponent<ChuteRig>();
            rig.riserLen = riserLen;
            rig.hemRadius = R * 0.97f;
            rig.lineCount = Mathf.Max(8, v.gores);
            return root;
        }

        /// <summary>
        /// Instantiates a stock parachute part model, poses it fully deployed, bakes the canopy into a
        /// static mesh (dropping the stock cords below the hem) and normalises it to hem radius 1.
        /// </summary>
        /// <summary>Removes scripts, cloth, physics and colliders from a model copy (dependents first).</summary>
        public static void StripForBake(GameObject go)
        {
            foreach (var j in go.GetComponentsInChildren<Joint>(true)) UnityEngine.Object.DestroyImmediate(j);
            foreach (var c in go.GetComponentsInChildren<Cloth>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null) { try { UnityEngine.Object.DestroyImmediate(mb); } catch { } }
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
        }

        /// <summary>What the bake needs to know about a parachute part, from whichever module drives it.</summary>
        class ChuteSpec
        {
            public string canopy, semi, full, source;
        }

        /// <summary>
        /// Stock ModuleParachute, or RealChute's RealChuteModule (which replaces ModuleParachute on every parachute,
        /// stock ones included). RealChute is read from the part's config, so no reference to its assembly is needed.
        /// </summary>
        static ChuteSpec SpecOf(Part p)
        {
            if (p == null) return null;
            var mp = p.FindModuleImplementing<ModuleParachute>();
            if (mp != null)
                return new ChuteSpec { canopy = string.IsNullOrEmpty(mp.canopyName) ? "canopy" : mp.canopyName,
                                       semi = mp.semiDeployedAnimation, full = mp.fullyDeployedAnimation, source = "ModuleParachute" };
            try
            {
                ConfigNode cfg = p.partInfo != null ? p.partInfo.partConfig : null;
                if (cfg == null) return null;
                foreach (ConfigNode m in cfg.GetNodes("MODULE"))
                {
                    if (m.GetValue("name") != "RealChuteModule") continue;
                    ConfigNode chute = m.GetNode("PARACHUTE");
                    if (chute == null || !chute.HasValue("parachuteName")) continue;
                    return new ChuteSpec { canopy = chute.GetValue("parachuteName"), semi = chute.GetValue("preDeploymentAnimation"),
                                           full = chute.GetValue("deploymentAnimation"), source = "RealChute" };
                }
            }
            catch (Exception e) { Log.Dbg("reading RealChute config failed: " + e.Message); }
            return null;
        }

        static Part FindLiveParachute(Vessel v, string partName)
        {
            if (v == null || v.parts == null) return null;
            foreach (var p in v.parts)
                if (p != null && p.partInfo != null && p.partInfo.name == partName && SpecOf(p) != null)
                    return p;
            return null;
        }

        /// <summary>Bakes the stock canopies a seat may use ahead of time (the first bake costs a frame mid-ejection).</summary>
        public static void Prewarm(EjectionSettings s)
        {
            var names = new HashSet<string> { "parachuteSingle", "parachuteRadial", "parachuteLarge" };
            if (!string.IsNullOrEmpty(s.chutePart)) names.Add(s.chutePart);
            foreach (var v in SeatVariant.All) if (!string.IsNullOrEmpty(v.chutePart)) names.Add(v.chutePart);
            foreach (var n in names) GetStock(n);
        }

        static StockCanopy GetStock(string partName)
        {
            StockCanopy sc;
            if (cache.TryGetValue(partName, out sc)) return sc;
            AvailablePart ap = PartLoader.getPartInfoByName(partName);
            if (ap == null || ap.partPrefab == null) { cache[partName] = null; return null; }
            sc = GetCanopy(partName, ap.partPrefab.transform, SpecOf(ap.partPrefab));
            cache[partName] = sc;
            return sc;
        }

        const float CollapsedRatio = 2f;        // canopy height / hem radius above which it counts as not deployed
        const float MinDeployedRadius = 0.4f;   // metres: anything smaller is a packed canopy, not an open one

        /// <summary>
        /// Samples the part's deploy animations at their end on the baking copy. Returns how many clips were sampled.
        /// KSP puts a model's animations under the part's "model" transform, so they normally come along with the copy;
        /// if a part (or a mod) keeps them elsewhere on the part, the clips are replayed on a stand-in for the part root
        /// that holds the copy, so the clips' paths ("model/...") still resolve. Clips not named by the module are
        /// found by name (deploy / full / inflate / open).
        /// </summary>
        static int PoseDeployed(GameObject copy, Transform partRoot, Transform model, ChuteSpec mp)
        {
            int n = 0;
            foreach (var anim in copy.GetComponentsInChildren<Animation>(true))
            {
                n += SampleEnd(anim, mp);
                anim.enabled = false;
            }
            if (n > 0) return n;

            // animations that live on the part but outside its model (not on any attached child part)
            foreach (var src in partRoot.GetComponentsInChildren<Animation>(true))
            {
                if (src == null || src.transform.IsChildOf(model) && model != partRoot) continue;   // those came with the copy
                if (src.GetComponentInParent<Part>() != null && src.GetComponentInParent<Part>().transform != partRoot) continue;
                string rel = PathFrom(partRoot, src.transform);
                if (rel == null) continue;
                var stand = new GameObject("EjectionSeat_BakeRoot");
                string modelName = copy.name;
                copy.name = model.name;
                copy.transform.SetParent(stand.transform, false);
                try
                {
                    Transform host = rel.Length == 0 ? stand.transform : stand.transform.Find(rel);
                    if (host == null) continue;
                    var a = host.gameObject.AddComponent<Animation>();
                    foreach (AnimationState st in src)
                        if (st != null && st.clip != null && a.GetClip(st.name) == null) a.AddClip(st.clip, st.name);
                    n += SampleEnd(a, mp);
                    UnityEngine.Object.DestroyImmediate(a);
                }
                catch (Exception e) { Log.Dbg("replaying parachute animation failed: " + e.Message); }
                finally
                {
                    copy.transform.SetParent(null, true);
                    copy.name = modelName;
                    UnityEngine.Object.DestroyImmediate(stand);
                }
                if (n > 0) break;
            }
            return n;
        }

        /// <summary>
        /// The renderers that make up the canopy: those below the canopy transform, plus skinned meshes elsewhere in
        /// the model that are driven by bones below it (ReStock's canopies are skinned, and RealChute names their bone
        /// root as the canopy, with the mesh beside the skeleton rather than under it).
        /// </summary>
        static List<Renderer> CanopyRenderers(GameObject copy, Transform can)
        {
            var list = new List<Renderer>(can.GetComponentsInChildren<Renderer>(true));
            foreach (var smr in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null || list.Contains(smr)) continue;
                bool driven = smr.rootBone != null && smr.rootBone.IsChildOf(can);
                if (!driven && smr.bones != null)
                    foreach (var b in smr.bones) if (b != null && b.IsChildOf(can)) { driven = true; break; }
                if (driven) list.Add(smr);
            }
            return list;
        }

        /// <summary>Samples the deploy clips (semi, then full, so full wins) at their last frame.</summary>
        static int SampleEnd(Animation anim, ChuteSpec mp)
        {
            var names = new List<string>();
            foreach (var c in new[] { mp.semi, mp.full })
                if (!string.IsNullOrEmpty(c) && anim[c] != null) names.Add(c);
            if (names.Count == 0)
            {
                // module names don't match this model's clips: take the most deployed-sounding one
                string best = null; int bestScore = 0;
                foreach (AnimationState st in anim)
                {
                    if (st == null) continue;
                    string l = st.name.ToLowerInvariant();
                    int score = l.Contains("full") ? 3 : l.Contains("inflate") ? 2 : (l.Contains("deploy") || l.Contains("open")) ? 1 : 0;
                    if (l.Contains("semi") || l.Contains("cut") || l.Contains("repack")) score = Math.Min(score, 1) - 1;
                    if (score > bestScore) { bestScore = score; best = st.name; }
                }
                if (best != null) names.Add(best);
            }
            foreach (var name in names)
            {
                AnimationState st = anim[name];
                st.enabled = true; st.weight = 1f; st.normalizedTime = 1f;
                anim.Sample();
                st.enabled = false;
            }
            return names.Count;
        }

        /// <summary>Transform path from root to t ("" for root itself), or null if t is not under root.</summary>
        static string PathFrom(Transform root, Transform t)
        {
            var parts = new List<string>();
            for (; t != null && t != root; t = t.parent) parts.Insert(0, t.name);
            if (t != root) return null;
            return string.Join("/", parts.ToArray());
        }

        class Piece { public Vector3 min, max; public Vector3 Centre { get { return (min + max) * 0.5f; } } public float Radius; }

        /// <summary>
        /// Some parachute parts open a cluster (ReStock's Mk16-XL, RealChute's triple chute). One kerbal gets one canopy:
        /// if the mesh holds two to four separate canopies of about the same size side by side, everything that does not
        /// belong to the first is dropped. Returns how many there were (1 = left as it is).
        /// </summary>
        static int KeepOneCanopy(List<Vector3> V, List<Vector3> N, List<Vector2> UV, List<int> owner, List<List<int>> subs, Vector3 root)
        {
            Bounds all = new Bounds(V[0], Vector3.zero);
            foreach (var p in V) all.Encapsulate(p);
            float cell = Mathf.Max(1e-5f, all.size.magnitude * 5e-4f);

            // connected pieces, with vertices at the same place counted as one - but only within one renderer: the open
            // canopies of a cluster touch each other
            var parent = new int[V.Count];
            var seen = new Dictionary<Vector4, int>();
            for (int i = 0; i < V.Count; i++)
            {
                parent[i] = i;
                var key = new Vector4(Mathf.Round(V[i].x / cell), Mathf.Round(V[i].y / cell), Mathf.Round(V[i].z / cell), owner[i]);
                int first;
                if (seen.TryGetValue(key, out first)) parent[i] = first; else seen[key] = i;
            }
            foreach (var s in subs)
                for (int i = 0; i + 2 < s.Count; i += 3)
                {
                    int a = Root(parent, s[i]);
                    parent[Root(parent, s[i + 1])] = a;
                    parent[Root(parent, s[i + 2])] = a;
                }
            var pieces = new Dictionary<int, Piece>();
            for (int i = 0; i < V.Count; i++)
            {
                int id = Root(parent, i); Piece pc;
                if (!pieces.TryGetValue(id, out pc)) pieces[id] = pc = new Piece { min = V[i], max = V[i] };
                pc.min = Vector3.Min(pc.min, V[i]); pc.max = Vector3.Max(pc.max, V[i]);
            }
            var sorted = new List<Piece>(pieces.Values);
            foreach (var p in sorted) p.Radius = (p.max - p.min).magnitude * 0.5f;
            sorted.Sort((a, b) => b.Radius.CompareTo(a.Radius));

            // the canopies: the largest pieces that stand clear of each other (a vent ring or cap lies within its canopy)
            // side by side means across the way they open: stock canopies have rings stacked above one another
            Vector3 mean = Vector3.zero;
            foreach (var v in V) mean += v;
            Vector3 along = (mean / V.Count - root).normalized;
            var canopies = new List<Piece>();
            foreach (var p in sorted)
            {
                if (p.Radius < sorted[0].Radius * 0.7f) break;
                if (canopies.TrueForAll(q => Vector3.ProjectOnPlane(q.Centre - p.Centre, along).magnitude > 0.8f * q.Radius)) canopies.Add(p);
            }
            if (canopies.Count < 2 || canopies.Count > 4) return 1;   // one canopy, or one made of loose panels

            var mine = new HashSet<int>();
            foreach (var kv in pieces)
            {
                Piece best = null; float bd = float.MaxValue;
                foreach (var q in canopies) { float d = (q.Centre - kv.Value.Centre).sqrMagnitude; if (d < bd) { bd = d; best = q; } }
                if (best == canopies[0]) mine.Add(kv.Key);
            }
            var map = new int[V.Count]; int n = 0;
            for (int i = 0; i < V.Count; i++)
            {
                map[i] = -1;
                if (!mine.Contains(Root(parent, i))) continue;
                V[n] = V[i]; N[n] = N[i]; UV[n] = UV[i]; map[i] = n++;
            }
            V.RemoveRange(n, V.Count - n); N.RemoveRange(n, N.Count - n); UV.RemoveRange(n, UV.Count - n);
            foreach (var s in subs)
            {
                int k = 0;
                for (int i = 0; i + 2 < s.Count; i += 3)
                    if (map[s[i]] >= 0) { s[k] = map[s[i]]; s[k + 1] = map[s[i + 1]]; s[k + 2] = map[s[i + 2]]; k += 3; }
                s.RemoveRange(k, s.Count - k);
            }
            return canopies.Count;
        }

        static int Root(int[] parent, int i)
        {
            while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; }
            return i;
        }

        /// <summary>Bakes the fully-deployed canopy of any parachute part (prefab or live instance).</summary>
        static StockCanopy GetCanopy(string key, Transform partRoot, ChuteSpec mp)
        {
            StockCanopy sc;
            bool live = key.StartsWith("live:");          // live parts may be re-textured at any time: never cache
            if (!live && cache.TryGetValue(key, out sc)) return sc;
            sc = null;
            GameObject copy = null;
            string partName = key;
            try
            {
                if (mp == null || partRoot == null) { cache[key] = null; return null; }
                Transform model = partRoot.Find("model") ?? partRoot;

                // copying the GameObject keeps the renderers' *current* materials, so whatever texture a
                // texture-switching mod has applied to this part comes along
                // Instantiate under an inactive parent so no copied script (cloth-canopy mods, texture
                // switchers...) ever runs Awake/OnEnable; strip everything but meshes + animation, then activate.
                var holder = new GameObject("EjectionSeat_Bake");
                holder.SetActive(false);
                copy = UnityEngine.Object.Instantiate(model.gameObject, holder.transform);
                StripForBake(copy);
                copy.transform.SetParent(null, false);
                UnityEngine.Object.DestroyImmediate(holder);
                copy.SetActive(true);
                copy.transform.position = Vector3.zero;
                copy.transform.rotation = Quaternion.identity;
                foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);

                // pose the canopy fully deployed before baking (issue #3: if nothing is sampled, the stowed
                // canopy gets baked and no amount of scaling turns it into an open one)
                int sampled = PoseDeployed(copy, partRoot, model, mp);
                if (sampled == 0)
                    Log.Warn("parachute '" + partName + "': no deploy animation could be sampled, so its canopy may be stowed - " +
                             "checking its shape before using it");
                else Log.Dbg("parachute '" + partName + "' (" + mp.source + "): posed with " + sampled + " deploy clip(s)");

                Transform can = CockpitAnalyzer.FindDeep(copy.transform, mp.canopy);
                if (can == null)
                {
                    Log.Warn("parachute '" + partName + "' (" + mp.source + "): canopy '" + mp.canopy + "' not found - using the built-in canopy");
                    cache[partName] = null; return null;
                }
                Matrix4x4 toRoot = copy.transform.worldToLocalMatrix;

                var V = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>();
                var owner = new List<int>();   // which renderer each vertex came from
                int rendererNo = 0;
                var subs = new List<List<int>>(); var mats = new List<Material>();
                foreach (Renderer r in CanopyRenderers(copy, can))
                {
                    Mesh m; Matrix4x4 mtx;
                    var smr = r as SkinnedMeshRenderer;
                    if (smr != null)
                    {
                        m = new Mesh();
                        smr.BakeMesh(m);
                        mtx = toRoot * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    }
                    else
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                        m = mf.sharedMesh;
                        mtx = toRoot * mf.transform.localToWorldMatrix;
                    }
                    Vector3[] mv = m.vertices; Vector3[] mn = m.normals; Vector2[] mu = m.uv;
                    if (Log.DebugOn)
                    {
                        Bounds rb = new Bounds(mv.Length > 0 ? mtx.MultiplyPoint3x4(mv[0]) : Vector3.zero, Vector3.zero);
                        foreach (var x in mv) rb.Encapsulate(mtx.MultiplyPoint3x4(x));
                        Log.Dbg("parachute '" + partName + "': canopy piece '" + r.name + "' " + (smr != null ? "skinned" : "mesh") + ", " + mv.Length +
                                " verts, centre " + rb.center.ToString("F2") + " size " + rb.size.ToString("F2") + " lossy " + r.transform.lossyScale.ToString("F2"));
                    }
                    int baseIdx = V.Count;
                    rendererNo++;
                    for (int i = 0; i < mv.Length; i++) owner.Add(rendererNo);
                    for (int i = 0; i < mv.Length; i++)
                    {
                        V.Add(mtx.MultiplyPoint3x4(mv[i]));
                        N.Add(mn != null && mn.Length == mv.Length ? mtx.MultiplyVector(mn[i]).normalized : Vector3.up);
                        UV.Add(mu != null && mu.Length == mv.Length ? mu[i] : Vector2.zero);
                    }
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                        var tri = m.GetTriangles(s);
                        var l = new List<int>(tri.Length);
                        foreach (int ix in tri) l.Add(ix + baseIdx);
                        subs.Add(l);
                        var sm = r.sharedMaterials;
                        mats.Add(sm.Length > 0 ? sm[Mathf.Min(s, sm.Length - 1)] : MatLib.Solid(Color.white, 0.1f));
                    }
                }
                if (V.Count == 0) { cache[partName] = null; return null; }

                int cluster = KeepOneCanopy(V, N, UV, owner, subs, toRoot.MultiplyPoint3x4(can.position));
                if (cluster > 1) Log.Dbg("parachute '" + partName + "': a cluster of " + cluster + " canopies - using one of them");

                // Turn the canopy upright first. Not every model opens along the part's up axis: ReStock's radial
                // chute deploys along -Z, which measured side-on came out as a flat, tiny canopy on long lines. The
                // canopy opens away from its root (where the lines gather), so that direction is its axis.
                {
                    Vector3 centroid = Vector3.zero;
                    foreach (var p in V) centroid += p;
                    centroid /= V.Count;
                    Vector3 rootPos = toRoot.MultiplyPoint3x4(can.position);
                    Vector3 axis = centroid - rootPos;
                    if (axis.sqrMagnitude > 1e-4f)
                    {
                        Quaternion upright = Quaternion.FromToRotation(axis.normalized, Vector3.up);
                        if (Quaternion.Angle(upright, Quaternion.identity) > 1f)
                        {
                            for (int i = 0; i < V.Count; i++) { V[i] = upright * (V[i] - rootPos) + rootPos; N[i] = upright * N[i]; }
                            if (Log.DebugOn) Log.Dbg("parachute '" + partName + "': canopy opens along " + axis.normalized.ToString("F2") + " - turned upright");
                        }
                    }
                }

                // locate the dome: axis = up (Y) now. Hem = lowest ring among the widest vertices.
                Vector3 c = Vector3.zero;
                foreach (var p in V) c += p;
                c /= V.Count;
                float maxR = 0f;
                foreach (var p in V) maxR = Mathf.Max(maxR, new Vector2(p.x - c.x, p.z - c.z).magnitude);
                float hem = float.MaxValue, top = float.MinValue;
                foreach (var p in V)
                {
                    float rr = new Vector2(p.x - c.x, p.z - c.z).magnitude;
                    if (rr > maxR * 0.75f) hem = Mathf.Min(hem, p.y);
                    top = Mathf.Max(top, p.y);
                }
                if (Log.DebugOn) Log.Dbg("parachute '" + partName + "': baked canopy " + (maxR * 2f).ToString("F2") + " m wide, " + (top - hem).ToString("F2") + " m tall, centre " + c.ToString("F2"));
                if (maxR < 1e-3f || top <= hem) { cache[partName] = null; return null; }
                // A deployed canopy is metres across and about as tall as it is wide (stock: 3.3-6.2 m, height/radius
                // 0.7-1.0). Stowed it is a few-centimetre bundle (stock: 1-3 cm), and baking that and scaling it up is
                // what gave the collapsed canopy of issue #3. Never hang that over a kerbal: use the procedural canopy.
                if (maxR < MinDeployedRadius || (top - hem) > CollapsedRatio * maxR)
                {
                    Log.Warn("parachute '" + partName + "': baked canopy is not deployed (" + (maxR * 2f).ToString("F2") + " m wide, " +
                             (top - hem).ToString("F2") + " m tall) - using the built-in canopy instead");
                    cache[partName] = null;
                    return null;
                }
                float cut = hem - 0.04f * (top - hem);

                // build: drop stock cords (anything under the hem), add back faces, normalise
                var outV = new List<Vector3>(); var outN = new List<Vector3>(); var outUV = new List<Vector2>();
                var outSubs = new List<List<int>>();
                var outMats = new List<Material>();
                for (int s = 0; s < subs.Count; s++)
                {
                    var front = new List<int>(); var back = new List<int>();
                    var tri = subs[s];
                    for (int i = 0; i + 2 < tri.Count; i += 3)
                    {
                        Vector3 a = V[tri[i]], b = V[tri[i + 1]], d = V[tri[i + 2]];
                        Vector3 cen = (a + b + d) / 3f;
                        if (cen.y < cut) continue;
                        float rad = new Vector2(cen.x - c.x, cen.z - c.z).magnitude;
                        if (rad < maxR * 0.15f && cen.y < hem + 0.3f * (top - hem)) continue;   // stray cord bundles in the middle
                        for (int k = 0; k < 3; k++)
                        {
                            int src = tri[i + k];
                            Vector3 p = (V[src] - new Vector3(c.x, hem, c.z)) / maxR;
                            outV.Add(p); outN.Add(N[src]); outUV.Add(UV[src]);
                            front.Add(outV.Count - 1);
                            outV.Add(p); outN.Add(-N[src]); outUV.Add(UV[src]);
                        }
                        int bi = outV.Count - 6;
                        back.Add(bi + 1); back.Add(bi + 5); back.Add(bi + 3);
                    }
                    if (front.Count == 0) continue;
                    front.AddRange(back);
                    outSubs.Add(front);
                    outMats.Add(mats[s]);
                }
                if (outV.Count == 0) { cache[partName] = null; return null; }

                var mesh = new Mesh();
                mesh.name = "EjectionSeat_StockCanopy_" + partName;
                if (outV.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(outV);
                mesh.SetNormals(outN);
                mesh.SetUVs(0, outUV);
                mesh.subMeshCount = outSubs.Count;
                for (int s = 0; s < outSubs.Count; s++) mesh.SetTriangles(outSubs[s], s);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                var finalMats = outMats.ToArray();
                if (key.StartsWith("live:"))
                {
                    // own copies, without any part-highlight rim glow the live part may have right now
                    for (int i = 0; i < finalMats.Length; i++)
                    {
                        if (finalMats[i] == null) continue;
                        var mc = new Material(finalMats[i]);
                        if (mc.HasProperty("_RimColor")) mc.SetColor("_RimColor", Color.clear);
                        if (mc.HasProperty("_RimFalloff")) mc.SetFloat("_RimFalloff", 0f);
                        finalMats[i] = mc;
                    }
                }
                sc = new StockCanopy { mesh = mesh, mats = finalMats };
            }
            catch (Exception e)
            {
                Log.Warn("Could not use stock parachute '" + partName + "': " + e.Message);
                sc = null;
            }
            finally
            {
                if (copy != null) UnityEngine.Object.DestroyImmediate(copy);
            }
            if (live) cache.Remove(key); else cache[partName] = sc;
            return sc;
        }

        /// <summary>Fallback: deep, gored, scalloped round canopy; hem centre at origin.</summary>
        static Mesh ProceduralCanopy(SeatVariant v, float R)
        {
            var kit = new MeshKit(2);
            kit.uvScale = 1.5f;
            float crown = R * 0.95f;
            int gores = Mathf.Max(8, v.gores), sub = 5, rings = 14;
            float thetaVent = 0.08f;
            int cols = gores * sub;
            var pos = new Vector3[rings + 1, cols + 1];
            var outer = new int[rings + 1, cols + 1];
            var inner = new int[rings + 1, cols + 1];
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings;
                float th = Mathf.Lerp(thetaVent, Mathf.PI * 0.5f, t);
                for (int i = 0; i <= cols; i++)
                {
                    float az = i / (float)cols * Mathf.PI * 2f;
                    float u = (i % sub) / (float)sub;
                    float r = R * Mathf.Sin(th) * (1f + 0.07f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(th));
                    float y = crown * Mathf.Cos(th) + 0.05f * R * Mathf.Sin(Mathf.PI * u) * t * t;
                    pos[j, i] = new Vector3(Mathf.Cos(az) * r, y, Mathf.Sin(az) * r);
                }
            }
            Vector3 centre = new Vector3(0f, -crown * 0.2f, 0f);
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= cols; i++)
                {
                    Vector3 n = (pos[j, i] - centre).normalized;
                    Vector2 uv = new Vector2(i / (float)sub, j / 3f);
                    outer[j, i] = kit.AddVertex(pos[j, i], n, uv);
                    inner[j, i] = kit.AddVertex(pos[j, i], -n, uv);
                }
            for (int g = 0; g < gores; g++)
            {
                kit.Slot = g % 2;
                for (int s = 0; s < sub; s++)
                {
                    int i = g * sub + s;
                    for (int j = 0; j < rings; j++)
                    {
                        Vector3 h = kit.Normal(outer[j, i]);
                        kit.AddTri(outer[j, i], outer[j, i + 1], outer[j + 1, i + 1], h);
                        kit.AddTri(outer[j, i], outer[j + 1, i + 1], outer[j + 1, i], h);
                        kit.AddTri(inner[j, i], inner[j, i + 1], inner[j + 1, i + 1], -h);
                        kit.AddTri(inner[j, i], inner[j + 1, i + 1], inner[j + 1, i], -h);
                    }
                }
            }
            return kit.Build("EjectionSeat_Chute_" + v.id);
        }
    }

    /// <summary>
    /// Drives the deploy animation (streamer -> inflation with overshoot -> breathing),
    /// keeps the canopy pointed into the relative wind, and collapses it on landing.
    /// </summary>
    public class ChuteRig : MonoBehaviour
    {
        public const float LinkSpread = 0.2f;   // half distance between the two riser-top links
        public float riserLen = 0.75f;
        public float hemRadius = 3f;
        public int lineCount = 16;
        public float attachSpread = 0.11f;      // half distance between the two riser roots on the pack

        Transform canopy, kerbal, attach;
        Vector3 attachLocal;
        Mesh lineMesh;                          // all lines and risers in one mesh: one object to draw instead of 18
        Renderer lineRend;
        readonly List<Vector3> lineVerts = new List<Vector3>();
        float t;
        bool collapsing;
        float collapseT;
        public Vector3 targetUp = Vector3.up;
        public float openTime = 5f;        // pack -> fully open
        public float semiFraction = 0.45f; // share of openTime spent reefed / semi-deployed
        Quaternion smoothedRot;
        bool init;

        public float OpenFraction { get; private set; }

        /// <summary>
        /// kerbalRoot/attachPoint: the risers' roots stay fixed on the kerbal's pack; the canopy and riser
        /// tops pivot freely around them.
        /// </summary>
        public void Setup(Transform canopyTransform, Transform kerbalRoot, Transform attachPoint, Vector3 fallbackLocal)
        {
            canopy = canopyTransform;
            kerbal = kerbalRoot;
            attach = attachPoint;
            attachLocal = fallbackLocal;
            if (attach != null && kerbal != null && (attach.position - kerbal.position).sqrMagnitude > 1f) attach = null;
            transform.SetParent(null, true);

            BuildLines();
            Apply(0.02f, 0.05f);
            Follow();
            UpdateLines();
        }

        const float LineWidth = 0.012f, RiserWidth = 0.035f;

        void BuildLines()
        {
            var go = new GameObject("lines");
            go.transform.SetParent(transform, false);
            int n = lineCount + 2;
            var a = new int[lineCount * 6]; var b = new int[12];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 4; k++) lineVerts.Add(Vector3.zero);
                int[] to = i < lineCount ? a : b; int o = (i < lineCount ? i : i - lineCount) * 6, v = i * 4;
                to[o] = v; to[o + 1] = v + 1; to[o + 2] = v + 2; to[o + 3] = v + 2; to[o + 4] = v + 1; to[o + 5] = v + 3;   // front towards the camera
            }
            lineMesh = new Mesh { name = "EjectionSeat_ChuteLines" };
            lineMesh.MarkDynamic();
            lineMesh.SetVertices(lineVerts);
            lineMesh.subMeshCount = 2;
            lineMesh.SetTriangles(a, 0); lineMesh.SetTriangles(b, 1);
            lineMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            go.AddComponent<MeshFilter>().sharedMesh = lineMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { MatLib.Unlit(new Color(0.62f, 0.61f, 0.58f)), MatLib.Unlit(new Color(0.36f, 0.34f, 0.28f)) };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            lineRend = r;
        }

        /// <summary>One line as a strip facing the camera (everything in the rig's own space).</summary>
        void Line(int i, Vector3 a, Vector3 b, float width, Vector3 cam)
        {
            Vector3 side = Vector3.Cross(b - a, cam - a);
            side = side.sqrMagnitude > 1e-10f ? side.normalized * (width * 0.5f) : Vector3.zero;
            int v = i * 4;
            lineVerts[v] = a - side; lineVerts[v + 1] = a + side; lineVerts[v + 2] = b - side; lineVerts[v + 3] = b + side;
        }

        void OnDestroy() { if (lineMesh != null) Destroy(lineMesh); }

        Vector3 AttachCenter
        {
            get
            {
                if (attach != null) return attach.position + kerbal.up * 0.04f;
                if (kerbal != null) return kerbal.TransformPoint(attachLocal);
                return transform.position - transform.up * riserLen;
            }
        }

        /// <summary>A point on the left (0) or right (1) riser, "along" metres up from its root on the pack.</summary>
        public Vector3 RiserPoint(int side, float along)
        {
            Vector3 c = AttachCenter;
            Vector3 right = kerbal != null ? kerbal.right : transform.right;
            Vector3 b = side == 0 ? c - right * attachSpread : c + right * attachSpread;
            Vector3 t = transform.TransformPoint(new Vector3(side == 0 ? -LinkSpread : LinkSpread, 0f, 0f));
            Vector3 d = t - b;
            return d.sqrMagnitude > 1e-6f ? b + d.normalized * along : b;
        }

        public Vector3 CanopyCenter { get { return canopy != null ? canopy.position : transform.position; } }

        /// <summary>Riser tops = attach point + riser length along the canopy axis.</summary>
        void Follow()
        {
            if (kerbal == null || collapsing) return;
            transform.position = AttachCenter + transform.up * riserLen;
        }

        const float LinesDrawDistance = 250f;   // beyond this the lines are under a pixel wide
        bool linesHidden;

        void UpdateLines()
        {
            if (lineRend == null) return;
            Camera cam = FlightCamera.fetch != null && FlightCamera.fetch.mainCamera != null ? FlightCamera.fetch.mainCamera : Camera.main;
            bool far = cam != null && (cam.transform.position - transform.position).sqrMagnitude > LinesDrawDistance * LinesDrawDistance;
            if (far != linesHidden)
            {
                linesHidden = far;
                lineRend.enabled = !far;
            }
            if (far) return;
            Transform me = transform;
            Vector3 eye = cam != null ? me.InverseTransformPoint(cam.transform.position) : Vector3.back * 10f;
            Vector3 c = me.InverseTransformPoint(AttachCenter);
            Vector3 right = me.InverseTransformDirection(kerbal != null ? kerbal.right : me.right) * attachSpread;
            Vector3 tL = new Vector3(-LinkSpread, 0f, 0f), tR = new Vector3(LinkSpread, 0f, 0f);
            Matrix4x4 hemToMe = me.worldToLocalMatrix * canopy.localToWorldMatrix;
            for (int i = 0; i < lineCount; i++)
            {
                float a = (i + 0.5f) / lineCount * Mathf.PI * 2f;
                float x = Mathf.Cos(a);
                Line(i, hemToMe.MultiplyPoint3x4(new Vector3(x * hemRadius, 0f, Mathf.Sin(a) * hemRadius)), x < 0f ? tL : tR, LineWidth, eye);
            }
            Line(lineCount, c - right, tL, RiserWidth, eye);
            Line(lineCount + 1, c + right, tR, RiserWidth, eye);
            lineMesh.SetVertices(lineVerts);
        }

        void Apply(float sx, float sy)
        {
            if (canopy != null) canopy.localScale = new Vector3(sx, sy, sx);
        }

        public void Collapse()
        {
            if (collapsing) return;
            collapsing = true;
            collapseT = 0f;
            Destroy(gameObject, 0.9f);
        }

        bool cut;

        /// <summary>Released from the kerbal: the canopy stays up in the air, spills and streams away.</summary>
        public void Cut()
        {
            if (collapsing) return;
            cut = true;
            collapsing = true;
            collapseT = 0f;
            kerbal = null;
            attach = null;
            Destroy(gameObject, 6f);
        }

        void LateUpdate()
        {
            if (canopy == null) return;
            if (kerbal == null && !collapsing) { Destroy(gameObject); return; }   // the kerbal is gone (died, unloaded)
            float dt = Time.deltaTime;
            Quaternion want = Quaternion.FromToRotation(Vector3.up, targetUp.normalized);
            if (!init) { smoothedRot = want; init = true; }

            if (collapsing && cut)
            {
                // released canopy: spills its air and trails out into a long streamer, drifting on the wind
                collapseT += dt;
                float k = Mathf.Clamp01(collapseT / 2.5f);
                float e = 1f - (1f - k) * (1f - k);
                canopy.localScale = new Vector3(Mathf.Lerp(1f, 0.18f, e), Mathf.Lerp(1f, 1.7f, e), Mathf.Lerp(1f, 0.18f, e));
                smoothedRot = Quaternion.Slerp(smoothedRot, want, dt * 1.5f);
                transform.rotation = smoothedRot * Quaternion.Euler(Mathf.Sin(collapseT * 5f) * 10f, collapseT * 40f, 0f);
                transform.position += Vector3.Normalize(-targetUp) * dt * 1.5f;
                OpenFraction = 0f;
                UpdateLines();
                return;
            }
            if (collapsing)
            {
                // quick deflate & sink, then the object is gone
                collapseT += dt;
                float k = Mathf.Clamp01(collapseT / 0.75f);
                float e = k * k;
                canopy.localScale = new Vector3(Mathf.Lerp(1f, 1.2f, e), Mathf.Lerp(1f, 0.02f, e), Mathf.Lerp(1f, 1.2f, e));
                transform.position += Vector3.Normalize(-targetUp) * dt * 2f;
                OpenFraction = 0f;
                UpdateLines();
                return;
            }

            t += dt;
            // stages (like stock chutes): pull-out -> streamer -> semi-deployed (reefed) -> full inflation
            float T = Mathf.Max(0.3f, openTime);
            float tPull = T * 0.08f, tStream = T * 0.17f, tSemiEnd = tPull + tStream + T * Mathf.Clamp(semiFraction, 0.05f, 0.8f);
            float sx, sy;
            // Shapes follow real canopies: the streamer is brief, and the reefed canopy is a partly open bell about
            // 40% of full width, only a little longer than the open one. (It used to stay a long, narrow tube for
            // most of the opening, which read as a collapsed canopy - GitHub issue #3.)
            if (t < tPull)
            {
                float k = t / tPull;
                sx = Mathf.Lerp(0.03f, 0.08f, k); sy = Mathf.Lerp(0.1f, 0.55f, k);
                OpenFraction = 0.01f;
            }
            else if (t < tPull + tStream)
            {
                float k = (t - tPull) / tStream;
                float e = 1f - (1f - k) * (1f - k);
                sx = Mathf.Lerp(0.08f, 0.3f, e); sy = Mathf.Lerp(0.55f, 1.15f, e);
                OpenFraction = Mathf.Lerp(0.01f, 0.06f, k);
            }
            else if (t < tSemiEnd)
            {
                // reefed: a partly open bell that breathes and flutters
                float k = (t - tPull - tStream) / (tSemiEnd - tPull - tStream);
                float e = 1f - (1f - k) * (1f - k);
                float flutter = Mathf.Sin(t * 17f) * 0.02f + Mathf.Sin(t * 6.3f) * 0.015f;
                sx = Mathf.Lerp(0.3f, 0.42f, e) + flutter;
                sy = Mathf.Lerp(1.15f, 1.08f, e);
                OpenFraction = 0.12f;
            }
            else if (t < T)
            {
                // disreef: full inflation with overshoot
                float k = (t - tSemiEnd) / Mathf.Max(0.05f, T - tSemiEnd);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                float over = Mathf.Sin(k * Mathf.PI) * 0.08f;
                sx = Mathf.Lerp(0.42f, 1f, e) + over;
                sy = Mathf.Lerp(1.08f, 1f, e) - over * 0.5f;
                OpenFraction = Mathf.Lerp(0.12f, 1f, e);
            }
            else
            {
                float b = Mathf.Sin((t - T) * 2.3f) * 0.025f * Mathf.Exp(-(t - T) * 0.15f);
                sx = 1f + b;
                sy = 1f - b * 0.6f;
                OpenFraction = 1f;
            }
            Apply(sx, sy);

            float sway = Mathf.Sin(t * 1.1f) * 3f;
            smoothedRot = Quaternion.Slerp(smoothedRot, want, dt * 2.5f);
            transform.rotation = smoothedRot * Quaternion.Euler(sway, t * 6f, sway * 0.5f);
            Follow();
            UpdateLines();
        }
    }
}
