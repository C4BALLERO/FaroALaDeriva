using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Lighthouse;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Host: dónde pisa cada eco vivo en la cubierta, en el espacio local del faro. Se calcula una vez por tick y lo
    // comparten todas las trampas (DeckTrap). Reglas por tipo de eco (ver docs/design/Trampas.md):
    //   - Sobre la cubierta (Chispa de cubierta, Ahogado; Bebedor solo si baja a la cubierta: bebiendo o aturdido):
    //     contacto si el pivote está a la altura de la cubierta (TrapConfig.contactHeightBand).
    //   - Volando por encima (Bebedor de camino a la lámpara) o saltando el borde: no tocan.
    //   - Trepador pegado a la pared que asoma por el borde: contacto "de pared" en el punto del borde de la cubierta
    //     sobre él. Solo lo usan las púas (TrapData.hitsClimbers); la red está en el suelo y no lo atrapa.
    //   - Muertos, nadando o en una isla: no tocan.
    public static class TrapContacts
    {
        public struct Contact
        {
            public EnemyBrain Brain;
            public Vector2 Local;     // XZ local del faro
            public float BodyRadius;  // radio del cuerpo que cuenta para el contacto
            public bool OnWall;       // Trepador en la pared (punto del borde)
            public Vector3 World;     // centro del cuerpo en el mundo (luz, punto del impacto)
        }

        private static readonly List<Contact> s_contacts = new List<Contact>(32);
        private static int s_tick = int.MinValue;
        private static LighthouseFloat s_lighthouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_contacts.Clear();
            s_tick = int.MinValue;
            s_lighthouse = null;
        }

        // Faro (flotación) de la partida, o null si aún no está.
        public static LighthouseFloat Lighthouse
        {
            get
            {
                if (s_lighthouse != null && s_lighthouse.Object != null && s_lighthouse.Object.IsValid)
                {
                    return s_lighthouse;
                }
                s_lighthouse = null;
                var state = LighthouseState.Instance;
                if (state != null)
                {
                    s_lighthouse = state.GetComponent<LighthouseFloat>();
                }
                return s_lighthouse != null && s_lighthouse.Object != null && s_lighthouse.Object.IsValid ? s_lighthouse : null;
            }
        }

        // Contactos de este tick (se recalculan al cambiar de tick).
        public static IReadOnlyList<Contact> Get(TrapConfig config, int tick)
        {
            if (tick == s_tick)
            {
                return s_contacts;
            }
            s_tick = tick;
            s_contacts.Clear();
            var lighthouse = Lighthouse;
            if (config == null || config.deck == null || lighthouse == null)
            {
                return s_contacts;
            }
            var pose = lighthouse.EvaluatePoseAtTick(tick);
            var inverse = Quaternion.Inverse(pose.rotation);
            var deck = config.deck;
            var all = EnemyRegistry.All;
            for (var i = 0; i < all.Count; i++)
            {
                var brain = all[i];
                if (brain == null || brain.Object == null || !brain.Object.IsValid || brain.IsDead || brain.Data == null)
                {
                    continue;
                }
                var data = brain.Data;
                brain.GetHurtSphere(brain.transform.position, out var center, out _);
                if (brain.Behaviour is TrepadorBehaviour climber)
                {
                    // En la pared: solo cuenta si ya asoma por el borde (agarrado y a la altura de la cubierta)
                    if (!climber.IsAttached || climber.CurrentPhase == TrepadorBehaviour.Phase.Grab
                        || climber.WallHeight < deck.deckHeight + config.climberMinHeightAboveDeck)
                    {
                        continue;
                    }
                    var wall = climber.WallPointLocal;
                    var rim = LighthouseDeckLayout.ClampInsideOctagon(new Vector2(wall.x, wall.z), deck.walkApothem);
                    s_contacts.Add(new Contact
                    {
                        Brain = brain,
                        Local = rim,
                        BodyRadius = config.climberRimReach,
                        OnWall = true,
                        World = center
                    });
                    continue;
                }
                var local = inverse * (brain.transform.position - pose.position);
                var dy = local.y - deck.deckHeight;
                if (dy < config.contactHeightBand.x || dy > config.contactHeightBand.y)
                {
                    continue;
                }
                var xz = new Vector2(local.x, local.z);
                if (!LighthouseDeckLayout.InsideOctagon(xz, deck.walkApothem + 0.3f))
                {
                    continue;
                }
                s_contacts.Add(new Contact
                {
                    Brain = brain,
                    Local = xz,
                    BodyRadius = data.hurtboxRadius * config.bodyRadiusFactor,
                    OnWall = false,
                    World = center
                });
            }
            return s_contacts;
        }
    }
}
