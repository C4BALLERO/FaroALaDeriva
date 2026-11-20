using System;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Tabla de textos de la HUD y las ventanas (F2-10). Todos los textos visibles de la UI salen de aquí, no de los
    // scripts. Los formatos usan {0}, {1}... (string.Format). Asset: Assets/_Game/Data/UI/UiTexts.asset.
    [CreateAssetMenu(fileName = "UiTexts", menuName = "Faro a la Deriva/UI/UI Texts")]
    public class UiTexts : ScriptableObject
    {
        [Header("Vida y estamina")]
        public string healthLabel = "Vida";
        public string staminaLabel = "Estamina";
        [Tooltip("{0} actual, {1} máximo.")]
        public string barValueFormat = "{0} / {1}";
        public string soulLabel = "Alma";
        [Tooltip("{0} segundos.")]
        public string respawnFormat = "Reapareces en {0} s";

        [Header("Barra rápida")]
        [Tooltip("Etiqueta de tecla de cada ranura de la barra rápida (6).")]
        public string[] hotbarKeys = { "1", "2", "3", "4", "5", "6" };

        [Header("Aviso de interacción")]
        public string interactKey = "E";
        [Tooltip("{0} = nombre del objeto en uso.")]
        public string interactCloseFormat = "Cerrar {0}";

        [Header("Ventana de inventario")]
        public string inventoryTitle = "Inventario";
        public string backpackLabel = "Mochila";
        public string hotbarLabel = "Barra rápida (1–6)";
        public string inventoryHint = "Arrastra para mover o juntar · Clic derecho: partir la pila · Clic en la barra rápida: elegir · Tab, I o Esc: cerrar";
        public string closeButton = "X";

        [Header("Crafteo")]
        public string craftTitle = "Crafteo";
        public string craftButton = "Craftear";
        public string craftNeedStation = "Acércate a una mesa de trabajo y pulsa E para craftear.";
        [Tooltip("{0} = mesa, {1} = piso.")]
        public string craftAtStationFormat = "{0} · piso {1}";
        [Tooltip("{0} = piso, {1} = zona.")]
        public string recipeLockedFormat = "Bloqueada: piso {0}, zona {1}";
        [Tooltip("{0} = item, {1} = tienes, {2} = necesitas.")]
        public string ingredientFormat = "{0} {1}/{2}";
        public string noRecipes = "No hay recetas.";

        [Header("Cofre")]
        [Tooltip("{0} = jugadores con el cofre abierto.")]
        public string chestUsersFormat = "{0} usándolo";
        [Tooltip("{0} = ranuras ocupadas, {1} = ranuras totales.")]
        public string chestSlotsFormat = "Cofre ({0}/{1})";
        public string chestInventoryLabel = "Tu inventario";
        public string depositResourcesButton = "Guardar recursos";
        public string chestHint = "Clic: mover la pila · Clic derecho: la mitad · Arrastra entre cofre e inventario · E o Esc: cerrar";

        [Header("Tooltip")]
        public string categoryResource = "Recurso";
        public string categoryTool = "Herramienta";
        public string categoryWeapon = "Arma";
        public string categoryConsumable = "Consumible";
        [Tooltip("{0} = categoría, {1} = cantidad, {2} = pila máxima.")]
        public string tooltipMetaFormat = "{0} · {1}/{2}";

        [Header("Avisos: recolección")]
        [Tooltip("{0} = unidades, {1} = item.")]
        public string gatheredFormat = "+{0} {1}";
        [Tooltip("{0} = unidades, {1} = item, {2} = perdidas.")]
        public string gatheredLostFormat = "+{0} {1} (no caben {2})";
        [Tooltip("{0} = herramienta.")]
        public string needToolFormat = "Necesitas {0}";
        public string inventoryFull = "Inventario lleno";

        [Header("Avisos: combate")]
        [Tooltip("{0} = daño total.")]
        public string hitOneFormat = "-{0} a un eco";
        [Tooltip("{0} = daño total, {1} = ecos golpeados.")]
        public string hitManyFormat = "-{0} a {1} ecos";
        public string killOneSuffix = " · abatido";
        [Tooltip("{0} = abatidos.")]
        public string killManySuffix = " · {0} abatidos";
        public string beamSuffix = " · luz ×2";
        [Tooltip("Botín de un eco con el inventario lleno. {0} = unidades perdidas, {1} = item. " +
                 "Si cabe una parte se usa gatheredLostFormat.")]
        public string lootLostFormat = "Inventario lleno: se perdió {0} {1}";

        [Header("Avisos: crafteo")]
        [Tooltip("{0} = unidades, {1} = item.")]
        public string craftedFormat = "+{0} {1}";
        [Tooltip("{0} = receta.")]
        public string craftMissingFormat = "Faltan ingredientes para {0}";
        [Tooltip("{0} = receta.")]
        public string craftNoSpaceFormat = "Inventario lleno: no cabe {0}";
        public string craftNotAtStation = "Acércate a la mesa de trabajo";
        public string craftSoul = "Un Alma no puede craftear";
        [Tooltip("{0} = receta.")]
        public string craftLockedFormat = "{0}: receta bloqueada";
        public string craftUnknown = "Receta desconocida";

        [Header("Avisos: cofre")]
        [Tooltip("{0} = unidades, {1} = item.")]
        public string depositedFormat = "{0} {1} al cofre";
        [Tooltip("{0} = unidades, {1} = item.")]
        public string withdrawnFormat = "+{0} {1} del cofre";
        [Tooltip("{0} = unidades.")]
        public string depositedResourcesFormat = "{0} recursos guardados";
        public string partialSuffix = " (no cabía todo)";
        public string storageEmptySlot = "Esa ranura ya está vacía";
        public string storageChestFull = "El cofre está lleno";
        public string storageInventoryFull = "Inventario lleno";
        public string storageTooFar = "Estás demasiado lejos del cofre";
        public string storageSoul = "Un Alma no puede usar el cofre";
        public string storageInvalidSlot = "Ranura no válida";
        public string storageNoChest = "El cofre ya no está";
        public string storageNothingToDeposit = "No llevas recursos";

        [Header("Avisos: ciclo día/noche (F2-11)")]
        [Tooltip("{0} = número de día.")]
        public string cycleDawnFormat = "Amanece · día {0}";
        public string cycleDay = "Es de día: sal a las islas";
        public string cycleDusk = "Anochece: vuelve al faro";
        [Tooltip("{0} = número de noche.")]
        public string cycleNightFormat = "Noche {0}";
        [Tooltip("{0} = segundos que faltan.")]
        public string cycleNightWarningFormat = "La noche llega en {0} s";

        [Header("Avisos: faro (F2-13)")]
        public string lighthouseFuelLow = "Combustible bajo";
        public string lighthouseOut = "El faro se ha apagado";
        public string lighthouseRelit = "El faro vuelve a brillar";
        public string lighthouseCollapse = "El faro se derrumba";

        [Header("Avisos: derrota (F3-09)")]
        [Tooltip("Faro apagado de noche: la Bruma empieza a dañar a quien esté en el faro.")]
        public string brumaFlood = "La Bruma inunda el faro";
        [Tooltip("La Bruma deja de dañar (recarga o amanecer).")]
        public string brumaRetreat = "La Bruma se retira del faro";
        [Tooltip("Integridad a 0. {0} = número de la noche perdida.")]
        public string nightLostFormat = "Se pierde la noche {0}…";
        [Tooltip("Tras la pausa, vuelta al amanecer. {0} = número de la noche que se repite.")]
        public string nightRetryFormat = "Se repite la noche {0} desde el amanecer";

        [Header("Avisos: ecos (F3-05)")]
        [Tooltip("Un Trepador empieza a subir por el faro. {0} = lado (sideNorth, sideSouth...).")]
        public string climberFormat = "Un Trepador sube por el lado {0}";
        public string sideNorth = "norte";
        public string sideEast = "este";
        public string sideSouth = "sur";
        public string sideWest = "oeste";

        [Header("Avisos: oleadas nocturnas (F3-06)")]
        [Tooltip("Al empezar la oleada si su WaveData no trae texto propio (intro).")]
        public string waveStartDefault = "La Bruma se acerca";
        [Tooltip("Sale una tanda de ecos. {0} = lado (sideNorth, sideSouth...).")]
        public string waveBatchFormat = "Ecos por el lado {0}";
        public string waveAllAround = "Ecos por todos los lados";
        [Tooltip("Al amanecer, si quedaban ecos de la oleada (se disuelven).")]
        public string waveEnd = "La Bruma se retira con el alba";

        [Header("Avisos: lámpara de aceite (F2-14)")]
        [Tooltip("{0} = combustible añadido (redondeado), {1} = unidades de Aceite de Luz.")]
        public string lampLoadedFormat = "+{0} combustible ({1} Aceite de Luz)";
        public string lampNoOil = "No tienes Aceite de Luz";
        public string lampFull = "El depósito está lleno";
        public string lampTooFar = "Estás demasiado lejos de la lámpara";
        public string lampSoul = "Un Alma no puede cargar la lámpara";
        public string lampNotReady = "La lámpara no responde";

        [Header("Avisos: linterna (F3-08)")]
        [Tooltip("Pulsa con la linterna sin carga ni Aceite de Luz: no enciende.")]
        public string flashlightNoOil = "La linterna necesita Aceite de Luz";
        [Tooltip("Se apaga encendida porque se acabó el Aceite de Luz.")]
        public string flashlightRanOut = "La linterna se apagó: no queda Aceite de Luz";

        [Header("Avisos: bote de remos (F3-10)")]
        public string boatBuilt = "Bote nuevo atado al faro";
        [Tooltip("Al botar uno con el máximo de botes en el mar: el más lejano vacío se pierde.")]
        public string boatBuiltReplacedNote = "Bote nuevo atado al faro (la corriente se llevó el más lejano)";
        public string boatNoMaterials = "Te falta material para el bote";
        public string boatBlocked = "Ya hay un bote atado al faro";
        public string boatAllInUse = "Todos los botes están en uso";
        public string boatTooFar = "Estás demasiado lejos del amarre";
        public string boatSoul = "Un Alma no puede construir";
        public string boatNotReady = "El amarre no responde";

        [Header("Avisos: pisos del faro (F3-12)")]
        [Tooltip("A todos al construirse un piso. {0} = número, {1} = nombre (Taller).")]
        public string floorBuiltFormat = "El faro crece: piso {0} {1}";
        public string floorNoMaterials = "Te falta material para el piso";
        public string floorAlreadyBuilt = "Ese piso ya está construido";
        public string floorNotNext = "Primero hay que construir el piso de abajo";
        public string floorTooFar = "Estás demasiado lejos de la obra";
        public string floorSoul = "Un Alma no puede construir";
        public string floorNotReady = "La obra no responde";

        [Header("Avisos: cofres de isla (F3-11)")]
        [Tooltip("{0} = lista de lo que entró (islandChestItemFormat separados por islandChestItemSeparator).")]
        public string islandChestLootFormat = "Cofre: {0}";
        [Tooltip("{0} = unidades, {1} = item.")]
        public string islandChestItemFormat = "+{0} {1}";
        public string islandChestItemSeparator = ", ";
        [Tooltip("Se añade si parte del botín no cupo y sigue en el cofre.")]
        public string islandChestLeftoverSuffix = " · el resto sigue en el cofre";
        public string islandChestFull = "Inventario lleno: el botín sigue en el cofre";
        public string islandChestEmpty = "El cofre está vacío";
        public string islandChestTooFar = "Estás demasiado lejos del cofre";
        public string islandChestSoul = "Un Alma no puede abrir cofres";
        public string islandChestNotReady = "El cofre no responde";

        // string.Format que no rompe la UI si alguien escribe mal un formato en el Inspector.
        public static string Format(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        public string CategoryName(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Tool: return categoryTool;
                case ItemCategory.Weapon: return categoryWeapon;
                case ItemCategory.Consumable: return categoryConsumable;
                default: return categoryResource;
            }
        }

        public string HotbarKey(int slot) =>
            hotbarKeys != null && slot >= 0 && slot < hotbarKeys.Length ? hotbarKeys[slot] : (slot + 1).ToString();
    }
}
