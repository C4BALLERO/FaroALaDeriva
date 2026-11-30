// OBSOLETO (2026-11-29): el Guardafaro usa el modelo de Tripo (GuardafaroTripoSetup.cs y GuardafaroTripoVerify.cs).
// Run responde SKIP mientras exista GuardafaroTripo.fbx, para no deshacerlo; con ForceBlender = true vuelve al modelo
// de Blender (prefab, controller Guardafaro.controller y materiales Guardafaro_P*), y despues habria que repetir
// GuardafaroTripoSetup.Run para volver al de Tripo.
// Faro a la Deriva - Guardafaro con el modelo de Blender (ficha: docs/design/characters/Guardafaro.md).
// Pasa el FBX que genera ArtSource/Blender/Guardafaro/build_guardafaro.py a los prefabs visuales SIN cambiar lo que usan
// el jugador en red y las armas:
//   1. Importacion de Assets/_Game/Art/Characters/Guardafaro/Guardafaro.fbx: Generic sin Avatar, sin materiales, normales
//      del FBX (sombreado plano), 12 clips con nombre y bucle, y el evento AttackImpact al 45 % de Guardafaro_Attack.
//   2. Guardafaro.controller: mismos parametros, estados, capas, umbrales y velocidades; cambia los clips por los del FBX.
//      Anade SeatPose (int: 0 nada, 1 remero, 2 pasajero, 3 timon), Rowing (float 0-1) y los estados Row, Sit y Helm.
//   3. Guardafaro_UpperBody.mask: Torso y todo lo que cuelga (tambien antebrazos, manos y Hand_R_Socket).
//   4. Guardafaro_Visual.prefab: conserva la raiz, Animator, CharacterAnimationEvents y los objetos con los mismos nombres
//      (ahora son huesos); quita las mallas del placeholder y pone Guardafaro_LOD0/LOD1 (SkinnedMeshRenderer + LOD Group).
//   5. Las 4 variantes: solo cambian el material de los dos renderers.
// No toca materiales, texturas, Player.prefab ni PlayerConfig. Idempotente. Vive fuera de Assets/:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroBlenderSetup.cs" --entry "GuardafaroBlenderSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300
// Despues: GuardafaroBlenderVerify.cs (misma carpeta).

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class GuardafaroBlenderSetup
{
    const string Root = "Assets/_Game/Art/Characters/Guardafaro";
    const string FbxPath = Root + "/Guardafaro.fbx";
    const string ControllerPath = Root + "/Animations/Guardafaro.controller";
    const string MaskPath = Root + "/Animations/Guardafaro_UpperBody.mask";
    const string PrefabDir = "Assets/_Game/Prefabs/Characters";
    const string BasePrefab = PrefabDir + "/Guardafaro_Visual.prefab";
    const string TorsoPath = "Model/Hips/Torso";
    const string SocketName = "Hand_R_Socket";
    static readonly string[] Variants = { "P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso" };

    // Socket: mismo punto y orientacion que en el placeholder (agarre en el centro del puno, +Z hacia la punta)
    static readonly Vector3 SocketModelPos = new Vector3(0.29f, 0.74f, 0.01f);
    static readonly Vector3 SocketEuler = new Vector3(30f, 0f, 0f);

    const float AttackImpact = 0.45f;   // PlayerAnimator.AttackImpactNormalizedTime

    static readonly (string name, bool loop)[] Clips =
    {
        ("Idle", true), ("Walk", true), ("Run", true), ("Jump", false), ("Fall", true), ("Swim", true), ("SwimIdle", true),
        ("Attack", false), ("Row", true), ("RowIdle", true), ("Sit", true), ("Helm", true),
    };

    public static bool ForceBlender;
    const string TripoFbx = Root + "/GuardafaroTripo.fbx";

    public static string Run()
    {
        if (!ForceBlender && System.IO.File.Exists(TripoFbx))
            return "SKIP: existe " + TripoFbx + " (modelo de Tripo). Usa GuardafaroTripoSetup.Run, o pon GuardafaroBlenderSetup.ForceBlender = true.";
        var log = new System.Text.StringBuilder();
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.LoadAssetAtPath<Object>(FbxPath) == null)
            return "ABORT: falta " + FbxPath + " (ejecuta build_guardafaro.py en Blender)";

        ConfigureImporter(log);
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
        foreach (var (name, _) in Clips)
            if (!clips.ContainsKey("Guardafaro_" + name)) return log + "ABORT: falta el clip Guardafaro_" + name;
        log.AppendLine("Clips: " + string.Join(", ", clips.Values.Select(c => c.name.Replace("Guardafaro_", "") + " " + c.length.ToString("0.000") + "s" + (c.isLooping ? " bucle" : ""))));

        var error = UpdateBasePrefab(log);
        if (error != null) return log + "ABORT: " + error;
        UpdateMask(log);
        UpdateController(clips, log);
        AssetDatabase.SaveAssets();
        foreach (var v in Variants) UpdateVariant(v, log);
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
        imp.preserveHierarchy = true;          // raiz explicita: rutas "Model/Hips/..."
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
        imp.animationRotationError = 0.25f;
        imp.animationPositionError = 0.25f;
        imp.animationScaleError = 0.5f;
        imp.clipAnimations = new ModelImporterClipAnimation[0];
        imp.SaveAndReimport();

        imp = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        var list = new List<ModelImporterClipAnimation>();
        foreach (var take in imp.defaultClipAnimations)
        {
            var name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
            var def = Clips.FirstOrDefault(c => "Guardafaro_" + c.name == name);
            if (def.name == null) { log.AppendLine("Toma ignorada: " + take.takeName); continue; }
            take.name = name;
            take.loopTime = def.loop;
            take.loopPose = false;
            take.lockRootRotation = false;
            take.lockRootHeightY = false;
            take.lockRootPositionXZ = false;
            if (def.name == "Attack")   // tiempo normalizado en el importador
                take.events = new[] { new AnimationEvent { time = AttackImpact, functionName = "AttackImpact" } };
            list.Add(take);
        }
        imp.clipAnimations = list.ToArray();
        imp.SaveAndReimport();
        log.AppendLine("Importador: " + list.Count + " clips, Generic sin Avatar");
    }

    // ---------- prefab base ----------
    static string UpdateBasePrefab(System.Text.StringBuilder log)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var src = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
        if (src.Length != 2) return "el FBX debe tener Guardafaro_LOD0 y Guardafaro_LOD1";
        var fbxModel = fbx.transform.Find("Model");
        if (fbxModel == null) return "el FBX no tiene Model";

        var root = PrefabUtility.LoadPrefabContents(BasePrefab);
        try
        {
            var model = root.transform.Find("Model");
            // Piezas del placeholder: dejan de ser mallas y pasan a ser huesos (mismo objeto, mismo fileID)
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) if (!IsWeapon(mr.transform)) Object.DestroyImmediate(mr);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(mf);

            // Esqueleto: copia la jerarquia del FBX con rotacion identidad y los pivotes de las bindposes
            var pivots = BonePivots(src[0]);
            var bones = new Dictionary<string, Transform>();
            CopyBones(fbxModel, model, bones);
            foreach (var kv in bones)
            {
                if (!pivots.TryGetValue(kv.Key, out var p)) continue;
                kv.Value.position = root.transform.TransformPoint(p);
                kv.Value.localRotation = Quaternion.identity;
                kv.Value.localScale = Vector3.one;
            }
            log.AppendLine("Huesos: " + bones.Count + " (" + string.Join(", ", bones.Keys) + ")");

            // Hand_R_Socket cuelga de la mano (antes, del brazo)
            var socket = Deep(model, SocketName);
            if (socket == null) socket = new GameObject(SocketName).transform;
            socket.SetParent(bones["Hand_R"], false);
            socket.SetPositionAndRotation(root.transform.TransformPoint(SocketModelPos), root.transform.rotation * Quaternion.Euler(SocketEuler));
            socket.localScale = Vector3.one;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Guardafaro_P1_Rojo.mat");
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
                r.rootBone = bones["Hips"];
                r.localBounds = new Bounds(new Vector3(0f, -0.05f, 0f), new Vector3(2.4f, 2.6f, 2.4f));
                r.sharedMaterials = new[] { mat };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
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
                log.AppendLine(s.name + ": " + s.sharedMesh.triangles.Length / 3 + " tris, " + s.sharedMesh.vertexCount + " vertices, " + r.bones.Length + " huesos, limites " + b0.min.ToString("F2") + " a " + b0.max.ToString("F2") + ", error de bindpose " + err.ToString("0.00000"));
                if (err > 0.001f) return "los huesos del prefab no coinciden con las bindposes de " + s.name;
            }

            var group = model.GetComponent<LODGroup>();
            if (group == null) group = model.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.06f, new[] { lods[0] }), new LOD(0.002f, new[] { lods[1] }) });
            group.localReferencePoint = new Vector3(0f, 0.96f, 0f);
            group.size = 1.92f;

            var anim = root.GetComponent<Animator>();
            anim.avatar = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(root, BasePrefab);
            log.AppendLine("Prefab base guardado (" + root.GetComponentsInChildren<Transform>(true).Length + " transforms)");
            return null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static bool IsWeapon(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == SocketName) return true;
        return false;
    }

    // Posicion de cada hueso en el espacio de la malla (= espacio de Model) segun la bindpose
    static Dictionary<string, Vector3> BonePivots(SkinnedMeshRenderer smr)
    {
        var d = new Dictionary<string, Vector3>();
        var binds = smr.sharedMesh.bindposes;
        for (int i = 0; i < smr.bones.Length; i++)
        {
            var m = binds[i].inverse;
            d[smr.bones[i].name] = m.GetColumn(3);
        }
        return d;
    }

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

    static Transform Deep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    // ---------- mascara ----------
    static void UpdateMask(System.Text.StringBuilder log)
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefab).transform;
        var paths = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t.GetComponent<SkinnedMeshRenderer>() == null)
            .Select(t => AnimationUtility.CalculateTransformPath(t, root)).ToArray();
        mask.transformCount = paths.Length;
        for (int i = 0; i < paths.Length; i++)
        {
            mask.SetTransformPath(i, paths[i]);
            mask.SetTransformActive(i, paths[i].StartsWith(TorsoPath));
        }
        EditorUtility.SetDirty(mask);
        log.AppendLine("Mascara UpperBody: " + paths.Count(p => p.StartsWith(TorsoPath)) + "/" + paths.Length + " activos");
    }

    // ---------- controller ----------
    static void EnsureParam(AnimatorController ac, string name, AnimatorControllerParameterType type)
    {
        if (ac.parameters.Any(p => p.name == name && p.type == type)) return;
        ac.AddParameter(name, type);
    }

    static AnimatorState Find(AnimatorStateMachine sm, string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);

    static void UpdateController(Dictionary<string, AnimationClip> clips, System.Text.StringBuilder log)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimationClip C(string n) => clips["Guardafaro_" + n];
        var done = new List<string>();

        // Estados que ya existian: mismo estado, clip del FBX. En los blend trees se conservan umbral y timeScale.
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
                    done.Add(cs.state.name + "(" + string.Join(", ", ch.Select(x => x.motion.name.Replace("Guardafaro_", "") + "@" + x.threshold + "x" + x.timeScale)) + ")");
                }
                else if (cs.state.motion != null && clips.TryGetValue(cs.state.motion.name, out var clip))
                {
                    cs.state.motion = clip;
                    done.Add(cs.state.name);
                }
                EditorUtility.SetDirty(cs.state);
            }

        // Asientos y timon: preparados, sin codigo que los use todavia (SeatPose vale 0 por defecto)
        EnsureParam(ac, "SeatPose", AnimatorControllerParameterType.Int);
        EnsureParam(ac, "Rowing", AnimatorControllerParameterType.Float);
        var sm = ac.layers[0].stateMachine;
        foreach (var n in new[] { "Row", "Sit", "Helm" })
        {
            var old = Find(sm, n);
            if (old == null) continue;
            foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == old).ToArray()) sm.RemoveAnyStateTransition(t);
            if (old.motion is BlendTree tree) Object.DestroyImmediate(tree, true);
            sm.RemoveState(old);
        }
        var rowTree = new BlendTree { name = "Row", blendType = BlendTreeType.Simple1D, blendParameter = "Rowing", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(rowTree, ac);
        rowTree.AddChild(C("RowIdle"), 0f);
        rowTree.AddChild(C("Row"), 1f);
        var idle = Find(sm, "Idle");
        var swim = Find(sm, "Swim");
        var seats = new (string name, Motion motion, int id)[] { ("Row", rowTree, 1), ("Sit", C("Sit"), 2), ("Helm", C("Helm"), 3) };
        for (int i = 0; i < seats.Length; i++)
        {
            var st = sm.AddState(seats[i].name, new Vector3(300f + 220f * i, 340f, 0f));
            st.motion = seats[i].motion;
            st.writeDefaultValues = true;
            var any = sm.AddAnyStateTransition(st);
            any.duration = 0.25f; any.hasExitTime = false; any.hasFixedDuration = true; any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.Equals, seats[i].id, "SeatPose");
            // Al soltar: al agua si nada; si no, a Idle (que sigue a Locomotion o Fall)
            var toSwim = st.AddTransition(swim);
            toSwim.duration = 0.25f; toSwim.hasExitTime = false; toSwim.hasFixedDuration = true;
            toSwim.AddCondition(AnimatorConditionMode.Equals, 0, "SeatPose");
            toSwim.AddCondition(AnimatorConditionMode.If, 0, "IsSwimming");
            var toIdle = st.AddTransition(idle);
            toIdle.duration = 0.25f; toIdle.hasExitTime = false; toIdle.hasFixedDuration = true;
            toIdle.AddCondition(AnimatorConditionMode.Equals, 0, "SeatPose");
        }
        EditorUtility.SetDirty(ac);
        log.AppendLine("Controller: " + string.Join(", ", done) + " | nuevos: SeatPose, Rowing, Row, Sit, Helm");
    }

    // ---------- variantes ----------
    static void UpdateVariant(string id, System.Text.StringBuilder log)
    {
        var path = PrefabDir + "/Guardafaro_Visual_" + id + ".prefab";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Guardafaro_" + id + ".mat");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Fuera los overrides de los renderers del placeholder; queda el material de LOD0 y LOD1 (explicito tambien en P1)
            var mods = (PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0])
                .Where(m => m.target != null && !m.propertyPath.StartsWith("m_Materials")).ToList();
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.sharedMaterials = new[] { mat };
                mods.Add(new PropertyModification
                {
                    target = PrefabUtility.GetCorrespondingObjectFromSource(r),
                    propertyPath = "m_Materials.Array.data[0]", objectReference = mat, value = ""
                });
            }
            PrefabUtility.SetPropertyModifications(root, mods.ToArray());
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        log.AppendLine("Variante " + id + " guardada");
    }
}
