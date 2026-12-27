// Feature test for the editor menu, presets, crew order and the low-level parachute (never shipped).
// Built, installed and removed again by tools/devflight/features.ps1. One KSP start: SPH -> low flight -> high flight.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using EjectionSeats;

namespace zDevFeatures
{
    static class T
    {
        public static string Flag { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/EjectionSeats/PluginData/features.flag"); } }
        public static string Dir; public static bool Knock;
        public static int Flight;
        static readonly StringBuilder log = new StringBuilder();
        public static bool On { get { if (!File.Exists(Flag)) return false; if (Dir == null) { var l = File.ReadAllLines(Flag); Dir = l[0].Trim(); Knock = l.Length > 1 && l[1].Trim() == "knock"; Directory.CreateDirectory(Dir); } return true; } }
        public static void W(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(Dir, "log.txt"), log.ToString()); }
        public static void Check(string what, bool ok) { W((ok ? "PASS " : "FAIL ") + what); }
        public static void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png")); }
        public static string F(double v) { return v.ToString("F2", CultureInfo.InvariantCulture); }
        public static string Craft(string n) { return Path.Combine(KSPUtil.ApplicationRootPath, "saves/test/Ships/SPH/" + n + ".craft"); }
        public static void Quit(string s) { File.WriteAllText(Path.Combine(Dir, "done.txt"), s); Application.Quit(); }
        public static void Launch(string craft)
        {
            // a full crew every time (features.ps1 puts the save back afterwards)
            foreach (var k in HighLogic.CurrentGame.CrewRoster.Crew) if (k.rosterStatus != ProtoCrewMember.RosterStatus.Available) k.rosterStatus = ProtoCrewMember.RosterStatus.Available;
            var node = ConfigNode.Load(Craft(craft));
            var crew = HighLogic.CurrentGame.CrewRoster.DefaultCrewForVessel(node, VesselCrewManifest.FromConfigNode(node));
            FlightDriver.StartWithNewLaunch(Craft(craft), "Squad/Flags/default", "Runway", crew);
        }
    }

    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class Boot : MonoBehaviour
    {
        IEnumerator Start()
        {
            if (!T.On) yield break;
            yield return new WaitForSecondsRealtime(1f);
            HighLogic.SaveFolder = "test";
            HighLogic.CurrentGame = GamePersistence.LoadGame("persistent", "test", true, false);
            EditorDriver.StartAndLoadVessel(T.Craft("DevMulti"), EditorFacility.SPH);
        }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class Editor : MonoBehaviour
    {
        IEnumerator Start()
        {
            if (!T.On) yield break;
            if (T.Knock) { yield return new WaitForSecondsRealtime(1f); T.Launch("DevMulti"); yield break; }   // straight from the main menu the last flight comes back instead
            float w = 0f;
            while (EditorLogic.fetch == null || EditorLogic.fetch.ship == null || EditorLogic.fetch.ship.parts.Count == 0)
            {
                w += Time.unscaledDeltaTime;
                if (w > 20f) { T.Check("test craft loads in the SPH", false); T.Quit("no craft"); yield break; }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.5f);
            var it = Test();
            while (true)
            {
                bool more;
                try { more = it.MoveNext(); } catch (System.Exception e) { T.Check("editor test threw: " + e, false); break; }
                if (!more) break;
                yield return it.Current;
            }
            InputLockManager.ClearControlLocks();
            T.Launch("DevMulti");
        }

        static bool Ev(ModuleEjectionSeat m, string n) { return m.Events[n].guiActiveEditor; }

        IEnumerator Test()
        {
            var part = EditorLogic.fetch.ship.parts[0];
            var m = part.FindModuleImplementing<ModuleEjectionSeat>();
            m.InstallSeats();
            yield return new WaitForSecondsRealtime(1f);
            var names = ((UI_ChooseOption)m.Fields["preset"].uiControlEditor).options;
            T.W("presets: " + string.Join(", ", names));
            T.Check("six shipped presets listed", names.Length == 6);
            T.Check("new seats start unchanged on Standard", m.preset == "Standard" && !Ev(m, "PresetSave") && Mathf.Abs(m.ejectInterval - 0.2f) < 0.001f);
            var g = (UI_FloatRange)m.Fields["ejectionG"].uiControlEditor; var b = (UI_FloatRange)m.Fields["burnTime"].uiControlEditor;
            T.Check("minimum 5 g and 0.01 s", g.minValue == 5f && Mathf.Abs(b.minValue - 0.01f) < 1e-5f);

            m.Fields["preset"].SetValue("Fast jet", m);
            yield return new WaitForSecondsRealtime(0.3f);
            T.Check("picking Fast jet applies it (" + m.ejectionG + " g, " + m.ejectOrder + ")", m.ejectionG == 20f && m.ejectOrder == "rear" && !Ev(m, "PresetSave"));
            m.Fields["ejectionG"].SetValue(33f, m);
            yield return new WaitForSecondsRealtime(0.3f);
            T.Check("moving a slider offers save and go back", Ev(m, "PresetSave") && Ev(m, "PresetReset") && !Ev(m, "PresetRemove"));
            UIPartActionController.Instance.SpawnPartActionWindow(part, true);
            yield return new WaitForSecondsRealtime(0.8f);
            T.Shot("menu_changed");
            yield return new WaitForSecondsRealtime(0.3f);
            m.PresetReset();
            T.Check("go back restores 20 g", m.ejectionG == 20f);
            m.Fields["ejectionG"].SetValue(33f, m);
            m.PresetSave();
            yield return new WaitForSecondsRealtime(0.3f);
            m.Fields["preset"].SetValue("Standard", m);
            T.Check("Standard gives 14 g", m.ejectionG == 14f);
            m.Fields["preset"].SetValue("Fast jet", m);
            T.Check("changed Fast jet was saved (33 g)", m.ejectionG == 33f);
            yield return new WaitForSecondsRealtime(0.3f);
            T.Check("a changed shipped preset can be restored", m.Events["PresetRemove"].guiName.StartsWith("Restore") && Ev(m, "PresetRemove"));
            EjectionPresets.Remove("Fast jet");
            m.Fields["preset"].SetValue("Fast jet", m);
            m.PresetReset();
            T.Check("restored Fast jet is 20 g again", m.ejectionG == 20f);

            var mine = new ConfigNode("EJECTION_PRESET"); mine.AddValue("name", "Dev test"); mine.AddValue("burnTime", "0.0001"); mine.AddValue("ejectionG", "999"); mine.AddValue("chuteType", "nonsense");
            T.Check("own preset saves", EjectionPresets.Save("Dev test", mine));
            yield return new WaitForSecondsRealtime(0.5f);
            m.Fields["preset"].SetValue("Dev test", m);
            T.Check("out-of-range values are limited (" + T.F(m.burnTime) + " s, " + m.ejectionG + " g, " + m.chuteType + ")", Mathf.Abs(m.burnTime - 0.01f) < 1e-5f && m.ejectionG == 50f && m.chuteType == "auto");
            EjectionPresets.Remove("Dev test");
            for (int i = 0; i < 10; i++) yield return null;
            T.Check("deleted preset falls back to Standard, settings kept (" + m.preset + ", " + m.ejectionG + " g, " + Ev(m, "PresetSave") + ")", m.preset == "Standard" && m.ejectionG == 50f && Ev(m, "PresetSave"));
            T.Check("no saved presets file left behind", !File.Exists(Path.Combine(KSPUtil.ApplicationRootPath, "PluginData/EjectionSeats/Presets.cfg")));
            m.PresetSaveNew();
            yield return new WaitForSecondsRealtime(0.6f);
            T.Shot("save_dialog");
            yield return new WaitForSecondsRealtime(0.3f);
            PopupDialog.DismissPopup("EjectionSeatsPresetName");
            yield return new WaitForSecondsRealtime(0.4f);
            T.Check("typing lock released with the dialog", InputLockManager.GetControlLock("EjectionSeats_PresetName") == ControlTypes.None);
        }
    }

    /// <summary>The main thread's work in a frame, without the wait for the 60 fps cap.</summary>
    [DefaultExecutionOrder(-32000)] public class Busy : MonoBehaviour
    {
        static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); double at = -1; public static double Last;
        void FixedUpdate() { if (at < 0) at = w.Elapsed.TotalMilliseconds; }
        void Update() { if (at < 0) at = w.Elapsed.TotalMilliseconds; }
        IEnumerator Start() { while (true) { yield return new WaitForEndOfFrame(); Last = w.Elapsed.TotalMilliseconds - at; at = -1; } }
    }

