using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Resultado de pedir colocar una trampa (lo devuelve el host al jugador por RPC).
    public enum TrapPlaceResult : byte
    {
        Ok = 0,
        NotHolding,   // no lleva esa trampa seleccionada en la barra rápida
        CannotAct,    // es Alma
        NoLighthouse, // el faro aún no está listo
        NotOnDeck,    // el jugador no está sobre la cubierta
        TooFar,       // la casilla está fuera de su alcance
        OutsideDeck,  // la casilla se sale de la barrera
        Blocked,      // la casilla pisa la torre, la lámpara, la mesa, el cofre o la escalera
        Occupied,     // ya hay una trampa en esa casilla
        LimitReached, // ya hay TrapConfig.maxTraps trampas
        SpawnFailed
    }

    // Rejilla de la cubierta del faro para las trampas (F4-09). Todo en el espacio local del faro: la casilla (x, z)
    // tiene su centro en (x · cellSize, deckHeight, z · cellSize). Funciones puras: las usan el host (validar) y el
    // jugador local (previsualizar) con los mismos datos.
    public static class TrapPlacement
    {
        // Casillas más allá de esto no existen (la cubierta mide unos 13 m): filtra peticiones absurdas.
        public const int MaxCellIndex = 16;

        public static Vector3 CellToLocal(TrapConfig config, Vector2Int cell)
        {
            var height = config.deck != null ? config.deck.deckHeight : 0f;
            return new Vector3(cell.x * config.cellSize, height, cell.y * config.cellSize);
        }

        public static Vector2 CellCenter(TrapConfig config, Vector2Int cell) =>
            new Vector2(cell.x * config.cellSize, cell.y * config.cellSize);

        public static Vector2Int LocalToCell(TrapConfig config, Vector2 localXZ) =>
            new Vector2Int(Mathf.RoundToInt(localXZ.x / config.cellSize), Mathf.RoundToInt(localXZ.y / config.cellSize));

        // Giro local de la trampa: de espaldas a la torre (mira hacia fuera). Solo visual.
        public static Quaternion CellRotation(TrapConfig config, Vector2Int cell)
        {
            var center = CellCenter(config, cell);
            var yaw = center.sqrMagnitude > 1e-4f ? LighthouseDeckLayout.BearingOf(center) : 0f;
            return Quaternion.Euler(0f, yaw, 0f);
        }

        // Si la casilla está dentro de la barrera, fuera de los obstáculos activos y libre de otras trampas.
        // 'floors' = pisos del faro (los obstáculos de la escalera del piso 2 solo cuentan con 2 pisos o más).
        public static TrapPlaceResult CheckCell(TrapConfig config, Vector2Int cell, int floors)
        {
            if (config == null || config.deck == null)
            {
                return TrapPlaceResult.NoLighthouse;
            }
            if (Mathf.Abs(cell.x) > MaxCellIndex || Mathf.Abs(cell.y) > MaxCellIndex)
            {
                return TrapPlaceResult.OutsideDeck;
            }
            var deck = config.deck;
            var center = CellCenter(config, cell);
            if (!LighthouseDeckLayout.InsideOctagon(center, deck.walkApothem - config.trapHalfSize))
            {
                return TrapPlaceResult.OutsideDeck;
            }
            if (HitsObstacle(config, deck.obstacles, center, floors) || HitsObstacle(config, config.extraObstacles, center, floors))
            {
                return TrapPlaceResult.Blocked;
            }
            var all = DeckTrap.All;
            for (var i = 0; i < all.Count; i++)
            {
                var trap = all[i];
                if (trap != null && trap.IsReady && trap.Cell == cell)
                {
                    return TrapPlaceResult.Occupied;
                }
            }
            return DeckTrap.ActiveCount >= config.maxTraps ? TrapPlaceResult.LimitReached : TrapPlaceResult.Ok;
        }

        private static bool HitsObstacle(TrapConfig config, List<DeckObstacle> obstacles, Vector2 center, int floors)
        {
            if (obstacles == null)
            {
                return false;
            }
            foreach (var obstacle in obstacles)
            {
                if (!obstacle.IsActive(floors))
                {
                    continue;
                }
                var clearance = obstacle.radius + config.trapHalfSize + config.obstacleMargin;
                if ((center - obstacle.Center).sqrMagnitude < clearance * clearance)
                {
                    return true;
                }
            }
            return false;
        }

        // Pies del jugador en el espacio local del faro: true si está sobre la cubierta (no en la torre alta, ni nadando).
        public static bool IsOnDeck(TrapConfig config, Vector3 localFeet)
        {
            if (config == null || config.deck == null)
            {
                return false;
            }
            var dy = localFeet.y - config.deck.deckHeight;
            return dy >= config.playerDeckBand.x && dy <= config.playerDeckBand.y
                   && LighthouseDeckLayout.InsideOctagon(new Vector2(localFeet.x, localFeet.z), config.deck.hullApothem);
        }

        // Casilla que apunta el jugador: aimDistance delante de sus pies en la dirección de la vista (yaw del mundo).
        public static Vector2Int AimCell(TrapConfig config, Pose lighthouse, Vector3 feet, float viewYaw)
        {
            var forward = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.forward;
            var world = feet + forward * config.aimDistance;
            var local = Quaternion.Inverse(lighthouse.rotation) * (world - lighthouse.position);
            return LocalToCell(config, new Vector2(local.x, local.z));
        }

        // Distancia en el plano (local) entre los pies del jugador y el centro de la casilla.
        public static float PlanarDistance(TrapConfig config, Vector3 localFeet, Vector2Int cell) =>
            Vector2.Distance(new Vector2(localFeet.x, localFeet.z), CellCenter(config, cell));

        public static string Describe(TrapPlaceResult result)
        {
            switch (result)
            {
                case TrapPlaceResult.Ok: return "colocada";
                case TrapPlaceResult.NotHolding: return "no llevas esa trampa en la mano";
                case TrapPlaceResult.CannotAct: return "como Alma no puedes colocar trampas";
                case TrapPlaceResult.NoLighthouse: return "el faro no está listo";
                case TrapPlaceResult.NotOnDeck: return "solo se colocan sobre la cubierta del faro";
                case TrapPlaceResult.TooFar: return "demasiado lejos";
                case TrapPlaceResult.OutsideDeck: return "fuera de la cubierta";
                case TrapPlaceResult.Blocked: return "ahí estorba";
                case TrapPlaceResult.Occupied: return "ya hay una trampa ahí";
                case TrapPlaceResult.LimitReached: return "no caben más trampas en el faro";
                default: return "no se pudo colocar";
            }
        }
    }
}
