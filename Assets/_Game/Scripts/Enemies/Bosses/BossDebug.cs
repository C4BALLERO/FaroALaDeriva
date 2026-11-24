using System.Collections.Concurrent;
using System.IO;
using System.Text;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Herramientas de prueba de los jefes (F3-14). Las que cambian algo solo funcionan en el host. Para "script eval":
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.Dump()              // cualquiera: jefes, vida, fase, ataque, marcas, material
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.StartBossNight(5)   // host: día 5 y Noche (la oleada con el jefe)
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.SkipToBoss()        // host: reloj de la oleada justo antes del jefe
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.Spawn(0)            // host: el jefe de la noche 5 ya, en el rumbo dado
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.SetHealth01(0.45f)  // host: deja la vida en esa fracción (daño Debug)
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.Damage(100)         // host: daño Debug
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.KillAsPlayer()      // host: la remata un jugador (botín y aviso de victoria)
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.Stats()             // host: golpes, lluvias, invocadas, daño del núcleo...
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.Capture("medusa-fase1.png") // captura en docs/adjuntos (Play)
    //   FaroALaDeriva.Enemies.Bosses.BossDebug.SendToClones("Dump")         // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Stats, StartBossNight(a), SkipToBoss, Spawn(a), SetHealth01(a), Damage(a), KillAsPlayer,
    //      Capture:<archivo>; en un clon las de host se rechazan)
    public static class BossDebug
    {
        // Escribe en consola cada ataque resuelto en el host.
        public static bool LogAttacks = true;

        public static string Dump()
        {
            if (BossPhases.Active.Count == 0) return "sin jefes";
            var sb = new StringBuilder();
            foreach (var boss in BossPhases.Active)
            {
                if (boss == null || boss.Object == null || !boss.Object.IsValid) continue;
                var peer = boss.Runner.IsServer ? "host" : "cliente";
                sb.AppendLine($"[{peer} tick {boss.Runner.Tick.Raw}] {boss.Describe()}");
                var p = boss.transform.position;
                var faro = LighthouseState.Instance != null ? LighthouseState.Instance.transform : null;
                var local = faro != null ? faro.InverseTransformPoint(p) : p;
                var flat = new Vector2(local.x, local.z);
                sb.AppendLine($"  pos ({p.x:F1},{p.y:F2},{p.z:F1}) a {flat.magnitude:F2} m del faro, rumbo local {LighthouseDeckLayout.BearingOf(flat):F0}°");
                var behaviour = boss.GetComponent<MedusaMadreBehaviour>();
                if (behaviour != null && boss.HasStateAuthority) sb.AppendLine("  " + behaviour.Describe());
                var visual = boss.GetComponent<EnemyVisual>();
                var medusaVisual = boss.GetComponent<MedusaMadreVisual>();
                var animator = boss.GetComponentInChildren<Animator>();
                var renderer = boss.GetComponentInChildren<Renderer>(); // SkinnedMeshRenderer desde el modelo de Blender
                sb.AppendLine($"  material base {(visual != null && visual.BaseMaterial != null ? visual.BaseMaterial.name : "-")}, " +
                              $"renderer {(renderer != null && renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "-")}, " +
                              $"Animator Phase2={(animator != null && animator.GetBool("Phase2"))}, " +
                              $"marcas visibles {(medusaVisual != null ? medusaVisual.VisibleMarkers : 0)}, " +
                              $"proyectiles {(medusaVisual != null ? medusaVisual.VisibleOrbs : 0)}");
            }
            return sb.ToString();
        }

        public static string Stats()
        {
            return $"golpes {MedusaMadreBehaviour.HostSlams} ({MedusaMadreBehaviour.HostSlamPlayerHits} a guardafaros), " +
                   $"lluvias {MedusaMadreBehaviour.HostRains} ({MedusaMadreBehaviour.HostRainPlayerHits} a guardafaros), " +
                   $"invocadas {MedusaMadreBehaviour.HostSummoned}, integridad quitada {MedusaMadreBehaviour.HostIntegrityDamage:F1}, " +
                   $"daño recibido: núcleo {MedusaMadreBehaviour.HostCoreDamage:F0}, armas {MedusaMadreBehaviour.HostTentacleDamage:F0}";
        }

        public static string ResetStats()
        {
            MedusaMadreBehaviour.ResetHostStats();
            return "medidas del jefe a cero";
        }

        public static string StartBossNight(int night = 5) => WaveDebug.StartNight(night);

        public static string SkipToBoss()
        {
            var director = NightWaveDirector.Instance;
            if (director == null || director.Object == null || !director.Object.IsValid) return "sin NightWaveDirector";
            if (!director.HasStateAuthority) return "rechazado: SkipToBoss solo en el host";
            var wave = director.CurrentWave;
            if (wave == null || wave.boss == null || !wave.boss.enabled) return "la oleada en curso no tiene jefe";
            var skipped = director.HostSkipTo(wave.boss.time - 0.5f);
            return $"reloj de la oleada +{skipped:0.0} s (jefe a los {wave.boss.time:0} s)";
        }

        public static string Spawn(float bearing = 0f, int night = 5)
        {
            var director = NightWaveDirector.Instance;
            var enemies = EnemyDirector.Instance;
            if (director == null || enemies == null) return "sin directores";
            if (!director.HasStateAuthority) return "rechazado: Spawn solo en el host";
            var prefab = director.BossPrefabFor(night);
            if (prefab == null) return $"la noche {night} no tiene prefab de jefe";
            var data = director.Schedule.GetForNight(night, out _);
            var brain = enemies.HostSpawnAtSea(prefab, bearing, data.boss.distance > 0f ? data.boss.distance : 13.5f);
            if (brain == null) return "no sale (límite de ecos lleno)";
            director.HostRegisterWaveEnemy(brain);
            return $"{brain.name} aparece en el rumbo {bearing:0}°";
        }

        public static string SetHealth01(float fraction)
        {
            var brain = HostBoss(out var error);
            if (brain == null) return error;
            var amount = brain.Health - Mathf.Clamp01(fraction) * brain.MaxHealth;
            if (amount <= 0f) return $"ya tiene {brain.Health:F0}/{brain.MaxHealth:F0}";
            brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug));
            return $"{brain.name}: vida {brain.Health:F0}/{brain.MaxHealth:F0}";
        }

        public static string Damage(float amount)
        {
            var brain = HostBoss(out var error);
            if (brain == null) return error;
            brain.ApplyDamage(amount, new DamageSource(DamageKind.Debug));
            return $"{brain.name}: vida {brain.Health:F0}/{brain.MaxHealth:F0}";
        }

        // Golpe final de un jugador (el primero que encuentre): botín a todos y aviso de victoria.
        public static string KillAsPlayer()
        {
            var brain = HostBoss(out var error);
            if (brain == null) return error;
            var targets = EnemyTargeting.Get(brain.Runner);
            if (targets.Count == 0) return "sin jugadores";
            brain.ApplyDamage(brain.Health + 1f, new DamageSource(DamageKind.Melee, targets[0].Object, brain.transform.position));
            return $"{brain.name} rematada por {targets[0].Object.InputAuthority} (estado {brain.State})";
        }

        public static string Capture(string fileName)
        {
            if (!Application.isPlaying) return "solo en Play";
            var root = FindProjectRoot();
            if (root == null) return "no encuentro docs/adjuntos";
            var path = Path.Combine(root, "docs", "adjuntos", fileName);
            ScreenCapture.CaptureScreenshot(path);
            return "captura pedida: " + path;
        }

        // Raíz del proyecto (también desde un clon de MPPM, que vive dentro de Library/).
        private static string FindProjectRoot()
        {
            var dir = new DirectoryInfo(Application.dataPath);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "docs", "adjuntos"))) return dir.FullName;
                dir = dir.Parent;
            }
            return null;
        }

        private static EnemyBrain HostBoss(out string error)
        {
            error = null;
            foreach (var boss in BossPhases.Active)
            {
                if (boss == null || boss.Object == null || !boss.Object.IsValid || boss.Brain == null || boss.Brain.IsDead) continue;
                if (!boss.HasStateAuthority)
                {
                    error = "rechazado: solo en el host";
                    return null;
                }
                return boss.Brain;
            }
            error = "sin jefe vivo";
            return null;
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<BossDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<BossDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new BossDebugMppmCommand { Command = command, A = a });
            return $"enviado a los clones: {command}({a})";
        }

        internal static void Enqueue(BossDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama NightWaveDirector.Render en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                var name = command.Command ?? string.Empty;
                if (name.StartsWith("Capture:"))
                {
                    result = Capture(name.Substring("Capture:".Length));
                }
                else
                {
                    switch (name)
                    {
                        case "Dump": result = Dump(); break;
                        case "Stats": result = Stats(); break;
                        case "StartBossNight": result = StartBossNight(Mathf.RoundToInt(command.A)); break;
                        case "SkipToBoss": result = SkipToBoss(); break;
                        case "Spawn": result = Spawn(command.A); break;
                        case "SetHealth01": result = SetHealth01(command.A); break;
                        case "Damage": result = Damage(command.A); break;
                        case "KillAsPlayer": result = KillAsPlayer(); break;
                        default: result = "orden desconocida"; break;
                    }
                }
                Debug.Log($"[BossDebug][MPPM] {name}({command.A}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de los jefes enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class BossDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;

        public override void Execute()
        {
            Debug.Log($"[BossDebug][MPPM] recibido {Command}({A})");
            BossDebug.Enqueue(this);
        }
    }
#endif
}
