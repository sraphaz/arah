// ignore: unused_import
import 'package:intl/intl.dart' as intl;
import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Portuguese (`pt`).
class AppLocalizationsPt extends AppLocalizations {
  AppLocalizationsPt([String locale = 'pt']) : super(locale);

  @override
  String get appTitle => 'Arah';

  @override
  String get brandTagline => 'Território primeiro. Comunidade primeiro.';

  @override
  String get login => 'Entrar';

  @override
  String get loginSubtitle => 'Entre na sua conta';

  @override
  String get email => 'E-mail';

  @override
  String get emailHint => 'seu@email.com';

  @override
  String get nameOptional => 'Nome (opcional)';

  @override
  String get informEmail => 'Informe o e-mail';

  @override
  String get home => 'Início';

  @override
  String get explore => 'Explorar';

  @override
  String get post => 'Publicar';

  @override
  String get notifications => 'Notificações';

  @override
  String get profile => 'Perfil';

  @override
  String get chooseTerritory =>
      'Escolha um território para ver o feed da região';

  @override
  String get territories => 'Territórios';

  @override
  String get territoriesSubtitle =>
      'Toque em um território para ver o feed da região ou trocar de região.';

  @override
  String get noTerritoryAvailable => 'Nenhum território disponível';

  @override
  String get onboardingTitle => 'Escolha seu território';

  @override
  String get onboardingHeaderTitle => 'Entrar no território';

  @override
  String get onboardingDescription =>
      'Para ver o feed e participar, escolha um território próximo a você.';

  @override
  String get useMyLocation => 'Usar minha localização';

  @override
  String get enableLocationHint =>
      'Ative a localização para ver territórios próximos.';

  @override
  String get noTerritoryInRegion =>
      'Nenhum território cadastrado perto de você ainda.';

  @override
  String get registerMunicipalityTitle => 'Cadastrar seu município';

  @override
  String get registerMunicipalityDescription =>
      'Usamos o contorno oficial do IBGE para criar o território da sua cidade e você poder entrar como visitante.';

  @override
  String registerMunicipalityButton(String city) {
    return 'Cadastrar $city';
  }

  @override
  String get registerMunicipalityButtonGeneric => 'Cadastrar meu município';

  @override
  String get registerMunicipalityLoading => 'Buscando contorno oficial...';

  @override
  String registerMunicipalitySuccess(String city) {
    return 'Território $city pronto para seleção.';
  }

  @override
  String get registerMunicipalityFailed =>
      'Não foi possível obter o contorno IBGE. Ajuste o pin e desenhe sua célula.';

  @override
  String get proposeTerritoryButton => 'Desenhar minha célula';

  @override
  String get proposeTerritoryTitle => 'Propor território';

  @override
  String get proposeTerritoryDescription =>
      'Ajuste o pin no mapa, confirme cidade e UF e desenhe o perímetro. Um curador validará antes da ativação; você terá acesso provisório como visitante.';

  @override
  String get proposeTerritoryTapPin =>
      'Toque no mapa para ajustar o centro do território.';

  @override
  String get proposeTerritoryTapPolygon =>
      'Toque no mapa para adicionar vértices do polígono (mínimo 3).';

  @override
  String get proposeTerritoryCity => 'Cidade';

  @override
  String get proposeTerritoryState => 'UF';

  @override
  String get proposeTerritoryNameOptional => 'Nome da célula (opcional)';

  @override
  String get proposeTerritoryPolygonMode => 'Desenhar polígono';

  @override
  String get proposeTerritoryPolygonModeHint =>
      'Desligado: usa círculo com raio ajustável.';

  @override
  String proposeTerritoryRadiusLabel(String km) {
    return 'Raio: $km km';
  }

  @override
  String get proposeTerritoryClearPolygon => 'Limpar polígono';

  @override
  String get proposeTerritorySubmit => 'Enviar proposta';

  @override
  String get proposeTerritorySubmitting => 'Enviando proposta...';

  @override
  String proposeTerritorySuccess(String name) {
    return 'Proposta enviada: $name. Acesso provisório até validação.';
  }

  @override
  String get proposeTerritoryCityStateRequired =>
      'Informe cidade e UF (2 letras).';

  @override
  String get proposeTerritoryPolygonMinPoints =>
      'O polígono precisa de pelo menos 3 pontos.';

  @override
  String get territoryPendingBadge => 'Aguardando curador';

  @override
  String get onboardingPendingTerritoryHint =>
      'Este território está em validação. Você pode entrar provisoriamente como visitante.';

  @override
  String get onboardingNearbyTitle => 'Próximos a você';

  @override
  String get onboardingAllTerritoriesTitle => 'Todos os territórios';

  @override
  String get onboardingOrChooseFromList =>
      'Ou escolha um território na lista abaixo';

  @override
  String get onboardingLocationEnabled => 'Localização ativa';

  @override
  String get onboardingLocationPrivacy =>
      'Sua localização é privada e não fica visível para outros usuários.';

  @override
  String get onboardingAllowLocationToCenter =>
      'Permita a localização para centralizar o mapa e ver territórios próximos.';

  @override
  String onboardingContinueWith(Object name) {
    return 'Continuar com $name';
  }

  @override
  String onboardingDistanceKm(Object distance) {
    return '$distance km de distância';
  }

  @override
  String get onboardingVisitorOnContinue =>
      'Ao continuar, você entrará como visitante deste território.';

  @override
  String get onboardingGettingLocation => 'Obtendo localização...';

  @override
  String get onboardingLoadingTerritories => 'Carregando territórios...';

  @override
  String get tryAgain => 'Tentar de novo';

  @override
  String get noPostsHere => 'Nenhum post nesta região';

  @override
  String get beFirstToPost => 'Seja o primeiro a publicar aqui.';

  @override
  String get loadMore => 'Carregar mais';

  @override
  String get editProfile => 'Editar perfil';

  @override
  String get myTerritory => 'Meu território';

  @override
  String get logout => 'Sair';

  @override
  String get save => 'Salvar';

  @override
  String get name => 'Nome';

  @override
  String get bioOptional => 'Bio (opcional)';

  @override
  String get profileUpdated => 'Perfil atualizado';

  @override
  String get nameRequired => 'Nome é obrigatório';

  @override
  String get createPost => 'Publicar';

  @override
  String get postCreated => 'Post criado com sucesso.';

  @override
  String get title => 'Título';

  @override
  String get titleHint => 'Dê um título ao seu post';

  @override
  String get content => 'Conteúdo';

  @override
  String get contentHint => 'O que você quer compartilhar?';

  @override
  String get type => 'Tipo';

  @override
  String get visibility => 'Visibilidade';

  @override
  String get general => 'Geral';

  @override
  String get alert => 'Alerta';

  @override
  String get public => 'Público';

  @override
  String get residentsOnly => 'Só moradores';

  @override
  String get informTitle => 'Informe o título.';

  @override
  String get informContent => 'Informe o conteúdo.';

  @override
  String get noTerritorySelected => 'Nenhum território selecionado';

  @override
  String get chooseTerritoryInExplore =>
      'Toque em Explorar, escolha um território e volte aqui para publicar.';

  @override
  String get comingSoon => 'Em breve';

  @override
  String get errorLoad => 'Erro ao carregar.';

  @override
  String get sessionExpired => 'Sessão expirada. Faça login novamente.';

  @override
  String get enterToAccess =>
      'Entre na sua conta para acessar perfil, publicar e notificações.';

  @override
  String get map => 'Mapa';

  @override
  String get mapFilterAll => 'Todos';

  @override
  String get mapFilterWaterBodies => 'Corpos d\'água';

  @override
  String get viewOnMap => 'Ver no mapa';

  @override
  String get mapEntity => 'Estabelecimento / ponto no mapa';

  @override
  String get mapPost => 'Post';

  @override
  String get mapEvent => 'Evento';

  @override
  String get mapAsset => 'Mídia / recurso';

  @override
  String get mapAlert => 'Alerta';

  @override
  String get mapPin => 'Pin no mapa';

  @override
  String get noNotifications => 'Nenhuma notificação';

  @override
  String get events => 'Eventos';

  @override
  String get noEvents => 'Nenhum evento neste território';

  @override
  String get eventInterested => 'Tenho interesse';

  @override
  String get eventConfirm => 'Confirmar presença';

  @override
  String get eventConfirmed => 'Presença confirmada';

  @override
  String get myInterests => 'Meus interesses';

  @override
  String get myInterestsHint => 'Interesses ajudam a personalizar o feed.';

  @override
  String get interestTag => 'Interesse';

  @override
  String get interestAdded => 'Interesse adicionado';

  @override
  String get interestRemoved => 'Interesse removido';

  @override
  String get notificationPreferences => 'Preferências de notificação';

  @override
  String get notifPosts => 'Posts';

  @override
  String get notifComments => 'Comentários';

  @override
  String get notifEvents => 'Eventos';

  @override
  String get notifAlerts => 'Alertas';

  @override
  String get filterByInterests => 'Por interesses';

  @override
  String get inTerritory => 'Em';

  @override
  String get loginWithGoogle => 'Entrar com Google';

  @override
  String get loginWithEmail => 'Entrar com e-mail';

  @override
  String get loginEyebrow => 'TERRITÓRIO-PRIMEIRO';

  @override
  String get loginLead =>
      'A vida da sua comunidade, organizada pelo território. Conecte-se com quem está perto.';

  @override
  String get noAccountYet => 'Não tem conta?';

  @override
  String get createAccount => 'Criar conta';

  @override
  String get loginOr => 'ou';

  @override
  String get continueButton => 'Continuar';

  @override
  String get password => 'Senha';

  @override
  String get passwordHint => 'Digite sua senha';

  @override
  String get enterPassword => 'Digite sua senha para entrar';

  @override
  String get signUp => 'Criar conta';

  @override
  String get signUpAgreeLead => 'Ao criar a conta, você concorda com:';

  @override
  String get signUpSubtitle => 'Preencha os dados para criar sua conta';

  @override
  String get confirmPassword => 'Confirmar senha';

  @override
  String get confirmPasswordHint => 'Repita a senha';

  @override
  String get displayName => 'Nome';

  @override
  String get displayNameHint => 'Como quer ser chamado';

  @override
  String get back => 'Voltar';

  @override
  String get accountCreated => 'Conta criada. Bem-vindo!';

  @override
  String get passwordMinLength => 'Mín. 6 caracteres';

  @override
  String get passwordsDontMatch => 'As senhas não coincidem';

  @override
  String get chooseTerritoryFirst => 'Escolha um território primeiro.';

  @override
  String get cancel => 'Cancelar';

  @override
  String get create => 'Criar';

  @override
  String get send => 'Enviar';

  @override
  String get delete => 'Excluir';

  @override
  String get deletePost => 'Excluir post';

  @override
  String get deletePostConfirm => 'Esta ação não pode ser desfeita.';

  @override
  String get marketplace => 'Mercado';

  @override
  String get chat => 'Chat';

  @override
  String get alertsTitle => 'Alertas';

  @override
  String get moderation => 'Moderação';

  @override
  String get assetsTitle => 'Recursos do território';

  @override
  String get membership => 'Sua participação';

  @override
  String get subscriptions => 'Assinaturas';

  @override
  String get purchasesTitle => 'Minhas compras';

  @override
  String get purchasesEmpty => 'Você ainda não comprou pelo app.';

  @override
  String get purchasesLoadError => 'Não foi possível carregar suas compras.';

  @override
  String get purchaseReceivedButton => 'Recebi o pedido';

  @override
  String get purchaseReceivedHint => 'Confirme quando receber. Se não confirmar, a compra conta como recebida depois do prazo para reclamar.';

  @override
  String get purchaseReceivedDone => 'Recebido';

  @override
  String get purchaseReceivedThanks => 'Obrigado! A loja recebe o pagamento no próximo repasse.';

  @override
  String get purchaseReceivedError => 'Não foi possível confirmar agora.';

  @override
  String get purchaseStoreFallback => 'Loja do Mercado';

  @override
  String get connections => 'Conexões';

  @override
  String get add => 'Adicionar';

  @override
  String get newGroup => 'Novo grupo';

  @override
  String get newAsset => 'Novo recurso';

  @override
  String get newWaterBody => 'Cuidar do rio / da nascente';

  @override
  String get assetCreateHint =>
      'Cadastre um recurso do território (infraestrutura, cultural, etc.).';

  @override
  String get waterBodyCreateHint =>
      'Sugira um corpo d\'água para a comunidade cuidar — nunca vendável.';

  @override
  String get assetKindGeneric => 'Recurso';

  @override
  String get assetKindWaterBody => 'Água';

  @override
  String get waterBodyName => 'Nome do corpo d\'água';

  @override
  String get waterBodySubtype => 'Tipo';

  @override
  String get waterBodyRiver => 'Rio';

  @override
  String get waterBodyStream => 'Córrego';

  @override
  String get waterBodySpring => 'Nascente';

  @override
  String get waterBodyWaterfall => 'Cachoeira';

  @override
  String get waterBodyWell => 'Poço';

  @override
  String get waterBodyPotableWater => 'Água potável';

  @override
  String get waterBodySuggested =>
      'Corpo d\'água sugerido. Aguardando curadoria.';

  @override
  String get waterBodyApproved => 'Cadastro do corpo d\'água aprovado.';

  @override
  String get waterBodyRejected => 'Cadastro do corpo d\'água rejeitado.';

  @override
  String get validateWaterBody => 'Confirmar corpo d\'água';

  @override
  String get approveWaterBodyCurator => 'Validar cadastro do rio / da nascente';

  @override
  String get rejectWaterBodyCurator => 'Rejeitar cadastro hídrico';

  @override
  String get noAssetsOrWaterBodies =>
      'Sugira uma nascente, uma trilha ou outro bem comum para o território cuidar junto.';

  @override
  String get assetStatusSuggested => 'Sugerido';

  @override
  String get assetStatusActive => 'Ativo';

  @override
  String get assetStatusArchived => 'Arquivado';

  @override
  String get assetStatusRejected => 'Rejeitado';

  @override
  String mapWaterBodyPin(String kind) {
    return 'Corpo d\'água · $kind';
  }

  @override
  String get assetName => 'Nome';

  @override
  String get assetType => 'Tipo';

  @override
  String get validate => 'Validar';

  @override
  String get archive => 'Arquivar';

  @override
  String get approveCurator => 'Aprovar (curador)';

  @override
  String get rejectCurator => 'Rejeitar (curador)';

  @override
  String get noAssetsRegistered => 'Nenhum recurso cadastrado.';

  @override
  String get noItemsFound => 'Nenhum item encontrado.';

  @override
  String get noQueueItems => 'Nenhum item nesta fila.';

  @override
  String get noAlertsActive => 'Nenhum alerta ativo';

  @override
  String get noAlertsActiveHint => 'Quando houver chuva forte, falta de água ou outro risco no território, o aviso aparece aqui. Viu algo? Toque em Reportar alerta.';

  @override
  String get noEventsHint => 'Mutirão, feira, roda de conversa: toque em Novo evento para chamar os vizinhos.';

  @override
  String get reportAlert => 'Reportar alerta';

  @override
  String get chooseTerritoryForAlerts =>
      'Escolha um território para ver alertas.';

  @override
  String get pending => 'Pendentes';

  @override
  String get connect => 'Conectar';

  @override
  String get searchPeople => 'Buscar pessoas';

  @override
  String statusLabel(String status) {
    return 'Status: $status';
  }
  @override
  String get statusWordActive => 'Ativa';

  @override
  String get statusWordPending => 'Pendente';

  @override
  String get statusWordCanceled => 'Cancelada';

  @override
  String get statusWordExpired => 'Vencida';

  @override
  String get statusWordPaused => 'Pausada';

  @override
  String get statusWordInactive => 'Inativa';

  @override
  String get statusWordPastDue => 'Pagamento atrasado';

  @override
  String get statusWordSuspended => 'Suspensa';

  @override
  String get statusWordClosed => 'Fechada';

  @override
  String get statusWordOpen => 'Aberta';

  @override
  String get statusWordArchived => 'Arquivada';

  @override
  String get statusWordUnpaid => 'Não paga';

  @override
  String get statusWordTrialing => 'Em período de teste';

  @override
  String checkoutWithCount(int count) {
    return 'Checkout ($count)';
  }

  @override
  String get myStore => 'Minha loja';

  @override
  String get itemsTab => 'Itens';

  @override
  String get availablePlans => 'Planos disponíveis';

  @override
  String get mySubscription => 'Minha assinatura';

  @override
  String get subscribe => 'Assinar';

  @override
  String get cancelSubscription => 'Cancelar';

  @override
  String get yourRole => 'Seu papel';

  @override
  String verificationLabel(String value) {
    return 'Verificação: $value';
  }

  @override
  String get requestResidency => 'Solicitar residência';

  @override
  String get verifyByLocation => 'Verificar por localização';

  @override
  String get channelsTab => 'Canais';

  @override
  String get groupsTab => 'Grupos';

  @override
  String get groupName => 'Nome do grupo';

  @override
  String get openStreetMapAttribution => 'OpenStreetMap contributors';

  @override
  String priceLabel(String currency, String amount) {
    return '$currency $amount';
  }

  @override
  String storeAndPrice(String store, String price) {
    return '$store · $price';
  }

  @override
  String conversationMeta(String kind, String status) {
    return '$kind · $status';
  }

  @override
  String get noCommentsYet => 'Nenhum comentário ainda.';

  @override
  String get commentHint => 'Escreva um comentário';

  @override
  String get errorLoadComments => 'Não foi possível carregar comentários.';

  @override
  String get errorComment => 'Erro ao comentar.';

  @override
  String get groupCreated => 'Grupo criado.';

  @override
  String get errorCreateGroup => 'Erro ao criar grupo.';

  @override
  String get errorLoadConversations => 'Erro ao carregar conversas.';

  @override
  String get noChannelsAvailable => 'Nenhum canal disponível.';

  @override
  String get noGroupsYet => 'Nenhum grupo ainda. Toque + para criar.';

  @override
  String get conversation => 'Conversa';

  @override
  String get messageHint => 'Mensagem';

  @override
  String get errorSendMessage => 'Erro ao enviar mensagem.';

  @override
  String get searchTab => 'Buscar';

  @override
  String get searchItemsHint => 'Buscar itens';

  @override
  String get orderSent => 'Pedido enviado.';

  @override
  String get errorCheckout => 'Erro no checkout.';

  @override
  String get errorSearchItems => 'Erro ao buscar itens.';

  @override
  String get addedToCart => 'Adicionado ao carrinho.';

  @override
  String get errorAddToCart => 'Erro ao adicionar.';

  @override
  String get createMyStore => 'Criar minha loja';

  @override
  String get updateStore => 'Atualizar loja';

  @override
  String get storeNameLabel => 'Nome da loja';

  @override
  String get descriptionLabel => 'Descrição';

  @override
  String get informStoreName => 'Informe o nome da loja.';

  @override
  String get storeCreated => 'Loja criada.';

  @override
  String get storeUpdated => 'Loja atualizada.';

  @override
  String get errorSaveStore => 'Erro ao salvar loja.';

  @override
  String get createStore => 'Criar loja';

  @override
  String get saveChanges => 'Salvar alterações';

  @override
  String get requestSent => 'Solicitação enviada.';

  @override
  String get errorSendRequest => 'Erro ao enviar solicitação.';

  @override
  String get errorLoadConnections => 'Não foi possível carregar conexões.';

  @override
  String get noConnectionsYet =>
      'Toque em Adicionar para encontrar pessoas do território.';

  @override
  String get errorLoadSuggestions => 'Erro ao carregar sugestões.';

  @override
  String get errorSearch => 'Erro na busca.';

  @override
  String get searchMinCharsHint =>
      'Digite ao menos 2 caracteres ou veja sugestões acima.';

  @override
  String get connectionRequestIncoming => 'Solicitação recebida';

  @override
  String get connectionRequestOutgoing => 'Solicitação enviada';

  @override
  String get activeConnection => 'Conexão ativa';

  @override
  String get connectionsReceivedSection => 'Pedidos recebidos';

  @override
  String get connectionsSentSection => 'Pedidos enviados';

  @override
  String get connectionsFriendsSection => 'Suas conexões';

  @override
  String get connectionIncomingSubtitle => 'Quer se conectar com você';

  @override
  String get connectionSentSubtitle => 'Aguardando resposta';

  @override
  String get connectionAccept => 'Aceitar';

  @override
  String get connectionDecline => 'Recusar';

  @override
  String get connectionCancelRequest => 'Cancelar pedido';

  @override
  String get connectionRemove => 'Desfazer conexão';

  @override
  String get connectionKeep => 'Manter';

  @override
  String get connectionCancelled => 'Pedido cancelado.';

  @override
  String get connectionRemoved => 'Conexão desfeita.';

  @override
  String connectionSince(String value) {
    return 'Conectados desde $value';
  }
  @override
  String connectionCancelConfirm(String value) {
    return 'Cancelar o pedido de conexão para $value?';
  }
  @override
  String connectionRemoveConfirm(String value) {
    return 'Desfazer a conexão com $value? Vocês podem se conectar de novo depois.';
  }

  @override
  String get errorAccept => 'Erro ao aceitar.';

  @override
  String get errorReject => 'Erro ao rejeitar.';

  @override
  String get errorRemove => 'Erro ao remover.';

  @override
  String get assetCreated => 'Recurso criado.';

  @override
  String get errorCreateAsset => 'Erro ao criar recurso.';

  @override
  String get errorLoadAssets => 'Erro ao carregar recursos.';

  @override
  String validationRegistered(String percent) {
    return 'Validação registrada ($percent% da comunidade).';
  }

  @override
  String get assetArchived => 'Recurso arquivado.';

  @override
  String get assetApproved => 'Recurso aprovado.';

  @override
  String get assetRejected => 'Recurso rejeitado.';

  @override
  String get errorCompleteAction => 'Não foi possível concluir a ação.';

  @override
  String assetValidationsMeta(int count, String percent) {
    return '$count validações ($percent%)';
  }

  @override
  String get alertCreated => 'Alerta criado.';

  @override
  String get errorCreateAlert => 'Erro ao criar alerta.';

  @override
  String get errorLoadAlerts => 'Não foi possível carregar alertas.';

  @override
  String get alertsRequireResidency => 'Os avisos dos vizinhos aparecem para quem confirma residência.';

  @override
  String get filterAll => 'Tudo';

  @override
  String get postDefaultTitle => 'Post';

  @override
  String get chooseTerritoryBeforePost =>
      'Escolha um território antes de publicar.';

  @override
  String get addImage => 'Adicionar imagem';

  @override
  String get changeImage => 'Trocar imagem';

  @override
  String get moderationQueueTab => 'Fila';

  @override
  String get moderationCasesTab => 'Casos';

  @override
  String get moderationEvidencesTab => 'Evidências';

  @override
  String get moderationEmptyDescription =>
      'Quando houver itens para curadoria, eles aparecem aqui.';

  @override
  String get moderationCaseTypeLabel => 'Caso de moderação';

  @override
  String get residencyVerificationTypeLabel => 'Verificação de residência';

  @override
  String get moderationStatusPending => 'Pendente';

  @override
  String get moderationStatusApproved => 'Aprovado';

  @override
  String get moderationStatusRejected => 'Rejeitado';

  @override
  String get noPermissionOrError => 'Sem permissão ou erro ao carregar.';

  @override
  String get downloadEvidenceTooltip => 'Baixar evidência';

  @override
  String get approveTooltip => 'Aprovar';

  @override
  String get rejectTooltip => 'Rejeitar';

  @override
  String get decisionRegistered => 'Decisão registrada.';

  @override
  String get errorDecideItem => 'Erro ao decidir item.';

  @override
  String evidenceDownloaded(int size) {
    return 'Evidência baixada ($size bytes).';
  }

  @override
  String get errorDownloadEvidence => 'Erro ao baixar evidência.';

  @override
  String get errorLoadMembership => 'Erro ao carregar membership.';

  @override
  String get enableLocationFirst => 'Ative a localização primeiro.';

  @override
  String get residencyVerifiedByGeo => 'Residência verificada por geo.';

  @override
  String get errorResidencyVerification => 'Erro na verificação.';

  @override
  String get alreadyResident => 'Você já é morador neste território.';

  @override
  String get errorLoadPlans => 'Erro ao carregar planos.';

  @override
  String get subscriptionCancelled => 'Assinatura cancelada.';

  @override
  String get errorCancelSubscription => 'Erro ao cancelar.';

  @override
  String get subscriptionActivated => 'Assinatura ativada.';

  @override
  String get errorSubscribe => 'Erro ao assinar.';

  @override
  String get errorRequestResidency => 'Erro ao solicitar residência.';

  @override
  String get errorUploadProof =>
      'Não foi possível enviar a foto do comprovante. Tente novamente.';

  @override
  String get moderationEvidenceSuffix => 'evidência';

  @override
  String get darkMode => 'Modo escuro';

  @override
  String get useSystemTheme => 'Usar tema do sistema';

  @override
  String get viewDetails => 'Ver detalhes';

  @override
  String get createFirstPost => 'Criar primeiro post';

  @override
  String get appearance => 'Aparência';

  @override
  String get governance => 'Votações';

  @override
  String get governanceSubtitle => 'Decisões coletivas do território.';

  @override
  String get chooseTerritoryForGovernance =>
      'Escolha um território para ver as votações.';

  @override
  String get noVotings => 'Nenhuma votação no momento.';

  @override
  String get errorLoadVotings => 'Erro ao carregar votações.';

  @override
  String get createVoting => 'Nova votação';

  @override
  String get filterAllVotings => 'Todas';

  @override
  String get filterOpenVotings => 'Abertas';

  @override
  String get filterClosedVotings => 'Fechadas';

  @override
  String get voteAction => 'Votar';

  @override
  String get voteRegistered => 'Voto registrado.';

  @override
  String get errorVote => 'Erro ao registrar voto.';

  @override
  String get alreadyVoted => 'Você já votou.';

  @override
  String get viewResults => 'Ver resultados';

  @override
  String get closeVoting => 'Fechar votação';

  @override
  String get votingClosedMsg => 'Votação fechada.';

  @override
  String get errorCloseVoting => 'Erro ao fechar votação.';

  @override
  String get votingCreated => 'Votação criada.';

  @override
  String get errorCreateVoting => 'Erro ao criar votação.';

  @override
  String get votingTitleLabel => 'Título da votação';

  @override
  String get votingDescriptionLabel => 'Descrição';

  @override
  String get votingTypeLabel => 'Tipo';

