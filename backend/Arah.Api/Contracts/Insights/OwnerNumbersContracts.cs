namespace Arah.Api.Contracts.Insights;

/// <summary>
/// Os números do mês de quem pede. Month é o primeiro dia do mês em curso; previous é o mês passado inteiro.
/// Store é null para quem não tem loja; Stays, para quem não hospeda.
/// </summary>
public sealed record OwnerNumbersResponse(DateOnly Month, StoreNumbersResponse? Store, StayNumbersResponse? Stays);

public sealed record StoreNumbersResponse(StoreMonthResponse Current, StoreMonthResponse Previous);

/// <summary>Pedidos do mês que foram pagos e a soma dos produtos. SoldAmount é null se houve mais de uma moeda.</summary>
public sealed record StoreMonthResponse(int Sales, decimal? SoldAmount, string? Currency);

/// <summary>WaitingReply: pedidos de estadia que ainda esperam resposta, com a chegada de hoje em diante.</summary>
public sealed record StayNumbersResponse(StayMonthResponse Current, StayMonthResponse Previous, int WaitingReply);

/// <summary>Estadias aceitas que começam no mês, noites ocupadas dentro dele e o valor combinado nas que começam.</summary>
public sealed record StayMonthResponse(int Stays, int Nights, long AgreedCents);
