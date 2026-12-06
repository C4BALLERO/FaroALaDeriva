using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FaroALaDeriva.Player.EditorTools
{
    // Rubber Hose (RH-06): al importar GuardafaroTripo.fbx escribe en UV3 la normal SUAVE de cada vertice (media de las
    // caras de todos los vertices en la misma posicion, ponderada por el angulo) para el contorno de tinta del shader
    // "FaroALaDeriva/Guardafaro Tinte" (pasada InkOutline). Va en el espacio tangente (T, B, N) del propio vertice:
    // la GPU deforma normal y tangente con el skinning pero no las UV, asi el contorno sigue a la animacion.
    // No cambia posiciones, normales, tangentes, UV0, huesos, clips ni Avatar.
    public class GuardafaroOutlineNormals : AssetPostprocessor
    {
        public const string FbxPath = "Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx";
        public const int Channel = 3;

        public override uint GetVersion() => 1;

        private void OnPostprocessModel(GameObject root)
        {
            if (assetPath != FbxPath) return;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) Bake(smr.sharedMesh);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) Bake(mf.sharedMesh);
        }

        public static void Bake(Mesh mesh)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            var t = mesh.tangents;
            if (n.Length != v.Length || t.Length != v.Length) return;   // sin normales o tangentes: el shader usa la normal

            // Grupos de vertices en la misma posicion (copias por costuras de UV o aristas duras)
            var group = new int[v.Length];
            var ids = new Dictionary<Vector3, int>();
            for (int i = 0; i < v.Length; i++)
            {
                if (!ids.TryGetValue(v[i], out var g)) { g = ids.Count; ids.Add(v[i], g); }
                group[i] = g;
            }

            // Normal de cara ponderada por el angulo de cada esquina
            var sum = new Vector3[ids.Count];
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tris = mesh.GetTriangles(sm);
                for (int k = 0; k < tris.Length; k += 3)
                {
                    int a = tris[k], b = tris[k + 1], c = tris[k + 2];
                    var fn = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    if (fn.sqrMagnitude < 1e-20f) continue;
                    fn.Normalize();
                    sum[group[a]] += fn * Vector3.Angle(v[b] - v[a], v[c] - v[a]);
                    sum[group[b]] += fn * Vector3.Angle(v[c] - v[b], v[a] - v[b]);
                    sum[group[c]] += fn * Vector3.Angle(v[a] - v[c], v[b] - v[c]);
                }
            }

            var uv = new List<Vector3>(v.Length);
            for (int i = 0; i < v.Length; i++)
            {
                var nn = n[i].normalized;
                var s = sum[group[i]];
                s = s.sqrMagnitude > 1e-12f ? s.normalized : nn;
                // misma base que GuardafaroTintOutline.hlsl: T ortogonalizada contra N, B = cross(N, T) * w
                var tt = (Vector3)t[i];
                tt -= nn * Vector3.Dot(nn, tt);
                if (tt.sqrMagnitude < 1e-12f) { uv.Add(Vector3.zero); continue; }   // el shader cae a la normal
                tt.Normalize();
                var bb = Vector3.Cross(nn, tt) * (t[i].w >= 0f ? 1f : -1f);
                uv.Add(new Vector3(Vector3.Dot(s, tt), Vector3.Dot(s, bb), Vector3.Dot(s, nn)));
            }
            mesh.SetUVs(Channel, uv);
        }
    }
}
