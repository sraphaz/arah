using Arah.Api.Contracts.Governance;
using Arah.Domain.Governance;
using FluentValidation;

namespace Arah.Api.Validators;

public sealed class CreateVotingRequestValidator : AbstractValidator<CreateVotingRequest>
{
    public CreateVotingRequestValidator()
    {
        RuleFor(x => x.Type)
            .NotEmpty()
            .WithMessage("Voting type is required.")
            .Must(BeValidVotingType)
            .WithMessage("Invalid voting type. Valid types: ThemePrioritization, ModerationRule, TerritoryCharacterization, FeatureFlag, CommunityPolicy, Election.");

        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required.")
            .MaximumLength(200)
            .WithMessage("Title must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Description is required.")
            .MaximumLength(2000)
            .WithMessage("Description must not exceed 2000 characters.");

        // Na eleição, as opções são os candidatos; nas outras votações, a lista de opções.
        When(x => !IsElection(x.Type), () =>
        {
            RuleFor(x => x.Options)
                .NotEmpty()
                .WithMessage("At least one option is required.")
                .Must(options => options.Count >= 2)
                .WithMessage("At least 2 options are required.")
                .Must(options => options.Count <= 10)
                .WithMessage("Maximum 10 options allowed.");

            RuleForEach(x => x.Options)
                .NotEmpty()
                .WithMessage("Option cannot be empty.")
                .MaximumLength(100)
                .WithMessage("Option must not exceed 100 characters.");

            RuleFor(x => x.Candidates)
                .Must(c => c is null || c.Count == 0)
                .WithMessage("Only elections have candidates.");
        });

        When(x => IsElection(x.Type), () =>
        {
            RuleFor(x => x.Candidates)
                .NotEmpty()
                .WithMessage("An election needs candidates.")
                .Must(c => c is not null && c.Count is >= 2 and <= 10)
                .WithMessage("An election needs between 2 and 10 candidates.");

            RuleForEach(x => x.Candidates).ChildRules(candidate =>
            {
                candidate.RuleFor(c => c.Name)
                    .NotEmpty()
                    .WithMessage("Candidate name is required.")
                    .MaximumLength(100)
                    .WithMessage("Candidate name must not exceed 100 characters.");
                candidate.RuleFor(c => c.UserId)
                    .NotEmpty()
                    .WithMessage("Candidate user is required.");
                candidate.RuleFor(c => c.Pitch)
                    .MaximumLength(VotingCandidate.MaxPitchLength)
                    .WithMessage($"Candidate pitch must not exceed {VotingCandidate.MaxPitchLength} characters.");
            });
        });

        RuleFor(x => x.Visibility)
            .NotEmpty()
            .WithMessage("Visibility is required.")
            .Must(BeValidVisibility)
            .WithMessage("Invalid visibility. Valid values: AllMembers, ResidentsOnly, CuratorsOnly.");

        RuleFor(x => x.EndsAtUtc)
            .GreaterThan(x => x.StartsAtUtc)
            .When(x => x.StartsAtUtc.HasValue && x.EndsAtUtc.HasValue)
            .WithMessage("End date must be after start date.");
    }

    private static bool IsElection(string? type) =>
        Enum.TryParse<VotingType>(type, ignoreCase: true, out var parsed) && parsed == VotingType.Election;

    private static bool BeValidVotingType(string type)
    {
        return Enum.TryParse<VotingType>(type, ignoreCase: true, out _);
    }

    private static bool BeValidVisibility(string visibility)
    {
        return Enum.TryParse<VotingVisibility>(visibility, ignoreCase: true, out _);
    }
}
