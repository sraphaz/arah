namespace Arah.Application.Services.Intelligence;

/// <summary>Inteligência territorial (seção <c>Intelligence</c>). Tudo nasce desligado.</summary>
public sealed class IntelligenceOptions
{
    public const string SectionName = "Intelligence";

    /// <summary>Liga a ingestão periódica. Desligado, nenhum provedor é chamado.</summary>
    public bool Enabled { get; set; }

    /// <summary>Desligamento de emergência pela configuração (o gravado no banco vale do mesmo jeito).</summary>
    public bool EmergencyOff { get; set; }

    /// <summary>De quanto em quanto tempo a rotina busca sinais (e confere a saúde dos provedores).</summary>
    public int IngestMinutes { get; set; } = 30;

    /// <summary>Teto padrão de chamadas por provedor por dia (UTC), se o provedor não tiver o seu.</summary>
    public int DefaultDailyQuota { get; set; } = 200;

    /// <summary>Fração da cota a partir da qual o alarme dispara (0,8 = 80%).</summary>
    public double QuotaAlarmRatio { get; set; } = 0.8;

    /// <summary>Área buscada (oeste, sul, leste, norte). Sem valor, a do piloto (Socorro-SP e arredores).</summary>
    public double[]? Area { get; set; }

    public static readonly double[] PilotArea = { -46.75, -22.75, -46.35, -22.45 };

    /// <summary>Nota mínima padrão (0 a 100) para o sinal abrir item na fila (território sem política gravada).</summary>
    public int ReviewThreshold { get; set; } = 40;

    /// <summary>Sinal sem validade informada fica velho demais para aprovar depois destas horas.</summary>
    public int StaleAfterHours { get; set; } = 24;

    /// <summary>
    /// Prazo padrão para a curadoria decidir (território sem política gravada); depois disso o item é
    /// marcado como atrasado. Cada território ajusta o seu na política (TI-202). Modelo do piloto: 1 h.
    /// </summary>
    public int ReviewSlaHours { get; set; } = 1;

    /// <summary>
    /// Categorias publicadas sem revisão humana no território que ainda não gravou política (allowlist
    /// objetiva, com selo). Vazia por padrão: tudo passa pela curadoria. Categorias sensíveis
    /// (deslocamento, saúde, notícias) são ignoradas aqui também.
    /// </summary>
    public string[] AutoPublishCategories { get; set; } = Array.Empty<string>();

    /// <summary>Usuário de sistema que abre os itens de revisão e encerra os vencidos.</summary>
    public static readonly Guid SystemUserId = Guid.Parse("00000000-0000-0000-0000-00000000a1e7");

    /// <summary>Provedores por chave (ex.: <c>world-monitor</c>).</summary>
    public Dictionary<string, IntelligenceProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public int DailyQuotaFor(string providerKey) =>
        Providers.TryGetValue(providerKey, out var p) && p.DailyQuota is > 0 ? p.DailyQuota.Value : DefaultDailyQuota;
}

public sealed class IntelligenceProviderOptions
{
    /// <summary>Liga este provedor (com <see cref="IntelligenceOptions.Enabled"/>).</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// <c>fixture</c> (padrão) lê as respostas gravadas em <see cref="FixturesPath"/>, sem rede;
    /// <c>rest</c> chama a API de verdade (exige <see cref="BaseUrl"/> e <see cref="ApiKey"/>).
    /// </summary>
    public string Mode { get; set; } = "fixture";

    public string? BaseUrl { get; set; }

    /// <summary>Chave da API: só por variável de ambiente/segredo, nunca no repositório.</summary>
    public string? ApiKey { get; set; }

    public string? FixturesPath { get; set; }

    public int? DailyQuota { get; set; }
}
