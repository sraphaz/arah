using System.Net;
using System.Net.Http.Json;
using Arah.Api.Contracts.Payments;
using Arah.Tests.TestHelpers;
using Xunit;

namespace Arah.Tests.Api;

/// <summary>"Receber pelo Arah" pela API: sem conta, cadastro inválido, cadastro e documento mascarado.</summary>
public sealed class ReceivingAccountApiTests
{
    [Fact]
    public async Task ReceivingAccount_RoundTrip()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var anonymous = await client.GetAsync("api/v1/users/me/receiving-account");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var token = await AuthTestHelper.LoginForTokenAsync(client, "google", "receiving-account-user");
        AuthTestHelper.SetupAuthenticatedClient(client, token);

        var none = await client.GetAsync("api/v1/users/me/receiving-account");
        Assert.Equal(HttpStatusCode.NoContent, none.StatusCode);

        var badCpf = await client.PutAsJsonAsync("api/v1/users/me/receiving-account",
            new SaveReceivingAccountRequest("Dona Marta", "Cpf", "529.982.247-24", "Email", "marta@exemplo.com"));
        var badType = await client.PutAsJsonAsync("api/v1/users/me/receiving-account",
            new SaveReceivingAccountRequest("Dona Marta", "1", "529.982.247-25", "Email", "marta@exemplo.com"));
        Assert.Equal(HttpStatusCode.BadRequest, badCpf.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);

        var saved = await client.PutAsJsonAsync("api/v1/users/me/receiving-account",
            new SaveReceivingAccountRequest("Dona Marta", "cpf", "529.982.247-25", "Phone", "(11) 98765-4321"));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var mine = await client.GetFromJsonAsync<ReceivingAccountResponse>("api/v1/users/me/receiving-account");
        Assert.Equal("***.982.247-**", mine!.DocumentMasked);
        Assert.Equal("+5511987654321", mine.PixKey);
        Assert.Equal("Active", mine.Status);
        Assert.True(mine.CanReceive);
    }
}
