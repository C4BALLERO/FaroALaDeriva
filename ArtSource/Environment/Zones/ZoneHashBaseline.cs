// Faro a la Deriva - F4-04: huella de las islas y nodos de la Zona 1 para comprobar que el paso de zona no cambia nada
// en la Zona 1. Calcula el hash de IslandGenerator y de ResourceNodePlacer para las semillas 1..N con la config de la
// Zona 1 y escribe una línea por semilla en un archivo. Comparar dos archivos (antes / después) con Compare.
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Environment/Zones/ZoneHashBaseline.cs" --entry "ZoneHashBaseline.Write" --args "<ruta.txt>" ...
// Vive fuera de Assets/ (no entra en la build).

using System.IO;
using System.Linq;
using System.Text;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.ResourceNodes;
using UnityEditor;
using UnityEngine;

public static class ZoneHashBaseline
{
    const string ConfigPath = "Assets/_Game/Data/World/IslandGenConfig.asset";
    const string LayoutPath = "Assets/_Game/Data/ResourceNodes/ResourceNodeLayout.asset";

    public static string Write(string path, int seeds = 300)
    {
        var config = AssetDatabase.LoadAssetAtPath<IslandGenConfig>(ConfigPath);
        var layout = AssetDatabase.LoadAssetAtPath<ResourceNodeLayout>(LayoutPath);
        var holder = new GameObject("TmpHashIslands").transform;
        var sea = new GameObject("TmpHashSea").transform;
        var sb = new StringBuilder();
        try
        {
            for (var seed = 1; seed <= seeds; seed++)
            {
                var islands = IslandGenerator.Generate(seed, config, holder, false);
                var nodes = ResourceNodePlacer.Place(seed, islands.Islands, config, layout, sea);
                sb.AppendLine($"{seed} 0x{islands.Hash:X16} 0x{nodes.Hash:X16}");
                foreach (Transform child in holder.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
                foreach (Transform child in sea.Cast<Transform>().ToList()) Object.DestroyImmediate(child.gameObject);
                foreach (var mesh in islands.Meshes) Object.DestroyImmediate(mesh);
            }
        }
        finally
        {
            Object.DestroyImmediate(holder.gameObject);
            Object.DestroyImmediate(sea.gameObject);
        }
        File.WriteAllText(path, sb.ToString());
        return $"{seeds} semillas escritas en {path}";
    }

    public static string Compare(string a, string b)
    {
        var la = File.ReadAllLines(a);
        var lb = File.ReadAllLines(b);
        var diff = 0;
        for (var i = 0; i < Mathf.Min(la.Length, lb.Length); i++)
        {
            if (la[i] != lb[i]) diff++;
        }
        return $"{la.Length} / {lb.Length} líneas, {diff} distintas";
    }
}
