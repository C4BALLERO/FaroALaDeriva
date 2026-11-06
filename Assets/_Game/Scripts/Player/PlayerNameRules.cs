using System.Text;

namespace FaroALaDeriva.Player
{
    // Reglas del nombre de jugador. Las aplica el menú al escribir y el host al recibirlo (validación autoritativa).
    public static class PlayerNameRules
    {
        // Capacidad de NetworkString<_16> (PlayerIdentity.PlayerName): límite técnico del tipo de red.
        public const int MaxLength = 16;

        // Letras (con tildes y ñ), números, puntuación, símbolos y espacio.
        // Fuera: control, invisibles (formato), pares sustitutos (emoji; la fuente no los dibuja).
        public static bool IsAllowedChar(char c)
        {
            if (char.IsControl(c) || char.IsSurrogate(c))
            {
                return false;
            }
            return c == ' ' || char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c);
        }

        // Limpia un nombre: quita caracteres no permitidos, junta espacios, recorta y limita a MaxLength.
        // Devuelve "" si no queda nada (el host usa entonces el nombre por defecto del hueco).
        public static string Sanitize(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            // Forma compuesta: una "é" escrita como "e" + tilde combinante se queda como un solo carácter.
            raw = raw.Normalize(NormalizationForm.FormC);

            var builder = new StringBuilder(MaxLength);
            var pendingSpace = false;
            foreach (var c in raw)
            {
                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }
                if (!IsAllowedChar(c))
                {
                    continue;
                }
                if (pendingSpace)
                {
                    if (builder.Length + 1 >= MaxLength)
                    {
                        break;
                    }
                    builder.Append(' ');
                    pendingSpace = false;
                }
                builder.Append(c);
                if (builder.Length >= MaxLength)
                {
                    break;
                }
            }
            return builder.ToString();
        }
    }
}
