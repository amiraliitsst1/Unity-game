using System.Collections.Generic;
using UnityEngine;
using IranHighway.World;

namespace IranHighway.Vehicle
{
    public class CarVisualRefs
    {
        public Transform[] SpinPivots;         // four wheels, rotate around X
        public Transform[] SteerPivots;        // two front wheels, rotate around Y
        public Transform SteeringWheel;
        public Transform SpeedNeedle;
        public Transform CockpitAnchor;
        public Transform ChaseAnchor;
        public MeshRenderer[] TailLights;
        public Material TailLightMaterial;
        public MeshRenderer LeftIndicator;
        public MeshRenderer RightIndicator;
        public Transform BodyVisual;
    }

    /// <summary>
    /// Builds a Dena Plus out of meshes at runtime: body shell, cabin, glass, lights, wheels,
    /// dashboard, steering wheel and seats. No imported model is required.
    /// </summary>
    public static class DenaPlusBuilder
    {
        const int RingDetail = 4;

        public static CarVisualRefs Build(Transform root)
        {
            MaterialLibrary.Initialize();
            var refs = new CarVisualRefs();
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            refs.BodyVisual = body;

            BuildLowerBody(body);
            BuildCabin(body);
            BuildGlass(body);
            BuildDetails(body);
            BuildLights(body, refs);
            BuildInterior(body, refs);
            refs.SpinPivots = BuildWheels(body, out refs.SteerPivots);

            var cockpit = new GameObject("CockpitAnchor").transform;
            cockpit.SetParent(body, false);
            cockpit.localPosition = new Vector3(-0.36f, 1.12f, -0.18f);
            cockpit.localRotation = Quaternion.identity;
            refs.CockpitAnchor = cockpit;

            var chase = new GameObject("ChaseAnchor").transform;
            chase.SetParent(body, false);
            chase.localPosition = new Vector3(0f, 0.95f, 0f);
            refs.ChaseAnchor = chase;

            return refs;
        }

        static void BuildLowerBody(Transform parent)
        {
            // z, halfWidth, bottomY, topY, corner radius
            var stations = new[]
            {
                new Station(-2.28f, 0.72f, 0.38f, 0.70f, 0.12f),
                new Station(-2.20f, 0.83f, 0.33f, 0.82f, 0.14f),
                new Station(-1.95f, 0.885f, 0.29f, 0.90f, 0.16f),
                new Station(-1.45f, 0.90f, 0.27f, 0.93f, 0.17f),
                new Station(-0.40f, 0.905f, 0.26f, 0.95f, 0.17f),
                new Station(0.70f, 0.90f, 0.26f, 0.93f, 0.17f),
                new Station(1.55f, 0.88f, 0.27f, 0.90f, 0.16f),
                new Station(2.00f, 0.85f, 0.29f, 0.85f, 0.15f),
                new Station(2.22f, 0.78f, 0.32f, 0.78f, 0.13f),
                new Station(2.28f, 0.70f, 0.36f, 0.66f, 0.10f),
            };

            var loft = new LoftBuilder();
            foreach (var s in stations)
                loft.AddRing(LoftBuilder.RoundedRing(s.Z, s.HalfWidth, s.BottomY, s.TopY, s.Corner, RingDetail));
            loft.Stitch();
            loft.Cap(0, true);
            loft.Cap(stations.Length - 1, false);
            BuildUtil.CreateMeshObject("Shell", parent, loft.Build("DenaBody"), MaterialLibrary.DenaPaint);

            // Lower sills and bumper trim in dark plastic.
            var trim = new MeshBuilder();
            trim.AddBoxMinMax(new Vector3(-0.91f, 0.24f, -1.9f), new Vector3(0.91f, 0.34f, 1.9f));
            trim.AddBoxMinMax(new Vector3(-0.86f, 0.22f, -2.34f), new Vector3(0.86f, 0.42f, -2.26f));
            trim.AddBoxMinMax(new Vector3(-0.86f, 0.22f, 2.26f), new Vector3(0.86f, 0.44f, 2.34f));
            BuildUtil.CreateMeshObject("Sills", parent, trim.Build("DenaTrim"), MaterialLibrary.CarTrim);
        }

