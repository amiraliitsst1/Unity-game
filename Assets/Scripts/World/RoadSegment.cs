using UnityEngine;
using IranHighway.Core;

namespace IranHighway.World
{
    /// <summary>
    /// One 60 m piece of highway: asphalt, markings, guardrails, shoulders, trees, poles and
    /// signs. The pieces are built once and then recycled, so the player never sees the end.
    /// </summary>
    public class RoadSegment
    {
        public GameObject Root { get; private set; }
        public float StartZ { get; private set; }
        public float EndZ => StartZ + RoadLayout.SegmentLength;
        public int Index { get; private set; }

        Transform _transform;

        public RoadSegment(Transform parent, float startZ, int index, System.Random rng, QualityPreset quality)
        {
            Index = index;
            Root = new GameObject("RoadSegment_" + index);
            _transform = Root.transform;
            _transform.SetParent(parent, false);
            StartZ = startZ;
            _transform.position = new Vector3(0f, 0f, startZ);
            Build(rng, quality);
        }

        public void SetStartZ(float z)
        {
            StartZ = z;
            _transform.position = new Vector3(0f, 0f, z);
        }

        public void SetActive(bool active)
        {
            Root.SetActive(active);
        }

        void Build(System.Random rng, QualityPreset quality)
        {
            float L = RoadLayout.SegmentLength;
            float hw = RoadLayout.RoadHalfWidth;

            // --- asphalt surface -------------------------------------------------------------
            var asphalt = new MeshBuilder();
            asphalt.AddQuad(new Vector3(-hw, 0f, 0f), new Vector3(hw, 0f, 0f),
                            new Vector3(hw, 0f, L), new Vector3(-hw, 0f, L),
                            new Vector2(0f, 0f), new Vector2(hw * 0.5f, 0f),
                            new Vector2(hw * 0.5f, L * 0.5f), new Vector2(0f, L * 0.5f));
            BuildUtil.CreateMeshObject("Asphalt", _transform, asphalt.Build("AsphaltMesh"), MaterialLibrary.Asphalt, false);

            // --- shoulders -------------------------------------------------------------------
            var shoulder = new MeshBuilder();
            foreach (int side in new[] { -1, 1 })
            {
                float x0 = side * hw;
                float x1 = side * (hw + RoadLayout.ShoulderWidth);
                shoulder.AddQuad(new Vector3(x0, -0.012f, 0f), new Vector3(x1, -0.02f, 0f),
                                 new Vector3(x1, -0.02f, L), new Vector3(x0, -0.012f, L), 0.35f);
            }
            BuildUtil.CreateMeshObject("Shoulders", _transform, shoulder.Build("ShoulderMesh"), MaterialLibrary.AsphaltShoulder, false);

            // --- markings -------------------------------------------------------------------
            var lines = new MeshBuilder();
            float y = 0.014f;
            // solid edge lines
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * RoadLayout.EdgeLineOffset;
                lines.AddQuad(new Vector3(x - 0.1f, y, 0f), new Vector3(x + 0.1f, y, 0f),
                              new Vector3(x + 0.1f, y, L), new Vector3(x - 0.1f, y, L));
            }
            // dashed lane dividers: 6 m dash, 9 m gap
            const float dash = 6f, period = 15f;
            for (int lane = 1; lane < RoadLayout.LaneCount; lane++)
            {
                float x = RoadLayout.LaneCenterX(lane) - RoadLayout.LaneWidth * 0.5f;
                for (float z = 2f; z < L; z += period)
                {
                    lines.AddQuad(new Vector3(x - 0.075f, y, z), new Vector3(x + 0.075f, y, z),
                                  new Vector3(x + 0.075f, y, Mathf.Min(L, z + dash)), new Vector3(x - 0.075f, y, Mathf.Min(L, z + dash)));
                }
            }
            BuildUtil.CreateMeshObject("Markings", _transform, lines.Build("MarkingMesh"), MaterialLibrary.LaneWhite, false);

