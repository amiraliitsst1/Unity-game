using UnityEngine;
using IranHighway.World;

namespace IranHighway.Traffic
{
    public enum TrafficKind { Sedan, Hatchback, Suv, Pickup, Truck, Bus }

    public class TrafficModel
    {
        public float Length, Width, Height, WheelRadius;
        public TrafficKind Kind;
    }

    /// <summary>
    /// Builds a low cost car, SUV, pickup, truck or bus from meshes. Each traffic car needs only
    /// five draw calls and no textures.
    /// </summary>
    public static class TrafficModelBuilder
    {
        public static TrafficModel Build(Transform root, int variant, Material paint)
        {
            var model = MakeModel(variant);
            var body = new MeshBuilder();
            var glass = new MeshBuilder();
            var trim = new MeshBuilder();
            var wheels = new MeshBuilder();
            var lightsFront = new MeshBuilder();
            var lightsRear = new MeshBuilder();

            float L = model.Length;
            float halfW = model.Width * 0.5f;
            float belt = model.Height * (model.Kind == TrafficKind.Bus || model.Kind == TrafficKind.Truck ? 0.80f : 0.63f);
            float floor = model.WheelRadius * 0.95f;

            if (model.Kind == TrafficKind.Truck || model.Kind == TrafficKind.Bus)
            {
                // big vehicles: cab plus boxy cargo body
                float cabLength = model.Kind == TrafficKind.Bus ? L : 2.6f;
                body.AddBox(new Vector3(0f, (model.Height + floor) * 0.5f, model.Kind == TrafficKind.Bus ? 0f : L * 0.5f - cabLength * 0.5f),
                            new Vector3(model.Width, model.Height - floor, cabLength));
                if (model.Kind == TrafficKind.Truck)
                {
                    body.AddBox(new Vector3(0f, (model.Height + floor) * 0.5f + 0.15f, -L * 0.5f + (L - cabLength) * 0.5f),
                                new Vector3(model.Width * 0.98f, model.Height - floor + 0.3f, L - cabLength - 0.2f));
                }
                trim.AddBoxMinMax(new Vector3(-halfW, floor - 0.12f, -L * 0.5f), new Vector3(halfW, floor + 0.06f, L * 0.5f));
                trim.AddBoxMinMax(new Vector3(-halfW - 0.02f, model.Height * 0.45f, L * 0.5f - 0.02f),
                                  new Vector3(halfW + 0.02f, model.Height * 0.75f, L * 0.5f + 0.02f));
                glass.AddBoxMinMax(new Vector3(-halfW * 0.92f, belt, L * 0.5f - 0.05f),
                                   new Vector3(halfW * 0.92f, belt + model.Height * 0.3f, L * 0.5f));
            }
            else
            {
                BuildPassengerBody(body, model, floor, belt);
                BuildPassengerCabin(body, glass, model, belt);
                trim.AddBoxMinMax(new Vector3(-halfW + 0.02f, floor * 0.6f, -L * 0.5f + 0.1f),
                                  new Vector3(halfW - 0.02f, floor + 0.14f, L * 0.5f - 0.1f));
                trim.AddBoxMinMax(new Vector3(-halfW - 0.01f, floor + 0.02f, L * 0.5f - 0.32f),
                                  new Vector3(halfW + 0.01f, floor + 0.30f, L * 0.5f + 0.01f));
                trim.AddBoxMinMax(new Vector3(-halfW - 0.01f, floor + 0.02f, -L * 0.5f - 0.01f),
                                  new Vector3(halfW + 0.01f, floor + 0.30f, -L * 0.5f + 0.32f));
            }

            // wheels: four static cylinders merged together
            float wz = model.Kind == TrafficKind.Bus ? L * 0.36f : L * 0.33f;
            float wx = halfW - model.WheelRadius * 0.22f;
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int fr in new[] { -1, 1 })
                {
                    wheels.AddCylinder(new Vector3(side * wx, model.WheelRadius, fr * wz), model.WheelRadius,
                                       model.Width * 0.075f, 12, true, true, 2f);
                }
            }