    /// <summary>Adds up the time spent in chosen methods (own time only by nesting, so read totals side by side, not summed).</summary>
    public static class Prof
    {
        static readonly System.Diagnostics.Stopwatch W = System.Diagnostics.Stopwatch.StartNew();
        public static readonly Dictionary<System.Reflection.MethodBase, double> ms = new Dictionary<System.Reflection.MethodBase, double>();
        public static void Pre(out long __state) { __state = W.ElapsedTicks; }
        public static void Post(long __state, System.Reflection.MethodBase __originalMethod) { double v; ms.TryGetValue(__originalMethod, out v); ms[__originalMethod] = v + (W.ElapsedTicks - __state) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
        public static void Install()
        {
            var h = new HarmonyLib.Harmony("devprof"); var a = new HarmonyLib.HarmonyMethod(typeof(Prof).GetMethod("Pre")); var b = new HarmonyLib.HarmonyMethod(typeof(Prof).GetMethod("Post"));
            var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            var names = new HashSet<string> { "Update", "LateUpdate", "FixedUpdate", "MoveNext", "Start", "GuardSeats", "Analyze", "ApplyCabinDamage", "CutHull", "Apply", "Build", "Queue", "IgnoreOtherCrew", "IgnoreVessel", "CollisionSignature", "UpdateLines", "Begin", "Spawn", "SpawnMany", "DeployChute", "Separate", "Create", "BlowCanopy", "Run", "OnStart" };
            foreach (var t in typeof(EjectionSequence).Assembly.GetTypes()) foreach (var m in t.GetMethods(fl)) if (names.Contains(m.Name) && !m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() != null) try { h.Patch(m, a, b); } catch { }
            foreach (var t in new[] { typeof(Vessel), typeof(Part), typeof(KerbalEVA), typeof(CollisionManager), typeof(FlightIntegrator), typeof(VesselPrecalculate), typeof(PartBuoyancy) }) foreach (var m in t.GetMethods(fl)) if ((m.Name == "Update" || m.Name == "LateUpdate" || m.Name == "FixedUpdate" || m.Name == "UpdatePartCollisionIgnores") && m.GetMethodBody() != null) try { h.Patch(m, a, b); } catch { }
        }
        public static string Top(int n, int frames)
        {
            var l = new List<KeyValuePair<System.Reflection.MethodBase, double>>(ms); l.Sort((x, y) => y.Value.CompareTo(x.Value)); var o = new StringBuilder();
            for (int i = 0; i < Mathf.Min(n, l.Count); i++) if (l[i].Value / frames > 0.02) o.Append("\n      " + (l[i].Value / frames).ToString("F2") + " ms/frame  " + l[i].Key.DeclaringType.FullName.Replace("EjectionSeats.", "") + "." + l[i].Key.Name);
            ms.Clear(); return o.ToString();
        }
    }

