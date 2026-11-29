using UnityEngine;

namespace FaroALaDeriva.World.Zones
{
    // Zonas de la campaña en orden y reglas comunes del paso de zona (F4-04).
    // Asset: Assets/_Game/Data/World/Zones/ZoneCatalog.asset (lo referencia ZoneDirector en Mar.unity).
    [CreateAssetMenu(fileName = "ZoneCatalog", menuName = "Faro a la Deriva/World/Zone Catalog")]
    public class ZoneCatalog : ScriptableObject
    {
        [Tooltip("Una por zona, en orden (Zona 1 primero).")]
        public ZoneProfile[] zones = new ZoneProfile[0];

        [Header("Cruce del borde")]
        [Tooltip("Segundos desde que el faro sale hacia el borde hasta que la Bruma está cerrada. El paso de zona espera a " +
                 "esto y a que el faro se pare (las islas cambian dentro de la niebla).")]
        [Min(1f)] public float fogInSeconds = 14f;
        [Tooltip("Segundos tras entrar en la zona en los que la niebla se abre y la luz termina de cambiar.")]
        [Min(0.1f)] public float revealSeconds = 14f;
        [Tooltip("Banco de Bruma del borde: color hacia el que tira la niebla (sRGB).")]
        public Color borderFogColor = new Color(0.45f, 0.51f, 0.56f);
        [Tooltip("Cuánto del color del banco se mezcla con el de la fase (0 = solo se acerca la niebla).")]
        [Range(0f, 1f)] public float borderFogColorMix = 0.4f;
        [Tooltip("Inicio y fin de la niebla lineal en lo más espeso del banco (m). Las islas nuevas salen a más de 22 m del centro del faro.")]
        public Vector2 borderFogRange = new Vector2(1f, 16f);
        [Tooltip("Cuánto se tiñe el cielo con la niebla en lo más espeso (0-1): el horizonte desaparece.")]
        [Range(0f, 1f)] public float borderSkyFog = 0.8f;

        [Header("Al entrar (host)")]
        [Tooltip("Jugadores a más de esta distancia del faro al cambiar de zona vuelven a su punto del faro: sus islas desaparecen.")]
        [Min(5f)] public float rescueDistance = 16f;

        [Header("Solo editor")]
        public bool logZones = true;

        public ZoneProfile Get(int zone)
        {
            if (zones == null) return null;
            foreach (var z in zones)
            {
                if (z != null && z.zone == zone) return z;
            }
            return null;
        }

        public int Count => zones != null ? zones.Length : 0;
    }
}
