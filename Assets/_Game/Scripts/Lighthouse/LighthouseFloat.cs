using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Flotación del faro: sube, baja y se balancea con el oleaje.
    // Host autoritativo y sin NetworkTransform: la pose es una función pura del tick de red y del ancla
    // [Networked] que fija el host, así host y clientes calculan exactamente la misma pose en el mismo tick
    // (también al re-simular en el cliente) y no hay que enviarla ni interpolarla.
    // - BeforeTick (simulación, antes del FixedUpdateNetwork de todos): coloca el casco en la pose del tick
    //   para que los jugadores choquen y se apoyen en él (ver PlayerPlatformRider).
    // - Render (solo visual): pose en Runner.LocalRenderTime, el mismo tiempo con el que se dibujan el
    //   jugador local y el agua (_SeaTime), sin tirones.
    [RequireComponent(typeof(Rigidbody))]
    public class LighthouseFloat : NetworkBehaviour, IBeforeTick, IMovingPlatform
    {
        [SerializeField] private LighthouseFloatConfig config;

        // Punto y rumbo de reposo del faro (la deriva de fases futuras moverá el ancla desde el host).
        [Networked] public Vector3 AnchorPosition { get; private set; }
        [Networked] public float AnchorYaw { get; private set; }

        private Rigidbody _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.None;
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                AnchorPosition = transform.position;
                AnchorYaw = transform.eulerAngles.y;
            }
            else
            {
                // Proxy en el cliente: se simula para que BeforeTick coloque el casco también al predecir.
                Runner.SetIsSimulated(Object, true);
            }
            ApplyPose(TickTime(Runner.Tick));
        }

        void IBeforeTick.BeforeTick()
        {
            ApplyPose(TickTime(Runner.Tick));
            // Sin autoSyncTransforms: el collider debe estar en la pose del tick antes de mover jugadores.
            Physics.SyncTransforms();
        }

        public override void FixedUpdateNetwork()
        {
#if UNITY_EDITOR
            LogPose();
#endif
        }

        public override void Render()
        {
            ApplyPose(Runner.LocalRenderTime);
        }

        // Pose del faro en un instante de red (s desde el tick 0).
        public Pose EvaluatePose(double time)
        {
            var yaw = Quaternion.Euler(0f, AnchorYaw, 0f);
            var anchor = AnchorPosition;
            if (config == null)
            {
                return new Pose(anchor, yaw);
            }

            var r = config.sampleRadius;
            var forward = yaw * Vector3.forward * r;
            var right = yaw * Vector3.right * r;
            var center = SeaWaves.Height(anchor.x, anchor.z, time);
            var front = SeaWaves.Height(anchor.x + forward.x, anchor.z + forward.z, time);
            var back = SeaWaves.Height(anchor.x - forward.x, anchor.z - forward.z, time);
            var starboard = SeaWaves.Height(anchor.x + right.x, anchor.z + right.z, time);
            var port = SeaWaves.Height(anchor.x - right.x, anchor.z - right.z, time);

            // El casco promedia el mar bajo él: subida/bajada con la media, inclinación con la pendiente.
            var heave = (center + front + back + starboard + port) * 0.2f * config.heaveResponse;
            var pitch = -Mathf.Atan2(front - back, 2f * r) * Mathf.Rad2Deg * config.tiltResponse;
            var roll = Mathf.Atan2(starboard - port, 2f * r) * Mathf.Rad2Deg * config.tiltResponse;
            pitch = Mathf.Clamp(pitch, -config.maxTiltDegrees, config.maxTiltDegrees);
            roll = Mathf.Clamp(roll, -config.maxTiltDegrees, config.maxTiltDegrees);

            var position = anchor + Vector3.up * (config.restHeight + heave);
            var rotation = yaw * Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(roll, Vector3.forward);
            return new Pose(position, rotation);
        }

        // Pose del faro en un tick de simulación (la misma en host y clientes).
        public Pose EvaluatePoseAtTick(int tick)
        {
            return EvaluatePose(TickTime(tick));
        }

        public Vector3 MovePoint(Vector3 worldPoint, int fromTick, int toTick)
        {
            return MovePointAtTime(worldPoint, TickTime(fromTick), TickTime(toTick));
        }

        public Vector3 MovePointAtTime(Vector3 worldPoint, double fromTime, double toTime)
        {
            var from = EvaluatePose(fromTime);
            var to = EvaluatePose(toTime);
            var local = Quaternion.Inverse(from.rotation) * (worldPoint - from.position);
            return to.position + to.rotation * local;
        }

        private double TickTime(int tick)
        {
            return tick * (double)Runner.DeltaTime;
        }

        private void ApplyPose(double time)
        {
            var pose = EvaluatePose(time);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

#if UNITY_EDITOR
        // Solo editor: pose en ticks fijos (múltiplos de N) para comparar logs de host y cliente.
        private void LogPose()
        {
            if (config == null || config.editorLogEveryTicks <= 0 || !Runner.IsForward
                || Runner.Tick % config.editorLogEveryTicks != 0)
            {
                return;
            }
            var pose = EvaluatePose(TickTime(Runner.Tick));
            var euler = pose.rotation.eulerAngles;
            var peer = Runner.IsServer ? "Host" : "Client";
            Debug.Log($"[Faro][{peer}] tick={Runner.Tick.Raw} pos={pose.position.ToString("F4")} " +
                      $"pitch={NormalizeAngle(euler.x):F3} roll={NormalizeAngle(euler.z):F3} " +
                      $"seaH={SeaWaves.Height(AnchorPosition.x, AnchorPosition.z, TickTime(Runner.Tick)):F4}");
        }

        private static float NormalizeAngle(float angle)
        {
            angle = Mathf.Repeat(angle, 360f);
            return angle > 180f ? angle - 360f : angle;
        }
#endif
    }
}
