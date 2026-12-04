namespace Arah.Application.Services;

/// <summary>Por que uma ação comunitária (pedidos, compras coletivas...) não deu certo; o controller traduz em HTTP.</summary>
public enum CommunityError
{
    /// <summary>O item não existe ou a pessoa não pode vê-lo.</summary>
    NotFound,

    /// <summary>A pessoa vê, mas não pode fazer isso (ex.: só quem pediu aceita).</summary>
    Forbidden,

    /// <summary>O estado atual não permite (ex.: pedido já atendido, compra fechada).</summary>
    Conflict,

    /// <summary>Dados inválidos.</summary>
    Invalid
}

/// <summary>Resultado de uma ação comunitária.</summary>
public sealed record CommunityResult<T>(T? Value, CommunityError? Error, string? Message)
{
    public bool IsSuccess => Error is null;

    public static CommunityResult<T> Ok(T value) => new(value, null, null);

    public static CommunityResult<T> Fail(CommunityError error, string message) => new(default, error, message);
}
