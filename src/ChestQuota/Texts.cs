using System;
using RoR2;

namespace ChestQuota
{
    /// <summary>
    /// Testi in italiano o inglese, secondo la lingua del gioco dell'host.
    /// La lingua degli altri giocatori non viene trasmessa, quindi l'host non può conoscerla.
    /// </summary>
    internal static class Texts
    {
        private static bool IsItalian =>
            string.Equals(Language.currentLanguageName, "it", StringComparison.OrdinalIgnoreCase);

        public static string HudChestsLeft(int count) =>
            IsItalian ? $"Casse rimaste: {count}" : $"Chests left: {count}";

        public static string HudPlayer(string name, int count, int free)
        {
            string text = IsItalian
                ? $"{name}: {count} {(count == 1 ? "rimanente" : "rimanenti")}"
                : $"{name}: {count} left";
            return free > 0 ? $"{text} (+{free})" : text;
        }

        public static string ChatCradleBlocked() => IsItalian
            ? "Hai già aperto la tua parte di Culle del Vuoto."
            : "You have already opened your share of Void Cradles.";

        /// <param name="count">Casse garantite ancora da aprire.</param>
        /// <param name="free">Casse in più, per chi arriva prima.</param>
        public static string ChatRemaining(int count, int free)
        {
            if (IsItalian)
            {
                string text = count == 0 ? "Hai finito le tue casse."
                    : count == 1 ? "Ti manca 1 cassa da aprire."
                    : $"Ti mancano {count} casse da aprire.";
                return free > 0 ? $"{text} Extra per chi arriva prima: {free}." : text;
            }

            string english = count == 0
                ? "You have opened all your chests."
                : $"You have {count} {(count == 1 ? "chest" : "chests")} left to open.";
            return free > 0 ? $"{english} Extra, first come first served: {free}." : english;
        }
    }
}