    /// <summary>Notes everything that touches the craft.</summary>
    public class Touch : MonoBehaviour
    {
        public readonly List<string> seen = new List<string>(); public float start;
        void OnCollisionEnter(Collision c) { Note(c, "enter"); }
        void OnCollisionStay(Collision c) { Note(c, "stay"); }
        void Note(Collision c, string what)
        {
            if (seen.Count > 14) return;
            var k = c.contacts.Length > 0 ? c.contacts[0] : default(ContactPoint);
            seen.Add("t=" + T.F(Time.time - start) + " " + what + " " + PathOf(k.thisCollider) + " <- " + PathOf(k.otherCollider) + ", impulse " + c.impulse.magnitude.ToString("F3") + ", depth " + k.separation.ToString("F3"));
        }
        static string PathOf(Collider c)
        {
            if (c == null) return "?";
            string s = c.name; int n = 0;
            for (var t = c.transform.parent; t != null && n < 3; t = t.parent, n++) s = t.name + "/" + s;
            return s + "(" + c.GetType().Name + ", layer " + c.gameObject.layer + ")";
        }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class Flight : MonoBehaviour
    {
        class K { public EjectionSequence s; public KerbalEVA eva; public string name, phase = ""; public float away = -1f, fire = -1f, chute = -1f, chuteH, landed = -1f; public bool seen; }

        IEnumerator Start()
        {
            if (!T.On) yield break;
            if (T.Knock) { yield return StartCoroutine(KnockTest()); if (T.Flight++ == 0 && !File.Exists(T.Craft("DevSolo") + ".skip")) T.Launch("DevSolo"); else T.Quit("ok"); yield break; }
            bool low = T.Flight++ == 0;
            float wait = 0f;
            while ((FlightGlobals.ActiveVessel == null || FlightGlobals.ActiveVessel.packed || !FlightGlobals.ready) && wait < 60f) { wait += Time.unscaledDeltaTime; yield return null; }
            Vessel v = FlightGlobals.ActiveVessel; Part p = v.rootPart;
            CheatOptions.UnbreakableJoints = true;
            double lat = v.latitude, lon = v.longitude;
            float alt = low ? 160f : 900f, speed = low ? 70f : 150f;
            var m = p.FindModuleImplementing<ModuleEjectionSeat>();
            m.installed = true; m.enabled = true; m.ejectInterval = 0.35f;
            if (low) { m.ejectOrder = "rear"; m.seatVariant = "escapac"; m.ejectInterval = 0.5f; } else { m.ejectionG = 20f; m.seatVariant = "stencel"; }
            m.seatEra = SeatVariant.Get(m.seatVariant).era;
            m.RefreshUI();
            for (int i = 0; i < 60; i++) { Pin(v, lat, lon, alt, speed, true); yield return new WaitForFixedUpdate(); }
            Pin(v, lat, lon, alt, speed, false);
            int crew = p.protoModuleCrew.Count;
            T.W("---- " + (low ? "low" : "high") + ": " + p.partInfo.title + ", crew " + crew + ", " + alt + " m, " + speed + " m/s");
            var order = new List<string>();
            foreach (var c in p.protoModuleCrew) order.Add(c.name + "@" + c.seatIdx);
            T.W("aboard: " + string.Join(", ", order.ToArray()));

            var ks = new List<K>();
            float nearest = 99f; var pts = new List<Vector3>(); GameObject blown = null; int under = 0; Vector3 outward = Vector3.up; var track = new StringBuilder(); bool chuteShot = false;
            int shots = 0;
            float t = 0f; bool second = false;
            if (low)
            {
                T.Check("single-kerbal eject offered", m.Events["EjectChosen"].guiActive && ((UI_ChooseOption)m.Fields["ejectWho"].uiControlFlight).options.Length == crew);
                m.ejectWho = p.protoModuleCrew[0].name; T.W("ejecting only " + m.ejectWho); ScreenMessages.PostScreenMessage("TEST SCRIPT: one kerbal leaves alone on purpose, the rest 2 s later", 5f, ScreenMessageStyle.UPPER_CENTER); m.EjectChosen();
                yield return new WaitForSeconds(2f);   // the rest fly on without them for a while
                T.Check("the others stay aboard (" + p.protoModuleCrew.Count + "), seats still armed, camera stays with the craft", p.protoModuleCrew.Count == crew - 1 && !m.expended && FlightGlobals.ActiveVessel == v);
                T.Shot("low_one_out");
                yield return null;
                m.ActionEjectNext(new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate));
                m.Eject();   // Abort in the same moment: must not be lost
                second = true;
            }
            else m.Eject();
            bool checkedAfter = false;
            GameObject hatch = null; float hatchAt = -1f;
            float limit = low ? 42f : 12f;
            while (t < limit)
            {
                yield return null;
                if (Time.timeScale < 0.99f) { Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; }
                t += Time.deltaTime;
                if (!low && t < 1f && FlightCamera.fetch != null) { FlightCamera.fetch.SetDistance(5f); FlightCamera.fetch.camPitch = 0.75f; }
                if (!low && hatch == null && hatchAt < 0f)
                {
                    hatch = GameObject.Find("EjectionSeat_Canopy");
                    if (hatch != null) { hatchAt = t; T.W("hatch blown at " + T.F(t) + " s, " + hatch.GetComponentsInChildren<MeshFilter>().Length + " piece(s), " + T.F((hatch.transform.position - p.transform.position).magnitude) + " m from the cockpit"); }
                }
                if (!low && shots < 2 && t > (shots == 0 ? 0.35f : 0.8f)) T.Shot("high_hatch" + shots++);
                foreach (var k in ks) if (k.eva != null && k.away < 0f && (k.fire >= 0f ? t > k.fire + 0.35f : k.phase == "coast" || k.phase == "freefall" || k.phase == "chute")) k.away = (k.eva.transform.position - p.transform.position).magnitude;
                // how close does a seat get to the canopy, and what does the canopy look like from below?
                if (blown == null && pts.Count == 0 && (blown = GameObject.Find("EjectionSeat_Canopy")) != null)
{
                    outward = blown.transform.InverseTransformDirection((blown.transform.position - p.transform.position).normalized);   // roughly: away from the cockpit
                    var se = FindObjectOfType<EjectionSequence>(); Vector3 eo, ed; if (se != null && se.EscapePath(out eo, out ed)) outward = blown.transform.InverseTransformDirection(ed);
                    foreach (var mf in blown.GetComponentsInChildren<MeshFilter>()) foreach (var q in mf.sharedMesh.vertices) pts.Add(blown.transform.InverseTransformPoint(mf.transform.TransformPoint(q)));
                }
                if (blown != null && t < 1.5f)
                {
                    if (!low && t < 0.8f && ks.Count > 0 && ks[0].eva != null)
                    {
                        float near = 99f; foreach (var q in pts) near = Mathf.Min(near, (blown.transform.TransformPoint(q) - ks[0].eva.transform.position - ks[0].eva.transform.up * 0.2f).magnitude);
                        track.Append("\n    t=" + T.F(t) + " " + ks[0].s.Phase + ": canopy " + T.F((blown.transform.position - p.transform.position).magnitude) + " m from the craft, seat " + T.F((ks[0].eva.transform.position - p.transform.position).magnitude) + " m, gap " + T.F(near) + " m");
                    }
                    foreach (var k in ks) if (k.eva != null && (k.phase == "rail" || k.phase == "burn" || k.phase == "coast"))
                        for (int i = 0; i < pts.Count; i += 5) nearest = Mathf.Min(nearest, (blown.transform.TransformPoint(pts[i]) - k.eva.transform.position - k.eva.transform.up * 0.2f).magnitude);
                    if (!low && under < 2 && t > (under == 0 ? 0.12f : 0.3f)) Look("canopy_below" + under++, blown.transform.position, -blown.transform.TransformDirection(outward) + p.transform.up * 0.2f, 2.6f);
                }
                if (!chuteShot && ks.Count > 0 && ks[0].eva != null && ks[0].chute > 0f && t > ks[0].chute + 5f) { chuteShot = true; var e = ks[0].eva.transform; Look((low ? "low" : "high") + "_chute_below", e.position + e.up * 5f, -e.up + e.forward * 0.15f, 6f); }
                foreach (var s in FindObjectsOfType<EjectionSequence>())
                    if (ks.Find(x => x.s == s) == null && s.eva != null) ks.Add(new K { s = s, eva = s.eva, name = s.eva.vessel.vesselName, seen = true });
                foreach (var k in ks)
                {
                    if (k.s == null || k.eva == null || k.phase == k.s.Phase || k.s.Phase == null) continue;
                    k.phase = k.s.Phase;
                    if (k.phase == "rail") k.fire = t;
                    
                    if (k.phase == "chute") { k.chute = t; k.chuteH = (float)k.eva.vessel.radarAltitude; }
                    if (k.phase == "landed") { k.landed = t; T.W(k.name + " touchdown at " + T.F(k.eva.vessel.srfSpeed) + " m/s"); }
                    if (k == ks[0] && (k.phase == "burn" || k.phase == "chute")) T.Shot((low ? "low_" : "high_") + k.phase);
                }
                if (!checkedAfter && t > 1.4f)
                {
                    checkedAfter = true;
                    T.Check("everyone left (" + ks.Count + "/" + crew + "), used seats '" + m.usedSeats + "', expended " + m.expended, ks.Count == crew && m.expended);
                }
                if (low && ks.Count == crew && ks.TrueForAll(k => k.landed > 0f || k.eva == null)) break;
            }
            yield return new WaitForSeconds(1.5f);
            T.Shot(low ? "low_end" : "high_end");
            foreach (var k in ks)
                T.W(k.name + ": fired " + T.F(k.fire) + ", chute phase " + T.F(k.chute) + " (" + T.F(k.chute - k.fire) + " s later, " + T.F(k.chuteH) + " m), landed " + T.F(k.landed) + ", " + (k.eva != null && k.eva.vessel != null ? "alive" : "LOST"));
            if (pts.Count > 0) T.W("closest seat got to the canopy: " + T.F(nearest) + " m" + track);
            T.Check("nobody hangs beside the cockpit after firing (" + string.Join(", ", ks.ConvertAll(k => T.F(k.away) + " m").ToArray()) + " out after 0.35 s)", ks.TrueForAll(k => k.away > 2.5f));
            if (!low) T.Check("seat fires as soon as the canopy is clear (" + T.F(ks[0].fire) + " s after the button)", ks[0].fire > 0f && ks[0].fire < 0.45f);
            if (low)
            {
                T.Check("one alone, then the rest", second && ks.Count == crew && ks.FindAll(k => k.fire > 0f).Count == crew - 1);
                T.Check("everyone survived", ks.TrueForAll(k => k.eva != null));
                T.Check("fast parachute used", ks.TrueForAll(k => k.chute > 0f && k.chute - k.fire < 2f));
                T.Launch("DevSolo");
            }
            else
            {
                T.Check("hatch blown off a moving craft", hatchAt >= 0f && hatchAt < 0.5f);
                T.Check("normal delays when high", ks.Count == 1 && ks[0].chute - ks[0].fire > 1.8f);
                yield return new WaitForSecondsRealtime(0.5f);
                T.Quit("ok");
            }
        }

