using Arah.Domain.GroupBuys;
using Xunit;

namespace Arah.Tests.Domain.GroupBuys;

/// <summary>O que vem na próxima rodada, conforme os votos (AC-F17-14).</summary>
public sealed class GroupBuyItemsTests
{
    private static readonly string[] Options = { "Pão", "Mel", "Ovos" };

    /// <summary>Uma pessoa por voto; os itens de cada uma separados por vírgula.</summary>
    private static GroupBuyParticipant[] Voters(params string[] votes) =>
        votes.Select(v => new GroupBuyParticipant(Guid.NewGuid(), Guid.NewGuid(), 1, DateTime.UtcNow, DateTime.UtcNow)
        {
            NextItemVotes = v.Split(',', StringSplitOptions.RemoveEmptyEntries)
        }).ToArray();

    [Fact]
    public void Choose_TakesWhatAtLeastHalfOfTheVotersWant()
    {
        // Metade exata vale; quem não votou não entra na conta.
        Assert.Equal(new[] { "Pão", "Ovos" }, GroupBuyItems.Choose(Options, Voters("Pão,Ovos", "Pão", "Ovos,Mel", "Pão", "")));
        // Com 3 votos, 1 não chega à metade.
        Assert.Equal(new[] { "Pão" }, GroupBuyItems.Choose(Options, Voters("Pão", "Pão", "Mel")));
    }

    [Fact]
    public void Choose_WhenNothingReachesHalf_TakesTheMostVoted() =>
        Assert.Equal(Options, GroupBuyItems.Choose(Options, Voters("Pão", "Mel", "Ovos")));

    [Fact]
    public void VotesInOptionsThatLeftTheList_DoNotCount()
    {
        var voters = Voters("Queijo", "Queijo", "mel");

        Assert.Equal(1, GroupBuyItems.CountVoters(Options, voters));
        Assert.Equal(new[] { "Mel" }, GroupBuyItems.Choose(Options, voters));
        Assert.Empty(GroupBuyItems.Choose(Options, Voters("Queijo", "")));
    }

    [Fact]
    public void NextRound_WithoutVotes_KeepsTheItems_AndTheQuestion()
    {
        var now = new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var round = new GroupBuy(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Cesta", "", "cestas", 30, new[] { new GroupBuyTier(10, 4_000) },
            now.AddDays(5), GroupBuyStatus.Open, now, now, GroupBuyRecurrence.Weekly, items: new[] { "Banana" }, nextItemOptions: Options);

        Assert.Equal(new[] { "Banana" }, round.NextRound(Guid.NewGuid(), now, Voters(""))!.Items);
        var next = round.NextRound(Guid.NewGuid(), now, Voters("Mel"))!;
        Assert.Equal(new[] { "Mel" }, next.Items);
        Assert.Equal(Options, next.NextItemOptions);
    }

    [Theory]
    [InlineData("Pão")]
    [InlineData("Pão,pão ")]
    [InlineData("Pão, ")]
    [InlineData("1,2,3,4,5,6,7,8,9,10,11")]
    public void Options_NeedTwoToTenDifferentNames(string names) =>
        Assert.Null(GroupBuyItems.NormalizeOptions(names.Split(',')));

    [Fact]
    public void Options_HaveALengthLimit()
    {
        Assert.NotNull(GroupBuyItems.NormalizeOptions(new[] { "Pão", new string('a', GroupBuyItems.MaxNameLength) }));
        Assert.Null(GroupBuyItems.NormalizeOptions(new[] { "Pão", new string('a', GroupBuyItems.MaxNameLength + 1) }));
    }
}
