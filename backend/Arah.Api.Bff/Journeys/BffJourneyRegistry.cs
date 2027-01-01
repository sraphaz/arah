namespace Arah.Bff.Journeys;

/// <summary>
/// Registro de todas as jornadas expostas pelo BFF (proxy para a API principal).
/// Base path: /api/v2/journeys/
/// Toda jornada é repassada com o IP de quem chamou no fim do X-Forwarded-For
/// (<see cref="Arah.Bff.Services.JourneyApiProxy.ForwardedFor"/>): a API usa esse IP para os
/// limites de uso de quem não está logado (com RateLimiting:TrustForwardedFor e o BFF em
/// RateLimiting:TrustedProxies).
/// Nos logs, a consulta de toda jornada aparece sem os valores, fora paginação, escopo e território
/// (<see cref="Arah.Bff.Services.LogRedaction"/>): eles dizem onde a pessoa está e o que procura.
/// </summary>
public static class BffJourneyRegistry
{
    /// <summary>Prefixo base das jornadas na API.</summary>
    public const string BasePath = "/api/v2/journeys/";

    /// <summary>Jornada de onboarding e primeiro acesso.</summary>
    public const string Onboarding = "onboarding";

    /// <summary>Jornada do feed (posts, interações).</summary>
    public const string Feed = "feed";

    /// <summary>Jornada de eventos (lista, criar, participar).</summary>
    public const string Events = "events";

    /// <summary>Jornada do marketplace (busca, carrinho, checkout).</summary>
    public const string Marketplace = "marketplace";

    /// <summary>Jornada de autenticação (login, refresh, logout, 2FA).</summary>
    /// <remarks>
    /// Rotas de autenticação. O BFF envia à API o IP de quem chamou (X-Arah-Client-Ip, provado por
    /// X-Arah-Client-Ip-Key) para o limite de login por IP valer por pessoa, e não por BFF.
    /// </remarks>
    public const string Auth = "auth";

    /// <summary>Jornada do usuário logado (perfil, preferências, interesses, devices).</summary>
    public const string Me = "me";

    /// <summary>Jornada de conexões (círculos/amigos: listar, solicitar, aceitar, remover).</summary>
    public const string Connections = "connections";

    /// <summary>Jornada de territórios (listar, detalhe, entrar, features).</summary>
    public const string Territories = "territories";

    /// <summary>Jornada de membership (become-resident, verify-residency, me, transfer).</summary>
    public const string Membership = "membership";

    /// <summary>Jornada de mapas (entidades, pins, camadas).</summary>
    public const string Map = "map";

    /// <summary>Jornada de assets (mídia, anexos: listar, upload, curate).</summary>
    public const string Assets = "assets";

    /// <summary>Jornada de mídia (upload, download, info).</summary>
    public const string Media = "media";

    /// <summary>Jornada de planos de assinatura (listar, detalhe).</summary>
    public const string SubscriptionPlans = "subscription-plans";

    /// <summary>Jornada de assinaturas (minha assinatura, capacidades, cancelar, reativar).</summary>
    public const string Subscriptions = "subscriptions";

    /// <summary>Jornada de notificações (listar, paginado, marcar lida).</summary>
    public const string Notifications = "notifications";

    /// <summary>Jornada marketplace v1 (carrinho, lojas, itens além da journey marketplace).</summary>
    public const string MarketplaceV1 = "marketplace-v1";

    /// <summary>Jornada de moderação (work-items, cases, evidências por território).</summary>
    public const string Moderation = "moderation";

    /// <summary>Jornada de governança (votações do território: listar, criar, votar, fechar, resultados).</summary>
    public const string Governance = "governance";

    /// <summary>Jornada de chat (conversas, mensagens, participantes).</summary>
    public const string Chat = "chat";

    /// <summary>Jornada de alertas.</summary>
    public const string Alerts = "alerts";

    /// <summary>Jornada admin (seed, config, cache-metrics, etc.).</summary>
    public const string Admin = "admin";

    /// <summary>Jornada de termos de uso (ativos, exigidos, aceitar, revogar).</summary>
    public const string Terms = "terms";

    /// <summary>Jornada de política de privacidade (ativas, exigidas, aceitar, revogar).</summary>
    public const string Privacy = "privacy";

    /// <summary>Jornada de denúncias (denunciar post ou usuário).</summary>
    public const string Reports = "reports";

    /// <summary>Jornada de bloqueios (bloquear/desbloquear usuário).</summary>
    public const string Blocks = "blocks";

    /// <summary>Ações de evento da API v1 (participantes, desistir, cancelar).</summary>
    public const string EventsV1 = "events-v1";

    /// <summary>Perfil público de outra pessoa (api/v1/users/{id}/profile). O que aparece depende de quem vê.</summary>
    public const string People = "people";

    /// <summary>Pedidos para morar recebidos (api/v1/join-requests): listar, aprovar e recusar.</summary>
    public const string JoinRequests = "join-requests";
    /// <summary>Validar cupom de assinatura antes de assinar (api/v1/coupons/{code}).</summary>
    public const string Coupons = "coupons";
    /// <summary>Números do território (api/v1/analytics/territories/{id}/stats).</summary>
    public const string Analytics = "analytics";
    /// <summary>Demandas e ofertas (api/v1/demands): pedir o que precisa e responder aos vizinhos.</summary>
    public const string Demands = "demands";
    /// <summary>Projetos do território (api/v1/projects, FASE63): propor, participar, oferecer ajuda e acompanhar.</summary>
    public const string Projects = "projects";
    /// <summary>Compra coletiva (api/v1/group-buys): entrar, sair, fechar e cancelar.</summary>
    public const string GroupBuys = "group-buys";
    /// <summary>Hospedagem (api/v1/stays): anunciar, marcar no mapa, buscar por área, datas, pessoas e comodidades, pedir estadia, aceitar, recusar e cancelar.</summary>
    public const string Stays = "stays";

    /// <summary>Jornada da inteligência territorial (TI-3): alertas com fonte, detalhe com linha do tempo, atualizações da curadoria.</summary>
    public const string Intelligence = "intelligence";
    /// <summary>Entregas entre vizinhos (api/v1/deliveries): entregadores, pedir, aceitar, retirar e entregar.</summary>
    public const string Deliveries = "deliveries";

    /// <summary>Carteira territorial em Aratá (FASE22).</summary>
    public const string CommunityWallet = "community-wallet";

    /// <summary>Bem-estar (api/v1/wellness): espaços com agenda, serviços, horários, agendar e pagar (FASE51).</summary>
    public const string Wellness = "wellness";

    /// <summary>
    /// Jornadas cujos GETs nunca saem do cache do BFF: só mutações, dados de sessão, ou listas
    /// que o próprio usuário muda e precisa ver na hora (notificações lidas). Mídia também fica de fora: a API
    /// confere a cada pedido, e quem perdeu o acesso não pode receber uma cópia guardada.
    /// </summary>
    /// <remarks>
    /// As demais jornadas têm GET guardado por usuário (TTL em <c>Bff:CacheTtlByPath</c>). Toda escrita
    /// aceita pela API (POST, PUT, PATCH, DELETE 2xx) descarta o cache inteiro, para a leitura seguinte já
    /// trazer o que acabou de ser gravado (ver <c>JourneyProxyMiddleware</c>).
    /// </remarks>
    public static IReadOnlyList<string> NonCacheableJourneys { get; } = new[] { Auth, Reports, Blocks, Notifications, EventsV1, People, JoinRequests, Coupons, Analytics, Demands, Projects, GroupBuys, Stays, Deliveries, CommunityWallet, Wellness, Intelligence, Media };

