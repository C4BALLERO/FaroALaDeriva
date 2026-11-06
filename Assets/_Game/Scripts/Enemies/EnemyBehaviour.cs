using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Comportamiento propio de un tipo de enemigo (como mucho uno por prefab). EnemyBrain lo consulta en el
    // host dentro de su FixedUpdateNetwork; por defecto no cambia nada de la IA base.
    [RequireComponent(typeof(EnemyBrain))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        // Punto al que ir mientras persigue (por defecto, el propio objetivo).
        public virtual Vector3 GetChaseDestination(EnemyBrain brain, EnemyTarget target)
        {
            return target.Position;
        }

        // Si puede empezar un ataque ahora (ya está en rango y sin cadencia pendiente).
        public virtual bool CanStartAttack(EnemyBrain brain, EnemyTarget target)
        {
            return true;
        }

        public virtual void OnAttackStarted(EnemyBrain brain, EnemyTarget target) { }

        // Cambió el objetivo (target.IsValid = false si lo perdió).
        public virtual void OnTargetChanged(EnemyBrain brain, EnemyTarget target) { }

        // Muere o desaparece: limpiar lo que tenga registrado.
        public virtual void OnBrainReset(EnemyBrain brain) { }
    }
}
