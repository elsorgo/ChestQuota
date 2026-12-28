using ChestQuota;
using Xunit;

public class QuotaLedgerTests
{
    private static readonly Func<string, bool> NobodyAbsent = _ => false;

    private static Func<string, bool> Absent(params string[] players) => players.Contains;

    /// <summary>Apre finché consentito, fino a <paramref name="wanted"/>; restituisce quante ne ha aperte.</summary>
    private static int Open(QuotaLedger<string> ledger, string player, int wanted, Func<string, bool>? absent = null)
    {
        int done = 0;
        while (done < wanted && ledger.ChestsLeft > 0 && ledger.CanOpen(player, absent ?? NobodyAbsent))
        {
            ledger.RecordOpen(player);
            done++;
        }

        return done;
    }

    [Fact]
    public void TenForThree_ThreeEach_AndOneExtraToTheFirst()
    {
        var ledger = new QuotaLedger<string>(10, ["a", "b", "c"], []);
        Assert.Equal(3, ledger.GetShareLeft("a"));
        Assert.Equal(1, ledger.GetFree("a", NobodyAbsent));

        Assert.Equal(4, Open(ledger, "a", 99));
        Assert.Equal(0, ledger.GetFree("b", NobodyAbsent));
        Assert.Equal(3, Open(ledger, "b", 99));
        Assert.Equal(3, Open(ledger, "c", 99));
        Assert.Equal(["b", "c"], ledger.GetNextCredit().Order());
    }

    [Fact]
    public void ElevenForThree_NobodyTakesBothExtras()
    {
        var ledger = new QuotaLedger<string>(11, ["a", "b", "c"], []);
        Assert.Equal(4, Open(ledger, "a", 99));
        Assert.Equal(4, Open(ledger, "b", 99));
        Assert.Equal(3, Open(ledger, "c", 99));
        Assert.Equal(["c"], ledger.GetNextCredit());
    }

    [Fact]
    public void Credit_GivesOneMoreNextStage_ThenIsSettled()
    {
        // 11 = 2 di credito + 9: a 3, b 4, c 4, divisione esatta.
        var ledger = new QuotaLedger<string>(11, ["a", "b", "c"], ["b", "c"]);
        Assert.Equal(3, Open(ledger, "a", 99));
        Assert.Equal(4, Open(ledger, "b", 99));
        Assert.Equal(4, Open(ledger, "c", 99));
        Assert.Empty(ledger.GetNextCredit());
    }

    // La proprietà che conta: qualunque sia il numero di casse e l'ordine, i totali non si allontanano mai
    // di più di una cassa, e chi è indietro è sempre chi risulta in credito.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ManyStages_TotalsNeverDifferByMoreThanOne(int players)
    {
        var random = new Random(12345);
        string[] roster = Enumerable.Range(0, players).Select(i => $"p{i}").ToArray();
        for (int run = 0; run < 300; run++)
        {
            var totals = roster.ToDictionary(player => player, _ => 0);
            IReadOnlyCollection<string> credit = [];
            for (int stage = 0; stage < 20; stage++)
            {
                var ledger = new QuotaLedger<string>(random.Next(1, 25), roster, credit);
                while (ledger.ChestsLeft > 0)
                {
                    string[] able = roster.Where(player => ledger.CanOpen(player, NobodyAbsent)).ToArray();
                    Assert.NotEmpty(able); // nessuna cassa resta bloccata per tutti
                    string opener = able[random.Next(able.Length)];
                    ledger.RecordOpen(opener);
                    totals[opener]++;
                }

                credit = ledger.GetNextCredit();
                int max = totals.Values.Max();
                Assert.InRange(max - totals.Values.Min(), 0, 1);
                Assert.Equal(roster.Where(player => totals[player] < max), credit.Order());
            }
        }
    }

    [Fact]
    public void AbsentPlayersChests_AreSplitAmongTheOthers()
    {
        var ledger = new QuotaLedger<string>(9, ["a", "b", "gone"], []);
        Assert.Equal(3, Open(ledger, "a", 99));
        Assert.Equal(2, Open(ledger, "a", 99, Absent("gone"))); // ne resta una anche per b
        Assert.Equal(4, Open(ledger, "b", 99, Absent("gone")));
    }