            // front and rear light strips
            lightsFront.AddBoxMinMax(new Vector3(-halfW + 0.08f, floor + 0.22f, L * 0.5f - 0.02f),
                                     new Vector3(halfW - 0.08f, floor + 0.36f, L * 0.5f + 0.03f));
            lightsRear.AddBoxMinMax(new Vector3(-halfW + 0.10f, floor + 0.30f, -L * 0.5f - 0.03f),
                                    new Vector3(halfW - 0.10f, floor + 0.44f, -L * 0.5f + 0.02f));

            BuildUtil.CreateMeshObject("Body", root, body.Build("TrafficBody"), paint);
            BuildUtil.CreateMeshObject("Glass", root, glass.Build("TrafficGlass"), MaterialLibrary.CarGlass, false);
            BuildUtil.CreateMeshObject("Trim", root, trim.Build("TrafficTrim"), MaterialLibrary.CarTrim);
            BuildUtil.CreateMeshObject("Wheels", root, wheels.Build("TrafficWheels"), MaterialLibrary.Tire);
            BuildUtil.CreateMeshObject("LightsFront", root, lightsFront.Build("TrafficLightsF"), MaterialLibrary.Headlight, false);
            BuildUtil.CreateMeshObject("LightsRear", root, lightsRear.Build("TrafficLightsR"), MaterialLibrary.Taillight, false);

