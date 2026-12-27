using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace EjectionSeats
{
    /// <summary>
    /// Named sets of seat settings. Shipped ones come from GameData/EjectionSeats/Presets.cfg; whatever the player
    /// saves goes to PluginData/EjectionSeats/Presets.cfg in the KSP folder (not in GameData, so replacing the mod
    /// folder keeps it). A saved preset with a shipped preset's name replaces it until it is removed again.
    /// </summary>
    public static class EjectionPresets
    {
        public const string NodeName = "EJECTION_PRESET";
        public const string Standard = "Standard";

        public class Preset
        {
            public string name;
            public ConfigNode node;
            public bool saved;      // the player's own (or their version of a shipped one)
            public bool shipped;    // exists in the mod's own file
        }

        static List<Preset> list;
        static DateTime shippedStamp, savedStamp;
        static float nextCheck;

        /// <summary>Goes up whenever the presets change, so open menus know to refresh their lists.</summary>
        public static int Version { get; private set; }

        static string ShippedPath { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/EjectionSeats/Presets.cfg"); } }
        static string SavedPath { get { return Path.Combine(KSPUtil.ApplicationRootPath, "PluginData/EjectionSeats/Presets.cfg"); } }

        static DateTime Stamp(string path)
        {
            try { return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue; }
            catch { return DateTime.MinValue; }
        }

        /// <summary>All presets, shipped order first. Files edited by hand are picked up within a couple of seconds.</summary>
        public static List<Preset> All
        {
            get
            {
                if (list != null && Time.realtimeSinceStartup < nextCheck) return list;
                nextCheck = Time.realtimeSinceStartup + 2f;
                DateTime a = Stamp(ShippedPath), b = Stamp(SavedPath);
                if (list != null && a == shippedStamp && b == savedStamp) return list;
                shippedStamp = a; savedStamp = b;
                var l = new List<Preset>();
                Read(ShippedPath, l, false);
                Read(SavedPath, l, true);
                if (l.Count == 0) l.Add(new Preset { name = Standard, node = new ConfigNode(NodeName), shipped = true });
                list = l;
                Version++;
                return list;
            }
        }

        static void Read(string path, List<Preset> into, bool saved)
        {
            try
            {
                if (!File.Exists(path)) return;
                ConfigNode root = ConfigNode.Load(path);
                if (root == null) return;
                foreach (ConfigNode n in root.GetNodes(NodeName))
                {
                    string name = CleanName(n.GetValue("name"));
                    if (name.Length == 0) continue;
                    var p = into.Find(x => Same(x.name, name));
                    if (p == null) into.Add(p = new Preset { name = name });
                    p.node = n;
                    if (saved) p.saved = true; else p.shipped = true;
                }
            }
            catch (Exception e) { Log.Warn("could not read presets from " + path + ": " + e.Message); }
        }

        public static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        public static Preset Find(string name) { return All.Find(x => Same(x.name, name)); }

        /// <summary>A name that survives being written to a config file.</summary>
        public static string CleanName(string s)
        {
            if (s == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s) sb.Append(char.IsControl(c) || "{}=/\\#<>".IndexOf(c) >= 0 ? ' ' : c);
            string r = sb.ToString().Trim();
            while (r.Contains("  ")) r = r.Replace("  ", " ");
            return r.Length > 32 ? r.Substring(0, 32).Trim() : r;
        }

        /// <summary>Saves (or replaces) one of the player's presets. False if the file could not be written.</summary>
        public static bool Save(string name, ConfigNode values)
        {
            return Rewrite(name, values);
        }

        /// <summary>Removes the player's preset; a shipped preset of the same name comes back.</summary>
        public static bool Remove(string name) { return Rewrite(name, null); }

        static bool Rewrite(string name, ConfigNode values)
        {
            try
            {
                var root = new ConfigNode();
                bool written = false;
                if (File.Exists(SavedPath))
                {
                    ConfigNode old = ConfigNode.Load(SavedPath);
                    if (old == null && new FileInfo(SavedPath).Length > 0) throw new IOException("the saved presets file could not be read, so it was left alone");
                    if (old != null)
                        foreach (ConfigNode n in old.GetNodes(NodeName))
                        {
                            if (!Same(CleanName(n.GetValue("name")), name)) { root.AddNode(n); continue; }
                            if (values != null && !written) { root.AddNode(values); written = true; }
                        }
                }
                if (values != null && !written) root.AddNode(values);
                Directory.CreateDirectory(Path.GetDirectoryName(SavedPath));
                if (root.nodes.Count == 0) File.Delete(SavedPath);
                else if (!root.Save(SavedPath)) throw new IOException("KSP could not write the file");
                list = null;
                return true;
            }
            catch (Exception e)
            {
                Log.Warn("saving presets failed: " + e.Message);
                return false;
            }
        }
    }

    /// <summary>The preset part of the right-click menu in the editor.</summary>
    public partial class ModuleEjectionSeat
    {
        // what a preset holds. The seat itself, and how long this cockpit waits, belong to the craft rather than a preset.
        static readonly string[] presetKeys = { "ejectionG", "burnTime", "ejectPitch", "ejectYaw", "chuteDelay", "chuteOpenTime", "chuteType",
                                                "lowLevelChute", "blowCanopy", "showInterior", "ejectOrder", "ejectInterval" };
        int presetVersion = -1;
        bool presetDirty = true;
        bool applyingPreset;

        static FieldInfo KeyField(string key) { return typeof(ModuleEjectionSeat).GetField(key, BindingFlags.Public | BindingFlags.Instance); }

        /// <summary>The value a preset gives this setting, limited to what the menu allows; null if it doesn't set it.</summary>
        object PresetValue(ConfigNode n, string key)
        {
            if (n == null || !n.HasValue(key)) return null;
            string s = n.GetValue(key);
            int comment = s.IndexOf("//", StringComparison.Ordinal);
            s = (comment >= 0 ? s.Substring(0, comment) : s).Trim();
            FieldInfo f = KeyField(key);
            if (f.FieldType == typeof(float))
            {
                float v;
                if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v)) return null;
                var range = Fields[key].uiControlEditor as UI_FloatRange;
                return range != null ? Mathf.Clamp(v, range.minValue, range.maxValue) : v;
            }
            if (f.FieldType == typeof(bool))
            {
                bool v;
                return bool.TryParse(s, out v) ? (object)v : null;
            }
            var choice = Fields[key].uiControlEditor as UI_ChooseOption;
            return choice == null || choice.options == null || Array.IndexOf(choice.options, s) >= 0 ? s : null;
        }

        bool MatchesPreset(ConfigNode n)
        {
            foreach (var key in presetKeys)
            {
                object want = PresetValue(n, key);
                if (want == null) continue;
                object have = KeyField(key).GetValue(this);
                if (want is float ? Mathf.Abs((float)want - (float)have) > 0.0051f : !want.Equals(have)) return false;
            }
            return true;
        }

        void ApplyPreset(ConfigNode n)
        {
            applyingPreset = true;
            try
            {
                foreach (var key in presetKeys)
                {
                    object v = PresetValue(n, key);
                    if (v != null) KeyField(key).SetValue(this, v);
                }
            }
            finally { applyingPreset = false; }
            analysisDirty = true;
            presetDirty = true;
            if (previewOn) BuildPreview();
        }

        ConfigNode PresetNode(string name)
        {
            var n = new ConfigNode(EjectionPresets.NodeName);
            n.AddValue("name", name);
            foreach (var key in presetKeys)
            {
                object v = KeyField(key).GetValue(this);
                n.AddValue(key, v is float ? ((float)v).ToString("0.###", CultureInfo.InvariantCulture) : v.ToString());
            }
            return n;
        }

        IEnumerable<ModuleEjectionSeat> WithCounterparts()
        {
            yield return this;
            foreach (Part p in part.symmetryCounterparts)
            {
                var m = p != null ? p.FindModuleImplementing<ModuleEjectionSeat>() : null;
                if (m != null) yield return m;
            }
        }

        void OnPresetPicked(object o)
        {
            if (applyingPreset || !HighLogic.LoadedSceneIsEditor) return;
            var p = EjectionPresets.Find(preset);
            if (p == null) return;
            foreach (var m in WithCounterparts()) { m.preset = p.name; m.ApplyPreset(p.node); }
            if (EditorLogic.fetch != null) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        /// <summary>Keeps the preset list and its buttons in step with the settings (editor only).</summary>
        void UpdatePresetUI()
        {
            var all = EjectionPresets.All;
            bool listChanged = presetVersion != EjectionPresets.Version;
            // never while a slider is being dragged: buttons appearing under the mouse would move it
            if (!listChanged && (!presetDirty || Input.GetMouseButton(0))) return;
            presetDirty = false;

            var p = EjectionPresets.Find(preset);
            if (p == null) p = EjectionPresets.Find(EjectionPresets.Standard) ?? all[0];
            preset = p.name;
            if (listChanged)
            {
                presetVersion = EjectionPresets.Version;
                var names = new string[all.Count];
                for (int i = 0; i < names.Length; i++) names[i] = all[i].name;
                var choice = Fields["preset"].uiControlEditor as UI_ChooseOption;
                if (choice != null) { choice.options = names; choice.display = names; }
            }

            bool changed = installed && !MatchesPreset(p.node);
            Events["PresetReset"].guiActiveEditor = changed;
            Events["PresetReset"].guiName = "Go back to \"" + p.name + "\"";
            Events["PresetSave"].guiActiveEditor = changed;
            Events["PresetSave"].guiName = "Save changes to \"" + p.name + "\"";
            Events["PresetSaveNew"].guiActiveEditor = installed;
            Events["PresetRemove"].guiActiveEditor = installed && p.saved;
            Events["PresetRemove"].guiName = p.shipped ? "Restore original \"" + p.name + "\"" : "Delete preset \"" + p.name + "\"";
            if (listChanged) MonoUtilities.RefreshPartContextWindow(part);
        }

        [KSPEvent(guiName = "Go back to preset", guiActiveEditor = false, groupName = GROUP, groupDisplayName = GROUP_TITLE)]
        public void PresetReset() { OnPresetPicked(null); }

        [KSPEvent(guiName = "Save changes to preset", guiActiveEditor = false, groupName = GROUP, groupDisplayName = GROUP_TITLE)]
        public void PresetSave() { StorePreset(preset); }

        [KSPEvent(guiName = "Save as new preset...", guiActiveEditor = false, groupName = GROUP, groupDisplayName = GROUP_TITLE)]
        public void PresetSaveNew()
        {
            string typed = "";
            // keep typed letters from triggering editor shortcuts (ReleaseNameLock undoes it however the dialog closes)
            InputLockManager.SetControlLock(ControlTypes.KEYBOARDINPUT, NameLock);
            var dialog = new MultiOptionDialog("EjectionSeatsPresetName",
                "Name for these ejection seat settings.\nUsing the name of an existing preset replaces it.", "Save preset", HighLogic.UISkin,
                new DialogGUITextInput(typed, false, 32, s => { typed = s; return s; }, 28f),
                new DialogGUIHorizontalLayout(
                    new DialogGUIButton("Save", () =>
                    {
                        string name = EjectionPresets.CleanName(typed);
                        if (name.Length == 0) ScreenMessages.PostScreenMessage("Type a name for the preset first.", 3f);
                        else StorePreset(name);
                    }, () => EjectionPresets.CleanName(typed).Length > 0, true),
                    new DialogGUIButton("Cancel", () => { }, true)));
            namePopup = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), dialog, false, HighLogic.UISkin);
            namePopupOwner = this;
        }

        const string NameLock = "EjectionSeats_PresetName";
        static PopupDialog namePopup;
        static ModuleEjectionSeat namePopupOwner;

        /// <summary>Gives the keyboard back once the name dialog is gone - closed, dismissed by KSP, or its part deleted.</summary>
        void ReleaseNameLock(bool leaving)
        {
            if (namePopupOwner != this || (namePopup != null && !leaving)) return;
            if (namePopup != null) namePopup.Dismiss();
            namePopup = null;
            namePopupOwner = null;
            InputLockManager.RemoveControlLock(NameLock);
        }

        void StorePreset(string name)
        {
            var existing = EjectionPresets.Find(name);
            if (existing != null) name = existing.name;
            if (!EjectionPresets.Save(name, PresetNode(name)))
            {
                ScreenMessages.PostScreenMessage("The preset could not be saved - see KSP.log.", 5f);
                return;
            }
            foreach (var m in WithCounterparts()) { m.preset = name; m.presetDirty = true; }
            ScreenMessages.PostScreenMessage("Saved ejection seat preset \"" + name + "\".", 3f);
        }

        [KSPEvent(guiName = "Delete preset", guiActiveEditor = false, groupName = GROUP, groupDisplayName = GROUP_TITLE)]
        public void PresetRemove()
        {
            var p = EjectionPresets.Find(preset);
            if (p == null || !p.saved) return;
            string text = p.shipped ? "Put \"" + p.name + "\" back to the settings it came with? Your changes to it are lost."
                                    : "Delete the preset \"" + p.name + "\"? Seats already using it keep their settings.";
            PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new MultiOptionDialog("EjectionSeatsPresetRemove", text, "Ejection seat preset", HighLogic.UISkin,
                    new DialogGUIButton(p.shipped ? "Restore" : "Delete", () =>
                    {
                        if (!EjectionPresets.Remove(p.name)) ScreenMessages.PostScreenMessage("The preset could not be changed - see KSP.log.", 5f);
                        presetDirty = true;
                    }, true),
                    new DialogGUIButton("Cancel", () => { }, true)), false, HighLogic.UISkin);
        }
    }
}