    [Fact]
    public void LimitResumes_WhenAbsentPlayerReturns()
    {
        var ledger = new QuotaLedger<string>(4, ["a", "b"], []);
        Open(ledger, "a", 2);
        Assert.True(ledger.CanOpen("a", Absent("b")));
        Assert.False(ledger.CanOpen("a", NobodyAbsent));
        Assert.True(ledger.CanOpen("b", NobodyAbsent));
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(0, 2)]
    public void SoloOrNoChests_IsInactive(int chests, int players)
    {
        var ledger = new QuotaLedger<string>(chests, new[] { "a", "b" }.Take(players), []);
        Assert.False(ledger.IsActive);
        Assert.True(ledger.CanOpen("a", NobodyAbsent));
    }

    [Fact]
    public void Credit_IsLost_WhenPlayerIsNotInTheRoster()
    {
        var ledger = new QuotaLedger<string>(10, ["a", "b"], ["gone"]);
        Assert.Equal(5, ledger.GetShare("a"));
        Assert.Equal(0, ledger.GetShare("gone"));
    }

    [Fact]
    public void SkippedStage_KeepsCredit()
    {
        var ledger = new QuotaLedger<string>(10, ["a", "b"], ["b"]);
        Assert.Equal(["b"], ledger.GetNextCredit());
    }

    [Fact]
    public void ExtraNobodyTook_GivesNoCredit()
    {
        var ledger = new QuotaLedger<string>(11, ["a", "b"], []);
        Open(ledger, "a", 5);
        Open(ledger, "b", 5);
        Assert.Empty(ledger.GetNextCredit());
    }

    [Fact]
    public void LostChest_LeavesTheTotals_AndSharesAreRecomputed()
    {
        var ledger = new QuotaLedger<string>(10, ["a", "b", "c"], []);
        ledger.RecordLoss();
        ledger.RecordLoss();
        Assert.Equal(8, ledger.ChestCount);
        Assert.Equal(8, ledger.ChestsLeft);
        Assert.Equal(3, Open(ledger, "a", 99)); // 2 + un extra
        Assert.Equal(3, Open(ledger, "b", 99));
        Assert.Equal(2, Open(ledger, "c", 99));
        Assert.Equal(["c"], ledger.GetNextCredit());
    }

    [Fact]
    public void LostChest_AfterSomeoneTookAnExtra_StillGivesCreditToTheOthers()
    {
        var ledger = new QuotaLedger<string>(10, ["a", "b", "c"], []);
        Assert.Equal(4, Open(ledger, "a", 99));
        ledger.RecordLoss(); // 9 per 3: divisione esatta, ma a ne ha già 4
        Assert.False(ledger.CanOpen("a", NobodyAbsent));
        Assert.Equal(3, Open(ledger, "b", 99));
        Assert.Equal(2, Open(ledger, "c", 99));
        Assert.Equal(["b", "c"], ledger.GetNextCredit().Order());
    }

    [Fact]
    public void AllChestsLost_IsInactive()
    {
        var ledger = new QuotaLedger<string>(1, ["a", "b"], ["b"]);
        ledger.RecordLoss();
        Assert.False(ledger.IsActive);
        Assert.Equal(0, ledger.ChestsLeft);
    }

    // Comunque si alternino aperture e perdite, nessuna cassa resta bloccata per tutti.
    [Fact]
    public void RandomLosses_NeverBlockEveryone()
    {
        var random = new Random(12345);
        string[] roster = ["a", "b", "c"];
        for (int run = 0; run < 2000; run++)
        {
            var ledger = new QuotaLedger<string>(random.Next(1, 25), roster, roster.Take(random.Next(0, 3)));
            while (ledger.ChestsLeft > 0)
            {
                string[] able = roster.Where(player => ledger.CanOpen(player, NobodyAbsent)).ToArray();
                Assert.NotEmpty(able);
                if (random.Next(4) == 0)
                {
                    ledger.RecordLoss();
                }
                else
                {
                    ledger.RecordOpen(able[random.Next(able.Length)]);
                }
            }
        }
    }

    [Fact]
    public void LateJoiner_CanOnlyTakeExtras()
    {
        Assert.Equal(0, Open(new QuotaLedger<string>(4, ["a", "b"], []), "late", 99));
        Assert.Equal(1, Open(new QuotaLedger<string>(5, ["a", "b"], []), "late", 99));
    }
}