            return model;
        }

        static void BuildPassengerBody(MeshBuilder body, TrafficModel m, float floor, float belt)
        {
            float L = m.Length, halfW = m.Width * 0.5f;
            // rounded lower body from five stations
            var stations = new[]
            {
                new Vector3(-L * 0.5f, halfW * 0.86f, floor + 0.06f),
                new Vector3(-L * 0.38f, halfW, floor),
                new Vector3(0f, halfW, floor),
                new Vector3(L * 0.38f, halfW, floor),
                new Vector3(L * 0.5f, halfW * 0.88f, floor + 0.06f),
            };

            for (int s = 0; s < stations.Length; s++)
            {
                Vector3 st = stations[s];
                AddBoxRing(body, st.x, st.y, st.z, belt);
            }
            StitchRings(body, stations.Length, 12, true);
        }

        static void BuildPassengerCabin(MeshBuilder body, MeshBuilder glass, TrafficModel m, float belt)
        {
            float L = m.Length, halfW = m.Width * 0.5f;
            bool hatch = m.Kind == TrafficKind.Hatchback;
            float c0 = hatch ? -L * 0.46f : -L * 0.34f;
            float c1 = m.Kind == TrafficKind.Suv ? L * 0.30f : L * 0.36f;
            float inset = halfW * (m.Kind == TrafficKind.Suv ? 0.90f : 0.86f);
            float top = m.Height;

            body.AddBoxMinMax(new Vector3(-inset, belt - 0.02f, c0), new Vector3(inset, top, c1));
            // windscreen and rear glass, sloped by using quads with different top and base z
            glass.AddQuad(new Vector3(-inset * 0.94f, top - 0.02f, c1 - 0.42f),
                          new Vector3(inset * 0.94f, top - 0.02f, c1 - 0.42f),
                          new Vector3(inset * 0.96f, belt + 0.02f, c1 + 0.02f),
                          new Vector3(-inset * 0.96f, belt + 0.02f, c1 + 0.02f));
            glass.AddQuad(new Vector3(-inset * 0.94f, top - 0.02f, c0 + 0.20f),
                          new Vector3(inset * 0.94f, top - 0.02f, c0 + 0.20f),
                          new Vector3(inset * 0.96f, belt + 0.02f, c0 - 0.04f),
                          new Vector3(-inset * 0.96f, belt + 0.02f, c0 - 0.04f));
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (inset + 0.006f);
                glass.AddQuad(new Vector3(x, belt + 0.04f, c1 - 0.40f), new Vector3(x, belt + 0.04f, c0 + 0.10f),
                              new Vector3(x, top - 0.10f, c0 + 0.10f), new Vector3(x, top - 0.10f, c1 - 0.40f));
            }
        }

        static void AddBoxRing(MeshBuilder mb, float z, float halfW, float y0, float y1)
        {
            float c = Mathf.Min(halfW * 0.28f, (y1 - y0) * 0.4f);
            var ring = LoftBuilder.RoundedRing(z, halfW, y0, y1, c, 4);
            for (int i = 0; i < ring.Length; i++)
                _ringVerts.Add(ring[i]);
        }

        static readonly System.Collections.Generic.List<Vector3> _ringVerts = new System.Collections.Generic.List<Vector3>();

        static void StitchRings(MeshBuilder mb, int ringCount, int perRing, bool caps)
        {
            if (perRing * ringCount != _ringVerts.Count) { _ringVerts.Clear(); return; }
            for (int r = 0; r < ringCount - 1; r++)
            {
                for (int i = 0; i < perRing; i++)
                {
                    int i2 = (i + 1) % perRing;
                    int a = r * perRing + i, b = r * perRing + i2;
                    int c = (r + 1) * perRing + i2, d = (r + 1) * perRing + i;
                    mb.AddQuad(_ringVerts[a], _ringVerts[b], _ringVerts[c], _ringVerts[d]);
                }
            }
            if (caps)
            {
                var centerRear = Vector3.zero;
                var centerFront = Vector3.zero;
                for (int i = 0; i < perRing; i++)
                {
                    centerRear += _ringVerts[i];
                    centerFront += _ringVerts[(ringCount - 1) * perRing + i];
                }
                centerRear /= perRing;
                centerFront /= perRing;
                for (int i = 0; i < perRing; i++)
                {
                    int i2 = (i + 1) % perRing;
                    mb.AddTriangle(centerRear, _ringVerts[i2], _ringVerts[i], new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one);
                    int baseIdx = (ringCount - 1) * perRing;
                    mb.AddTriangle(centerFront, _ringVerts[baseIdx + i], _ringVerts[baseIdx + i2], new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one);
                }
            }
            _ringVerts.Clear();
        }

        static TrafficModel MakeModel(int variant)
        {
            switch (variant % 8)
            {
                case 0: return new TrafficModel { Kind = TrafficKind.Sedan, Length = 4.60f, Width = 1.82f, Height = 1.45f, WheelRadius = 0.32f };
                case 1: return new TrafficModel { Kind = TrafficKind.Sedan, Length = 4.40f, Width = 1.78f, Height = 1.42f, WheelRadius = 0.31f };
                case 2: return new TrafficModel { Kind = TrafficKind.Hatchback, Length = 3.95f, Width = 1.74f, Height = 1.48f, WheelRadius = 0.30f };
                case 3: return new TrafficModel { Kind = TrafficKind.Suv, Length = 4.72f, Width = 1.88f, Height = 1.74f, WheelRadius = 0.36f };
                case 4: return new TrafficModel { Kind = TrafficKind.Pickup, Length = 5.20f, Width = 1.90f, Height = 1.78f, WheelRadius = 0.37f };
                case 5: return new TrafficModel { Kind = TrafficKind.Sedan, Length = 4.75f, Width = 1.84f, Height = 1.46f, WheelRadius = 0.32f };
                case 6: return new TrafficModel { Kind = TrafficKind.Truck, Length = 8.40f, Width = 2.38f, Height = 3.20f, WheelRadius = 0.45f };
                default: return new TrafficModel { Kind = TrafficKind.Bus, Length = 10.40f, Width = 2.48f, Height = 3.10f, WheelRadius = 0.46f };
            }
        }
    }
}
