namespace FaroALaDeriva.Storage
{
    // Resultado de una petición sobre el cofre (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum StorageResult : byte
    {
        Moved = 0,            // se movió todo lo pedido
        Partial = 1,          // se movió una parte: el resto no cabía y se quedó donde estaba
        EmptySlot = 2,        // la ranura de origen está vacía
        ChestFull = 3,        // no cabe nada en el cofre: sin cambios
        InventoryFull = 4,    // no cabe nada en el inventario: sin cambios
        TooFar = 5,           // fuera del alcance del cofre (medido en el host)
        Soul = 6,             // el Alma no usa el cofre
        InvalidSlot = 7,      // índice fuera de rango
        NoChest = 8,          // el cofre no existe en el host
        NothingToDeposit = 9  // "depositar recursos" sin recursos en el inventario
    }

    public enum StorageAction : byte
    {
        Deposit = 0,
        Withdraw = 1,
        DepositResources = 2
    }

    // Aviso de una petición para el jugador local (HUD, audio). Llega por RPC del host al que pidió.
    public readonly struct StorageNotice
    {
        public readonly StorageAction Action;
        public readonly StorageResult Result;
        public readonly ushort ItemId;
        public readonly int Moved;

        public StorageNotice(StorageAction action, StorageResult result, ushort itemId, int moved)
        {
            Action = action;
            Result = result;
            ItemId = itemId;
            Moved = moved;
        }

        public bool Success => Result == StorageResult.Moved || Result == StorageResult.Partial;

        public override string ToString() => $"{Action} {Result} item={ItemId} movidos={Moved}";
    }
}
