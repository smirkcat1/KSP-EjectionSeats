using System.Collections.Generic;
using UnityEngine;

namespace EjectionSeats
{
    /// <summary>
    /// The seats themselves, shaped after museum photographs but kept in KSP's chunky style. "rs" is the ReStock look:
    /// the same seat with its own paint (see SeatVariant) and more hardware: raised panels, bolts, cables and boxes.
    /// Frame: origin on top of the cushion, +Y up the back, +Z the way the kerbal faces; sizes before seatScale.
    /// </summary>
    public static partial class SeatModel
    {
        // ------------------------------------------------------------------ shared pieces
        static readonly Quaternion Flat = Quaternion.LookRotation(Vector3.up, Vector3.forward);   // cushion facing up, its height running fore-aft

        /// <summary>Stitched back cushion; d = how far in front of the back plane its flat side sits.</summary>
        static void BackPad(MeshKit kit, Quaternion rb, float x, float h, float d, float width, float height, float depth, int cols, int rows, float groove = 0.3f)
        {
            kit.Pillow(Back(rb, x, h, d + depth * 0.5f), new Vector3(width, height, depth), rb, cols, rows, groove);
        }

        static void SeatPad(MeshKit kit, float x, float z, float top, float width, float length, float depth, int cols, int rows, float groove = 0.3f)
        {
            kit.Pillow(new Vector3(x, top - depth * 0.5f, z), new Vector3(width, length, depth), Flat, cols, rows, groove);
        }

        /// <summary>Square bar between two points.</summary>
        static void Beam(MeshKit kit, Vector3 a, Vector3 b, float w, float t, float r = 0.004f)
        {
            Vector3 d = b - a;
            kit.RoundedBox((a + b) * 0.5f, new Vector3(w, d.magnitude, t), r, Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        static Vector3[] Loop(Vector3 c, Vector3 side, Vector3 up, float w, float h) { return MeshKit.Curve(Hoop(c, side, up.normalized, w, h, 10), 3, true); }

        static void Hose(MeshKit kit, float r, params Vector3[] p) { kit.Tube(MeshKit.Curve(p, 6), r, 8); }

        /// <summary>Dark, round lightening holes along a side plate at +-x.</summary>
        static void Holes(MeshKit kit, float x, Vector3 a, Vector3 b, int n, float r, float half)
        {
            kit.Slot = DARK;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                {
                    Vector3 c = Vector3.Lerp(a, b, n > 1 ? i / (n - 1f) : 0f); c.x = s * x;
                    kit.Cylinder(c - Vector3.right * half, c + Vector3.right * half, r, r, 14);
                }
        }

        static void Bolt(MeshKit kit, Vector3 c, Vector3 n, float r)
        {
            kit.Slot = METAL;
            kit.Cylinder(c - n * 0.002f, c + n * 0.0045f, r, r * 0.86f, 6, false);
        }

        /// <summary>Raised panel with a bolt in each corner (ReStock detailing).</summary>
        static void BoltedPanel(MeshKit kit, int slot, Vector3 c, Quaternion rot, float w, float h, float t = 0.009f)
        {
            kit.Slot = slot;
            kit.Panel(new[] { new Vector2(-w, -h) * 0.5f, new Vector2(w, -h) * 0.5f, new Vector2(w, h) * 0.5f, new Vector2(-w, h) * 0.5f }, t, c, rot, 0.014f, 0.0025f);
            Vector3 n = rot * Vector3.forward;
            for (int i = 0; i < 4; i++)
                Bolt(kit, c + rot * new Vector3((i & 1) == 0 ? -w * 0.5f + 0.014f : w * 0.5f - 0.014f, i < 2 ? -h * 0.5f + 0.014f : h * 0.5f - 0.014f, t * 0.5f), n, 0.0055f);
        }

        /// <summary>
        /// ReStock hardware on the seat back: contrasting panels either side of the catapult, a sequencer box and a
        /// clipped cable run. d = depth of the rear face, w = usable half width, h0..h1 = usable height.
        /// </summary>
        static void RsBack(MeshKit kit, Quaternion rb, float d, float inner, float w, float h0, float h1)
        {
            Quaternion back = rb * Quaternion.AngleAxis(180f, Vector3.up);
            float pw = w - inner, mid = (inner + w) * 0.5f, H = h1 - h0;
            if (pw > 0.05f)
            {
                BoltedPanel(kit, PANEL, Back(rb, -mid, h0 + H * 0.25f, d - 0.003f), back, pw - 0.012f, H * 0.42f);
                BoltedPanel(kit, PANEL, Back(rb, mid, h0 + H * 0.25f, d - 0.003f), back, pw - 0.012f, H * 0.42f);
                BoltedPanel(kit, PANEL, Back(rb, mid, h0 + H * 0.74f, d - 0.003f), back, pw - 0.012f, H * 0.40f);
            }
            kit.Slot = DARK;       // sequencer
            kit.RoundedBox(Back(rb, -mid, h0 + H * 0.70f, d - 0.016f), new Vector3(Mathf.Max(0.05f, pw * 0.72f), 0.12f, 0.034f), 0.006f, rb);
            kit.Slot = TRIM;
            kit.RoundedBox(Back(rb, -mid, h0 + H * 0.70f + 0.045f, d - 0.034f), new Vector3(Mathf.Max(0.035f, pw * 0.5f), 0.014f, 0.004f), 0.0015f, rb);
            kit.Slot = DARK;
            Hose(kit, 0.0065f, Back(rb, -mid, h0 + H * 0.70f - 0.06f, d - 0.014f), Back(rb, -mid * 0.92f, h0 + H * 0.52f, d - 0.018f), Back(rb, -inner - 0.012f, h0 + H * 0.40f, d - 0.016f), Back(rb, -inner - 0.012f, h0 + 0.02f, d - 0.014f));
            kit.Slot = METAL;
            for (int i = 0; i < 3; i++)
                kit.RoundedBox(Back(rb, -inner - 0.012f, h0 + H * (0.06f + 0.14f * i), d - 0.012f), new Vector3(0.024f, 0.012f, 0.02f), 0.003f, rb);
        }

        /// <summary>ReStock hardware on both pan sides: a bolted access panel and a small valve with its pipe.</summary>
        static void RsSide(MeshKit kit, float x, float z, float y, float len, float height)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Quaternion q = Quaternion.LookRotation(Vector3.right * s, Vector3.up);
                BoltedPanel(kit, PANEL, new Vector3(s * (x + 0.003f), y, z), q, len, height, 0.008f);
                kit.Slot = TRIM;
                kit.RoundedBox(new Vector3(s * (x + 0.0085f), y + height * 0.18f, z), new Vector3(0.003f, 0.012f, len * 0.42f), 0.001f);
            }
        }

        static void Harness(MeshKit kit, Quaternion rb, float x0, float x1, float top, float bottom, float d, float buckle, float width = 0.045f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float m = Mathf.Lerp(top, bottom, 0.5f);
                Web(kit, rb * Vector3.forward, width, Back(rb, s * x0, top, d - 0.03f), Back(rb, s * x0, top - 0.05f, d + 0.004f), Back(rb, s * Mathf.Lerp(x0, x1, 0.5f), m, d + 0.007f), Back(rb, s * x1, bottom, d));
                if (buckle > 0f) Buckle(kit, Back(rb, s * Mathf.Lerp(x0, x1, (top - buckle) / (top - bottom)), buckle, d + 0.015f), rb);
            }
        }

