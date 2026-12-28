using ChestQuota;
using Xunit;

public class EvenShareTests
{
    private readonly HashSet<string> _absent = [];
    private int _opened;

    private bool TryOpen(EvenShare<string> share, string player, int total)
    {
        if (_opened >= total || !share.CanOpen(player, total, _absent.Contains))
        {
            return false;
        }

        share.RecordOpen(player);
        _opened++;
        return true;
    }

    [Fact]
    public void TwoForTwo_OneEach()
    {
        var share = new EvenShare<string>(["a", "b"]);
        Assert.True(TryOpen(share, "a", 2));
        Assert.False(TryOpen(share, "a", 2));
        Assert.True(TryOpen(share, "b", 2));
    }

    [Fact]
    public void FewerThanPlayers_AllFree()
    {
        var share = new EvenShare<string>(["a", "b", "c"]);
        Assert.True(TryOpen(share, "a", 2));
        Assert.True(TryOpen(share, "a", 2));
    }

    [Fact]
    public void Leftovers_WaitUntilEveryoneHadTheirs_AndGoAround()
    {
        var share = new EvenShare<string>(["a", "b", "c"]);
        Assert.True(TryOpen(share, "a", 5));
        Assert.False(TryOpen(share, "a", 5));
        Assert.True(TryOpen(share, "b", 5));
        Assert.False(TryOpen(share, "a", 5));
        Assert.True(TryOpen(share, "c", 5));

        Assert.True(TryOpen(share, "a", 5));
        Assert.False(TryOpen(share, "a", 5)); // la quinta non può andare di nuovo ad "a"
        Assert.True(TryOpen(share, "b", 5));
    }

    [Fact]
    public void AbsentPlayersShare_IsFree_UntilTheyReturn()
    {
        var share = new EvenShare<string>(["a", "b"]);
        Assert.True(TryOpen(share, "a", 2));
        Assert.False(TryOpen(share, "a", 2));
        _absent.Add("b");
        Assert.True(TryOpen(share, "a", 2));
    }

    [Fact]
    public void Solo_IsNeverLimited()
    {
        var share = new EvenShare<string>(["a"]);
        Assert.True(TryOpen(share, "a", 2));
        Assert.True(TryOpen(share, "a", 2));
    }

    [Fact]
    public void LateJoiner_CannotTakeReservedOnes()
    {
        var share = new EvenShare<string>(["a", "b"]);
        Assert.False(TryOpen(share, "late", 3));
        Assert.True(TryOpen(share, "a", 3));
        Assert.True(TryOpen(share, "b", 3));
        Assert.True(TryOpen(share, "late", 3));
    }
}
