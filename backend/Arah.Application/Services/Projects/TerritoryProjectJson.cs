using System.Text.Json;
using Arah.Domain.Projects;

namespace Arah.Application.Services.Projects;

/// <summary>Formato guardado do agregado (o mesmo no Postgres e na memória).</summary>
public static class TerritoryProjectJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(TerritoryProject project) => JsonSerializer.Serialize(project, Options);

    public static TerritoryProject Deserialize(string json) =>
        JsonSerializer.Deserialize<TerritoryProject>(json, Options)
        ?? throw new InvalidOperationException("Empty territory project document.");

    /// <summary>Cópia independente (para a memória não compartilhar listas com quem chamou).</summary>
    public static TerritoryProject Clone(TerritoryProject project) => Deserialize(Serialize(project));
}
