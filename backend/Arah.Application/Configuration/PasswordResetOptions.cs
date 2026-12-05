namespace Arah.Application.Configuration;

/// <summary>Recuperação de senha (seção <c>Auth:PasswordReset</c>).</summary>
public sealed class PasswordResetOptions
{
    /// <summary>Endereço da tela de nova senha; vazio = <c>{BaseUrl}/reset-password</c>.</summary>
    public string? ResetUrlBase { get; set; }

    /// <summary>Validade do link, em minutos.</summary>
    public int TokenTtlMinutes { get; set; } = 60;

    /// <summary>Tamanho mínimo da nova senha (o mesmo do cadastro).</summary>
    public int MinPasswordLength { get; set; } = 6;

    /// <summary>Chave que assina o link; vazio = a chave do JWT (variável de ambiente do deploy, nunca no repositório).</summary>
    public string? SigningKey { get; set; }
}