  @override
  String get votingVisibilityLabel => 'Quem pode votar';

  @override
  String get votingOptionsLabel => 'Opções';

  @override
  String get optionLabel => 'Opção';

  @override
  String get addOption => 'Adicionar opção';

  @override
  String get removeOption => 'Remover opção';

  @override
  String get votingNeedsTwoOptions => 'Informe pelo menos 2 opções.';

  @override
  String get requiredField => 'Campo obrigatório.';

  @override
  String totalVotesLabel(int count) {
    return '$count votos';
  }

  @override
  String get statusOpen => 'Aberta';

  @override
  String get statusClosed => 'Fechada';

  @override
  String get statusCancelled => 'Cancelada';

  @override
  String get votingTypeThemePrioritization => 'Priorização de temas';

  @override
  String get votingTypeModerationRule => 'Regra de moderação';

  @override
  String get votingTypeFeatureFlag => 'Funcionalidade';

  @override
  String get votingTypeTerritoryCharacterization =>
      'Caracterização do território';

  @override
  String get votingTypeCommunityPolicy => 'Política comunitária';

  @override
  String get votingVisibilityAllMembers => 'Todos os membros';

  @override
  String get votingVisibilityResidentsOnly => 'Apenas moradores';

  @override
  String get votingVisibilityCuratorsOnly => 'Apenas curadores';

  @override
  String get createEvent => 'Novo evento';

  @override
  String get eventTitleLabel => 'Título do evento';

  @override
  String get eventDescriptionLabel => 'Descrição';

  @override
  String get eventStartLabel => 'Início';

  @override
  String get eventEndLabel => 'Término (opcional)';

  @override
  String get eventLocationLabel => 'Local (opcional)';

  @override
  String get selectDateTime => 'Selecionar data e hora';

  @override
  String get eventCreated => 'Evento criado.';

  @override
  String get errorCreateEvent => 'Erro ao criar evento.';

  @override
  String get eventStartRequired => 'Defina a data e hora de início.';

  @override
  String get eventEndBeforeStart => 'O término deve ser após o início.';

  @override
  String get close => 'Fechar';

  @override
  String get searchTerritoriesHint => 'Buscar território por nome ou cidade';

  @override
  String get noSearchResults => 'Nenhum território encontrado para a busca.';

  @override
  String get clear => 'Limpar';

  @override
  String get onboardingSearchTitle => 'Buscar território';

  @override
  String get postDetailTitle => 'Publicação';

  @override
  String get feedTypeTip => 'Dica';

  @override
  String get postNotFound => 'Publicação não encontrada.';

  @override
  String get services => 'Serviços';

  @override
  String get servicesHubSubtitle => 'Tudo que a vida no território precisa — economia, serviços, decisões e cuidado com o lugar.';

  @override
  String get servicesCategoryEconomy => 'Economia local';

  @override
  String get servicesCategoryTerritoryServices => 'Serviços territoriais';

  @override
  String get servicesCategoryGovernance => 'Decisões';

  @override
  String get servicesCategoryLife => 'Vida no território';

  @override
  String get servicesCategoryTools => 'Ferramentas do território';

  @override
  String get statusLive => 'No ar';

  @override
  String get statusSoon => 'Em breve';

  @override
  String get serviceGroupBuy => 'Compra coletiva';

  @override
  String get serviceHosting => 'Hospedagem';

  @override
  String get serviceDemands => 'Demandas';

  @override
  String get serviceTrades => 'Trocas';

  @override
  String get serviceDeliveries => 'Entregas';

  @override
  String get serviceWallet => 'Carteira';

  @override
  String get serviceBabysitters => 'Babás';

  @override
  String get serviceWellness => 'Bem-estar';

  @override
  String get serviceRentals => 'Aluguéis';

  @override
  String get serviceDigitalHub => 'Hub digital';

  @override
  String get serviceTerritoryHealth => 'Saúde do território';

  @override
  String get serviceMetrics => 'Métricas';

  @override
  String get serviceSeeds => 'Banco de sementes';

  @override
  String get serviceLearning => 'Aprendizado';

  @override
  String get serviceAiAssistant => 'Assistente IA';

  @override
  String get serviceAchievements => 'Conquistas';

  @override
  String get visitorBannerTitle => 'Você está como visitante';

  @override
  String visitorBannerTitleWithTerritory(String territoryName) {
    return 'Você é visitante de $territoryName';
  }

  @override
  String get visitorBannerSubtitle => 'Confirme residência para votar e ver tudo.';

  @override
  String get visitorBannerCta =>
      'Confirme residência para votar e ver conteúdo de moradores';

  @override
  String get territoryMembershipHint =>
      'Você participa como morador ou visitante.';

  @override
  String get visitor => 'Visitante';

  @override
  String get resident => 'Morador';

  @override
  String get curator => 'Curador';

  @override
  String get profileTools => 'Ferramentas';

  @override
  String get profileStatPosts => 'Publicações';

  @override
  String get profileStatConnections => 'Conexões';

  @override
  String get profileStatInterests => 'Interesses';

  @override
  String get profileStatRole => 'Papel';

  @override
  String get profileStatPresence => 'Presença';

  @override
  String get profileStatUnavailable => '—';

  @override
  String get residencyJourneyTitle => 'Confirmar residência';

  @override
  String residencyJourneyBecomeResident(String territory) {
    return 'Torne-se morador de $territory';
  }

  @override
  String get residencyJourneyPresenceSubtitle =>
      'Moradores acessam conteúdo restrito, votam e participam da gestão.';

  @override
  String get residencyJourneyPresenceTitle => 'Presença no território';

  @override
  String get residencyJourneyPresenceHint => 'Confirmada por GPS · privada';

  @override
  String get residencyJourneyProofTitle => 'Envie um comprovante';

  @override
  String get residencyJourneyProofSubtitle =>
      'Conta de luz, água, contrato ou declaração da associação. Descreva e, se quiser, anexe uma foto.';

  @override
  String get residencyJourneyMessageLabel => 'Mensagem / comprovante';

  @override
  String get residencyJourneyMessageHint =>
      'Ex.: Conta de luz em meu nome, Rua das Palmeiras 120';

  @override
  String get residencyJourneyAttachProof => 'Anexar foto do comprovante';

  @override
  String get residencyJourneyChangeProof => 'Trocar foto';

  @override
  String get residencyJourneyRemoveProof => 'Remover foto';

  @override
  String get residencyJourneyProofAttached => 'Comprovante anexado';

  @override
  String get residencyJourneyProofOptional => 'Opcional';

  @override
  String get residencyJourneyReviewTitle => 'Revise';

  @override
  String get residencyJourneyReviewTerritory => 'Território';

  @override
  String get residencyJourneyReviewPresence => 'Presença GPS';

  @override
  String get residencyJourneyReviewPresenceValue => 'Confirmada';

  @override
  String get residencyJourneyReviewMessage => 'Comprovante';

  @override
  String get residencyJourneyReviewMessageEmpty => 'Sem mensagem';

  @override
  String get residencyJourneyReviewProofPhoto => 'Foto';

  @override
  String get residencyJourneyReviewProofPhotoAttached => 'Anexada';

  @override
  String get residencyJourneyReviewProofPhotoNone => 'Não anexada';

  @override
  String get residencyJourneyReviewAnalysis => 'Análise';

  @override
  String get residencyJourneyReviewAnalysisValue => 'Curadoria local';

  @override
  String get residencyJourneySendRequest => 'Enviar solicitação';

  @override
  String get residencyJourneyUnderstood => 'Entendi';

  @override
  String get residencyJourneySuccessTitle => 'Solicitação enviada!';

  @override
  String get residencyJourneySuccessMessage =>
      'A curadoria do território vai analisar seu comprovante. Você será avisado assim que sua residência for confirmada.';

  @override
  String get checkoutJourneyTitle => 'Checkout';

  @override
  String get checkoutBagTitle => 'Sua sacola';

  @override
  String get checkoutEmptyCart =>
      'Sua sacola está vazia. Volte ao Mercado para adicionar itens.';

  @override
  String get checkoutEmptyCartTitle => 'Sua sacola está vazia';

  @override
  String get checkoutBackToMarket => 'Ir ao Mercado';

  @override
  String get checkoutQuantity => 'Quantidade';

  @override
  String get checkoutFulfillmentTitle => 'Como receber';

  @override
  String get checkoutFulfillmentSubtitle =>
      'Escolha retirada no território ou entrega combinada com a loja.';

  @override
  String get checkoutFulfillmentPickup => 'Retirada';

  @override
  String get checkoutFulfillmentPickupHint =>
      'Combine o ponto e horário com a loja.';

  @override
  String get checkoutFulfillmentDelivery => 'Entrega';

  @override
  String get checkoutFulfillmentDeliveryHint =>
      'Combinada localmente (sem frete automático).';

  @override
  String get checkoutReviewTitle => 'Revisão e pagamento';

  @override
  String get checkoutItemsCount => 'Itens';

  @override
  String get checkoutPaymentMethod => 'Pagamento';

  @override
  String get checkoutPayPix => 'Pagar com PIX';

  @override
  String get checkoutPixHint =>
      'Geramos um código PIX para você copiar e pagar no app do banco.';

  @override
  String get checkoutSuccessTitle => 'PIX gerado';

  @override
  String get checkoutSuccessMessage =>
      'Copie o código, pague no banco e toque em «Já paguei» quando concluir.';

  @override
  String get checkoutDone => 'Concluir';

  @override
  String get pixPayBanner => 'Código PIX (copia e cola)';

  @override
  String get pixCopyCode => 'Copiar código';

  @override
  String get pixCodeCopied => 'Código PIX copiado';

  @override
  String get pixCodeUnavailable =>
      'Código indisponível. Tente novamente em instantes.';

  @override
  String get pixAlreadyPaid => 'Já paguei';

  @override
  String get pixPaymentConfirmed => 'Pagamento confirmado';

  @override
  String get pixPaymentPendingHint =>
      'Ainda não confirmamos o pagamento. Se já pagou, aguarde alguns segundos e tente de novo.';

  @override
  String get openStoreEmptyTitle => 'Você ainda não tem loja';

  @override
  String get openStoreEmptyDescription =>
      'Crie sua loja no território para publicar itens e receber pagamentos.';

  @override
  String get storePaymentsTitle => 'Pagamentos';

  @override
  String get storePaymentsEnabled => 'Aceitar pagamentos';

  @override
  String get storePaymentsEnabledHint =>
      'Clientes podem pagar pedidos desta loja via PIX.';

  @override
  String get storePaymentsDisabledHint =>
      'Pagamentos desativados — ative para receber via PIX.';

  @override
  String get storePixKeyLabel => 'Chave PIX';

  @override
  String get storePixKeyHint =>
      'A chave PIX da loja é configurada no gateway de pagamento do território. Aqui você só liga ou desliga a aceitação de pagamentos.';

  @override
  String get sellerBalanceTitle => 'Seu saldo';

  @override
  String get sellerBalanceHint =>
      'Valores do território após vendas confirmadas. O saque é processado pelo território.';

  @override
  String get sellerBalanceLoadError => 'Não foi possível carregar o saldo.';

  @override
  String get sellerBalancePending => 'Pendente';

  @override
  String get sellerBalanceReady => 'Pronto para saque';

  @override
  String get sellerBalancePaid => 'Já pago';

  @override
  String get myProductsTitle => 'Meus produtos';

  @override
  String get myProductsEmpty =>
      'Nenhum produto publicado. Toque em Adicionar para criar o primeiro.';

  @override
  String get addProduct => 'Adicionar';

  @override
  String get addProductTitle => 'Novo produto';

  @override
  String get editProductTitle => 'Editar produto';

  @override
  String get addProductDetailsTitle => 'Detalhes';

  @override
  String get addProductDescriptionTitle => 'Descrição';

  @override
  String get addProductPhotoDescriptionTitle => 'Foto e descrição';

  @override
  String get addProductDescriptionHint =>
      'Conte o que é, como usar e condições do território.';

  @override
  String get addProductReviewTitle => 'Revisão';

  @override
  String get addProductPhoto => 'Adicionar foto';

  @override
  String get changeProductPhoto => 'Trocar foto';

  @override
  String get removeProductPhoto => 'Remover foto';

  @override
  String get addProductPhotoHint => 'Toque para escolher uma foto da galeria';

  @override
  String get addProductPhotoOptionalHint =>
      'Opcional — produtos com foto vendem melhor';

  @override
  String get productPhotoLabel => 'Foto';

  @override
  String get productPhotoAttached => 'Anexada';

  @override
  String get productPhotoNone => 'Sem foto';

  @override
  String get productTitleLabel => 'Nome do produto';

  @override
  String get productCategoryLabel => 'Categoria';

  @override
  String get productPricingType => 'Preço';

  @override
  String get productPriceLabel => 'Valor';

  @override
  String get pricingFixed => 'Fixo';

  @override
  String get pricingNegotiable => 'Negociável';

  @override
  String get pricingFree => 'Gratuito';

  @override
  String get publishProduct => 'Publicar';

  @override
  String get productCreated => 'Produto publicado';

  @override
  String get productUpdated => 'Produto atualizado';

  @override
  String get productArchived => 'Produto arquivado';

  @override
  String get archiveProduct => 'Arquivar produto';

  @override
  String get archiveProductConfirm =>
      'O produto deixa de aparecer no Mercado. Você pode criar outro depois.';

  @override
  String get errorSaveProduct => 'Erro ao salvar produto.';

  @override
  String get errorUploadProductPhoto =>
      'Não foi possível enviar a foto. Tente de novo.';

  @override
  String get comingSoonJourneyTitle => 'Em breve';

  @override
  String get comingSoonVisionTitle => 'No horizonte do território';

  @override
  String comingSoonVisionMessage(String service) {
    return '$service fará parte da vida local — estamos desenhando com calma.';
  }

  @override
  String get comingSoonNotifyTitle => 'Acompanhe o progresso';

  @override
  String get comingSoonNotifyMessage =>
      'Quando estiver no ar, você encontra aqui no hub Serviços. Sem pressa, com cuidado coletivo.';

  @override
  String get comingSoonUnderstood => 'Entendi';

  @override
  String get topBarTerritoryLabel => 'Território';

  @override
  String get feedFilterNotices => 'Avisos';

  @override
  String get feedFilterNeighborhood => 'Vizinhança';

  @override
  String get feedPinnedByCouncil => 'Fixado pelo conselho';

  @override
  String feedSeenAll(String name) {
    return 'Você viu tudo de $name';
  }

  @override
  String feedSeenAllWithMembers(String name, String members) {
    return 'Você viu tudo de $name · $members moradores';
  }

  @override
  String territoryResidentsCount(String count) {
    return '$count moradores';
  }

  @override
  String onboardingCoordsPrivate(String coords) {
    return '$coords · privada';
  }

  @override
  String get postActionLike => 'Curtir';

  @override
  String get postActionComment => 'Comentar';

  @override
  String get postActionShare => 'Compartilhar';

  @override
  String get comingSoonFallbackService => 'Este serviço';

  @override
  String get assetsEmptyTitle => 'Nenhum recurso cadastrado';

  @override
  String get connectionsEmptyTitle => 'Nenhuma conexão ainda';

  @override
  String get chatKindChannel => 'Canal do território';

  @override
  String get chatKindGroup => 'Grupo';

  @override
  String get chatKindDirect => 'Conversa direta';

  @override
  String get chatStatusArchived => 'Arquivada';

  @override
  String get happeningIn => 'Acontecendo em ';

  @override
  String get eventParticipate => 'Participar';

  @override
  String eventGoing(String count) {
    return '$count vão';
  }

  @override
  String get servicesHubTitle => 'Serviços do território';

  @override
  String get exploreMapTitle => 'Mapa do território';

  @override
  String get exploreMapSubtitle => 'Lugares, trilhas, nascentes e mirantes';

  @override
  String exploreToolsOf(String territory) {
    return 'Ferramentas de ${territory}';
  }

  @override
  String get exploreSwitchTerritory => 'Trocar de território';

  @override
  String get exploreSwitchHint => 'Toque em um território para ver o feed da região ou trocar de comunidade.';

  @override
  String get badgeNew => 'Novo';

  @override
  String get postingIn => 'Publicando em ';

  @override
  String get postMedia => 'Mídia';

  @override
  String get composerChoosePhotos => 'Escolher fotos';

  @override
  String composerMediaHint(String max) {
    return 'Escolha até $max fotos. A primeira é a capa e define o formato do post.';
  }

  @override
  String get composerReorderHint => 'Arraste para mudar a ordem. A primeira foto é a capa.';

  @override
  String get composerAddMore => 'Adicionar';

  @override
  String get composerAspect => 'Formato';

  @override
  String composerTooMany(String max) {
    return 'Até $max fotos por publicação: algumas ficaram de fora.';
  }

  @override
  String composerUnreadablePhotos(String count) {
    return '$count foto(s) não abriram (formato não suportado, como HEIC). Escolha outras.';
  }

  @override
  String composerUploading(String progress) {
    return 'Enviando fotos ($progress)…';
  }

  @override
  String get caption => 'Legenda';

  @override
  String get captionHint => 'Escreva uma legenda…';

  @override
  String get informCaption => 'Escreva uma legenda';

  @override
  String get titleOptional => 'Título (opcional)';

  @override
  String get titleOptionalHint => 'Se ficar vazio, usamos a primeira linha da legenda';

  @override
  String postPhotoOf(String position) {
    return 'Foto $position';
  }

  @override
  String get composerRemovePhoto => 'Tirar foto';

  @override
  String get composerCover => 'Capa';

  @override
  String get composerAspectSquare => 'Quadrado';

  @override
  String get composerAspectPortrait => 'Retrato';

  @override
  String get composerAspectLandscape => 'Paisagem';

  @override
  String get mediaPhoto => 'Foto';

  @override
  String get mediaCamera => 'Câmera';

  @override
  String get publishInTerritory => 'Publicar no território';

  @override
  String get removeImage => 'Remover imagem';

  @override
  String get servicesIntroPrefix => 'Tudo que a vida em ';

  @override
  String get servicesIntroSuffix => ' precisa: economia, serviços, decisões e cuidado com o lugar.';

  @override
  String get myAccount => 'Minha conta';

  @override
  String get settings => 'Configurações';

  @override
  String get messages => 'Mensagens';

  @override
  String get residencyCta => 'Confirme sua residência para publicar alertas, votar e abrir sua loja.';

  @override
  String get confirmResidency => 'Confirmar residência';

  @override
  String get editInterests => 'Editar interesses';

  @override
  String get exploreTools => 'Ferramentas do território';

  @override
  String get postingInYourTerritory => 'Publicando no seu território';

  @override
  String get errorPickImage => 'Não foi possível abrir a câmera ou a galeria. Confira as permissões do app.';

  @override
  String commentsCount(String count) {
    return '${count} comentários';
  }

  @override
  String get commentsOne => '1 comentário';

  @override
  String get saved => 'Salvos';

  @override
  String get savedTabPosts => 'Posts';

  @override
  String get savedTabMarket => 'Mercado';

  @override
  String get savedEmpty => 'Nada salvo ainda';

  @override
  String get savedEmptyHint => 'Toque no marcador de um post para guardá-lo aqui.';

  @override
  String get savedMarketEmpty => 'Toque no marcador de um produto do Mercado para guardar e ver depois.';

  @override
  String get marketItemSave => 'Salvar';

  @override
  String get marketItemUnsave => 'Tirar dos salvos';

  @override
  String get marketItemSaved => 'Salvo. Está em Perfil › Salvos › Mercado.';

  @override
  String get marketItemUnsaved => 'Tirado dos salvos.';

  @override
  String get marketItemSaveError => 'Não foi possível salvar agora.';

  @override
  String get marketItemUnavailable => 'Indisponível agora';

  @override
  String get productOtherTerritory => 'Este produto é de outro território. Para comprar, troque para o território dele em Explorar.';

  @override
  String get savedRemove => 'Remover dos salvos';

  @override
  String get settingsAccount => 'Conta';

  @override
  String get settingsPreferences => 'Preferências';

  @override
  String get themeDark => 'Escuro';

  @override
  String get themeLight => 'Claro';

  @override
  String get themeSystem => 'Sistema';

  @override
  String get chatEmpty => 'Diga olá para começar a conversa.';

  @override
  String mapPointsCount(String count) {
    return '${count} pontos';
  }

  @override
  String get mapPointsOne => '1 ponto';

  @override
  String get mapLegendPlaces => 'Lugares';

  @override
  String get mapLegendWater => 'Água';

  @override
  String get mapLegendEvents => 'Eventos';

  @override
  String get mapLegendAlerts => 'Alertas';

  @override
  String get mapLegendPosts => 'Posts';

  @override
  String get mapLocate => 'Minha localização';

  @override
  String get mapPointsUnavailable => 'Pontos indisponíveis';

  @override
  String votingEndsOn(String date) {
    return 'encerra em ${date}';
  }

  @override
  String get votingEnded => 'encerrada';

  @override
  String get chooseOption => 'Escolha uma opção';

  @override
  String get confirmVote => 'Confirmar voto';

  @override
  String get residentsOnlyVoteNotice => 'Só moradores votam nas votações de moradores. Confirme residência para participar.';

  @override
  String votesCountLabel(String count) {
    return '${count} votos';
  }

  @override
  String get oneVoteLabel => '1 voto';

  @override
  String get votingWinner => 'vencedora';

  @override
  String get openStoreTitle => 'Abra sua loja';

  @override
  String get openStoreLead => 'Venda produtos e serviços direto para a sua comunidade, com pagamento via PIX.';

  @override
  String get storeBenefitListTitle => 'Anuncie produtos e serviços';

  @override
  String get storeBenefitListBody => 'Comida, artesanato, passeios, aulas.';

  @override
  String get storeBenefitPixTitle => 'Receba via PIX';

  @override
  String get storeBenefitPixBody => 'O pagamento acontece no próprio app.';

  @override
  String get storeBenefitLocalTitle => 'Confiança local';

  @override
  String get storeBenefitLocalBody => 'Compradores e vendedores do mesmo território.';

  @override
  String get storeBenefitNoFeeTitle => 'Sem mensalidade';

  @override
  String get storeBenefitNoFeeBody => 'Você só paga uma taxa quando vende pelo app.';

  @override
  String get storeFeeTitle => 'Taxa do Mercado';

  @override
  String get storeFeeDetailNoRate => 'Sem mensalidade: taxa só sobre venda confirmada pelo app, descontada no repasse.';

  @override
  String storeFeeSplit(String fund, String implementer, String platform) {
    return 'Da taxa, ${fund}% vai para o fundo do território, ${implementer}% para quem implanta a Arah aqui e ${platform}% para a plataforma.';
  }
  @override
  String get storeFeeOffApp => 'Venda combinada pelo chat e paga por fora não tem taxa.';

  @override
  String get feeItemProducts => 'Produtos';

  @override
  String get feeItemServices => 'Serviços';

  @override
  String feePerUnit(String amount) {
    return '${amount} por unidade';
  }
  @override
  String storeFeeDetailList(String list) {
    return 'Sem mensalidade. Taxa só sobre venda confirmada pelo app, descontada no repasse: ${list}.';
  }
  @override
  String get territoryFeesTitle => 'Taxa e divisão';

  @override
  String get territoryFeesLead => 'Quanto a Arah fica de cada venda confirmada pelo app neste território e para onde vai. A taxa nova vale para pedidos feitos depois de salvar; a divisão nova vale para pagamentos a partir de agora (pedidos já pagos ficam com a divisão da época).';

  @override
  String get territoryFeesRatesTitle => 'Taxa por venda';

  @override
  String get territoryFeesProductPercent => 'Produtos (%)';

  @override
  String get territoryFeesServicePercent => 'Serviços (%)';

  @override
  String get territoryFeesSplitTitle => 'Divisão da taxa';

  @override
  String get territoryFeesImplementer => 'Implementador local (%)';

  @override
  String get territoryFeesFund => 'Fundo do território (%)';

  @override
  String get territoryFeesPlatform => 'Plataforma (%)';

  @override
  String territoryFeesSum(String total) {
    return 'Soma: ${total}% (precisa dar 100%)';
  }
  @override
  String territoryFeesFloor(String min) {
    return 'A parte da plataforma não pode ficar abaixo de ${min}%.';
  }
  @override
  String get territoryFeesSave => 'Salvar';

  @override
  String get territoryFeesSaved => 'Salvo. A taxa vale para pedidos novos e a divisão para pagamentos a partir de agora.';

  @override
  String get territoryFeesSaveError => 'Não foi possível salvar.';

  @override
  String get territoryFeesLoadError => 'Não foi possível carregar a taxa.';

  @override
  String get territoryFeesReadOnly => 'Só a curadoria eleita muda a taxa e a divisão.';




  @override
  String saleFeeLine(String status, String fee) {
    return '${status} · taxa ${fee}';
  }

  @override
  String storeFeeDetail(String percent) {
    return 'Sem mensalidade: ${percent}% de cada venda confirmada pelo app, descontado no repasse.';
  }

  @override
  String get openMyStore => 'Abrir minha loja';

  @override
  String get osStartTitle => 'Por onde começar?';

  @override
  String get osStartEligibility => 'Para abrir uma loja você precisa ser morador confirmado do território.';

  @override
  String get osFromScratch => 'Começar do zero';

  @override
  String get osFromScratchBody => 'Você preenche o nome e os contatos.';

  @override
  String get osFromMap => 'Meu comércio já está no mapa';

  @override
  String get osFromMapBody => 'Escolha o lugar: nome e contatos vêm preenchidos e a curadoria confirma que é seu.';

  @override
  String get osSearchPlaces => 'Buscar lugar pelo nome';

  @override
  String get osNoPlaces => 'Nenhum lugar com esse nome no mapa.';

  @override
  String get osPlacesError => 'Não foi possível carregar os lugares do mapa.';

  @override
  String get osDetailsTitle => 'Sua loja';

  @override
  String get osWhatsapp => 'WhatsApp';

  @override
  String get osPhone => 'Telefone';

  @override
  String get osInstagram => 'Instagram';

  @override
  String get osReceiveTitle => 'Como você quer receber?';

  @override
  String get osReceiveChat => 'Combinar pelo chat';

  @override
  String get osReceiveChatBody => 'Quem compra fala com você e paga por fora. Sem taxa e sem cadastro.';

  @override
  String get osReceiveApp => 'Receber pelo app';

  @override
  String get osReceiveAppBody => 'Pix pelo app, com comprovante e repasse. Pede dados fiscais e conta de recebimento; sem mensalidade.';

