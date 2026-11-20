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
        Prop   // decoración de isla fija: campamento, restos (F3-11)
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