    /// <summary>Mapeamento jornada → path base na API (sem barra inicial). Jornadas v2: api/v2/journeys/&lt;nome&gt;; v1: api/v1/...</summary>
    public static readonly IReadOnlyDictionary<string, string> JourneyToApiPathBase =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Onboarding] = "api/v2/journeys/onboarding",
            [Feed] = "api/v2/journeys/feed",
            [Events] = "api/v2/journeys/events",
            [Marketplace] = "api/v2/journeys/marketplace",
            [Auth] = "api/v1/auth",
            [Me] = "api/v1/users/me",
            [Connections] = "api/v1/connections",
            [Territories] = "api/v1/territories",
            [Membership] = "api/v1/memberships",
            [Map] = "api/v1/map",
            [Assets] = "api/v1/assets",
            [Media] = "api/v1/media",
            [SubscriptionPlans] = "api/v1/subscription-plans",
            [Subscriptions] = "api/v1/subscriptions",
            [Notifications] = "api/v1/notifications",
            [MarketplaceV1] = "api/v1",
            [Moderation] = "api/v1/territories",
            [Governance] = "api/v1/territories",
            [Chat] = "api/v1/chat",
            [Alerts] = "api/v1/alerts",
            [Admin] = "api/v1/admin",
            [Terms] = "api/v1/terms",
            [Privacy] = "api/v1/privacy",
            [Reports] = "api/v1/reports",
            [Blocks] = "api/v1/blocks",
            [EventsV1] = "api/v1/events",
            [People] = "api/v1/users",
            [JoinRequests] = "api/v1/join-requests",
            [Coupons] = "api/v1/coupons",
            [Analytics] = "api/v1/analytics",
            [Demands] = "api/v1/demands",
            [Projects] = "api/v1/projects",
            [GroupBuys] = "api/v1/group-buys",
            [Stays] = "api/v1/stays",
            [Intelligence] = "api/v1/territories",
            [Wellness] = "api/v1/wellness",
            [Deliveries] = "api/v1/deliveries",
            [CommunityWallet] = "api/v1/community-wallet"
        };

    /// <summary>Retorna o path base na API para a jornada (ex: api/v1/auth). Se a jornada for desconhecida, usa api/v2/journeys/&lt;nome&gt;.</summary>
    public static string GetApiPathBase(string journeyName)
    {
        if (string.IsNullOrWhiteSpace(journeyName))
            return "api/v2/journeys";
        if (JourneyToApiPathBase.TryGetValue(journeyName.Trim(), out var basePath))
            return basePath;
        return $"api/v2/journeys/{journeyName.Trim()}";
    }

    /// <summary>Todos os endpoints de cada jornada (GET e POST) para documentação.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<JourneyEndpoint>> AllEndpoints =
        new Dictionary<string, IReadOnlyList<JourneyEndpoint>>(StringComparer.OrdinalIgnoreCase)
        {
            [Onboarding] = new List<JourneyEndpoint>
            {
                new("suggested-territories", "GET", "Territórios sugeridos por localização (latitude, longitude, radiusKm)."),
                new("locate", "POST", "Território do bairro onde a pessoa está (criado na hora, sem aprovação); sem bairro, o município. Diz quantas pessoas e moradores já há."),
                new("search-places", "GET", "Busca bairros e municípios pelo nome. Query: q."),
                new("suggest-municipality", "POST", "Cadastra ou reutiliza território municipal (contorno IBGE) a partir da localização."),
                new("propose-territory", "POST", "Propõe território desenhado manualmente (status Pending até curador)."),
                new("complete", "POST", "Completa o onboarding: seleciona território e retorna contexto inicial. Requer X-Session-Id.")
            },
            [Feed] = new List<JourneyEndpoint>
            {
                new("territory-feed", "GET", "Feed do território (posts, contadores). Query: territoryId, pageNumber, pageSize, filterByInterests, mapEntityId, assetId."),
                new("create-post", "POST", "Cria um post no território. Query: territoryId. Body: título, conteúdo, tipo, visibilidade, mediaIds."),
                new("interact", "POST", "Interage com um post (like, comment, share). Body: postId, territoryId, action, commentContent (opcional)."),
                new("post-comments", "GET", "Lista comentários de um post. Query: territoryId, postId, pageNumber, pageSize."),
                new("post-detail", "GET", "Detalhe de um único post (mesmo formato de item do feed). Query: territoryId, postId."),
                new("delete-post", "DELETE", "Exclui post do autor. Query: territoryId, postId.")
            },
            [Events] = new List<JourneyEndpoint>
            {
                new("territory-events", "GET", "Eventos do território. Query: territoryId, from, to, status, pageNumber, pageSize."),
                new("create-event", "POST", "Cria um evento no território. Body: territoryId, título, descrição, datas, local, kind (General ou TradeFair, a feira de trocas), etc."),
                new("participate", "POST", "Marca interesse ou confirma participação. Body: eventId, status, bringing (o que vai levar, só em feira de trocas; vazio apaga).")
            },
            [Marketplace] = new List<JourneyEndpoint>
            {
                new("search", "GET", "Busca itens no marketplace. Query: territoryId, query, category, type, minPrice, maxPrice, pageNumber, pageSize."),
                new("add-to-cart", "POST", "Adiciona item ao carrinho. Body: territoryId, itemId, quantity, notes."),
                new("checkout", "POST", "Finaliza o checkout do carrinho. Body: territoryId, message.")
            },
            [Auth] = new List<JourneyEndpoint>
            {
                new("check-email", "POST", "Verifica se o e-mail já está cadastrado. Body: { \"email\": \"...\" }."),
                new("signup", "POST", "Cadastro com e-mail e senha. Body: email, displayName, password."),
                new("social", "POST", "Login/cadastro social (Google, Apple, etc.). Body: idToken (Firebase, obrigatório com Auth:Firebase:ProjectId), authProvider, externalId, displayName, email, foreignDocument."),
                new("login", "POST", "Login (email/senha ou provedor). Body: credenciais."),
                new("refresh", "POST", "Refresh do token. Body: refreshToken."),
                new("logout", "POST", "Sai deste aparelho: o refresh token enviado deixa de valer. Body: refreshToken."),
                new("logout-all", "POST", "Sai de todos os aparelhos: renovações e tokens de acesso emitidos até agora deixam de valer. Requer Authorization."),
                new("confirm-email", "POST", "Confirma o e-mail com o link recebido. Body: token."),
                new("confirm-email/resend", "POST", "Reenvia o link de confirmação de e-mail. Requer Authorization."),
                new("email-status", "GET", "E-mail confirmado? (confirmed, mustConfirm). Requer Authorization."),
                new("2fa", "POST", "2FA (enviar/validar). Body conforme API.")
            },
            [Me] = new List<JourneyEndpoint>
            {
                new("receiving-account", "GET", "Receber pelo Arah: minha conta de recebimento (204 se não há). Fora do cache."),
                new("receiving-account", "PUT", "Cadastra ou troca a conta de recebimento (CPF/CNPJ e chave Pix)."),
                new("saved-posts", "GET", "Meus salvos (mais recentes primeiro). Query: pageNumber, pageSize. Fora do cache."),
                new("saved-posts/{postId}", "PUT", "Guarda o post (não duplica). 404 se o post não existe."),
                new("saved-posts/{postId}", "DELETE", "Tira dos salvos."),
                new("saved-items", "GET", "Itens do Mercado salvos (mais recentes primeiro; sem arquivados). Fora do cache."),
                new("saved-items/{itemId}", "PUT", "Guarda o item do Mercado (não duplica). 404 se não existe ou foi arquivado."),
                new("saved-items/{itemId}", "DELETE", "Tira o item dos salvos."),
                new("purchases", "GET", "Minhas compras pagas (loja, valor e se ainda espera \"recebi o pedido\"). Query: pageNumber, pageSize. Fora do cache."),
                new("", "GET", "Atividade/resumo do usuário logado. Requer Authorization."),
                new("profile", "GET", "Perfil do usuário. Requer Authorization."),
                new("profile", "PUT", "Atualiza perfil. Body: nome, avatar, etc."),
                new("preferences", "GET", "Preferências do usuário."),
                new("preferences", "PUT", "Atualiza preferências."),
                new("interests", "GET", "Interesses do usuário."),
                new("interests", "PUT", "Atualiza interesses."),
                new("devices", "GET", "Dispositivos registrados."),
                new("devices", "POST", "Registra dispositivo."),
                new("export", "GET", "Exporta todos os dados do usuário em JSON (LGPD). Nunca cacheado."),
                new("", "DELETE", "Exclui a conta e anonimiza os dados (LGPD).")
            },
            [Connections] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista conexões do usuário. Query: territoryId, status."),
                new("pending", "GET", "Lista solicitações pendentes."),
                new("privacy", "GET", "Configurações de privacidade de conexões."),
                new("privacy", "PUT", "Atualiza configurações de privacidade."),
                new("users/search", "GET", "Busca usuários para conectar. Query: query, territoryId."),
                new("suggestions", "GET", "Sugestões de conexão."),
                new("request", "POST", "Envia solicitação de conexão. Body: targetUserId. Query: territoryId."),
                new("{connectionId}/accept", "POST", "Aceita solicitação de conexão."),
                new("{connectionId}/reject", "POST", "Rejeita solicitação."),
                new("{connectionId}", "DELETE", "Desfaz conexão aceita ou cancela pedido enviado.")
            },
            [Territories] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista territórios disponíveis."),
                new("paged", "GET", "Lista territórios (paginado). Query: pageNumber, pageSize."),
                new("{id}", "GET", "Detalhe do território por Id."),
                new("{id}/features", "GET", "Features do território."),
                new("{id}/insights", "GET", "Insights do território (FASE64): indicadores por dimensão (economy, community, nature, governance; valor nulo = indisponível) e sugestões com regra, evidência, confiança e ação. Sem login: só o público. Fora do cache."),
                new("{id}/insights/dismiss", "POST", "Dispensa uma sugestão para quem pede. Body: key."),
                new("{id}/insights/rules", "GET", "Regras de sugestão do território e se quem pede pode mudar (curadoria)."),
                new("{id}/insights/rules/{rule}", "PUT", "Curadoria liga ou desliga uma regra no território. Body: enabled."),
                new("{id}/enter", "POST", "Entra no território como visitante."),
                new("{id}/chat/channels", "GET", "Canais de chat do território."),
                new("{id}/chat/groups", "GET", "Grupos de chat do território."),
                new("{id}/chat/groups", "POST", "Cria grupo de chat. Body: name."),
                new("{id}/seller-balance/me", "GET", "Saldo do vendedor no território (pendente / pronto / pago). Fora do cache."),
                new("{id}/seller-balance/me/transactions", "GET", "Vendas do vendedor no território, mais recentes primeiro. Fora do cache."),
                new("{id}/my-numbers", "GET", "Meus números do mês e do mês passado: store (vendas pagas e soma; null sem loja) e stays (estadias, noites, valor combinado e pedidos esperando resposta; null para quem não hospeda). Fora do cache."),
                new("{id}/place-claims", "POST", "Esta loja é minha: pede um lugar do mapa para a minha loja. Body: mapEntityId. 409 needs_store (abra a loja antes) ou place_taken."),
                new("{id}/place-claims/me", "GET", "Meus pedidos de lugar (Pending | Approved | Rejected). Fora do cache."),
                new("{id}/place-claims", "GET", "Curadoria: pedidos de lugar. Query: status = pending (padrão) | all. 403 fora da curadoria. Fora do cache."),
                new("{id}/place-claims/{claimId}/approve", "POST", "Curadoria confirma o dono do lugar. 409 se já decidido ou se o lugar já tem loja."),
                new("{id}/place-claims/{claimId}/reject", "POST", "Curadoria recusa o pedido."),
                new("{id}/place-claims/places/{mapEntityId}", "GET", "Loja confirmada do lugar (mapa: Loja na Arah). 404 se não há. Fora do cache."),
                new("{id}/market-fees", "GET", "Taxas públicas do Mercado no território: camada da plataforma (platformPercent, global) + camada do território (territoryPercent, 0 a territoryMaxPercent, vai ao fundo), parte do parceiro, última mudança e mudança agendada da plataforma; percent de cada tipo é o total. Vender não exige assinatura. Sem login. Fora do cache."),
                new("{id}/market-demo", "GET", "Se quem pede pode criar os dados de demonstração do Mercado (administração). Fora do cache."),
                new("{id}/market-demo", "POST", "Administração: liga o Mercado, taxa 8%, prazo de reclamação de 7 dias, e cria lojas, produtos, evento e votação fictícios (\"(demonstração)\"). Não duplica."),
                new("{id}/market-fees/split", "PUT", "Descontinuado no modelo de duas camadas (FASE66): responde 403 split_replaced_by_layers. A camada da plataforma é global e a do território vai ao fundo."),
                new("{id}/market-fees/rates", "PUT", "Curadoria eleita ou administração muda a camada do território. Body: productPercent, servicePercent (0 a 10; nulo mantém)."),
                new("{id}/founding", "GET", "Fundação do território: fase (Open|Founding|ElectionDue|Established), moradores, meta, prazo, fundadora e se eu posso fundar. Fora do cache."),
                new("{id}/founding", "POST", "Funda o território com a localização (latitude, longitude dentro do contorno): moradora verificada e curadoria provisória. 409 se já há fundadora ou curadoria."),
                new("{id}/finance", "GET", "Finanças do território para a gestão financeira: vendas pagas, taxa, divisão e saldo. Query: days. 403 para quem não é da gestão. Fora do cache."),
                new("{id}/finance/managers", "GET", "Gestão financeira do território (curadoria e a própria gestão). Fora do cache."),
                new("{id}/finance/managers/candidates", "GET", "Moradores que a curadoria pode nomear. Query: q. Fora do cache."),
                new("{id}/finance/managers", "POST", "Curadoria nomeia morador para a gestão financeira. Body: userId. 409 se já está ou se está cheia."),
                new("{id}/finance/managers/{userId}", "DELETE", "Curadoria tira alguém da gestão; a própria pessoa também sai."),
                new("{id}/official-alerts", "GET", "Alertas oficiais em vigor (INMET, INPE...), os mesmos do feed: postId, título, grau (watch|warning|emergency), prazo e fonte; uncheckedSources = fontes que não deu para conferir. Vale para visitantes. Fora do cache."),
                new("{id}/data-sources", "GET", "Fontes de dados abertos do território (OpenStreetMap, alertas oficiais...): ligada, frequência, última atualização. Curadoria. Fora do cache."),
                new("{id}/data-sources/{sourceCode}", "PATCH", "Curadoria liga/desliga uma fonte e ajusta a frequência. Body: enabled, refreshMinutes (0 = padrão). 400 fora dos limites; 403 nos alertas oficiais sem ser administração."),
                new("{id}/data-sources/{sourceCode}/run", "POST", "Curadoria atualiza a fonte agora (lugares entram no mapa como sugestão). 409 se desligada ou ainda sem conector.")
            },
            [Membership] = new List<JourneyEndpoint>
            {
                new("me", "GET", "Minhas memberships. Requer Authorization."),
                new("{territoryId}/me", "GET", "Membership do usuário no território."),
                new("{territoryId}/become-resident", "POST", "Solicita residência no território."),
                new("{territoryId}/verify-residency/geo", "POST", "Verifica residência por geo."),
                new("{territoryId}/verify-residency/document", "POST", "Verifica residência por documento."),
                new("{territoryId}/verify-residency/document/upload", "POST", "Envia comprovante (multipart, privado) e abre a verificação para a curadoria."),
                new("{territoryId}/residency-request/document", "POST", "Comprovante do pedido para morar (multipart, privado; vale para visitante). Devolve evidenceId para a mensagem do pedido."),
                new("transfer-residency", "POST", "Transfere residência. Body conforme API.")
            },
            [Map] = new List<JourneyEndpoint>
            {
                new("entities", "GET", "Entidades do mapa. Query: territoryId, categoryId, bounds, etc."),
                new("entities/paged", "GET", "Entidades paginadas. Query: territoryId, pageNumber, pageSize."),
                new("pins", "GET", "Pins do mapa. Query: territoryId, types, assetId, assetTypes, assetSubtypes."),
                new("pins/paged", "GET", "Pins paginados. Query: territoryId, types, assetId, assetTypes, assetSubtypes, pageNumber, pageSize."),
                new("entities", "POST", "Cria entidade no mapa. Body conforme API."),
                new("entities/{entityId}/details", "GET", "Detalhes públicos do lugar vindos das fontes abertas: descrição, foto com crédito, endereço, telefone, site, horário. Query: territoryId. 404 sem detalhes."),
                new("entities/{entityId}/confirmations", "POST", "Confirma entidade."),
                new("entities/{entityId}/relations", "POST", "Cria relação entre entidades.")
            },
            [Assets] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista assets. Query: territoryId, status, type."),
                new("paged", "GET", "Lista assets paginada. Query: pageNumber, pageSize."),
                new("{assetId}", "GET", "Detalhe do asset por Id."),
                new("", "POST", "Upload de asset. Multipart."),
                new("{assetId}/archive", "POST", "Arquivar asset."),
                new("{assetId}/validate", "POST", "Validar asset."),
                new("{assetId}/curate", "POST", "Curar asset.")
            },
            [Media] = new List<JourneyEndpoint>
            {
                new("upload", "POST", "Upload de mídia. Multipart/form-data."),
                new("{id}", "GET", "A mídia, para quem pode ver o dono dela (404 para os outros). Fora do cache."),
                new("{id}/info", "GET", "Info da mídia por Id, com as mesmas regras. Fora do cache."),
                new("{id}", "DELETE", "Remove mídia."),
                new("owners/{owner}/{ownerId}", "PUT", "Troca as fotos e vídeos de um pedido/oferta (demand), oferta de um vizinho num pedido (demand-offer, até 3 fotos), hospedagem (stay-listing) ou compra coletiva (group-buy), espaço/oferta de bem-estar ou projeto (project).")
            },
            [SubscriptionPlans] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista planos de assinatura."),
                new("{id}", "GET", "Detalhe do plano por Id.")
            },
            [Subscriptions] = new List<JourneyEndpoint>
            {
                new("me", "GET", "Minha assinatura atual. Requer Authorization."),
                new("me/capabilities", "GET", "Capacidades da assinatura."),
                new("me/limits", "GET", "Limites da assinatura."),
                new("me/check-capability", "POST", "Verifica capacidade. Body conforme API."),
                new("", "POST", "Cria assinatura. Body conforme API."),
                new("{id}", "GET", "Detalhe da assinatura por Id."),
                new("{id}/cancel", "POST", "Cancela assinatura."),
                new("{id}/reactivate", "POST", "Reativa assinatura.")
            },
            [Notifications] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista notificações do usuário. Requer Authorization."),
                new("paged", "GET", "Lista notificações paginada. Query: pageNumber, pageSize."),
                new("unread-count", "GET", "Quantas notificações não lidas (badge)."),
                new("{id}/read", "POST", "Marca notificação como lida."),
                new("read-all", "POST", "Marca todas as notificações como lidas.")
            },
            [MarketplaceV1] = new List<JourneyEndpoint>
            {
                new("cart", "GET", "Carrinho atual. Requer Authorization."),
                new("cart", "POST", "Cria/atualiza carrinho. Body: items, etc."),
                new("cart/items", "POST", "Adiciona item ao carrinho."),
                new("cart/items/{id}", "DELETE", "Remove item do carrinho."),
                new("cart/checkout", "POST", "Checkout do carrinho."),
                new("stores", "GET", "Lista lojas. Query: territoryId."),
                new("stores/me", "GET", "Minhas lojas."),
                new("stores", "POST", "Cria loja. Body conforme API."),
                new("stores/{id}/payments/enable", "POST", "Liga/desliga pagamentos da loja (com pacote fiscal ativo, exige cadastro fiscal aprovado)."),
                new("stores/producers", "GET", "Catálogo de produtores: lojas ativas que marcaram 'produzo aqui', com os produtos à venda. Query: territoryId, pageNumber, pageSize. Só membros."),
                new("stores/{id}/produces-locally", "PUT", "Marca ou desmarca 'produzo aqui' (quem cuida da loja). Body: enabled."),
                new("stores/{id}/fiscal-profile", "GET", "Cadastro fiscal da loja (só a dona): required, canSell, município sugerido e situação (Pending/Approved/Rejected)."),
                new("stores/{id}/fiscal-profile", "PUT", "Envia ou corrige o cadastro fiscal: taxIdType (Cpf|Cnpj), taxId, legalName, municipalityIbge, taxRegime, cnae. Vai para a conferência."),
                new("items", "GET", "Lista itens. Query: territoryId."),
                new("items", "POST", "Cria item (produto/serviço)."),
                new("items/paged", "GET", "Lista itens paginada."),
                new("items/{id}", "GET", "Detalhe do item por Id."),
                new("items/{id}", "PATCH", "Atualiza item."),
                new("items/{id}/archive", "POST", "Arquiva item."),
                new("items/{id}/stock", "PUT", "Estoque do item (quem cuida da loja): quantity (null desliga o controle; 0 esgota)."),
                new("transactions/{id}/pay", "POST", "Inicia pagamento PIX do pedido."),
                new("transactions/{id}/confirm-payment", "POST", "Confirma pagamento PIX."),
                new("transactions/{id}/confirm-received", "POST", "Quem comprou confirma que recebeu: a venda entra no próximo repasse sem esperar o prazo de reclamação. 409 se não foi pago."),
                new("items/{id}/ratings", "GET", "Avaliações do item (fora do cache)."),
                new("items/{id}/ratings/average", "GET", "Média das avaliações do item (fora do cache)."),
                new("items/{id}/ratings", "POST", "Avalia o item. Body: rating (1-5), comment."),
                new("items/{id}/inquiries", "POST", "Pergunta ao vendedor. Body: message. Devolve o contato da loja quando liberado."),
                new("inquiries/me", "GET", "Perguntas que enviei (fora do cache)."),
                new("inquiries/received", "GET", "Perguntas recebidas pela minha loja (fora do cache)."),
                new("inquiries/{id}/reply", "POST", "Dono da loja responde a pergunta. Body: message (até 1000). 403 para quem não é dono.")
            },
            [Moderation] = new List<JourneyEndpoint>
            {
                new("{territoryId}/work-items", "GET", "Work items de moderação do território."),
                new("{territoryId}/territory-proposals/{workItemId}/decide", "POST", "A curadoria do território-mãe aprova (APPROVED) ou recusa (REJECTED) uma proposta de território desenhada no mapa. Corpo: outcome, notes."),
                new("{territoryId}/intelligence/reviews/{workItemId}/decide", "POST", "A curadoria decide um sinal externo (TI-2): APPROVE, ADJUST ou REJECT. Corpo: outcome, notes (justificativa, obrigatória para ajustar e recusar), title, summary, severity, validUntilUtc. Aprovar publica o alerta (TI-3). Segunda decisão: 409 already_reviewed."),
                new("{territoryId}/moderation/cases", "GET", "Casos de moderação do território."),
                new("{territoryId}/evidences", "GET", "Evidências do território.")
            },
            [Governance] = new List<JourneyEndpoint>
            {
                new("{territoryId}/votings", "GET", "Lista votações do território. Query: status (Open, Closed, Cancelled)."),
                new("{territoryId}/votings", "POST", "Cria votação no território. Body: type, title, description, options, visibility, startsAtUtc, endsAtUtc."),
                new("{territoryId}/votings/{votingId}", "GET", "Detalhe de uma votação."),
                new("{territoryId}/votings/{votingId}/vote", "POST", "Registra um voto. Body: selectedOption."),
                new("{territoryId}/votings/{votingId}/close", "POST", "Fecha a votação (criador ou curador)."),
                new("{territoryId}/votings/{votingId}/results", "GET", "Resultados da votação (contagem por opção).")
            },
            [Chat] = new List<JourneyEndpoint>
            {
                new("direct", "GET", "Caixa de entrada de conversas diretas (DM). Query: territoryId. Fora do cache."),
                new("direct", "POST", "Abre (ou devolve) a conversa direta. Body: territoryId, userId."),
                new("conversations/{conversationId}", "GET", "Detalhe da conversa."),
                new("conversations/{conversationId}/messages", "GET", "Mensagens da conversa. Query: pageNumber, pageSize."),
                new("conversations/{conversationId}/messages", "POST", "Envia mensagem. Body: text e mediaId (uma foto, opcional; só a foto também vale)."),
                new("conversations/{conversationId}/participants", "GET", "Participantes da conversa."),
                new("conversations/{conversationId}/participants", "POST", "Adiciona participante."),
                new("conversations/{conversationId}/read", "POST", "Marca como lida.")
            },
            [Alerts] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista alertas. Query: territoryId, status."),
                new("paged", "GET", "Lista alertas paginada. Query: pageNumber, pageSize."),
                new("", "POST", "Cria alerta. Body conforme API.")
            },
            [Admin] = new List<JourneyEndpoint>
            {
                new("seed", "POST", "Executa seed (admin). Requer role admin."),
                new("intelligence", "GET", "Inteligência territorial: ingestão, cota, saúde e última busca de cada provedor (quebra de contrato, TI-701) e os sinais recentes."),
                new("intelligence/emergency-off", "POST", "Desligamento de emergência da ingestão. Body: off (obrigatório)."),
                new("subscription-plans", "GET", "Planos de assinatura (admin)."),
                new("system-configs", "GET", "Configurações de sistema."),
                new("cache-metrics", "GET", "Métricas de cache."),
                new("work-items", "GET", "Work items globais (admin)."),
                new("verifications", "GET", "Verificações pendentes (admin)."),
                new("territories/pending", "GET", "Territórios aguardando validação (Pending)."),
                new("territories/{territoryId}/review", "POST", "Aprova ou rejeita proposta de território."),
                new("merchant-fiscal-profiles", "GET", "Cadastros fiscais de lojas para conferir. Query: status (Pending|Approved|Rejected), pageNumber, pageSize."),
                new("merchant-fiscal-profiles/{storeId}/approve", "POST", "Aprova o cadastro fiscal: a loja pode vender."),
                new("merchant-fiscal-profiles/{storeId}/reject", "POST", "Recusa o cadastro fiscal com motivo (reason).")
            },
            [Terms] = new List<JourneyEndpoint>
            {
                new("active", "GET", "Termos de uso ativos."),
                new("pending", "GET", "Termos que o usuário ainda não aceitou (exigidos pelo papel + vigentes para todos). Requer Authorization."),
                new("required", "GET", "Termos exigidos pelos papéis do usuário (aceitos ou não). Requer Authorization."),
                new("{id}", "GET", "Termos por Id."),
                new("{id}/accept", "POST", "Aceita os termos. Body opcional: termsId, ipAddress, userAgent."),
                new("acceptances", "GET", "Aceites do usuário. Requer Authorization."),
                new("{id}/accept", "DELETE", "Revoga o aceite.")
            },
            [Privacy] = new List<JourneyEndpoint>
            {
                new("active", "GET", "Políticas de privacidade ativas."),
                new("pending", "GET", "Políticas que o usuário ainda não aceitou (exigidas pelo papel + vigentes para todos). Requer Authorization."),
                new("required", "GET", "Políticas exigidas pelos papéis do usuário (aceitas ou não). Requer Authorization."),
                new("{id}", "GET", "Política por Id."),
                new("{id}/accept", "POST", "Aceita a política. Body opcional: policyId, ipAddress, userAgent."),
                new("acceptances", "GET", "Aceites do usuário. Requer Authorization."),
                new("{id}/accept", "DELETE", "Revoga o aceite.")
            },
            [Reports] = new List<JourneyEndpoint>
            {
                new("posts/{postId}", "POST", "Denuncia um post. Body: reason, details."),
                new("users/{userId}", "POST", "Denuncia um usuário. Body: reason, details.")
            },
            [Blocks] = new List<JourneyEndpoint>
            {
                new("users", "GET", "Lista quem o usuário bloqueou (nome e data)."),
                new("users/{userId}", "POST", "Bloqueia um usuário."),
                new("users/{userId}", "DELETE", "Desbloqueia um usuário.")
            },
            [EventsV1] = new List<JourneyEndpoint>
            {
                new("trade-fairs", "GET", "Próximas feiras de trocas do território (até 10). Query: territoryId."),
                new("{eventId}/participants", "GET", "Quem marcou interesse ou confirmou e, em feira de trocas, o que vai levar. Query: status (Interested, Confirmed)."),
                new("{eventId}/participation", "DELETE", "Desiste do evento (remove interesse/confirmação)."),
                new("{eventId}/cancel", "POST", "Cancela o evento (criador ou curadoria).")
            },
            [People] = new List<JourneyEndpoint>
            {
                new("{userId}/profile", "GET", "Perfil público: nome, foto, bio, desde quando e interesses. Respeita a privacidade do perfil (403 quando não pode ver)."),
                new("{userId}/profile/stats", "GET", "Contribuição: posts, eventos criados e frequentados, territórios e lugares confirmados.")
            },
            [JoinRequests] = new List<JourneyEndpoint>
            {
                new("incoming/paged", "GET", "Pedidos para morar que chegaram para mim (curadoria ou pessoa indicada). Query: pageNumber, pageSize."),
                new("{id}/approve", "POST", "Aprova: a pessoa vira moradora do território."),
                new("{id}/reject", "POST", "Recusa o pedido.")
            },
            [Coupons] = new List<JourneyEndpoint>
            {
                new("{code}", "GET", "Valida o cupom: nome, tipo (Percentage ou FixedAmount) e valor do desconto. 404 quando não existe, 400 quando venceu ou esgotou.")
            },
            [Demands] = new List<JourneyEndpoint>
            {
                new("", "GET", "Pedidos do território. Query: territoryId, scope (open|mine), kind (Item|Service), direction (Need|Offer|Trade), category, neededWithinDays, minBudgetCents, maxBudgetCents, pageNumber, pageSize. Resposta com hasMore."),
                new("", "POST", "Abre um pedido (só moradores): territoryId, kind, title, description, category, budgetCents, neededByUtc, visibility; em oferta: offerMode, conditions e, em serviço, weeklySlots."),
                new("{demandId}", "GET", "Detalhe com as ofertas que a pessoa pode ver (todas para quem pediu; a sua para quem ofereceu)."),
                new("{demandId}/weekly-slots", "PUT", "Troca os dias e horários de uma oferta de serviço no ar (quem publicou): slots com day, from, to. Lista vazia tira todos."),
                new("{demandId}/cancel", "POST", "Cancela o pedido (quem pediu)."),
                new("{demandId}/fulfill", "POST", "Confirma que foi atendido (quem pediu, depois de aceitar)."),
                new("{demandId}/offers", "POST", "Faz uma oferta: message, priceCents, availability. 409 se já tem oferta em aberto."),
                new("{demandId}/offers/{offerId}/accept", "POST", "Escolhe a oferta; as outras em aberto são recusadas."),
                new("{demandId}/offers/{offerId}/decline", "POST", "Recusa a oferta."),
                new("{demandId}/offers/{offerId}/withdraw", "POST", "Quem ofereceu desiste."),
                new("{demandId}/offers/{offerId}/counter", "POST", "Contraproposta (quem pediu): priceCents (só em pedidos), availability ou os dois. 409 se já há uma esperando."),
                new("{demandId}/offers/{offerId}/counter/{counterId}/accept", "POST", "Quem ofereceu aceita: vale com os novos termos e o pedido fica combinado."),
                new("{demandId}/offers/{offerId}/counter/{counterId}/decline", "POST", "Quem ofereceu recusa; a oferta continua em aberto.")
            },
            [Projects] = new List<JourneyEndpoint>
            {
                new("", "GET", "Projetos do território. Query: territoryId, filter (near|featured|mine), pageNumber, pageSize. Resposta com hasMore."),
                new("", "POST", "Propõe um projeto (só moradores): territoryId, title, goal, area, steps. Nasce em formação."),
                new("{projectId}", "GET", "Detalhe: etapas, necessidades com o quanto falta, participantes, meus compromissos e histórico."),
                new("{projectId}", "PATCH", "Edita título, objetivo e área (organização)."),
                new("{projectId}/participants/me", "POST", "Participa (só moradores). Com 3 participantes o projeto fica ativo."),
                new("{projectId}/participants/me", "DELETE", "Sai do projeto (o último organizador não sai)."),
                new("{projectId}/followers/me", "POST", "Segue o projeto (visitantes também)."),
                new("{projectId}/followers/me", "DELETE", "Deixa de seguir."),
                new("{projectId}/location", "PUT", "Define onde o projeto acontece (latitude, longitude, label); com local, aparece no mapa (organização)."),
                new("{projectId}/location", "DELETE", "Tira o local (organização)."),
                new("{projectId}/public-page", "PUT", "Liga a página pública, que quem não tem conta pode ler (organização)."),
                new("{projectId}/public-page", "DELETE", "Desliga a página pública (organização)."),
                new("{projectId}/steps", "PUT", "Troca as etapas (organização)."),
                new("{projectId}/needs", "POST", "Acrescenta uma necessidade (organização)."),
                new("{projectId}/needs/{needId}", "PATCH", "Edita uma necessidade (organização)."),
                new("{projectId}/needs/{needId}", "DELETE", "Tira uma necessidade sem compromissos em aberto (organização)."),
                new("{projectId}/needs/{needId}/commitments", "POST", "Oferece ajuda: quantity, note. 409 se já tem compromisso em aberto nessa necessidade."),
                new("{projectId}/commitments", "GET", "Compromissos: todos para a organização; os seus para os demais."),
                new("{projectId}/commitments/{commitmentId}/confirm", "POST", "Organização confirma."),
                new("{projectId}/commitments/{commitmentId}/fulfill", "POST", "Organização marca como cumprido."),
                new("{projectId}/commitments/{commitmentId}/withdraw", "POST", "Quem ofereceu desiste.")
            },
            [GroupBuys] = new List<JourneyEndpoint>
            {
                new("", "GET", "Compras coletivas abertas do território ou as minhas. Query: territoryId, scope (open|mine), pageNumber, pageSize. Resposta com hasMore."),
                new("", "POST", "Abre uma compra coletiva (só moradores): territoryId, title, description, unit, goalQuantity, tiers [{minQuantity, priceCents}], deadlineUtc, recurrence (None, Weekly, Biweekly ou EveryFourWeeks), pickup (onde e quando retirar; só quem entra vê), storeItemId (produto do catálogo de produtores, opcional)."),
                new("{groupBuyId}", "GET", "Detalhe com totais, faixa alcançada e próxima, e a minha quantidade; quem organizou vê quem entrou."),
                new("{groupBuyId}/participation", "PUT", "Entra ou muda a quantidade: quantity. 409 se fechou ou passou do prazo."),
                new("{groupBuyId}/participation", "DELETE", "Sai da compra (aberta e no prazo)."),
                new("{groupBuyId}/recurrence", "PUT", "Muda ou para a repetição (quem organizou, com a rodada aberta): recurrence."),
                new("{groupBuyId}/pickup", "PUT", "Diz onde e quando retirar (quem organizou, com a compra aberta ou fechada): pickup; vazio tira. Com ela fechada, quem entrou é avisado."),
                new("{groupBuyId}/next-items", "PUT", "Diz o que pode vir na próxima rodada, para quem entrou votar (quem organizou, numa compra que se repete): items, de 2 a 10 nomes; vazio tira a votação."),
                new("{groupBuyId}/next-items/vote", "PUT", "Escolhe o que quer na próxima rodada (quem entrou): items, entre as opções de nextItems; vazio tira o voto."),
                new("{groupBuyId}/confirm", "POST", "Fecha a compra (quem organizou); quem entrou é avisado com o preço. Se ela se repete, a próxima rodada abre e vem em nextRoundId."),
                new("{groupBuyId}/cancel", "POST", "Cancela a compra (quem organizou); quem entrou é avisado.")
            },
            [Intelligence] = new List<JourneyEndpoint>
            {
                new("{territoryId}/intelligence/alerts", "GET", "Alertas da inteligência territorial no ar e encerrados recentes, cada um com o bloco de fonte (sourceBlock), gravidade, validade e o post no feed."),
                new("{territoryId}/intelligence/alerts/{alertId}", "GET", "Detalhe do alerta com a linha do tempo (publicado, atualizações, encerrado/vencido)."),
                new("{territoryId}/intelligence/policy", "GET", "Política de inteligência do território (categorias, nota mínima, prazo, gravidade para avisar, publicação automática), catálogo, histórico de mudanças, viewerCanEdit e viewerCanRunScenario."),
                new("{territoryId}/intelligence/policy", "PUT", "Curadoria troca a política inteira. 400 com o motivo; 403 sem curadoria (ou provisória ligando publicação automática)."),
                new("{territoryId}/intelligence/scenario", "POST", "Cenário de demonstração (só administração): três sinais fictícios passam pela correlação e pela fila. 409 com a função desligada."),
                new("{territoryId}/intelligence/alerts/by-post/{postId}", "GET", "Detalhe do alerta a partir do post do feed (o post do alerta tem o mesmo id do alerta)."),
                new("{territoryId}/intelligence/alerts/{alertId}/updates", "POST", "Curadoria acrescenta uma atualização (o alerta não é editado). Corpo: text (até 1000), resolved (encerra o alerta). 409 se já encerrado."),
            },
            [Stays] = new List<JourneyEndpoint>
            {
                new("", "GET", "Hospedagens ativas do território ou as minhas. Query: territoryId, scope (all|mine|favorites), amenities, pageNumber, pageSize. Resposta com hasMore."),
                new("", "POST", "Anuncia uma hospedagem (só moradores): territoryId, title, description, kind, maxGuests, nightlyPriceCents, minNights, houseRules, status, cleaningFeeCents, instantBook, checkInInstructions (privadas), weekNightlyPriceCents e monthNightlyPriceCents (por noite, a partir de 7 e de 28 noites; 0 tira), instantMaxNights, instantMinNoticeDays e instantVerifiedGuestsOnly (regras da reserva automática; 0 ou false tira)."),
                new("{listingId}", "GET", "Detalhe com as datas ocupadas (booked)."),
                new("{listingId}", "PUT", "Edita os dados (quem hospeda)."),
                new("{listingId}/status", "PUT", "Pausa ou reativa, mudando só o status: status (Active|Paused)."),
                new("{listingId}/favorite", "PUT", "Marca como favorita (não duplica). Só a própria pessoa vê."),
                new("{listingId}/favorite", "DELETE", "Tira das favoritas."),
                new("{listingId}/reviews", "GET", "Avaliações de quem se hospedou, mais recentes primeiro. Query: pageNumber, pageSize. Resposta com hasMore."),
                new("{listingId}/requests", "POST", "Pede uma estadia: checkIn, checkOut (AAAA-MM-DD), guests, message. 409 se as datas estão ocupadas."),
                new("requests", "GET", "Pedidos que fiz (role=guest) ou recebi (role=host). Query: territoryId, role, pageNumber, pageSize."),
                new("requests/{requestId}", "GET", "Um pedido (só as duas partes)."),
                new("requests/{requestId}/accept", "POST", "Aceita (quem hospeda); quem pediu é avisado."),
                new("requests/{requestId}/decline", "POST", "Recusa (quem hospeda); quem pediu é avisado."),
                new("requests/{requestId}/cancel", "POST", "Cancela (qualquer das partes, antes da entrada); a outra parte é avisada."),
                new("requests/{requestId}/check-in", "POST", "Check-in pelo app (hóspede, a partir do dia da entrada); quem hospeda é avisado."),
                new("requests/{requestId}/check-out", "POST", "Check-out (hóspede ou quem hospeda, depois do check-in); a outra parte é avisada."),
                new("requests/{requestId}/review", "POST", "O hóspede avalia a estadia, uma vez, da saída até 30 dias depois: rating (1 a 5), comment (até 1000). 409 fora do prazo ou se já avaliou.")
            },
            [Wellness] = new List<JourneyEndpoint>
            {
                new("settings", "GET", "Regras em vigor: taxa da plataforma, prazos, tetos e categorias sugeridas (configuração Wellness)."),
                new("spaces", "GET", "Espaços ativos do território ou os meus. Query: territoryId, scope (all|mine), pageNumber, pageSize."),
                new("spaces", "POST", "Cadastra um espaço (só moradores): territoryId, name, description, address, categories, openToProviders, status."),
                new("spaces/{spaceId}", "GET", "Detalhe com a agenda dos próximos 30 dias (horários de todos os serviços do espaço)."),
                new("spaces/{spaceId}", "PUT", "Edita, pausa ou reativa (quem cadastrou)."),
                new("offerings", "GET", "Serviços ativos ou os meus. Query: territoryId, scope (all|mine), spaceId, category, pageNumber, pageSize."),
                new("offerings", "POST", "Oferece um serviço (só moradores): territoryId, spaceId, title, category, description, format (Individual|Group), durationMinutes, capacity, priceCents, paymentMode (Free|InApp|Direct), audience (ResidentsOnly|ResidentsAndVisitors), cancellationHours, status."),
                new("offerings/{offeringId}", "GET", "Detalhe com os próximos horários e as vagas."),
                new("offerings/{offeringId}", "PUT", "Edita, pausa ou reativa (o profissional)."),
                new("offerings/{offeringId}/sessions", "POST", "Abre um horário (o profissional): startsAtUtc. 409 se cruzar com outro seu."),
                new("offerings/{offeringId}/sessions/batch", "POST", "Abre e repete toda semana: startsAtUtc, repeatWeeks (até Wellness:MaxRecurringWeeks). Devolve created e skipped."),
                new("spaces/{spaceId}/requests", "GET", "Pedidos de outros profissionais para atender no espaço (quem cuida do espaço). Query: pageNumber, pageSize."),
                new("offerings/{offeringId}/space-decision", "POST", "Quem cuida do espaço aceita ou recusa o serviço: approve. 409 se o pedido mudou ou já foi respondido. O profissional é avisado."),
                new("offerings/{offeringId}/reviews", "GET", "Avaliações do serviço. Query: pageNumber, pageSize."),
                new("bookings/{bookingId}/review", "POST", "Avalia depois do atendimento (uma vez): rating 1 a 5, comment opcional."),
                new("sessions/mine", "GET", "Minha agenda de profissional. Query: territoryId."),
                new("sessions/{sessionId}/cancel", "POST", "Cancela o horário (o profissional): vagas caem, quem pagou recebe de volta e é avisado."),
                new("sessions/{sessionId}/bookings", "GET", "Quem agendou o horário (só o profissional)."),
                new("sessions/{sessionId}/book", "POST", "Agenda uma vaga. Pago pelo app: devolve o Pix e guarda a vaga até o pagamento cair. 409 sem vagas."),
                new("bookings", "GET", "Meus agendamentos. Query: territoryId, when (upcoming|past), pageNumber, pageSize."),
                new("bookings/{bookingId}", "GET", "Um agendamento (quem agendou ou o profissional)."),
                new("bookings/{bookingId}/pay", "POST", "Gera de novo o Pix (dentro do prazo da reserva)."),
                new("bookings/{bookingId}/confirm-payment", "POST", "Já paguei: confere no provedor e confirma a vaga."),
                new("bookings/{bookingId}/cancel", "POST", "Cancela (quem agendou ou o profissional); reembolso conforme o prazo do serviço."),
                new("bookings/{bookingId}/mock-approve", "POST", "Só desenvolvimento/testes: simula o Pix caindo."),
                new("receivables", "GET", "Recebimentos do profissional: agendado, liberado, taxas e a lista. Query: territoryId, pageNumber, pageSize.")
            },
            [Deliveries] = new List<JourneyEndpoint>
            {
                new("", "GET", "Pedidos de entrega. Query: territoryId, scope (mine|open|courier), pageNumber, pageSize. Resposta com hasMore."),
                new("", "POST", "Pede uma entrega (membros): territoryId, pickup, dropoff, description, size (Small|Medium|Large), feeCents. Entregadores disponíveis são avisados."),
                new("courier", "GET", "Minha situação de entregador no território (204 se não sou). Query: territoryId."),
                new("courier", "PUT", "Cadastra ou muda como entregador (só moradores): territoryId, vehicle (OnFoot|Bicycle|Motorcycle|Car), isAvailable."),
                new("{deliveryId}", "GET", "Detalhe (quem pediu e o entregador; outros só enquanto aberto)."),
                new("{deliveryId}/accept", "POST", "Aceita (entregador disponível); 409 se outro aceitou antes."),
                new("{deliveryId}/pickup", "POST", "Retirei (o entregador); quem pediu é avisado."),
                new("{deliveryId}/deliver", "POST", "Entreguei (o entregador); quem pediu é avisado."),
                new("{deliveryId}/release", "POST", "Não vou poder ir (o entregador, antes de retirar): volta a ficar aberto."),
                new("{deliveryId}/cancel", "POST", "Cancela (quem pediu, antes da retirada); o entregador é avisado."),
                new("{deliveryId}/courier-location", "GET", "Última posição do entregador e a hora: só quem pediu, só durante a corrida (204 se ele não mostra)."),
                new("{deliveryId}/courier-location", "PUT", "O entregador mostra onde está: latitude, longitude. Só a última posição é guardada."),
                new("{deliveryId}/courier-location", "DELETE", "O entregador para de mostrar onde está; a posição é apagada na hora.")
            },
            [CommunityWallet] = new List<JourneyEndpoint>
            {
                new("", "GET", "Minha carteira no território: saldo, quanto existe, créditos do mês, teto, nome/símbolo da moeda e limites/atalhos. Query: territoryId."),
                new("settings", "GET", "Ajustes da moeda do território (nome, símbolo, teto mensal, máximos e atalhos); customized=false usa os padrões do deploy. Query: territoryId."),
                new("settings", "PUT", "A curadoria ajusta a moeda do território. Query: territoryId. Corpo: currencyName, currencySymbol, monthlyCreditCap, maxTransfer, maxCredit, transferPresets, creditPresets."),
                new("settings/history", "GET", "O que a curadoria mudou nas regras da moeda, com quem mudou e quando. Query: territoryId, pageNumber, pageSize."),
                new("entries", "GET", "Movimentações da minha carteira. Query: territoryId, pageNumber, pageSize. Resposta com hasMore."),
                new("credits", "GET", "Créditos comunitários do território (lista pública). Query: territoryId, pageNumber, pageSize."),
                new("credits", "POST", "Dá um crédito comunitário (curadoria): territoryId, toUserId, amount, reason, idempotencyKey. 409 no teto do mês."),
                new("recipients", "GET", "Membros do território pelo nome, para enviar. Query: territoryId, q."),
                new("transfers", "POST", "Envia Aratá: territoryId, toUserId, amount, note, idempotencyKey. 409 sem saldo; a mesma chave não envia de novo."),
                new("fund", "GET", "Caixa comum do território: quanto há e se posso usar (canAllocate). Query: territoryId."),
                new("fund/entries", "GET", "O que entrou na caixa comum e o que saiu dela; quem contribuiu não aparece. Query: territoryId, pageNumber, pageSize."),
                new("fund/contributions", "POST", "Põe na caixa comum: territoryId, amount, idempotencyKey. 409 sem saldo."),
                new("fund/allocations", "POST", "Usa a caixa comum (curadoria): territoryId, toUserId, amount, purpose, idempotencyKey. 409 se a caixa não tem o valor.")
            },
            [Analytics] = new List<JourneyEndpoint>
            {
                new("territories/{territoryId}/stats", "GET", "Números do território: membros, novos membros em 30 dias, posts, eventos e vendas no período. Query: fromUtc, toUtc.")
            }
        };

    /// <summary>Paths completos (pathAndQuery) dos endpoints GET cacheáveis por jornada.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<JourneyEndpoint>> CacheableGetEndpoints =
        new Dictionary<string, IReadOnlyList<JourneyEndpoint>>(StringComparer.OrdinalIgnoreCase)
        {
            [Onboarding] = new List<JourneyEndpoint>
            {
                new("suggested-territories", "GET", "Territórios sugeridos por localização.")
            },
            [Feed] = new List<JourneyEndpoint>
            {
                new("territory-feed", "GET", "Feed do território (posts, contadores).")
            },
            [Events] = new List<JourneyEndpoint>
            {
                new("territory-events", "GET", "Eventos do território.")
            },
            [Marketplace] = new List<JourneyEndpoint>
            {
                new("search", "GET", "Busca de itens no marketplace.")
            },
            [Me] = new List<JourneyEndpoint>
            {
                // profile, preferences e interests não entram: o usuário edita e precisa ver na hora.
                new("", "GET", "Atividade/resumo do usuário."),
                new("devices", "GET", "Dispositivos.")
            },
            [Connections] = new List<JourneyEndpoint>
            {
                // Lista, pendentes e privacidade mudam por ação do próprio usuário: fora do cache.
                new("users/search", "GET", "Busca usuários."),
                new("suggestions", "GET", "Sugestões de conexão.")
            },
            [Territories] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista territórios."),
                new("paged", "GET", "Lista territórios paginada."),
                new("{id}", "GET", "Detalhe do território."),
                new("{id}/features", "GET", "Features do território."),
                new("{id}/seller-balance/me", "GET", "Saldo do vendedor."),
                new("{id}/seller-balance/me/transactions", "GET", "Transações do vendedor.")
            },
            [Membership] = new List<JourneyEndpoint>
            {
                new("me", "GET", "Minhas memberships."),
                new("{territoryId}/me", "GET", "Membership no território.")
            },
            [Map] = new List<JourneyEndpoint>
            {
                new("entities", "GET", "Entidades do mapa."),
                new("entities/paged", "GET", "Entidades paginadas."),
                new("pins", "GET", "Pins do mapa. Query: territoryId, types, assetId, assetTypes, assetSubtypes."),
                new("pins/paged", "GET", "Pins paginados. Query: territoryId, types, assetId, assetTypes, assetSubtypes, pageNumber, pageSize.")
            },
            [Assets] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista assets."),
                new("paged", "GET", "Lista assets paginada."),
                new("{assetId}", "GET", "Detalhe do asset.")
            },
            [SubscriptionPlans] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista planos."),
                new("{id}", "GET", "Detalhe do plano.")
            },
            [Subscriptions] = new List<JourneyEndpoint>
            {
                new("me", "GET", "Minha assinatura."),
                new("me/capabilities", "GET", "Capacidades."),
                new("me/limits", "GET", "Limites."),
                new("", "POST", "Cria assinatura paga. Body: planId, territoryId, couponCode."),
                new("{id}/cancel", "POST", "Cancela assinatura. Body: cancelAtPeriodEnd."),
                new("{id}", "GET", "Detalhe da assinatura.")
            },
            [MarketplaceV1] = new List<JourneyEndpoint>
            {
                new("cart", "GET", "Carrinho."),
                new("stores", "GET", "Lojas."),
                new("stores/me", "GET", "Minhas lojas."),
                new("items", "GET", "Lista itens."),
                new("items/paged", "GET", "Itens paginados."),
                new("items/{id}", "GET", "Detalhe do item.")
            },
            [Moderation] = new List<JourneyEndpoint>
            {
                new("{territoryId}/work-items", "GET", "Work items do território."),
                new("{territoryId}/moderation/cases", "GET", "Casos de moderação."),
                new("{territoryId}/evidences", "GET", "Evidências.")
            },
            [Governance] = new List<JourneyEndpoint>
            {
                new("{territoryId}/votings", "GET", "Votações do território."),
                new("{territoryId}/votings/{votingId}", "GET", "Detalhe da votação."),
                new("{territoryId}/votings/{votingId}/results", "GET", "Resultados da votação.")
            },
            [Chat] = new List<JourneyEndpoint>
            {
                new("conversations/{conversationId}", "GET", "Conversa."),
                new("conversations/{conversationId}/messages", "GET", "Mensagens.")
            },
            [Alerts] = new List<JourneyEndpoint>
            {
                new("", "GET", "Lista alertas."),
                new("paged", "GET", "Alertas paginados.")
            },
            [Admin] = new List<JourneyEndpoint>
            {
                new("subscription-plans", "GET", "Planos (admin)."),
                new("system-configs", "GET", "System configs."),
                new("cache-metrics", "GET", "Cache metrics.")
            },
            [Terms] = new List<JourneyEndpoint>
            {
                new("active", "GET", "Termos ativos."),
                new("{id}", "GET", "Termos por Id.")
            },
            [Privacy] = new List<JourneyEndpoint>
            {
                new("active", "GET", "Políticas ativas."),
                new("{id}", "GET", "Política por Id.")
            }
        };

    /// <summary>Todos os path prefixes de jornada (para validação e TTL).</summary>
    public static IReadOnlyList<string> AllPathPrefixes { get; } = new[]
    {
        Onboarding,
        Feed,
        Events,
        Marketplace,
        Auth,
        Me,
        Connections,
        Territories,
        Membership,
        Map,
        Assets,
        Media,
        SubscriptionPlans,
        Subscriptions,
        Notifications,
        MarketplaceV1,
        Moderation,
        Governance,
        Chat,
        Alerts,
        Admin,
        Terms,
        Privacy,
        Reports,
        Blocks,
        EventsV1,
        People,
        JoinRequests,
        Coupons,
        Analytics,
        Demands,
        Projects,
        GroupBuys,
        Stays,
        Intelligence,
        Deliveries,
        CommunityWallet,
        Wellness
    };

    /// <summary>Retorna pathAndQuery esperado para a API (ex: onboarding/suggested-territories).</summary>
    public static string PathAndQuery(string journeyPrefix, string subPath)
    {
        var p = journeyPrefix.TrimEnd('/');
        var s = subPath.TrimStart('/');
        return string.IsNullOrEmpty(s) ? p : $"{p}/{s}";
    }
}

/// <summary>Endpoint de jornada para documentação.</summary>
public sealed record JourneyEndpoint(string Path, string Method, string Description);
