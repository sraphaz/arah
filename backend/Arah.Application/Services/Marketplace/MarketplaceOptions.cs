namespace Arah.Application.Services;

/// <summary>Regras do mercado ajustáveis no deploy (seção <c>Marketplace</c>).</summary>
public sealed class MarketplaceOptions
{
    public const string SectionName = "Marketplace";

    /// <summary>
    /// Por quantos minutos um pedido ainda não pago segura as unidades do estoque. Passado esse tempo, as
    /// unidades voltam a valer para outras pessoas (o pedido continua, mas pode não ter mais estoque ao pagar).
    /// </summary>
    public int CheckoutHoldMinutes { get; set; } = 30;

    public MarketplaceOptions Validate()
    {
        if (CheckoutHoldMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException("Marketplace:CheckoutHoldMinutes must be between 1 and 1440.");
        }

        return this;
    }
}
