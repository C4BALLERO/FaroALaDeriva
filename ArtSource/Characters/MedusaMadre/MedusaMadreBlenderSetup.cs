// Faro a la Deriva - Medusa Madre con el modelo de Blender (ficha: docs/design/characters/Medusa Madre.md).
// Pasa el FBX que genera ArtSource/Blender/MedusaMadre/build_medusa_madre.py al prefab visual SIN cambiar lo que usan
// la IA, la HUD y el prefab de red (F3-14):
//   1. Importacion de Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx: Generic sin Avatar, eje convertido,
//      sin materiales, normales del FBX (sombreado plano), 11 clips con nombre, bucle y mascara (los de la capa base
//      no tocan Spikes ni Core; Fase1/Fase2 solo tocan Spikes y Core).
//   2. MedusaMadre.controller: mismos parametros, estados, capas y transiciones; cambia los clips por los del FBX y
//      anade el estado Emerge (se llama con Animator.Play("Emerge"); sin parametro nuevo).
//   3. MedusaMadre_Visual.prefab (mismo GUID): el hijo Model pasa a ser la jerarquia del FBX desempaquetada
//      (huesos + MedusaMadre_LOD0/LOD1 con SkinnedMeshRenderer y LOD Group), material Eco_MedusaMadre, sin sombras,
//      SlamTarget_{L,R} fijos y la corona (Spikes) a escala 0. Animator en la raiz como antes.
// Idempotente. Vive fuera de Assets/: se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/MedusaMadre/MedusaMadreBlenderSetup.cs" --entry "MedusaMadreBlenderSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: MedusaMadreVerify.cs (misma carpeta). Si cambian los puntos, BossBuilder.cs los copia a MedusaMadreData.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MedusaMadreBlenderSetup
{
    const string Root = "Assets/_Game/Art/Characters/MedusaMadre";
    const string FbxPath = Root + "/MedusaMadre.fbx";
    const string ControllerPath = Root + "/Animations/MedusaMadre.controller";
    const string MatPath = Root + "/Materials/Eco_MedusaMadre.mat";
    const string PrefabPath = "Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab";

    // SlamTarget: donde cada tentaculo de ataque cruza la altura de la cubierta en el impacto del clip Attack (1,0 s).
    // Iguales que en el placeholder: el modelo de Blender se hizo para caer ahi (mm_rig.SLAM_TARGET_L).
    static readonly Vector3 SlamLeft = new Vector3(-2.05f, 1.2f, 8.76f);

    static readonly (string name, bool loop)[] Clips =
    {
        ("MedusaMadre_Idle", true), ("MedusaMadre_Move", true), ("MedusaMadre_Attack", false),
        ("MedusaMadre_Summon", false), ("MedusaMadre_Hit", false), ("MedusaMadre_Stunned", true),
        ("MedusaMadre_PhaseChange", false), ("MedusaMadre_Die", false), ("MedusaMadre_Emerge", false),
        ("MedusaMadre_Fase1", true), ("MedusaMadre_Fase2", true),
    };

    static readonly string[] FaseOnly = { "Model/Root/Bell/Spikes", "Model/Root/Core" };

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            return "ABORT: falta " + FbxPath + " (ejecuta build_medusa_madre.py en Blender)";

        ConfigureImporter(log);
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        log.AppendLine("Clips: " + string.Join(", ", clips.Values.Select(c => c.name + " " + c.length.ToString("0.00") + "s" + (c.isLooping ? " bucle" : "") + " curvas=" + AnimationUtility.GetCurveBindings(c).Length)));
        foreach (var (name, _) in Clips)
            if (!clips.ContainsKey(name)) return log + "ABORT: falta el clip " + name;

        UpdateController(clips, log);
        UpdatePrefab(log);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static void ConfigureImporter(System.Text.StringBuilder log)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.bakeAxisConversion = true;
        imp.preserveHierarchy = true;          // raiz explicita: los clips quedan con rutas "Model/Root/..."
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
        imp.animationRotationError = 0.3f;
        imp.animationPositionError = 0.3f;
        imp.animationScaleError = 0.3f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        // Mascaras como assets (CopyFromOther): ConfigureClipFromMask no se guarda en el importador
        var baseMask = BuildMask(model, p => !FaseOnly.Any(f => p == f), Root + "/Animations/MedusaMadre_Base.mask");
        var faseMask = BuildMask(model, p => FaseOnly.Any(f => p == f), Root + "/Animations/MedusaMadre_Fase.mask");
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Contains("|") ? take.takeName.Substring(take.takeName.LastIndexOf('|') + 1) : take.takeName;
            var def = Clips.FirstOrDefault(c => c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.lockRootRotation = false;
            take.lockRootHeightY = false;
            take.lockRootPositionXZ = false;
            take.maskType = ClipAnimationMaskType.CopyFromOther;
            take.maskSource = name.Contains("Fase") ? faseMask : baseMask;
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: " + list.Count + " clips, Generic sin Avatar, bakeAxisConversion, preserveHierarchy");
    }

    static int Depth(Transform t)
    {
        int d = 0;
        for (; t != null; t = t.parent) d++;
        return d;
    }

    static AvatarMask BuildMask(GameObject model, System.Func<string, bool> active, string path)
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, path);
        }
        mask.transformCount = 0;
        mask.AddTransformPath(model.transform, true);
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, active(mask.GetTransformPath(i)));
        EditorUtility.SetDirty(mask);
        AssetDatabase.SaveAssets();
        return mask;
    }

    static void UpdateController(Dictionary<string, AnimationClip> clips, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var map = new Dictionary<string, string>
        {
            { "Idle", "MedusaMadre_Idle" }, { "Attack", "MedusaMadre_Attack" }, { "Summon", "MedusaMadre_Summon" },
            { "Hit", "MedusaMadre_Hit" }, { "Stunned", "MedusaMadre_Stunned" }, { "PhaseChange", "MedusaMadre_PhaseChange" },
            { "Die", "MedusaMadre_Die" }, { "Fase1", "MedusaMadre_Fase1" }, { "Fase2", "MedusaMadre_Fase2" },
            { "Emerge", "MedusaMadre_Emerge" },
        };
        var baseSm = ac.layers[0].stateMachine;
        AnimatorState Find(AnimatorStateMachine sm, string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);

        // Estado nuevo: Emerge (lo usa la IA con Animator.Play al salir del agua; no entra por parametros)
        var emerge = Find(baseSm, "Emerge");
        if (emerge == null)
        {
            emerge = baseSm.AddState("Emerge", new Vector3(260f, 420f, 0f));
            var toIdle = emerge.AddTransition(Find(baseSm, "Idle"));
            toIdle.hasExitTime = true; toIdle.exitTime = 0.95f; toIdle.duration = 0.25f;
            var toDie = emerge.AddTransition(Find(baseSm, "Die"));
            toDie.hasExitTime = false; toDie.duration = 0.1f;
            toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
        }
        emerge.writeDefaultValues = true;

        var done = new List<string>();
        foreach (var layer in ac.layers)
        {
            foreach (var cs in layer.stateMachine.states)
            {
                var st = cs.state;
                if (st.motion is BlendTree bt)
                {
                    var ch = bt.children;
                    for (int i = 0; i < ch.Length; i++) ch[i].motion = clips["MedusaMadre_Move"];
                    bt.children = ch;
                    EditorUtility.SetDirty(bt);
                    done.Add(st.name + "=Move x" + ch.Length);
                }
                else if (map.TryGetValue(st.name, out var clipName))
                {
                    st.motion = clips[clipName];
                    done.Add(st.name + "=" + clipName.Replace("MedusaMadre_", ""));
                }
                if (!st.writeDefaultValues) log.AppendLine("Aviso: " + st.name + " sin Write Defaults");
                EditorUtility.SetDirty(st);
            }
        }
        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller: " + string.Join(", ", done));
    }

    static void UpdatePrefab(System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var old = root.transform.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var model = inst.transform.Find("Model");
            model.SetParent(root.transform, false);
            model.SetSiblingIndex(0);
            // El FBX deja las mallas (MedusaMadre_LOD0/LOD1) junto al armature: pasan dentro de Model
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.transform.SetParent(model, true);
            Object.DestroyImmediate(inst);   // raiz del FBX (con su LOD Group y Animator de importacion)
            log.AppendLine("Model: pos=" + model.localPosition.ToString("F3") + " rot=" + model.localEulerAngles.ToString("F1") + " escala=" + model.localScale.ToString("F3"));

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            var smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
            foreach (var r in smrs)
            {
                r.sharedMaterials = new[] { mat };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
                r.quality = SkinQuality.Bone4;
                // Caja que cubre todas las poses (tentaculos levantados a 12,5 m y sobre la cubierta a 10,6 m)
                var b = new Bounds();
                var first = true;
                var rb = r.rootBone != null ? r.rootBone : r.transform;
                foreach (var x in new[] { -8f, 8f })
                foreach (var y in new[] { -9.5f, 14.5f })
                foreach (var z in new[] { -8f, 12.5f })
                {
                    var p = rb.InverseTransformPoint(model.TransformPoint(new Vector3(x, y, z)));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
                r.localBounds = b;
            }
            // Pose de reposo exacta desde las bindposes (el FBX guarda en los nodos la pose del ultimo fotograma
            // evaluado por Blender): asi los puntos del prefab, que copia BossBuilder, quedan en su sitio.
            var skin = smrs[0];
            var binds = skin.sharedMesh.bindposes;
            foreach (var i in Enumerable.Range(0, skin.bones.Length).OrderBy(i => Depth(skin.bones[i])))
            {
                var m = skin.transform.localToWorldMatrix * binds[i].inverse;
                var bone = skin.bones[i];
                bone.localScale = Vector3.one;
                bone.SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
            log.AppendLine("Renderers: " + string.Join(", ", smrs.Select(r => r.name + " tris=" + r.sharedMesh.triangles.Length / 3 + " huesos=" + r.bones.Length + " raiz=" + (r.rootBone ? r.rootBone.name : "-"))));

            // LOD Group en Model (Unity lo crea por los sufijos _LOD0/_LOD1; si no, se crea aqui)
            var group = model.GetComponent<LODGroup>();
            if (group == null) group = model.gameObject.AddComponent<LODGroup>();
            var lod0 = smrs.First(r => r.name.EndsWith("_LOD0"));
            var lod1 = smrs.First(r => r.name.EndsWith("_LOD1"));
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.25f, new Renderer[] { lod0 }), new LOD(0.01f, new Renderer[] { lod1 }) });
            group.RecalculateBounds();

            foreach (var (n, p) in new[] { ("SlamTarget_L", SlamLeft), ("SlamTarget_R", new Vector3(-SlamLeft.x, SlamLeft.y, SlamLeft.z)) })
            {
                var t = new GameObject(n).transform;
                t.SetParent(model, false);
                t.SetPositionAndRotation(root.transform.TransformPoint(p), root.transform.rotation);   // Model va girado (eje del FBX)
            }
            var spikes = model.Find("Root/Bell/Spikes");
            spikes.localScale = Vector3.zero;   // fase 1 (la capa Fase2 del Animator la pone en cada fotograma)

            var anim = root.GetComponent<Animator>();
            anim.avatar = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

            foreach (var n in new[] { "Root/Bell/BeamTarget", "Root/Core/WeakPoint", "Root/Core/SummonOrigin",
                         "Root/TentacleL/TentacleL_1/TentacleL_2/TentacleL_Tip/Hitbox_TentacleL",
                         "Root/TentacleR/TentacleR_1/TentacleR_2/TentacleR_Tip/Hitbox_TentacleR", "SlamTarget_L", "SlamTarget_R" })
            {
                var t = model.Find(n);
                log.AppendLine("  Punto Model/" + n + " = " + (t ? root.transform.InverseTransformPoint(t.position).ToString("F2") : "FALTA"));
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            log.AppendLine("Prefab guardado: " + PrefabPath + " (transforms: " + root.GetComponentsInChildren<Transform>(true).Length + ")");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