        /// <summary>
        /// How much does an ejection turn the craft? Above the atmosphere nothing else can, so any spin is the mod's
        /// doing; in air the same flight without an ejection is the yardstick.
        /// </summary>
        /// <summary>Draws the current view off screen, CPU and graphics card together, with groups of things switched off.</summary>
        static void DrawCost(string when, Vessel craft)
        {
            var cam = FlightCamera.fetch.mainCamera; var rt = new RenderTexture(2560, 1440, 24); var px = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var g = new Dictionary<string, List<Component>>(); string[] order = { "nothing", "lights", "flames", "smoke & sparks", "parachute lines", "parachutes", "kerbals", "seats", "everything ejected" }; foreach (var n in order) g[n] = new List<Component>();
            foreach (var l in FindObjectsOfType<Light>()) if (l.enabled && l.type == LightType.Point && (l.name == "rocketLight" || l.name == "glow" || l.name == "EjectionSeat_Flash")) g["lights"].Add(l);
            foreach (var x in FindObjectsOfType<ParticleSystemRenderer>()) if (x.enabled) g["smoke & sparks"].Add(x);
            foreach (var x in FindObjectsOfType<MeshRenderer>()) if (x.enabled && x.name.StartsWith("flame")) g["flames"].Add(x);
            foreach (var x in FindObjectsOfType<ChuteRig>()) foreach (var y in x.GetComponentsInChildren<Renderer>()) if (y.enabled) { g["parachutes"].Add(y); if (y is LineRenderer || y.name == "lines") g["parachute lines"].Add(y); }
            foreach (var q in FlightGlobals.VesselsLoaded) if (q != craft) foreach (var y in q.GetComponentsInChildren<Renderer>()) if (y.enabled && !(y is ParticleSystemRenderer) && !y.name.StartsWith("flame")) g[q.isEVA ? "kerbals" : "seats"].Add(y);
            foreach (var n in new[] { "lights", "flames", "smoke & sparks", "parachutes", "kerbals", "seats" }) g["everything ejected"].AddRange(g[n]);
            var old = cam.targetTexture; cam.targetTexture = rt; var o = new StringBuilder(); double all = 0; int near = 0;
            foreach (var q in FlightGlobals.VesselsLoaded) if (q.isEVA && (q.transform.position - cam.transform.position).magnitude < 60f) near++;
            foreach (var n in order)
            {
                foreach (var x in g[n]) { if (x is Light) ((Light)x).enabled = false; else ((Renderer)x).enabled = false; }
                var ts = new List<double>();
                for (int i = 0; i < 6; i++) { var sw = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; ts.Add(sw.Elapsed.TotalMilliseconds); }
                ts.Sort(); double med = (ts[2] + ts[1]) / 2; if (n == "nothing") all = med; o.Append(n == "nothing" ? "all on " + med.ToString("F1") + " ms" : ", " + n + " (" + g[n].Count + ") " + (all - med).ToString("F1"));
                foreach (var x in g[n]) { if (x is Light) ((Light)x).enabled = true; else ((Renderer)x).enabled = true; }
            }
            cam.targetTexture = old; Destroy(rt); Destroy(px); int pt = 0; foreach (var ps in FindObjectsOfType<ParticleSystem>()) pt += ps.particleCount;
            T.W("  DRAW " + when + " (" + near + " kerbals within 60 m, " + pt + " particles): " + o);
        }

