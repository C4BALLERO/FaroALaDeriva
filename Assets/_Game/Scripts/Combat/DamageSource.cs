using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Origen del daño (para registros, efectos y, más adelante, reglas por tipo).
    public enum DamageKind
    {
        Unknown,
        Enemy,       // ecos y jefes
        Environment, // mar, caídas, peligros del mundo
        Debug,       // herramientas de prueba
        Melee,       // armas cuerpo a cuerpo del jugador (F3-07)
        LightBeam,   // haz del faro (F3-01): atacante = NetworkObject del faro, no da botín
        Bruma,       // la Bruma inunda el faro apagado (F3-09): atacante = NetworkObject del faro
        Trap,        // trampas de la cubierta (F4-09): atacante = NetworkObject de la trampa, no da botín
        Flare,       // bengala lanzada (F4-10): atacante = jugador que la lanzó (da botín si remata)
        Crossbow     // virote de la ballesta (F4-10): atacante = jugador que disparó
    }

    // Quién y dónde hizo el daño. Solo vive en el host durante la llamada: no se sincroniza.
    public readonly struct DamageSource
    {
        public readonly DamageKind Kind;
        // Objeto de red que golpea (puede ser null: entorno, depuración).
        public readonly NetworkObject Attacker;
        // Punto del impacto en el mundo (si HasPoint).
        public readonly Vector3 Point;
        public readonly bool HasPoint;

        public DamageSource(DamageKind kind, NetworkObject attacker = null)
        {
            Kind = kind;
            Attacker = attacker;
            Point = default;
            HasPoint = false;
        }

        public DamageSource(DamageKind kind, NetworkObject attacker, Vector3 point)
        {
            Kind = kind;
            Attacker = attacker;
            Point = point;
            HasPoint = true;
        }

        public override string ToString()
        {
            return Attacker != null ? $"{Kind} ({Attacker.name})" : Kind.ToString();
        }
    }
}