        static void LapBelt(MeshKit kit, float x, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2)
                Web(kit, Vector3.up, 0.045f, new Vector3(s * x, y - 0.008f, z), new Vector3(s * x * 0.62f, y + 0.007f, z + 0.075f), new Vector3(s * 0.035f, y + 0.008f, z + 0.14f));
            kit.Slot = METAL;
            kit.Cylinder(new Vector3(0f, y + 0.002f, z + 0.145f), new Vector3(0f, y + 0.02f, z + 0.145f), 0.034f, 0.031f, 18, false);
            kit.Slot = TRIM;
            kit.Cylinder(new Vector3(0f, y + 0.02f, z + 0.145f), new Vector3(0f, y + 0.024f, z + 0.145f), 0.018f, 0.018f, 14, false);
        }

        // ================================================================== ACES II (F-15, F-16, A-10)
        static void Modern(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-13f, Vector3.right);
            // tray sides stepping up into the tall back box
            SidePlate(kit, FRAME, 0.212f, 0.024f,
                V2(-0.30f, -0.215f), V2(0.245f, -0.215f), V2(0.275f, -0.18f), V2(0.265f, -0.03f), V2(0.12f, -0.02f), V2(-0.09f, -0.02f), V2(-0.14f, 0.01f),
                BackP(rb, 0.52f, 0.03f), BackP(rb, 0.665f, 0.0f), BackP(rb, 0.665f, -0.125f), BackP(rb, -0.08f, -0.125f));
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = FRAME;  // pressed ribs on the tray
                for (int i = 0; i < 4 && !rs; i++)   // the ReStock version has a bolted panel there
                    kit.RoundedBox(new Vector3(s * 0.2255f, -0.115f, -0.15f + i * 0.095f), new Vector3(0.012f, 0.13f, 0.03f), 0.005f);
                // triangular leg braces standing out from the front corners
                Vector3 top = new Vector3(s * 0.222f, -0.055f, 0.235f), foot = new Vector3(s * 0.262f, -0.30f, 0.335f), rear = new Vector3(s * 0.244f, -0.285f, 0.185f);
                Beam(kit, top, foot, 0.022f, 0.034f); Beam(kit, top, rear, 0.018f, 0.026f); Beam(kit, rear + new Vector3(0f, 0f, -0.012f), foot, 0.018f, 0.024f);
                kit.RoundedBox(foot, new Vector3(0.034f, 0.026f, 0.05f), 0.006f);
            }
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.125f, 0.255f), new Vector3(0.40f, 0.165f, 0.018f), 0.006f);
            kit.RoundedBox(new Vector3(0f, -0.13f, -0.01f), new Vector3(0.40f, 0.12f, 0.50f), 0.012f);

            kit.Slot = FRAME;      // back box and its shoulder modules
            kit.RoundedBox(Back(rb, 0f, 0.30f, -0.075f), new Vector3(0.405f, 0.74f, 0.09f), 0.012f, rb);
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(Back(rb, s * 0.182f, 0.745f, -0.055f), new Vector3(0.075f, 0.17f, 0.12f), 0.014f, rb);
            // narrow recovery parachute container with its drogue cover on top
            kit.RoundedBox(Back(rb, 0f, 0.88f, -0.04f), new Vector3(0.185f, 0.42f, 0.135f), 0.016f, rb);
            kit.Slot = PANEL;
            kit.RoundedBox(Back(rb, 0f, 0.905f, 0.029f), new Vector3(0.15f, 0.30f, 0.012f), 0.005f, rb);
            kit.RoundedBox(Back(rb, 0f, 1.11f, -0.04f), new Vector3(0.20f, 0.045f, 0.15f), 0.018f, rb);
            kit.Slot = METAL;
            kit.RoundedBox(Back(rb, 0f, 0.80f, 0.034f), new Vector3(0.155f, 0.012f, 0.01f), 0.003f, rb);
            kit.Slot = DARK;       // black head pads filling in either side of it
            for (int s = -1; s <= 1; s += 2)
                kit.Pillow(Back(rb, s * 0.142f, 0.935f, 0.0f), new Vector3(0.10f, 0.215f, 0.12f), rb, 1, 1);

            kit.Slot = CUSHION;    // olive pads sewn in long channels
            BackPad(kit, rb, 0f, 0.335f, -0.03f, 0.365f, 0.68f, 0.082f, 5, 1, 0.38f);
            SeatPad(kit, 0f, 0.03f, 0.004f, 0.385f, 0.44f, 0.078f, 5, 1, 0.34f);
            Harness(kit, rb, 0.052f, 0.075f, 0.735f, 0.33f, 0.052f, 0.50f, 0.04f);
            LapBelt(kit, 0.195f, 0.004f, -0.11f);

            kit.Slot = METAL;      // pitot horns, rails and catapult
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Tube(MeshKit.Curve(new[] { Back(rb, s * 0.085f, 1.12f, -0.03f), Back(rb, s * 0.15f, 1.165f, -0.02f), Back(rb, s * 0.245f, 1.12f, 0.02f) }, 6), 0.009f, 8);
                kit.RoundedBox(Back(rb, s * 0.165f, 0.42f, -0.135f), new Vector3(0.03f, 1.12f, 0.03f), 0.005f, rb);
            }
            kit.Cylinder(Back(rb, 0f, -0.12f, -0.145f), Back(rb, 0f, 0.98f, -0.145f), 0.036f, 0.032f, 18);

            kit.Slot = TRIM;       // green emergency oxygen bottle on the left side
            Vector3 o0 = Back(rb, -0.248f, 0.30f, -0.045f), o1 = Back(rb, -0.248f, 0.56f, -0.045f), ax = rb * Vector3.up;
            kit.Cylinder(o0, o1, 0.026f, 0.026f, 16); kit.Sphere(o0, 0.026f, 14); kit.Sphere(o1, 0.026f, 14);
            kit.Slot = METAL;
            kit.Cylinder(o1 + ax * 0.02f, o1 + ax * 0.05f, 0.011f, 0.009f, 10);
            for (int i = 0; i < 2; i++) { Vector3 c = Vector3.Lerp(o0, o1, 0.2f + 0.6f * i); kit.Cylinder(c, c + ax * 0.014f, 0.0295f, 0.0295f, 16); }

            kit.Slot = WARN;       // firing loop between the knees, yellow tag on the shoulder
            kit.Tube(Loop(new Vector3(0f, 0.055f, 0.225f), Vector3.right, new Vector3(0f, 0.96f, 0.28f), 0.04f, 0.062f), 0.0105f, 8, true);
            kit.RoundedBox(Back(rb, 0.182f, 0.755f, 0.007f), new Vector3(0.045f, 0.045f, 0.004f), 0.0015f, rb);
            kit.Slot = HANDLE;
            kit.RoundedBox(new Vector3(-0.205f, -0.006f, 0.15f), new Vector3(0.03f, 0.03f, 0.075f), 0.007f);
            kit.Slot = DECAL;
            kit.Decal(new Vector3(0f, -0.125f, 0.2645f), Quaternion.identity, 0.13f, 0.046f);

            if (rs) { RsBack(kit, rb, -0.12f, 0.045f, 0.145f, 0.02f, 0.62f); RsSide(kit, 0.232f, -0.005f, -0.115f, 0.27f, 0.11f); }
            Nozzle(kit, nozzles, new Vector3(0f, -0.205f, -0.075f), new Vector3(0f, -1f, -0.2f), 0.72f);
        }

        // ================================================================== Martin-Baker US16E (F-35)
        static void US16E(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-16f, Vector3.right);
            SidePlate(kit, FRAME, 0.205f, 0.022f,
                V2(-0.30f, -0.235f), V2(0.13f, -0.235f), V2(0.29f, -0.19f), V2(0.335f, -0.10f), V2(0.29f, -0.035f), V2(0.13f, -0.02f), V2(-0.08f, -0.02f),
                BackP(rb, 0.30f, 0.03f), BackP(rb, 0.62f, -0.01f), BackP(rb, 0.62f, -0.10f), BackP(rb, -0.12f, -0.115f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.125f, 0.01f), new Vector3(0.39f, 0.15f, 0.46f), 0.014f);
            kit.Slot = METAL;      // twin catapult beams with cross members: the seat hangs on an open frame
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Cylinder(Back(rb, s * 0.125f, -0.12f, -0.115f), Back(rb, s * 0.125f, 1.06f, -0.115f), 0.036f, 0.034f, 18);
                kit.RoundedBox(Back(rb, s * 0.175f, 0.48f, -0.11f), new Vector3(0.022f, 1.10f, 0.045f), 0.005f, rb);
            }
            for (int i = 0; i < 4; i++)
                kit.RoundedBox(Back(rb, 0f, 0.02f + i * 0.30f, -0.115f), new Vector3(0.36f, 0.045f, 0.04f), 0.007f, rb);
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.36f, -0.055f), new Vector3(0.36f, 0.80f, 0.04f), 0.01f, rb);

            kit.Slot = PANEL;      // slanted head box
            kit.RoundedBox(Back(rb, 0f, 0.96f, -0.075f), new Vector3(0.33f, 0.40f, 0.12f), 0.02f, rb);
            kit.RoundedBox(Back(rb, 0f, 1.155f, -0.045f), new Vector3(0.30f, 0.05f, 0.15f), 0.02f, rb * Quaternion.AngleAxis(-14f, Vector3.right));

            // winged headrest: broad shoulders with a centre roll
            var wing = new[] { new Vector2(-0.085f, -0.17f), new Vector2(0.085f, -0.17f), new Vector2(0.155f, -0.12f), new Vector2(0.215f, -0.03f), new Vector2(0.205f, 0.06f),
                new Vector2(0.14f, 0.115f), new Vector2(0.11f, 0.165f), new Vector2(-0.11f, 0.165f), new Vector2(-0.14f, 0.115f), new Vector2(-0.205f, 0.06f), new Vector2(-0.215f, -0.03f), new Vector2(-0.155f, -0.12f) };
            kit.Slot = CUSHION;
            kit.Panel(wing, 0.062f, Back(rb, 0f, 0.915f, 0.012f), rb, 0.04f, 0.022f);
            kit.Pillow(Back(rb, 0f, 0.955f, 0.052f), new Vector3(0.20f, 0.19f, 0.045f), rb, 1, 1);
            for (int s = -1; s <= 1; s += 2)
                kit.Pillow(Back(rb, s * 0.145f, 0.875f, 0.046f), new Vector3(0.095f, 0.12f, 0.03f), rb * Quaternion.AngleAxis(s * 24f, Vector3.forward), 1, 1);
            BackPad(kit, rb, 0f, 0.34f, -0.034f, 0.335f, 0.72f, 0.082f, 1, 4, 0.26f);
            for (int s = -1; s <= 1; s += 2)
                SeatPad(kit, s * 0.097f, 0.055f, 0.006f, 0.182f, 0.46f, 0.074f, 1, 2);
            Harness(kit, rb, 0.085f, 0.07f, 0.74f, 0.13f, 0.052f, 0.42f, 0.05f);
            LapBelt(kit, 0.185f, 0.008f, -0.11f);

            kit.Slot = WARN;
            kit.Panel(new[] { new Vector2(-0.022f, 0.02f), new Vector2(0.022f, 0.02f), new Vector2(0f, -0.022f) }, 0.004f, Back(rb, 0f, 0.965f, 0.0765f), rb, 0.004f, 0.001f);
            kit.Slot = HANDLE;     // black and yellow cord loop
            kit.Tube(Loop(new Vector3(0f, 0.065f, 0.19f), Vector3.right, new Vector3(0f, 0.96f, 0.28f), 0.034f, 0.072f), 0.0085f, 8, true);
            kit.Slot = TRIM;       // red manual override handle at the right front
            Vector3 h0 = new Vector3(0.222f, -0.12f, 0.215f), h1 = new Vector3(0.226f, 0.0f, 0.25f);
            kit.Cylinder(h0, h1, 0.0145f, 0.0145f, 12); kit.Sphere(h1, 0.0145f, 10);
            kit.Slot = METAL;
            for (int i = 0; i < 3; i++) { Vector3 c = Vector3.Lerp(h0, h1, 0.2f + 0.3f * i); kit.Cylinder(c, c + (h1 - h0) * 0.09f, 0.0155f, 0.0155f, 12); }
            kit.Slot = DARK;       // hoses down the right side
            Hose(kit, 0.012f, Back(rb, 0.205f, 0.80f, -0.06f), Back(rb, 0.25f, 0.62f, -0.055f), Back(rb, 0.235f, 0.30f, -0.03f), new Vector3(0.235f, -0.03f, -0.10f));
            Hose(kit, 0.008f, Back(rb, -0.205f, 0.78f, -0.06f), Back(rb, -0.24f, 0.55f, -0.05f), Back(rb, -0.225f, 0.20f, -0.05f), new Vector3(-0.225f, -0.06f, -0.16f));
            if (rs) { RsBack(kit, rb, -0.078f, 0.0f, 0.085f, 0.06f, 0.56f); RsSide(kit, 0.217f, -0.02f, -0.13f, 0.24f, 0.115f); }
            Nozzle(kit, nozzles, new Vector3(0f, -0.235f, -0.09f), new Vector3(0f, -1f, -0.2f), 0.72f);
        }

        // ================================================================== Zvezda K-36D (MiG-29, Su-27)
        static void K36(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-15f, Vector3.right);
            SidePlate(kit, FRAME, 0.205f, 0.024f,
                V2(-0.29f, -0.25f), V2(0.13f, -0.25f), V2(0.25f, -0.20f), V2(0.285f, -0.06f), V2(0.22f, 0.0f), V2(-0.02f, 0.0f), V2(-0.12f, 0.05f),
                BackP(rb, 0.60f, 0.035f), BackP(rb, 0.70f, 0.0f), BackP(rb, 0.70f, -0.11f), BackP(rb, -0.11f, -0.12f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.145f, 0.0f), new Vector3(0.39f, 0.19f, 0.47f), 0.016f);
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.38f, -0.075f), new Vector3(0.385f, 0.92f, 0.07f), 0.016f, rb);
            // neck, then the big folded headrest box overhanging the shoulders
            kit.RoundedBox(Back(rb, 0f, 0.87f, -0.07f), new Vector3(0.20f, 0.18f, 0.10f), 0.018f, rb);
            kit.Slot = PANEL;
            kit.RoundedBox(Back(rb, 0f, 1.05f, -0.055f), new Vector3(0.325f, 0.26f, 0.19f), 0.05f, rb * Quaternion.AngleAxis(10f, Vector3.right));
            kit.Slot = CUSHION;
            Quaternion hr = rb * Quaternion.AngleAxis(10f, Vector3.right);
            kit.Pillow(Back(rb, 0f, 1.035f, 0.065f), new Vector3(0.29f, 0.235f, 0.085f), hr, 1, 3, 0.2f);
            for (int s = -1; s <= 1; s += 2)
                kit.Pillow(Back(rb, s * 0.15f, 1.0f, 0.045f), new Vector3(0.085f, 0.19f, 0.105f), hr * Quaternion.AngleAxis(s * 18f, Vector3.up), 1, 1);

            for (int s = -1; s <= 1; s += 2)
                BackPad(kit, rb, s * 0.142f, 0.35f, -0.036f, 0.088f, 0.72f, 0.088f, 1, 1);          // green side bolsters
            kit.Slot = DARK;       // ribbed black centre
            BackPad(kit, rb, 0f, 0.35f, -0.036f, 0.205f, 0.72f, 0.078f, 1, 11, 0.42f);
            kit.Slot = CUSHION;
            for (int s = -1; s <= 1; s += 2)
                SeatPad(kit, s * 0.095f, 0.03f, 0.008f, 0.178f, 0.40f, 0.075f, 1, 3, 0.24f);

            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = FRAME;  // armrests that swing in as arm guards
                kit.RoundedBox(new Vector3(s * 0.232f, 0.085f, 0.02f), new Vector3(0.036f, 0.045f, 0.26f), 0.014f);
                Beam(kit, new Vector3(s * 0.228f, 0.07f, -0.06f), new Vector3(s * 0.222f, -0.06f, -0.075f), 0.022f, 0.045f);
                kit.Slot = DARK;
                kit.Pillow(new Vector3(s * 0.232f, 0.112f, 0.02f), new Vector3(0.04f, 0.23f, 0.02f), Flat, 1, 1);
                // splayed leg rests in front of the pan
                Quaternion leg = Quaternion.LookRotation(new Vector3(-s * 0.18f, 0.55f, 0.82f), Vector3.up);
                kit.Slot = PANEL;
                kit.RoundedBox(new Vector3(s * 0.125f, -0.155f, 0.285f), new Vector3(0.15f, 0.235f, 0.026f), 0.012f, leg);
                kit.Slot = DARK;
                kit.Pillow(new Vector3(s * 0.125f, -0.146f, 0.303f), new Vector3(0.13f, 0.21f, 0.03f), leg, 1, 3);
                kit.Slot = METAL;  // telescopic stabiliser booms up the back
                Vector3 b0 = Back(rb, s * 0.165f, 0.02f, -0.135f), b1 = Back(rb, s * 0.165f, 0.90f, -0.135f);
                kit.Cylinder(b0, b1, 0.033f, 0.033f, 16); kit.Cylinder(b1, b1 + rb * new Vector3(0f, 0.12f, 0f), 0.024f, 0.022f, 16);
                Vector3 c0 = Back(rb, s * 0.165f, 0.86f, -0.135f);
                kit.Slot = DARK; kit.Cylinder(c0, c0 + rb * new Vector3(0f, 0.035f, 0f), 0.038f, 0.038f, 16);
            }
            Harness(kit, rb, 0.075f, 0.09f, 0.74f, 0.12f, 0.054f, 0.44f, 0.042f);
            LapBelt(kit, 0.185f, 0.012f, -0.11f);
            kit.Slot = WARN;       // red placard and the twin firing grips
            kit.RoundedBox(Back(rb, 0f, 0.575f, 0.047f), new Vector3(0.115f, 0.085f, 0.006f), 0.002f, rb);
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(Loop(new Vector3(s * 0.032f, 0.055f, 0.205f), Vector3.right, new Vector3(0f, 0.9f, 0.42f), 0.027f, 0.05f), 0.009f, 8, true);
            kit.Slot = TRIM;
            kit.RoundedBox(new Vector3(0f, 0.0f, 0.185f), new Vector3(0.085f, 0.03f, 0.05f), 0.008f);
            kit.Slot = METAL;
            kit.Cylinder(Back(rb, 0f, -0.15f, -0.13f), Back(rb, 0f, 0.78f, -0.13f), 0.044f, 0.04f, 20);
            if (rs) { RsBack(kit, rb, -0.11f, 0.05f, 0.13f, 0.05f, 0.66f); RsSide(kit, 0.218f, -0.02f, -0.14f, 0.26f, 0.12f); }
            Nozzle(kit, nozzles, new Vector3(-0.09f, -0.25f, -0.10f), new Vector3(-0.05f, -1f, -0.2f), 0.66f);
            Nozzle(kit, nozzles, new Vector3(0.09f, -0.25f, -0.10f), new Vector3(0.05f, -1f, -0.2f), 0.66f);
        }

        // ================================================================== Stencel S-III-S (AV-8B)
        static void Stencel(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-19f, Vector3.right);
            SidePlate(kit, FRAME, 0.205f, 0.022f,
                V2(-0.30f, -0.15f), V2(-0.16f, -0.205f), V2(0.12f, -0.205f), V2(0.32f, -0.185f), V2(0.40f, -0.13f), V2(0.35f, -0.065f),
                V2(0.16f, -0.045f), V2(0.0f, -0.01f), V2(-0.10f, 0.03f), BackP(rb, 0.22f, 0.035f), BackP(rb, 0.27f, -0.09f), BackP(rb, -0.05f, -0.11f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.125f, 0.0f), new Vector3(0.385f, 0.13f, 0.45f), 0.016f);
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.32f, -0.07f), new Vector3(0.38f, 0.76f, 0.085f), 0.014f, rb);
            kit.RoundedBox(Back(rb, 0f, 0.90f, -0.075f), new Vector3(0.285f, 0.52f, 0.12f), 0.016f, rb);
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(Back(rb, s * 0.156f, 0.90f, -0.10f), new Vector3(0.022f, 0.53f, 0.055f), 0.006f, rb);

            kit.Slot = CUSHION;    // vertical channels on both pads, separate thigh roll at the front
            BackPad(kit, rb, 0f, 0.325f, -0.03f, 0.355f, 0.69f, 0.08f, 6, 1, 0.42f);
            BackPad(kit, rb, 0f, 0.905f, -0.018f, 0.27f, 0.48f, 0.075f, 4, 1, 0.42f);
            SeatPad(kit, 0f, -0.005f, 0.004f, 0.38f, 0.36f, 0.078f, 2, 2, 0.24f);
            SeatPad(kit, 0f, 0.205f, 0.0f, 0.36f, 0.085f, 0.07f, 1, 1);

            kit.Slot = METAL;      // twin catapult tubes with clamps
            for (int s = -1; s <= 1; s += 2)
                kit.Cylinder(Back(rb, s * 0.085f, -0.10f, -0.16f), Back(rb, s * 0.085f, 1.04f, -0.16f), 0.034f, 0.031f, 18);
            for (int i = 0; i < 3; i++)
                kit.RoundedBox(Back(rb, 0f, 0.06f + i * 0.42f, -0.155f), new Vector3(0.27f, 0.05f, 0.055f), 0.01f, rb);
            for (int s = -1; s <= 1; s += 2) Buckle(kit, Back(rb, s * 0.085f, 0.672f, 0.03f), rb);
            Harness(kit, rb, 0.085f, 0.12f, 0.67f, 0.16f, 0.052f, 0.40f, 0.042f);
            LapBelt(kit, 0.188f, 0.006f, -0.12f);

            kit.Slot = WARN;       // yellow firing loop and release handles
            kit.Tube(Loop(new Vector3(0f, 0.045f, 0.215f), Vector3.right, new Vector3(0f, 0.95f, 0.3f), 0.045f, 0.06f), 0.0105f, 8, true);
            for (int s = -1; s <= 1; s += 2)
                Hose(kit, 0.0095f, new Vector3(s * 0.222f, -0.06f, 0.05f), new Vector3(s * 0.228f, 0.0f, 0.07f), new Vector3(s * 0.228f, 0.0f, 0.14f), new Vector3(s * 0.222f, -0.07f, 0.16f));
            kit.Slot = DARK;
            Hose(kit, 0.0085f, Back(rb, -0.18f, 0.78f, -0.09f), Back(rb, -0.225f, 0.60f, -0.07f), Back(rb, -0.212f, 0.36f, -0.05f), Back(rb, -0.212f, 0.16f, -0.05f));
            kit.Slot = DECAL;
            kit.Decal(new Vector3(0f, -0.125f, 0.2262f), Quaternion.identity, 0.12f, 0.042f);
            if (rs) { RsBack(kit, rb, -0.112f, 0.125f, 0.185f, 0.0f, 0.64f); RsSide(kit, 0.217f, 0.02f, -0.125f, 0.28f, 0.09f); }
            for (int s = -1; s <= 1; s += 2)
                Nozzle(kit, nozzles, new Vector3(s * 0.085f, -0.205f, -0.10f), new Vector3(s * 0.04f, -1f, -0.2f), 0.62f);
        }

        // ================================================================== Martin-Baker Mk 4/5 and Mk 7
        static void ColdWar(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles, bool mk7)
        {
            Quaternion rb = Quaternion.AngleAxis(-15f, Vector3.right);
            // sheet bucket, deep at the rear and open at the knees
            SidePlate(kit, FRAME, 0.205f, 0.02f,
                V2(-0.285f, -0.265f), V2(0.10f, -0.245f), V2(0.25f, -0.15f), V2(0.275f, -0.035f), V2(0.20f, 0.045f), V2(0.05f, 0.0f),
                V2(-0.10f, 0.025f), BackP(rb, 0.36f, 0.055f), BackP(rb, 0.44f, 0.0f), BackP(rb, 0.44f, -0.08f), BackP(rb, -0.14f, -0.10f));
            kit.Slot = FRAME;
            kit.RoundedBox(new Vector3(0f, -0.235f, -0.05f), new Vector3(0.39f, 0.02f, 0.42f), 0.006f);
            kit.RoundedBox(new Vector3(0f, -0.14f, 0.235f), new Vector3(0.39f, 0.17f, 0.018f), 0.007f, Quaternion.AngleAxis(-22f, Vector3.right));
            kit.RoundedBox(Back(rb, 0f, 0.20f, -0.065f), new Vector3(0.39f, 0.52f, 0.03f), 0.009f, rb);

            // the drilled main beams every early Martin-Baker hangs on
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = FRAME;
                kit.Panel(new[] { BackP(rb, -0.16f, -0.09f), BackP(rb, 0.70f, -0.075f), BackP(rb, 1.05f, -0.045f), BackP(rb, 1.12f, -0.06f), BackP(rb, 1.12f, -0.15f), BackP(rb, -0.16f, -0.19f) },
                    0.016f, new Vector3(s * 0.145f, 0f, 0f), Side, 0.03f, 0.003f);
                Rivets(kit, Back(rb, s * 0.2165f, 0.0f, -0.05f), Back(rb, s * 0.2165f, 0.40f, -0.035f), rs ? 8 : 5, 0.0055f);
                Rivets(kit, new Vector3(s * 0.2165f, -0.238f, -0.24f), new Vector3(s * 0.2165f, -0.225f, 0.08f), rs ? 10 : 6, 0.0055f);
            }
            Holes(kit, 0.145f, Back(rb, 0f, -0.02f, -0.135f), Back(rb, 0f, 1.02f, -0.10f), 9, 0.024f, 0.0092f);
            kit.Slot = METAL;
            for (int i = 0; i < 4; i++)
                kit.Tube(new[] { Back(rb, -0.145f, 0.10f + i * 0.30f, -0.16f), Back(rb, 0.145f, 0.10f + i * 0.30f, -0.16f) }, 0.012f, 10);
            kit.Cylinder(Back(rb, 0f, -0.15f, -0.175f), Back(rb, 0f, 0.60f, -0.165f), 0.042f, 0.042f, 20);        // telescopic gun
            kit.Cylinder(Back(rb, 0f, 0.60f, -0.165f), Back(rb, 0f, 1.10f, -0.155f), 0.031f, 0.029f, 20);
            kit.Slot = DARK;
            kit.Cylinder(Back(rb, 0f, 0.57f, -0.166f), Back(rb, 0f, 0.625f, -0.165f), 0.047f, 0.047f, 20);
            kit.Slot = METAL;      // drogue gun on the right beam, time release on the left
            kit.Cylinder(Back(rb, 0.185f, 0.76f, -0.10f), Back(rb, 0.185f, 1.10f, -0.09f), 0.022f, 0.022f, 14);
            kit.Cylinder(Back(rb, -0.183f, 0.86f, -0.10f), Back(rb, -0.183f, 1.0f, -0.095f), 0.026f, 0.026f, 14);
            kit.Slot = DARK;
            kit.Cylinder(Back(rb, 0.185f, 1.10f, -0.09f), Back(rb, 0.185f, 1.135f, -0.089f), 0.03f, 0.025f, 14);

            if (mk7)
            {
                kit.Slot = PANEL;  // ribbed drogue container across the top
                kit.RoundedBox(Back(rb, 0f, 1.10f, -0.05f), new Vector3(0.31f, 0.16f, 0.15f), 0.022f, rb);
                kit.Slot = DARK;
                for (int i = 0; i < 5; i++) kit.RoundedBox(Back(rb, (i - 2) * 0.058f, 1.115f, 0.026f), new Vector3(0.034f, 0.085f, 0.008f), 0.003f, rb);
                kit.Slot = WARN;   // red face-curtain bar
                kit.Cylinder(Back(rb, -0.175f, 1.015f, 0.055f), Back(rb, 0.175f, 1.015f, 0.055f), 0.0145f, 0.0145f, 12);
                kit.Slot = HANDLE;
                for (int s = -1; s <= 1; s += 2)
                    kit.Tube(Loop(Back(rb, s * 0.10f, 1.02f, 0.125f), rb * Vector3.right, rb * new Vector3(0f, 0.55f, 0.83f), 0.068f, 0.082f), 0.0105f, 8, true);

                kit.Slot = CUSHION;    // horse-shoe parachute pack: two bulging lobes joined at the top
                for (int s = -1; s <= 1; s += 2)
                    kit.Pillow(Back(rb, s * 0.108f, 0.70f, 0.015f), new Vector3(0.16f, 0.52f, 0.17f), rb * Quaternion.AngleAxis(s * -5f, Vector3.forward), 1, 1);
                kit.Pillow(Back(rb, 0f, 0.905f, 0.02f), new Vector3(0.23f, 0.15f, 0.16f), rb, 1, 1);
                kit.Slot = PAD;        // khaki lumbar cushion below it
                BackPad(kit, rb, 0f, 0.255f, -0.035f, 0.33f, 0.40f, 0.10f, 1, 2, 0.24f);
                SeatPad(kit, 0f, 0.02f, 0.004f, 0.375f, 0.42f, 0.075f, 2, 1, 0.3f);
                kit.Slot = PANEL;      // green survival kit with its side blocks sticking out in front
                kit.RoundedBox(new Vector3(0f, -0.125f, 0.03f), new Vector3(0.375f, 0.115f, 0.43f), 0.018f);
                for (int s = -1; s <= 1; s += 2)
                    kit.RoundedBox(new Vector3(s * 0.15f, -0.075f, 0.285f), new Vector3(0.125f, 0.135f, 0.12f), 0.018f);
                Harness(kit, rb, 0.045f, 0.065f, 0.84f, 0.36f, 0.075f, 0.52f, 0.045f);
            }
            else
            {
                kit.Slot = PANEL;      // arched drogue box
                var arch = new List<Vector2> { new Vector2(-0.15f, -0.09f), new Vector2(0.15f, -0.09f), new Vector2(0.15f, 0.02f) };
                for (int i = 1; i < 10; i++) { float a = i / 10f * Mathf.PI; arch.Add(new Vector2(Mathf.Cos(a) * 0.15f, 0.02f + Mathf.Sin(a) * 0.075f)); }
                arch.Add(new Vector2(-0.15f, 0.02f));
                kit.Panel(arch.ToArray(), 0.12f, Back(rb, 0f, 1.08f, -0.055f), rb, 0.015f, 0.01f);
                kit.Slot = HANDLE;     // striped face-blind handle: two loops over the head
                for (int s = -1; s <= 1; s += 2)
                    kit.Tube(Loop(Back(rb, s * 0.075f, 1.125f, 0.075f), rb * Vector3.right, rb * new Vector3(0f, 0.45f, 0.89f), 0.07f, 0.062f), 0.0115f, 8, true);

                kit.Slot = CUSHION;    // brown canvas parachute pack with side bags and head pad
                kit.Pillow(Back(rb, 0f, 0.58f, 0.005f), new Vector3(0.33f, 0.46f, 0.15f), rb, 1, 3, 0.22f);
                for (int s = -1; s <= 1; s += 2)
                    kit.Pillow(Back(rb, s * 0.17f, 0.56f, 0.02f), new Vector3(0.095f, 0.40f, 0.125f), rb, 1, 1);
                BackPad(kit, rb, 0f, 0.19f, -0.045f, 0.33f, 0.36f, 0.10f, 1, 2, 0.24f);
                kit.Slot = DARK;
                kit.Pillow(Back(rb, 0f, 0.91f, 0.0f), new Vector3(0.25f, 0.17f, 0.105f), rb, 1, 1);
                kit.Slot = PAD;        // yellow life raft cushions
                for (int s = -1; s <= 1; s += 2)
                    SeatPad(kit, s * 0.096f, 0.04f, 0.004f, 0.183f, 0.42f, 0.09f, 1, 1);
                kit.Slot = PANEL;
                kit.RoundedBox(new Vector3(0f, -0.13f, 0.02f), new Vector3(0.38f, 0.10f, 0.43f), 0.016f);
                Harness(kit, rb, 0.075f, 0.09f, 0.80f, 0.18f, 0.08f, 0.47f, 0.05f);
            }
            LapBelt(kit, 0.19f, 0.006f, -0.11f);
            kit.Slot = HANDLE;     // firing loop at the front of the pan
            kit.Tube(Loop(new Vector3(0f, 0.022f, 0.255f), Vector3.right, new Vector3(0f, 0.8f, 0.6f), 0.055f, 0.05f), 0.0115f, 8, true);
            kit.Slot = WEB;        // leg restraint cords and garters
            for (int s = -1; s <= 1; s += 2)
            {
                Hose(kit, 0.008f, new Vector3(s * 0.12f, -0.17f, 0.25f), new Vector3(s * 0.155f, -0.27f, 0.30f), new Vector3(s * 0.15f, -0.315f, 0.23f), new Vector3(s * 0.10f, -0.25f, 0.18f));
                Web(kit, Vector3.forward, 0.035f, new Vector3(s * 0.06f, -0.12f, mk7 ? 0.352f : 0.262f), new Vector3(s * 0.085f, -0.22f, mk7 ? 0.35f : 0.27f), new Vector3(s * 0.075f, -0.30f, 0.30f));
            }
            kit.Slot = DECAL;
            if (!mk7) kit.Decal(new Vector3(0f, -0.145f, 0.2445f), Quaternion.AngleAxis(-22f, Vector3.right), 0.12f, 0.042f);
            if (rs) { RsBack(kit, rb, -0.082f, 0.05f, 0.13f, 0.0f, 0.42f); RsSide(kit, 0.215f, -0.03f, -0.14f, 0.25f, 0.12f); }
            for (int s = -1; s <= 1; s += 2)
                Nozzle(kit, nozzles, new Vector3(s * 0.11f, -0.235f, -0.13f), new Vector3(s * 0.08f, -1f, -0.22f), 0.68f);
        }

        // ================================================================== KM-1 (MiG-21)
        static void KM1(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-14f, Vector3.right);
            var shell = new[] {
                new Vector2(-0.16f, -0.06f), new Vector2(0.16f, -0.06f), new Vector2(0.205f, 0.03f), new Vector2(0.235f, 0.40f), new Vector2(0.21f, 0.59f),
                new Vector2(0.14f, 0.66f), new Vector2(-0.14f, 0.66f), new Vector2(-0.21f, 0.59f), new Vector2(-0.235f, 0.40f), new Vector2(-0.205f, 0.03f) };
            kit.Slot = FRAME;      // pressed back shell with turned-in edges and a raised armour plate
            kit.Panel(shell, 0.026f, Back(rb, 0f, 0.20f, -0.012f), rb, 0.05f, 0.005f);
            for (int s = -1; s <= 1; s += 2)
                kit.Strap(MeshKit.Curve(new[] { Back(rb, s * 0.20f, 0.20f, 0.018f), Back(rb, s * 0.235f, 0.56f, 0.022f), Back(rb, s * 0.212f, 0.78f, 0.018f) }, 5), rb * Vector3.right * s, 0.06f, 0.014f);
            kit.Slot = PANEL;
            kit.RoundedBox(Back(rb, 0f, 0.62f, 0.006f), new Vector3(0.28f, 0.27f, 0.014f), 0.006f, rb);

            // headrest: wide cheeks either side of a canvas pad
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.985f, -0.035f), new Vector3(0.34f, 0.25f, 0.07f), 0.022f, rb);
            for (int s = -1; s <= 1; s += 2)
                kit.Panel(new[] { BackP(rb, 0.86f, -0.05f), BackP(rb, 1.10f, -0.05f), BackP(rb, 1.10f, 0.045f), BackP(rb, 1.02f, 0.105f), BackP(rb, 0.90f, 0.085f) }, 0.022f, new Vector3(s * 0.165f, 0f, 0f), Side, 0.03f, 0.005f);
            kit.Slot = CUSHION;
            BackPad(kit, rb, 0f, 0.985f, 0.0f, 0.29f, 0.225f, 0.07f, 1, 2, 0.2f);
            BackPad(kit, rb, 0f, 0.29f, 0.0f, 0.33f, 0.40f, 0.062f, 3, 4, 0.22f);                 // quilted back
            SeatPad(kit, 0f, 0.03f, 0.004f, 0.36f, 0.39f, 0.08f, 2, 2, 0.24f);

            kit.Slot = METAL;      // big central gun, side rails and cross tubes
            kit.Cylinder(Back(rb, 0f, -0.20f, -0.075f), Back(rb, 0f, 0.62f, -0.075f), 0.046f, 0.046f, 20);
            kit.Cylinder(Back(rb, 0f, 0.62f, -0.075f), Back(rb, 0f, 1.08f, -0.075f), 0.034f, 0.032f, 20);
            kit.Tube(new[] { Back(rb, -0.215f, 0.12f, -0.05f), Back(rb, 0.215f, 0.12f, -0.05f) }, 0.015f, 12);
            kit.Tube(new[] { Back(rb, -0.19f, 0.80f, -0.05f), Back(rb, 0.19f, 0.80f, -0.05f) }, 0.013f, 12);
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(Back(rb, s * 0.13f, 0.44f, -0.055f), new Vector3(0.03f, 1.16f, 0.042f), 0.007f, rb);
            kit.Slot = WARN;       // red warning band on the gun
            kit.Cylinder(Back(rb, 0f, 0.44f, -0.075f), Back(rb, 0f, 0.485f, -0.075f), 0.0475f, 0.0475f, 20);

            SidePlate(kit, FRAME, 0.205f, 0.022f, V2(-0.20f, -0.20f), V2(0.13f, -0.20f), V2(0.27f, -0.13f), V2(0.335f, 0.0f), V2(0.27f, 0.035f), V2(0.16f, -0.015f), V2(-0.10f, 0.0f), V2(-0.20f, 0.04f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.125f, 0.02f), new Vector3(0.39f, 0.11f, 0.42f), 0.016f);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = FRAME;  // raised knee guards
                kit.Panel(new[] { V2(0.10f, -0.03f), V2(0.26f, -0.03f), V2(0.32f, 0.08f), V2(0.27f, 0.15f), V2(0.19f, 0.13f) }, 0.016f, new Vector3(s * 0.225f, 0f, 0f), Side * Quaternion.AngleAxis(s * 6f, Vector3.right), 0.03f, 0.004f);
                float x = s * 0.115f;   // foot rests on struts
                kit.Slot = METAL;
                kit.Tube(new[] { new Vector3(x - 0.035f, -0.15f, 0.20f), new Vector3(x - 0.035f, -0.29f, 0.38f) }, 0.012f, 10);
                kit.Tube(new[] { new Vector3(x + 0.035f, -0.15f, 0.20f), new Vector3(x + 0.035f, -0.29f, 0.38f) }, 0.012f, 10);
                Quaternion ft = Quaternion.AngleAxis(-18f, Vector3.right);
                kit.Slot = PANEL;
                kit.RoundedBox(new Vector3(x, -0.30f, 0.435f), new Vector3(0.12f, 0.026f, 0.18f), 0.009f, ft);
                kit.Slot = FRAME;
                for (int e = -1; e <= 1; e += 2)
                    kit.Panel(new[] { V2(0.35f, -0.30f), V2(0.52f, -0.355f), V2(0.53f, -0.28f), V2(0.44f, -0.225f), V2(0.36f, -0.245f) }, 0.012f, new Vector3(x + e * 0.066f, 0f, 0f), Side, 0.02f, 0.003f);
                Web(kit, Vector3.up, 0.03f, new Vector3(x - 0.06f, -0.27f, 0.45f), new Vector3(x, -0.235f, 0.455f), new Vector3(x + 0.06f, -0.27f, 0.45f));
            }
            Harness(kit, rb, 0.08f, 0.10f, 0.79f, 0.14f, 0.05f, 0.44f, 0.045f);
            LapBelt(kit, 0.175f, 0.006f, -0.11f);
            kit.Slot = TRIM;       // red-orange twin firing handles
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(Loop(new Vector3(s * 0.05f, 0.03f, 0.225f), new Vector3(1f, 0f, -s * 0.2f).normalized, new Vector3(0f, 0.8f, 0.6f), 0.042f, 0.045f), 0.01f, 8, true);
            if (rs) { RsBack(kit, rb, -0.026f, 0.15f, 0.215f, 0.18f, 0.66f); RsSide(kit, 0.216f, -0.02f, -0.11f, 0.25f, 0.10f); }
            Nozzle(kit, nozzles, Back(rb, 0f, -0.2f, -0.075f), rb * new Vector3(0f, -1f, -0.06f), 0.74f);
        }

        // ================================================================== Douglas ESCAPAC (A-4, A-7)
        static void Escapac(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-14f, Vector3.right);
            // one-piece bucket side: round knee, scooped waist, sweeping up into the back
            SidePlate(kit, FRAME, 0.212f, 0.022f,
                V2(-0.27f, -0.27f), V2(0.13f, -0.27f), V2(0.25f, -0.225f), V2(0.32f, -0.11f), V2(0.325f, 0.02f), V2(0.25f, 0.065f),
                V2(0.13f, 0.02f), V2(0.02f, -0.005f), V2(-0.08f, 0.02f), BackP(rb, 0.17f, 0.075f), BackP(rb, 0.36f, 0.035f), BackP(rb, 0.62f, 0.0f),
                BackP(rb, 0.74f, -0.02f), BackP(rb, 0.74f, -0.115f), BackP(rb, -0.12f, -0.115f));
            // long pressed swages in the bucket
            SidePlate(kit, PANEL, 0.212f, 0.030f, V2(-0.21f, -0.235f), V2(0.11f, -0.235f), V2(0.19f, -0.20f), V2(0.19f, -0.17f), V2(-0.21f, -0.17f));
            SidePlate(kit, PANEL, 0.212f, 0.030f, V2(-0.21f, -0.14f), V2(0.21f, -0.14f), V2(0.24f, -0.075f), V2(-0.21f, -0.075f));
            kit.Slot = FRAME;
            kit.RoundedBox(new Vector3(0f, -0.17f, 0.0f), new Vector3(0.405f, 0.17f, 0.46f), 0.016f);
            kit.RoundedBox(new Vector3(0f, -0.115f, 0.265f), new Vector3(0.405f, 0.20f, 0.022f), 0.009f, Quaternion.AngleAxis(16f, Vector3.right));
            kit.RoundedBox(Back(rb, 0f, 0.33f, -0.085f), new Vector3(0.41f, 0.84f, 0.035f), 0.01f, rb);
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(Back(rb, s * 0.165f, 0.92f, -0.055f), new Vector3(0.03f, 0.42f, 0.12f), 0.01f, rb * Quaternion.AngleAxis(s * 11f, Vector3.forward));
            kit.RoundedBox(Back(rb, 0f, 0.94f, -0.095f), new Vector3(0.27f, 0.42f, 0.03f), 0.01f, rb);
            kit.RoundedBox(Back(rb, 0f, 1.135f, -0.045f), new Vector3(0.275f, 0.035f, 0.14f), 0.012f, rb);

            kit.Slot = PAD;        // pair of black headrest pads
            for (int s = -1; s <= 1; s += 2)
                kit.Pillow(Back(rb, s * 0.06f, 0.95f, -0.005f), new Vector3(0.115f, 0.27f, 0.105f), rb, 1, 1);
            kit.Slot = CUSHION;    // long sage pack with side rolls
            BackPad(kit, rb, 0f, 0.36f, -0.066f, 0.385f, 0.74f, 0.105f, 1, 5, 0.18f);
            for (int s = -1; s <= 1; s += 2)
            {
                BackPad(kit, rb, s * 0.125f, 0.34f, -0.02f, 0.10f, 0.62f, 0.085f, 1, 1);
                SeatPad(kit, s * 0.095f, 0.04f, 0.006f, 0.186f, 0.42f, 0.09f, 1, 2, 0.2f);
            }
            Harness(kit, rb, 0.045f, 0.05f, 0.80f, 0.36f, 0.05f, 0.47f, 0.045f);
            LapBelt(kit, 0.19f, 0.006f, -0.11f);

            kit.Slot = HANDLE;     // striped face-curtain handle over the head and the loop between the knees
            kit.Tube(MeshKit.Curve(new[] { Back(rb, -0.095f, 1.10f, 0.035f), Back(rb, -0.09f, 1.14f, 0.09f), Back(rb, 0f, 1.15f, 0.12f), Back(rb, 0.09f, 1.14f, 0.09f), Back(rb, 0.095f, 1.10f, 0.035f) }, 6), 0.013f, 10);
            kit.Tube(Loop(new Vector3(0f, 0.03f, 0.245f), Vector3.right, new Vector3(0f, 0.8f, 0.6f), 0.05f, 0.048f), 0.0105f, 8, true);
            kit.Slot = WARN;       // yellow harness release grip on the right rim
            kit.RoundedBox(new Vector3(0.215f, 0.058f, 0.13f), new Vector3(0.038f, 0.036f, 0.12f), 0.013f, Quaternion.AngleAxis(-14f, Vector3.right));

            kit.Slot = METAL;
            kit.Cylinder(Back(rb, 0f, -0.16f, -0.14f), Back(rb, 0f, 1.10f, -0.14f), 0.038f, 0.034f, 18);
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(Back(rb, s * 0.14f, 0.45f, -0.125f), new Vector3(0.028f, 1.12f, 0.035f), 0.006f, rb);
            for (int i = 0; i < 3; i++)
                kit.RoundedBox(Back(rb, 0f, 0.10f + i * 0.40f, -0.13f), new Vector3(0.30f, 0.04f, 0.03f), 0.006f, rb);
            for (int s = -1; s <= 1; s += 2)
            {
                Rivets(kit, new Vector3(s * 0.2245f, -0.255f, -0.24f), new Vector3(s * 0.2245f, -0.255f, 0.13f), rs ? 12 : 7, 0.005f);
                Rivets(kit, Back(rb, s * 0.2245f, 0.0f, -0.10f), Back(rb, s * 0.2245f, 0.70f, -0.10f), rs ? 12 : 7, 0.005f);
            }
            kit.Slot = DECAL;
            kit.Decal(new Vector3(0f, -0.115f, 0.2782f), Quaternion.AngleAxis(16f, Vector3.right), 0.12f, 0.042f);
            if (rs) RsBack(kit, rb, -0.104f, 0.05f, 0.122f, 0.13f, 0.72f);
            Nozzle(kit, nozzles, new Vector3(0f, -0.25f, -0.10f), new Vector3(0f, -1f, -0.24f), 0.78f);
        }

        // ================================================================== Lockheed C-2 (F-104)
        static void LockheedC2(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-12f, Vector3.right);
            // low cast base, rounded at the front
            SidePlate(kit, FRAME, 0.205f, 0.02f,
                V2(-0.27f, -0.29f), V2(0.20f, -0.29f), V2(0.35f, -0.27f), V2(0.40f, -0.20f), V2(0.34f, -0.13f), V2(0.22f, -0.155f), V2(0.02f, -0.15f), V2(-0.14f, -0.07f),
                BackP(rb, 0.10f, 0.01f), BackP(rb, 0.10f, -0.10f));
            kit.Slot = FRAME;
            kit.RoundedBox(new Vector3(0f, -0.225f, 0.0f), new Vector3(0.395f, 0.08f, 0.46f), 0.014f);
            // slender back: drilled channel rails with a tapering plate between them
            SidePlate(kit, FRAME, 0.165f, 0.018f, BackP(rb, -0.16f, 0.005f), BackP(rb, 0.30f, 0.01f), BackP(rb, 1.05f, 0.0f), BackP(rb, 1.15f, -0.035f), BackP(rb, 1.15f, -0.11f), BackP(rb, -0.16f, -0.13f));
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.48f, -0.035f), new Vector3(0.325f, 1.28f, 0.022f), 0.007f, rb);
            Holes(kit, 0.165f, Back(rb, 0f, 0.10f, -0.068f), Back(rb, 0f, 1.03f, -0.06f), 8, 0.024f, 0.0102f);

            kit.Slot = FRAME;      // big red headrest in its frame
            kit.RoundedBox(Back(rb, 0f, 0.985f, -0.008f), new Vector3(0.275f, 0.33f, 0.03f), 0.012f, rb);
            kit.Slot = PAD;
            BackPad(kit, rb, 0f, 0.985f, 0.0f, 0.25f, 0.305f, 0.09f, 1, 1);
            kit.Slot = CUSHION;    // back pad; loose, puffy seat cushion
            BackPad(kit, rb, 0f, 0.36f, -0.026f, 0.30f, 0.66f, 0.068f, 1, 4, 0.2f);
            SeatPad(kit, 0f, 0.035f, 0.006f, 0.415f, 0.44f, 0.095f, 2, 2, 0.16f);
            kit.Slot = PANEL;      // green survival kit box with lid and catches
            kit.RoundedBox(new Vector3(0f, -0.14f, 0.03f), new Vector3(0.375f, 0.10f, 0.40f), 0.014f);
            kit.RoundedBox(new Vector3(0f, -0.088f, 0.03f), new Vector3(0.392f, 0.022f, 0.418f), 0.007f);
            kit.Slot = METAL;
            for (int s = -1; s <= 1; s += 2)
                kit.RoundedBox(new Vector3(s * 0.12f, -0.108f, 0.236f), new Vector3(0.03f, 0.05f, 0.012f), 0.004f);

            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = WARN;   // red leg guard arms folded down along the sides
                Vector3 h0 = new Vector3(s * 0.228f, -0.005f, -0.155f), h1 = new Vector3(s * 0.238f, -0.235f, 0.16f);
                kit.Cylinder(h0, h1, 0.027f, 0.022f, 14); kit.Sphere(h0, 0.032f, 12); kit.Sphere(h1, 0.022f, 12);
                kit.Slot = METAL;
                Vector3 hc = Vector3.Lerp(h0, h1, 0.35f), hd = (h1 - h0).normalized;
                kit.Cylinder(hc, hc + hd * 0.03f, 0.030f, 0.030f, 14);
                kit.Slot = FRAME;  // foot stirrups on long tongues
                kit.Panel(new[] { new Vector2(-0.055f, -0.12f), new Vector2(0.055f, -0.12f), new Vector2(0.06f, 0.09f), new Vector2(0.035f, 0.13f), new Vector2(-0.035f, 0.13f), new Vector2(-0.06f, 0.09f) }, 0.014f,
                    new Vector3(s * 0.105f, -0.265f, 0.40f), Quaternion.AngleAxis(4f, Vector3.right) * Flat, 0.02f, 0.003f);
                kit.Slot = METAL;
                Hose(kit, 0.0095f, new Vector3(s * 0.05f, -0.258f, 0.42f), new Vector3(s * 0.055f, -0.195f, 0.42f), new Vector3(s * 0.105f, -0.170f, 0.42f), new Vector3(s * 0.155f, -0.195f, 0.42f), new Vector3(s * 0.16f, -0.258f, 0.42f));
            }
            Harness(kit, rb, 0.05f, 0.08f, 0.83f, 0.10f, 0.036f, 0.44f, 0.048f);
            LapBelt(kit, 0.19f, 0.008f, -0.11f);
            kit.Slot = HANDLE;     // striped D-ring on its red cable tube
            kit.Tube(Loop(new Vector3(0f, -0.055f, 0.265f), Vector3.right, new Vector3(0f, 1f, 0.12f), 0.05f, 0.062f), 0.0115f, 8, true);
            kit.Slot = WARN;
            kit.Cylinder(new Vector3(0f, -0.115f, 0.258f), new Vector3(0f, -0.20f, 0.25f), 0.015f, 0.013f, 12);
            Hose(kit, 0.008f, Back(rb, -0.12f, 1.06f, 0.012f), Back(rb, -0.165f, 1.02f, 0.03f), Back(rb, -0.165f, 0.93f, 0.03f), Back(rb, -0.12f, 0.89f, 0.012f));   // yellow-side grip by the headrest

            kit.Slot = METAL;      // rocket catapult in the channel
            kit.Cylinder(Back(rb, 0f, -0.18f, -0.095f), Back(rb, 0f, 1.08f, -0.095f), 0.043f, 0.037f, 20);
            for (int i = 0; i < 4; i++)
                kit.RoundedBox(Back(rb, 0f, 0.05f + i * 0.33f, -0.085f), new Vector3(0.315f, 0.04f, 0.03f), 0.006f, rb);
            for (int s = -1; s <= 1; s += 2)
                Rivets(kit, new Vector3(s * 0.2165f, -0.275f, -0.22f), new Vector3(s * 0.2165f, -0.275f, 0.18f), rs ? 9 : 5, 0.005f);
            if (rs) { RsBack(kit, rb, -0.047f, 0.055f, 0.15f, 0.08f, 0.94f); RsSide(kit, 0.215f, 0.08f, -0.222f, 0.24f, 0.07f); }
            Nozzle(kit, nozzles, new Vector3(0f, -0.265f, -0.13f), new Vector3(0f, -1f, -0.18f), 0.8f);
        }

        // ================================================================== Heinkel He 162
        static void WorldWar2(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-20f, Vector3.right);
            // bare metal U-channel guide rails, open to the rear
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = METAL;
                kit.RoundedBox(Back(rb, s * 0.155f, 0.37f, -0.052f), new Vector3(0.062f, 1.30f, 0.01f), 0.003f, rb);
                kit.RoundedBox(Back(rb, s * 0.129f, 0.37f, -0.085f), new Vector3(0.01f, 1.30f, 0.072f), 0.003f, rb);
                kit.RoundedBox(Back(rb, s * 0.181f, 0.37f, -0.085f), new Vector3(0.01f, 1.30f, 0.072f), 0.003f, rb);
            }
            kit.Slot = FRAME;      // head plate and cross members
            kit.RoundedBox(Back(rb, 0f, 0.80f, -0.06f), new Vector3(0.28f, 0.42f, 0.016f), 0.006f, rb);
            for (int i = 0; i < 2; i++)
                kit.RoundedBox(Back(rb, 0f, 0.06f + i * 0.40f, -0.08f), new Vector3(0.26f, 0.05f, 0.035f), 0.008f, rb);
            var arch = new List<Vector2> { new Vector2(-0.105f, -0.12f), new Vector2(0.105f, -0.12f), new Vector2(0.125f, 0.0f), new Vector2(0.122f, 0.04f) };
            for (int i = 1; i < 12; i++) { float a = i / 12f * Mathf.PI; arch.Add(new Vector2(Mathf.Cos(a) * 0.122f, 0.04f + Mathf.Sin(a) * 0.115f)); }
            arch.Add(new Vector2(-0.122f, 0.04f)); arch.Add(new Vector2(-0.125f, 0.0f));
            kit.Slot = DARK;       // arched black leather headrest
            kit.Panel(arch.ToArray(), 0.06f, Back(rb, 0f, 0.845f, -0.022f), rb, 0.02f, 0.02f);

            var scoop = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, a = Mathf.Lerp(-0.2f, 1.42f, t);
                scoop[i] = new Vector3(0f, -0.055f - 0.145f * Mathf.Sin(Mathf.Clamp01(1f - t) * Mathf.PI * 0.5f) * 0.45f + 0.045f * (1f - Mathf.Cos(a)) * t, 0.205f - 0.43f * t);
            }
            kit.Slot = PANEL;      // curved metal scoop with side cheeks
            kit.Strap(MeshKit.Curve(scoop, 3), Vector3.up, 0.40f, 0.014f);
            SidePlate(kit, PANEL, 0.2f, 0.014f, V2(-0.235f, -0.13f), V2(-0.06f, -0.17f), V2(0.13f, -0.12f), V2(0.215f, -0.055f), V2(0.15f, -0.012f), V2(-0.08f, -0.015f), V2(-0.215f, 0.08f));
            kit.Slot = CUSHION;    // tufted canvas cushions
            SeatPad(kit, 0f, 0.0f, 0.006f, 0.38f, 0.40f, 0.085f, 3, 3, 0.26f);
            BackPad(kit, rb, 0f, 0.29f, -0.04f, 0.345f, 0.56f, 0.085f, 3, 5, 0.26f);

            for (int s = -1; s <= 1; s += 2)
            {
                // wide cream webbing coming round the rails and crossing on the chest
                Web(kit, rb * Vector3.forward, 0.055f, Back(rb, s * 0.165f, 0.62f, -0.035f), Back(rb, s * 0.10f, 0.545f, 0.045f), Back(rb, -s * 0.03f, 0.36f, 0.06f + s * 0.004f), Back(rb, -s * 0.13f, 0.13f, 0.052f));
                kit.Slot = DARK;   // inverted-U side hoops and long foot stirrups
                float x = s * 0.235f;
                kit.Tube(MeshKit.Curve(new[] { new Vector3(x, -0.11f, 0.03f), new Vector3(x, 0.09f, 0.02f), new Vector3(x, 0.175f, 0.08f), new Vector3(x, 0.16f, 0.20f), new Vector3(x, -0.03f, 0.26f), new Vector3(x, -0.12f, 0.27f) }, 7), 0.0145f, 10);
                float a = s * 0.075f, b = s * 0.19f;
                Vector3 a0 = new Vector3(a, -0.15f, 0.22f), a1 = new Vector3(a, -0.265f, 0.47f), b1 = new Vector3(b, -0.265f, 0.47f), b0 = new Vector3(b, -0.15f, 0.22f);
                foreach (var seg in new[] { new[] { a0, a1 }, new[] { a1, b1 }, new[] { b1, b0 }, new[] { Vector3.Lerp(a0, a1, 0.36f), Vector3.Lerp(b0, b1, 0.36f) }, new[] { Vector3.Lerp(a0, a1, 0.7f), Vector3.Lerp(b0, b1, 0.7f) } })
                    kit.Tube(seg, 0.0115f, 8);
                kit.Sphere(a1, 0.0125f, 8); kit.Sphere(b1, 0.0125f, 8);
                kit.Slot = METAL;
                kit.Tube(new[] { new Vector3(s * 0.13f, -0.10f, 0.10f), Back(rb, s * 0.155f, -0.17f, -0.05f) }, 0.013f, 10);
                Rivets(kit, new Vector3(s * 0.2085f, -0.13f, -0.16f), new Vector3(s * 0.2085f, -0.09f, 0.14f), rs ? 8 : 4, 0.005f);
                Rivets(kit, Back(rb, s * 0.155f, 0.66f, -0.046f), Back(rb, s * 0.155f, 0.98f, -0.046f), rs ? 6 : 3, 0.0055f);
            }
            LapBelt(kit, 0.19f, 0.01f, -0.10f);

            kit.Slot = METAL;      // cartridge catapult between the rails
            Vector3 t0 = Back(rb, 0f, -0.27f, -0.105f), t1 = Back(rb, 0f, 0.74f, -0.105f);
            kit.Cylinder(t0, t1, 0.038f, 0.032f, 18);
            kit.Slot = TRIM;
            for (int i = 0; i < 3; i++) { Vector3 c = Back(rb, 0f, -0.14f + i * 0.31f, -0.105f); kit.Cylinder(c, c + rb * new Vector3(0f, 0.018f, 0f), 0.044f, 0.044f, 18); }
            kit.Slot = WARN;       // firing lever
            Vector3 l0 = new Vector3(0.212f, 0.0f, -0.03f), l1 = l0 + new Vector3(0.012f, 0.12f, 0.055f);
            kit.Cylinder(l0, l1, 0.0085f, 0.007f, 8); kit.Sphere(l1, 0.018f, 12);
            if (rs) RsBack(kit, rb, -0.07f, 0.045f, 0.122f, 0.60f, 0.98f);
            Nozzle(kit, nozzles, Back(rb, 0f, -0.27f, -0.105f), rb * new Vector3(0f, -1f, -0.05f), 0.7f);
        }

        // ================================================================== Heinkel He 219
        static void He219(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-13f, Vector3.right);
            // riveted sheet bucket on a pair of rails
            SidePlate(kit, FRAME, 0.21f, 0.02f,
                V2(-0.265f, -0.20f), V2(0.13f, -0.20f), V2(0.235f, -0.12f), V2(0.245f, 0.01f), V2(0.14f, 0.045f), V2(-0.08f, 0.065f),
                BackP(rb, 0.30f, 0.085f), BackP(rb, 0.70f, 0.045f), BackP(rb, 0.78f, -0.02f), BackP(rb, 0.78f, -0.09f), BackP(rb, -0.08f, -0.10f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.145f, -0.01f), new Vector3(0.40f, 0.11f, 0.44f), 0.014f);
            kit.RoundedBox(new Vector3(0f, -0.085f, 0.222f), new Vector3(0.40f, 0.13f, 0.014f), 0.005f);
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.36f, -0.075f), new Vector3(0.405f, 0.84f, 0.022f), 0.008f, rb);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.2215f;
                Rivets(kit, Back(rb, x, 0.03f, -0.075f), Back(rb, x, 0.73f, -0.07f), rs ? 13 : 8, 0.0055f);
                Rivets(kit, Back(rb, x, 0.30f, 0.062f), Back(rb, x, 0.68f, 0.026f), rs ? 8 : 5, 0.0055f);
                Rivets(kit, new Vector3(x, -0.183f, -0.21f), new Vector3(x, -0.183f, 0.11f), rs ? 7 : 4, 0.0055f);
                kit.Slot = METAL;  // guide rails and roller shoes
                kit.RoundedBox(Back(rb, s * 0.12f, 0.50f, -0.115f), new Vector3(0.042f, 1.28f, 0.042f), 0.007f, rb);
                kit.Slot = DARK;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = Back(rb, s * 0.12f, 0.10f + i * 0.36f, -0.115f);
                    kit.Cylinder(c - Vector3.right * 0.03f, c + Vector3.right * 0.03f, 0.026f, 0.026f, 14);
                }
            }
            kit.Slot = FRAME;
            kit.RoundedBox(Back(rb, 0f, 0.95f, -0.075f), new Vector3(0.30f, 0.34f, 0.03f), 0.01f, rb);

            kit.Slot = CUSHION;    // buttoned brown leather, with a big stuffed headrest
            kit.Pillow(Back(rb, 0f, 0.95f, -0.005f), new Vector3(0.29f, 0.32f, 0.125f), rb, 1, 1);
            BackPad(kit, rb, 0f, 0.36f, -0.064f, 0.375f, 0.72f, 0.115f, 3, 5, 0.26f);
            SeatPad(kit, 0f, 0.01f, 0.012f, 0.39f, 0.42f, 0.11f, 3, 3, 0.24f);
            kit.Slot = TRIM;
            for (int i = 0; i < 2; i++) for (int j = 0; j < 4; j++) kit.Sphere(Back(rb, (i - 0.5f) * 0.125f, 0.144f + j * 0.144f, 0.022f), 0.008f, 8);

            kit.Slot = METAL;      // compressed-air gun with its bottle down the right side
            Vector3 a0 = Back(rb, 0.262f, 0.05f, -0.055f), a1 = Back(rb, 0.262f, 0.84f, -0.055f);
            kit.Cylinder(a0, a1, 0.034f, 0.034f, 18); kit.Sphere(a1, 0.034f, 16);
            kit.Cylinder(a1 + rb * new Vector3(0f, 0.025f, 0f), a1 + rb * new Vector3(0f, 0.06f, 0f), 0.012f, 0.01f, 10);
            Hose(kit, 0.008f, a1 + rb * new Vector3(0f, 0.05f, 0f), Back(rb, 0.22f, 0.93f, -0.07f), Back(rb, 0.14f, 0.92f, -0.095f), Back(rb, 0.05f, 0.85f, -0.10f));
            kit.Slot = TRIM;
            for (int i = 0; i < 3; i++) { Vector3 c = Vector3.Lerp(a0, a1, 0.12f + i * 0.36f); kit.Cylinder(c, c + rb * new Vector3(0f, 0.022f, 0f), 0.04f, 0.04f, 18); }
            Harness(kit, rb, 0.10f, 0.12f, 0.76f, 0.08f, 0.055f, 0.46f, 0.05f);
            LapBelt(kit, 0.195f, 0.016f, -0.10f);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = METAL;  // foot rests
                kit.Tube(MeshKit.Curve(new[] { new Vector3(s * 0.14f, -0.16f, 0.17f), new Vector3(s * 0.14f, -0.22f, 0.29f), new Vector3(s * 0.14f, -0.285f, 0.40f) }, 5), 0.012f, 10);
                kit.Slot = DARK;
                kit.RoundedBox(new Vector3(s * 0.14f, -0.283f, 0.41f), new Vector3(0.12f, 0.022f, 0.07f), 0.008f, Quaternion.AngleAxis(-14f, Vector3.right));
            }
            kit.Slot = WARN;
            Vector3 l0 = new Vector3(-0.222f, 0.03f, 0.03f), l1 = l0 + new Vector3(-0.014f, 0.105f, 0.055f);
            kit.Cylinder(l0, l1, 0.0085f, 0.007f, 8); kit.Sphere(l1, 0.018f, 12);
            if (rs) { RsBack(kit, rb, -0.086f, 0.0f, 0.095f, 0.05f, 0.72f); RsSide(kit, 0.22f, -0.03f, -0.10f, 0.24f, 0.09f); }
            Nozzle(kit, nozzles, Back(rb, 0.262f, 0.03f, -0.055f), rb * new Vector3(0.06f, -1f, -0.08f), 0.62f);
        }

        // ================================================================== Saab 21 (1943)
        static void Saab21(MeshKit kit, bool rs, List<KeyValuePair<Vector3, Quaternion>> nozzles)
        {
            Quaternion rb = Quaternion.AngleAxis(-18f, Vector3.right);
            kit.Slot = FRAME;      // two nested hoops of bent tube form the whole back
            kit.Tube(MeshKit.Curve(new[] { Back(rb, -0.165f, -0.22f, -0.075f), Back(rb, -0.165f, 0.45f, -0.075f), Back(rb, -0.16f, 0.98f, -0.075f), Back(rb, -0.12f, 1.12f, -0.075f), Back(rb, 0f, 1.165f, -0.075f),
                Back(rb, 0.12f, 1.12f, -0.075f), Back(rb, 0.16f, 0.98f, -0.075f), Back(rb, 0.165f, 0.45f, -0.075f), Back(rb, 0.165f, -0.22f, -0.075f) }, 7), 0.0175f, 12);
            kit.Tube(MeshKit.Curve(new[] { Back(rb, -0.135f, 0.40f, -0.04f), Back(rb, -0.132f, 0.92f, -0.03f), Back(rb, -0.095f, 1.05f, -0.03f), Back(rb, 0f, 1.085f, -0.03f),
                Back(rb, 0.095f, 1.05f, -0.03f), Back(rb, 0.132f, 0.92f, -0.03f), Back(rb, 0.135f, 0.40f, -0.04f) }, 7), 0.0115f, 10);
            foreach (float h in new[] { 0.02f, 0.62f, 0.90f })
                kit.Tube(new[] { Back(rb, -0.16f, h, -0.068f), Back(rb, 0.16f, h, -0.068f) }, 0.0115f, 10);
            kit.Slot = METAL;      // welded clamps where the tubes meet
            for (int s = -1; s <= 1; s += 2)
                foreach (float h in new[] { 0.02f, 0.62f, 0.90f })
                    kit.Cylinder(Back(rb, s * 0.163f, h - 0.018f, -0.075f), Back(rb, s * 0.163f, h + 0.018f, -0.075f), 0.0215f, 0.0215f, 12);

            kit.Slot = PAD;        // tan leather headrest slung between the tubes
            kit.Pillow(Back(rb, 0f, 0.90f, -0.012f), new Vector3(0.235f, 0.175f, 0.09f), rb, 1, 1);
            kit.Slot = WEB;
            for (int s = -1; s <= 1; s += 2)
                foreach (float h in new[] { 0.855f, 0.945f })
                    kit.RoundedBox(Back(rb, s * 0.125f, h, -0.035f), new Vector3(0.05f, 0.02f, 0.006f), 0.002f, rb);

            var shell = new List<Vector2> { new Vector2(-0.165f, -0.36f), new Vector2(0.165f, -0.36f), new Vector2(0.185f, -0.10f), new Vector2(0.175f, 0.10f) };
            for (int i = 0; i <= 10; i++) { float a = i / 10f * Mathf.PI; shell.Add(new Vector2(Mathf.Cos(a) * (0.125f + 0.03f * Mathf.Abs(Mathf.Cos(a))), 0.17f + Mathf.Sin(a) * 0.15f)); }
            shell.Add(new Vector2(-0.175f, 0.10f)); shell.Add(new Vector2(-0.185f, -0.10f));
            kit.Slot = PANEL;      // sheet-metal back shell with rounded shoulders and turned edges
            kit.Panel(shell.ToArray(), 0.016f, Back(rb, 0f, 0.32f, -0.026f), rb, 0.03f, 0.004f);
            for (int s = -1; s <= 1; s += 2)
                kit.Panel(new[] { BackP(rb, -0.04f, -0.03f), BackP(rb, 0.38f, -0.03f), BackP(rb, 0.30f, 0.03f), BackP(rb, 0.10f, 0.06f), BackP(rb, -0.04f, 0.06f) }, 0.012f, new Vector3(s * 0.182f, 0f, 0f), Side, 0.03f, 0.003f);

            SidePlate(kit, PANEL, 0.195f, 0.012f, V2(-0.235f, -0.115f), V2(0.19f, -0.125f), V2(0.235f, -0.095f), V2(0.235f, -0.02f), V2(0.05f, -0.005f), V2(-0.10f, 0.03f), V2(-0.235f, 0.075f));
            kit.Slot = PANEL;
            kit.RoundedBox(new Vector3(0f, -0.112f, 0.0f), new Vector3(0.39f, 0.014f, 0.46f), 0.005f);
            kit.RoundedBox(new Vector3(0f, -0.068f, 0.232f), new Vector3(0.39f, 0.095f, 0.014f), 0.005f);
            kit.Slot = METAL;      // rolled rim
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(MeshKit.Curve(new[] { new Vector3(s * 0.195f, 0.078f, -0.235f), new Vector3(s * 0.195f, 0.03f, -0.10f), new Vector3(s * 0.195f, -0.004f, 0.05f), new Vector3(s * 0.195f, -0.02f, 0.235f) }, 6), 0.0095f, 8);
            kit.Tube(new[] { new Vector3(-0.195f, -0.02f, 0.235f), new Vector3(0.195f, -0.02f, 0.235f) }, 0.0095f, 8);
            kit.Slot = CUSHION;    // canvas cushions
            SeatPad(kit, 0f, -0.005f, 0.006f, 0.37f, 0.45f, 0.105f, 1, 2, 0.14f);
            BackPad(kit, rb, 0f, 0.19f, -0.02f, 0.32f, 0.38f, 0.065f, 1, 3, 0.16f);

            for (int s = -1; s <= 1; s += 2)
            {
                kit.Slot = FRAME;  // struts under the pan, running on to the foot rests
                float x = s * 0.15f;
                kit.Tube(new[] { Back(rb, s * 0.165f, -0.20f, -0.075f), new Vector3(x, -0.135f, 0.20f) }, 0.0135f, 10);
                kit.Tube(MeshKit.Curve(new[] { new Vector3(x, -0.13f, 0.14f), new Vector3(x, -0.20f, 0.27f), new Vector3(x, -0.285f, 0.38f), new Vector3(x, -0.29f, 0.46f) }, 6), 0.013f, 10);
                kit.Slot = METAL;
                kit.Tube(new[] { new Vector3(s * 0.055f, -0.288f, 0.42f), new Vector3(s * 0.20f, -0.288f, 0.42f) }, 0.016f, 12);
                Web(kit, rb * Vector3.forward, 0.046f, Back(rb, s * 0.07f, 0.62f, -0.055f), Back(rb, s * 0.075f, 0.50f, 0.0f), Back(rb, s * 0.10f, 0.26f, 0.05f), Back(rb, s * 0.125f, 0.05f, 0.046f));
                Buckle(kit, Back(rb, s * 0.09f, 0.34f, 0.055f), rb);
                Rivets(kit, Back(rb, s * 0.15f, 0.02f, -0.017f), Back(rb, s * 0.145f, 0.46f, -0.017f), rs ? 10 : 6, 0.0048f);
            }
            LapBelt(kit, 0.185f, 0.01f, -0.11f);
            kit.Slot = METAL;      // cartridge gun up the middle
            kit.Cylinder(Back(rb, 0f, -0.24f, -0.105f), Back(rb, 0f, 0.86f, -0.105f), 0.032f, 0.028f, 18);
            kit.Slot = TRIM;
            foreach (float h in new[] { 0.02f, 0.62f }) kit.Cylinder(Back(rb, 0f, h - 0.012f, -0.105f), Back(rb, 0f, h + 0.012f, -0.105f), 0.038f, 0.038f, 18);
            kit.Slot = WARN;       // firing handle on the right
            Vector3 l0 = new Vector3(0.208f, 0.0f, 0.02f), l1 = l0 + new Vector3(0.012f, 0.10f, 0.05f);
            kit.Cylinder(l0, l1, 0.0085f, 0.007f, 8); kit.Sphere(l1, 0.017f, 12);
            if (rs) { RsBack(kit, rb, -0.034f, 0.045f, 0.14f, 0.05f, 0.50f); RsSide(kit, 0.202f, 0.0f, -0.066f, 0.24f, 0.075f); }
            Nozzle(kit, nozzles, Back(rb, 0f, -0.24f, -0.105f), rb * new Vector3(0f, -1f, -0.05f), 0.62f);
        }
    }
}
