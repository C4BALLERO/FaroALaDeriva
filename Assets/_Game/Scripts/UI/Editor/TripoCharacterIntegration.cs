using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaroALaDeriva.EditorTools
{
    // Conserva los huesos, anclas y controladores que usan el tutorial y el altar.
    public static class TripoCharacterIntegration
    {
        [MenuItem("Faro/Arte/Aplicar modelos Tripo de Vela y el Tío")]
        public static void Apply()
        {
            foreach (string name in new[] { "Vela", "ElTio" })
                ApplyCharacter(name);
            AssetDatabase.SaveAssets();
        }

        private static void ApplyCharacter(string name)
        {
            string art = "Assets/_Game/Art/Characters/" + name;
            string dir = art + "/Tripo/";
            string prefab = "Assets/_Game/Prefabs/Characters/" + name + "_Visual.prefab";
            var baseModel = AssetDatabase.LoadAssetAtPath<GameObject>(art + "/" + name + ".fbx");
            var root = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(dir + "Color.mat");
                if (!mat)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                    AssetDatabase.CreateAsset(mat, dir + "Color.mat");
                }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "Color.png"));
                mat.SetColor("_SpecColor", Color.black);
                EditorUtility.SetDirty(mat);
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var original = baseModel.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Single(r => r.name == renderer.name).sharedMesh;
                    string suffix = renderer.name.EndsWith("LOD1") ? "_LOD1" : "";
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(dir + name + suffix + ".fbx")
                        .GetComponentInChildren<MeshFilter>();
                    var result = Fit(source, original, renderer.transform);
                    var path = dir + renderer.name + ".asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing)
                    {
                        EditorUtility.CopySerialized(result, existing);
                        UnityEngine.Object.DestroyImmediate(result);
                    }
                    else AssetDatabase.CreateAsset(result, path);
                    renderer.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    renderer.sharedMaterials = new[] { mat };
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefab, out bool saved);
                if (!saved) throw new InvalidOperationException(prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Mesh Fit(MeshFilter source, Mesh original, Transform target)
        {
            var mesh = UnityEngine.Object.Instantiate(source.sharedMesh);
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var reference = original.vertices.Select(target.TransformPoint).ToArray();
            var weights = original.boneWeights;
            var mapped = new BoneWeight[verts.Length];
            for (int i = 0; i < verts.Length; i++) verts[i] = source.transform.TransformPoint(verts[i]);
            Bounds BoundsOf(Vector3[] points)
            {
                var bounds = new Bounds(points[0], Vector3.zero);
                foreach (var point in points) bounds.Encapsulate(point);
                return bounds;
            }
            var from = BoundsOf(verts);
            var to = BoundsOf(reference);
            var scale = to.size.y / from.size.y;
            for (int i = 0; i < verts.Length; i++)
            {
                var world = (verts[i] - from.center) * scale + to.center;
                int nearest = 0;
                float best = float.PositiveInfinity;
                for (int j = 0; j < reference.Length; j++)
                {
                    float distance = (reference[j] - world).sqrMagnitude;
                    if (distance < best) { nearest = j; best = distance; }
                }
                mapped[i] = weights[nearest];
                verts[i] = target.InverseTransformPoint(world);
                normals[i] = target.InverseTransformDirection(source.transform.TransformDirection(normals[i])).normalized;
            }
            mesh.name = source.name;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.bindposes = original.bindposes;
            mesh.boneWeights = mapped;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
