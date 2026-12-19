using Arah.Infrastructure.Shared.Postgres;
using Arah.Infrastructure.Shared.Postgres.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// O e-mail do usuário é opcional no banco e no domínio. Se o contexto compartilhado o marcar como obrigatório,
/// qualquer leitura de uma conta sem e-mail (ex.: contas de demonstração do Mercado) quebra com
/// "Column 'Email' is null" — foi o que derrubou os pontos do mapa no piloto.
/// </summary>
public sealed class SharedDbContextUserMappingTests
{
    [Fact]
    public void UserEmail_IsOptional_InSharedContext()
    {
        var options = new DbContextOptionsBuilder<SharedDbContext>()
            .UseNpgsql("Host=localhost;Database=model-only")
            .Options;
        using var context = new SharedDbContext(options);

        var email = context.Model.FindEntityType(typeof(UserRecord))!.FindProperty(nameof(UserRecord.Email))!;

        Assert.True(email.IsNullable);
    }
}
