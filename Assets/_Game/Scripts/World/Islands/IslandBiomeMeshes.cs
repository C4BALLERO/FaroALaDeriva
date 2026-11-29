using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Piezas low-poly de los biomas de la Zona 2 (F4-04): ruinas de ciudad y cementerio de barcos.
    // Mismo estilo que IslandMeshes (sombreado plano, sin texturas), pivote en el suelo, espacio local de la pieza.
    // Todo sale del IslandRandom de la isla: mismas tiradas = misma malla en todas las instancias.
    public static class IslandBiomeMeshes
    {
        private const float Sink = 0.35f; // lo que se entierra cada pieza: no flota en las pendientes

        // ---------- Primitivas ----------

        // Caja orientada (sin cara inferior si bottom = false).
        private static void AddBox(FlatMeshBuilder builder, int sub, Vector3 center, Vector3 size, Quaternion rotation,
            bool bottom = false)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            builder.Quad(sub, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), rotation * Vector3.right);
            builder.Quad(sub, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), rotation * Vector3.left);
            builder.Quad(sub, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), rotation * Vector3.up);
            builder.Quad(sub, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), rotation * Vector3.forward);
            builder.Quad(sub, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), rotation * Vector3.back);
            if (bottom)
            {
                builder.Quad(sub, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), rotation * Vector3.down);
            }
        }

        // Prisma de 'sides' caras entre a y b (radios ra y rb), con tapas opcionales.
        private static void AddPrism(FlatMeshBuilder builder, int sub, Vector3 a, Vector3 b, float ra, float rb,
            int sides, float phase, bool capA, bool capB)
        {
            var axis = b - a;
            if (axis.sqrMagnitude < 1e-8f)
            {
                return;
            }
            var dir = axis.normalized;
            var side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            var up = Vector3.Cross(side, dir);
            var ringA = new Vector3[sides];
            var ringB = new Vector3[sides];
            for (var k = 0; k < sides; k++)
            {
                var t = phase + k * Mathf.PI * 2f / sides;
                var offset = side * Mathf.Cos(t) + up * Mathf.Sin(t);
                ringA[k] = a + offset * ra;
                ringB[k] = b + offset * rb;
            }
            var mid = (a + b) * 0.5f;
            for (var k = 0; k < sides; k++)
            {
                var n = (k + 1) % sides;
                var faceCenter = (ringA[k] + ringA[n] + ringB[k] + ringB[n]) * 0.25f;
                var outward = faceCenter - (mid + dir * Vector3.Dot(faceCenter - mid, dir));
                builder.Quad(sub, ringA[k], ringA[n], ringB[n], ringB[k], outward);
                if (capA) builder.Tri(sub, a, ringA[n], ringA[k], -dir);
                if (capB) builder.Tri(sub, b, ringB[k], ringB[n], dir);
            }
        }

        // ---------- Ruinas de ciudad ----------

        // Muro de ladrillo roto a lo largo de +X (centrado): tramos de distinta altura, alguno caído, y ladrillos
        // sueltos al pie. 'extents' = medio tamaño de la huella (x, z) para separarlo de otras piezas.
        public static Mesh RuinWall(IslandRandom rng, float length, float height, float thickness, out Vector2 extents)
        {
            var builder = new FlatMeshBuilder(1);
            var segments = rng.Range(3, 6);
            var width = length / segments;
            var gap = rng.Range(0, segments); // un tramo derrumbado (se queda en un tocón bajo)
            for (var i = 0; i < segments; i++)
            {
                var h = i == gap ? height * rng.Range(0.12f, 0.25f) : height * rng.Range(0.45f, 1f);
                var x = -length * 0.5f + (i + 0.5f) * width;
                var lean = Quaternion.Euler(0f, 0f, rng.Range(-3f, 3f));
                AddBox(builder, 0, new Vector3(x, (h - Sink) * 0.5f, 0f), new Vector3(width * 0.97f, h + Sink, thickness), lean);
            }
            var bricks = rng.Range(2, 5);
            for (var i = 0; i < bricks; i++)
            {
                var p = new Vector3(rng.Range(-length * 0.5f, length * 0.5f), 0.05f,
                    (rng.Chance(0.5f) ? 1f : -1f) * rng.Range(thickness, thickness + 0.8f));
                var size = new Vector3(rng.Range(0.25f, 0.45f), rng.Range(0.12f, 0.2f), rng.Range(0.15f, 0.3f));
                AddBox(builder, 0, p, size, Quaternion.Euler(rng.Range(-15f, 15f), rng.Range(0f, 360f), rng.Range(-15f, 15f)));
            }
            extents = new Vector2(length * 0.5f, thickness * 0.5f + 0.9f);
            return builder.ToMesh("Isla_Muro");
        }

        // Columna de piedra en pie: plinto, fuste octogonal y remate roto (tambor caído encima o capitel).
        public static Mesh Column(IslandRandom rng, float height, float radius)
        {
            var builder = new FlatMeshBuilder(1);
            var plinth = radius * 1.35f;
            AddBox(builder, 0, new Vector3(0f, 0.15f - Sink * 0.5f, 0f), new Vector3(plinth * 2f, 0.3f + Sink, plinth * 2f),
                Quaternion.identity);
            var phase = rng.Range(0f, 1f);
            AddPrism(builder, 0, new Vector3(0f, 0.3f, 0f), new Vector3(0f, height, 0f), radius, radius * 0.92f, 8, phase, false, true);
            if (rng.Chance(0.45f))
            {
                AddBox(builder, 0, new Vector3(0f, height + 0.12f, 0f), new Vector3(radius * 2.5f, 0.24f, radius * 2.5f),
                    Quaternion.Euler(0f, rng.Range(0f, 90f), 0f), true);
            }
            else
            {
                // Tambor roto inclinado sobre el fuste
                var tilt = Quaternion.Euler(rng.Range(8f, 18f), rng.Range(0f, 360f), 0f);
                var top = new Vector3(0f, height, 0f);
                AddPrism(builder, 0, top, top + tilt * Vector3.up * radius * rng.Range(0.8f, 1.4f), radius * 0.9f, radius * 0.85f,
                    8, phase, true, true);
            }
            return builder.ToMesh("Isla_Columna");
        }

        // Columna caída: 2-3 tambores tumbados a lo largo de +Z, algo separados. Centro en el suelo.
        public static Mesh FallenColumn(IslandRandom rng, float length, float radius, out Vector2 extents)
        {
            var builder = new FlatMeshBuilder(1);
            var drums = rng.Range(2, 4);
            var drumLength = length / drums;
            var z = -length * 0.5f;
            var phase = rng.Range(0f, 1f);
            for (var i = 0; i < drums; i++)
            {
                var offset = new Vector3(rng.Range(-0.15f, 0.15f), 0f, 0f);
                var a = new Vector3(0f, radius * 0.85f, z) + offset;
                var b = new Vector3(rng.Range(-0.12f, 0.12f), radius * 0.85f, z + drumLength * 0.92f) + offset;
                AddPrism(builder, 0, a, b, radius, radius, 8, phase + i * 0.2f, true, true);
                z += drumLength + rng.Range(0.05f, 0.25f);
            }
            extents = new Vector2(radius + 0.3f, length * 0.5f + 0.3f);
            return builder.ToMesh("Isla_ColumnaCaida");
        }

        // Losas del suelo de la ciudad: 3-6 placas finas algo levantadas.
        public static Mesh Slabs(IslandRandom rng, float area)
        {
            var builder = new FlatMeshBuilder(1);
            var count = rng.Range(3, 7);
            for (var i = 0; i < count; i++)
            {
                var size = new Vector3(rng.Range(0.6f, 1.1f), rng.Range(0.12f, 0.2f), rng.Range(0.5f, 1f));
                var p = new Vector3(rng.Range(-area, area), 0.02f, rng.Range(-area, area));
                AddBox(builder, 0, p, size, Quaternion.Euler(rng.Range(-7f, 7f), rng.Range(0f, 360f), rng.Range(-7f, 7f)));
            }
            return builder.ToMesh("Isla_Losas");
        }

        // ---------- Cementerio de barcos ----------

        // Casco roto a lo largo de +Z: solo la mitad de proa o de popa, con tablones que faltan. Se ve por las dos
        // caras (submesh 0 madera) y tiene quilla (submesh 0). Pivote en la quilla.
        public static Mesh Hull(IslandRandom rng, float length, float width, float height, out Vector2 extents)
        {
            var builder = new FlatMeshBuilder(1);
            const int Stations = 6;
            const int Bands = 4;
            var bow = rng.Chance(0.5f);
            var z0 = bow ? -length * 0.15f : -length * 0.5f;
            var z1 = bow ? length * 0.5f : length * 0.15f;
            var pts = new Vector3[Stations + 1, Bands + 1];
            for (var s = 0; s <= Stations; s++)
            {
                var z = Mathf.Lerp(z0, z1, s / (float)Stations);
                var u = 2f * z / length; // -1 popa, 1 proa
                var halfWidth = width * 0.5f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - u * u * 0.85f));
                var depth = height * (1f - 0.35f * u * u);
                var broken = s == (bow ? 0 : Stations) ? rng.Range(0.55f, 0.85f) : 1f; // borde roto más bajo
                for (var k = 0; k <= Bands; k++)
                {
                    var theta = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, k / (float)Bands);
                    var y = height - Mathf.Cos(theta) * depth;
                    if (Mathf.Abs(k - Bands * 0.5f) > 1f) y = Mathf.Min(y, height * broken);
                    pts[s, k] = new Vector3(Mathf.Sin(theta) * halfWidth, y, z);
                }
            }
            for (var s = 0; s < Stations; s++)
            {
                for (var k = 0; k < Bands; k++)
                {
                    var keel = k == Bands / 2 - 1 || k == Bands / 2;
                    if (!keel && rng.Chance(0.12f))
                    {
                        continue; // tablón perdido
                    }
                    var a = pts[s, k];
                    var b = pts[s + 1, k];
                    var c = pts[s + 1, k + 1];
                    var d = pts[s, k + 1];
                    builder.TwoSided(0, a, b, c);
                    builder.TwoSided(0, a, c, d);
                }
            }
            // Quilla
            var keelLength = z1 - z0;
            AddBox(builder, 0, new Vector3(0f, height - (height * 0.98f) - 0.05f, (z0 + z1) * 0.5f),
                new Vector3(0.22f, 0.25f, keelLength + 0.3f), Quaternion.identity);
            extents = new Vector2(width * 0.5f + 0.2f, keelLength * 0.5f + 0.3f);
            return builder.ToMesh("Isla_Casco");
        }

        // Mástil con verga (submesh 0). Sube por +Y; la inclinación la da la rotación de la pieza.
        public static Mesh Mast(IslandRandom rng, float height)
        {
            var builder = new FlatMeshBuilder(1);
            var radius = rng.Range(0.11f, 0.16f);
            var broken = rng.Chance(0.4f) ? rng.Range(0.6f, 0.85f) : 1f;
            AddPrism(builder, 0, new Vector3(0f, -Sink, 0f), new Vector3(0f, height * broken, 0f), radius, radius * 0.7f, 6,
                rng.Range(0f, 1f), false, true);
            if (broken > 0.9f || rng.Chance(0.5f))
            {
                var y = height * broken * rng.Range(0.6f, 0.8f);
                var half = height * rng.Range(0.18f, 0.28f);
                var yard = Quaternion.Euler(0f, rng.Range(-20f, 20f), rng.Range(-12f, 12f));
                AddPrism(builder, 0, new Vector3(0f, y, 0f) + yard * Vector3.left * half,
                    new Vector3(0f, y, 0f) + yard * Vector3.right * half, radius * 0.55f, radius * 0.45f, 5, 0f, true, true);
            }
            return builder.ToMesh("Isla_Mastil");
        }

        // Costillar de un barco: quilla a lo largo de +Z y 4-6 cuadernas en U, alguna rota.
        public static Mesh Ribs(IslandRandom rng, float length, float width, float height, out Vector2 extents)
        {
            var builder = new FlatMeshBuilder(1);
            AddBox(builder, 0, new Vector3(0f, 0.06f, 0f), new Vector3(0.24f, 0.28f, length), Quaternion.identity);
            var ribs = rng.Range(4, 7);
            for (var r = 0; r < ribs; r++)
            {
                var z = Mathf.Lerp(-length * 0.42f, length * 0.42f, r / (float)Mathf.Max(1, ribs - 1));
                var u = 2f * z / length;
                var halfWidth = width * 0.5f * Mathf.Sqrt(Mathf.Max(0.1f, 1f - u * u * 0.8f));
                var top = height * (1f - 0.25f * u * u);
                var cutLeft = rng.Chance(0.3f) ? rng.Range(1, 3) : 0; // cuaderna rota por un lado
                const int Steps = 4;
                Vector3 Point(int k)
                {
                    var theta = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, k / (float)Steps);
                    return new Vector3(Mathf.Sin(theta) * halfWidth, top - Mathf.Cos(theta) * top + 0.1f, z);
                }
                for (var k = cutLeft; k < Steps; k++)
                {
                    AddPrism(builder, 0, Point(k), Point(k + 1), 0.08f, 0.08f, 4, 0.785f, k == cutLeft, k == Steps - 1);
                }
            }
            extents = new Vector2(width * 0.5f + 0.2f, length * 0.5f + 0.2f);
            return builder.ToMesh("Isla_Costillar");
        }

        // Cañón tumbado a lo largo de +Z (submesh 0 metal oxidado). Pivote en el suelo.
        public static Mesh Cannon(IslandRandom rng, float length, float radius)
        {
            var builder = new FlatMeshBuilder(1);
            var y = radius * 0.85f;
            var phase = rng.Range(0f, 1f);
            var tilt = new Vector3(0f, rng.Range(-0.1f, 0.15f), 0f);
            AddPrism(builder, 0, new Vector3(0f, y, -length * 0.5f), new Vector3(0f, y, length * 0.5f) + tilt, radius,
                radius * 0.72f, 8, phase, true, false);
            // Brocal y culata
            AddPrism(builder, 0, new Vector3(0f, y, length * 0.42f) + tilt, new Vector3(0f, y, length * 0.5f) + tilt,
                radius * 0.9f, radius * 0.9f, 8, phase, true, true);
            AddPrism(builder, 0, new Vector3(0f, y, -length * 0.5f), new Vector3(0f, y, -length * 0.5f - radius * 0.5f),
                radius * 0.45f, radius * 0.3f, 6, phase, false, true);
            return builder.ToMesh("Isla_Canon");
        }
    }
}