        static void BuildCabin(Transform parent)
        {
            var stations = new[]
            {
                new Station(-1.62f, 0.66f, 0.93f, 1.00f, 0.05f),
                new Station(-1.45f, 0.75f, 0.93f, 1.16f, 0.06f),
                new Station(-1.20f, 0.79f, 0.93f, 1.35f, 0.07f),
                new Station(-0.92f, 0.805f, 0.93f, 1.44f, 0.08f),
                new Station(0.10f, 0.81f, 0.93f, 1.47f, 0.08f),
                new Station(0.45f, 0.80f, 0.93f, 1.44f, 0.08f),
                new Station(0.72f, 0.78f, 0.93f, 1.28f, 0.07f),
                new Station(0.98f, 0.74f, 0.93f, 1.05f, 0.06f),
            };

            var loft = new LoftBuilder();
            foreach (var s in stations)
                loft.AddRing(LoftBuilder.RoundedRing(s.Z, s.HalfWidth, s.BottomY, s.TopY, s.Corner, RingDetail));
            loft.Stitch();
            loft.Cap(0, true);
            loft.Cap(stations.Length - 1, false);
            BuildUtil.CreateMeshObject("Cabin", parent, loft.Build("DenaCabin"), MaterialLibrary.DenaPaint);
        }

        static void BuildGlass(Transform parent)
        {
            var glass = new MeshBuilder();
            const float off = 0.012f;

            // Windscreen
            glass.AddQuad(
                new Vector3(-0.69f, 1.43f, 0.50f),
                new Vector3(0.69f, 1.43f, 0.50f),
                new Vector3(0.73f, 1.06f + off, 0.99f),
                new Vector3(-0.73f, 1.06f + off, 0.99f));

            // Rear window
            glass.AddQuad(
                new Vector3(-0.66f, 1.43f, -1.00f),
                new Vector3(0.66f, 1.43f, -1.00f),
                new Vector3(0.70f, 1.05f, -1.56f),
                new Vector3(-0.70f, 1.05f, -1.56f));

            // Side windows, split by the B pillar
            float sx = 0.818f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * sx;
                // front door glass
                glass.AddQuad(
                    new Vector3(x, 1.03f, 0.44f),
                    new Vector3(x, 1.03f, -0.20f),
                    new Vector3(x, 1.38f, -0.20f),
                    new Vector3(x, 1.38f, 0.40f));
                // rear door glass
                glass.AddQuad(
                    new Vector3(x, 1.03f, -0.30f),
                    new Vector3(x, 1.03f, -1.08f),
                    new Vector3(x, 1.40f, -1.02f),
                    new Vector3(x, 1.40f, -0.30f));
            }
            BuildUtil.CreateMeshObject("Glass", parent, glass.Build("DenaGlass"), MaterialLibrary.CarGlass, false);

