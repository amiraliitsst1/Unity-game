using System.Collections.Generic;
using UnityEngine;

namespace IranHighway.World
{
    /// <summary>
    /// Builds flat-shaded meshes from simple primitives. Every quad adds its own vertices so
    /// edges stay crisp, and all geometry is merged into one mesh to keep draw calls low.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> _verts = new List<Vector3>(1024);
        readonly List<Vector3> _normals = new List<Vector3>(1024);
        readonly List<Vector2> _uvs = new List<Vector2>(1024);
        readonly List<int> _tris = new List<int>(2048);

        public int VertexCount => _verts.Count;

        public void Clear()
        {
            _verts.Clear();
            _normals.Clear();
            _uvs.Clear();
            _tris.Clear();
        }

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _normals.Add(n); _normals.Add(n); _normals.Add(n);
            _uvs.Add(ua); _uvs.Add(ub); _uvs.Add(uc);
            _tris.Add(i); _tris.Add(i + 1); _tris.Add(i + 2);
        }

        /// <summary>Quad with automatic UVs scaled by world size (useful for tiling textures).</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uvScale = 1f)
        {
            float w = Vector3.Distance(a, b) * uvScale;
            float h = Vector3.Distance(b, c) * uvScale;
            AddQuad(a, b, c, d, new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h));
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
            _normals.Add(n); _normals.Add(n); _normals.Add(n); _normals.Add(n);
            _uvs.Add(ua); _uvs.Add(ub); _uvs.Add(uc); _uvs.Add(ud);
            _tris.Add(i); _tris.Add(i + 1); _tris.Add(i + 2);
            _tris.Add(i); _tris.Add(i + 2); _tris.Add(i + 3);
        }

        /// <summary>Adds a quad and its mirrored twin across the X axis (left / right symmetry).</summary>
        public void AddQuadMirrored(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddQuad(a, b, c, d);
            AddQuad(MirrorX(a), MirrorX(d), MirrorX(c), MirrorX(b));
        }

        static Vector3 MirrorX(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        public void AddBox(Vector3 center, Vector3 size)
        {
            AddBox(center, size, Quaternion.identity);
        }

        public void AddBox(Vector3 center, Vector3 size, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + rot * new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + rot * new Vector3(h.x, -h.y, -h.z);
            Vector3 p110 = center + rot * new Vector3(h.x, h.y, -h.z);
            Vector3 p010 = center + rot * new Vector3(-h.x, h.y, -h.z);
            Vector3 p001 = center + rot * new Vector3(-h.x, -h.y, h.z);
            Vector3 p101 = center + rot * new Vector3(h.x, -h.y, h.z);
            Vector3 p111 = center + rot * new Vector3(h.x, h.y, h.z);
            Vector3 p011 = center + rot * new Vector3(-h.x, h.y, h.z);

            AddQuad(p001, p101, p111, p011);   // +Z
            AddQuad(p100, p000, p010, p110);   // -Z
            AddQuad(p101, p100, p110, p111);   // +X
            AddQuad(p000, p001, p011, p010);   // -X
            AddQuad(p011, p111, p110, p010);   // +Y
            AddQuad(p000, p100, p101, p001);   // -Y
        }

        /// <summary>Box between two corner points, useful for rails, posts and beams.</summary>
        public void AddBoxMinMax(Vector3 min, Vector3 max)
        {
            AddBox((min + max) * 0.5f, max - min);
        }

        public void AddCylinder(Vector3 center, float radius, float halfLength, int segments, bool alongX = true, bool caps = true, float uvScale = 1f)
        {
            Vector3 axis = alongX ? Vector3.right : Vector3.up;
            Vector3 up = alongX ? Vector3.up : Vector3.forward;
            Vector3 side = alongX ? Vector3.forward : Vector3.right;

            for (int i = 0; i < segments; i++)
            {
                float t0 = (float)i / segments * Mathf.PI * 2f;
                float t1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                Vector3 d0 = up * Mathf.Cos(t0) + side * Mathf.Sin(t0);
                Vector3 d1 = up * Mathf.Cos(t1) + side * Mathf.Sin(t1);
                Vector3 a = center + d0 * radius - axis * halfLength;
                Vector3 b = center + d1 * radius - axis * halfLength;
                Vector3 c = center + d1 * radius + axis * halfLength;
                Vector3 d = center + d0 * radius + axis * halfLength;

                Vector2 ua = new Vector2(t0 / (Mathf.PI * 2f) * uvScale, 0f);
                Vector2 ub = new Vector2(t1 / (Mathf.PI * 2f) * uvScale, 0f);
                Vector2 uc = new Vector2(t1 / (Mathf.PI * 2f) * uvScale, uvScale);
                Vector2 ud = new Vector2(t0 / (Mathf.PI * 2f) * uvScale, uvScale);
                AddQuad(a, b, c, d, ua, ub, uc, ud);
            }

            if (!caps) return;
            Vector3 centerA = center - axis * halfLength;
            Vector3 centerB = center + axis * halfLength;
            for (int i = 0; i < segments; i++)
            {
                float t0 = (float)i / segments * Mathf.PI * 2f;
                float t1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                Vector3 d0 = centerA + (up * Mathf.Cos(t0) + side * Mathf.Sin(t0)) * radius;
                Vector3 d1 = centerA + (up * Mathf.Cos(t1) + side * Mathf.Sin(t1)) * radius;
                AddTriangle(centerA, d1, d0, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1, 0));

                Vector3 e0 = centerB + (up * Mathf.Cos(t0) + side * Mathf.Sin(t0)) * radius;
                Vector3 e1 = centerB + (up * Mathf.Cos(t1) + side * Mathf.Sin(t1)) * radius;
                AddTriangle(centerB, e0, e1, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1, 0));
            }
        }

        /// <summary>Vertical triangle used for tree crowns and distant mountains.</summary>
        public void AddQuadBillboard(Vector3 baseCenter, float width, float height, Vector3 offsetDir)
        {
            Vector3 half = offsetDir.normalized * (width * 0.5f);
            AddQuad(baseCenter - half, baseCenter + half, baseCenter + half + Vector3.up * height,
                baseCenter - half + Vector3.up * height);
        }

        public Mesh Build(string name, bool tangents = false)
        {
            var mesh = new Mesh { name = name };
            if (_verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            if (tangents) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// Smooth-shaded loft of cross sections. Used for car bodies so the shell reads like a real
    /// pressed metal panel instead of a stack of boxes.
    /// </summary>
    public class LoftBuilder
    {
        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _tris = new List<int>();
        readonly List<int> _ringStarts = new List<int>();

        public void AddRing(Vector3[] points)
        {
            _ringStarts.Add(_verts.Count);
            for (int i = 0; i < points.Length; i++)
            {
                _verts.Add(points[i]);
                _uvs.Add(new Vector2((float)i / points.Length, 0f));
            }
        }

        /// <summary>Builds a rounded rectangular ring in the XY plane at a given Z station.</summary>
        public static Vector3[] RoundedRing(float z, float halfWidth, float bottomY, float topY, float corner, int perCorner = 3)
        {
            var pts = new List<Vector3>(perCorner * 4 + 4);
            float h = topY - bottomY;
            float r = Mathf.Min(corner, Mathf.Min(halfWidth, h * 0.5f));
            corner = r;

            // counter-clockwise seen from +Z: bottom-right, top-right, top-left, bottom-left
            AddCorner(pts, z, halfWidth - corner, bottomY + corner, corner, perCorner, -Mathf.PI * 0.5f);
            AddCorner(pts, z, halfWidth - corner, topY - corner, corner, perCorner, 0f);
            AddCorner(pts, z, -(halfWidth - corner), topY - corner, corner, perCorner, Mathf.PI * 0.5f);
            AddCorner(pts, z, -(halfWidth - corner), bottomY + corner, corner, perCorner, Mathf.PI);
            return pts.ToArray();
        }

        static void AddCorner(List<Vector3> pts, float z, float cx, float cy, float r, int steps, float startAngle)
        {
            steps = Mathf.Max(2, steps);
            for (int i = 0; i < steps; i++)
            {
                float a = startAngle + (Mathf.PI * 0.5f) * ((float)i / steps);
                pts.Add(new Vector3(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z));
            }
        }

        public void Stitch()
        {
            if (_ringStarts.Count < 2) return;
            int perRing = _ringStarts.Count > 1 ? _ringStarts[1] - _ringStarts[0] : 0;
            for (int r = 0; r < _ringStarts.Count - 1; r++)
            {
                int a0 = _ringStarts[r];
                int b0 = _ringStarts[r + 1];
                for (int i = 0; i < perRing; i++)
                {
                    int i2 = (i + 1) % perRing;
                    int a = a0 + i, b = a0 + i2, c = b0 + i2, d = b0 + i;
                    _tris.Add(a); _tris.Add(b); _tris.Add(c);
                    _tris.Add(a); _tris.Add(c); _tris.Add(d);
                }
            }
        }

        public void Cap(int ringIndex, bool reverse)
        {
            int ring = _ringStarts[ringIndex];
            int perRing = ringIndex + 1 < _ringStarts.Count ? _ringStarts[ringIndex + 1] - ring : _verts.Count - ring;
            Vector3 center = Vector3.zero;
            for (int i = 0; i < perRing; i++) center += _verts[ring + i];
            center /= perRing;
            int ci = _verts.Count;
            _verts.Add(center);
            _uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < perRing; i++)
            {
                int i2 = (i + 1) % perRing;
                if (reverse)
                {
                    _tris.Add(ci); _tris.Add(ring + i2); _tris.Add(ring + i);
                }
                else
                {
                    _tris.Add(ci); _tris.Add(ring + i); _tris.Add(ring + i2);
                }
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_verts);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Helpers shared by world and vehicle builders.</summary>
    public static class BuildUtil
    {
        public static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(t.GetChild(i).gameObject);
                else Object.DestroyImmediate(t.GetChild(i).gameObject);
            }
        }
    }
}
