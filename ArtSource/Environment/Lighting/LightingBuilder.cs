// Faro a la Deriva - F2-12. Luz, cielo, niebla y agua por fase: datos y objeto de escena.
// Genera o actualiza en su sitio (conserva GUIDs):
//   Assets/_Game/Data/World/Lighting/LP_Amanecer, LP_Dia, LP_Atardecer, LP_Noche, LP_NieblaEspesa (LightingProfile)
//   Assets/_Game/Data/World/Lighting/DayNightLighting.asset (DayNightLightingConfig: perfiles + DayNightConfig)
//   Assets/_Game/Scenes/Mar.unity: objeto raíz "LuzDiaNoche" con DayNightLighting (config, luz "Sol", Global Volume,
//     renderer del agua). Solo añade o ajusta ese objeto: no toca el resto de la escena ni los .mat.
// Run(): crea lo que falta y CONSERVA los valores de los perfiles que ya existen (tuning a mano).
// ResetProfiles(): igual, pero vuelve a escribir los valores de style.md en los 5 perfiles.
// Idempotente. No depende de otros builders. MarBuilder rehace Mar.unity: después de él, volver a ejecutar este.
// Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Lighting/LightingBuilder.cs" --entry "LightingBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar vuelve a abrir Bootstrap.

using System.IO;
using System.Linq;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class LightingBuilder
{
    const string DataDir = "Assets/_Game/Data/World/Lighting";
    const string ConfigPath = DataDir + "/DayNightLighting.asset";
    const string CycleConfigPath = "Assets/_Game/Data/Cycle/DayNightConfig.asset";
    const string MarPath = "Assets/_Game/Scenes/Mar.unity";
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string RootName = "LuzDiaNoche";

    public static string Run() => Build(false);

    public static string ResetProfiles() => Build(true);

    // Solo reescribe los valores de los 5 perfiles (sin tocar escenas). Se puede usar en Play para ajustar.
    public static string RefreshProfileValues()
    {
        var log = new System.Text.StringBuilder();
        EnsureFolder(DataDir);
        Profile("LP_Amanecer", true, FillDawn, log);
        Profile("LP_Dia", true, FillDay, log);
        Profile("LP_Atardecer", true, FillDusk, log);
        Profile("LP_Noche", true, FillNight, log);
        Profile("LP_NieblaEspesa", true, FillThickFog, log);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static string Build(bool resetValues)
    {
        var log = new System.Text.StringBuilder();
        if (EditorSceneManager.GetActiveScene().isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        EnsureFolder(DataDir);
        var dawn = Profile("LP_Amanecer", resetValues, FillDawn, log);
        var day = Profile("LP_Dia", resetValues, FillDay, log);
        var dusk = Profile("LP_Atardecer", resetValues, FillDusk, log);
        var night = Profile("LP_Noche", resetValues, FillNight, log);
        var thick = Profile("LP_NieblaEspesa", resetValues, FillThickFog, log);

        var config = AssetDatabase.LoadAssetAtPath<DayNightLightingConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<DayNightLightingConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            log.AppendLine("DayNightLighting creado");
        }
        config.dawn = dawn;
        config.day = day;
        config.dusk = dusk;
        config.night = night;
        config.fallback = day;
        config.thickFog = thick;
        config.cycleConfig = AssetDatabase.LoadAssetAtPath<DayNightConfig>(CycleConfigPath);
        if (config.cycleConfig == null) log.AppendLine("AVISO: no existe " + CycleConfigPath + " (ejecuta CycleBuilder)");
        if (resetValues) config.horizonFadeDegrees = 6f;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();

        // --- Escena Mar ---
        var scene = EditorSceneManager.OpenScene(MarPath, OpenSceneMode.Single);
        config = AssetDatabase.LoadAssetAtPath<DayNightLightingConfig>(ConfigPath);
        var roots = scene.GetRootGameObjects();
        var root = roots.FirstOrDefault(r => r.name == RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            log.AppendLine(RootName + " creado");
        }
        else
        {
            log.AppendLine(RootName + " ya existía: se actualiza");
        }
        foreach (var other in roots.SelectMany(r => r.GetComponentsInChildren<DayNightLighting>(true)))
        {
            if (other.gameObject == root) continue;
            log.AppendLine("Borrado DayNightLighting sobrante en " + other.gameObject.name);
            Object.DestroyImmediate(other);
        }

        var lighting = root.GetComponent<DayNightLighting>();
        if (lighting == null) lighting = root.AddComponent<DayNightLighting>();

        var sun = RenderSettings.sun;
        if (sun == null)
            sun = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional);
        var volume = roots.SelectMany(r => r.GetComponentsInChildren<Volume>(true)).FirstOrDefault(v => v.isGlobal);
        var sea = roots.SelectMany(r => r.GetComponentsInChildren<SeaSurface>(true)).FirstOrDefault();
        var water = sea != null ? sea.GetComponentInChildren<Renderer>(true) : null;

        var so = new SerializedObject(lighting);
        so.FindProperty("config").objectReferenceValue = config;
        so.FindProperty("mainLight").objectReferenceValue = sun;
        so.FindProperty("volume").objectReferenceValue = volume;
        so.FindProperty("waterRenderer").objectReferenceValue = water;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine($"Referencias: luz={(sun ? sun.name : "NINGUNA")} volume={(volume ? volume.name : "NINGUNO")} agua={(water ? water.name : "NINGUNA")}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Mar.unity guardada");

        EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        log.AppendLine("Bootstrap abierta de nuevo");
        return log.ToString();
    }

    // ---------- Valores (docs/design/style.md §1.1-1.3 y §1.11) ----------

    static void FillDawn(LightingProfile p)
    {
        // Amanecer: rosado y suave; la niebla lila se retira hacia la del día
        p.blendToNextFrom = 0f;
        p.body = CelestialBody.Sun;
        p.lightColor = Hex("#FFB38A"); p.lightIntensity = 0.8f; p.shadowStrength = 0.6f;
        p.elevation = 10f; p.azimuth = 260f;
        p.ambientSky = Hex("#8D93B8"); p.ambientEquator = Hex("#B39EB0"); p.ambientGround = Hex("#6F7290"); p.ambientIntensity = 1f;
        p.fogColor = Hex("#C4B4C4"); p.fogStart = 28f; p.fogEnd = 170f;
        p.skyZenith = Hex("#4A5A8C"); p.skyHorizon = Hex("#FF9A92"); // objetivo #F4A6A0 tras el tonemapping
        p.skyDiscColor = Hex("#FFB38A"); p.skyDiscSize = 0.0007f; p.skyDiscGlow = 0.45f;
        p.waterShallow = Hex("#3B5C78"); p.waterDeep = Hex("#2E4A66"); p.waterFoam = Hex("#E2D2DA"); p.waterSpecular = 0.25f;
        p.postExposure = 0.4f; p.colorFilter = Hex("#FFF6F4"); p.saturation = 0f;
    }

    static void FillDay(LightingProfile p)
    {
        // Día: cálido y abierto (valores de F1-05); mantiene el día hasta el 80 % y luego va hacia el atardecer
        p.blendToNextFrom = 0.8f;
        p.body = CelestialBody.Sun;
        p.lightColor = Hex("#FFE2B8"); p.lightIntensity = 1f; p.shadowStrength = 0.8f;
        p.elevation = 50f; p.azimuth = 215f;
        p.ambientSky = Hex("#9FC3C9"); p.ambientEquator = Hex("#9FC3C9"); p.ambientGround = Hex("#8AA9AE"); p.ambientIntensity = 1f;
        p.fogColor = Hex("#C9D6DC"); p.fogStart = 40f; p.fogEnd = 250f;
        p.skyZenith = Hex("#5FB4C9"); p.skyHorizon = Hex("#FFAF7E"); // objetivo #F2C9A0 (ver Mar.md)
        p.skyDiscColor = Hex("#FFE2B8"); p.skyDiscSize = 0.0006f; p.skyDiscGlow = 0.35f; // F1-05 usaba 0,006: con el sol bajo se veía enorme
        p.waterShallow = Hex("#2A9D9A"); p.waterDeep = Hex("#1F6F7A"); p.waterFoam = Hex("#E8F4F0"); p.waterSpecular = 0.25f;
        p.postExposure = 0.4f; p.colorFilter = Color.white; p.saturation = 0f;
    }

    static void FillDusk(LightingProfile p)
    {
        // Atardecer: más naranja; la niebla lila se acerca. Mantiene el naranja un 30 % y se oscurece hacia la noche
        p.blendToNextFrom = 0.3f;
        p.body = CelestialBody.Sun;
        p.lightColor = Hex("#FF9E6B"); p.lightIntensity = 0.9f; p.shadowStrength = 0.7f;
        p.elevation = 10f; p.azimuth = 160f;
        p.ambientSky = Hex("#8584AA"); p.ambientEquator = Hex("#B48C86"); p.ambientGround = Hex("#5C5F7E"); p.ambientIntensity = 1f;
        p.fogColor = Hex("#B9A4B0"); p.fogStart = 30f; p.fogEnd = 180f;
        p.skyZenith = Hex("#3E4A7A"); p.skyHorizon = Hex("#FF8640"); // objetivo #F08A4B tras el tonemapping
        p.skyDiscColor = Hex("#FF9E6B"); p.skyDiscSize = 0.0008f; p.skyDiscGlow = 0.5f;
        p.waterShallow = Hex("#3B5C78"); p.waterDeep = Hex("#2A4360"); p.waterFoam = Hex("#E6C9BC"); p.waterSpecular = 0.3f;
        p.postExposure = 0.4f; p.colorFilter = Hex("#FFF2EA"); p.saturation = 0f;
    }

    static void FillNight(LightingProfile p)
    {
        // Noche: fría y azul; luna pálida de intensidad baja. Ambiente nunca más oscuro que #2C3E5C.
        // Mantiene la noche hasta el 85 % y luego se aclara hacia el amanecer
        p.blendToNextFrom = 0.85f;
        p.body = CelestialBody.Moon;
        p.lightColor = Hex("#8FA8CC"); p.lightIntensity = 0.6f; p.shadowStrength = 0.5f;
        p.elevation = 35f; p.azimuth = 200f;
        // Más claro y menos saturado que el mínimo #2C3E5C: con un ambiente tan azul el rojo del jugador 1 salía casi negro
        p.ambientSky = Hex("#6A7FA0"); p.ambientEquator = Hex("#56688A"); p.ambientGround = Hex("#45536E"); p.ambientIntensity = 1f;
        p.fogColor = Hex("#33445C"); p.fogStart = 15f; p.fogEnd = 90f;
        p.skyZenith = Hex("#0E1726"); p.skyHorizon = Hex("#2A3A52");
        p.skyDiscColor = Hex("#C8D6EA"); p.skyDiscSize = 0.0005f; p.skyDiscGlow = 0.2f;
        p.waterShallow = Hex("#0F2233"); p.waterDeep = Hex("#0B1A29"); p.waterFoam = Hex("#2E4866"); p.waterSpecular = 0.15f; // espuma apagada; el brillo (#5C7A9E) lo da el destello de la luna
        p.postExposure = 0.4f; p.colorFilter = Color.white; p.saturation = 0f;
    }

    static void FillThickFog(LightingProfile p)
    {
        // Humor "Niebla espesa" (F5-06): la noche con la niebla más clara y más cerca. Solo dato
        FillNight(p);
        p.blendToNextFrom = 0f;
        p.fogColor = Hex("#4A5A70"); p.fogStart = 8f; p.fogEnd = 45f;
        p.skyHorizon = Hex("#4A5A70");
    }

    // ---------- Utilidades ----------

    static LightingProfile Profile(string name, bool reset, System.Action<LightingProfile> fill, System.Text.StringBuilder log)
    {
        var path = DataDir + "/" + name + ".asset";
        var p = AssetDatabase.LoadAssetAtPath<LightingProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<LightingProfile>();
            fill(p);
            AssetDatabase.CreateAsset(p, path);
            log.AppendLine(name + " creado");
        }
        else if (reset)
        {
            fill(p);
            EditorUtility.SetDirty(p);
            log.AppendLine(name + " reescrito con los valores de style.md");
        }
        else
        {
            log.AppendLine(name + " ya existía: se conservan sus valores");
        }
        return p;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