            // Pillars and window frames keep the glass from floating.
            var frames = new MeshBuilder();
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.812f;
                frames.AddBoxMinMax(new Vector3(x - 0.02f, 0.93f, -0.27f), new Vector3(x + 0.02f, 1.42f, -0.18f));
                frames.AddBoxMinMax(new Vector3(x - 0.02f, 0.93f, -1.14f), new Vector3(x + 0.02f, 1.42f, -1.02f));
                frames.AddBoxMinMax(new Vector3(x - 0.02f, 0.93f, 0.40f), new Vector3(x + 0.02f, 1.42f, 0.50f));
                frames.AddBoxMinMax(new Vector3(x - 0.02f, 0.98f, -1.20f), new Vector3(x + 0.02f, 1.05f, 0.50f));
            }
            BuildUtil.CreateMeshObject("WindowFrames", parent, frames.Build("DenaFrames"), MaterialLibrary.CarTrim);
        }

        static void BuildDetails(Transform parent)
        {
            // Door handles, mirrors, grille and trim.
            var chrome = new MeshBuilder();
            var trim = new MeshBuilder();

            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.895f;
                chrome.AddBoxMinMax(new Vector3(x - 0.03f, 0.83f, 0.02f), new Vector3(x + 0.03f, 0.87f, 0.20f));
                chrome.AddBoxMinMax(new Vector3(x - 0.03f, 0.83f, -0.62f), new Vector3(x + 0.03f, 0.87f, -0.44f));

                // mirror stalk and housing
                trim.AddBoxMinMax(new Vector3(side * 0.90f, 0.99f, 0.36f), new Vector3(side * 1.00f, 1.03f, 0.46f));
                trim.AddBoxMinMax(new Vector3(side * 0.99f, 0.94f, 0.28f), new Vector3(side * 1.14f, 1.06f, 0.50f));
            }

            // Front grille and bumper vents
            trim.AddBoxMinMax(new Vector3(-0.52f, 0.62f, 2.24f), new Vector3(0.52f, 0.78f, 2.30f));
            trim.AddBoxMinMax(new Vector3(-0.42f, 0.34f, 2.29f), new Vector3(0.42f, 0.50f, 2.34f));
            chrome.AddBoxMinMax(new Vector3(-0.50f, 0.70f, 2.29f), new Vector3(0.50f, 0.755f, 2.305f));
            chrome.AddBoxMinMax(new Vector3(-0.52f, 0.775f, 2.28f), new Vector3(0.52f, 0.80f, 2.30f));

            // Rear bumper strip, badge and exhaust
            trim.AddBoxMinMax(new Vector3(-0.80f, 0.40f, -2.37f), new Vector3(0.80f, 0.52f, -2.31f));
            chrome.AddBoxMinMax(new Vector3(-0.06f, 0.72f, -2.32f), new Vector3(0.06f, 0.78f, -2.29f));
            chrome.AddBoxMinMax(new Vector3(0.30f, 0.28f, -2.36f), new Vector3(0.46f, 0.34f, -2.28f));

            // Registration plates
            chrome.AddBoxMinMax(new Vector3(-0.22f, 0.50f, -2.34f), new Vector3(0.22f, 0.62f, -2.325f));
            chrome.AddBoxMinMax(new Vector3(-0.22f, 0.40f, 2.335f), new Vector3(0.22f, 0.52f, 2.35f));

            // Door shut lines
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.907f;
                trim.AddBoxMinMax(new Vector3(x - 0.004f, 0.30f, 0.44f), new Vector3(x + 0.004f, 0.92f, 0.47f));
                trim.AddBoxMinMax(new Vector3(x - 0.004f, 0.30f, -0.20f), new Vector3(x + 0.004f, 0.92f, -0.17f));
                trim.AddBoxMinMax(new Vector3(x - 0.004f, 0.30f, -1.16f), new Vector3(x + 0.004f, 0.92f, -1.13f));
            }

            BuildUtil.CreateMeshObject("Chrome", parent, chrome.Build("DenaChrome"), MaterialLibrary.CarChrome);
            BuildUtil.CreateMeshObject("Trim", parent, trim.Build("DenaTrimParts"), MaterialLibrary.CarTrim);
        }

        static void BuildLights(Transform parent, CarVisualRefs refs)
        {
            var head = new MeshBuilder();
            var tail = new MeshBuilder();

            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.56f;
                head.AddBoxMinMax(new Vector3(x - 0.24f, 0.70f, 2.245f), new Vector3(x + 0.24f, 0.84f, 2.30f));
                head.AddBoxMinMax(new Vector3(x - 0.20f, 0.30f, 2.28f), new Vector3(x + 0.16f, 0.38f, 2.33f));

                float tx = side * 0.62f;
                tail.AddBoxMinMax(new Vector3(tx - 0.24f, 0.70f, -2.325f), new Vector3(tx + 0.24f, 0.86f, -2.28f));
                tail.AddBoxMinMax(new Vector3(tx - 0.20f, 0.60f, -2.315f), new Vector3(tx + 0.20f, 0.70f, -2.285f));
            }

            BuildUtil.CreateMeshObject("HeadLights", parent, head.Build("DenaHeadLights"), MaterialLibrary.Headlight, false);
            var tailGo = BuildUtil.CreateMeshObject("TailLights", parent, tail.Build("DenaTailLights"), MaterialLibrary.Taillight, false);
            refs.TailLights = new[] { tailGo.GetComponent<MeshRenderer>() };
            refs.TailLightMaterial = tailGo.GetComponent<MeshRenderer>().material;

            // Turn signals: one mesh per side so each side can blink on its own.
            for (int side = -1; side <= 1; side += 2)
            {
                var blink = new MeshBuilder();
                blink.AddBoxMinMax(new Vector3(side * 0.86f - 0.06f, 0.70f, 2.255f), new Vector3(side * 0.86f + 0.06f, 0.84f, 2.305f));
                blink.AddBoxMinMax(new Vector3(side * 0.86f - 0.06f, 0.74f, -2.315f), new Vector3(side * 0.86f + 0.06f, 0.88f, -2.27f));
                var go = BuildUtil.CreateMeshObject(side < 0 ? "BlinkerLeft" : "BlinkerRight", parent,
                    blink.Build("Blinker"), MaterialLibrary.Blinker, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.material = new Material(MaterialLibrary.Blinker);
                mr.material.SetColor("_EmissionColor", Color.black);
                if (side < 0) refs.LeftIndicator = mr; else refs.RightIndicator = mr;
            }
        }

        static void BuildInterior(Transform parent, CarVisualRefs refs)
        {
            var dark = new MeshBuilder();
            var light = new MeshBuilder();
            var screen = new MeshBuilder();

            // Floor, door cards and headliner
            dark.AddBoxMinMax(new Vector3(-0.80f, 0.30f, -1.40f), new Vector3(0.80f, 0.34f, 0.90f));
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.79f;
                dark.AddBoxMinMax(new Vector3(x - 0.03f, 0.34f, -1.30f), new Vector3(x + 0.03f, 0.92f, 0.80f));
                light.AddBoxMinMax(new Vector3(x - 0.05f, 0.85f, -1.00f), new Vector3(x + 0.05f, 0.94f, 0.50f));
            }
            light.AddBoxMinMax(new Vector3(-0.76f, 1.42f, -1.40f), new Vector3(0.76f, 1.45f, 0.50f));

            // Dashboard with a driver binnacle and a centre screen
            dark.AddBoxMinMax(new Vector3(-0.80f, 0.92f, 0.72f), new Vector3(0.80f, 1.02f, 0.95f));
            dark.AddBoxMinMax(new Vector3(-0.78f, 0.95f, 0.60f), new Vector3(0.78f, 1.08f, 0.80f));
            dark.AddBoxMinMax(new Vector3(-0.80f, 0.84f, 0.45f), new Vector3(-0.30f, 1.02f, 0.75f));
            // Centre console and tunnel
            dark.AddBoxMinMax(new Vector3(-0.16f, 0.34f, -1.10f), new Vector3(0.16f, 0.62f, 0.62f));
            dark.AddBoxMinMax(new Vector3(-0.10f, 0.62f, -0.05f), new Vector3(0.10f, 0.78f, 0.30f));

            // Instrument cluster hood
            dark.AddBoxMinMax(new Vector3(-0.62f, 1.00f, 0.72f), new Vector3(-0.10f, 1.14f, 0.86f));
            screen.AddBoxMinMax(new Vector3(-0.58f, 1.015f, 0.855f), new Vector3(-0.14f, 1.115f, 0.865f));
            // Centre infotainment screen
            screen.AddBoxMinMax(new Vector3(-0.22f, 1.00f, 0.735f), new Vector3(0.22f, 1.12f, 0.745f));

            // Seats
            BuildSeat(dark, light, new Vector3(-0.36f, 0.34f, -0.30f), true);
            BuildSeat(dark, light, new Vector3(0.36f, 0.34f, -0.30f), true);
            BuildSeat(dark, light, new Vector3(-0.34f, 0.34f, -1.05f), false);
            BuildSeat(dark, light, new Vector3(0.34f, 0.34f, -1.05f), false);

            // Door armrests
            foreach (int side in new[] { -1, 1 })
                dark.AddBoxMinMax(new Vector3(side * 0.70f, 0.62f, -1.10f), new Vector3(side * 0.80f, 0.70f, 0.40f));

            BuildUtil.CreateMeshObject("InteriorDark", parent, dark.Build("DenaInterior"), MaterialLibrary.InteriorDark, false);
            BuildUtil.CreateMeshObject("InteriorLight", parent, light.Build("DenaInteriorLight"), MaterialLibrary.InteriorLight, false);
            BuildUtil.CreateMeshObject("InteriorScreen", parent, screen.Build("DenaScreens"), MaterialLibrary.Screen, false);

            // Speed needle that moves with the engine data
            var needle = new GameObject("SpeedNeedle").transform;
            needle.SetParent(parent, false);
            needle.localPosition = new Vector3(-0.36f, 1.06f, 0.872f);
            var nm = new MeshBuilder();
            nm.AddBoxMinMax(new Vector3(-0.008f, -0.002f, -0.006f), new Vector3(0.008f, 0.055f, 0.006f));
            BuildUtil.CreateMeshObject("NeedleMesh", needle, nm.Build("Needle"), MaterialLibrary.Needle, false);
            refs.SpeedNeedle = needle;

            // Steering wheel: rim, hub and three spokes, tilted like a real sedan.
            var wheelRoot = new GameObject("SteeringWheel").transform;
            wheelRoot.SetParent(parent, false);
            wheelRoot.localPosition = new Vector3(-0.36f, 1.06f, 0.60f);
            wheelRoot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            refs.SteeringWheel = wheelRoot;

            var wheelDark = new MeshBuilder();
            var wheelTrim = new MeshBuilder();
            const int seg = 20;
            const float rimRadius = 0.175f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = (float)i / seg * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / seg * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * rimRadius, Mathf.Sin(a0) * rimRadius, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * rimRadius, Mathf.Sin(a1) * rimRadius, 0f);
                Vector3 p2 = p1 + Vector3.forward * 0.04f;
                Vector3 p3 = p0 + Vector3.forward * 0.04f;
                wheelDark.AddQuad(p0, p1, p2, p3);
                wheelDark.AddQuad(p0 - Vector3.forward * 0.04f, p1 - Vector3.forward * 0.04f, p1, p0);
                wheelDark.AddQuad(p3, p2, p2 - Vector3.forward * 0.04f, p3 - Vector3.forward * 0.04f);
            }
            // hub and spokes
            wheelTrim.AddBoxMinMax(new Vector3(-0.055f, -0.05f, -0.05f), new Vector3(0.055f, 0.05f, 0.02f));
            wheelTrim.AddBoxMinMax(new Vector3(-0.17f, -0.02f, -0.03f), new Vector3(-0.05f, 0.02f, 0.01f));
            wheelTrim.AddBoxMinMax(new Vector3(0.05f, -0.02f, -0.03f), new Vector3(0.17f, 0.02f, 0.01f));
            wheelTrim.AddBoxMinMax(new Vector3(-0.02f, -0.165f, -0.03f), new Vector3(0.02f, -0.05f, 0.01f));
            BuildUtil.CreateMeshObject("WheelRim", wheelRoot, wheelDark.Build("SteeringRim"), MaterialLibrary.InteriorDark, false);
            BuildUtil.CreateMeshObject("WheelSpokes", wheelRoot, wheelTrim.Build("SteeringSpokes"), MaterialLibrary.CarChrome, false);
        }

        static void BuildSeat(MeshBuilder dark, MeshBuilder light, Vector3 basePos, bool front)
        {
            float z0 = basePos.z - 0.25f, z1 = basePos.z + 0.25f;
            dark.AddBoxMinMax(new Vector3(basePos.x - 0.26f, basePos.y, z0), new Vector3(basePos.x + 0.26f, basePos.y + 0.14f, z1));
            light.AddBoxMinMax(new Vector3(basePos.x - 0.25f, basePos.y + 0.14f, z0 + 0.02f), new Vector3(basePos.x + 0.25f, basePos.y + 0.20f, z1 - 0.02f));
            float backZ = z0 - 0.10f;
            dark.AddBoxMinMax(new Vector3(basePos.x - 0.26f, basePos.y + 0.20f, backZ - 0.12f), new Vector3(basePos.x + 0.26f, basePos.y + (front ? 0.86f : 0.78f), backZ));
            light.AddBoxMinMax(new Vector3(basePos.x - 0.24f, basePos.y + 0.30f, backZ - 0.04f), new Vector3(basePos.x + 0.24f, basePos.y + (front ? 0.82f : 0.74f), backZ + 0.02f));
            // headrest
            dark.AddBoxMinMax(new Vector3(basePos.x - 0.13f, basePos.y + (front ? 0.90f : 0.82f), backZ - 0.12f),
                               new Vector3(basePos.x + 0.13f, basePos.y + (front ? 1.12f : 1.02f), backZ + 0.02f));
        }

        static Transform[] BuildWheels(Transform parent, out Transform[] steerPivots)
        {
            var spin = new List<Transform>(4);
            var steer = new List<Transform>(2);

            var tireMesh = BuildTireMesh();
            var rimMesh = BuildRimMesh();

            for (int i = 0; i < 4; i++)
            {
                bool front = i >= 2;
                float z = front ? CarSpec.FrontAxleZ : CarSpec.RearAxleZ;
                float x = (i % 2 == 0 ? -1f : 1f) * CarSpec.AxleX;

                var pivot = new GameObject("WheelPivot_" + i).transform;
                pivot.SetParent(parent, false);
                pivot.localPosition = new Vector3(x, CarSpec.WheelRadius, z);
                var spinRoot = new GameObject("Spin_" + i).transform;
                spinRoot.SetParent(pivot, false);

                var tire = BuildUtil.CreateMeshObject("Tire_" + i, spinRoot, tireMesh, MaterialLibrary.Tire);
                tire.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                BuildUtil.CreateMeshObject("Rim_" + i, spinRoot, rimMesh, MaterialLibrary.Rim);

                spin.Add(spinRoot);
                if (front) steer.Add(pivot);
            }
            steerPivots = steer.ToArray();
            return spin.ToArray();
        }

        static Mesh BuildTireMesh()
        {
            var mb = new MeshBuilder();
            float r = CarSpec.WheelRadius;
            float hw = CarSpec.WheelWidth * 0.5f;
            // tread
            const int seg = 22;
            for (int i = 0; i < seg; i++)
            {
                float a0 = (float)i / seg * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / seg * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                Vector3 d1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                Vector3 inner0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)) * (r * 0.72f);
                Vector3 inner1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1)) * (r * 0.72f);

                mb.AddQuad(d0 - Vector3.right * hw, d1 - Vector3.right * hw, d1 + Vector3.right * hw, d0 + Vector3.right * hw, 1f);
                // sidewalls facing outwards
                mb.AddQuad(inner0 + Vector3.right * hw, inner1 + Vector3.right * hw, d1 + Vector3.right * hw, d0 + Vector3.right * hw);
                mb.AddQuad(inner1 - Vector3.right * hw, inner0 - Vector3.right * hw, d0 - Vector3.right * hw, d1 - Vector3.right * hw);
            }
            return mb.Build("Tire");
        }

        static Mesh BuildRimMesh()
        {
            var mb = new MeshBuilder();
            float r = CarSpec.WheelRadius * 0.70f;
            float hw = CarSpec.WheelWidth * 0.42f;
            // barrel and face
            mb.AddCylinder(Vector3.zero, r, hw, 20, true, true);
            // five twin spokes on the outer face
            for (int s = 0; s < 5; s++)
            {
                float a = (float)s / 5f * Mathf.PI * 2f;
                var rot = Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f);
                mb.AddBox(new Vector3(hw * 0.98f, Mathf.Cos(a) * r * 0.52f, Mathf.Sin(a) * r * 0.52f),
                          new Vector3(0.03f, r * 0.90f, 0.055f), rot);
            }
            return mb.Build("Rim");
        }

        struct Station
        {
            public readonly float Z, HalfWidth, BottomY, TopY, Corner;
            public Station(float z, float halfWidth, float bottomY, float topY, float corner)
            {
                Z = z; HalfWidth = halfWidth; BottomY = bottomY; TopY = topY; Corner = corner;
            }
        }
    }
}