  @override
  String get osReviewTitle => 'Tudo certo?';

  @override
  String osReviewPlace(String name) {
    return 'Lugar no mapa: ${name} (a curadoria confirma)';
  }
  @override
  String get osDoneTitle => 'Sua loja está no ar!';

  @override
  String get osDoneBody => 'Ela já aparece no Mercado do território.';

  @override
  String osDoneClaim(String name) {
    return 'Pedimos à curadoria para confirmar que ${name} é seu.';
  }
  @override
  String get osDoneClaimFailed => 'Não deu para pedir o lugar agora. Você pode pedir de novo em Minha loja.';

  @override
  String get osFirstProduct => 'Cadastrar primeiro produto';

  @override
  String get osSetupReceiving => 'Configurar recebimento';

  @override
  String get osLater => 'Agora não';

  @override
  String get placeClaimRowTitle => 'Lugar no mapa';

  @override
  String placeClaimPendingDetail(String name) {
    return '${name}: esperando a curadoria';
  }
  @override
  String placeClaimApprovedDetail(String name) {
    return '${name}: confirmado';
  }
  @override
  String placeClaimRejectedDetail(String name) {
    return '${name}: não confirmado';
  }
  @override
  String get placeClaimNoneDetail => 'Ligue sua loja a um lugar do mapa';

  @override
  String get placeClaimsTitle => 'Lojas no mapa';

  @override
  String get placeClaimsEmpty => 'Nenhum pedido esperando.';

  @override
  String get placeClaimsLoadError => 'Não foi possível carregar os pedidos.';

  @override
  String get placeClaimApprove => 'Confirmar';

  @override
  String get placeClaimReject => 'Recusar';

  @override
  String placeClaimLine(String store, String person) {
    return '${store} · pedido de ${person}';
  }
  @override
  String get placeClaimDecided => 'Pedido decidido.';

  @override
  String get placeClaimDecideError => 'Não foi possível decidir agora.';

  @override
  String get placeClaimTaken => 'Este lugar já tem uma loja confirmada.';

  @override
  String get placeClaimNeedsStore => 'Abra sua loja antes de pedir o lugar.';

  @override
  String placeStoreOnArah(String name) {
    return 'Loja na Arah: ${name}';
  }
  @override
  String get placeStoreSeeMarket => 'Ver no Mercado';

  @override
  String get placeIsYours => 'É o seu comércio? Abra sua loja aqui';

  @override
  String get marketDemoCreate => 'Criar dados de demonstração';

  @override
  String marketDemoCreated(String stores) {
    return 'Dados de demonstração criados: ${stores} lojas fictícias, um evento e uma votação.';
  }
  @override
  String get marketDemoAlready => 'Os dados de demonstração já estavam aqui.';

  @override
  String get marketDemoError => 'Não foi possível criar os dados de demonstração.';

  @override
  String storeActiveIn(String territory) {
    return 'Loja ativa em ${territory}';
  }

  @override
  String get storeDetailsTitle => 'Dados da loja';

  @override
  String curatorOf(String territory) {
    return 'Você é curador de ${territory}';
  }

  @override
  String get curatorLead => 'Cuide do feed, do mapa e da comunidade.';

  @override
  String get provisionalCuratorNote => 'Curadoria provisória: até a eleição de curadoria, decisões sobre moradores, moderação, créditos, taxas e equipe financeira ficam com a administração do Arah. Você já pode ligar recursos, validar lugares e alertas e convidar vizinhos.';

  @override
  String get curationQueueTitle => 'Fila de curadoria';

  @override
  String get curationStatResidents => 'Moradores';

  @override
  String get curationStatPending => 'Na curadoria';

  @override
  String get curationStatDecided => 'Decididos';

  @override
  String get curationQueueEmpty => 'Fila de curadoria zerada. Bom trabalho!';

  @override
  String get curationVotingsTitle => 'Votações do território';

  @override
  String get curationOpenVoting => 'Abrir nova votação';

  @override
  String get curationOpenVotingHint => 'Conselho, representantes, consultas';

  @override
  String get moderationStatusDone => 'Concluído';

  @override
  String get moderationStatusCancelled => 'Cancelado';

  @override
  String get moderationStatusAuto => 'Automático';

  @override
  String get addToCartAction => 'Adicionar à sacola';

  @override
  String get marketNotice => 'Economia local do território: compre de quem mora aqui.';

  @override
  String get marketDisabledTitle => 'O Mercado ainda não está ativo aqui';

  @override
  String marketDisabledTitleIn(String name) {
    return 'O Mercado ainda não está ativo em $name';
  }
  @override
  String get marketDisabledBody => 'Quem cuida do território liga o Mercado nas funções do território. Quando estiver ligado, as lojas de quem mora aqui aparecem nesta tela.';

  @override
  String get marketDisabledAction => 'Ver funções do território';

  @override
  String get subscriptionsLead => 'Apoio recorrente que mantém a infraestrutura comunitária viva e independente.';

  @override
  String get supportTerritory => 'Apoiar o território';

  @override
  String get currentPlan => 'Plano atual';

  @override
  String get choosePlan => 'Escolha um plano';

  @override
  String get noPlans => 'Nenhum plano disponível no momento.';

  @override
  String get settingsPrivacySafety => 'Privacidade e segurança';

  @override
  String get settingsAbout => 'Sobre e termos';

  @override
  String get termsOfUse => 'Termos de uso';

  @override
  String get privacyPolicy => 'Política de privacidade';

  @override
  String policyVersionLabel(String version, String date) {
    return 'Versão ${version} · vigente desde ${date}';
  }

  @override
  String get policyUnavailable => 'Nenhum documento vigente publicado por enquanto.';

  @override
  String get policyLoadError => 'Não foi possível carregar o documento.';

  @override
  String get policyGateTitle => 'Antes de continuar';

  @override
  String get policyGateIntro => 'Atualizamos os documentos abaixo. Para seguir usando o Arah, leia e aceite.';

  @override
  String get policyGateRead => 'Ler';

  @override
  String get policyGateAccept => 'Li e aceito';

  @override
  String get policyGateAcceptError => 'Não foi possível registrar o aceite. Tente de novo.';

  @override
  String get exportMyData => 'Exportar meus dados';

  @override
  String get exportMyDataHint => 'Uma cópia de tudo que o Arah guarda sobre você (LGPD).';

  @override
  String get exportReadyTitle => 'Seus dados estão prontos';

  @override
  String exportReadyBody(String size, String sections) {
    return '${size} em JSON, com: ${sections}.';
  }

  @override
  String get exportCopy => 'Copiar JSON';

  @override
  String get exportCopied => 'Dados copiados para a área de transferência.';

  @override
  String get exportError => 'Não foi possível exportar seus dados agora.';

  @override
  String get deleteAccount => 'Excluir conta';

  @override
  String get deleteAccountTitle => 'Excluir sua conta?';

  @override
  String get deleteAccountBody => 'Seus dados pessoais serão anonimizados e você sairá de todos os territórios. Isso não pode ser desfeito.';

  @override
  String get deleteAccountConfirmHint => 'Digite EXCLUIR para confirmar';

  @override
  String get deleteAccountConfirmWord => 'EXCLUIR';

  @override
  String get deleteAccountDone => 'Conta excluída. Até logo.';

  @override
  String get deleteAccountError => 'Não foi possível excluir a conta agora.';

  @override
  String get blockedAccounts => 'Contas bloqueadas';

  @override
  String get blockedAccountsEmpty => 'Você não bloqueou ninguém.';

  @override
  String get unblock => 'Desbloquear';

  @override
  String unblockedUser(String name) {
    return '${name} foi desbloqueado.';
  }

  @override
  String get reportPost => 'Denunciar post';

  @override
  String reportUser(String name) {
    return 'Denunciar ${name}';
  }

  @override
  String blockUser(String name) {
    return 'Bloquear ${name}';
  }

  @override
  String blockUserTitle(String name) {
    return 'Bloquear ${name}?';
  }

  @override
  String get blockUserBody => 'Você deixa de ver os posts e mensagens dessa pessoa, e ela não é avisada. Dá para desbloquear em Configurações.';

  @override
  String get block => 'Bloquear';

  @override
  String blockedUser(String name) {
    return '${name} foi bloqueado.';
  }

  @override
  String get blockError => 'Não foi possível bloquear agora.';

  @override
  String get reportTitle => 'Por que você está denunciando?';

  @override
  String get reportSubtitle => 'A denúncia é anônima e vai para a curadoria do território.';

  @override
  String get reportReasonSpam => 'Spam ou golpe';

  @override
  String get reportReasonHarassment => 'Assédio ou ofensa';

  @override
  String get reportReasonHate => 'Discurso de ódio';

  @override
  String get reportReasonMisinformation => 'Informação falsa';

  @override
  String get reportReasonInappropriate => 'Conteúdo impróprio';

  @override
  String get reportReasonOther => 'Outro motivo';

  @override
  String get reportDetailsHint => 'Conte mais (opcional)';

  @override
  String get reportSubmit => 'Enviar denúncia';

  @override
  String get reportSent => 'Denúncia enviada. Obrigado por cuidar do território.';

  @override
  String get reportAlreadySent => 'Você já tinha denunciado isso; seguimos acompanhando.';

  @override
  String get reportError => 'Não foi possível enviar a denúncia.';

  @override
  String get someone => 'esta pessoa';

  @override
  String get moreActions => 'Mais ações';

  @override
  String get unblockError => 'Não foi possível desbloquear agora.';

  @override
  String get exportCopyError => 'Não foi possível copiar. Tente de novo.';

  @override
  String get markAllRead => 'Marcar todas como lidas';

  @override
  String get markAllReadError => 'Não foi possível marcar como lidas agora.';

  @override
  String get appLanguage => 'Idioma';

  @override
  String get changePhoto => 'Trocar foto';

  @override
  String get photoPickError => 'Não foi possível abrir a foto.';

  @override
  String get profileUpdateError => 'Não foi possível salvar o perfil agora.';

  @override
  String get connectionPrivacy => 'Privacidade das conexões';

  @override
  String get privacyWhoCanAddMe => 'Quem pode me adicionar';

  @override
  String get privacyAddAnyone => 'Qualquer pessoa';

  @override
  String get privacyAddResidents => 'Só moradores';

  @override
  String get privacyAddConnections => 'Só amigos de amigos';

  @override
  String get privacyAddNobody => 'Ninguém';

  @override
  String get privacyWhoCanSee => 'Quem vê minhas conexões';

  @override
  String get privacySeeOnlyMe => 'Só eu';

  @override
  String get privacySeeConnections => 'Minhas conexões';

  @override
  String get privacySeeTerritory => 'Quem é do território';

  @override
  String get privacySeeEveryone => 'Todo mundo';

  @override
  String get privacyShowInProfile => 'Mostrar conexões no meu perfil';

  @override
  String get privacySaveError => 'Não foi possível salvar a privacidade agora.';

  @override
  String get eventCancel => 'Cancelar evento';

  @override
  String get eventCancelTitle => 'Cancelar este evento?';

  @override
  String get eventCancelBody => 'Quem marcou interesse ou presença vê o evento como cancelado. Isso não pode ser desfeito.';

  @override
  String get eventCancelled => 'Evento cancelado.';

  @override
  String get eventIsCancelled => 'Este evento foi cancelado.';

  @override
  String eventOrganizedBy(String name) {
    return 'Organizado por ${name}';
  }

  @override
  String get eventWhoIsGoing => 'Quem vai';

  @override
  String eventCounts(String confirmed, String interested) {
    return '${confirmed} confirmados · ${interested} com interesse';
  }

  @override
  String get eventWithdraw => 'Desistir';

  @override
  String get eventParticipantsError => 'Não foi possível carregar quem vai.';

  @override
  String get eventNoParticipants => 'Ninguém confirmou ainda.';

  @override
  String get eventGoingLabel => 'vai';

  @override
  String get eventInterestedLabel => 'interesse';

  @override
  String get eventCancelledChip => 'Cancelado';

  @override
  String get membershipVisitorHint => 'Visitante vê o que é público. Morador participa de tudo que é do território.';

  @override
  String get residencyNotVerified => 'Residência ainda não verificada.';

  @override
  String get residencyVerifiedLocation => 'Residência verificada pela localização.';

  @override
  String residencyVerifiedLocationOn(String date) {
    return 'Residência verificada pela localização em ${date}.';
  }

  @override
  String get residencyVerifiedDocument => 'Residência verificada por comprovante.';

  @override
  String residencyVerifiedDocumentOn(String date) {
    return 'Residência verificada por comprovante em ${date}.';
  }

  @override
  String get residencyVerifyTitle => 'Verificar residência';

  @override
  String get residencyVerifyLocationHint => 'Na hora, se você estiver no território agora.';

  @override
  String get residencySendDocument => 'Enviar comprovante';

  @override
  String get residencySendDocumentHint => 'Conta de luz, água ou contrato. Fica privado: só a curadoria vê.';

  @override
  String get residencyDocumentSent => 'Comprovante enviado para a curadoria.';

  @override
  String get residencyDocumentSentTitle => 'Comprovante em análise';

  @override
  String get residencyDocumentSentHint => 'A curadoria do território vai conferir e avisar você.';

  @override
  String get productDetailTitle => 'Produto';

  @override
  String get askSeller => 'Perguntar ao vendedor';

  @override
  String get askSellerHint => 'O que você quer saber? (entrega, tamanho, retirada…)';

  @override
  String get askSellerSent => 'Pergunta enviada. A loja responde por aqui ou pelo contato dela.';

  @override
  String get askSellerError => 'Não foi possível enviar a pergunta.';

  @override
  String get sellerContact => 'Contato da loja';

  @override
  String get ratingsTitle => 'Avaliações';

  @override
  String get rateProduct => 'Avaliar';

  @override
  String ratingSummary(String average, String count) {
    return '${average} · ${count} avaliações';
  }

  @override
  String get ratingsLoadError => 'Não foi possível carregar as avaliações.';

  @override
  String get noRatingsYet => 'Ainda sem avaliações.';

  @override
  String starsLabel(String count) {
    return '${count} estrelas';
  }

  @override
  String get ratingCommentHint => 'Conte como foi (opcional)';

  @override
  String get ratingSubmit => 'Enviar avaliação';

  @override
  String get ratingSent => 'Avaliação enviada. Obrigado!';

  @override
  String get ratingError => 'Não foi possível enviar a avaliação.';

  @override
  String get starsLabelOne => '1 estrela';

  @override
  String ratingSummaryOne(String average) {
    return '${average} · 1 avaliação';
  }

  @override
  String get numbersThisMonth => 'Este mês';

  @override
  String get numbersSales => 'Vendas pagas';

  @override
  String get numbersSold => 'Soma dos produtos';

  @override
  String get numbersStays => 'Estadias que começam';

  @override
  String get numbersNights => 'Noites ocupadas';

  @override
  String get numbersAgreed => 'Valor combinado';

  @override
  String get numbersWaitingReply => 'Pedidos esperando sua resposta';

  @override
  String numbersLastMonth(String value) {
    return 'Mês passado: ${value}';
  }

  @override
  String get numbersError => 'Não foi possível carregar os seus números.';

  @override
  String get storeSalesTitle => 'Vendas';

  @override
  String get storeSalesEmpty => 'Nenhuma venda ainda. Quando alguém pagar, aparece aqui.';

  @override
  String get storeSalesError => 'Não foi possível carregar as vendas.';

  @override
  String get saleStatusPending => 'Aguardando liberação';

  @override
  String get saleStatusReady => 'Pronta para repasse';

  @override
  String get saleStatusProcessing => 'Repasse em andamento';

  @override
  String get saleStatusPaid => 'Repassada';

  @override
  String get saleStatusFailed => 'Falhou';

  @override
  String get saleStatusCanceled => 'Cancelada';

  @override
  String get receivedInquiriesTitle => 'Perguntas recebidas';

  @override
  String get receivedInquiriesEmpty => 'Nenhuma pergunta ainda.';

  @override
  String get receivedInquiriesError => 'Não foi possível carregar as perguntas.';

  @override
  String get inquiryNoMessage => 'Quer saber mais sobre este produto.';

  @override
  String get directTab => 'Conversas';

  @override
  String get noDirectMessages => 'Nenhuma conversa ainda.';

  @override
  String get noDirectMessagesHint => 'Toque no ⋯ de um post ou comentário para mandar mensagem a alguém do território.';

  @override
  String get directNewConversation => 'Conversa nova';

  @override
  String directYouPrefix(String text) {
    return 'Você: ${text}';
  }

  @override
  String directUnreadLabel(String name) {
    return '${name}, mensagem não lida';
  }

  @override
  String sendMessageTo(String name) {
    return 'Mandar mensagem para ${name}';
  }

  @override
  String get directDisabled => 'Mensagens diretas estão desligadas neste território.';

  @override
  String get directOpenError => 'Não foi possível abrir a conversa.';

  @override
  String get mapSuggestPlace => 'Sugerir lugar';

  @override
  String get featuresTitle => 'Recursos do território';

  @override
  String get featuresLead => 'Território novo começa com tudo desligado. Ligue o que a comunidade vai usar; dá para mudar a qualquer momento.';

  @override
  String get featuresManageHint => 'Mercado, chat, conexões e mais';

  @override
  String get featuresLoadError => 'Não foi possível carregar os recursos.';

  @override
  String get featuresSaveError => 'Não foi possível salvar. Tente de novo.';

  @override
  String get featureMarketplace => 'Mercado';

  @override
  String get featureMarketplaceDetail => 'Moradores abrem lojas e vendem produtos e serviços.';

  @override
  String get featureChat => 'Chat';

  @override
  String get featureChatDetail => 'Liga as conversas do território.';

  @override
  String get featureChatPublicChannel => 'Canal público';

  @override
  String get featureChatPublicChannelDetail => 'Conversa aberta a quem visita o território.';

  @override
  String get featureChatResidentsChannel => 'Canal dos moradores';

  @override
  String get featureChatResidentsChannelDetail => 'Conversa só de moradores.';

  @override
  String get featureChatGroups => 'Grupos';

  @override
  String get featureChatGroupsDetail => 'Moradores verificados criam grupos.';

  @override
  String get featureChatDm => 'Mensagens diretas';

  @override
  String get featureChatDmDetail => 'Conversa entre duas pessoas.';

  @override
  String get featureConnections => 'Conexões';

  @override
  String get featureConnectionsDetail => 'Pessoas se conectam umas com as outras.';

  @override
  String get featureAlertPosts => 'Alertas no feed';

  @override
  String get featureAlertPostsDetail => 'Posts do tipo alerta aparecem no feed.';

  @override
  String get featureEventPosts => 'Eventos no feed';

  @override
  String get featureEventPostsDetail => 'Eventos aparecem no feed.';

  @override
  String get featureImages => 'Fotos nos posts';

  @override
  String get featureImagesDetail => 'Moradores anexam fotos.';

  @override
  String get featurePostEditingDisabled => 'Travar edição de posts';

  @override
  String get featurePostEditingDisabledDetail => 'Quem publicou só pode apagar e publicar de novo.';

  @override
  String get validationsTitle => 'Lugares e alertas para validar';

  @override
  String get validationsLead =>
      'Moradores sugerem lugares e avisam de alertas. Aprovar um lugar o torna oficial e visível para todos; aprovar um alerta o publica no feed quando o território mostra alertas no feed.';

  @override
  String get validationsManageHint => 'Lugares sugeridos no mapa e alertas';

  @override
  String get validationsEmpty => 'Nada esperando validação.';

  @override
  String get validationsRefresh => 'Atualizar';

  @override
  String get validationsLoadError => 'Não foi possível carregar o que espera validação.';

  @override
  String get validationsPlaces => 'Lugares sugeridos';

  @override
  String get validationsAlerts => 'Alertas';

  @override
  String get validationApprove => 'Aprovar';

  @override
  String get validationReject => 'Recusar';

  @override
  String get validationApproved => 'Aprovado.';

  @override
  String get validationRejected => 'Recusado.';

  @override
  String get validationError => 'Não foi possível registrar a decisão. Tente de novo.';

  @override
  String get entryTitle => 'Seu território';

  @override
  String get entryLocating => 'Procurando onde você está…';

  @override
  String entryEntering(String name) {
    return 'Entrando em $name…';
  }

  @override
  String entryFirstTitle(String name) {
    return 'Você é a primeira pessoa do Arah em $name';
  }

  @override
  String get entryFirstBody => 'Ninguém se cadastrou como morador aqui ainda. Ao entrar, este lugar passa a existir no Arah. Se você mora aqui, pode fundar o território e convidar seus vizinhos.';

  @override
  String entryEnterButton(String name) {
    return 'Entrar em $name';
  }

  @override
  String get entryNotHere => 'Não é aqui? Buscar outro lugar';

  @override
  String get entrySearchTitle => 'Onde você está?';

  @override
  String get entrySearchLeadNoLocation => 'Não conseguimos sua localização. Busque seu bairro ou sua cidade pelo nome.';

  @override
  String get entrySearchLead => 'Busque seu bairro ou sua cidade pelo nome.';

  @override
  String get entrySearchHint => 'Bairro ou cidade';

  @override
  String get entrySearchEmpty => 'Nada encontrado com esse nome.';

  @override
  String get entryUseLocation => 'Usar minha localização';

  @override
  String get entryNewPlace => 'Ainda não está no Arah: você entra primeiro';

  @override
  String entryNeighborhoodOf(String name) {
    return 'Bairro de $name';
  }

  @override
  String get entryCity => 'Cidade';

  @override
  String get entryError => 'Não foi possível entrar agora. Tente de novo.';

  @override
  String get entryNearby => 'Perto de você';

