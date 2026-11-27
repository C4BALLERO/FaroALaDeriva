// Faro a la Deriva - Vela con el modelo de Blender (ficha: docs/design/characters/Vela.md).
// Pasa el FBX que genera ArtSource/Blender/Vela/build_vela.py al prefab visual SIN cambiar lo que usan VelaActor,
// VelaSpeech y VelaTutorial (F3-15):
//   1. Importacion de Assets/_Game/Art/Characters/Vela/Vela.fbx: Generic sin Avatar, sin materiales, normales del FBX
//      (sombreado plano), color de vertice, 6 clips con nombre y bucle.
//   2. Clips de Unity en Animations/Blender/Vela_<Clip>.anim: las curvas de huesos del FBX + la intensidad de la luz
//      (Model/Root/Light, m_Intensity) que escribe build_vela.py en ArtSource/Blender/Vela/vela_luz.json (un FBX no anima
//      luces de Unity). Los .anim del placeholder (Animations/Vela_*.anim) quedan obsoletos y no se tocan.
//   3. Vela.controller: mismos parametros, estados, umbrales y transiciones; solo cambia el clip de cada estado.
//   4. Vela_Visual.prefab (mismo GUID): Model/Root, Body, Wing_L y Wing_R pasan a ser huesos (mismo objeto, mismo
//      fileID, sin MeshRenderer); se anaden los demas huesos, Vela_LOD0/LOD1 (SkinnedMeshRenderer + LOD Group) con
//      Vela.mat (shader FaroALaDeriva/Vela Luz, sin cambios). Light, SpeechAnchor y TrailAnchor siguen en Model/Root.
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Vela/VelaBlenderSetup.cs" --entry "VelaBlenderSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: VelaBlenderVerify.cs (misma carpeta).

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class VelaBlenderSetup
{
    const string Root = "Assets/_Game/Art/Characters/Vela";
    const string FbxPath = Root + "/Vela.fbx";
    const string ClipDir = Root + "/Animations/Blender";
    const string ControllerPath = Root + "/Animations/Vela.controller";
    const string MatPath = Root + "/Materials/Vela.mat";
    const string PrefabPath = "Assets/_Game/Prefabs/Characters/Vela_Visual.prefab";
    const string LightJson = "ArtSource/Blender/Vela/vela_luz.json";   // relativo a la raiz del proyecto
    const string LightPath = "Model/Root/Light";

    static readonly (string name, bool loop)[] Clips =
    {
        ("Vela_Idle", true), ("Vela_Fly", true), ("Vela_Talk", true), ("Vela_Point", false), ("Vela_Happy", false),
        ("Vela_Scared", true),
    };

    // LOD Group: LOD0 hasta el 2,5 % de la altura de pantalla (unos 10 m con FOV 60 a escala 1), LOD1 hasta el 0,08 %
    // (unos 300 m): Vela nunca desaparece por distancia, es un punto de luz
    const float Lod0Height = 0.025f, Lod1Height = 0.0008f, LodSize = 0.3f;

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            return "ABORT: falta " + FbxPath + " (ejecuta build_vela.py en Blender)";
        if (!File.Exists(LightJson)) return "ABORT: falta " + LightJson + " (ejecuta build_vela.py en Blender)";

        ConfigureImporter(log);
        var fbxClips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var (name, _) in Clips)
            if (!fbxClips.ContainsKey(name)) return log + "ABORT: falta el clip " + name + " en el FBX";

        var light = ReadLight(File.ReadAllText(LightJson));
        foreach (var (name, _) in Clips)
            if (!light.ContainsKey(name)) return log + "ABORT: falta la luz de " + name + " en " + LightJson;

        var clips = BuildClips(fbxClips, light, log);
        var error = UpdatePrefab(log);
        if (error != null) return log + "ABORT: " + error;
        UpdateController(clips, log);
        AssetDatabase.SaveAssets();
        return log + "OK";
    }

    // ---------- importacion ----------
    static void ConfigureImporter(System.Text.StringBuilder log)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = false;        // el armature de Blender ya esta en los ejes del FBX
        imp.preserveHierarchy = true;          // raiz explicita: rutas "Model/Root/..."
        imp.sortHierarchyByName = false;
        imp.importBlendShapes = false;
        imp.importVisibility = false;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importConstraints = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importNormals = ModelImporterNormals.Import;
        imp.importTangents = ModelImporterTangents.None;
        imp.meshCompression = ModelImporterMeshCompression.Off;
        imp.isReadable = false;
        imp.weldVertices = true;
        imp.skinWeights = ModelImporterSkinWeights.Standard;
        imp.optimizeGameObjects = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.importAnimation = true;
        imp.resampleCurves = true;
        imp.animationCompression = ModelImporterAnimationCompression.Optimal;
        imp.animationRotationError = 0.2f;     // Vela es pequena y va cerca de la camara: poco error
        imp.animationPositionError = 0.2f;
        imp.animationScaleError = 0.3f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
            var def = Clips.FirstOrDefault(c => c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.lockRootRotation = false;
            take.lockRootHeightY = false;
            take.lockRootPositionXZ = false;
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: " + list.Count + " clips, Generic sin Avatar");
    }

    // ---------- luz (vela_luz.json) ----------
    static Dictionary<string, (float fps, float[] values)> ReadLight(string json)
    {
        var d = new Dictionary<string, (float, float[])>();
        var rx = new Regex("\"(Vela_\\w+)\"\\s*:\\s*\\{[^}]*?\"fps\"\\s*:\\s*([0-9.]+)[^}]*?\"values\"\\s*:\\s*\\[([^\\]]*)\\]");
        foreach (Match m in rx.Matches(json))
        {
            var vals = m.Groups[3].Value.Split(',').Select(s => float.Parse(s.Trim(), CultureInfo.InvariantCulture)).ToArray();
            d[m.Groups[1].Value] = (float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), vals);
        }
        return d;
    }

    // ---------- clips de Unity: huesos del FBX + luz ----------
    static Dictionary<string, AnimationClip> BuildClips(Dictionary<string, AnimationClip> fbx,
        Dictionary<string, (float fps, float[] values)> light, System.Text.StringBuilder log)
    {
        EnsureFolder(ClipDir);
        var outClips = new Dictionary<string, AnimationClip>();
        foreach (var (name, loop) in Clips)
        {
            var src = fbx[name];
            var path = ClipDir + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip { name = name }; AssetDatabase.CreateAsset(clip, path); }
            clip.ClearCurves();
            clip.frameRate = src.frameRate;
            int n = 0;
            foreach (var b in AnimationUtility.GetCurveBindings(src))
            {
                AnimationUtility.SetEditorCurve(clip, b, AnimationUtility.GetEditorCurve(src, b));
                n++;
            }
            var (fps, vals) = light[name];
            var keys = new Keyframe[vals.Length];
            for (int i = 0; i < vals.Length; i++) keys[i] = new Keyframe(i / fps, vals[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(LightPath, typeof(Light), "m_Intensity"), curve);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.loopBlend = false;
            settings.startTime = 0f;
            settings.stopTime = src.length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            outClips[name] = clip;
            log.AppendLine(name + ": " + src.length.ToString("0.000") + " s" + (loop ? " bucle" : "") + ", " + n +
                           " curvas de huesos + luz " + vals.Min().ToString("0.00") + "-" + vals.Max().ToString("0.00"));
        }
        AssetDatabase.SaveAssets();
        return outClips;
    }

    // ---------- prefab ----------
    static string UpdatePrefab(System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var src = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        if (src.Length != 2) return "el FBX debe tener Vela_LOD0 y Vela_LOD1";
        var fbxModel = fbx.transform.Find("Model");
        if (fbxModel == null) return "el FBX no tiene Model";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null || mat.shader.name != "FaroALaDeriva/Vela Luz") return "falta " + MatPath + " con el shader Vela Luz";

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var model = root.transform.Find("Model");
            if (model == null) return "el prefab no tiene Model";
            // Piezas del placeholder: dejan de ser mallas y pasan a ser huesos (mismo objeto, mismo fileID)
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(mr);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);

            // Esqueleto: jerarquia del FBX; posicion y giro de reposo de las bindposes (ojos y boca van girados)
            var bones = new Dictionary<string, Transform>();
            CopyBones(fbxModel, model, bones);
            var rest = BoneRest(src[0]);
            foreach (var kv in bones.OrderBy(kv => Depth(kv.Value)))
            {
                if (!rest.TryGetValue(kv.Key, out var m)) continue;
                kv.Value.SetPositionAndRotation(model.TransformPoint(m.GetColumn(3)), model.rotation * m.rotation);
                kv.Value.localScale = Vector3.one;
            }
            log.AppendLine("Huesos: " + bones.Count + " (" + string.Join(", ", bones.Keys) + ")");
            var r0 = bones["Root"];
            foreach (var n in new[] { "Light", "SpeechAnchor", "TrailAnchor" })
            {
                var t = r0.Find(n);
                if (t == null) return "falta Model/Root/" + n;
                log.AppendLine(n + " en " + t.localPosition.ToString("F3"));
            }

            var lods = new List<Renderer>();
            foreach (var s in src)
            {
                var t = model.Find(s.name);
                if (t == null) t = new GameObject(s.name).transform;
                t.SetParent(model, false);
                t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                var r = t.GetComponent<SkinnedMeshRenderer>();
                if (r == null) r = t.gameObject.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = s.sharedMesh;
                r.bones = s.bones.Select(b => bones[b.name]).ToArray();
                r.rootBone = r0;
                // Relativos a Root (que se lanza, salta y gira): alas, antenas y motas caben de sobra
                r.localBounds = new Bounds(Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f));
                r.sharedMaterials = new[] { mat };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // Vela es luz: ni proyecta
                r.receiveShadows = false;                                            // ni recibe sombras
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
                r.quality = SkinQuality.Bone4;
                lods.Add(r);

                // Comprobacion: con los huesos en reposo la malla debe quedar sin deformar
                float err = 0f;
                for (int i = 0; i < r.bones.Length; i++)
                {
                    var m = t.worldToLocalMatrix * r.bones[i].localToWorldMatrix * s.sharedMesh.bindposes[i];
                    for (int k = 0; k < 16; k++) err = Mathf.Max(err, Mathf.Abs(m[k] - Matrix4x4.identity[k]));
                }
                var b0 = s.sharedMesh.bounds;
                log.AppendLine(s.name + ": " + s.sharedMesh.triangles.Length / 3 + " tris, " + s.sharedMesh.vertexCount +
                               " vertices, " + r.bones.Length + " huesos, color de vertice " + s.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) +
                               ", limites " + b0.min.ToString("F3") + " a " + b0.max.ToString("F3") + ", error de bindpose " + err.ToString("0.00000"));
                if (err > 0.001f) return "los huesos del prefab no coinciden con las bindposes de " + s.name;
            }

            var group = model.GetComponent<LODGroup>();
            if (group == null) group = model.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(Lod0Height, new[] { lods[0] }), new LOD(Lod1Height, new[] { lods[1] }) });
            group.localReferencePoint = Vector3.zero;
            group.size = LodSize;

            var anim = root.GetComponent<Animator>();
            anim.avatar = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Prefab guardado (" + root.GetComponentsInChildren<Transform>(true).Length + " transforms)");
            return null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Transformacion de reposo de cada hueso en el espacio de la malla (= espacio de Model) segun la bindpose
    static Dictionary<string, Matrix4x4> BoneRest(SkinnedMeshRenderer smr)
    {
        var d = new Dictionary<string, Matrix4x4>();
        var binds = smr.sharedMesh.bindposes;
        for (int i = 0; i < smr.bones.Length; i++) d[smr.bones[i].name] = binds[i].inverse;
        return d;
    }

    static int Depth(Transform t) { int d = 0; for (; t != null; t = t.parent) d++; return d; }

    static void CopyBones(Transform from, Transform to, Dictionary<string, Transform> bones)
    {
        foreach (Transform c in from)
        {
            if (c.GetComponent<SkinnedMeshRenderer>() != null) continue;
            var t = to.Find(c.name);
            if (t == null) t = new GameObject(c.name).transform;
            t.SetParent(to, false);
            bones[c.name] = t;
            CopyBones(c, t, bones);
        }
    }

    // ---------- controller ----------
    static void UpdateController(Dictionary<string, AnimationClip> clips, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var done = new List<string>();
        foreach (var layer in ac.layers)
            foreach (var cs in layer.stateMachine.states)
            {
                if (cs.state.motion is BlendTree bt)
                {
                    var ch = bt.children;
                    for (int i = 0; i < ch.Length; i++)
                        if (ch[i].motion != null && clips.TryGetValue(ch[i].motion.name, out var clip)) ch[i].motion = clip;
                    bt.children = ch;
                    EditorUtility.SetDirty(bt);
                    done.Add(cs.state.name + "(" + string.Join(", ", ch.Select(x => x.motion.name + "@" + x.threshold + "x" + x.timeScale)) + ")");
                }
                else if (cs.state.motion != null && clips.TryGetValue(cs.state.motion.name, out var clip))
                {
                    cs.state.motion = clip;
                    done.Add(cs.state.name + "=" + clip.name);
                }
                EditorUtility.SetDirty(cs.state);
            }
        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller (mismos parametros y transiciones): " + string.Join(", ", done));
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
