using Arah.Application.Models;
using Arah.Application.Services.Media;
using Arah.Domain.Media;
using Arah.Infrastructure.InMemory;
using Xunit;

namespace Arah.Tests.Application;

/// <summary>Imagem e áudio no chat seguem as chaves próprias do chat, ligadas por território, e a configuração de mídia.</summary>
public sealed class ChatMediaFlagsTests
{
    [Fact]
    public async Task ChatMedia_NeedsTheChatFlags_AndTheTerritoryConfig()
    {
        var data = new InMemoryDataStore();
        var flags = new InMemoryFeatureFlagService();
        var service = new TerritoryMediaConfigService(new InMemoryTerritoryMediaConfigRepository(data), flags, new InMemoryUnitOfWork(),
            new InMemoryGlobalMediaLimits());
        var territoryId = Guid.NewGuid();

        Assert.False(await service.IsMediaTypeEnabledAsync(territoryId, MediaType.Image, MediaContentType.Chat));
        Assert.False(await service.IsMediaTypeEnabledAsync(territoryId, MediaType.Audio, MediaContentType.Chat));

        flags.SetEnabledFlags(territoryId, new[] { FeatureFlag.ChatMediaImagesEnabled, FeatureFlag.ChatMediaAudioEnabled });
        var config = await service.GetConfigAsync(territoryId);

        Assert.Equal(config.Chat.ImagesEnabled, await service.IsMediaTypeEnabledAsync(territoryId, MediaType.Image, MediaContentType.Chat));
        Assert.Equal(config.Chat.AudioEnabled, await service.IsMediaTypeEnabledAsync(territoryId, MediaType.Audio, MediaContentType.Chat));
        Assert.False(await service.IsMediaTypeEnabledAsync(territoryId, MediaType.Video, MediaContentType.Chat));
    }
}
