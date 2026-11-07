using System;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Receptor de los eventos de animación de un prefab visual (va en la raíz, junto al Animator).
    // Solo visual y local: sirve para sincronizar sonido, partículas o sacudida de cámara con el clip.
    // La lógica de red (daño, recolección) NO debe depender de estos eventos: el Animator usa
    // Cull Update Transforms y cada instancia los dispara en su propio tiempo.
    public class CharacterAnimationEvents : MonoBehaviour
    {
        // Momento de impacto del golpe (clip Attack, 45 % del clip).
        public event Action OnAttackImpact;

        // Lo llama el AnimationEvent "AttackImpact" del clip Guardafaro_Attack.
        public void AttackImpact()
        {
            OnAttackImpact?.Invoke();
        }
    }
}
