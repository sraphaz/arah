using Arah.Api.Contracts.Governance;
using Arah.Api.Validators;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>Validação da criação de votação, com o caso da eleição com candidatos.</summary>
public sealed class CreateVotingRequestValidatorTests
{
    private static CreateVotingRequest Election(IReadOnlyList<VotingCandidateRequest>? candidates) =>
        new("Election", "Conselho", "Escolha 1 representante.", null!, "ResidentsOnly", null, null, candidates);

    [Fact]
    public void Election_WithoutCandidates_FailsWithoutThrowing()
    {
        var validator = new CreateVotingRequestValidator();

        var missing = validator.Validate(Election(null));
        var single = validator.Validate(Election(new[] { new VotingCandidateRequest("Ana", Guid.NewGuid(), null) }));

        Assert.False(missing.IsValid);
        Assert.False(single.IsValid);
    }

    [Fact]
    public void Election_WithTwoCandidates_IsValid_AndLongPitchFails()
    {
        var validator = new CreateVotingRequestValidator();
        var ok = validator.Validate(Election(new[]
        {
            new VotingCandidateRequest("Ana", Guid.NewGuid(), "Feira"),
            new VotingCandidateRequest("Bia", Guid.NewGuid(), null),
        }));
        var longPitch = validator.Validate(Election(new[]
        {
            new VotingCandidateRequest("Ana", Guid.NewGuid(), new string('x', 141)),
            new VotingCandidateRequest("Bia", Guid.NewGuid(), null),
        }));

        Assert.True(ok.IsValid, string.Join("; ", ok.Errors));
        Assert.False(longPitch.IsValid);
    }

    [Fact]
    public void OtherTypes_RejectCandidates()
    {
        var validator = new CreateVotingRequestValidator();
        var result = validator.Validate(new CreateVotingRequest(
            "CommunityPolicy", "Silêncio", "Horário.", new[] { "22h", "23h" }, "AllMembers", null, null,
            new[] { new VotingCandidateRequest("Ana", Guid.NewGuid(), null) }));

        Assert.False(result.IsValid);
    }
}
