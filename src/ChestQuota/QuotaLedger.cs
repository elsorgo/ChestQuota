using System;
using System.Collections.Generic;
using System.Linq;

namespace ChestQuota
{
    /// <summary>
    /// Conti delle casse per un livello. Ognuno ha una parte garantita; le casse che avanzano dalla divisione
    /// (extra) vanno a chi arriva prima, una a testa. Chi resta senza extra è in credito di una cassa nel livello dopo.
    /// Non dipende da Unity né dal gioco, quindi è testabile da sola.
    /// </summary>
    public sealed class QuotaLedger<TPlayer> where TPlayer : class
    {
        private readonly HashSet<TPlayer> _roster;
        private readonly HashSet<TPlayer> _credit;
        private readonly Dictionary<TPlayer, int> _opened = new Dictionary<TPlayer, int>();
        private readonly int _baseShare;

        /// <param name="chestCount">Casse contate nel livello.</param>
        /// <param name="roster">Giocatori presenti a inizio livello.</param>
        /// <param name="credit">Chi è in credito di una cassa. Chi non è in <paramref name="roster"/> lo perde.</param>
        public QuotaLedger(int chestCount, IEnumerable<TPlayer> roster, IEnumerable<TPlayer> credit)
        {
            _roster = new HashSet<TPlayer>(roster);
            _credit = new HashSet<TPlayer>(credit);
            _credit.IntersectWith(_roster);
            ChestCount = chestCount;
            ChestsLeft = chestCount;

            // Prima si mettono da parte le casse dovute a chi è in credito, poi si divide il resto.
            _baseShare = _roster.Count == 0 ? 0 : Math.Max(0, chestCount - _credit.Count) / _roster.Count;
        }

        public int ChestCount { get; }

        public int ChestsLeft { get; private set; }

        public int PlayerCount => _roster.Count;

        /// <summary>Falso in solitaria o senza casse: in quel caso non si limita nessuno.</summary>
        public bool IsActive => PlayerCount > 1 && ChestCount > 0;

        /// <summary>Parte garantita. Chi entra a livello iniziato non ne ha: può prendere solo gli avanzi.</summary>
        public int GetShare(TPlayer player) =>
            _roster.Contains(player) ? _baseShare + (_credit.Contains(player) ? 1 : 0) : 0;

        public int GetOpened(TPlayer player) => _opened.TryGetValue(player, out int count) ? count : 0;

        /// <summary>Casse garantite ancora da aprire.</summary>
        public int GetShareLeft(TPlayer player) =>
            Math.Min(ChestsLeft, Math.Max(0, GetShare(player) - GetOpened(player)));

        /// <summary>Casse che il giocatore potrebbe aprire adesso oltre alla propria parte, se nessuno lo precede.</summary>
        /// <param name="isAbsent">Dice se un giocatore è morto o disconnesso: per lui non si tiene da parte nulla.</param>
        public int GetFree(TPlayer player, Func<TPlayer, bool> isAbsent)
        {
            List<TPlayer> others = _roster
                .Where(other => !ReferenceEquals(other, player) && !isAbsent(other))
                .ToList();
            int reservedShares = others.Sum(other => Math.Max(0, GetShare(other) - GetOpened(other)));
            int reservedWithExtra = others.Sum(other => Math.Max(0, GetShare(other) + 1 - GetOpened(other)));

            int shareLeft = GetShareLeft(player);
            int left = ChestsLeft - shareLeft;
            bool hasExtra = GetOpened(player) + shareLeft > GetShare(player);
            int free = 0;

            // Il primo extra lascia agli altri la loro parte. I successivi (casse di giocatori assenti)
            // lasciano a ognuno anche la possibilità di prendere un extra.
            while (left > (hasExtra ? reservedWithExtra : reservedShares))
            {
                free++;
                left--;
                hasExtra = true;
            }

            return free;
        }

        public bool CanOpen(TPlayer player, Func<TPlayer, bool> isAbsent) =>
            !IsActive || GetShareLeft(player) > 0 || GetFree(player, isAbsent) > 0;

        /// <param name="player">Null se non si sa chi l'ha aperta: la cassa è comunque consumata.</param>
        public void RecordOpen(TPlayer? player)
        {
            ChestsLeft--;
            if (player != null)
            {
                _opened[player] = GetOpened(player) + 1;
            }
        }

        /// <summary>Chi sarà in credito di una cassa nel prossimo livello.</summary>
        public IReadOnlyCollection<TPlayer> GetNextCredit()
        {
            if (!IsActive)
            {
                return new List<TPlayer>();
            }

            // Livello saltato, oppure casse insufficienti a saldare tutti: chi non ha riscosso resta in credito.
            if (ChestsLeft == ChestCount || ChestCount < _credit.Count)
            {
                return _credit.Where(player => GetOpened(player) == 0).ToList();
            }

            bool hadExtras = (ChestCount - _credit.Count) % PlayerCount != 0;
            bool someoneTookOne = _roster.Any(HasExtra);
            return hadExtras && someoneTookOne
                ? _roster.Where(player => !HasExtra(player)).ToList()
                : new List<TPlayer>();
        }

        private bool HasExtra(TPlayer player) => GetOpened(player) > GetShare(player);
    }
}