        /// <summary>Photograph the opening straight on, close up, and say what is inside.</summary>
        static Vector3 openingLocal, outLocal;
        static void Opening(string name, Part p) { p.StartCoroutine(OpeningLate(name, p)); }
        static System.Collections.IEnumerator OpeningLate(string name, Part p)
        {
            yield return new WaitForEndOfFrame();   // what the player sees, after everything has moved
            foreach (var fp in FindObjectsOfType<FollowPart>()) if (fp.target == p.transform) T.W("    " + name + " " + fp.name + " is " + T.F((fp.transform.position - p.transform.position).magnitude) + " m off its cabin");
            var se = FindObjectOfType<EjectionSequence>(); Vector3 o, d;
            if (outLocal == Vector3.zero && se != null && se.EscapePath(out o, out d)) { outLocal = p.transform.InverseTransformDirection(d); openingLocal = p.transform.InverseTransformPoint(o); }
            if (outLocal == Vector3.zero) yield break;
            int rs = 0, on = 0; bool active = false; foreach (var g in FindObjectsOfType<GameObject>()) if (g.name == "EjectionSeat_Interior") { active = true; foreach (var r in g.GetComponentsInChildren<Renderer>()) { rs++; if (r.enabled) on++; } }
            T.W("    interior in " + name + ": copy " + (active ? "there" : "MISSING") + ", " + on + "/" + rs + " renderers on, IVA " + (p.internalModel != null ? "there" : "gone") + ", camera " + CameraManager.Instance.currentCameraMode + ", active " + FlightGlobals.ActiveVessel.vesselName);
            Look(name, p.transform.TransformPoint(openingLocal), p.transform.TransformDirection(outLocal) + p.transform.up * 0.25f, 4.5f);
        }

