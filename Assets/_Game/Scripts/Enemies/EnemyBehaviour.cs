using FaroALaDeriva.Combat;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Comportamiento propio de un tipo de enemigo (como mucho uno por prefab). EnemyBrain lo consulta en el
    // host dentro de su FixedUpdateNetwork; por defecto no cambia nada de la IA base.
    [RequireComponent(typeof(EnemyBrain))]
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        // true = el comportamiento mueve al eco él solo (sin NavMesh de isla, p. ej. el Trepador en el faro):
        // EnemyBrain no busca objetivo, no persigue ni ataca por su cuenta y llama a Simulate en cada tick (también
        // aturdido y muriendo). EnemyBrain sigue llevando la vida, el aturdido, la muerte, el botín y el Despawn.
        public virtual bool OwnsMovement => false;

        // Host: un tick de simulación cuando OwnsMovement. brain.State dice si está aturdido o muerto.
        public virtual void Simulate(EnemyBrain brain, float dt) { }

        // Aparece (también al salir del pool). En todas las instancias: reiniciar lo local aquí.
        public virtual void OnBrainSpawned(EnemyBrain brain) { }

        // Host: acaba de quedar aturdido (haz, linterna).
        public virtual void OnStunned(EnemyBrain brain) { }

        // Todas las instancias: evento propio enviado por el host con EnemyBrain.RaiseEvent (RPC fiable).
        public virtual void OnBrainEvent(EnemyBrain brain, byte code, byte arg) { }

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

        // ---------- Ganchos para jefes (F3-14); por defecto no cambian nada ----------

        // Host, al aparecer: multiplica EnemyData.maxHealth (p. ej. vida según el número de jugadores).
        public virtual float MaxHealthScale(EnemyBrain brain) => 1f;

        // Host: daño que de verdad recibe (0 = lo ignora: invulnerable mientras emerge o cambia de fase).
        public virtual float ModifyDamage(EnemyBrain brain, float amount, DamageSource source) => amount;

        // Host: acaba de morir (antes del botín). true = el comportamiento ya repartió el botín y EnemyBrain no da el suyo.
        public virtual bool OnDied(EnemyBrain brain, DamageSource source) => false;

        // Host: zona de daño más cercana a 'from' para las armas y la linterna (centro y radio en el mundo).
        // false = la de siempre (esfera de EnemyData.hurtboxRadius a bodyCenterHeight sobre los pies).
        public virtual bool TryGetHurtSphere(EnemyBrain brain, Vector3 from, out Vector3 center, out float radius)
        {
            center = default;
            radius = 0f;
            return false;
        }
    }
}
