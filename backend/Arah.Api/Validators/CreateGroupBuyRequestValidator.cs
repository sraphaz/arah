using Arah.Api.Contracts.GroupBuys;
using FluentValidation;

namespace Arah.Api.Validators;

/// <summary>
/// Formato do pedido de abrir compra coletiva. As regras de negócio (faixas, prazo, meta) ficam no
/// domínio; aqui só barramos o que quebraria a leitura, como uma faixa nula.
/// </summary>
public sealed class CreateGroupBuyRequestValidator : AbstractValidator<CreateGroupBuyRequest>
{
    public CreateGroupBuyRequestValidator()
    {
        RuleForEach(x => x.Tiers)
            .NotNull()
            .WithMessage("Price tiers must not be null.")
            .When(x => x.Tiers is not null);
    }
}
