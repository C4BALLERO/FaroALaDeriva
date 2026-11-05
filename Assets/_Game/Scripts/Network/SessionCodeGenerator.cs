using System.Text;

namespace FaroALaDeriva.Network
{
    // Genera y normaliza códigos de sala cortos (p. ej. "K7QXM").
    public static class SessionCodeGenerator
    {
        private static readonly System.Random Random = new System.Random();

        public static string Generate(NetworkSessionSettings settings)
        {
            var alphabet = settings.sessionCodeAlphabet;
            var builder = new StringBuilder(settings.sessionCodeLength);
            lock (Random)
            {
                for (int i = 0; i < settings.sessionCodeLength; i++)
                {
                    builder.Append(alphabet[Random.Next(alphabet.Length)]);
                }
            }
            return builder.ToString();
        }

        // Pasa a mayúsculas y quita espacios; null si el código no es válido.
        public static string Normalize(string raw, NetworkSessionSettings settings)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var code = raw.Trim().ToUpperInvariant();
            if (code.Length != settings.sessionCodeLength)
            {
                return null;
            }

            foreach (var c in code)
            {
                if (!char.IsLetterOrDigit(c))
                {
                    return null;
                }
            }
            return code;
        }
    }
}
