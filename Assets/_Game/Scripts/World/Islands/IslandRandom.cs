namespace FaroALaDeriva.World.Islands
{
    // PRNG determinista propio (SplitMix64) para la generación de islas.
    // No usa UnityEngine.Random ni System.Random: mismo resultado en cualquier plataforma y versión de .NET
    // con la misma semilla. Cada isla usa un stream derivado (Fork) para que cambiar una no desplace las demás.
    public sealed class IslandRandom
    {
        private ulong _state;

        public IslandRandom(ulong seed)
        {
            _state = seed;
        }

        // La semilla pasa por el mezclador: con semillas consecutivas el estado de SplitMix quedaría
        // desplazado un paso (secuencias iguales pero corridas) y salían islas repetidas.
        public IslandRandom(int seed) : this(Mix(unchecked((ulong)(uint)seed + 0x632BE59BD9B4E019UL)))
        {
        }

        private static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                return Mix(_state);
            }
        }

        // [0, 1) con 24 bits: exacto en float
        public float Value()
        {
            return (NextULong() >> 40) * (1f / 16777216f);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * Value();
        }

        // [min, maxExclusive)
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
            {
                return min;
            }
            return min + (int)(NextULong() % (ulong)(maxExclusive - min));
        }

        public bool Chance(float probability)
        {
            return Value() < probability;
        }

        // Stream independiente derivado de este (p. ej. uno por isla).
        public IslandRandom Fork(int salt)
        {
            unchecked
            {
                return new IslandRandom(Mix(NextULong() ^ ((ulong)(uint)salt * 0xD6E8FEB86659FD93UL)));
            }
        }
    }
}