            // --- guardrails, posts, light poles (one metal mesh) -----------------------------
            var metal = new MeshBuilder();
            var glow = new MeshBuilder();
            float railX = RoadLayout.GuardRailOffset;
            float railTop = 0.82f, railBottom = 0.52f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * railX;
                // continuous W-beam approximated by two stacked strips
                metal.AddBoxMinMax(new Vector3(x - 0.055f, railBottom, 0f), new Vector3(x + 0.055f, railBottom + 0.14f, L));
                metal.AddBoxMinMax(new Vector3(x - 0.055f, railBottom + 0.16f, 0f), new Vector3(x + 0.055f, railTop, L));
                // posts every 4 m
                for (float z = 1f; z < L; z += 4f)
                {
                    metal.AddBoxMinMax(new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, railTop, z + 0.06f));
                }
            }

            // light poles every 30 m, alternating sides
            for (float z = 10f; z < L; z += 30f)
            {
                int side = ((int)((z + StartZ) / 30f) % 2 == 0) ? -1 : 1;
                float px = side * (RoadLayout.GuardRailOffset + 1.2f);
                metal.AddCylinder(new Vector3(px, 5.2f, z), 0.11f, 5.2f, 7, false, false);
                metal.AddCylinder(new Vector3(px, 10.35f, z), 0.16f, 0.28f, 7, false, false);
                // arm reaching over the road
                float armEnd = px - side * 2.6f;
                metal.AddBoxMinMax(new Vector3(Mathf.Min(px, armEnd), 10.3f, z - 0.07f),
                                   new Vector3(Mathf.Max(px, armEnd), 10.45f, z + 0.07f));
                glow.AddBoxMinMax(new Vector3(armEnd - 0.35f, 10.16f, z - 0.16f),
                                  new Vector3(armEnd + 0.35f, 10.28f, z + 0.16f));
            }
            BuildUtil.CreateMeshObject("Metal", _transform, metal.Build("MetalMesh"), MaterialLibrary.Metal, QualityProfile.RealTimeShadows(quality));
            BuildUtil.CreateMeshObject("Lamps", _transform, glow.Build("GlowMesh"), MaterialLibrary.LampGlow, false);

            // --- ground on both sides --------------------------------------------------------
            var ground = new MeshBuilder();
            float groundOuter = 190f;
            foreach (int side in new[] { -1, 1 })
            {
                float x0 = side * (hw + RoadLayout.ShoulderWidth);
                float x1 = side * groundOuter;
                ground.AddQuad(new Vector3(x0, -0.06f, -2f), new Vector3(x1, -0.06f, -2f),
                               new Vector3(x1, -0.06f, L + 2f), new Vector3(x0, -0.06f, L + 2f), 0.05f);
            }
            BuildUtil.CreateMeshObject("Ground", _transform, ground.Build("GroundMesh"), MaterialLibrary.Ground, false);

            // --- vegetation ----------------------------------------------------------------
            var bark = new MeshBuilder();
            var leaves = new MeshBuilder();
            float density = QualityProfile.TreeDensity(quality);
            int treeCount = Mathf.RoundToInt(14f * density);
            for (int i = 0; i < treeCount; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float x = side * (12f + (float)rng.NextDouble() * 62f);
                float z = (float)rng.NextDouble() * L;
                float scale = 0.75f + (float)rng.NextDouble() * 0.7f;
                AddTree(bark, leaves, new Vector3(x, -0.05f, z), scale, rng.Next(3));
            }
            // low bushes and rocks close to the road
            int bushCount = Mathf.RoundToInt(10f * density);
            for (int i = 0; i < bushCount; i++)
            {
                int side = rng.Next(2) == 0 ? -1 : 1;
                float x = side * (10.6f + (float)rng.NextDouble() * 5f);
                float z = (float)rng.NextDouble() * L;
                float r = 0.3f + (float)rng.NextDouble() * 0.45f;
                leaves.AddCylinder(new Vector3(x, r * 0.6f - 0.05f, z), r, r * 0.8f, 6, false, true);
            }
            BuildUtil.CreateMeshObject("TreeBark", _transform, bark.Build("BarkMesh"), MaterialLibrary.Bark, QualityProfile.CastTreeShadows(quality));
            BuildUtil.CreateMeshObject("Foliage", _transform, leaves.Build("LeafMesh"), MaterialLibrary.Leaves, QualityProfile.CastTreeShadows(quality));

            // --- occasional road sign ------------------------------------------------------
            if (rng.Next(3) == 0)
            {
                var signPosts = new MeshBuilder();
                var signFace = new MeshBuilder();
                float z = 12f + (float)rng.NextDouble() * (L - 30f);
                float x = (RoadLayout.GuardRailOffset + 3.4f) * (rng.Next(2) == 0 ? 1f : -1f);
                float y0 = 0f, top = 4.2f;
                signPosts.AddBoxMinMax(new Vector3(x - 0.09f, y0, z - 0.09f), new Vector3(x + 0.09f, top, z + 0.09f));
                signPosts.AddBoxMinMax(new Vector3(x - 0.09f, y0, z + 3.9f), new Vector3(x + 0.09f, top, z + 4.08f));
                signFace.AddBoxMinMax(new Vector3(x - 0.05f, top - 1.5f, z - 0.05f), new Vector3(x + 0.05f, top, z + 4.1f));
                BuildUtil.CreateMeshObject("SignPosts", _transform, signPosts.Build("SignPostMesh"), MaterialLibrary.Metal, false);
                BuildUtil.CreateMeshObject("SignFace", _transform, signFace.Build("SignFaceMesh"), MaterialLibrary.SignGreen, false);
            }
        }

        static void AddTree(MeshBuilder bark, MeshBuilder leaves, Vector3 pos, float scale, int kind)
        {
            float trunkHeight = (kind == 2 ? 1.6f : 2.1f) * scale;
            bark.AddCylinder(pos + Vector3.up * (trunkHeight * 0.5f), 0.13f * scale, trunkHeight * 0.5f, 6, false, true);

            if (kind == 0)
            {
                // broad leafy crown: three stacked spheres made from capped cylinders
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 0.9f * scale), 1.35f * scale, 0.85f * scale, 8, false, true);
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 2.0f * scale), 1.0f * scale, 0.7f * scale, 8, false, true);
            }
            else if (kind == 1)
            {
                // cypress shape, very common along Iranian highways
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 1.1f * scale), 1.05f * scale, 0.9f * scale, 7, false, true);
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 2.4f * scale), 0.65f * scale, 0.8f * scale, 7, false, true);
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 3.4f * scale), 0.28f * scale, 0.45f * scale, 6, false, true);
            }
            else
            {
                leaves.AddCylinder(pos + Vector3.up * (trunkHeight + 0.6f * scale), 1.15f * scale, 0.55f * scale, 7, false, true);
            }
        }
    }
}
