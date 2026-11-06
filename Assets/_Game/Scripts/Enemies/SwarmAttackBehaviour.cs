using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Enjambre (Chispa Gris): los que persiguen al mismo objetivo se reparten en un anillo a su alrededor y
    // atacan escalonados (como mucho groupMaxSimultaneousAttackers a la vez y groupAttackStagger entre el
    // inicio de dos ataques). Solo host: el grupo vive en memoria del host y no se sincroniza.
    public class SwarmAttackBehaviour : EnemyBehaviour
    {
        private sealed class Group
        {
            public readonly List<EnemyBrain> Members = new List<EnemyBrain>();
            public float LastAttackStart = float.NegativeInfinity;
        }

        private static readonly Dictionary<NetworkId, Group> Groups = new Dictionary<NetworkId, Group>();

        private NetworkId _groupId;

        public override Vector3 GetChaseDestination(EnemyBrain brain, EnemyTarget target)
        {
            var center = target.Position;
            var ring = brain.Data.groupRingRadius;
            if (!Groups.TryGetValue(_groupId, out var group) || group.Members.Count == 0)
            {
                return center;
            }
            // Orden estable por id: el primero marca el ángulo base y el resto se reparte a su alrededor
            var members = group.Members;
            members.Sort((a, b) => a.Object.Id.Raw.CompareTo(b.Object.Id.Raw));
            var index = members.IndexOf(brain);
            var leaderOffset = members[0].transform.position - center;
            leaderOffset.y = 0f;
            var baseAngle = leaderOffset.sqrMagnitude > 0.0001f ? Mathf.Atan2(leaderOffset.z, leaderOffset.x) : 0f;
            var angle = baseAngle + index * (Mathf.PI * 2f / members.Count);
            var slot = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ring;

            // Lejos del objetivo va directo hacia él; al acercarse ocupa su hueco del anillo
            var toTarget = center - brain.transform.position;
            toTarget.y = 0f;
            return toTarget.magnitude > ring * 4f ? center : slot;
        }

        public override bool CanStartAttack(EnemyBrain brain, EnemyTarget target)
        {
            if (!Groups.TryGetValue(_groupId, out var group))
            {
                return true;
            }
            var now = Now(brain);
            if (now - group.LastAttackStart < brain.Data.groupAttackStagger)
            {
                return false;
            }
            var attacking = 0;
            foreach (var member in group.Members)
            {
                if (member != brain && member.State == EnemyState.Attack) attacking++;
            }
            return attacking < brain.Data.groupMaxSimultaneousAttackers;
        }

        public override void OnAttackStarted(EnemyBrain brain, EnemyTarget target)
        {
            if (Groups.TryGetValue(_groupId, out var group))
            {
                group.LastAttackStart = Now(brain);
            }
        }

        public override void OnTargetChanged(EnemyBrain brain, EnemyTarget target)
        {
            Leave(brain);
            if (!target.IsValid)
            {
                return;
            }
            _groupId = target.Id;
            if (!Groups.TryGetValue(_groupId, out var group))
            {
                group = new Group();
                Groups.Add(_groupId, group);
            }
            if (!group.Members.Contains(brain)) group.Members.Add(brain);
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            Leave(brain);
        }

        private void Leave(EnemyBrain brain)
        {
            if (_groupId.IsValid && Groups.TryGetValue(_groupId, out var group))
            {
                group.Members.Remove(brain);
                if (group.Members.Count == 0) Groups.Remove(_groupId);
            }
            _groupId = default;
        }

        private static float Now(EnemyBrain brain) => brain.Runner.Tick.Raw * brain.Runner.DeltaTime;
    }
}
