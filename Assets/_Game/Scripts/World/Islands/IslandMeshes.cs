using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Constructor de mallas low-poly con sombreado plano (vértices sin compartir) y varios submeshes.
    public sealed class FlatMeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<int>[] _triangles;

        public FlatMeshBuilder(int subMeshCount)
        {
            _triangles = new List<int>[subMeshCount];
            for (var i = 0; i < subMeshCount; i++)
            {
                _triangles[i] = new List<int>();
            }
        }

        public int TriangleCount
        {
            get
            {
                var count = 0;
                foreach (var list in _triangles)
                {
                    count += list.Count / 3;
                }
                return count;
            }
        }

        // Triángulo con la cara frontal hacia 'outward' (Unity: frontal = Cross(b - a, c - a)).
        public void Tri(int subMesh, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
            {
                var t = b;
                b = c;
                c = t;
            }
            var normal = Vector3.Cross(b - a, c - a).normalized;
            var list = _triangles[subMesh];
            list.Add(_vertices.Count); _vertices.Add(a); _normals.Add(normal);
            list.Add(_vertices.Count); _vertices.Add(b); _normals.Add(normal);
            list.Add(_vertices.Count); _vertices.Add(c); _normals.Add(normal);
        }

        // Triángulo visible por las dos caras (hojas).
        public void TwoSided(int subMesh, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            Tri(subMesh, a, b, c, n);
            Tri(subMesh, a, c, b, -n);
        }

        // Normal continua en las piezas orgánicas; las demás piezas conservan caras planas.
        public void SmoothTri(int subMesh, Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
        {
            int start = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            _normals.Add(na); _normals.Add(nb); _normals.Add(nc);
            bool forward = Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) >= 0f;
            var indices = _triangles[subMesh];
            indices.Add(start);
            indices.Add(start + (forward ? 1 : 2));
            indices.Add(start + (forward ? 2 : 1));
        }
        public void Quad(int subMesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(subMesh, a, b, c, outward);
            Tri(subMesh, a, c, d, outward);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.subMeshCount = _triangles.Length;
            for (var i = 0; i < _triangles.Length; i++)
            {
                mesh.SetTriangles(_triangles[i], i, false);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        // Para el hash y el muestreo de alturas.
        public IReadOnlyList<Vector3> Vertices => _vertices;
    }

    // Piezas de layout low-poly generadas por código (rocas, palmeras, arbustos).
    // Todas en el espacio local de la pieza, con el pivote en el suelo.
    public static class IslandMeshes
    {
        public const int PalmTrunkSubMesh = 0;
        public const int PalmLeavesSubMesh = 1;

        private static readonly Vector3[] IcoVertices = BuildIcoVertices();

        private static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        private static Vector3[] BuildIcoVertices()
        {
            var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (var i = 0; i < v.Length; i++)
            {
                v[i] = v[i].normalized;
            }
            return v;
        }

        // Icosaedro deformado (20 triángulos): base de rocas y arbustos.
        private static void AddBlob(FlatMeshBuilder builder, int subMesh, IslandRandom rng, Vector3 center,
            Vector3 size, float jitter)
        {
            var points = new Vector3[IcoVertices.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var v = IcoVertices[i] * (1f + rng.Range(-jitter, jitter));
                points[i] = center + Vector3.Scale(v, size * 0.5f);
            }
            Vector3 Normal(Vector3 v)
            {
                return new Vector3(v.x / size.x, v.y / size.y, v.z / size.z).normalized;
            }
            for (var f = 0; f < IcoFaces.Length; f += 3)
            {
                var ia = IcoFaces[f]; var ib = IcoFaces[f + 1]; var ic = IcoFaces[f + 2];
                Vector3 Mid(int i, int j)
                {
                    var v = (IcoVertices[i] + IcoVertices[j]).normalized;
                    float radius = .5f * (Vector3.Distance(points[i], center) / Vector3.Scale(IcoVertices[i], size).magnitude
                        + Vector3.Distance(points[j], center) / Vector3.Scale(IcoVertices[j], size).magnitude);
                    return center + Vector3.Scale(v, size) * radius;
                }
                var a = points[ia]; var b = points[ib]; var c = points[ic];
                var ab = Mid(ia, ib); var bc = Mid(ib, ic); var ca = Mid(ic, ia);
                void Face(Vector3 x, Vector3 y, Vector3 z)
                {
                    Vector3 N(Vector3 pt)
                    {
                        var d = pt - center;
                        return Normal(new Vector3(d.x / size.x, d.y / size.y, d.z / size.z));
                    }
                    builder.SmoothTri(subMesh, x, y, z, N(x), N(y), N(z));
                }
                Face(a, ab, ca); Face(ab, b, bc); Face(ca, bc, c); Face(ab, bc, ca);
            }
        }
        // Roca: icosaedro aplastado y deformado. 'size' = diámetro aproximado; el centro queda a 0,35 del alto.
        public static Mesh Rock(IslandRandom rng, float size, out Vector3 extents)
        {
            var builder = new FlatMeshBuilder(1);
            var dims = new Vector3(size * rng.Range(0.8f, 1.25f), size * rng.Range(0.5f, 0.85f), size * rng.Range(0.8f, 1.2f));
            AddBlob(builder, 0, rng, new Vector3(0f, dims.y * 0.35f, 0f), dims, 0.14f);
            extents = dims * 0.5f;
            return builder.ToMesh("Isla_Roca");
        }

        // Arbusto: 2-3 icosaedros solapados.
        public static Mesh Bush(IslandRandom rng, float size)
        {
            var builder = new FlatMeshBuilder(1);
            var blobs = rng.Range(2, 4);
            for (var i = 0; i < blobs; i++)
            {
                var s = size * rng.Range(0.55f, 0.85f);
                var angle = rng.Range(0f, Mathf.PI * 2f);
                var offset = i == 0 ? Vector3.zero
                    : new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * size * rng.Range(0.2f, 0.35f);
                var dims = new Vector3(s, s * rng.Range(0.7f, 0.95f), s);
                AddBlob(builder, 0, rng, offset + Vector3.up * dims.y * 0.4f, dims, 0.13f);
            }
            return builder.ToMesh("Isla_Arbusto");
        }

        // Palmera: tronco redondeado algo curvado hacia +Z (submesh 0) y corona de hojas caídas (submesh 1).
        // El tronco sube por +Y local; la inclinación la da la rotación de la pieza.
        public static Mesh Palm(IslandRandom rng, float height, out Vector3 crown)
        {
            var builder = new FlatMeshBuilder(2);
            const int Sides = 12;
            const int Segments = 7;
            var bend = height * rng.Range(0.05f, 0.14f);
            var radiusBase = rng.Range(0.2f, 0.26f);
            var radiusTop = radiusBase * 0.6f;

            Vector3 Spine(float t)
            {
                return new Vector3(0f, t * height, bend * t * t);
            }

            var rings = new Vector3[Segments + 1][];
            for (var s = 0; s <= Segments; s++)
            {
                var t = s / (float)Segments;
                var radius = Mathf.Lerp(radiusBase, radiusTop, t);
                var center = Spine(t);
                rings[s] = new Vector3[Sides];
                for (var k = 0; k < Sides; k++)
                {
                    var a = k * Mathf.PI * 2f / Sides;
                    rings[s][k] = center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
                }
            }
            for (var s = 0; s < Segments; s++)
            {
                var c0 = Spine(s / (float)Segments);
                var c1 = Spine((s + 1) / (float)Segments);
                for (var k = 0; k < Sides; k++)
                {
                    var a0 = rings[s][k];
                    var b0 = rings[s][(k + 1) % Sides];
                    var a1 = rings[s + 1][k];
                    var b1 = rings[s + 1][(k + 1) % Sides];
                    var na = (a0 - c0).normalized;
                    var nb = (b0 - c0).normalized;
                    builder.SmoothTri(PalmTrunkSubMesh, a0, b0, b1, na, nb, nb);
                    builder.SmoothTri(PalmTrunkSubMesh, a0, b1, a1, na, nb, (a1 - c1).normalized);
                }
            }
            crown = Spine(1f);
            for (var k = 0; k < Sides; k++)
            {
                builder.Tri(PalmTrunkSubMesh, crown, rings[Segments][k], rings[Segments][(k + 1) % Sides], Vector3.up);
            }

            // Hojas curvas con volumen propio
            var leaves = rng.Range(6, 9);
            var phase = rng.Range(0f, Mathf.PI * 2f);
            for (var i = 0; i < leaves; i++)
            {
                var azimuth = phase + i * Mathf.PI * 2f / leaves + rng.Range(-0.2f, 0.2f);
                var dir = new Vector3(Mathf.Sin(azimuth), 0f, Mathf.Cos(azimuth));
                var side = new Vector3(dir.z, 0f, -dir.x);
                var length = height * rng.Range(0.36f, 0.48f);
                var width = length * rng.Range(0.22f, 0.3f);
                var droop = length * rng.Range(0.45f, 0.7f);
                // Fronda carnosa de sección oval; el nervio describe un arco y cae hacia la punta.
                const int steps = 12, ribs = 8;
                var origin = crown + Vector3.up * .04f;
                Vector3 Axis(float u) => origin + dir * (length * u)
                    + Vector3.up * (length * .27f * Mathf.Sin(Mathf.PI * u) - droop * u * u)
                    + side * (.09f * length * Mathf.Sin(Mathf.PI * u) * (i % 2 == 0 ? 1 : -1));
                Vector3 Point(float u, int k, out Vector3 normal)
                {
                    float angle = 2 * Mathf.PI * k / ribs;
                    var tangent = (Axis(u + .001f) - Axis(u - .001f)).normalized;
                    var top = Vector3.Cross(tangent, side).normalized;
                    var across = Vector3.Cross(top, tangent).normalized;
                    float w = width * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * u)), .76f);
                    normal = (across * Mathf.Cos(angle) + top * (4f * Mathf.Sin(angle))).normalized;
                    return Axis(u) + w * (across * Mathf.Cos(angle) + top * (.24f * Mathf.Sin(angle)));
                }
                for (int j = 0; j < steps; j++)
                for (int k = 0; k < ribs; k++)
                {
                    float u = (float)j / steps, v = (float)(j + 1) / steps;
                    var a = Point(u, k, out var na); var b = Point(u, k + 1, out var nb);
                    var c = Point(v, k + 1, out var nc); var d = Point(v, k, out var nd);
                    if (j > 0) builder.SmoothTri(PalmLeavesSubMesh, a, b, c, na, nb, nc);
                    if (j < steps - 1) builder.SmoothTri(PalmLeavesSubMesh, a, c, d, na, nc, nd);
                }
            }
            return builder.ToMesh("Isla_Palmera");
        }
    }
}
