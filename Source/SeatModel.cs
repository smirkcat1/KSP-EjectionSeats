using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EjectionSeats
{
    /// <summary>One colour scheme for a seat. Each era has a stock-KSP and a ReStock version.</summary>
    public class SeatPalette
    {
        public Color frame, panel, cushion, metal, accent, dark, webbing, warning;
        public float frameGloss, metalGloss;
    }

    /// <summary>A specific seat, grouped by era and modelled on real hardware.</summary>
    public class SeatVariant
    {
        public string id, era, title;
        public SeatPalette stock, restock;
        public Color chuteA, chuteB;
        public Color flameCore, flameMid, flameOuter;
        public float flameLength = 1f, flameWidth = 1f;
        public int gores = 16;
        public string chutePart = "parachuteSingle";   // stock part whose canopy model is used

        public static readonly string[] EraIds = { "modern", "coldwar", "ww2" };
        public static readonly string[] EraTitles = { "Modern", "Cold War", "World War II" };

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        static SeatPalette P(Color frame, Color panel, Color cushion, Color metal, Color accent, Color web, Color warn, float fg, float mg)
        {
            return new SeatPalette { frame = frame, panel = panel, cushion = cushion, metal = metal, accent = accent, dark = C(0.05f, 0.05f, 0.052f),
                webbing = web, warning = warn, frameGloss = fg, metalGloss = mg };
        }

        static SeatVariant Make(string id, string era, string title, string chute, int gores, SeatPalette stock, SeatPalette restock)
        {
            var v = new SeatVariant { id = id, era = era, title = title, chutePart = chute, gores = gores, stock = stock, restock = restock };
            if (era == "modern") { v.chuteA = C(0.92f, 0.46f, 0.08f); v.chuteB = C(0.94f, 0.94f, 0.90f); v.flameCore = C(1f, 0.96f, 0.86f); v.flameMid = C(1f, 0.70f, 0.28f); v.flameOuter = C(1f, 0.34f, 0.07f); v.flameLength = 1.05f; v.flameWidth = 0.92f; }
            else if (era == "coldwar") { v.chuteA = C(0.95f, 0.45f, 0.08f); v.chuteB = C(0.95f, 0.94f, 0.90f); v.flameCore = C(1f, 0.90f, 0.66f); v.flameMid = C(1f, 0.56f, 0.15f); v.flameOuter = C(1f, 0.25f, 0.04f); v.flameLength = 1.2f; v.flameWidth = 1.05f; }
            else { v.chuteA = C(0.86f, 0.83f, 0.70f); v.chuteB = C(0.76f, 0.72f, 0.58f); v.flameCore = C(1f, 0.82f, 0.50f); v.flameMid = C(1f, 0.46f, 0.11f); v.flameOuter = C(0.90f, 0.20f, 0.04f); v.flameLength = 0.55f; v.flameWidth = 1.15f; }
            return v;
        }

        // stock look: soft, light paint like KSP's own parts. ReStock look: graphite and pale grey with muted cloth.
        public static readonly List<SeatVariant> All = new List<SeatVariant>
        {
            Make("modern", "modern", "ACES II", "parachuteRadial", 20,
                P(C(0.62f, 0.65f, 0.66f), C(0.5f, 0.53f, 0.54f), C(0.39f, 0.37f, 0.25f), C(0.42f, 0.43f, 0.45f), C(0.16f, 0.44f, 0.2f), C(0.46f, 0.48f, 0.48f), C(0.95f, 0.74f, 0.1f), 0.28f, 0.46f),
                P(C(0.82f, 0.82f, 0.8f), C(0.27f, 0.28f, 0.3f), C(0.23f, 0.225f, 0.2f), C(0.48f, 0.48f, 0.49f), C(0.236f, 0.378f, 0.256f), C(0.324f, 0.327f, 0.324f), C(0.93f, 0.62f, 0.12f), 0.34f, 0.62f)),
            Make("us16e", "modern", "Martin-Baker US16E", "parachuteRadial", 20,
                P(C(0.29f, 0.3f, 0.325f), C(0.38f, 0.39f, 0.41f), C(0.205f, 0.21f, 0.22f), C(0.47f, 0.48f, 0.5f), C(0.72f, 0.14f, 0.1f), C(0.13f, 0.135f, 0.145f), C(0.95f, 0.74f, 0.1f), 0.28f, 0.46f),
                P(C(0.235f, 0.24f, 0.255f), C(0.62f, 0.62f, 0.605f), C(0.17f, 0.172f, 0.18f), C(0.46f, 0.46f, 0.47f), C(0.652f, 0.25f, 0.136f), C(0.282f, 0.282f, 0.279f), C(0.93f, 0.62f, 0.12f), 0.36f, 0.62f)),
            Make("k36", "modern", "Zvezda K-36D", "parachuteLarge", 18,
                P(C(0.38f, 0.44f, 0.46f), C(0.45f, 0.51f, 0.51f), C(0.33f, 0.41f, 0.27f), C(0.46f, 0.47f, 0.48f), C(0.87f, 0.37f, 0.1f), C(0.55f, 0.55f, 0.47f), C(0.76f, 0.13f, 0.1f), 0.28f, 0.46f),
                P(C(0.7f, 0.72f, 0.69f), C(0.25f, 0.275f, 0.275f), C(0.23f, 0.25f, 0.215f), C(0.45f, 0.45f, 0.46f), C(0.74f, 0.378f, 0.152f), C(0.384f, 0.378f, 0.342f), C(0.7f, 0.16f, 0.11f), 0.34f, 0.62f)),
            Make("stencel", "modern", "Stencel S-III-S", "parachuteRadial", 20,
                P(C(0.19f, 0.2f, 0.215f), C(0.28f, 0.29f, 0.3f), C(0.38f, 0.39f, 0.27f), C(0.48f, 0.54f, 0.6f), C(0.85f, 0.65f, 0.1f), C(0.47f, 0.47f, 0.37f), C(0.96f, 0.77f, 0.08f), 0.28f, 0.48f),
                P(C(0.2f, 0.205f, 0.22f), C(0.6f, 0.6f, 0.585f), C(0.24f, 0.237f, 0.208f), C(0.46f, 0.49f, 0.52f), C(0.74f, 0.442f, 0.152f), C(0.33f, 0.324f, 0.288f), C(0.93f, 0.66f, 0.12f), 0.36f, 0.62f)),

            Make("coldwar", "coldwar", "Martin-Baker Mk 4/5", "parachuteSingle", 16,
                P(C(0.22f, 0.23f, 0.245f), C(0.31f, 0.32f, 0.335f), C(0.47f, 0.39f, 0.26f), C(0.46f, 0.47f, 0.48f), C(0.88f, 0.64f, 0.1f), C(0.52f, 0.47f, 0.34f), C(0.95f, 0.72f, 0.1f), 0.3f, 0.46f),
                P(C(0.23f, 0.235f, 0.25f), C(0.59f, 0.585f, 0.555f), C(0.275f, 0.25f, 0.215f), C(0.45f, 0.45f, 0.46f), C(0.636f, 0.458f, 0.16f), C(0.36f, 0.342f, 0.3f), C(0.9f, 0.6f, 0.11f), 0.36f, 0.62f)),
            Make("mk7", "coldwar", "Martin-Baker Mk 7", "parachuteSingle", 16,
                P(C(0.215f, 0.22f, 0.23f), C(0.24f, 0.35f, 0.24f), C(0.37f, 0.4f, 0.3f), C(0.45f, 0.46f, 0.47f), C(0.52f, 0.46f, 0.34f), C(0.52f, 0.55f, 0.54f), C(0.8f, 0.13f, 0.09f), 0.3f, 0.46f),
                P(C(0.22f, 0.225f, 0.24f), C(0.32f, 0.37f, 0.29f), C(0.24f, 0.25f, 0.223f), C(0.45f, 0.45f, 0.46f), C(0.396f, 0.362f, 0.288f), C(0.378f, 0.384f, 0.372f), C(0.72f, 0.17f, 0.11f), 0.36f, 0.62f)),
            Make("km1", "coldwar", "KM-1", "parachuteLarge", 18,
                P(C(0.55f, 0.67f, 0.66f), C(0.46f, 0.57f, 0.57f), C(0.54f, 0.52f, 0.43f), C(0.4f, 0.42f, 0.47f), C(0.82f, 0.28f, 0.12f), C(0.44f, 0.42f, 0.36f), C(0.8f, 0.16f, 0.11f), 0.3f, 0.5f),
                P(C(0.8f, 0.82f, 0.79f), C(0.29f, 0.335f, 0.345f), C(0.285f, 0.275f, 0.247f), C(0.42f, 0.43f, 0.46f), C(0.716f, 0.354f, 0.152f), C(0.312f, 0.309f, 0.288f), C(0.72f, 0.18f, 0.12f), 0.34f, 0.62f)),
            Make("escapac", "coldwar", "Douglas ESCAPAC", "parachuteSingle", 18,
                P(C(0.48f, 0.56f, 0.65f), C(0.42f, 0.5f, 0.59f), C(0.41f, 0.47f, 0.37f), C(0.44f, 0.45f, 0.46f), C(0.115f, 0.115f, 0.125f), C(0.6f, 0.62f, 0.56f), C(0.96f, 0.77f, 0.1f), 0.32f, 0.48f),
                P(C(0.74f, 0.76f, 0.77f), C(0.245f, 0.275f, 0.31f), C(0.245f, 0.26f, 0.233f), C(0.45f, 0.45f, 0.46f), C(0.14f, 0.138f, 0.14f), C(0.378f, 0.381f, 0.36f), C(0.93f, 0.64f, 0.12f), 0.34f, 0.62f)),
            Make("c2", "coldwar", "Lockheed C-2", "parachuteSingle", 18,
                P(C(0.55f, 0.61f, 0.74f), C(0.18f, 0.36f, 0.2f), C(0.51f, 0.54f, 0.57f), C(0.42f, 0.43f, 0.45f), C(0.58f, 0.09f, 0.07f), C(0.75f, 0.73f, 0.65f), C(0.82f, 0.11f, 0.08f), 0.32f, 0.48f),
                P(C(0.8f, 0.81f, 0.82f), C(0.23f, 0.31f, 0.24f), C(0.26f, 0.267f, 0.277f), C(0.45f, 0.45f, 0.46f), C(0.46f, 0.162f, 0.128f), C(0.444f, 0.438f, 0.408f), C(0.74f, 0.17f, 0.11f), 0.34f, 0.62f)),

            Make("ww2", "ww2", "Heinkel He 162", "parachuteSingle", 16,
                P(C(0.66f, 0.68f, 0.69f), C(0.54f, 0.55f, 0.55f), C(0.42f, 0.44f, 0.35f), C(0.7f, 0.71f, 0.71f), C(0.72f, 0.58f, 0.32f), C(0.78f, 0.73f, 0.6f), C(0.75f, 0.2f, 0.12f), 0.3f, 0.6f),
                P(C(0.74f, 0.735f, 0.71f), C(0.3f, 0.31f, 0.31f), C(0.25f, 0.255f, 0.225f), C(0.58f, 0.58f, 0.575f), C(0.54f, 0.426f, 0.256f), C(0.444f, 0.42f, 0.36f), C(0.7f, 0.22f, 0.13f), 0.34f, 0.7f)),
            Make("he219", "ww2", "Heinkel He 219", "parachuteSingle", 16,
                P(C(0.43f, 0.47f, 0.43f), C(0.37f, 0.41f, 0.37f), C(0.38f, 0.215f, 0.125f), C(0.55f, 0.56f, 0.55f), C(0.68f, 0.54f, 0.3f), C(0.67f, 0.62f, 0.49f), C(0.75f, 0.2f, 0.12f), 0.26f, 0.54f),
                P(C(0.24f, 0.255f, 0.245f), C(0.55f, 0.545f, 0.51f), C(0.245f, 0.188f, 0.16f), C(0.5f, 0.5f, 0.5f), C(0.524f, 0.418f, 0.256f), C(0.408f, 0.384f, 0.33f), C(0.7f, 0.22f, 0.13f), 0.34f, 0.66f)),
            Make("saab21", "ww2", "Saab 21", "parachuteSingle", 16,
                P(C(0.31f, 0.325f, 0.24f), C(0.35f, 0.375f, 0.26f), C(0.68f, 0.58f, 0.4f), C(0.52f, 0.51f, 0.46f), C(0.57f, 0.3f, 0.13f), C(0.47f, 0.33f, 0.19f), C(0.75f, 0.2f, 0.12f), 0.26f, 0.46f),
                P(C(0.2f, 0.205f, 0.195f), C(0.45f, 0.455f, 0.385f), C(0.325f, 0.295f, 0.242f), C(0.5f, 0.49f, 0.47f), C(0.436f, 0.274f, 0.176f), C(0.324f, 0.276f, 0.222f), C(0.7f, 0.22f, 0.13f), 0.34f, 0.62f)),
        };

        public static List<SeatVariant> ForEra(string era)
        {
            var r = new List<SeatVariant>();
            foreach (var v in All) if (v.era == era) r.Add(v);
            return r;
        }

        public static SeatVariant Get(string id)
        {
            // earlier versions of the mod had five cosmetic seats
            if (id == "aces" || id == "spectre") id = "modern";
            else if (id == "mk10" || id == "zvezda" || id == "kosmo") id = "coldwar";
            foreach (var v in All) if (v.id == id) return v;
            return All[0];
        }
    }

    public static class SeatTheme
    {
        static int detected = -1;

        public static bool UseReStock(EjectionSettings s)
        {
            if (s.seatTheme == "restock") return true;
            if (s.seatTheme == "stock") return false;
            if (detected < 0)
            {
                detected = Directory.Exists(Path.Combine(KSPUtil.ApplicationRootPath, "GameData/ReStock")) ? 1 : 0;
                foreach (var a in AssemblyLoader.loadedAssemblies)
                    if (string.Equals(a.name, "Restock", StringComparison.OrdinalIgnoreCase)) detected = 1;
            }
            return detected == 1;
        }
    }

    public class SeatModelResult
    {
        public GameObject root;
        public List<Transform> nozzles = new List<Transform>();
    }

    /// <summary>
    /// Builds the seat. Local frame: origin = top of the seat cushion (centre of the pan),
    /// +Y = up the seat back, +Z = the direction the occupant faces. Geometry is authored at
    /// "human" size and uniformly scaled (default ~0.68) to fit a kerbal.
    /// </summary>
    public static partial class SeatModel
    {
        const int FRAME = 0, CUSHION = 1, HANDLE = 2, METAL = 3, TRIM = 4, DARK = 5, DECAL = 6, PANEL = 7, WARN = 8, WEB = 9, PAD = 10, EDGEF = 11, EDGEP = 12;
        static readonly Vector3 pivot = new Vector3(0f, -0.04f, -0.235f);
        static readonly Quaternion Side = Quaternion.LookRotation(Vector3.left, Vector3.up);   // plate XY = seat ZY

        public static SeatModelResult Build(SeatVariant v, float scale)
        {
            return Build(v, scale, SeatTheme.UseReStock(EjectionSettings.Get()));
        }

        class Built { public Mesh mesh; public List<KeyValuePair<Vector3, Quaternion>> nozzles; }
        static readonly Dictionary<string, Built> built = new Dictionary<string, Built>();

        /// <summary>
        /// The seat's mesh and nozzle frames, built once per seat type, look and size and then shared by every copy
        /// (ejecting seats, spent seat parts, previews). Building one takes ~10 ms, which used to land mid-ejection.
        /// </summary>
        static Built Geometry(SeatVariant v, float scale, bool restock)
        {
            string key = v.id + (restock ? "|rs|" : "|st|") + scale.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            Built b;
            if (built.TryGetValue(key, out b) && b.mesh != null) return b;
            var kit = new MeshKit(13);
            kit.SetEdge(FRAME, EDGEF);
            kit.SetEdge(PANEL, EDGEP);
            kit.scale = scale;
            kit.uvScale = 0.4f;
            var nozzles = new List<KeyValuePair<Vector3, Quaternion>>();
            switch (v.id)
            {
                case "us16e": US16E(kit, restock, nozzles); break;
                case "k36": K36(kit, restock, nozzles); break;
                case "stencel": Stencel(kit, restock, nozzles); break;
                case "escapac": Escapac(kit, restock, nozzles); break;
                case "c2": LockheedC2(kit, restock, nozzles); break;
                case "saab21": Saab21(kit, restock, nozzles); break;
                case "coldwar": ColdWar(kit, restock, nozzles, false); break;
                case "mk7": ColdWar(kit, restock, nozzles, true); break;
                case "km1": KM1(kit, restock, nozzles); break;
                case "ww2": WorldWar2(kit, restock, nozzles); break;
                case "he219": He219(kit, restock, nozzles); break;
                default: Modern(kit, restock, nozzles); break;
            }
            b = new Built { mesh = kit.Build("EjectionSeat_" + v.id + (restock ? "_restock" : "")), nozzles = nozzles };
            b.mesh.UploadMeshData(false);   // keep it readable: the plume export and hull tools read seat vertices
            built[key] = b;
            return b;
        }

        /// <summary>Builds (and caches) every seat's geometry ahead of time, e.g. while the main menu loads.</summary>
        public static void Prewarm(float scale, bool restock)
        {
            foreach (var v in SeatVariant.All) Geometry(v, scale, restock);
        }

        public static SeatModelResult Build(SeatVariant v, float scale, bool restock)
        {
            Built g = Geometry(v, scale, restock);
            var nozzles = g.nozzles;
            SeatPalette p = restock ? v.restock : v.stock;
            Mesh mesh = g.mesh;
            var go = new GameObject("EjectionSeat_" + v.id);
            go.AddComponent<EjectionGenerated>();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            Texture2D hull = MatLib.Hull(restock), hullN = MatLib.HullNormal(restock);
            mr.sharedMaterials = new[]
            {
                MatLib.Bumped(p.frame, p.frameGloss, hull, hullN),
                MatLib.Bumped(p.cushion, 0.03f, MatLib.Fabric, MatLib.FabricNormal),
                MatLib.Solid(Color.white, 0.3f, MatLib.Stripes),
                MatLib.Bumped(p.metal, p.metalGloss, MatLib.Hull(false), MatLib.HullNormal(false)),
                MatLib.Solid(p.accent, restock ? 0.42f : 0.28f),
                MatLib.Solid(p.dark, restock ? 0.28f : 0.14f),
                MatLib.Solid(Color.white, 0.35f, MatLib.EjectDecal),
                MatLib.Bumped(p.panel, p.frameGloss, hull, hullN),
                MatLib.Solid(p.warning, 0.4f),
                MatLib.Bumped(p.webbing, 0.03f, MatLib.Fabric, MatLib.FabricNormal),
                MatLib.Bumped(p.accent, 0.03f, MatLib.Fabric, MatLib.FabricNormal),
                MatLib.Solid(Worn(p.frame, restock), p.frameGloss + 0.1f),
                MatLib.Solid(Worn(p.panel, restock), p.frameGloss + 0.1f),
            };

            var res = new SeatModelResult { root = go };
            for (int i = 0; i < nozzles.Count; i++)
            {
                var n = new GameObject("ejectionNozzle" + i).transform;
                n.SetParent(go.transform, false);
                n.localPosition = nozzles[i].Key * scale;
                n.localRotation = nozzles[i].Value;   // +Z = exhaust direction
                res.nozzles.Add(n);
            }
            return res;
        }

        /// <summary>Paint on the corners: a touch lighter for the stock look, rubbed towards bare metal for ReStock.</summary>
        static Color Worn(Color c, bool restock)
        {
            Color w = restock ? Color.Lerp(c, new Color(0.62f, 0.61f, 0.59f), 0.45f) : Color.Lerp(c, Color.white, 0.14f);
            w.a = 1f;
            return w;
        }

        // ------------------------------------------------------------------ helpers
        static Vector2 V2(float z, float y) { return new Vector2(z, y); }
        static Vector3 Back(Quaternion rb, float x, float h, float d) { return pivot + rb * new Vector3(x, h, d); }
        static Vector2 BackP(Quaternion rb, float h, float d) { Vector3 p = pivot + rb * new Vector3(0f, h, d); return V2(p.z, p.y); }

        static void SidePlate(MeshKit kit, int slot, float x, float thick, params Vector2[] outline)
        {
            kit.Slot = slot;
            kit.Panel(outline, thick, new Vector3(x, 0f, 0f), Side, 0.03f, 0.0035f);
            kit.Panel(outline, thick, new Vector3(-x, 0f, 0f), Side, 0.03f, 0.0035f);
        }

        static void Rivets(MeshKit kit, Vector3 a, Vector3 b, int n, float r)
        {
            kit.Slot = METAL;
            for (int i = 0; i <= n; i++) kit.Sphere(Vector3.Lerp(a, b, i / (float)n), r, 6);
        }

        static void Web(MeshKit kit, Vector3 up, float width, params Vector3[] p)
        {
            kit.Slot = WEB;
            kit.Strap(p.Length > 2 ? MeshKit.Curve(p, 5) : p, up, width, 0.007f);
        }

        static void Buckle(MeshKit kit, Vector3 c, Quaternion r)
        {
            // open frame with a slide bar, so the strap shows through
            kit.Slot = METAL;
            const float w = 0.029f, h = 0.02f;
            Vector3 X = r * Vector3.right, Y = r * Vector3.up;
            foreach (float s in new[] { -1f, 0f, 1f }) kit.Cylinder(c - X * w + Y * (h * s), c + X * w + Y * (h * s), 0.0042f, 0.0042f, 6);
            foreach (float s in new[] { -1f, 1f }) kit.Cylinder(c + X * (w * s) - Y * h, c + X * (w * s) + Y * h, 0.0042f, 0.0042f, 6);
        }

        static Vector3[] Hoop(Vector3 c, Vector3 a, Vector3 b, float ra, float rb, int n)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                p[i] = c + a * (Mathf.Cos(t) * ra) + b * (Mathf.Sin(t) * rb);
            }
            return p;
        }

        static void Nozzle(MeshKit kit, List<KeyValuePair<Vector3, Quaternion>> list, Vector3 throat, Vector3 exhaust, float size)
        {
            exhaust.Normalize();
            Quaternion q = Quaternion.FromToRotation(Vector3.down, exhaust);
            var bell = new[] {
                new Vector2(0.034f, 0.02f) * size, new Vector2(0.026f, 0f) * size, new Vector2(0.029f, -0.022f) * size,
                new Vector2(0.040f, -0.05f) * size, new Vector2(0.053f, -0.08f) * size, new Vector2(0.060f, -0.095f) * size };
            kit.Slot = DARK; kit.Lathe(throat, q, bell, 24, true);
            kit.Slot = METAL; kit.Lathe(throat, q, bell, 24);
            Vector3 lip = throat + q * new Vector3(0f, -0.095f * size, 0f);
            list.Add(new KeyValuePair<Vector3, Quaternion>(lip + exhaust * 0.004f, Quaternion.LookRotation(exhaust, Vector3.forward)));
        }

    }
}
