using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    public enum IslandPieceKind
    {
        Base,  // terreno: playa de arena + cima de vegetación
        Rock,
        Palm,
        Bush,
        Coral, // coral del arrecife (F3-11)
        Prop,  // decoración de isla fija: campamento, restos (F3-11)
        // Zona 2 (F4-04): ruinas de ciudad y cementerio de barcos
        Wall,   // muro de ladrillo roto
        Column, // columna de piedra (en pie o caída)
        Slab,   // losas del suelo de la ciudad hundida
        Hull,   // casco varado y roto
        Mast,   // mástil con verga
        Ribs,   // costillar de un barco
        Cannon  // cañón de metal oxidado
    }

    // Pieza de layout de una isla procedural (base, roca, palmera, arbusto). Solo identifica la pieza:
    // la malla la genera IslandMeshes y la isla entera se combina con static batching al terminar.
    public class IslandPiece : MonoBehaviour
    {
        [SerializeField] private IslandPieceKind kind;

        public IslandPieceKind Kind => kind;

        public void Setup(IslandPieceKind pieceKind)
        {
            kind = pieceKind;
        }
    }
}
