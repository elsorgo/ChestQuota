using System;
using System.Collections.Generic;
using System.Linq;

namespace ChestQuota
{
    /// <summary>
    /// Divide oggetti "uno a testa": oltre la propria parte si va a giro, quindi nessuno ne prende un altro
    /// finché tutti i presenti non sono alla pari. Se non ce n'è almeno uno a testa, sono tutti liberi.
    /// Non dipende da Unity né dal gioco.
    /// </summary>
    public sealed class EvenShare<TPlayer> where TPlayer : class
    {
        private readonly HashSet<TPlayer> _roster;
        private readonly Dictionary<TPlayer, int> _opened = new Dictionary<TPlayer, int>();

        public EvenShare(IEnumerable<TPlayer> roster) => _roster = new HashSet<TPlayer>(roster);

        /// <param name="total">Oggetti nel livello, compresi quelli già aperti.</param>
        /// <param name="isAbsent">Dice se un giocatore è morto o disconnesso: non si aspetta che apra i suoi.</param>
        public bool CanOpen(TPlayer player, int total, Func<TPlayer, bool> isAbsent)
        {
            if (_roster.Count < 2 || total < _roster.Count)
            {
                return true;
            }

            int share = total / _roster.Count;
            int opened = GetOpened(player);
            if (_roster.Contains(player) && opened < share)
            {
                return true;
            }

            return _roster
                .Where(other => !ReferenceEquals(other, player) && !isAbsent(other))
                .All(other => GetOpened(other) >= Math.Max(share, opened));
        }

        public void RecordOpen(TPlayer player) => _opened[player] = GetOpened(player) + 1;

        public int GetOpened(TPlayer player) => _opened.TryGetValue(player, out int count) ? count : 0;
    }
}
