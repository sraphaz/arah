using Arah.Api.Contracts.Territories;
using FluentValidation;

namespace Arah.Api.Validators;

/// <summary>Fundação: latitude e longitude presentes e dentro da faixa (0 explícito vale).</summary>
public sealed class FoundTerritoryRequestValidator : AbstractValidator<FoundTerritoryRequest>
{
    public FoundTerritoryRequestValidator()
    {
        RuleFor(x => x.Latitude)
            .NotNull().WithMessage("Latitude is required.")
            .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");
        RuleFor(x => x.Longitude)
            .NotNull().WithMessage("Longitude is required.")
            .InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");
    }
}