  @override
  String validationConfirmations(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count confirmações',
      one: '1 confirmação',
      zero: 'nenhuma confirmação',
    );
    return '$_temp0';
  }

  @override
  String get mapPickHint => 'Toque no mapa onde fica o lugar.';

  @override
  String get mapPickOutside => 'Toque dentro do contorno do território.';

  @override
  String get mapSuggestHint => 'Moradores confirmam antes de virar lugar oficial do território.';

  @override
  String get mapPlaceName => 'Nome do lugar';

  @override
  String get mapSendSuggestion => 'Enviar sugestão';

  @override
  String get mapPlaceSuggested => 'Sugestão enviada. Agora é com os moradores.';

  @override
  String get mapSuggestError => 'Não foi possível enviar a sugestão.';

  @override
  String get mapConfirmPlace => 'Confirmar que existe';

  @override
  String get mapPlaceConfirmed => 'Obrigado por confirmar.';

  @override
  String get mapConfirmResidentsOnly => 'Só moradores podem confirmar lugares.';

  @override
  String get mapConfirmError => 'Não foi possível confirmar.';

  @override
  String get placeCategoryBusiness => 'Comércio ou serviço';

  @override
  String get placeCategoryGovernment => 'Órgão público';

  @override
  String get placeCategoryPublic => 'Espaço público';

  @override
  String get placeCategoryNature => 'Espaço natural';

  @override
  String get personProfileTitle => 'Perfil';

  @override
  String viewProfileOf(String name) {
    return 'Ver perfil de ${name}';
  }

  @override
  String personMemberSince(String date) {
    return 'No Arah desde ${date}';
  }

  @override
  String get personSendMessage => 'Mensagem';

  @override
  String get personConnect => 'Conectar';

  @override
  String get personConnected => 'Conectados';

  @override
  String get personRequestSent => 'Pedido enviado';

  @override
  String get personRequestReceived => 'Responder pedido';

  @override
  String personConnectSent(String name) {
    return 'Pedido de conexão enviado para ${name}.';
  }

  @override
  String get personConnectError => 'Não foi possível enviar o pedido de conexão.';

  @override
  String get personStatEvents => 'Eventos';

  @override
  String get personStatPlaces => 'Lugares';

  @override
  String get personProfilePrivate => 'Perfil privado';

  @override
  String personProfilePrivateHint(String name) {
    return '${name} mostra o perfil só para algumas pessoas.';
  }

  @override
  String get personProfileNotFound => 'Pessoa não encontrada.';

  @override
  String personBlockedNotice(String name) {
    return 'Você bloqueou ${name}. Desbloqueie em Configurações para conversar de novo.';
  }

  @override
  String get residencyRequestsTitle => 'Pedidos para morar';

  @override
  String get residencyRequestsLead => 'Quem pediu para ser morador e chegou até você. Aprovar torna a pessoa moradora do território.';

  @override
  String get residencyRequestsEmpty => 'Nenhum pedido esperando.';

  @override
  String get residencyRequestsLoadFailed => 'Não foi possível conferir os pedidos agora.';

  @override
  String get residencyRequestsEmptyHint => 'Quando alguém pedir para morar e o pedido chegar a você, ele aparece aqui.';

  @override
  String residencyRequestAsked(String time) {
    return 'pedido · ${time}';
  }

  @override
  String get residencyRequestApprove => 'Aprovar';

  @override
  String get residencyRequestReject => 'Recusar';

  @override
  String residencyRequestRejectTitle(String name) {
    return 'Recusar o pedido de ${name}?';
  }

  @override
  String get residencyRequestRejectBody => 'A pessoa continua como visitante e pode pedir de novo depois.';

  @override
  String residencyRequestApproved(String name) {
    return '${name} agora é morador.';
  }

  @override
  String residencyRequestRejected(String name) {
    return 'Pedido de ${name} recusado.';
  }

  @override
  String get residencyRequestForbidden => 'Esse pedido não está mais com você.';

  @override
  String get residencyRequestError => 'Não foi possível responder o pedido.';

  @override
  String residencyRequestsWaiting(String count) {
    return '${count} esperando resposta';
  }

  @override
  String residencyRequestTerritory(String name) {
    return 'para morar em ${name}';
  }

  @override
  String get residencyRequestAlreadyDecided => 'Esse pedido já foi respondido por outra pessoa.';

  @override
  String get couponHave => 'Tenho um cupom';

  @override
  String get couponCode => 'Código do cupom';

  @override
  String get couponApply => 'Aplicar';

  @override
  String get couponRemove => 'Remover';

  @override
  String couponApplied(String name, String discount) {
    return 'Cupom ${name}: ${discount}';
  }

  @override
  String couponPercentOff(String value) {
    return '${value}% de desconto';
  }

  @override
  String couponAmountOff(String amount) {
    return '${amount} de desconto';
  }

  @override
  String couponYouPay(String price) {
    return 'Você paga ${price}';
  }

  @override
  String get couponNotFound => 'Cupom não encontrado.';

  @override
  String get couponInvalid => 'Esse cupom venceu ou não vale mais.';

  @override
  String get couponCheckError => 'Não foi possível conferir o cupom.';

  @override
  String get metricsLead => 'Últimos 30 dias no território. Membros é o total de moradores; novos são quem entrou no período.';

  @override
  String metricsLeadNamed(String name) {
    return 'Últimos 30 dias em ${name}. Membros é o total de moradores; novos são quem entrou no período.';
  }

  @override
  String get metricsMembers => 'Membros';

  @override
  String get metricsNewMembers => 'Novos membros';

  @override
  String get metricsPosts => 'Posts';

  @override
  String get metricsEvents => 'Eventos';

  @override
  String get metricsMarket => 'Mercado';

  @override
  String metricsSales(String count, String amount) {
    return '${count} vendas · ${amount}';
  }

  @override
  String get residencyRequestViewProof => 'Ver comprovante';

  @override
  String get residencyRequestProofForbidden => 'Só a curadoria do território vê o comprovante.';

  @override
  String get residencyRequestProofError => 'Não foi possível abrir o comprovante.';

  @override
  String get residencyRequestProofUnreadable => 'Esse arquivo não pode ser mostrado aqui.';

  @override
  String get inquiryAnswered => 'Respondida';

  @override
  String get inquiryReplyTitle => 'Responder pergunta';

  @override
  String get inquiryReplyHint => 'Sua resposta (quem perguntou vê no produto)';

  @override
  String get inquiryReplySend => 'Enviar resposta';

  @override
  String get inquiryReplyUpdate => 'Atualizar resposta';

  @override
  String get inquiryReplySent => 'Resposta enviada.';

  @override
  String get inquiryReplyError => 'Não foi possível enviar a resposta.';

  @override
  String get myQuestionsTitle => 'Suas perguntas';

  @override
  String storeReplied(String reply) {
    return 'A loja respondeu: ${reply}';
  }

  @override
  String get waitingStoreReply => 'Esperando a resposta da loja.';

  @override
  String get votingTypeElection => 'Eleição';

  @override
  String get electionCandidatesLabel => 'Candidatos';

  @override
  String get electionCandidatesHint => 'Só moradores do território podem concorrer. O nome aparece na cédula.';

  @override
  String get addCandidate => 'Adicionar candidato';

  @override
  String get removeCandidate => 'Tirar candidato';

  @override
  String get candidatePitchLabel => 'Proposta (opcional)';

  @override
  String get electionNeedsTwoCandidates => 'A eleição precisa de pelo menos 2 candidatos.';

  @override
  String get searchResidentsHint => 'Buscar morador pelo nome';

  @override
  String get noResidentsFound => 'Nenhum morador encontrado.';

  @override
  String get demandsLead => 'Peça ao território o que você precisa ou ofereça o que sabe fazer. Os vizinhos respondem.';

  @override
  String get demandsTabOpen => 'Abertos';

  @override
  String get demandsTabMine => 'Meus pedidos';

  @override
  String get demandsEmptyOpen => 'Nenhum pedido aberto por aqui.';

  @override
  String get demandsEmptyOpenHint => 'Precisa de algo? Peça ao território.';

  @override
  String get demandsEmptyMine => 'Você ainda não pediu nada.';

  @override
  String get demandAsk => 'Pedir ou oferecer';

  @override
  String get demandNewTitle => 'Novo pedido';

  @override
  String get demandKindItem => 'Coisa';

  @override
  String get demandKindService => 'Serviço';

  @override
  String get demandTitleLabel => 'O que você procura?';

  @override
  String get demandDescriptionLabel => 'Detalhes (opcional)';

  @override
  String get demandCategoryLabel => 'Categoria (opcional)';

  @override
  String get demandBudgetLabel => 'Quanto pode pagar (opcional)';

  @override
  String get demandResidentsOnly => 'Só moradores veem';

  @override
  String get demandPublish => 'Publicar pedido';

  @override
  String get demandCreated => 'Pedido publicado.';

  @override
  String get demandOnlyResidents => 'Só moradores podem pedir. Confirme sua residência para pedir.';

  @override
  String get demandNoOffers => 'Sem ofertas ainda';

  @override
  String get demandOneOffer => '1 oferta';

  @override
  String demandOffersCount(String count) {
    return '${count} ofertas';
  }

  @override
  String demandBy(String name) {
    return 'Pedido por ${name}';
  }

  @override
  String demandBudget(String amount) {
    return 'Até ${amount}';
  }

  @override
  String demandNeededBy(String date) {
    return 'Precisa até ${date}';
  }

  @override
  String get demandStatusActive => 'Aberto';

  @override
  String get demandStatusAccepted => 'Combinado';

  @override
  String get demandStatusFulfilled => 'Atendido';

  @override
  String get demandStatusCancelled => 'Cancelado';

  @override
  String get offerStatusPending => 'Aguardando';

  @override
  String get offerStatusAccepted => 'Escolhida';

  @override
  String get offerStatusDeclined => 'Não escolhida';

  @override
  String get offerStatusWithdrawn => 'Você desistiu';

  @override
  String get demandOffersTitle => 'Ofertas';

  @override
  String get demandYourOffer => 'Sua oferta';

  @override
  String get demandMakeOffer => 'Oferecer';

  @override
  String get demandOfferMessageLabel => 'O que você oferece';

  @override
  String get demandOfferPriceLabel => 'Preço (em branco: de graça ou a combinar)';

  @override
  String get demandOfferAvailabilityLabel => 'Quando consegue (opcional)';

  @override
  String get demandOfferSend => 'Enviar oferta';

  @override
  String get demandOfferSent => 'Oferta enviada.';

  @override
  String get demandOfferFree => 'De graça ou a combinar';

  @override
  String get demandAccept => 'Escolher';

  @override
  String get demandDecline => 'Recusar';

  @override
  String get demandWithdraw => 'Desistir';

  @override
  String get demandCancel => 'Cancelar pedido';

  @override
  String get demandFulfill => 'Foi atendido';

  @override
  String get demandCancelConfirm => 'Cancelar este pedido? As ofertas em aberto serão recusadas.';

  @override
  String get demandTalk => 'Conversar';

  @override
  String get demandClosedForOffers => 'Este pedido não recebe mais ofertas.';

  @override
  String get demandOfferHint => 'Só quem pediu vê a sua oferta.';

  @override
  String get demandActionError => 'Não foi possível concluir. Tente de novo.';

  @override
  String get demandAcceptedMsg => 'Oferta escolhida. Combinem os detalhes por mensagem.';

  @override
  String get demandFulfilledMsg => 'Pedido marcado como atendido.';

  @override
  String get demandCancelledMsg => 'Pedido cancelado.';

  @override
  String get demandNoOffersForYou => 'Ninguém ofereceu ainda. Avisamos quando chegar uma oferta.';

  @override
  String get demandDeclinedMsg => 'Oferta recusada.';

  @override
  String get demandWithdrawnMsg => 'Você desistiu da oferta.';

  @override
  String get demandCounter => 'Contrapropor';

  @override
  String get demandCounterTitle => 'Fazer contraproposta';

  @override
  String demandCounterHint(String name) {
    return 'Diga a $name o valor ou o dia que seria melhor. O que ficar em branco não muda.';
  }

  @override
  String demandCounterWhenHint(String name) {
    return 'Diga a $name quando seria melhor.';
  }

  @override
  String get demandCounterPriceLabel => 'Novo valor';

  @override
  String get demandCounterWhenLabel => 'Quando seria melhor';

  @override
  String get demandCounterSend => 'Enviar contraproposta';

  @override
  String get demandCounterNothing => 'Diga o que muda.';

  @override
  String demandCounterWaiting(String terms) {
    return 'Sua contraproposta: $terms. Esperando resposta.';
  }

  @override
  String demandCounterReceived(String name, String terms) {
    return 'Contraproposta de $name: $terms';
  }

  @override
  String get demandCounterAccept => 'Aceitar contraproposta';

  @override
  String get demandCounterDecline => 'Manter como está';

  @override
  String get demandCounterSentMsg => 'Contraproposta enviada.';

  @override
  String get demandCounterAcceptedMsg =>
      'Está combinado. Acertem os detalhes por mensagem.';

  @override
  String get demandCounterDeclinedMsg =>
      'Contraproposta recusada. O que você ofereceu continua valendo.';

  @override
  String get offerStatusWithdrawnOther => 'Retirada';

  @override
  String get demandInvalidAmount => 'Valor inválido. Use só números, como 50 ou 50,90.';

  @override
  String get demandLoadMoreFailed => 'Não foi possível carregar mais.';

  @override
  String get demandRefreshFailed => 'Não foi possível atualizar. Mostrando o que já estava aqui.';

  @override
  String get producersTitle => 'Produtores do território';

  @override
  String get producersLead => 'Lojas de quem produz aqui, com o que cada uma tem à venda.';

  @override
  String get producersEmpty => 'Nenhuma loja marcou “Produzo aqui” ainda';

  @override
  String get producersEmptyHint => 'Se você produz, ligue “Produzo aqui” em Mercado, na aba Minha loja.';

  @override
  String get producersNothingForSale => 'Nada à venda agora';

  @override
  String get storeProducesLocally => 'Produzo aqui';

  @override
  String get storeProducesLocallyDetail => 'A loja aparece em Produtores do território';

  @override
  String get groupBuyProductPick => 'De um produtor do território (opcional)';

  @override
  String get groupBuyProductPickHint => 'Escolha o produto, e quem entrar vê de quem ele vem.';

  @override
  String groupBuyProductFrom(String store) {
    return 'De ${store}';
  }

  @override
  String get groupBuyProductRemove => 'Tirar o produto';

  @override
  String get groupBuyNextItemsSaving => 'Só um instante: atualizando a votação.';

  @override
  String get groupBuysLead => 'Quanto mais gente entra, menor o preço. Combine o pagamento com quem organiza.';

  @override
  String get groupBuysTabOpen => 'Abertas';

  @override
  String get groupBuysTabMine => 'Minhas';

  @override
  String get groupBuysEmptyOpen => 'Nenhuma compra coletiva aberta por aqui.';

  @override
  String get groupBuysEmptyOpenHint => 'Junte vizinhos para comprar melhor: abra uma compra coletiva.';

  @override
  String get groupBuysEmptyMine => 'Você ainda não entrou nem organizou nenhuma.';

  @override
  String get groupBuyOrganize => 'Organizar compra coletiva';

  @override
  String get groupBuyOnlyResidents => 'Só moradores organizam. Você pode entrar nas compras abertas.';

  @override
  String groupBuyOrganizedBy(String name) {
    return 'Organizado por ${name}';
  }

  @override
  String groupBuyUntil(String date) {
    return 'até ${date}';
  }

  @override
  String groupBuyProgress(String count, String goal, String unit) {
    return '${count}/${goal} ${unit}';
  }

  @override
  String groupBuyEach(String price) {
    return '${price} cada';
  }

  @override
  String groupBuyFrom(String count) {
    return 'a partir de ${count}';
  }

  @override
  String groupBuySaving(String amount) {
    return 'Economia de ${amount} por unidade com a faixa atual.';
  }

  @override
  String groupBuyNextTier(String count, String price) {
    return 'Faltam ${count} para cair para ${price}.';
  }

  @override
  String get groupBuyJoin => 'Entrar na compra coletiva';

  @override
  String groupBuyUpdate(String count) {
    return 'Mudar para ${count}';
  }

  @override
  String get groupBuyJoined => 'Você está participando';

  @override
  String groupBuyMine(String count) {
    return 'Você entrou com ${count}';
  }

  @override
  String get groupBuyLeave => 'Sair da compra';

  @override
  String get groupBuyQuantity => 'Quantidade';

  @override
  String get groupBuyClosedNotice => 'Esta compra não recebe mais adesões.';

  @override
  String get groupBuyParticipants => 'Quem entrou';

  @override
  String get groupBuyNoParticipants => 'Ninguém entrou ainda.';

  @override
  String get groupBuyConfirm => 'Fechar a compra';

  @override
  String get groupBuyConfirmAsk => 'Fechar a compra agora? Ninguém mais entra e todos são avisados com o preço da faixa alcançada.';

  @override
  String get groupBuyCancel => 'Cancelar compra';

  @override
  String get groupBuyCancelAsk => 'Cancelar esta compra coletiva? Todos que entraram são avisados.';

  @override
  String get groupBuyStatusOpen => 'Aberta';

  @override
  String get groupBuyStatusConfirmed => 'Fechada';

  @override
  String get groupBuyStatusCancelled => 'Cancelada';

  @override
  String get groupBuyStatusEnded => 'Prazo encerrado';

  @override
  String get groupBuyJoinedMsg => 'Pronto, você está na compra.';

  @override
  String get groupBuyLeftMsg => 'Você saiu da compra.';

  @override
  String get groupBuyConfirmedMsg => 'Compra fechada. Todos foram avisados.';

  @override
  String get groupBuyCancelledMsg => 'Compra cancelada.';

  @override
  String get groupBuyNewTitle => 'Nova compra coletiva';

  @override
  String get groupBuyTitleLabel => 'O que vamos comprar juntos?';

  @override
  String get groupBuyDescriptionLabel => 'Detalhes (fornecedor, entrega, pagamento)';

  @override
  String get groupBuyUnitLabel => 'Unidade (ex.: famílias, kg, caixas)';

  @override
  String get groupBuyGoalLabel => 'Meta (quantidade)';

  @override
  String get groupBuyDeadlineLabel => 'Prazo para entrar';

  @override
  String get groupBuyPickDate => 'Escolher data';

  @override
  String get groupBuyTiersLabel => 'Faixas de preço';

  @override
  String get groupBuyTiersHint => 'A partir de quantas unidades, e o preço de cada. Quanto mais gente, menor o preço.';

  @override
  String get groupBuyTierMin => 'A partir de';

  @override
  String get groupBuyTierPrice => 'Preço de cada';

  @override
  String get groupBuyAddTier => 'Adicionar faixa';

  @override
  String get groupBuyPublish => 'Abrir compra coletiva';

  @override
  String get groupBuyCreated => 'Compra coletiva aberta.';

  @override
  String get groupBuyInvalidForm => 'Confira os campos: meta, prazo e pelo menos uma faixa com preço.';

  @override
  String get groupBuyPricesMustDrop => 'O preço não pode subir quando a quantidade aumenta.';

  @override
  String get groupBuyActionError => 'Não foi possível concluir. Tente de novo.';

  @override
  String groupBuyTierHeader(String count, String unit) {
    return '${count}+ ${unit}';
  }

  @override
  String get groupBuyDecrease => 'Diminuir quantidade';

  @override
  String get groupBuyIncrease => 'Aumentar quantidade';

  @override
  String get groupBuyInvalidDeadline => 'Escolha um prazo entre amanhã e 180 dias.';

  @override
  String get groupBuyRepeatLabel => 'A compra se repete?';

  @override
  String get groupBuyRepeatNone => 'Não se repete';

  @override
  String get groupBuyRepeatWeekly => 'Toda semana';

  @override
  String get groupBuyRepeatBiweekly => 'A cada 2 semanas';

  @override
  String get groupBuyRepeatFourWeeks => 'A cada 4 semanas';

  @override
  String get groupBuyRepeatHint => 'Quando esta rodada fechar, a próxima abre com as mesmas condições. Quem entrou decide de novo se participa.';

  @override
  String get groupBuyRepeatChangedMsg => 'Repetição atualizada.';

  @override
  String get groupBuyNextRound => 'Ver a próxima rodada';

  @override
  String groupBuyPickup(String pickup) {
    return 'Retirada: $pickup';
  }

  @override
  String get groupBuyPickupLabel => 'Onde e quando retirar (opcional)';

  @override
  String get groupBuyPickupHint => 'Só quem entrar na compra vê.';

  @override
  String get groupBuyPickupAdd => 'Dizer onde e quando retirar';

  @override
  String get groupBuyPickupChange => 'Mudar onde e quando retirar';

  @override
  String get groupBuyPickupSave => 'Salvar a retirada';

  @override
  String get groupBuyPickupSavedMsg => 'Retirada atualizada.';

  @override
  String get groupBuyRequestDelivery => 'Pedir para um vizinho trazer';

  @override
  String groupBuyDeliveryPickup(String name) {
    return 'Com $name, que organizou a compra';
  }

  @override
  String get groupBuyDeliveryNotice => 'Todo o território vê este pedido enquanto ele está aberto. Passe o local da retirada só a quem aceitar levar.';

  @override
  String groupBuyItems(String items) {
    return 'Nesta rodada: $items.';
  }

  @override
  String get groupBuyNextItemsTitle => 'O que vem na próxima rodada?';

  @override
  String get groupBuyNextItemsHint => 'Marque quantos quiser. Vem o que pelo menos metade de quem votou escolher; se nada chegar lá, os mais votados.';

  @override
  String get groupBuyNextItemsJoinFirst => 'Entre na compra para votar.';

  @override
  String get groupBuyNextItemsClosed => 'A votação desta rodada terminou.';

  @override
  String get groupBuyNextItemsVotedMsg => 'Seu voto foi salvo.';

  @override
  String get groupBuyNextItemsAsk => 'Perguntar o que vem na próxima';

  @override
  String get groupBuyNextItemsChange => 'Mudar os itens da votação';

  @override
  String get groupBuyNextItemsAskHint => 'Liste só o que você consegue trazer pelo mesmo preço. Quem entrou na compra vota.';

  @override
  String get groupBuyNextItemsField => 'Um item por linha (de 2 a 10)';

  @override
  String get groupBuyNextItemsInvalid => 'Escreva de 2 a 10 itens diferentes, um por linha, com até 60 letras cada.';

  @override
  String get groupBuyNextItemsSave => 'Abrir a votação';

  @override
  String get groupBuyNextItemsSavedMsg => 'Votação aberta para quem entrou.';

  @override
  String get groupBuyNextItemsRemove => 'Tirar a votação';

  @override
  String get groupBuyNextItemsRemovedMsg => 'Votação tirada.';

  @override
  String groupBuyNextItemVotes(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count votos',
      one: '1 voto',
      zero: 'nenhum voto',
    );
    return '$_temp0';
  }

  @override
  String groupBuyNextItemsVoters(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count pessoas votaram.',
      one: '1 pessoa votou.',
      zero: 'Ninguém votou ainda.',
    );
    return '$_temp0';
  }

  @override
  String get staysLead => 'Estadias com quem é do território. Você pede, quem hospeda aprova, e o pagamento é combinado direto com essa pessoa: o app ainda não cobra pela estadia.';

  @override
  String get staysTabExplore => 'Explorar';

  @override
  String get staysTabTrips => 'Reservas';

  @override
  String get staysTabHosting => 'Hospedar';

  @override
  String get staysEmptyExplore => 'Nenhuma hospedagem por aqui ainda';

  @override
  String get staysEmptyExploreHint => 'Quando moradores abrirem as portas, elas aparecem aqui.';

  @override
  String get staysEmptyTrips => 'Você ainda não pediu nenhuma estadia';

  @override
  String get staysEmptyHosting => 'Você ainda não hospeda';

  @override
  String get staysEmptyHostingHint => 'Anuncie uma casa, um quarto, uma cama ou um camping. A hospedagem só aparece para membros do território.';

  @override
  String get stayHostCta => 'Anunciar hospedagem';

  @override
  String get stayOnlyResidents => 'Só moradores verificados hospedam. Visitantes podem pedir estadias.';

  @override
  String get stayRequestsReceived => 'Pedidos recebidos';

  @override
  String get stayNoRequestsReceived => 'Nenhum pedido por enquanto.';

  @override
  String get stayMyListings => 'Minhas hospedagens';

  @override
  String get stayKindWholeHome => 'Casa inteira';

  @override
  String get stayKindPrivateRoom => 'Quarto privativo';

  @override
  String get stayKindSharedRoom => 'Cama em quarto compartilhado';

  @override
  String get stayKindCamping => 'Camping';

  @override
  String get stayPaused => 'Pausada';

  @override
  String get stayNight => 'noite';

  @override
  String get stayBook => 'Reservar';

  @override
  String stayGuestsUpTo(String count) {
    return 'até ${count} hóspedes';
  }

  @override
  String get stayStatusPending => 'Esperando resposta';

  @override
  String get stayStatusAccepted => 'Aceita';

  @override
  String get stayStatusDeclined => 'Recusada';

  @override
  String get stayStatusCancelled => 'Cancelada';

  @override
  String stayGuestLabel(String name) {
    return 'Hóspede: ${name}';
  }

  @override
  String stayHostLabel(String name) {
    return 'Anfitrião: ${name}';
  }

  @override
  String stayNights(String count) {
    return '${count} noites';
  }

  @override
  String get stayGuests => 'Hóspedes';

  @override
  String get stayTotal => 'Total';

  @override
  String get stayAccept => 'Aceitar';

  @override
  String get stayDecline => 'Recusar';

  @override
  String get stayDeclineAsk => 'Recusar este pedido? A pessoa é avisada.';

  @override
  String get stayCancel => 'Cancelar estadia';

  @override
  String get stayCancelAsk => 'Cancelar esta estadia? A outra pessoa é avisada e as datas ficam livres.';

  @override
  String get stayAcceptedMsg => 'Estadia aceita. As datas ficaram ocupadas.';

  @override
  String get stayDeclinedMsg => 'Pedido recusado.';

  @override
  String get stayCancelledMsg => 'Estadia cancelada.';

  @override
  String get stayDatesTaken => 'Essas noites já estão ocupadas. Escolha outras datas.';

  @override
  String get stayActionError => 'Não foi possível concluir. Tente de novo.';

  @override
  String stayRequestSent(String name) {
    return 'Pedido enviado. ${name} vai responder.';
  }

  @override
  String get stayRequestConflict => 'As datas foram ocupadas ou você já tem um pedido esperando resposta aqui.';

  @override
  String get stayJourneyTitle => 'Reservar estadia';

  @override
  String get stayJourneySend => 'Enviar pedido';

  @override
  String get stayJourneyWhen => 'Quando você vem?';

  @override
  String get stayJourneyWho => 'Quantas pessoas?';

  @override
  String get stayJourneyReview => 'Revise o pedido';

  @override
  String get stayCheckIn => 'Entrada';

  @override
  String get stayChangeDate => 'Trocar';

  @override
  String get stayNightsLabel => 'Noites';

  @override
  String get stayFewerNights => 'Menos noites';

  @override
  String get stayMoreNights => 'Mais noites';

  @override
  String get stayFewerGuests => 'Menos pessoas';

  @override
  String get stayMoreGuests => 'Mais pessoas';

  @override
  String stayCheckOutOn(String date) {
    return 'Saída: ${date}';
  }

  @override
  String stayMinNights(String count) {
    return 'Mínimo de ${count} noites';
  }

  @override
  String get stayVerifiedResident => 'Morador verificado';

  @override
  String get stayMessageLabel => 'Recado para quem hospeda (opcional)';

  @override
  String stayPaymentNotice(String name) {
    return 'O pagamento é combinado direto com ${name} (Pix ou dinheiro). O app ainda não cobra pela estadia.';
  }

  @override
  String get stayNewTitle => 'Anunciar hospedagem';

  @override
  String get stayEditTitle => 'Editar hospedagem';

  @override
  String get stayTitleLabel => 'Nome da hospedagem';

  @override
  String get stayDescriptionLabel => 'Como é o lugar';

  @override
  String get stayPriceLabel => 'Preço por noite';

  @override
  String get stayMaxGuestsLabel => 'Cabem quantas pessoas';

  @override
  String get stayMinNightsLabel => 'Mínimo de noites';

  @override
  String get stayRulesLabel => 'Regras da casa (opcional)';

  @override
  String get stayMapView => 'Mapa';

  @override
  String get stayListView => 'Lista';

  @override
  String get staySearchHere => 'Buscar nesta área';

  @override
  String get stayMapOne => '1 hospedagem nesta área';

  @override
  String stayMapCount(String count) {
    return '${count} hospedagens nesta área';
  }

  @override
  String get stayMapEmpty => 'Nenhuma hospedagem marcada aqui. Mova o mapa ou veja a lista.';

  @override
  String get stayMapMore => 'Há mais hospedagens aqui. Aproxime o mapa para ver todas.';

  @override
  String get staySearchCta => 'Quando e quantas pessoas?';

  @override
  String get staySearchDates => 'Usar estas datas';

  @override
  String get staySearchDatesHelp => 'Escolha a entrada e a saída';

  @override
  String get staySearchAnyDates => 'Qualquer data';

  @override
  String get staySearchBadDates => 'Escolha de 1 a 60 noites.';

  @override
  String get staySearchPerson => '1 pessoa';

  @override
  String staySearchPeople(String count) {
    return '${count} pessoas';
  }

  @override
  String get staySearchApply => 'Ver hospedagens';

  @override
  String get staySearchClear => 'Limpar a busca';

  @override
  String get staySearchEmpty => 'Nada livre para essa busca';

  @override
  String get staySearchEmptyHint => 'Mude as datas, o número de pessoas ou o que o lugar precisa ter.';

  @override
  String get stayMapEmptySearch => 'Nada livre aqui para essa busca. Mova o mapa ou mude as datas.';

  @override
  String get stayWhere => 'Onde fica';

  @override
  String stayRegionGuest(String radius) {
    return 'Região aproximada, num raio de ${radius}. O ponto exato aparece quando a estadia for aceita.';
  }

  @override
  String stayRegionHost(String radius) {
    return 'Só você vê o ponto exato. Quem procura vê uma região de ${radius} de raio.';
  }

  @override
  String get stayNoPlaceHost => 'Sem lugar no mapa, esta hospedagem só aparece na lista. Marque o lugar em Editar.';

  @override
  String get stayPlaceLabel => 'Lugar no mapa';

  @override
  String get stayPlaceHint => 'Marque para quem busca pelo mapa encontrar a hospedagem.';

  @override
  String get stayMarkPlace => 'Marcar no mapa';

  @override
  String get stayChangePlace => 'Mudar o lugar';

  @override
  String get stayRemovePlace => 'Tirar do mapa';

  @override
  String get stayPickTitle => 'Onde fica a hospedagem';

  @override
  String get stayPickHint => 'Mova o mapa até o pino ficar no lugar.';

  @override
  String stayRadiusLabel(String radius) {
    return 'Região mostrada: raio de ${radius}';
  }

  @override
  String get stayRadiusHint => 'Quem procura vê um círculo deste tamanho, deslocado de propósito. O ponto exato só aparece para quem tiver a estadia aceita.';

  @override
  String get stayUsePoint => 'Usar este lugar';

  @override
  String get stayLocationFailed => 'A hospedagem foi salva, mas o lugar no mapa não. Tente de novo em Editar.';

  @override
  String get stayPrivacyNote => 'O ponto exato só aparece para quem tiver a estadia aceita. A chegada vocês combinam pela conversa.';

  @override
  String get stayPublish => 'Publicar hospedagem';

  @override
  String get stayInvalidForm => 'Preencha o nome e um preço por noite válido.';

  @override
  String get stayCreated => 'Hospedagem publicada.';

  @override
  String get staySaved => 'Alterações salvas.';

  @override
  String get stayAmenitiesTitle => 'O que o lugar tem';

  @override
  String get stayAmenitiesSearch => 'O lugar precisa ter';

  @override
  String get stayAmenityWifi => 'Wi-Fi';

  @override
  String get stayAmenityKitchen => 'Cozinha';

  @override
  String get stayAmenityPets => 'Aceita animais';

  @override
  String get stayAmenityParking => 'Estacionamento';

  @override
  String get stayAmenityWashing => 'Máquina de lavar';

  @override
  String get stayAmenityAir => 'Ar-condicionado';

  @override
  String get stayAmenityStepFree => 'Entrada sem degraus';

  @override
  String get staySave => 'Salvar hospedagem';

  @override
  String get stayUnsave => 'Tirar das salvas';

  @override
  String get staySavedMsg => 'Hospedagem salva. Está em Explorar › Salvas.';

  @override
  String get stayUnsavedMsg => 'Hospedagem tirada das salvas.';

  @override
  String get staysSavedFilter => 'Salvas';

  @override
  String get staysEmptySaved => 'Nenhuma hospedagem salva';

  @override
  String get staysEmptySavedHint => 'Toque no marcador de uma hospedagem para guardar aqui. Só você vê.';

  @override
  String get stayRules => 'Regras da casa';

  @override
  String get stayBooked => 'Datas ocupadas';

  @override
  String get stayNoBooked => 'Nenhuma data ocupada.';

  @override
  String get stayBlockDates => 'Bloquear datas';

  @override
  String get stayBlockHelp => 'Primeira e última noite bloqueadas';

  @override
  String get stayBlocked => 'Bloqueado por você';

  @override
  String get stayUnblock => 'Liberar';

  @override
  String get stayBlockedMsg => 'Datas bloqueadas. Para os vizinhos, elas aparecem ocupadas.';

  @override
  String get stayUnblockedMsg => 'Datas liberadas.';

  @override
  String get stayBlockConflict => 'Já tem uma estadia aceita nessas noites. Combine com o hóspede antes de bloquear.';

  @override
  String get stayEdit => 'Editar hospedagem';

  @override
  String get stayPause => 'Pausar hospedagem';

  @override
  String get stayResume => 'Reativar hospedagem';

  @override
  String get stayPausedMsg => 'Hospedagem pausada. Ela some da lista.';

  @override
  String get stayResumedMsg => 'Hospedagem reativada.';

  @override
  String get stayGuestsUpToOne => 'até 1 hóspede';

  @override
  String get stayOneNight => '1 noite';

  @override
  String get stayNoDates => 'Não há datas livres nos próximos 12 meses. Converse com quem hospeda.';

  @override
  String get stayCleaningLabel => 'Taxa de limpeza (opcional)';

  @override
  String get stayCleaningHint => 'Cobrada uma vez por estadia, somada ao total.';

  @override
  String get stayCleaning => 'Limpeza';

  @override
  String stayCleaningPlus(String price) {
    return '+ ${price} de limpeza';
  }

  @override
  String get stayWeekPriceLabel => 'Preço por noite, 7 noites ou mais (opcional)';

  @override
  String get stayMonthPriceLabel => 'Preço por noite, 28 noites ou mais (opcional)';

  @override
  String get stayLongStayHint => 'Menor que o preço por noite. Vale para a estadia inteira.';

  @override
  String get stayLongStayInvalid => 'O preço para quem fica mais precisa ser menor que o preço por noite.';

  @override
  String stayPriceFromNights(String price, String nights) {
    return '${price} / noite a partir de ${nights} noites';
  }

  @override
  String get stayInstantLabel => 'Reserva automática';

  @override
  String get stayInstantHint => 'Com as datas livres, o pedido já entra aceito, sem você precisar responder.';

  @override
  String get stayInstantBadge => 'Reserva automática';

  @override
  String get stayInstantNotice => 'Esta hospedagem tem reserva automática: com as datas livres, a estadia já fica confirmada.';

  @override
  String get stayInstantRulesHint => 'Se quiser, diga quando ela vale. O pedido que não cumprir espera a sua resposta.';

  @override
  String get stayInstantMaxNightsLabel => 'Até quantas noites (opcional)';

  @override
  String get stayInstantNoticeLabel => 'Dias de antecedência (opcional)';

  @override
  String get stayInstantVerifiedLabel => 'Só para quem tem a identidade verificada';

  @override
  String get stayInstantRulesInvalid => 'Na reserva automática, use de 1 a 60 noites e de 1 a 180 dias de antecedência.';

  @override
  String stayInstantOnlyFor(String rules, String name) {
    return 'Reserva automática só para: ${rules}. Os outros pedidos esperam a resposta de ${name}.';
  }

  @override
  String stayInstantRuleNights(String nights) {
    return 'estadias de até ${nights}';
  }

  @override
  String get stayInstantRuleNoticeOne => 'pedidos com pelo menos 1 dia de antecedência';

  @override
  String stayInstantRuleNotice(String days) {
    return 'pedidos com pelo menos ${days} dias de antecedência';
  }

  @override
  String get stayInstantRuleVerified => 'quem tem a identidade verificada';

  @override
  String stayInstantOutside(String name) {
    return 'Este pedido fica fora das regras da reserva automática: espera a resposta de ${name}.';
  }

  @override
  String stayInstantIfVerified(String name) {
    return 'Se a sua identidade estiver verificada, a estadia já fica confirmada. Se não, o pedido espera a resposta de ${name}.';
  }

  @override
  String get stayJourneyBook => 'Reservar';

  @override
  String stayBookedMsg(String name) {
    return 'Reserva confirmada. ${name} foi avisado.';
  }

  @override
  String get stayInstructionsLabel => 'Instruções de chegada (privadas)';

  @override
  String get stayInstructionsHint => 'Código da fechadura, Wi-Fi, onde pegar a chave. Só o hóspede confirmado vê, a partir de 2 dias antes da entrada.';

  @override
  String get stayInstructionsTitle => 'Como chegar';

  @override
  String get stayCheckInAction => 'Fazer check-in';

  @override
  String get stayCheckOutAction => 'Fazer check-out';

  @override
  String get stayCheckOutAsk => 'Marcar a saída desta estadia? A outra pessoa é avisada.';

  @override
  String get stayCheckedInMsg => 'Check-in feito. Boa estadia!';

  @override
  String get stayCheckedOutMsg => 'Check-out feito.';

  @override
  String get stayStatusInStay => 'Hospedado agora';

  @override
  String get stayStatusFinished => 'Concluída';

  @override
  String get demandFilterAll => 'Tudo';

  @override
  String get demandFilterNeeds => 'Demandas';

  @override
  String get demandFilterOffers => 'Ofertas';

  @override
  String get demandFilterOpen => 'Filtrar';

  @override
  String get demandFilterTitle => 'Filtrar demandas';

  @override
  String get demandFilterCategory => 'Categoria';

  @override
  String get demandFilterCategoryHint => 'Como está no pedido, ex.: Horta';

  @override
  String get demandFilterMaxValue => 'Valor até';

  @override
  String get demandFilterDeadline => 'Prazo';

  @override
  String get demandFilterAnyDeadline => 'Qualquer';

  @override
  String demandFilterWithinDays(String days) {
    return 'Próximos $days dias';
  }

  @override
  String get demandNeededByLabel => 'Precisa até quando? (opcional)';

  @override
  String get demandNoDeadline => 'Sem prazo';

  @override
  String get demandFilterApply => 'Ver resultados';

  @override
  String get demandsEmptyFiltered => 'Nada com esses filtros.';

  @override
  String get demandsEmptyFilteredHint => 'Mude ou limpe os filtros para ver mais.';

  @override
  String get demandOfferBadge => 'Oferta';

  @override
  String get demandDirectionNeed => 'Procuro';

  @override
  String get demandDirectionOffer => 'Ofereço';

  @override
  String get demandNewOfferTitle => 'Nova oferta';

  @override
  String get demandOfferTitleLabel => 'O que você oferece?';

  @override
  String get demandPriceLabel => 'Valor (opcional)';

  @override
  String get demandNoInterested => 'Ninguém ainda';

  @override
  String get demandOneInterested => '1 interessado';

  @override
  String demandInterestedCount(String count) {
    return '${count} interessados';
  }

  @override
  String get demandInterestedTitle => 'Interessados';

  @override
  String get demandYourInterest => 'Seu interesse';

  @override
  String get demandInterest => 'Tenho interesse';

  @override
  String get demandInterestHint => 'Conte o que você precisa; quem ofereceu escolhe com quem combinar.';

  @override
  String get demandInterestMessageLabel => 'O que você precisa';

  @override
  String get demandInterestSend => 'Enviar interesse';

  @override
  String get demandInterestSent => 'Interesse enviado.';

  @override
  String get demandPublishOffer => 'Publicar oferta';

  @override
  String demandOfferPriceTerms(String amount) {
    return 'Por ${amount}';
  }

  @override
  String get mediaSectionTitle => 'Fotos e vídeos';

  @override
  String get mediaSectionHint => 'A primeira foto vira a capa. Até 10, com 1 vídeo.';

  @override
  String get mediaAdd => 'Adicionar';

  @override
  String get mediaPickPhotos => 'Escolher fotos';

  @override
  String get mediaPickVideo => 'Escolher vídeo';

  @override
  String get mediaTakePhoto => 'Tirar foto';

  @override
  String get mediaRemove => 'Remover';

  @override
  String get mediaMakeCover => 'Usar como capa';

  @override
  String get mediaCoverBadge => 'Capa';

  @override
  String get mediaVideo => 'Vídeo';

  @override
  String get mediaTooMany => 'Cabem até 10 fotos e vídeos.';

  @override
  String get mediaOneVideo => 'Cabe 1 vídeo por anúncio.';

  @override
  String get mediaVideoTooBig => 'O vídeo passa de 50 MB. Escolha um mais curto.';

  @override
  String get mediaSaveFailed => 'Salvo, mas as fotos não subiram. Tente de novo editando.';

  @override
  String get mediaVideoFailed => 'Não deu para tocar o vídeo.';

  @override
  String get mediaClose => 'Fechar';

  @override
  String get mediaOpen => 'Ver fotos e vídeos';

  @override
  String get mediaEdit => 'Fotos e vídeos';

  @override
  String get mediaSave => 'Salvar fotos';

  @override
  String get mediaSaved => 'Fotos atualizadas.';

  @override
  String mediaPosition(String current, String total) {
    return '${current} de ${total}';
  }

  @override
  String get receivingTitle => 'Receber pelo Arah';

  @override
  String get receivingLead => 'Diga para onde vai o dinheiro do que você vende, hospeda ou organiza. O Arah repassa o valor, já sem a taxa do território, para a sua chave Pix.';

  @override
  String get receivingSettingsDetail => 'Para onde vai o dinheiro das suas vendas';

  @override
  String get receivingStatusActive => 'Pronto para receber';

  @override
  String get receivingStatusPending => 'Em análise';

  @override
  String get receivingStatusPendingBody => 'Seus dados estão guardados. Avisamos quando você puder receber pelo app.';

  @override
  String get receivingStatusRejected => 'Não aprovado';

  @override
  String get receivingStatusRejectedBody => 'Confira os dados e envie de novo.';

  @override
  String get receivingHolderLabel => 'Nome do titular';

  @override
  String get receivingPerson => 'Pessoa física';

  @override
  String get receivingCompany => 'Empresa';

  @override
  String get receivingCpfLabel => 'CPF';

  @override
  String get receivingCnpjLabel => 'CNPJ';

  @override
  String get receivingDocumentHint => 'Digite de novo para salvar';

  @override
  String get receivingPixTypeLabel => 'Tipo da chave Pix';

  @override
  String get receivingPixKeyLabel => 'Chave Pix';

  @override
  String get receivingPixEmail => 'E-mail';

  @override
  String get receivingPixPhone => 'Celular';

  @override
  String get receivingPixRandom => 'Aleatória';

  @override
  String get receivingSave => 'Salvar';

  @override
  String get receivingSaved => 'Dados de recebimento salvos.';

  @override
  String get receivingInvalidName => 'Digite o nome do titular.';

  @override
  String get receivingInvalidCpf => 'CPF inválido.';

  @override
  String get receivingInvalidCnpj => 'CNPJ inválido.';

  @override
  String get receivingInvalidPix => 'Chave Pix inválida para esse tipo.';

  @override
  String get receivingPrivacy => 'Seu documento fica guardado com segurança e só aparece mascarado.';

  @override
  String get receivingSetupCta => 'Cadastrar para receber';

  @override
  String receivingPixFromDocument(String document) {
    return 'Em branco: usamos o ${document} acima';
  }

  @override
  String receivingDocumentCurrent(String masked) {
    return 'Cadastrado: ${masked}. Digite de novo para salvar.';
  }

  @override
  String get tradesLead => 'Troque o que você tem pelo que precisa, sem dinheiro. Diga o que dá e o que quer em troca; os vizinhos propõem.';

  @override
  String get tradesTabOpen => 'Abertas';

  @override
  String get tradesTabMine => 'Minhas trocas';

  @override
  String get tradeNew => 'Propor uma troca';

  @override
  String get tradeNewTitle => 'Nova troca';

  @override
  String get tradeTitleLabel => 'O que você dá?';

  @override
  String get tradeWantsLabel => 'O que você quer em troca?';

  @override
  String get tradeWantsHint => 'Ex.: mudas de ervas, ajuda na horta';

  @override
  String get tradeWantsRequired => 'Diga o que você quer em troca.';

  @override
  String get tradePublish => 'Publicar troca';

  @override
  String get tradeCreated => 'Troca publicada.';

  @override
  String get tradeProposalsTitle => 'Propostas';

  @override
  String get tradeYourProposal => 'Sua proposta';

  @override
  String get tradePropose => 'Propor troca';

  @override
  String get tradeProposeHint => 'Diga o que você dá em troca. Quem publicou escolhe a proposta.';

  @override
  String get tradeProposalMessageLabel => 'O que você oferece em troca';

  @override
  String get tradeProposalSend => 'Enviar proposta';

  @override
  String get tradeProposalSent => 'Proposta enviada.';

  @override
  String get tradesEmptyOpen => 'Nenhuma troca aberta ainda.';

  @override
  String get tradesEmptyOpenHint => 'Comece propondo uma: o que você tem sobrando pode ser o que um vizinho procura.';

  @override
  String get tradesEmptyMine => 'Você ainda não propôs trocas.';

  @override
  String get tradeMatchesTitle => 'Combinam com a sua troca';

  @override
  String get tradeMatchBoth => 'Serve para os dois: dá o que você quer e quer o que você dá';

  @override
  String get tradeMatchGives => 'Dá o que você quer';

  @override
  String get tradeMatchWants => 'Quer o que você dá';

  @override
  String get tradeOnlyResidents => 'Só moradores publicam trocas. Visitantes podem propor.';

  @override
  String get tradeProposeShort => 'Propor';

  @override
  String get tradeBadge => 'Troca';

  @override
  String tradeWants(String wants) {
    return 'quer: ${wants}';
  }

  @override
  String demandPostedBy(String name) {
    return 'Publicado por ${name}';
  }

  @override
  String get tradeCancel => 'Cancelar troca';

  @override
  String get demandCancelOffer => 'Encerrar oferta';

  @override
  String get deliveriesLead => 'Peça a um vizinho para levar algo dentro do território, ou faça entregas você mesmo. O valor é combinado com quem entrega.';

  @override
  String get deliveriesTabMine => 'Pedidos';

  @override
  String get deliveriesTabOpen => 'Entregar';

  @override
  String get deliveriesTabRuns => 'Corridas';

  @override
  String get deliveryRequest => 'Solicitar entrega';

  @override
  String get deliveryNewTitle => 'Nova entrega';

  @override
  String get deliveryPickupLabel => 'Onde buscar';

  @override
  String get deliveryDropoffLabel => 'Onde entregar';

  @override
  String get deliveryDescriptionLabel => 'O que vai ser levado';

  @override
  String get deliverySizeSmall => 'Pequeno';

  @override
  String get deliverySizeMedium => 'Médio';

  @override
  String get deliverySizeLarge => 'Grande (carro)';

  @override
  String get deliveryFeeLabel => 'Quanto paga ao entregador (opcional)';

  @override
  String get deliveryFeeToAgree => 'A combinar';

  @override
  String get deliveryInvalidForm => 'Preencha onde buscar, onde entregar e o que vai ser levado.';

  @override
  String get deliveryCreated => 'Pedido enviado aos entregadores.';

  @override
  String get deliveryStatusOpen => 'Esperando entregador';

  @override
  String get deliveryStatusAccepted => 'Entregador a caminho';

  @override
  String get deliveryStatusPickedUp => 'Retirado';

  @override
  String get deliveryStatusDelivered => 'Entregue';

  @override
  String get deliveryStatusCancelled => 'Cancelada';

  @override
  String get deliveryAccept => 'Aceitar entrega';

  @override
  String get deliveryPickUp => 'Retirei';

  @override
  String get deliveryDeliver => 'Entreguei';

  @override
  String get deliveryRelease => 'Não vou poder ir';

  @override
  String get deliveryCancel => 'Cancelar entrega';

  @override
  String get deliveryCancelConfirm => 'O entregador, se houver, será avisado.';

  @override
  String get deliveryDone => 'Feito.';

  @override
  String get deliveryTalk => 'Conversar';

  @override
  String get deliveryBecomeCourier => 'Quero entregar';

  @override
  String get deliveryCourierLead => 'Entregadores recebem os pedidos do território e escolhem quais pegar.';

  @override
  String get deliveryCourierTitle => 'Como você entrega?';

  @override
  String get deliveryVehicleOnFoot => 'A pé';

  @override
  String get deliveryVehicleBicycle => 'Bicicleta';

  @override
  String get deliveryVehicleMotorcycle => 'Moto';

  @override
  String get deliveryVehicleCar => 'Carro';

  @override
  String get deliveryAvailable => 'Disponível para entregas';

  @override
  String get deliveryCourierSaved => 'Pronto: você recebe os pedidos.';

  @override
  String get deliveryCourierOff => 'Você está indisponível. Ligue para ver e pegar pedidos.';

  @override
  String get deliveryOnlyResidentsDeliver => 'Só moradores fazem entregas.';

  @override
  String get deliveriesEmptyMine => 'Você ainda não pediu entregas.';

  @override
  String get deliveriesEmptyOpen => 'Nenhum pedido esperando entregador.';

  @override
  String get deliveriesEmptyRuns => 'Você ainda não fez entregas.';

  @override
  String get deliveryAsCourierSettings => 'Ajustar';

  @override
  String get deliveryShareLocation => 'Mostrar onde estou';

  @override
  String deliveryShareLocationDetail(String name) {
    return 'Só ${name} vê, com esta tela aberta. Desligar apaga.';
  }

  @override
  String get deliveryLocationUnavailable => 'Não deu para saber onde você está. Confira se a localização está ligada e permitida para o Arah.';

  @override
  String get deliveryStopLocationFailed => 'Não deu para parar de mostrar onde você está. Tente de novo.';

  @override
  String deliveryCourierWhere(String name) {
    return 'Onde está ${name}';
  }

  @override
  String deliveryCourierSeen(String when) {
    return 'Última posição: ${when}';
  }

  @override
  String get deliveryTimeline => 'Andamento';

  @override
  String get deliveryRequestedAt => 'Pedido';

  @override
  String get deliverySize => 'Tamanho';

  @override
  String get deliveryFee => 'Valor';

  @override
  String get deliveryWaitingCourier => 'Os entregadores do território foram avisados.';

  @override
  String deliveryCourierLine(String name) {
    return 'Entregador: ${name}';
  }

  @override
  String deliveryRequesterLine(String name) {
    return 'Pedido por ${name}';
  }

  @override
  String get reportDemand => 'Denunciar pedido';

  @override
  String get reportOffer => 'Denunciar oferta';

  @override
  String get reportTrade => 'Denunciar troca';

  @override
  String get reportStay => 'Denunciar hospedagem';

  @override
  String get reportGroupBuy => 'Denunciar compra coletiva';

  @override
  String get reportDelivery => 'Denunciar entrega';

  @override
  String get reportTargetPost => 'Post';

  @override
  String get reportTargetUser => 'Pessoa';

  @override
  String get reportTargetDemand => 'Pedido ou oferta';

  @override
  String get reportTargetStay => 'Hospedagem';

  @override
  String get reportTargetGroupBuy => 'Compra coletiva';

  @override
  String get reportTargetDelivery => 'Entrega';

  @override
  String moderationReportTitle(String target, String label) {
    return '${target}: ${label}';
  }

  @override
  String moderationReportReason(String reason) {
    return 'Motivo: ${reason}';
  }

  @override
  String get errorSave => 'Não deu para salvar. Tente de novo.';

  @override
  String get understood => 'Entendi';

  @override
  String get walletTitle => 'Carteira';

  @override
  String get walletMembersOnly => 'Carteira só para membros';

  @override
  String get walletMembersOnlyHint => 'Entre no território como morador ou visitante para ter uma carteira aqui.';

  @override
  String walletCurrencyOf(String currency, String territory) {
    return '${currency} de ${territory}';
  }

  @override
  String get walletSend => 'Enviar';

  @override
  String get walletReceive => 'Receber';

  @override
  String get walletTopUp => 'Adicionar';

  @override
  String get walletTopUpSoonTitle => 'Adicionar com reais: em breve';

  @override
  String get walletTopUpSoonBody => 'Por enquanto a moeda nasce dos créditos comunitários que a curadoria dá por contribuições e circula entre vizinhos. Comprar com reais chega quando o modelo estiver definido.';

  @override
  String get walletGiveCredits => 'Dar créditos comunitários';

  @override
  String walletCreditLeft(String amount) {
    return 'Ainda dá para dar ${amount} este mês';
  }

  @override
  String walletInCirculation(String amount) {
    return '${amount} no território';
  }

  @override
  String walletCreditedThisMonth(String credited, String cap) {
    return 'Créditos do mês: ${credited} de ${cap}';
  }

  @override
  String get walletSeeCredits => 'Ver a lista pública de créditos';

  @override
  String get walletMovements => 'Movimentações';

  @override
  String get walletNoMovements => 'Nada por aqui ainda';

  @override
  String get walletNoMovementsHint => 'Quando você enviar, receber ou ganhar créditos, aparece aqui.';

  @override
  String get walletEntryCredit => 'Crédito comunitário';

  @override
  String walletEntryCreditBy(String name) {
    return 'dado por ${name}';
  }

  @override
  String get walletEntryReversal => 'Estorno';

  @override
  String walletEntryReceivedFrom(String name) {
    return 'Recebido de ${name}';
  }

  @override
  String walletEntrySentTo(String name) {
    return 'Enviado para ${name}';
  }

  @override
  String walletSendTitle(String currency) {
    return 'Enviar ${currency}';
  }

  @override
  String get walletHowMuch => 'Quanto você quer enviar?';

  @override
  String walletAvailable(String amount) {
    return 'Disponível: ${amount}';
  }

  @override
  String get walletOverBalance => 'O valor passa do seu saldo.';

  @override
  String walletOtherAmount(String max) {
    return 'Outro valor (até ${max})';
  }

  @override
  String get walletToWhom => 'Para quem?';

  @override
  String get walletSearchPerson => 'Buscar pelo nome';

  @override
  String get walletNoPeople => 'Ninguém encontrado no território.';

  @override
  String get walletResident => 'Morador';

  @override
  String get walletVisitor => 'Visitante';

  @override
  String get walletNoteLabel => 'Recado (opcional)';

  @override
  String get walletNote => 'Recado';

  @override
  String get walletConfirmTitle => 'Confira antes de confirmar';

  @override
  String walletToName(String name) {
    return 'para ${name}';
  }

  @override
  String get walletStaysInTerritory => 'A moeda circula só dentro deste território.';

  @override
  String get walletConfirmSend => 'Confirmar envio';

  @override
  String walletSent(String amount, String name) {
    return '${amount} enviados para ${name}';
  }

  @override
  String get walletInsufficient => 'Saldo insuficiente.';

  @override
  String get walletRecipientGone => 'Essa pessoa não está mais no território.';

  @override
  String get walletSendError => 'Não deu para concluir. Tente de novo.';

  @override
  String get walletUnconfirmed => 'Não deu para saber se foi concluído. Tente de novo: nada é lançado duas vezes.';

  @override
  String walletReceiveTitle(String currency) {
    return 'Receber ${currency}';
  }

  @override
  String get walletReceiveLead => 'Mostre o QR ou mande o link: quem abrir já começa o envio para você.';

  @override
  String get walletQrLabel => 'QR para receber';

  @override
  String get walletReceiver => 'Quem recebe';

  @override
  String get walletLabel => 'Carteira';

  @override
  String get walletCurrentBalance => 'Saldo atual';

  @override
  String get walletCopyLink => 'Copiar link';

  @override
  String get walletLinkCopied => 'Link copiado';

  @override
  String get walletCreditsTitle => 'Créditos comunitários';

  @override
  String walletCreditsLead(String currency) {
    return 'Todo ${currency} nasce aqui: créditos que a curadoria dá por contribuições ao território, com o motivo, à vista de todos os membros.';
  }

  @override
  String get walletGiveCredit => 'Dar crédito';

  @override
  String get walletCapReached => 'O teto de créditos deste mês já foi atingido.';

  @override
  String get walletNoCredits => 'Nenhum crédito ainda';

  @override
  String get walletNoCreditsHint => 'Quando a curadoria reconhecer uma contribuição, ela aparece aqui.';

  @override
  String get walletCreditToWhom => 'Quem contribuiu?';

  @override
  String get walletCreditHowMuch => 'Quanto e por quê?';

  @override
  String get walletCreditReason => 'Motivo';

  @override
  String get walletCreditReasonHint => 'Ex.: mutirão de limpeza do costão';

  @override
  String get walletAmount => 'Valor';

  @override
  String get walletCreditIsPublic => 'Este crédito entra na lista pública, com o motivo e o seu nome.';

  @override
  String get walletConfirmCredit => 'Dar crédito';

  @override
  String walletCreditGiven(String amount, String name) {
    return '${amount} para ${name}';
  }

  @override
  String get walletCuratorsOnly => 'Só a curadoria pode fazer isso.';

  @override
  String get walletSettingsTitle => 'Ajustes da moeda';

  @override
  String get walletSettingsDefaults => 'O território usa os valores padrão. Ajuste o que fizer sentido para a comunidade.';

  @override
  String get walletSettingsCustomized => 'A curadoria já ajustou a moeda deste território.';

  @override
  String get walletSettingsCurrency => 'Moeda';

  @override
  String get walletSettingsName => 'Nome';

  @override
  String get walletSettingsSymbol => 'Símbolo';

  @override
  String get walletSettingsLimits => 'Limites';

  @override
  String get walletSettingsMonthlyCap => 'Teto de créditos por mês';

  @override
  String get walletSettingsMonthlyCapHint => '0 = a curadoria não cria moeda neste mês.';

  @override
  String get walletSettingsMaxTransfer => 'Máximo por envio';

  @override
  String get walletSettingsMaxCredit => 'Máximo por crédito';

  @override
  String get walletSettingsShortcuts => 'Atalhos de valor';

  @override
  String get walletSettingsTransferPresets => 'Atalhos do Enviar';

  @override
  String get walletSettingsCreditPresets => 'Atalhos do Dar crédito';

  @override
  String get walletSettingsPresetsHint => 'Até 6 valores separados por vírgula, dentro do máximo.';

  @override
  String get walletSettingsNameInvalid => 'O nome precisa ter de 1 a 40 caracteres.';

  @override
  String get walletSettingsSymbolInvalid => 'O símbolo precisa ter de 1 a 6 caracteres.';

  @override
  String get walletSettingsAmountsInvalid => 'Os máximos precisam ser pelo menos 1 (o teto pode ser 0).';

  @override
  String get walletSettingsPresetsInvalid => 'Use até 6 atalhos, cada um dentro do máximo.';

  @override
  String get walletSettingsSaved => 'Ajustes salvos';

  @override
  String get walletRulesTitle => 'Regras da moeda';

  @override
  String get walletRulesSee => 'Ver as regras da moeda';

  @override
  String get walletRulesNow => 'O que vale hoje';

  @override
  String get walletRulesHistory => 'O que já mudou';

  @override
  String get walletRulesNoHistory => 'Nenhuma mudança registrada';

  @override
  String get walletRulesNoHistoryHint => 'Quando a curadoria mudar uma regra, aparece aqui o que mudou e quem mudou.';

  @override
  String walletRulesChange(String rule, String from, String to) {
    return '${rule}: de ${from} para ${to}';
  }

  @override
  String get walletRulesNoPresets => 'nenhum';

  @override
  String get fundTitle => 'Caixa comum';

  @override
  String get fundSee => 'Veja quanto há e em que já foi usada';

  @override
  String get fundLead => 'Cada pessoa põe o que quiser, e a curadoria usa para apoiar alguém do território. Tudo o que sai fica à vista dos membros, com o motivo.';

  @override
  String get fundBalance => 'Na caixa agora';

  @override
  String fundMyBalance(String amount) {
    return 'Seu saldo: ${amount}';
  }

  @override
  String get fundContribute => 'Pôr na caixa';

  @override
  String get fundContributeTitle => 'Quanto você quer pôr na caixa?';

  @override
  String get fundContributePrivate => 'Na lista aparece só o valor, sem o seu nome.';

  @override
  String fundContributed(String amount) {
    return 'Você pôs ${amount} na caixa comum';
  }

  @override
  String get fundAllocate => 'Apoiar alguém';

  @override
  String get fundToWhom => 'Quem vai receber o apoio?';

  @override
  String get fundHowMuch => 'Quanto e para quê?';

  @override
  String fundAvailable(String amount) {
    return 'Na caixa: ${amount}';
  }

  @override
  String get fundPurpose => 'Para quê';

  @override
  String get fundPurposeHint => 'Ex.: conserto do telhado depois da chuva';

  @override
  String get fundIsPublic => 'Todos os membros veem este apoio: o valor, o motivo, quem recebe e o seu nome.';

  @override
  String get fundConfirm => 'Confirmar apoio';

  @override
  String get fundNotEnough => 'A caixa não tem mais esse valor.';

  @override
  String get fundMovements => 'O que entrou e saiu';

  @override
  String get fundEmpty => 'Nada na caixa ainda';

  @override
  String get fundEmptyHint => 'A primeira contribuição aparece aqui.';

  @override
  String get fundEntryIn => 'Contribuição';

  @override
  String get fundEntryMine => 'Sua contribuição';

  @override
  String fundEntryOut(String name) {
    return 'Apoio para ${name}';
  }

  @override
  String fundEntryReleasedBy(String name) {
    return 'liberado por ${name}';
  }

  @override
  String get walletEntryFundIn => 'Posto na caixa comum';

  @override
  String get walletEntryFundOut => 'Apoio da caixa comum';
  String get foundingTitle => 'Fundar o território';

  @override
  String get foundingUseLocation => 'Usar minha localização';

  @override
  String get foundingGoToTerritory => 'Ir para o território';

  @override
  String get foundingCopyInvite => 'Copiar convite para vizinhos';

  @override
  String foundingInviteText(String territory) {
    return 'Acabei de fundar ${territory} no Arah, o app do nosso território. Baixe e entre: vamos cuidar daqui juntos.';
  }

  @override
  String get foundingInviteCopied => 'Convite copiado. Mande para quem mora aqui.';

  @override
  String get foundingNoLocation => 'Não conseguimos sua localização. Ative a localização e tente de novo.';

  @override
  String foundingOutside(String territory) {
    return 'Sua localização está fora de ${territory}. Para fundar, você precisa estar no território.';
  }

  @override
  String foundingTaken(String territory) {
    return 'Alguém já fundou ${territory}. Peça para morar aqui pela confirmação de residência.';
  }
  @override
  String foundingTakenTitle(String territory) {
    return '$territory já foi fundado';
  }

  @override
  String get foundingDisabled => 'A fundação de territórios está desligada no momento.';

  @override
  String get foundingError => 'Não foi possível fundar agora. Tente de novo.';

  @override
  String foundingIntroTitle(String territory) {
    return 'Seja a primeira pessoa de ${territory}';
  }

  @override
  String get foundingIntroLead => 'Ninguém mora aqui no Arah ainda. Quem funda abre o caminho para os vizinhos.';

  @override
  String get foundingPointLocation => 'Você confirma pela localização que está dentro do território.';

  @override
  String get foundingPointCurator => 'Sua residência fica verificada e você cuida da curadoria provisória: aprova os próximos moradores e a moderação.';

  @override
  String foundingPointUntil(String goal, String days) {
    return 'A curadoria provisória vale até o território ter ${goal} ou por ${days}.';
  }

  @override
  String get foundingPointElection => 'Depois, os moradores elegem a curadoria. Até lá, você segue cuidando.';

  @override
  String get foundingOneResident => '1 morador';

  @override
  String foundingResidentsCount(String value) {
    return '$value moradores';
  }
  @override
  String get foundingOneDay => '1 dia';

  @override
  String foundingDaysCount(String value) {
    return '$value dias';
  }

  @override
  String get foundingNotForYou => 'Você não pode fundar este território (por exemplo, se já mora em outro).';

  @override
  String get foundingConfirmTitle => 'Confirme que você está aqui';

  @override
  String foundingConfirmLead(String territory) {
    return 'Vamos usar sua localização uma vez para conferir que você está em ${territory}.';
  }

  @override
  String get foundingPrivacy => 'Sua localização exata não fica visível para ninguém.';

  @override
  String foundingWelcomeTitle(String territory) {
    return 'Você fundou ${territory}!';
  }

  @override
  String foundingWelcomeBody(String goal, String days) {
    return 'Agora convide quem mora aqui. Você cuida da curadoria até chegarmos a ${goal} ou por ${days}; depois, a comunidade elege quem cuida.';
  }

  @override
  String foundingProgress(String count, String goal) {
    return '${count} de ${goal} moradores';
  }

  @override
  String foundingBannerOpenTitle(String territory) {
    return 'Ninguém fundou ${territory} ainda';
  }

  @override
  String get foundingBannerOpenBody => 'Mora aqui? Seja a primeira pessoa.';

  @override
  String foundingBannerFounderTitle(String territory) {
    return 'Você fundou ${territory}';
  }

  @override
  String foundingBannerUntil(String date) {
    return 'você modera até ${date}';
  }

  @override
  String foundingBannerFormingTitle(String territory) {
    return '${territory} em formação';
  }

  @override
  String foundingBannerBy(String name) {
    return 'fundado por ${name}';
  }

  @override
  String foundingBannerElectionTitle(String territory) {
    return 'Hora de eleger a curadoria de ${territory}';
  }

  @override
  String get foundingBannerElectionFounder => 'A fundação terminou. Abra a eleição de curadoria em Votações.';

  @override
  String get foundingBannerElectionMember => 'A fundação terminou. Os moradores vão eleger quem cuida da curadoria.';

  @override
  String get votingTypeCuratorElection => 'Eleição de curadoria';

  @override
  String get curatorElectionHint => 'Ao fechar, as pessoas mais votadas viram curadoras do território. Num território em fundação, a eleição encerra a curadoria provisória de quem fundou, se ela não for eleita.';

  @override
  String get fiscalTitle => 'Cadastro fiscal';

  @override
  String get fiscalStatusMissing => 'Falta enviar';

  @override
  String get fiscalStatusPending => 'Em conferência';

  @override
  String get fiscalStatusApproved => 'Aprovado';

  @override
  String get fiscalStatusRejected => 'Recusado: corrija e envie de novo';

  @override
  String get fiscalLeadRequired => 'Este território pede o cadastro fiscal das lojas. Envie seu CPF ou CNPJ: depois da conferência, sua loja pode publicar produtos e receber pelo app.';

  @override
  String get fiscalLeadOptional => 'Seus dados fiscais ficam guardados para quando o território passar a pedir.';

  @override
  String get fiscalPendingBody => 'Recebemos seu cadastro. Avisamos quando a conferência terminar.';

  @override
  String get fiscalApprovedBody => 'Cadastro aprovado: sua loja pode vender neste território.';

  @override
  String fiscalRejectedBody(String reason) {
    return 'Cadastro recusado: ${reason}. Corrija e envie de novo.';
  }

  @override
  String get fiscalDocument => 'Documento';

  @override
  String get fiscalCpf => 'CPF';

  @override
  String get fiscalCnpj => 'CNPJ';

  @override
  String get fiscalFullName => 'Nome completo';

  @override
  String get fiscalLegalName => 'Razão social';

  @override
  String get fiscalRegime => 'Regime';

  @override
  String get fiscalRegimePessoaFisica => 'Pessoa física';

  @override
  String get fiscalRegimeMei => 'MEI';

  @override
  String get fiscalRegimeSimples => 'Simples Nacional';

  @override
  String get fiscalRegimePresumido => 'Lucro presumido';

  @override
  String get fiscalRegimeReal => 'Lucro real';

  @override
  String get fiscalWhere => 'Onde a loja recolhe o ISS';

  @override
  String get fiscalIbge => 'Código IBGE do município';

  @override
  String get fiscalIbgeHint => '7 dígitos. Já vem com o município do território.';

  @override
  String get fiscalCnae => 'CNAE principal (opcional)';

  @override
  String get fiscalCnaeHint => '7 dígitos, como no cartão do CNPJ.';

  @override
  String get fiscalPrivacy => 'Só você e a equipe que confere veem esses dados. Eles não aparecem na loja.';

  @override
  String get fiscalSend => 'Enviar para conferência';

  @override
  String get fiscalResend => 'Atualizar e enviar de novo';

  @override
  String get fiscalSent => 'Cadastro enviado para conferência';

  @override
  String get fiscalInvalidCpf => 'Confira o CPF: os dígitos não batem.';

  @override
  String get fiscalInvalidCnpj => 'Confira o CNPJ: os dígitos não batem.';

  @override
  String get fiscalInvalidName => 'Informe o nome ou a razão social.';

  @override
  String get fiscalInvalidIbge => 'O código do município tem 7 dígitos.';

  @override
  String get fiscalInvalidCnae => 'O CNAE tem 7 dígitos.';

  @override
  String get fiscalLoadError => 'Não deu para carregar. Toque para tentar de novo.';

  @override
  String territoryProposalTitle(String name) {
    return 'Proposta de território: ${name}';
  }

  @override
  String territoryProposalPlace(String place) {
    return 'Desenhado no mapa em ${place}';
  }

  @override
  String get territoryProposalTypeLabel => 'Proposta de território';

  @override
  String signalScore(String score) {
    return 'nota $score';
  }
  @override
  String get signalReviewTypeLabel => 'Sinal externo';

  @override
  String get signalNoValidity => 'sem validade informada';

  @override
  String signalValidUntil(String date) {
    return 'válido até $date';
  }
  @override
  String signalSource(String source) {
    return 'Fonte: $source';
  }
  @override
  String get signalPublished => 'Alerta publicado no território';

  @override
  String get signalAlreadyReviewed => 'Esse sinal já foi decidido por outra pessoa da curadoria';

  @override
  String get signalDecisionTitle => 'Decidir sinal';

  @override
  String get signalApprove => 'Aprovar';

  @override
  String get signalAdjust => 'Ajustar';

  @override
  String get signalTitleLabel => 'Título';

  @override
  String get signalSummaryLabel => 'Resumo';

  @override
  String get signalSeverityLabel => 'Gravidade';

  @override
  String get signalSeverityInfo => 'Informativo';

  @override
  String get signalSeverityWatch => 'Atenção';

  @override
  String get signalSeverityWarning => 'Alerta';

  @override
  String get signalSeverityEmergency => 'Emergência';

  @override
  String get signalValidFor => 'O sinal veio sem validade. Vale por:';

  @override
  String signalHours(String hours) {
    return '$hours h';
  }
  @override
  String get signalNotesOptional => 'Comentário (opcional)';

  @override
  String get signalNotesRequired => 'Justificativa (obrigatória)';

  @override
  String get signalJustificationRequired => 'Escreva a justificativa';

  @override
  String get signalKeepValidity => 'Manter';

  @override
  String get signalTextRequired => 'Não deixe o título nem o resumo em branco';

  @override
  String get signalValidForAdjust => 'Validade:';

  @override
  String get signalPublish => 'Publicar no território';

  @override
  String get intelligenceAlertTitle => 'Alerta do território';

  @override
  String get intelligenceAlertLoadError => 'Não foi possível carregar o alerta';

  @override
  String get intelligenceAlertNotFound => 'Alerta não encontrado';

  @override
  String get intelligenceUpdateAdded => 'Atualização publicada';

  @override
  String get intelligenceAddUpdate => 'Adicionar atualização';

  @override
  String get intelligenceUpdateHint => 'O que mudou?';

  @override
  String get intelligenceResolve => 'Encerrar o alerta (some do feed e do mapa)';

  @override
  String get intelligenceActive => 'No ar';

  @override
  String get intelligenceEnded => 'Encerrado';

  @override
  String get intelligenceAutoPublished => 'Publicado automaticamente';

  @override
  String get intelligenceTimeline => 'LINHA DO TEMPO';

  @override
  String get intelligenceKindPublished => 'Publicado';

  @override
  String get intelligenceKindUpdate => 'Atualização';

  @override
  String get intelligenceKindResolved => 'Encerrado';

  @override
  String get intelligenceKindExpired => 'Venceu';

  @override
  String get intelligenceOpenAlert => 'Ver alerta, fonte e atualizações';

  @override
  String get featureIntelligence => 'Inteligência territorial';

  @override
  String get featureIntelligenceDetail => 'Alertas de fontes externas (clima, desastres) chegam à curadoria para aprovar antes de publicar';

  @override
  String get intelligencePolicyTitle => 'Política da inteligência';

  @override
  String get intelligencePolicyLead => 'Alertas de fontes externas (clima, desastres) passam pela curadoria antes de chegar a todo mundo, exceto as categorias que o território escolher publicar sem revisão. Aqui o território decide o que entra, em quanto tempo a curadoria decide e quem é avisado.';

  @override
  String get intelligencePolicyLoadError => 'Não foi possível carregar a política.';

  @override
  String get intelligencePolicyReadOnly => 'Só a curadoria muda a política. Você vê como ela está.';

  @override
  String get intelligencePolicyDefault => 'Usando o modelo do piloto (ainda não ajustada pelo território).';

  @override
  String get intelligencePolicyCategories => 'O que entra';

  @override
  String get intelligencePolicyCategoriesHint => 'Categoria desligada é ignorada: nem chega à fila.';

  @override
  String get intelligenceCategoryClima => 'Clima';

  @override
  String get intelligenceCategoryDesastre => 'Desastres';

  @override
  String get intelligenceCategoryInfraestrutura => 'Infraestrutura (água, luz, estradas)';

  @override
  String get intelligenceCategoryDeslocamento => 'Deslocamento e trânsito';

  @override
  String get intelligenceCategorySaude => 'Saúde';

  @override
  String get intelligenceCategoryNoticias => 'Notícias';

  @override
  String get intelligenceCategoryOutros => 'Outros';

  @override
  String get intelligenceCategorySensitive => 'Sensível: sempre passa pela curadoria';

  @override
  String get intelligencePolicyQueue => 'Fila da curadoria';

  @override
  String get intelligencePolicyThresholdHint => 'Sinais com nota menor ficam registrados, mas não pedem decisão.';

  @override
  String get intelligencePolicySla => 'Prazo para decidir';

  @override
  String get intelligencePolicyNotify => 'Avisar as pessoas a partir de';

  @override
  String get intelligencePolicyNotifyHint => 'Abaixo disso, o alerta aparece no feed e no mapa, sem notificação.';

  @override
  String get intelligencePolicyAuto => 'Publicar sem revisão';

  @override
  String get intelligencePolicyAutoHint => 'Publica na hora, com o selo "publicado automaticamente". Use só para fontes oficiais e objetivas.';

  @override
  String get intelligencePolicyAutoEmpty => 'Nenhuma categoria ligada pode publicar sozinha.';

  @override
  String get intelligencePolicySave => 'Salvar política';

  @override
  String get intelligencePolicySaved => 'Política salva.';

  @override
  String get intelligencePolicySaveError => 'Não foi possível salvar a política.';

  @override
  String get intelligencePolicyHistory => 'Mudanças';

  @override
  String get intelligencePolicyNoChanges => 'Nenhuma mudança ainda.';

  @override
  String get intelligenceOpsTitle => 'Operação (administração)';

  @override
  String get intelligenceOpsEmergency => 'Desligamento de emergência';

  @override
  String get intelligenceOpsEmergencyDetail => 'Para a busca de sinais em todas as instâncias, na hora.';

  @override
  String get intelligenceOpsIngestOff => 'A busca de sinais está desligada na configuração do servidor.';

  @override
  String get intelligenceOpsNeverRun => 'ainda não buscou';

  @override
  String get intelligenceOpsLoadError => 'Não foi possível ler a situação dos provedores.';

  @override
  String get intelligenceScenario => 'Gerar sinais de demonstração';

  @override
  String get intelligenceScenarioDetail => 'Cria 3 sinais fictícios sobre o território e manda para a fila, para testar o fluxo inteiro. A fonte diz que são fictícios.';

  @override
  String get intelligenceVerifiedAlerts => 'Alertas verificados';

  @override
  String get intelligenceVerifiedAlertsHint => 'De fontes externas: aprovados pela curadoria ou publicados automaticamente pela política do território (com selo).';

  @override
  String get intelligenceVerifiedAlertsLoadError => 'Não foi possível carregar os alertas verificados. Toque para tentar de novo.';

  @override
  String get featureIntelligencePolicyDetail => 'O que entra, prazo da curadoria e quem é avisado';

  @override
  String intelligencePolicyThreshold(String value) {
    return 'Nota mínima: $value';
  }
  @override
  String intelligencePolicyMinutes(String value) {
    return '$value min';
  }
  @override
  String intelligencePolicyHours(String value) {
    return '$value h';
  }
  @override
  String intelligenceChangeThreshold(String value) {
    return 'nota mínima $value';
  }
  @override
  String intelligenceChangeSla(String value) {
    return 'prazo $value';
  }
  @override
  String intelligenceChangeNotify(String value) {
    return 'avisar a partir de $value';
  }
  @override
  String intelligenceChangeCategories(String value) {
    return 'categorias: $value';
  }
  @override
  String intelligenceChangeAuto(String value) {
    return 'sem revisão: $value';
  }
  @override
  String intelligenceOpsQuota(String value) {
    return 'cota de hoje $value';
  }
  @override
  String intelligenceOpsLastRun(String value) {
    return 'última busca $value';
  }
  @override
  String intelligenceOpsDrift(String value) {
    return 'O formato da resposta mudou: $value';
  }
  @override
  String intelligenceScenarioDone(String value) {
    return '$value sinais de demonstração na fila da curadoria.';
  }
  @override
  String get timeJustNow => 'agora';

  @override
  String timeAgoMinutes(String value) {
    return 'há $value min';
  }
  @override
  String timeAgoHours(String value) {
    return 'há $value h';
  }
  @override
  String timeToday(String value) {
    return 'hoje $value';
  }
  @override
  String timeTomorrow(String value) {
    return 'amanhã $value';
  }
  @override
  String timeYesterday(String value) {
    return 'ontem $value';
  }
  @override
  String intelligenceValidUntil(String value) {
    return 'vale até $value';
  }
  @override
  String intelligenceEndedAt(String value) {
    return 'encerrado $value';
  }
  @override
  String get intelligenceSeeAlert => 'Ver alerta';

  @override
  String get intelligenceSeeOnMap => 'Ver no mapa';

  @override
  String get intelligenceEndAlert => 'Encerrar alerta';

  @override
  String get intelligenceEndConfirmTitle => 'Encerrar este alerta?';

  @override
  String get intelligenceEndConfirmBody => 'O alerta sai do feed e do mapa e não recebe mais atualizações. A linha do tempo continua guardada.';

  @override
  String get intelligenceEndConfirm => 'Encerrar';

  @override
  String get intelligenceEndNote => 'Encerrado pela curadoria.';

  @override
  String get intelligenceAlertEnded => 'Alerta encerrado.';

  @override
  String get intelligenceScoreHow => 'Como a nota foi calculada';

  @override
  String intelligenceScoreBadge(String value) {
    return 'nota $value';
  }
  @override
  String get intelligencePolicySummaryTitle => 'Como funciona aqui';

  @override
  String intelligencePolicySummaryCategories(String value) {
    return 'Entram: $value.';
  }
  @override
  String intelligencePolicySummaryQueue(String value) {
    return 'A curadoria decide em até $value.';
  }
  @override
  String intelligencePolicySummaryThreshold(String value) {
    return 'Pedem decisão os sinais com nota a partir de $value; os de nota menor só ficam registrados.';
  }

  @override
  String intelligencePolicySummaryNotify(String value) {
    return 'Avisa as pessoas a partir de $value; abaixo disso, só no feed e no mapa.';
  }
  @override
  String intelligencePolicySummaryAuto(String value) {
    return 'Publicam sem revisão (com selo): $value.';
  }
  @override
  String get intelligencePolicySummaryNoAuto => 'Nada publica sem a curadoria.';

  @override
  String get intelligencePolicyUnsaved => 'Mudanças não salvas';

  @override
  String get intelligencePolicyDiscard => 'Descartar';

  @override
  String get intelligenceHealthHealthy => 'Saudável';

  @override
  String get intelligenceHealthDegraded => 'Instável';

  @override
  String get intelligenceHealthUnhealthy => 'Fora do ar';

  @override
  String get intelligenceHealthUnknown => 'Sem informação';

  @override
  String get wellnessActionError => 'Não deu certo. Tente de novo.';

  @override
  String get wellnessActiveLabel => 'Visível para o território';

  @override
  String get wellnessAddress => 'Endereço ou referência';

  @override
  String get wellnessAddressHint => 'Aparece para quem agenda';

  @override
  String get wellnessAgenda => 'Agenda';

  @override
  String get wellnessAllCategories => 'Todos';

  @override
  String get wellnessAudienceAll => 'Moradores e visitantes';

  @override
  String get wellnessAudienceResidents => 'Só moradores';

  @override
  String get wellnessAvailable => 'Liberado';

  @override
  String get wellnessAvailableTimes => 'Horários disponíveis';

  @override
  String get wellnessBook => 'Agendar';

  @override
  String get wellnessBookConflict => 'Esse horário não está mais disponível. Escolha outro.';

  @override
  String get wellnessBookForbidden => 'Este serviço é só para moradores.';

  @override
  String get wellnessBookedMsg => 'Sessão agendada! Você recebe a confirmação nos avisos.';

  @override
  String get wellnessCancel => 'Cancelar';

  @override
  String get wellnessCancelAnytime => 'Até o início';

  @override
  String get wellnessCancelBody => 'A vaga fica livre para outra pessoa.';

  @override
  String get wellnessCancelConfirm => 'Cancelar';

  @override
  String get wellnessCancelNoRefund => 'O prazo para reembolso já passou: cancelando agora, o valor não volta.';

  @override
  String get wellnessCancelSlot => 'Cancelar horário';

  @override
  String get wellnessCancelSlotBody => 'Todas as vagas são canceladas, quem pagou recebe o valor de volta e todos são avisados.';

  @override
  String get wellnessCancelSlotTitle => 'Cancelar este horário?';

  @override
  String get wellnessCancelTitle => 'Cancelar agendamento?';

  @override
  String get wellnessCancellation => 'Cancelamento com reembolso';

  @override
  String get wellnessCancellationLabel => 'Reembolso até';

  @override
  String get wellnessCancelled => 'Agendamento cancelado.';

  @override
  String get wellnessCapacityLabel => 'Vagas por horário';

  @override
  String get wellnessCategories => 'Tipos de serviço';

  @override
  String get wellnessCategory => 'Categoria';

  @override
  String get wellnessChooseService => 'Escolha o serviço';

  @override
  String get wellnessConfirmBooking => 'Confirmar agendamento';

  @override
  String get wellnessConfirmTitle => 'Confirme';

  @override
  String get wellnessDescription => 'Descrição';

  @override
  String get wellnessDurationLabel => 'Duração';

  @override
  String get wellnessEditService => 'Editar serviço';

  @override
  String get wellnessEditSpace => 'Editar espaço';

  @override
  String get wellnessEmptyAgenda => 'Nada agendado ainda';

  @override
  String get wellnessEmptyAgendaHint => 'Escolha um espaço ou profissional e agende um horário.';

  @override
  String get wellnessEmptyProviders => 'Nenhum profissional por aqui ainda';

  @override
  String get wellnessEmptyProvidersHint => 'Moradores que atendem podem oferecer seus serviços pela área de quem atende.';

  @override
  String get wellnessEmptySpaces => 'Nenhum espaço cadastrado ainda';

  @override
  String get wellnessEmptySpacesHint => 'Estúdios, salas e casas holísticas do território aparecem aqui com a agenda.';

  @override
  String get wellnessFormatGroup => 'Em grupo';

  @override
  String get wellnessFormatIndividual => 'Individual';

  @override
  String get wellnessFree => 'Gratuito';

  @override
  String get wellnessFreeNotice => 'É gratuito: sua vaga já fica confirmada.';

  @override
  String get wellnessFrom => 'a partir de';

  @override
  String get wellnessHoldExpired => 'O prazo do Pix acabou. Agende de novo.';

  @override
  String get wellnessHowToPay => 'Como quem agenda paga';

  @override
  String get wellnessIPaid => 'Já paguei';

  @override
  String get wellnessInvalidForm => 'Preencha os campos obrigatórios.';

  @override
  String get wellnessJourneyTitle => 'Agendar bem-estar';

  @override
  String get wellnessKeep => 'Manter';

  @override
  String get wellnessLead => 'Espaços e profissionais do território, com agenda e pagamento pelo app.';

  @override
  String get wellnessMyNextSlots => 'Meus próximos horários';

  @override
  String get wellnessMyServices => 'Meus serviços';

  @override
  String get wellnessMySpaces => 'Meus espaços';

  @override
  String get wellnessNeedsReceivingAccount => 'Para cobrar pelo app, cadastre onde receber.';

  @override
  String get wellnessNewService => 'Oferecer serviço';

  @override
  String get wellnessNewSpace => 'Cadastrar espaço';

  @override
  String get wellnessNextSlots => 'Próximos horários';

  @override
  String get wellnessNoMyServices => 'Você ainda não oferece serviços.';

  @override
  String get wellnessNoMySlots => 'Nenhum horário aberto.';

  @override
  String get wellnessNoOpenSlots => 'Nenhum horário com vaga agora.';

  @override
  String get wellnessNoSlots => 'Sem horários abertos';

  @override
  String get wellnessNoSlotsProviderHint => 'Abra um horário para as pessoas agendarem.';

  @override
  String get wellnessNoSlotsSpace => 'Agenda livre nos próximos 30 dias';

  @override
  String get wellnessNoSlotsSpaceHint => 'Os horários dos serviços marcados aqui aparecem nesta agenda.';

  @override
  String get wellnessNobodyYet => 'Ninguém agendou ainda.';

  @override
  String get wellnessOfferHere => 'Oferecer um serviço aqui';

  @override
  String get wellnessOneSpot => '1 vaga';

  @override
  String get wellnessOnlyResidents => 'Só moradores verificados cadastram espaços e oferecem serviços.';

  @override
  String get wellnessOpenSlot => 'Abrir horário';

  @override
  String get wellnessOpenToProvidersHint => 'Outros profissionais podem marcar serviços aqui; os horários entram na agenda do espaço.';

  @override
  String get wellnessOpenToProvidersLabel => 'Aberto a outros profissionais';

  @override
  String get wellnessPastBookings => 'Passados';

  @override
  String get wellnessPaused => 'Pausado';

  @override
  String get wellnessPayNow => 'Pagar';

  @override
  String get wellnessPayTitle => 'Pagamento';

  @override
  String get wellnessPaymentDirect => 'No local';

  @override
  String get wellnessPaymentFree => 'Gratuito';

  @override
  String get wellnessPaymentInApp => 'Pix pelo app';

  @override
  String get wellnessPixPending => 'O pagamento ainda não caiu. Espere um pouco e tente de novo.';

  @override
  String get wellnessPlace => 'Local';

  @override
  String get wellnessPlaceToArrange => 'A combinar com o profissional';

  @override
  String get wellnessPriceLabel => 'Preço por pessoa';

  @override
  String get wellnessProfessional => 'Profissional';

  @override
  String get wellnessProviderArea => 'Para quem atende';

  @override
  String get wellnessProviderLead => 'Seus serviços, horários e o que você tem a receber.';

  @override
  String get wellnessReceivables => 'Recebimentos';

  @override
  String get wellnessRefundPolicyHint => 'Cancelando dentro do prazo do serviço, o valor volta. Se o profissional cancelar, sempre volta.';

  @override
  String get wellnessReleased => 'Liberado';

  @override
  String get wellnessResidentsOnlyShort => 'só moradores';

  @override
  String get wellnessSave => 'Salvar';

  @override
  String get wellnessSaved => 'Salvo.';

  @override
  String get wellnessScheduled => 'A liberar';

  @override
  String get wellnessSeeAgenda => 'Ver agenda';

  @override
  String get wellnessSelectedSpace => 'Espaço escolhido';

  @override
  String get wellnessService => 'Serviço';

  @override
  String get wellnessServiceTitle => 'Nome do serviço';

  @override
  String get wellnessServiceTitleHint => 'Ex.: Yoga ao nascer do sol';

  @override
  String get wellnessSessionCancelled => 'cancelado';

  @override
  String get wellnessSetUp => 'Cadastrar';

  @override
  String get wellnessSlotActions => 'Ações do horário';

  @override
  String get wellnessSlotCancelled => 'Horário cancelado. Quem agendou foi avisado.';

  @override
  String get wellnessSlotOpened => 'Horário aberto.';

  @override
  String get wellnessSlotOverlap => 'Você já tem um horário que cruza com este.';

  @override
  String get wellnessSoldOut => 'Esgotado';

  @override
  String get wellnessSpaceName => 'Nome do espaço';

  @override
  String get wellnessSpaceOpenToProviders => 'Agenda compartilhada';

  @override
  String get wellnessSpaceOwnAgenda => 'Agenda do espaço';

  @override
  String get wellnessStatusAwaitingPayment => 'Aguardando Pix';

  @override
  String get wellnessStatusCancelled => 'Cancelado';

  @override
  String get wellnessStatusConfirmed => 'Confirmado';

  @override
  String get wellnessStatusRefunded => 'Reembolsado';

  @override
  String get wellnessTabAgenda => 'Minha agenda';

  @override
  String get wellnessTabProviders => 'Profissionais';

  @override
  String get wellnessTabSpaces => 'Espaços';

  @override
  String get wellnessTime => 'Horário';

  @override
  String get wellnessValue => 'Valor';

  @override
  String get wellnessWhoBooked => 'Quem agendou';

  @override
  String get wellnessWhoCanBook => 'Quem pode agendar';

  @override
  String wellnessCancelUntil(String hours) {
    return 'Até ${hours} h antes';
  }

  @override
  String wellnessCancelWithRefund(String amount) {
    return 'Você recebe ${amount} de volta.';
  }

  @override
  String wellnessDirectNotice(String name) {
    return 'O pagamento é combinado direto com ${name}, no local. Sua vaga já fica confirmada.';
  }

  @override
  String wellnessFeeInfo(String percent, String net) {
    return 'Taxa da plataforma de ${percent}%: você recebe ${net} por pessoa, depois do atendimento.';
  }

  @override
  String wellnessFeeShort(String amount) {
    return 'taxa ${amount}';
  }

  @override
  String wellnessHoldUntil(String time) {
    return 'Sua vaga fica guardada até ${time}. Depois disso, ela volta a ficar livre.';
  }

  @override
  String wellnessHoursBefore(String hours) {
    return '${hours} h antes';
  }

  @override
  String wellnessInAppNotice(String minutes) {
    return 'Pagamento por Pix pelo app. Sua vaga fica guardada por ${minutes} minutos enquanto o pagamento cai.';
  }

  @override
  String wellnessPayOnSite(String price) {
    return '${price} no local';
  }

  @override
  String wellnessPayWithPix(String price) {
    return 'Pagar ${price} com Pix';
  }

  @override
  String wellnessPriceTooHigh(String max) {
    return 'O preço máximo é ${max}.';
  }

  @override
  String wellnessReceivablesHint(String fees) {
    return 'Valores já sem a taxa da plataforma (${fees} no total). A sua parte vai direto para a sua conta de recebimento pelo provedor de pagamento; fica "a liberar" até o atendimento acontecer.';
  }

  @override
  String wellnessRefundInfo(String amount) {
    return 'Reembolso de ${amount}';
  }

  @override
  String wellnessReleaseOn(String when) {
    return 'Liberado em ${when}';
  }

  @override
  String wellnessSpaceBy(String name) {
    return 'Cuidado por ${name}';
  }

  @override
  String wellnessSpots(String count) {
    return '${count} vagas';
  }

  @override
  String get wellnessRefundWindowPassed => 'O prazo do reembolso acabou enquanto você decidia. Nada foi cancelado; confira de novo.';

  @override
  String wellnessCancelledRefund(String amount) {
    return 'Agendamento cancelado. ${amount} volta para você.';
  }

  @override
  String get wellnessReviews => 'Avaliações';

  @override
  String get wellnessSpaceRequests => 'Pedidos para atender aqui';

  @override
  String get wellnessAccept => 'Aceitar';

  @override
  String get wellnessReject => 'Recusar';

  @override
  String get wellnessRequestApproved => 'Serviço aceito. O profissional foi avisado.';

  @override
  String get wellnessRequestRejected => 'Pedido recusado. O profissional foi avisado.';

  @override
  String get wellnessPhotos => 'Fotos e vídeo';

  @override
  String get wellnessSavedAwaitingSpace => 'Salvo. O espaço precisa aceitar antes de você abrir horários lá.';

  @override
  String get wellnessSpaceApprovalHint => 'Quem cuida do espaço recebe um pedido e precisa aceitar antes de você abrir horários lá.';

  @override
  String get wellnessRepeatWeekly => 'Repetir toda semana';

  @override
  String get wellnessOnlyOnce => 'Só esta vez';

  @override
  String get wellnessReview => 'Avaliar';

  @override
  String get wellnessReviewTitle => 'Como foi?';

  @override
  String get wellnessReviewComment => 'Comentário (opcional)';

  @override
  String get wellnessReviewThanks => 'Obrigado pela avaliação!';

  @override
  String get wellnessSend => 'Enviar';

  @override
  String wellnessAwaitingSpace(String space) {
    return 'Esperando ${space} aceitar o serviço. Você abre horários lá depois do aceite.';
  }

  @override
  String wellnessRejectedBySpace(String space) {
    return '${space} não vai receber este serviço. Escolha outro lugar para abrir horários.';
  }

  @override
  String wellnessSlotsOpened(String count) {
    return '${count} horários abertos.';
  }

  @override
  String wellnessSlotsOpenedSkipped(String count, String skipped) {
    return '${count} horários abertos; ${skipped} semanas ficaram de fora (cruzam com outro horário ou passam do limite).';
  }

  @override
  String wellnessWeeksCount(String count) {
    return '${count} semanas';
  }

  @override
  String wellnessStars(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count estrelas',
      one: '1 estrela',
    );
    return '$_temp0';
  }

  @override
  String get productStockLabel => 'Estoque (opcional)';

  @override
  String get productStockHint => 'Deixe em branco se não controla quantidade.';

  @override
  String get productSoldOut => 'Esgotado';

  @override
  String productStockLeft(String count) {
    return 'Restam ${count}';
  }

  @override
  String get forgotPassword => 'Esqueci minha senha';

  @override
  String get forgotPasswordSent => 'Se houver conta com senha neste e-mail, enviamos um link para criar uma nova senha.';

  @override
  String get resetPasswordTitle => 'Nova senha';

  @override
  String get resetPasswordSubtitle => 'Abra o link do e-mail neste aparelho ou cole o código dele aqui.';

  @override
  String get resetPasswordCode => 'Código do e-mail';

  @override
  String get resetPasswordCodeHint => 'Cole o código que veio no link';

  @override
  String get resetPasswordNew => 'Nova senha';

  @override
  String get resetPasswordSave => 'Salvar nova senha';

  @override
  String get resetPasswordDone => 'Senha trocada. Entre com a nova senha.';

  @override
  String get resetPasswordInvalid => 'Este link venceu ou já foi usado. Peça outro.';

  @override
  String get resetPasswordResend => 'Enviar outro link';

  @override
  String get emailConfirmTitle => 'Confirmar e-mail';

  @override
  String get emailConfirmWorking => 'Confirmando seu e-mail…';

  @override
  String get emailConfirmDone => 'E-mail confirmado. Agora você pode publicar, vender e pedir residência.';

  @override
  String get emailConfirmInvalid => 'Este link de confirmação é inválido ou venceu. Entre no app e peça um novo.';

  @override
  String get emailConfirmContinue => 'Continuar';

  @override
  String get emailConfirmBanner => 'Confirme seu e-mail para publicar, vender e pedir residência. Enviamos um link para você.';

  @override
  String get emailConfirmResend => 'Reenviar link';

  @override
  String get emailConfirmResent => 'Link reenviado. Confira sua caixa de entrada.';

  @override
  String get logoutAllDevices => 'Sair de todos os aparelhos';

  @override
  String get logoutAllDevicesBody => 'Todas as sessões abertas desta conta, inclusive esta, serão encerradas.';

  @override
  String get territoryFinance => 'Finanças do território';

  @override
  String territoryFinanceLead(String days) {
    return 'Vendas pagas, taxa e divisão no território nos últimos ${days} dias.';
  }

  @override
  String get territoryFinanceSales => 'Vendas pagas';

  @override
  String get territoryFinanceGross => 'Vendido';

  @override
  String get territoryFinanceFee => 'Taxa';

  @override
  String get territoryFinanceSplit => 'Divisão da taxa';

  @override
  String get territoryFinanceImplementer => 'Quem implanta';

  @override
  String get territoryFinanceFund => 'Fundo do território';

  @override
  String get territoryFinancePlatform => 'Plataforma';

  @override
  String get territoryFinanceNet => 'Saldo da plataforma no território';

  @override
  String get territoryFinanceNoSales => 'Nenhuma venda paga no período.';

  @override
  String get territoryFinanceTeam => 'Gestão financeira';

  @override
  String territoryFinanceTeamLead(String max) {
    return 'Moradores nomeados pela curadoria para cuidar das finanças do território. Até ${max} pessoas.';
  }
  @override
  String get territoryFinanceTeamLeadNoMax => 'Moradores nomeados pela curadoria para cuidar das finanças do território.';

  @override
  String get territoryFinanceTeamEmpty => 'Ninguém na gestão financeira ainda.';

  @override
  String territoryFinanceSince(String date) {
    return 'Desde ${date}';
  }

  @override
  String get territoryFinanceAppoint => 'Nomear morador';

  @override
  String get territoryFinanceAppointSearch => 'Buscar morador pelo nome';

  @override
  String get territoryFinanceAppointNone => 'Nenhum morador encontrado.';

  @override
  String territoryFinanceAppointed(String name) {
    return '${name} agora faz parte da gestão financeira.';
  }

  @override
  String get territoryFinanceRemove => 'Tirar da gestão';

  @override
  String get territoryFinanceLeave => 'Sair da gestão';

  @override
  String get territoryFinanceRemoved => 'Gestão financeira atualizada.';

  @override
  String get territoryFinanceFull => 'A gestão está completa.';

  @override
  String get territoryFinanceOnlyCurators => 'Só a curadoria vê a gestão; os números ficam com quem ela nomear.';

  @override
  String get territoryFinanceYou => 'Você';

  @override
  String get dataSourcesTitle => 'Fontes de dados';

  @override
  String get dataSourcesManageHint => 'Mapa e alertas vindos de dados abertos';

  @override
  String get dataSourcesLead => 'O território já nasce com o que existe em dados abertos. Lugares entram no mapa como sugestão, para os moradores confirmarem. Cada fonte vem ligada; desligue o que não faz sentido aqui.';

  @override
  String get dataSourcesEmptyTitle => 'Nenhuma fonte de dados para este território';

  @override
  String get dataSourcesEmptyHint => 'Quando houver dados abertos sobre esta região (lugares, alertas, referências), eles aparecem aqui para a curadoria ligar ou desligar.';

  @override
  String get dataSourcesKindAlerts => 'Alertas';

  @override
  String get dataSourcesKindPlaces => 'Lugares';

  @override
  String get dataSourcesKindReference => 'Dados oficiais';

  @override
  String get dataSourcesKindKnowledge => 'Conhecimento';

  @override
  String get dataSourcesComingSoon => 'Em breve';

  @override
  String get dataSourcesNeverRun => 'Ainda não atualizada';

  @override
  String dataSourcesLastRun(String date, String count) {
    return 'Atualizada em ${date} · ${count} novos';
  }

  @override
  String get dataSourcesLastError => 'A última atualização falhou; tentamos de novo em breve.';

  @override
  String dataSourcesEvery(String interval) {
    return 'A cada ${interval}';
  }

  @override
  String get dataSourcesFrequency => 'Frequência de atualização';

  @override
  String dataSourcesDefault(String interval) {
    return 'Padrão (${interval})';
  }

  @override
  String get dataSourcesRunNow => 'Atualizar agora';

  @override
  String dataSourcesRunDone(String count) {
    return 'Pronto: ${count} novidades no território.';
  }

  @override
  String dataSourcesLicense(String license) {
    return 'Licença: ${license}';
  }

  @override
  String get dataSourcesAdminOnly => 'Alerta oficial de risco: só a administração da plataforma pode desligar.';

  @override
  String get dataSourcesComingSoonDetail => 'Ainda sem conector. A sua escolha fica guardada e vale quando a fonte chegar.';

  @override
  String get dataSourcesLoadError => 'Não foi possível carregar as fontes.';

  @override
  String get dataSourcesSaveError => 'Não foi possível salvar. Tente de novo.';

  @override
  String dataSourcesMinutes(String count) {
    return '${count} min';
  }

  @override
  String dataSourcesHours(String count) {
    return '${count} h';
  }

  @override
  String get dataSourcesOneDay => '1 dia';

  @override
  String dataSourcesDays(String count) {
    return '${count} dias';
  }

  @override
  String get mapPlaceCopied => 'Copiado';

  @override
  String get mapPlaceDataCredit => 'Dados: © OpenStreetMap contributors';

  @override
  String mapPlaceKind(String kind) {
    String _temp0 = intl.Intl.selectLogic(
      kind,
      {
        'waterfall': 'Cachoeira',
        'beach': 'Praia',
        'peak': 'Pico / morro',
        'viewpoint': 'Mirante',
        'nature': 'Área natural',
        'park': 'Parque / praça',
        'camping': 'Camping',
        'lodging': 'Hospedagem',
        'food': 'Comer e beber',
        'shop': 'Comércio',
        'health': 'Saúde',
        'school': 'Escola',
        'worship': 'Templo / igreja',
        'government': 'Órgão público',
        'bank': 'Banco',
        'fuel': 'Posto de combustível',
        'attraction': 'Atração turística',
        'sport': 'Esporte e lazer',
        'service': 'Serviço',
        'other': 'Lugar no mapa',
      },
    );
    return '$_temp0';
  }

  @override
  String get mapPlaceToConfirm => 'a confirmar';

  @override
  String get mapFilterNature => 'Natureza';

  @override
  String get mapFilterFood => 'Comer';

  @override
  String get mapFilterLodging => 'Hospedagem';

  @override
  String get mapFilterShopping => 'Compras';

  @override
  String get mapFilterHealth => 'Saúde';

  @override
  String get mapFilterServices => 'Serviços';

  @override
  String get mapFilterTours => 'Passeios';

  @override
  String get mapFilterAlerts => 'Alertas';

  @override
  String get mapFilterEvents => 'Eventos';

  @override
  String get navCreate => 'Criar';

  @override
  String get navTerritory => 'Território';

  @override
  String get myTerritoryTitle => 'Meu Território';

  @override
  String get myTerritoryIntroPrefix => 'O que está acontecendo em ';

  @override
  String get myTerritoryIntroSuffix => ' e como você pode ajudar.';

  @override
  String get myTerritoryIntro => 'O que está acontecendo no território e como você pode ajudar.';

  @override
  String get intentCooperate => 'Cooperar';

  @override
  String get intentTrade => 'Trocar e comprar';

  @override
  String get intentCare => 'Cuidar';

  @override
  String get intentParticipate => 'Participar';

  @override
  String get needsYouTitle => 'Precisa de você';

  @override
  String get needsYouEmptyTitle => 'Nada pedindo ajuda agora';

  @override
  String get needsYouEmptyText => 'Peça ou ofereça algo: os vizinhos respondem.';

  @override
  String get needsYouAskOrOffer => 'Pedir ou oferecer';

  @override
  String get needsYouEventMeta => 'Evento · confirme presença';

  @override
  String get needsYouVotingMeta => 'Votação aberta · seu voto conta';

  @override
  String get allFeaturesTitle => 'Todas as funcionalidades';

  @override
  String get allFeaturesHint => 'O diretório completo, para ir direto ao que procura.';

  @override
  String get createSheetTitle => 'O que você quer fazer?';

  @override
  String get createShareTitle => 'Compartilhar um momento';

  @override
  String get createShareHint => 'Foto ou texto';

  @override
  String get createOfferTitle => 'Oferecer algo';

  @override
  String get createOfferHint => 'Doar, emprestar ou oferecer o que você faz';

  @override
  String get createAskTitle => 'Pedir algo';

  @override
  String get createAskHint => 'Os vizinhos respondem';

  @override
  String get createGroupOrganize => 'Organizar';

  @override
  String get createGroupTrade => 'Trocar e vender';

  @override
  String get createIntentEvent => 'Evento';

  @override
  String get createProposal => 'Proposta comunitária';

  @override
  String get createTrade => 'Troca';

  @override
  String get createSell => 'Vender no mercado';

  @override
  String get feedCtxEvent => 'Evento';

  @override
  String get feedCtxVoting => 'Votação';

  @override
  String get feedCtxGroupBuy => 'Compra coletiva';

  @override
  String get feedCtxNeed => 'Pedido';

  @override
  String get feedCtxOffer => 'Oferta';

  @override
  String get feedCtxTrade => 'Troca';

  @override
  String get feedCtxActParticipate => 'Participar';

  @override
  String get feedCtxActVote => 'Votar';

  @override
  String get feedCtxActJoinBuy => 'Entrar na compra';

  @override
  String get feedCtxActHelp => 'Posso ajudar';

  @override
  String get feedCtxActInterest => 'Tenho interesse';

  @override
  String get feedCtxActTrade => 'Propor troca';

  @override
  String get createProject => 'Projeto';

  @override
  String needsYouProjectMeta(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: 'Projeto · 1 necessidade em aberto',
      other: 'Projeto · ${count} necessidades em aberto',
    );
    return '$_temp0';
  }

  @override
  String get projectsTitle => 'Projetos';

  @override
  String get projectsLead => 'Projetos de vizinhos para cuidar do território. Participe, siga ou ofereça o que você tem.';

  @override
  String get projectsTabNear => 'Perto';

  @override
  String get projectsTabMine => 'Participo';

  @override
  String get projectsEmptyNear => 'Nenhum projeto por aqui ainda.';

  @override
  String get projectsEmptyNearHint => 'Uma horta, um mutirão, um curso: comece com três pessoas.';

  @override
  String get projectsEmptyMine => 'Você ainda não participa de nenhum projeto.';

  @override
  String get projectPropose => 'Propor um projeto';

  @override
  String get projectProposeFirst => 'Propor o primeiro';

  @override
  String get projectOnlyResidentsPropose => 'Só moradores propõem e participam. Todos podem seguir e oferecer ajuda.';

  @override
  String get projectOnlyResidents => 'Só moradores podem fazer isso.';

  @override
  String get projectConflict => 'Isso já mudou. Atualize e tente de novo.';

  @override
  String get projectNotFound => 'Projeto não encontrado.';

  @override
  String get projectActionError => 'Não deu certo agora. Tente de novo.';

  @override
  String get projectTitle => 'Projeto';

  @override
  String get projectProposeTitle => 'Propor um projeto';

  @override
  String get projectProposeLead => 'Diga o que quer fazer e para quê. As necessidades entram depois, no próprio projeto.';

  @override
  String get projectTitleLabel => 'Nome do projeto';

  @override
  String get projectGoalLabel => 'Objetivo';

  @override
  String get projectAreaLabel => 'Área';

  @override
  String get projectStepsLabel => 'Etapas';

  @override
  String get projectStepsHint => 'Uma por linha. A primeira é a de agora.';

  @override
  String get projectFormingNotice => 'O projeto nasce em formação e começa quando três moradores participarem.';

  @override
  String get projectCreated => 'Projeto proposto.';

  @override
  String get projectAreaRegeneration => 'Regeneração';

  @override
  String get projectAreaFood => 'Alimento';

  @override
  String get projectAreaCare => 'Cuidado';

  @override
  String get projectAreaCulture => 'Cultura';

  @override
  String get projectAreaKnowledge => 'Saberes';

  @override
  String get projectAreaInfrastructure => 'Infraestrutura';

  @override
  String get projectAreaOther => 'Outro';

  @override
  String get projectStatusForming => 'Em formação';

  @override
  String get projectStatusActive => 'Em andamento';

  @override
  String get projectStatusCompleted => 'Concluído';

  @override
  String get projectStatusClosed => 'Encerrado';

  @override
  String get projectNeedMaterial => 'Material';

  @override
  String get projectNeedTool => 'Ferramenta';

  @override
  String get projectNeedPeople => 'Pessoas';

  @override
  String get projectNeedTransport => 'Transporte';

  @override
  String get projectNeedKnowledge => 'Saber';

  @override
  String get projectNeedOther => 'Outro';

  @override
  String get projectCommitmentOffered => 'Oferecido';

  @override
  String get projectCommitmentConfirmed => 'Confirmado';

  @override
  String get projectCommitmentFulfilled => 'Cumprido';

  @override
  String get projectCommitmentWithdrawn => 'Retirado';

  @override
  String projectPeopleCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 pessoa',
      other: '${count} pessoas',
    );
    return '$_temp0';
  }

  @override
  String projectOpenNeeds(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 necessidade em aberto',
      other: '${count} necessidades em aberto',
    );
    return '$_temp0';
  }

  @override
  String projectMissingPeople(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: 'Falta 1 pessoa para o projeto começar.',
      other: 'Faltam ${count} pessoas para o projeto começar.',
    );
    return '$_temp0';
  }

  @override
  String projectProgress(int percent) {
    return '${percent}% das etapas';
  }

  @override
  String projectStepsDone(int done, int total) {
    return '${done} de ${total} etapas concluídas';
  }

  @override
  String projectNowStep(String step) {
    return 'Agora: ${step}';
  }

  @override
  String projectProposedBy(String name) {
    return 'Proposto por ${name}';
  }

  @override
  String projectOrganizerName(String name) {
    return '${name} · organiza';
  }

  @override
  String get projectYouParticipate => 'Você participa';

  @override
  String get projectJoin => 'Participar';

  @override
  String get projectJoined => 'Você agora participa do projeto.';

  @override
  String get projectLeave => 'Sair do projeto';

  @override
  String get projectLastOrganizer => 'Quem organiza sozinho não sai: passe a organização antes.';

  @override
  String get projectFollow => 'Seguir';

  @override
  String get projectFollowing => 'Seguindo';

  @override
  String get projectStepsTitle => 'Etapas';

  @override
  String get projectStepDone => 'Concluída';

  @override
  String get projectStepNow => 'Agora';

  @override
  String get projectStepPlanned => 'Depois';

  @override
  String get projectNeedsTitle => 'O que falta';

  @override
  String get projectNeedsEmpty => 'Nenhuma necessidade aberta agora.';

  @override
  String get projectNeedsEmptyOrganizer => 'Diga do que o projeto precisa: material, ferramenta, gente, transporte, saber.';

  @override
  String projectNeedProgress(String count, String goal, String unit) {
    return '${count} de ${goal} ${unit}';
  }

  @override
  String get projectNeedCovered => 'Coberto. Obrigado!';

  @override
  String projectNeedMissing(String count, String unit) {
    return 'Faltam ${count} ${unit}';
  }

  @override
  String projectYouOffered(String quantity, String unit, String status) {
    return 'Você ofereceu ${quantity} ${unit} · ${status}';
  }

  @override
  String get projectWithdraw => 'Desistir';

  @override
  String get projectWithdrawn => 'Você desistiu da oferta.';

  @override
  String get projectOfferHelp => 'Oferecer ajuda';

  @override
  String get projectOfferHelpTitle => 'Oferecer ajuda';

  @override
  String get projectQuantityLabel => 'Quantidade';

  @override
  String get projectQuantityInvalid => 'Informe uma quantidade maior que zero.';

  @override
  String get projectNoteLabel => 'Recado (opcional)';

  @override
  String get projectNoteHint => 'Quando e como você entrega';

  @override
  String get projectOfferPrivacy => 'Só você e a organização veem o que você ofereceu.';

  @override
  String get projectHelpOffered => 'Ajuda oferecida. A organização vai confirmar.';

  @override
  String get projectAlreadyOffered => 'Você já ofereceu ajuda nessa necessidade.';

  @override
  String get projectAddNeed => 'Acrescentar necessidade';

  @override
  String get projectNeedTitleLabel => 'Do que o projeto precisa';

  @override
  String get projectUnitLabel => 'Unidade';

  @override
  String get projectUnitHint => 'mudas, horas, pessoas';

  @override
  String get projectHelpOfferedTitle => 'Ajuda oferecida';

  @override
  String projectCommitmentLine(String name, String quantity, String unit, String need) {
    return '${name}: ${quantity} ${unit} · ${need}';
  }

  @override
  String get projectConfirm => 'Confirmar';

  @override
  String get projectMarkFulfilled => 'Cumprido';

  @override
  String get projectThanked => 'Marcado como cumprido.';

  @override
  String get projectPeopleTitle => 'Quem está junto';

  @override
  String get projectHistoryTitle => 'Histórico';

  @override
  String get projectPhotosLabel => 'Fotos: o lugar, o antes e o andamento';

  @override
  String get projectAddPhotos => 'Pôr fotos';

  @override
  String get feedCtxProject => 'Projeto';

  @override
  String get feedCtxActProject => 'Ver o que falta';

  @override
  String get eventPhotosLabel => 'Fotos do evento: até 6, a primeira é a capa';

  @override
  String eventPhotosTooMany(int count) {
    return 'Até ${count} fotos por evento. Tire algumas para continuar.';
  }

  @override
  String get mediaPhotosTitle => 'Fotos';

  @override
  String mediaPhotosLimit(int count) {
    return 'A primeira foto vira a capa. Até ${count}.';
  }

  @override
  String get mapFilterProjects => 'Projetos';

  @override
  String get mapProject => 'Projeto do território';

  @override
  String get projectPlaceLabel => 'Onde acontece (opcional)';

  @override
  String get projectPlaceChoose => 'Escolher o lugar';

  @override
  String get projectPlaceHint => 'Com lugar, o projeto aparece no mapa';

  @override
  String get projectPlaceOnMap => 'Aparece no mapa';

  @override
  String get projectPlaceUnnamed => 'Lugar no mapa';

  @override
  String get projectPlaceRemove => 'Tirar o lugar';

  @override
  String get projectPlaceTitle => 'Onde o projeto acontece';

  @override
  String get projectPlaceLead => 'Escolha um dos lugares do mapa do território.';

  @override
  String get projectPlaceSaved => 'Lugar salvo. O projeto aparece no mapa.';
  String get chatAttachPhoto => 'Anexar foto';

  @override
  String get chatPickPhoto => 'Escolher da galeria';

  @override
  String get chatPhoto => 'Foto';

  @override
  String get chatPhotoReady => 'Foto pronta. Escreva algo, se quiser, e envie.';

  @override
  String get chatPhotoRemove => 'Tirar a foto';

  @override
  String feedCtxByOrganizes(String name) {
    return '${name} organiza';
  }

  @override
  String feedCtxByAsks(String name) {
    return '${name} pede';
  }

  @override
  String feedCtxByOffers(String name) {
    return '${name} oferece';
  }

  @override
  String feedCtxByTrades(String name) {
    return '${name} propõe troca';
  }

  @override
  String feedCtxByProposes(String name) {
    return 'Proposto por ${name}';
  }

  @override
  String get eventLinkMissing => 'Este evento não está mais na agenda.';

  @override
  String get eventTradeFair => 'Feira de trocas';

  @override
  String get eventTradeFairSwitch => 'É uma feira de trocas';

  @override
  String get eventTradeFairHint => 'Cada pessoa pode dizer o que vai levar.';

  @override
  String get eventBringingTitle => 'O que você vai levar';

  @override
  String get eventBringingEmpty => 'Conte aos vizinhos o que você leva para trocar.';

  @override
  String get eventBringingAdd => 'Contar';

  @override
  String get eventBringingChange => 'Mudar';

  @override
  String get eventBringingHint => 'Ex.: mudas, livros, roupas de criança';

  @override
  String eventBringingPerson(String what) {
    return 'leva: ${what}';
  }

  @override
  String get tradeFairsTitle => 'Próximas feiras de trocas';

  @override
  String get tradeFairsNew => 'Marcar uma feira de trocas';

  @override
  String get eventsSeeAgenda => 'Ver a agenda';

  @override
  String get votingsSeeAll => 'Ver todas as votações';

  @override
  String get searchTitle => 'Buscar';

  @override
  String get searchHint => 'Projetos, eventos, pedidos, produtos, funções…';

  @override
  String get searchClear => 'Limpar a busca';

  @override
  String get searchTypeMore => 'Digite mais uma letra para buscar no território.';

  @override
  String get searchInTerritory => 'No território';

  @override
  String get searchFunctions => 'Funções';

  @override
  String get searchAllFunctions => 'Todas as funções';

  @override
  String get searchNoFunctions => 'Nenhuma função com esse nome.';

  @override
  String searchNothingFound(String query) {
    return 'Nada no território com “${query}”.';
  }

  @override
  String get searchProduct => 'Produto';

  @override
  String get searchOpen => 'Buscar';

  @override
  String get searchKwProjects => 'projeto mutirão regeneração horta ajudar voluntário';

  @override
  String get searchKwEvents => 'evento agenda encontro festa reunião oficina';

  @override
  String get searchKwDemands => 'pedido oferta ajuda serviço emprestar preciso ofereço demanda';

  @override
  String get searchKwTrades => 'troca trocar escambo';

  @override
  String get searchKwMarket => 'mercado loja produto comprar vender feira';

  @override
  String get searchKwGroupBuy => 'compra coletiva grupo juntos';

  @override
  String get searchKwDeliveries => 'entrega carona frete levar transporte';

  @override
  String get searchKwHosting => 'hospedagem quarto casa pousada';

  @override
  String get searchKwGovernance => 'votação votar proposta governança conselho decisão';

  @override
  String get searchKwMap => 'mapa lugar onde trilha mirante';

  @override
  String get searchKwAssets => 'rio nascente água recurso natureza mata';

  @override
  String get searchKwAlerts => 'alerta aviso risco chuva';

  @override
  String get searchKwWellness => 'bem-estar yoga terapia saúde meditação';

  @override
  String get searchKwWallet => 'carteira dinheiro pagar saldo pix';

  @override
  String get searchKwChat => 'chat conversa mensagem canal grupo';

  @override
  String projectNeedsSummary(int covered, int total) {
    return '${covered} de ${total} atendidas';
  }

  @override
  String projectCollaborators(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      one: '1 pessoa colabora',
      other: '${count} pessoas colaboram',
    );
    return '$_temp0';
  }

  @override
  String get myTerritorySearchTitle => 'Procurar no território';

  @override
  String get myTerritorySearchHint => 'Funções, projetos, pedidos, produtos';

  @override
  String get myTerritoryThisWeek => 'Esta semana';

  @override
  String get myTerritoryAgenda => 'Agenda';

  @override
  String get myTerritoryOpportunities => 'Oportunidades';

  @override
  String get myTerritorySeeAll => 'Ver todas';

  @override
  String get myTerritoryMadeNearby => 'Feito aqui perto';

  @override
  String get myTerritoryToKnow => 'Para saber';

  @override
  String get myTerritoryProjectNeedsYou => 'Projeto · precisa de você';

  @override
  String myTerritoryProposedWith(String name, int count) {
    return 'Proposto por ${name} · ${count} participando';
  }

  @override
  String get cycleDemoAlready => 'A demonstração do Rio do Peixe já estava aqui.';

  @override
  String get cycleDemoCreate => 'Criar demonstração do Rio do Peixe';

  @override
  String get cycleDemoDone => 'Demonstração criada: alertas, pedidos, mutirão e projetos do Rio do Peixe.';

  @override
  String get insightActionAnswer => 'Ver o pedido';

  @override
  String get insightActionConnect => 'Ver o projeto';

  @override
  String get insightActionContribute => 'Contribuir com o projeto';

  @override
  String get insightActionCreateProject => 'Criar um projeto';

  @override
  String get insightActionDecide => 'Decidir o projeto';

  @override
  String get insightActionGroupBuy => 'Organizar uma compra coletiva';

  @override
  String get insightActionOpen => 'Abrir';

  @override
  String get insightActionVote => 'Participar da decisão';

  @override
  String insightAlerts(String count) {
    return '${count} alertas confirmados no território';
  }

  @override
  String get insightAlertsWhy => 'Alertas confirmados pedem cuidado. Um projeto organiza quem faz o quê.';

  @override
  String get insightConfidenceHigh => 'Confiança alta: contagem direta dos dados.';

  @override
  String get insightConfidenceMedium => 'Confiança média: depende de comparação aproximada.';

  @override
  String get insightDismiss => 'Não mostrar';

  @override
  String get insightDismissed => 'Esta sugestão não aparece mais para você.';

  @override
  String get insightEvidence => 'Com base em';

  @override
  String get insightLimitAlerts => 'Limitação: ainda não agrupa os alertas por lugar.';

  @override
  String get insightLimitText => 'Limitação: compara palavras dos títulos; pode juntar coisas diferentes com o mesmo nome.';

  @override
  String insightNeedMeetsOffer(String keyword) {
    return 'Pedido e oferta combinam: "${keyword}"';
  }

  @override
  String get insightNeedMeetsOfferWhy => 'Alguém do território oferece algo parecido com o que outra pessoa pediu.';

  @override
  String insightOpenDecision(String count) {
    return '${count} votações abertas';
  }

  @override
  String get insightOpenDecisionWhy => 'A comunidade está decidindo. Sua voz conta.';

  @override
  String insightPendingApproval(String count) {
    return '${count} projetos esperando a curadoria';
  }

  @override
  String get insightPendingApprovalWhy => 'Projeto comunitário que pede o fundo espera a curadoria.';

  @override
  String insightProjectNeedMeetsOffer(String need, String offer) {
    return '"${need}" pode vir de: ${offer}';
  }

  @override
  String insightProjectNeedMeetsOfferWhy(String project) {
    return 'O projeto ${project} precisa disso e alguém do território oferece. Quem cuida do projeto pode ligar a oferta e combinar.';
  }

  @override
  String insightProjectNeedsHelp(String project, String needs) {
    return '${project} precisa de: ${needs}';
  }

  @override
  String get insightProjectNeedsHelpWhy => 'O projeto registrou o que falta. Quem tem pode ajudar.';

  @override
  String get insightRuleAlerts => 'Alertas que pedem cuidado';

  @override
  String get insightRuleNeedMeetsOffer => 'Pedido que combina com oferta';

  @override
  String get insightRuleOpenDecision => 'Votação aberta';

  @override
  String get insightRulePendingApproval => 'Projeto esperando a curadoria';

  @override
  String get insightRuleProjectNeedMeetsOffer => 'Necessidade de projeto que combina com oferta';

  @override
  String get insightRuleProjectNeedsHelp => 'Projeto precisando de ajuda';

  @override
  String get insightRuleSimilarNeeds => 'Pedidos parecidos';

  @override
  String get insightRulesLead => 'A curadoria escolhe quais sugestões aparecem no território. Desligada, a regra some para todos.';

  @override
  String get insightRulesTitle => 'Regras de sugestão';

  @override
  String insightSimilarNeeds(String count, String keyword) {
    return '${count} pedidos parecidos: "${keyword}"';
  }

  @override
  String get insightSimilarNeedsWhy => 'Várias pessoas precisam da mesma coisa: juntas compram melhor ou resolvem com um projeto.';

  @override
  String get insightsActiveAlerts => 'Alertas confirmados';

  @override
  String get insightsActiveProjects => 'Projetos em andamento';

  @override
  String get insightsActiveStores => 'Lojas no Mercado';

  @override
  String get insightsCareProjects => 'Projetos de regeneração e cuidado';

  @override
  String get insightsCompletedProjects => 'Projetos concluídos';

  @override
  String get insightsDimCommunity => 'Comunidade';

  @override
  String get insightsDimEconomy => 'Economia local';

  @override
  String get insightsDimGovernance => 'Decisões';

  @override
  String get insightsDimNature => 'Natureza e regeneração';

  @override
  String get insightsLead => 'O que o Ará sabe do território agora, juntando pedidos, ofertas, projetos, eventos, natureza e decisões — e o que dá para fazer com isso.';

  @override
  String get insightsMethod => 'Como funciona: regras públicas e simples sobre os dados do território, sem placar nem ranking. Número com "—" é fonte indisponível; com "+", há pelo menos isso. Nenhuma sugestão age sozinha.';

  @override
  String get insightsNaturalAssets => 'Recursos naturais no mapa';

  @override
  String get insightsNone => 'Nenhuma sugestão por enquanto.';

  @override
  String get insightsNoneHint => 'Quando pedidos se repetem, projetos precisam de ajuda ou há decisões abertas, aparece aqui.';

  @override
  String get insightsOpenGroupBuys => 'Compras coletivas abertas';

  @override
  String get insightsOpenNeeds => 'Pedidos abertos';

  @override
  String get insightsOpenOffers => 'Ofertas de vizinhos';

  @override
  String get insightsOpenProjectNeeds => 'Necessidades de projetos em aberto';

  @override
  String get insightsOpenTrades => 'Trocas abertas';

  @override
  String get insightsOpenVotings => 'Votações abertas';

  @override
  String get insightsProposedProjects => 'Projetos em formação';

  @override
  String get insightsSuggestions => 'O que dá para fazer';

  @override
  String get insightsTitle => 'Visão do território';

  @override
  String get insightsUnavailable => '—';

  @override
  String get insightsUpcomingEvents => 'Eventos nos próximos 30 dias';

  @override
  String insightsUpdated(String when) {
    return 'Atualizado ${when}';
  }

  @override
  String get myTerritoryInsightsHint => 'Números do território e sugestões do que fazer';

  @override
  String get searchKwInsights => 'visão insights números indicadores sugestões resumo';

  @override
  String get insightOpenDecisionOne => '1 votação aberta';

  @override
  String get offerConditionsHint => 'Ex.: devolver em 3 dias, retirar no local';

  @override
  String get offerConditionsLabel => 'Condições (opcional)';

  @override
  String offerConditionsLine(String conditions) {
    return 'Condições: ${conditions}';
  }

  @override
  String get offerModeCommons => 'Bem comum';

  @override
  String get offerModeCommonsHelp => 'Bem comum é do território: não tem dono nem preço (uma trilha, uma nascente, uma biblioteca comunitária).';

  @override
  String get offerModeDonate => 'Doar';

  @override
  String get offerModeLend => 'Emprestar';

  @override
  String get offerModeQuestion => 'Como fica disponível?';

  @override
  String get offerModeSell => 'Vender';

  @override
  String get offerModeShare => 'Compartilhar';

  @override
  String get weeklySlotAdd => 'Adicionar horário';

  @override
  String get weeklySlotAddConfirm => 'Adicionar';

  @override
  String get weeklySlotDays => 'Em que dias?';

  @override
  String get weeklySlotEndsBeforeStart => 'O fim precisa vir depois do começo.';

  @override
  String get weeklySlotFrom => 'Das';

  @override
  String weeklySlotLine(String day, String from, String to) {
    return '${day}, das ${from} às ${to}';
  }

  @override
  String get weeklySlotNoDay => 'Escolha pelo menos um dia.';

  @override
  String get weeklySlotOverlap => 'Esse horário cruza com outro do mesmo dia.';

  @override
  String weeklySlotRemove(String slot) {
    return 'Tirar ${slot}';
  }

  @override
  String get weeklySlotTo => 'Às';

  @override
  String weeklySlotTooMany(String max) {
    return 'Cabem até ${max} horários por semana.';
  }

  @override
  String get weeklySlotsEdit => 'Dias e horários';

  @override
  String get weeklySlotsHelp => 'Quem vê a oferta vê os horários. O dia certo vocês combinam.';

  @override
  String get weeklySlotsPick => 'Toque num horário para preencher quando:';

  @override
  String get weeklySlotsQuestion => 'Quando você atende? (opcional)';

  @override
  String get weeklySlotsSave => 'Salvar horários';

  @override
  String get weeklySlotsSaved => 'Horários salvos.';

  @override
  String feeLayersSplit(String platform, String territory) {
    return 'De cada venda, ${platform}% ficam com o Arah (igual em todo território) e ${territory}% vão para o fundo do território.';
  }

  @override
  String feeLayersScheduled(String percent, String date) {
    return 'Aviso: a parte do Arah passa a ${percent}% em ${date}.';
  }

  @override
  String get territoryFeesLayerTitle => 'Parte do território (vai ao fundo)';

  @override
  String territoryFeesLayerHint(String max, String platform) {
    return 'De 0 a ${max}% por venda, somada à parte do Arah (${platform}%), que é igual em todo território e não muda aqui.';
  }

  @override
  String territoryFeesLayerTotal(String total) {
    return 'Taxa total de produtos: ${total}%';
  }

  @override
  String get territoryFeesLayersSaved => 'Salvo. Vale para pedidos feitos a partir de agora.';

  @override
  String get territoryFeesLayersReadOnly => 'Só a curadoria eleita muda a parte do território.';

  @override
  String feeLayersSplitFixed(String platform) {
    return 'De cada venda, ${platform}% ficam com o Arah (igual em todo território) e o restante da taxa vai para o fundo do território.';
  }

  @override
  String get territoryFeesLayersLead => 'Quanto sai de cada venda confirmada pelo app neste território e para onde vai. Mudanças valem para pedidos feitos depois de salvar; pedidos anteriores ficam como foram cobrados.';

  @override
  String get officialAlertsSection => 'Oficiais';

  @override
  String get officialAlertsSectionHint => 'De órgãos públicos, enquanto estão em vigor.';

  @override
  String get communityAlertsSection => 'Da comunidade';

  @override
  String get communityAlertsEmpty => 'Nenhum aviso dos vizinhos agora.';

  @override
  String get officialAlertWatch => 'Perigo potencial';

  @override
  String get officialAlertWarning => 'Perigo';

  @override
  String get officialAlertEmergency => 'Grande perigo';

  @override
  String officialAlertUntil(String value) {
    return 'Vale até ${value}';
  }

  @override
  String get officialAlertSeeFull => 'Ver completo';

  @override
  String get officialAlertCallCivilDefense => 'Defesa Civil 199';

  @override
  String get officialAlertCallFire => 'Bombeiros 193';

  @override
  String officialAlertPhoneCopied(String number) {
    return 'Número copiado: ${number}';
  }

  @override
  String get alertsUncheckedTitle => 'Não deu para conferir os alertas oficiais';

  @override
  String alertsUncheckedBody(String sources) {
    return 'Sem resposta agora de: ${sources}. Em caso de risco, ligue para a Defesa Civil: 199.';
  }

  @override
  String get alertsUncheckedOffline => 'Confira sua internet e toque para tentar de novo. Em caso de risco, ligue para a Defesa Civil: 199.';

  @override
  String get voteSecrecyNote => 'Ninguém vê sua escolha no app, só o total. O sistema registra quem votou para impedir voto repetido. Depois de votar, não dá para trocar.';

  @override
  String get offerModeRequired => 'Escolha como fica disponível: vender, emprestar, doar...';

  @override
  String get walletCurrencyHelp => 'É o crédito deste território, para usar entre vizinhos daqui.';

  @override
  String get shareAction => 'Compartilhar';

  @override
  String get shareLinkCopied => 'Link copiado. Cole no WhatsApp ou onde quiser.';

  @override
  String get inviteNeighbors => 'Convidar vizinhos';

  @override
  String get inviteNeighborsHint => 'Mande o link para quem mora aqui.';

  @override
  String inviteNeighborsText(String territory) {
    return 'Estou no Arah, o app de ${territory}. Entre e vamos cuidar daqui juntos:';
  }

  @override
  String get joinTitle => 'Você recebeu um convite';

  @override
  String joinLead(String territory) {
    return 'Entre em ${territory} para ver o que os vizinhos estão fazendo.';
  }

  @override
  String joinContentLead(String territory) {
    return 'O que mandaram para você está em ${territory}. Entre como visitante para ver.';
  }

  @override
  String joinAction(String territory) {
    return 'Entrar em ${territory}';
  }

  @override
  String get joinNotNow => 'Agora não';

  @override
  String get joinInvalid => 'Este convite não abre mais. Peça outro a quem mandou.';

  @override
  String get joinFailed => 'Não foi possível entrar agora. Tente de novo.';

  @override
  String get searchPlace => 'Lugar';

  @override
  String get searchAskNeighbors => 'Pedir aos vizinhos';

  @override
  String get searchSuggestPlace => 'Sugerir um lugar no mapa';

  @override
  String distanceMeters(String value) {
    return '${value} m';
  }

  @override
  String distanceKm(String value) {
    return '${value} km';
  }

  @override
  String get createGroupWarn => 'Avisar';

  @override
  String get createWarnDanger => 'Avisar de um perigo';

  @override
  String get createGroupBuy => 'Compra coletiva';

  @override
  String get productNoPhotoTitle => 'Publicar sem foto?';

  @override
  String get productNoPhotoBody => 'Produtos com foto aparecem primeiro no Mercado e ajudam quem compra a decidir.';

  @override
  String get productNoPhotoAdd => 'Adicionar foto';

  @override
  String get productNoPhotoPublish => 'Publicar assim';

  @override
  String get productLinkMissing => 'Este produto não está mais à venda.';

  @override
  String get projectPublicOff => 'Mostrar para quem não tem conta';

  @override
  String get projectPublicOffHint => 'Cria uma página que qualquer pessoa com o link pode ler.';

  @override
  String get projectPublicOn => 'Página pública ligada';

  @override
  String get projectPublicOnHint => 'Quem tem o link vê o projeto sem conta. Toque para desligar.';

  @override
  String get projectPublicConfirmTitle => 'Abrir uma página pública?';

  @override
  String get projectPublicConfirmBody => 'Qualquer pessoa com o link vai ver o título, o objetivo, a foto de capa, as etapas e o que falta. Nomes de participantes, ofertas e o local não aparecem. Confira se o texto e a foto podem ser vistos por todo mundo.';

  @override
  String get projectPublicConfirmAction => 'Abrir página';

  @override
  String get todayTitle => 'Hoje no território';

  @override
  String get todayProjectNeeds => 'Precisa de ajuda';

  @override
  String mapClusterLabel(String count) {
    return '${count} lugares juntos. Toque para aproximar.';
  }

  @override
  String get welcomeStepsTitle => 'Comece por algo pequeno';

  @override
  String get welcomeHello => 'Dizer oi';

  @override
  String get welcomeHelloHint => 'Uma linha para os vizinhos saberem que você chegou.';

  @override
  String get welcomeHelloText => 'Oi, vizinhança! Acabei de chegar por aqui.';

  @override
  String get welcomeInterests => 'Escolher interesses';

  @override
  String get welcomeInterestsHint => 'Para ver primeiro o que combina com você.';

  @override
  String get welcomePlace => 'Contar de um lugar querido';

  @override
  String get welcomePlaceHint => 'Uma foto e por que ele é especial.';

  @override
  String get welcomePlaceText => 'Um lugar daqui de que eu gosto muito: ';

  @override
  String get notifMarketplace => 'Mercado, pedidos e projetos que combinam com você';

  @override
  String get insightsSameAsBefore => 'igual ao mês passado';

  @override
  String insightsUpBy(String value) {
    return '↑ ${value} desde o mês passado';
  }

  @override
  String insightsDownBy(String value) {
    return '↓ ${value} desde o mês passado';
  }

  @override
  String insightsMeasuringSince(String month) {
    return 'Medindo desde ${month}. A comparação aparece no mês seguinte.';
  }
}
