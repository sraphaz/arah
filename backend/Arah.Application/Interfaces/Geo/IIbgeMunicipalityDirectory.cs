namespace Arah.Application.Interfaces.Geo;

/// <summary>Lista de municípios do IBGE para buscar pelo nome (quem entra sem localização).</summary>
public interface IIbgeMunicipalityDirectory
{
    Task<IReadOnlyList<IbgeMunicipality>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default);
}

public sealed record IbgeMunicipality(int IbgeCode, string Name, string StateCode);