        /// <summary>The real game camera, moved near the cabin, as it lands on the screen.</summary>
        IEnumerator Screens(Part p, string tag)
        {
            var cam = FlightCamera.fetch.mainCamera; Vector3 up = p.transform.TransformDirection(outLocal), side = Vector3.Cross(up, p.transform.up).normalized; int i = 0;
            foreach (var dir in new[] { up, up + side, side * 1.2f + up * 0.45f, up * 0.5f - side + p.transform.up * 0.6f })
            {
                Vector3 want = dir.normalized; Camera.CameraCallback put = x => { if (x == cam) { x.transform.position = p.transform.position + want * 9f; x.transform.LookAt(p.transform.position, up + p.transform.up * 0.01f); } };
                Camera.onPreCull += put; yield return null; yield return new WaitForEndOfFrame();
                var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(T.Dir, "screen_" + tag + i++ + ".png"), tex.EncodeToPNG()); Destroy(tex); Camera.onPreCull -= put;
            }
        }

        /// <summary>A full 16-seat cabin on one Abort press: frame times per phase and what they are made of.</summary>
        IEnumerator MassTest()
        {
            float wait = 0f;
            while ((FlightGlobals.ActiveVessel == null || FlightGlobals.ActiveVessel.packed || !FlightGlobals.ready) && wait < 60f) { wait += Time.unscaledDeltaTime; yield return null; }
            Vessel v = FlightGlobals.ActiveVessel; Part p = v.rootPart; Prof.Install(); gameObject.AddComponent<Busy>(); var draws = new List<float> { 2.35f, 3.4f, 6.5f, 14f };
            CheatOptions.UnbreakableJoints = true; double lat = v.latitude, lon = v.longitude;
            while (p.protoModuleCrew.Count < p.CrewCapacity) { var k = HighLogic.CurrentGame.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew); if (!p.AddCrewmember(k)) break; k.rosterStatus = ProtoCrewMember.RosterStatus.Assigned; }
            v.SpawnCrew(); yield return new WaitForSecondsRealtime(1f);
            var m = p.FindModuleImplementing<ModuleEjectionSeat>(); m.installed = true; m.enabled = true; m.ejectInterval = File.ReadAllText(Path.Combine(T.Dir, "mass.txt")).Trim() == "0" ? 0f : EjectionSettings.Get().sequenceInterval; m.lowLevelChute = false; m.chuteOpenTime = 3f; m.RefreshUI();
            int crew = p.protoModuleCrew.Count; T.W("MASS " + p.partInfo.title + ", crew " + crew + ", interval " + T.F(m.ejectInterval));
            for (int i = 0; i < 25; i++) { Pin(v, lat, lon, 1800f, 120f, true); yield return new WaitForFixedUpdate(); }
            Pin(v, lat, lon, 0f, 120f, false);
            float t = 0f; string[] names = { "before", "leaving", "separating", "parachutes" }; float[] ends = { 1.5f, 5.5f, 9f, 15f };
            float lastChute = -1f; bool killed = false; EjectionSequence victim = null; int rigsBefore = 0;
            for (int ph = 0; ph < names.Length; ph++)
            {
                if (ph == 1) v.ActionGroups.SetGroup(KSPActionGroup.Abort, true);
                var ft = new List<double>(); var sw = System.Diagnostics.Stopwatch.StartNew(); double last = 0; int gc = System.GC.CollectionCount(0), steps = 0; float fx = Time.fixedTime, t0 = t; Prof.ms.Clear();
                while (t < ends[ph]) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; yield return null; t += Time.deltaTime; ft.Add(Busy.Last);
                    if (draws.Count > 0 && t > draws[0]) { DrawCost(T.F(t - 1.5f) + " s after Abort", v); draws.RemoveAt(0); yield return null; yield return null; t += Time.deltaTime * 2; } if (ft.Count == 25 && ph > 0) T.Shot("mass_" + names[ph]); if (ph > 0 && (ft.Count == 20 || ft.Count == 60 || ft.Count == 150)) Opening("open_" + names[ph] + ft.Count, p); if (ph > 0 && ft.Count == 70 && outLocal != Vector3.zero) StartCoroutine(Screens(p, names[ph])); }
                steps = Mathf.RoundToInt((Time.fixedTime - fx) / 0.02f); int parts = 0; foreach (var ps in FindObjectsOfType<ParticleSystem>()) parts += ps.particleCount;
                var s = new List<double>(ft); s.Sort(); double sum = 0; foreach (var x in ft) sum += x;
                T.W("  " + names[ph] + ": " + "work per frame: average " + (sum / ft.Count).ToString("F1") + " ms, 99% " + s[(int)(s.Count * 0.99)].ToString("F0") + " ms, worst " + s[s.Count - 1].ToString("F0") + " ms; real " + T.F(sw.Elapsed.TotalSeconds) + " s for " + T.F(t - t0) + " s, " + steps + " steps, GC " + (System.GC.CollectionCount(0) - gc)
                    + "; now: vessels " + FlightGlobals.VesselsLoaded.Count + ", chutes " + FindObjectsOfType<ChuteRig>().Length + ", lines " + FindObjectsOfType<LineRenderer>().Length + ", lights " + FindObjectsOfType<Light>().Length + ", particles " + parts + Prof.Top(16, ft.Count));
            }
            // the lines must really be drawn: the same picture with and without them has to differ
            yield return new WaitForEndOfFrame();
            foreach (var rig in FindObjectsOfType<ChuteRig>())
            {
                var lr = rig.transform.Find("lines"); if (lr == null) continue;
                var mc = FlightCamera.fetch.mainCamera; Vector3 op = mc.transform.position; Quaternion oq = mc.transform.rotation;
                Vector3 mid = rig.transform.position + rig.transform.up * 2.5f, side = Vector3.Cross(rig.transform.up, Vector3.right + Vector3.forward * 0.3f).normalized;
                mc.transform.position = mid + side * 7f; mc.transform.LookAt(mid, rig.transform.up); rig.SendMessage("LateUpdate");
                var a = Grab(mc); File.WriteAllBytes(Path.Combine(T.Dir, "lines.png"), a.EncodeToPNG()); lr.GetComponent<Renderer>().enabled = false; var b = Grab(mc); lr.GetComponent<Renderer>().enabled = true;
                mc.transform.position = op; mc.transform.rotation = oq;
                var pa = a.GetPixels32(); var pb = b.GetPixels32(); int diff = 0; for (int i = 0; i < pa.Length; i++) if (Mathf.Abs(pa[i].r - pb[i].r) + Mathf.Abs(pa[i].g - pb[i].g) + Mathf.Abs(pa[i].b - pb[i].b) > 20) diff++;
                T.Check("parachute lines are visible (" + diff + " pixels)", diff > 1000); break;
            }
            // a kerbal killed under the canopy takes the parachute along
            foreach (var s in FindObjectsOfType<EjectionSequence>()) if (s.Phase == "chute" && s.eva != null) { victim = s; break; }
            if (victim != null)
            {
                rigsBefore = FindObjectsOfType<ChuteRig>().Length; Vector3 at = victim.transform.position; victim.eva.part.explode();
                yield return null; yield return null; yield return null;
                T.Check("a dead kerbal's parachute is gone (" + rigsBefore + " -> " + FindObjectsOfType<ChuteRig>().Length + ")", FindObjectsOfType<ChuteRig>().Length == rigsBefore - 1);
            }
            else T.Check("someone is under a parachute", false);
            int left = p.protoModuleCrew.Count; T.Check("everyone left (" + left + " still aboard)", left == 0);
        }

        IEnumerator KnockTest()
        {
            if (File.Exists(Path.Combine(T.Dir, "mass.txt"))) { yield return StartCoroutine(MassTest()); T.Quit("ok"); yield break; }
            float wait = 0f;
            while ((FlightGlobals.ActiveVessel == null || FlightGlobals.ActiveVessel.packed || !FlightGlobals.ready) && wait < 60f) { wait += Time.unscaledDeltaTime; yield return null; }
            Vessel v = FlightGlobals.ActiveVessel; Part p = v.rootPart;
            CheatOptions.UnbreakableJoints = true;
            double lat = v.latitude, lon = v.longitude;
            var m = p.FindModuleImplementing<ModuleEjectionSeat>();
            m.installed = true; m.enabled = true; m.ejectInterval = T.Flight == 0 ? EjectionSettings.Get().sequenceInterval : 0f; m.RefreshUI();
            T.W(p.partInfo.title + ", crew " + p.protoModuleCrew.Count + ", mass " + T.F(p.mass) + " t, interval " + T.F(m.ejectInterval));
            outLocal = Vector3.zero;
            foreach (string stage in File.Exists(Path.Combine(T.Dir, "abort.txt")) ? new[] { "air abort" } : p.protoModuleCrew.Count > 1 ? new[] { "space control", "space one", "air control", "space rest" } : new[] { "air watch" })
            {
                bool air = stage.StartsWith("air");
                for (int i = 0; i < 25; i++) { Pin(v, lat, lon, air ? 900f : 80000f, 100f, true); yield return new WaitForFixedUpdate(); }
                Pin(v, lat, lon, 0f, 100f, false);
                v.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
                int crew = p.protoModuleCrew.Count;
                if (stage.EndsWith("one")) { m.ejectWho = p.protoModuleCrew[0].name; m.EjectChosen(); }
                if (stage.EndsWith("rest") || stage.EndsWith("watch")) m.Eject();
                if (stage.EndsWith("abort")) v.ActionGroups.SetGroup(KSPActionGroup.Abort, true);   // everyone, the way a player does it
                var moved = new Dictionary<EjectionSequence, float>(); var clock = System.Diagnostics.Stopwatch.StartNew(); double lastTick = 0, worst = 0;
                bool watch = stage.EndsWith("watch"); Rigidbody hatch = null; Touch hatchTouch = null, seatTouch = null; EjectionSequence rider = null;
                var fired = new Dictionary<EjectionSequence, float>();
                Quaternion r0 = p.rb.rotation; Vector3 w0 = p.rb.angularVelocity; float t = 0f, max = 0f; int lines = 0;
                var at = new StringBuilder();
                var touch = p.gameObject.GetComponent<Touch>() ?? p.gameObject.AddComponent<Touch>(); touch.seen.Clear(); touch.start = Time.time;
                while (t < 2f)
                {
                    yield return new WaitForFixedUpdate();
                    t += Time.fixedDeltaTime;
                    double tick = clock.Elapsed.TotalMilliseconds; worst = System.Math.Max(worst, tick - lastTick); lastTick = tick;
                    Vector3 w = p.rb.angularVelocity;
                    if (watch && t < 1.4f)
                    {
                        if (hatch == null) { var g = GameObject.Find("EjectionSeat_Canopy"); if (g != null) { hatch = g.GetComponent<Rigidbody>(); hatchTouch = g.AddComponent<Touch>(); hatchTouch.start = touch.start; } }
                        if (rider == null) { rider = FindObjectOfType<EjectionSequence>(); if (rider != null) { seatTouch = rider.gameObject.AddComponent<Touch>(); seatTouch.start = touch.start; } }
                        var kb = rider != null ? rider.GetComponent<Rigidbody>() : null;
                        T.W("  t=" + T.F(t) + " " + (rider != null ? rider.Phase : "-") + " craft v " + T.F(p.rb.velocity.magnitude)
                            + (hatch != null ? " | canopy rel v " + T.F((hatch.velocity - p.rb.velocity).magnitude) + " mass " + hatch.mass + " drag " + hatch.drag + " kin " + hatch.isKinematic + " cd " + T.F((hatch.position - p.rb.position).magnitude) : "")
                            + (kb != null ? " | seat rel v " + T.F((kb.velocity - p.rb.velocity).magnitude) + " dist " + T.F((kb.position - p.rb.position).magnitude) + " kin " + kb.isKinematic + " cons " + kb.constraints + " det " + kb.detectCollisions + " joints " + kb.GetComponents<Joint>().Length + " drag " + kb.drag + " mass " + T.F(kb.mass) : "")
                            + " active=" + FlightGlobals.ActiveVessel.vesselName);
                    }
                    if ((w - w0).magnitude > 0.03f && lines++ < 12) at.Append("\n    t=" + T.F(t) + " spin " + w0.ToString("F2") + " -> " + w.ToString("F2") + " rad/s");
                    w0 = w; max = Mathf.Max(max, w.magnitude);
                    foreach (var s in FindObjectsOfType<EjectionSequence>()) { if (s.Phase == "rail" && !fired.ContainsKey(s)) fired[s] = t; if (!moved.ContainsKey(s) && (s.transform.position - p.transform.position).magnitude > 4f) moved[s] = t; }
                }
                float turned = Quaternion.Angle(r0, p.rb.rotation);
                var ft = new List<string>(); foreach (var f in fired.Values) ft.Add(T.F(f));
                T.W(stage + ": crew " + crew + " -> " + p.protoModuleCrew.Count + ", fired at [" + string.Join(", ", ft.ToArray()) + "], pod turned " + T.F(turned) + " deg in 2 s, top spin " + max.ToString("F3") + " rad/s" + at);
                var mt = new List<string>(); foreach (var f in moved) mt.Add(f.Key.name + " " + T.F(f.Value)); T.W("    4 m out at: " + string.Join(", ", mt.ToArray()) + "; real time " + T.F(clock.Elapsed.TotalSeconds) + " s for " + T.F(t) + " s of game, longest freeze " + worst.ToString("F0") + " ms");
                if (stage.EndsWith("abort"))
                {
                    float a = 99f, b = -1f; foreach (var f in fired.Values) { a = Mathf.Min(a, f); b = Mathf.Max(b, f); }
                    var at2 = new List<float>(fired.Values); at2.Sort(); bool even = fired.Count == crew; for (int q = 1; q < at2.Count; q++) if (Mathf.Abs(at2[q] - at2[q - 1] - m.ejectInterval) > 0.03f) even = false;
                    T.Check("seats fire " + T.F(m.ejectInterval) + " s apart, all of them", even);
                    T.Check("no long freeze", worst < 400);
                    var still = 0; foreach (var s in moved.Keys) if (s != null && s.eva != null) foreach (var c in s.eva.characterColliders) if (c != null && c.isTrigger) still++;
                    T.Check("kerbals are solid again", still == 0);
                }
                foreach (var h in touch.seen) T.W("    touched " + h);
                if (hatchTouch != null) foreach (var h in hatchTouch.seen) T.W("    canopy touched " + h);
                if (seatTouch != null) foreach (var h in seatTouch.seen) T.W("    kerbal touched " + h);
            }
        }

        /// <summary>Photograph something from a chosen side.</summary>
        static Texture2D Grab(Camera c)
        {
            var rt = new RenderTexture(900, 700, 24); var old = c.targetTexture; c.targetTexture = rt; c.Render(); c.targetTexture = old;
            RenderTexture.active = rt; var t = new Texture2D(900, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); t.Apply(); RenderTexture.active = null; Destroy(rt); return t;
        }

        static void Look(string name, Vector3 at, Vector3 from, float dist)
        {
            var src = FlightCamera.fetch.mainCamera; var cam = new GameObject("devLook").AddComponent<Camera>();
            cam.CopyFrom(src); cam.cullingMask = src.cullingMask; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.6f, 0.8f); cam.nearClipPlane = 0.05f; cam.fieldOfView = 45f;
            var rt = new RenderTexture(900, 700, 24); cam.targetTexture = rt;
            cam.transform.position = at + from.normalized * dist; cam.transform.LookAt(at, FlightGlobals.upAxis);
            cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(900, 700, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(T.Dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex); Destroy(cam.gameObject);
        }

        static void Pin(Vessel v, double lat, double lon, float alt, float speed, bool place)
        {
            Vector3 up = v.mainBody.GetSurfaceNVector(lat, lon), fwd = Vector3.ProjectOnPlane(Vector3.right, up).normalized;
            v.IgnoreGForces(10); v.Landed = false; v.Splashed = false; v.situation = Vessel.Situations.FLYING;
            if (place) { v.SetPosition(v.mainBody.GetWorldSurfacePosition(lat, lon, v.mainBody.TerrainAltitude(lat, lon) + alt)); v.SetRotation(Quaternion.LookRotation(-up, fwd)); }
            v.ChangeWorldVelocity((Vector3d)(fwd * speed) - v.srf_velocity);
            foreach (var p in v.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }
    }
}
