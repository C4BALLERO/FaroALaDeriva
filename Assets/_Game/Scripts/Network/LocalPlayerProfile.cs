using FaroALaDeriva.Player;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Preferencias locales del jugador (PlayerPrefs). Por ahora solo el nombre que pide al unirse.
    public static class LocalPlayerProfile
    {
        private const string NameKey = "FaroALaDeriva.PlayerName";

        // Nombre escrito en el menú, ya limpio ("" = usar el nombre por defecto del hueco).
        public static string RequestedName
        {
            get => PlayerNameRules.Sanitize(PlayerPrefs.GetString(Key, string.Empty));
            set
            {
                PlayerPrefs.SetString(Key, PlayerNameRules.Sanitize(value));
                PlayerPrefs.Save();
            }
        }

        private static string Key
        {
            get
            {
#if UNITY_EDITOR
                // Los clones de Multiplayer Play Mode comparten PlayerPrefs con el editor principal:
                // cada clon usa su propia clave (nombre de su carpeta Library/VP/mppmXXXX).
                if (MppmJoinSessionCommand.IsVirtualInstance)
                {
                    var cloneFolder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(Application.dataPath));
                    return $"{NameKey}.{cloneFolder}";
                }
#endif
                return NameKey;
            }
        }
    }
}
