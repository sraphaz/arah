import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart' as intl;

import 'app_localizations_en.dart';
import 'app_localizations_pt.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppLocalizations
/// returned by `AppLocalizations.of(context)`.
///
/// Applications need to include `AppLocalizations.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'l10n/app_localizations.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppLocalizations.localizationsDelegates,
///   supportedLocales: AppLocalizations.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppLocalizations.supportedLocales
/// property.
abstract class AppLocalizations {
  AppLocalizations(String locale)
      : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppLocalizations? of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations);
  }

  static const LocalizationsDelegate<AppLocalizations> delegate =
      _AppLocalizationsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegate, GlobalCupertinoLocalizations.delegate,
  /// and GlobalWidgetsLocalizations.delegate.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
    delegate,
    GlobalMaterialLocalizations.delegate,
    GlobalCupertinoLocalizations.delegate,
    GlobalWidgetsLocalizations.delegate,
  ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('en'),
    Locale('pt')
  ];

  /// No description provided for @appTitle.
  ///
  /// In pt, this message translates to:
  /// **'Arah'**
  String get appTitle;

  /// No description provided for @brandTagline.
  ///
  /// In pt, this message translates to:
  /// **'Território primeiro. Comunidade primeiro.'**
  String get brandTagline;

  /// No description provided for @login.
  ///
  /// In pt, this message translates to:
  /// **'Entrar'**
  String get login;

  /// No description provided for @loginSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Entre na sua conta'**
  String get loginSubtitle;

  /// No description provided for @email.
  ///
  /// In pt, this message translates to:
  /// **'E-mail'**
  String get email;

  /// No description provided for @emailHint.
  ///
  /// In pt, this message translates to:
  /// **'seu@email.com'**
  String get emailHint;

  /// No description provided for @nameOptional.
  ///
  /// In pt, this message translates to:
  /// **'Nome (opcional)'**
  String get nameOptional;

  /// No description provided for @informEmail.
  ///
  /// In pt, this message translates to:
  /// **'Informe o e-mail'**
  String get informEmail;

  /// No description provided for @home.
  ///
  /// In pt, this message translates to:
  /// **'Início'**
  String get home;

  /// No description provided for @explore.
  ///
  /// In pt, this message translates to:
  /// **'Explorar'**
  String get explore;

  /// No description provided for @post.
  ///
  /// In pt, this message translates to:
  /// **'Publicar'**
  String get post;

  /// No description provided for @notifications.
  ///
  /// In pt, this message translates to:
  /// **'Notificações'**
  String get notifications;

  /// No description provided for @profile.
  ///
  /// In pt, this message translates to:
  /// **'Perfil'**
  String get profile;

  /// No description provided for @chooseTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um território para ver o feed da região'**
  String get chooseTerritory;

  /// No description provided for @territories.
  ///
  /// In pt, this message translates to:
  /// **'Territórios'**
  String get territories;

  /// No description provided for @territoriesSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Toque em um território para ver o feed da região ou trocar de região.'**
  String get territoriesSubtitle;

  /// No description provided for @noTerritoryAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum território disponível'**
  String get noTerritoryAvailable;

  /// No description provided for @onboardingTitle.
  ///
  /// In pt, this message translates to:
  /// **'Escolha seu território'**
  String get onboardingTitle;

  /// No description provided for @onboardingHeaderTitle.
  ///
  /// In pt, this message translates to:
  /// **'Entrar no território'**
  String get onboardingHeaderTitle;

  /// No description provided for @onboardingDescription.
  ///
  /// In pt, this message translates to:
  /// **'Para ver o feed e participar, escolha um território próximo a você.'**
  String get onboardingDescription;

  /// No description provided for @useMyLocation.
  ///
  /// In pt, this message translates to:
  /// **'Usar minha localização'**
  String get useMyLocation;

  /// No description provided for @enableLocationHint.
  ///
  /// In pt, this message translates to:
  /// **'Ative a localização para ver territórios próximos.'**
  String get enableLocationHint;

  /// No description provided for @noTerritoryInRegion.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum território cadastrado perto de você ainda.'**
  String get noTerritoryInRegion;

  /// No description provided for @registerMunicipalityTitle.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar seu município'**
  String get registerMunicipalityTitle;

  /// No description provided for @registerMunicipalityDescription.
  ///
  /// In pt, this message translates to:
  /// **'Usamos o contorno oficial do IBGE para criar o território da sua cidade e você poder entrar como visitante.'**
  String get registerMunicipalityDescription;

  /// No description provided for @registerMunicipalityButton.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar {city}'**
  String registerMunicipalityButton(String city);

  /// No description provided for @registerMunicipalityButtonGeneric.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar meu município'**
  String get registerMunicipalityButtonGeneric;

  /// No description provided for @registerMunicipalityLoading.
  ///
  /// In pt, this message translates to:
  /// **'Buscando contorno oficial...'**
  String get registerMunicipalityLoading;

  /// No description provided for @registerMunicipalitySuccess.
  ///
  /// In pt, this message translates to:
  /// **'Território {city} pronto para seleção.'**
  String registerMunicipalitySuccess(String city);

  /// No description provided for @registerMunicipalityFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível obter o contorno IBGE. Ajuste o pin e desenhe sua célula.'**
  String get registerMunicipalityFailed;

  /// No description provided for @proposeTerritoryButton.
  ///
  /// In pt, this message translates to:
  /// **'Desenhar minha célula'**
  String get proposeTerritoryButton;

  /// No description provided for @proposeTerritoryTitle.
  ///
  /// In pt, this message translates to:
  /// **'Propor território'**
  String get proposeTerritoryTitle;

  /// No description provided for @proposeTerritoryDescription.
  ///
  /// In pt, this message translates to:
  /// **'Ajuste o pin no mapa, confirme cidade e UF e desenhe o perímetro. Um curador validará antes da ativação; você terá acesso provisório como visitante.'**
  String get proposeTerritoryDescription;

  /// No description provided for @proposeTerritoryTapPin.
  ///
  /// In pt, this message translates to:
  /// **'Toque no mapa para ajustar o centro do território.'**
  String get proposeTerritoryTapPin;

  /// No description provided for @proposeTerritoryTapPolygon.
  ///
  /// In pt, this message translates to:
  /// **'Toque no mapa para adicionar vértices do polígono (mínimo 3).'**
  String get proposeTerritoryTapPolygon;

  /// No description provided for @proposeTerritoryCity.
  ///
  /// In pt, this message translates to:
  /// **'Cidade'**
  String get proposeTerritoryCity;

  /// No description provided for @proposeTerritoryState.
  ///
  /// In pt, this message translates to:
  /// **'UF'**
  String get proposeTerritoryState;

  /// No description provided for @proposeTerritoryNameOptional.
  ///
  /// In pt, this message translates to:
  /// **'Nome da célula (opcional)'**
  String get proposeTerritoryNameOptional;

  /// No description provided for @proposeTerritoryPolygonMode.
  ///
  /// In pt, this message translates to:
  /// **'Desenhar polígono'**
  String get proposeTerritoryPolygonMode;

  /// No description provided for @proposeTerritoryPolygonModeHint.
  ///
  /// In pt, this message translates to:
  /// **'Desligado: usa círculo com raio ajustável.'**
  String get proposeTerritoryPolygonModeHint;

  /// No description provided for @proposeTerritoryRadiusLabel.
  ///
  /// In pt, this message translates to:
  /// **'Raio: {km} km'**
  String proposeTerritoryRadiusLabel(String km);

  /// No description provided for @proposeTerritoryClearPolygon.
  ///
  /// In pt, this message translates to:
  /// **'Limpar polígono'**
  String get proposeTerritoryClearPolygon;

  /// No description provided for @proposeTerritorySubmit.
  ///
  /// In pt, this message translates to:
  /// **'Enviar proposta'**
  String get proposeTerritorySubmit;

  /// No description provided for @proposeTerritorySubmitting.
  ///
  /// In pt, this message translates to:
  /// **'Enviando proposta...'**
  String get proposeTerritorySubmitting;

  /// No description provided for @proposeTerritorySuccess.
  ///
  /// In pt, this message translates to:
  /// **'Proposta enviada: {name}. Acesso provisório até validação.'**
  String proposeTerritorySuccess(String name);

  /// No description provided for @proposeTerritoryCityStateRequired.
  ///
  /// In pt, this message translates to:
  /// **'Informe cidade e UF (2 letras).'**
  String get proposeTerritoryCityStateRequired;

  /// No description provided for @proposeTerritoryPolygonMinPoints.
  ///
  /// In pt, this message translates to:
  /// **'O polígono precisa de pelo menos 3 pontos.'**
  String get proposeTerritoryPolygonMinPoints;

  /// No description provided for @territoryPendingBadge.
  ///
  /// In pt, this message translates to:
  /// **'Aguardando curador'**
  String get territoryPendingBadge;

  /// No description provided for @onboardingPendingTerritoryHint.
  ///
  /// In pt, this message translates to:
  /// **'Este território está em validação. Você pode entrar provisoriamente como visitante.'**
  String get onboardingPendingTerritoryHint;

  /// No description provided for @onboardingNearbyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Próximos a você'**
  String get onboardingNearbyTitle;

  /// No description provided for @onboardingAllTerritoriesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Todos os territórios'**
  String get onboardingAllTerritoriesTitle;

  /// No description provided for @onboardingOrChooseFromList.
  ///
  /// In pt, this message translates to:
  /// **'Ou escolha um território na lista abaixo'**
  String get onboardingOrChooseFromList;

  /// No description provided for @onboardingLocationEnabled.
  ///
  /// In pt, this message translates to:
  /// **'Localização ativa'**
  String get onboardingLocationEnabled;

  /// No description provided for @onboardingLocationPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Sua localização é privada e não fica visível para outros usuários.'**
  String get onboardingLocationPrivacy;

  /// No description provided for @onboardingAllowLocationToCenter.
  ///
  /// In pt, this message translates to:
  /// **'Permita a localização para centralizar o mapa e ver territórios próximos.'**
  String get onboardingAllowLocationToCenter;

  /// No description provided for @onboardingContinueWith.
  ///
  /// In pt, this message translates to:
  /// **'Continuar com {name}'**
  String onboardingContinueWith(Object name);

  /// No description provided for @onboardingDistanceKm.
  ///
  /// In pt, this message translates to:
  /// **'{distance} km de distância'**
  String onboardingDistanceKm(Object distance);

  /// No description provided for @onboardingVisitorOnContinue.
  ///
  /// In pt, this message translates to:
  /// **'Ao continuar, você entrará como visitante deste território.'**
  String get onboardingVisitorOnContinue;

  /// No description provided for @onboardingGettingLocation.
  ///
  /// In pt, this message translates to:
  /// **'Obtendo localização...'**
  String get onboardingGettingLocation;

  /// No description provided for @onboardingLoadingTerritories.
  ///
  /// In pt, this message translates to:
  /// **'Carregando territórios...'**
  String get onboardingLoadingTerritories;

  /// No description provided for @tryAgain.
  ///
  /// In pt, this message translates to:
  /// **'Tentar de novo'**
  String get tryAgain;

  /// No description provided for @noPostsHere.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum post nesta região'**
  String get noPostsHere;

  /// No description provided for @beFirstToPost.
  ///
  /// In pt, this message translates to:
  /// **'Seja o primeiro a publicar aqui.'**
  String get beFirstToPost;

  /// No description provided for @loadMore.
  ///
  /// In pt, this message translates to:
  /// **'Carregar mais'**
  String get loadMore;

  /// No description provided for @editProfile.
  ///
  /// In pt, this message translates to:
  /// **'Editar perfil'**
  String get editProfile;

  /// No description provided for @myTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Meu território'**
  String get myTerritory;

  /// No description provided for @logout.
  ///
  /// In pt, this message translates to:
  /// **'Sair'**
  String get logout;

  /// No description provided for @save.
  ///
  /// In pt, this message translates to:
  /// **'Salvar'**
  String get save;

  /// No description provided for @name.
  ///
  /// In pt, this message translates to:
  /// **'Nome'**
  String get name;

  /// No description provided for @bioOptional.
  ///
  /// In pt, this message translates to:
  /// **'Bio (opcional)'**
  String get bioOptional;

  /// No description provided for @profileUpdated.
  ///
  /// In pt, this message translates to:
  /// **'Perfil atualizado'**
  String get profileUpdated;

  /// No description provided for @nameRequired.
  ///
  /// In pt, this message translates to:
  /// **'Nome é obrigatório'**
  String get nameRequired;

  /// No description provided for @createPost.
  ///
  /// In pt, this message translates to:
  /// **'Publicar'**
  String get createPost;

  /// No description provided for @postCreated.
  ///
  /// In pt, this message translates to:
  /// **'Post criado com sucesso.'**
  String get postCreated;

  /// No description provided for @title.
  ///
  /// In pt, this message translates to:
  /// **'Título'**
  String get title;

  /// No description provided for @titleHint.
  ///
  /// In pt, this message translates to:
  /// **'Dê um título ao seu post'**
  String get titleHint;

  /// No description provided for @content.
  ///
  /// In pt, this message translates to:
  /// **'Conteúdo'**
  String get content;

  /// No description provided for @contentHint.
  ///
  /// In pt, this message translates to:
  /// **'O que você quer compartilhar?'**
  String get contentHint;

  /// No description provided for @type.
  ///
  /// In pt, this message translates to:
  /// **'Tipo'**
  String get type;

  /// No description provided for @visibility.
  ///
  /// In pt, this message translates to:
  /// **'Visibilidade'**
  String get visibility;

  /// No description provided for @general.
  ///
  /// In pt, this message translates to:
  /// **'Geral'**
  String get general;

  /// No description provided for @alert.
  ///
  /// In pt, this message translates to:
  /// **'Alerta'**
  String get alert;

  /// No description provided for @public.
  ///
  /// In pt, this message translates to:
  /// **'Público'**
  String get public;

  /// No description provided for @residentsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores'**
  String get residentsOnly;

  /// No description provided for @informTitle.
  ///
  /// In pt, this message translates to:
  /// **'Informe o título.'**
  String get informTitle;

  /// No description provided for @informContent.
  ///
  /// In pt, this message translates to:
  /// **'Informe o conteúdo.'**
  String get informContent;

  /// No description provided for @noTerritorySelected.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum território selecionado'**
  String get noTerritorySelected;

  /// No description provided for @chooseTerritoryInExplore.
  ///
  /// In pt, this message translates to:
  /// **'Toque em Explorar, escolha um território e volte aqui para publicar.'**
  String get chooseTerritoryInExplore;

  /// No description provided for @comingSoon.
  ///
  /// In pt, this message translates to:
  /// **'Em breve'**
  String get comingSoon;

  /// No description provided for @errorLoad.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar.'**
  String get errorLoad;

  /// No description provided for @sessionExpired.
  ///
  /// In pt, this message translates to:
  /// **'Sessão expirada. Faça login novamente.'**
  String get sessionExpired;

  /// No description provided for @enterToAccess.
  ///
  /// In pt, this message translates to:
  /// **'Entre na sua conta para acessar perfil, publicar e notificações.'**
  String get enterToAccess;

  /// No description provided for @map.
  ///
  /// In pt, this message translates to:
  /// **'Mapa'**
  String get map;

  /// No description provided for @mapFilterAll.
  ///
  /// In pt, this message translates to:
  /// **'Todos'**
  String get mapFilterAll;

  /// No description provided for @mapFilterWaterBodies.
  ///
  /// In pt, this message translates to:
  /// **'Corpos d\'água'**
  String get mapFilterWaterBodies;

  /// No description provided for @viewOnMap.
  ///
  /// In pt, this message translates to:
  /// **'Ver no mapa'**
  String get viewOnMap;

  /// No description provided for @mapEntity.
  ///
  /// In pt, this message translates to:
  /// **'Estabelecimento / ponto no mapa'**
  String get mapEntity;

  /// No description provided for @mapPost.
  ///
  /// In pt, this message translates to:
  /// **'Post'**
  String get mapPost;

  /// No description provided for @mapEvent.
  ///
  /// In pt, this message translates to:
  /// **'Evento'**
  String get mapEvent;

  /// No description provided for @mapAsset.
  ///
  /// In pt, this message translates to:
  /// **'Mídia / recurso'**
  String get mapAsset;

  /// No description provided for @mapAlert.
  ///
  /// In pt, this message translates to:
  /// **'Alerta'**
  String get mapAlert;

  /// No description provided for @mapPin.
  ///
  /// In pt, this message translates to:
  /// **'Pin no mapa'**
  String get mapPin;

  /// No description provided for @noNotifications.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma notificação'**
  String get noNotifications;

  /// No description provided for @events.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get events;

  /// No description provided for @noEvents.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum evento neste território'**
  String get noEvents;

  /// No description provided for @eventInterested.
  ///
  /// In pt, this message translates to:
  /// **'Tenho interesse'**
  String get eventInterested;

  /// No description provided for @eventConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar presença'**
  String get eventConfirm;

  /// No description provided for @eventConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Presença confirmada'**
  String get eventConfirmed;

  /// No description provided for @myInterests.
  ///
  /// In pt, this message translates to:
  /// **'Meus interesses'**
  String get myInterests;

  /// No description provided for @myInterestsHint.
  ///
  /// In pt, this message translates to:
  /// **'Interesses ajudam a personalizar o feed.'**
  String get myInterestsHint;

  /// No description provided for @interestTag.
  ///
  /// In pt, this message translates to:
  /// **'Interesse'**
  String get interestTag;

  /// No description provided for @interestAdded.
  ///
  /// In pt, this message translates to:
  /// **'Interesse adicionado'**
  String get interestAdded;

  /// No description provided for @interestRemoved.
  ///
  /// In pt, this message translates to:
  /// **'Interesse removido'**
  String get interestRemoved;

  /// No description provided for @notificationPreferences.
  ///
  /// In pt, this message translates to:
  /// **'Preferências de notificação'**
  String get notificationPreferences;

  /// No description provided for @notifPosts.
  ///
  /// In pt, this message translates to:
  /// **'Posts'**
  String get notifPosts;

  /// No description provided for @notifComments.
  ///
  /// In pt, this message translates to:
  /// **'Comentários'**
  String get notifComments;

  /// No description provided for @notifEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get notifEvents;

  /// No description provided for @notifAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get notifAlerts;

  /// No description provided for @filterByInterests.
  ///
  /// In pt, this message translates to:
  /// **'Por interesses'**
  String get filterByInterests;

  /// No description provided for @inTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Em'**
  String get inTerritory;

  /// No description provided for @loginWithGoogle.
  ///
  /// In pt, this message translates to:
  /// **'Entrar com Google'**
  String get loginWithGoogle;

  /// No description provided for @loginWithEmail.
  ///
  /// In pt, this message translates to:
  /// **'Entrar com e-mail'**
  String get loginWithEmail;

  /// No description provided for @loginEyebrow.
  ///
  /// In pt, this message translates to:
  /// **'TERRITÓRIO-PRIMEIRO'**
  String get loginEyebrow;

  /// No description provided for @loginLead.
  ///
  /// In pt, this message translates to:
  /// **'A vida da sua comunidade, organizada pelo território. Conecte-se com quem está perto.'**
  String get loginLead;

  /// No description provided for @noAccountYet.
  ///
  /// In pt, this message translates to:
  /// **'Não tem conta?'**
  String get noAccountYet;

  /// No description provided for @createAccount.
  ///
  /// In pt, this message translates to:
  /// **'Criar conta'**
  String get createAccount;

  /// No description provided for @loginOr.
  ///
  /// In pt, this message translates to:
  /// **'ou'**
  String get loginOr;

  /// No description provided for @continueButton.
  ///
  /// In pt, this message translates to:
  /// **'Continuar'**
  String get continueButton;

  /// No description provided for @password.
  ///
  /// In pt, this message translates to:
  /// **'Senha'**
  String get password;

  /// No description provided for @passwordHint.
  ///
  /// In pt, this message translates to:
  /// **'Digite sua senha'**
  String get passwordHint;

  /// No description provided for @enterPassword.
  ///
  /// In pt, this message translates to:
  /// **'Digite sua senha para entrar'**
  String get enterPassword;

  /// No description provided for @signUp.
  ///
  /// In pt, this message translates to:
  /// **'Criar conta'**
  String get signUp;

  /// No description provided for @signUpAgreeLead.
  ///
  /// In pt, this message translates to:
  /// **'Ao criar a conta, você concorda com:'**
  String get signUpAgreeLead;

  /// No description provided for @signUpSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Preencha os dados para criar sua conta'**
  String get signUpSubtitle;

  /// No description provided for @confirmPassword.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar senha'**
  String get confirmPassword;

  /// No description provided for @confirmPasswordHint.
  ///
  /// In pt, this message translates to:
  /// **'Repita a senha'**
  String get confirmPasswordHint;

  /// No description provided for @displayName.
  ///
  /// In pt, this message translates to:
  /// **'Nome'**
  String get displayName;

  /// No description provided for @displayNameHint.
  ///
  /// In pt, this message translates to:
  /// **'Como quer ser chamado'**
  String get displayNameHint;

  /// No description provided for @back.
  ///
  /// In pt, this message translates to:
  /// **'Voltar'**
  String get back;

  /// No description provided for @accountCreated.
  ///
  /// In pt, this message translates to:
  /// **'Conta criada. Bem-vindo!'**
  String get accountCreated;

  /// No description provided for @passwordMinLength.
  ///
  /// In pt, this message translates to:
  /// **'Mín. 6 caracteres'**
  String get passwordMinLength;

  /// No description provided for @passwordsDontMatch.
  ///
  /// In pt, this message translates to:
  /// **'As senhas não coincidem'**
  String get passwordsDontMatch;

  /// No description provided for @chooseTerritoryFirst.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um território primeiro.'**
  String get chooseTerritoryFirst;

  /// No description provided for @cancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar'**
  String get cancel;

  /// No description provided for @create.
  ///
  /// In pt, this message translates to:
  /// **'Criar'**
  String get create;

  /// No description provided for @send.
  ///
  /// In pt, this message translates to:
  /// **'Enviar'**
  String get send;

  /// No description provided for @delete.
  ///
  /// In pt, this message translates to:
  /// **'Excluir'**
  String get delete;

  /// No description provided for @deletePost.
  ///
  /// In pt, this message translates to:
  /// **'Excluir post'**
  String get deletePost;

  /// No description provided for @deletePostConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Esta ação não pode ser desfeita.'**
  String get deletePostConfirm;

  /// No description provided for @marketplace.
  ///
  /// In pt, this message translates to:
  /// **'Mercado'**
  String get marketplace;

  /// No description provided for @chat.
  ///
  /// In pt, this message translates to:
  /// **'Chat'**
  String get chat;

  /// No description provided for @alertsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get alertsTitle;

  /// No description provided for @moderation.
  ///
  /// In pt, this message translates to:
  /// **'Moderação'**
  String get moderation;

  /// No description provided for @assetsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Recursos do território'**
  String get assetsTitle;

  /// No description provided for @membership.
  ///
  /// In pt, this message translates to:
  /// **'Sua participação'**
  String get membership;

  /// No description provided for @subscriptions.
  ///
  /// In pt, this message translates to:
  /// **'Assinaturas'**
  String get subscriptions;

  /// No description provided for @purchasesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Minhas compras'**
  String get purchasesTitle;

  /// No description provided for @purchasesEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não comprou pelo app.'**
  String get purchasesEmpty;

  /// No description provided for @purchasesLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar suas compras.'**
  String get purchasesLoadError;

  /// No description provided for @purchaseReceivedButton.
  ///
  /// In pt, this message translates to:
  /// **'Recebi o pedido'**
  String get purchaseReceivedButton;

  /// No description provided for @purchaseReceivedHint.
  ///
  /// In pt, this message translates to:
  /// **'Confirme quando receber. Se não confirmar, a compra conta como recebida depois do prazo para reclamar.'**
  String get purchaseReceivedHint;

  /// No description provided for @purchaseReceivedDone.
  ///
  /// In pt, this message translates to:
  /// **'Recebido'**
  String get purchaseReceivedDone;

  /// No description provided for @purchaseReceivedThanks.
  ///
  /// In pt, this message translates to:
  /// **'Obrigado! A loja recebe o pagamento no próximo repasse.'**
  String get purchaseReceivedThanks;

  /// No description provided for @purchaseReceivedError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível confirmar agora.'**
  String get purchaseReceivedError;

  /// No description provided for @purchaseStoreFallback.
  ///
  /// In pt, this message translates to:
  /// **'Loja do Mercado'**
  String get purchaseStoreFallback;

  /// No description provided for @connections.
  ///
  /// In pt, this message translates to:
  /// **'Conexões'**
  String get connections;

  /// No description provided for @add.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get add;

  /// No description provided for @newGroup.
  ///
  /// In pt, this message translates to:
  /// **'Novo grupo'**
  String get newGroup;

  /// No description provided for @newAsset.
  ///
  /// In pt, this message translates to:
  /// **'Novo recurso'**
  String get newAsset;

  /// No description provided for @newWaterBody.
  ///
  /// In pt, this message translates to:
  /// **'Cuidar do rio / da nascente'**
  String get newWaterBody;

  /// No description provided for @assetCreateHint.
  ///
  /// In pt, this message translates to:
  /// **'Cadastre um recurso do território (infraestrutura, cultural, etc.).'**
  String get assetCreateHint;

  /// No description provided for @waterBodyCreateHint.
  ///
  /// In pt, this message translates to:
  /// **'Sugira um corpo d\'água para a comunidade cuidar — nunca vendável.'**
  String get waterBodyCreateHint;

  /// No description provided for @assetKindGeneric.
  ///
  /// In pt, this message translates to:
  /// **'Recurso'**
  String get assetKindGeneric;

  /// No description provided for @assetKindWaterBody.
  ///
  /// In pt, this message translates to:
  /// **'Água'**
  String get assetKindWaterBody;

  /// No description provided for @waterBodyName.
  ///
  /// In pt, this message translates to:
  /// **'Nome do corpo d\'água'**
  String get waterBodyName;

  /// No description provided for @waterBodySubtype.
  ///
  /// In pt, this message translates to:
  /// **'Tipo'**
  String get waterBodySubtype;

  /// No description provided for @waterBodyRiver.
  ///
  /// In pt, this message translates to:
  /// **'Rio'**
  String get waterBodyRiver;

  /// No description provided for @waterBodyStream.
  ///
  /// In pt, this message translates to:
  /// **'Córrego'**
  String get waterBodyStream;

  /// No description provided for @waterBodySpring.
  ///
  /// In pt, this message translates to:
  /// **'Nascente'**
  String get waterBodySpring;

  /// No description provided for @waterBodyWaterfall.
  ///
  /// In pt, this message translates to:
  /// **'Cachoeira'**
  String get waterBodyWaterfall;

  /// No description provided for @waterBodyWell.
  ///
  /// In pt, this message translates to:
  /// **'Poço'**
  String get waterBodyWell;

  /// No description provided for @waterBodyPotableWater.
  ///
  /// In pt, this message translates to:
  /// **'Água potável'**
  String get waterBodyPotableWater;

  /// No description provided for @waterBodySuggested.
  ///
  /// In pt, this message translates to:
  /// **'Corpo d\'água sugerido. Aguardando curadoria.'**
  String get waterBodySuggested;

  /// No description provided for @waterBodyApproved.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro do corpo d\'água aprovado.'**
  String get waterBodyApproved;

  /// No description provided for @waterBodyRejected.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro do corpo d\'água rejeitado.'**
  String get waterBodyRejected;

  /// No description provided for @validateWaterBody.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar corpo d\'água'**
  String get validateWaterBody;

  /// No description provided for @approveWaterBodyCurator.
  ///
  /// In pt, this message translates to:
  /// **'Validar cadastro do rio / da nascente'**
  String get approveWaterBodyCurator;

  /// No description provided for @rejectWaterBodyCurator.
  ///
  /// In pt, this message translates to:
  /// **'Rejeitar cadastro hídrico'**
  String get rejectWaterBodyCurator;

  /// No description provided for @noAssetsOrWaterBodies.
  ///
  /// In pt, this message translates to:
  /// **'Sugira uma nascente, uma trilha ou outro bem comum para o território cuidar junto.'**
  String get noAssetsOrWaterBodies;

  /// No description provided for @assetStatusSuggested.
  ///
  /// In pt, this message translates to:
  /// **'Sugerido'**
  String get assetStatusSuggested;

  /// No description provided for @assetStatusActive.
  ///
  /// In pt, this message translates to:
  /// **'Ativo'**
  String get assetStatusActive;

  /// No description provided for @assetStatusArchived.
  ///
  /// In pt, this message translates to:
  /// **'Arquivado'**
  String get assetStatusArchived;

  /// No description provided for @assetStatusRejected.
  ///
  /// In pt, this message translates to:
  /// **'Rejeitado'**
  String get assetStatusRejected;

  /// No description provided for @mapWaterBodyPin.
  ///
  /// In pt, this message translates to:
  /// **'Corpo d\'água · {kind}'**
  String mapWaterBodyPin(String kind);

  /// No description provided for @assetName.
  ///
  /// In pt, this message translates to:
  /// **'Nome'**
  String get assetName;

  /// No description provided for @assetType.
  ///
  /// In pt, this message translates to:
  /// **'Tipo'**
  String get assetType;

  /// No description provided for @validate.
  ///
  /// In pt, this message translates to:
  /// **'Validar'**
  String get validate;

  /// No description provided for @archive.
  ///
  /// In pt, this message translates to:
  /// **'Arquivar'**
  String get archive;

  /// No description provided for @approveCurator.
  ///
  /// In pt, this message translates to:
  /// **'Aprovar (curador)'**
  String get approveCurator;

  /// No description provided for @rejectCurator.
  ///
  /// In pt, this message translates to:
  /// **'Rejeitar (curador)'**
  String get rejectCurator;

  /// No description provided for @noAssetsRegistered.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum recurso cadastrado.'**
  String get noAssetsRegistered;

  /// No description provided for @noItemsFound.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum item encontrado.'**
  String get noItemsFound;

  /// No description provided for @noQueueItems.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum item nesta fila.'**
  String get noQueueItems;

  /// No description provided for @noAlertsActive.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum alerta ativo'**
  String get noAlertsActive;

  /// No description provided for @noAlertsActiveHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando houver chuva forte, falta de água ou outro risco no território, o aviso aparece aqui. Viu algo? Toque em Reportar alerta.'**
  String get noAlertsActiveHint;

  /// No description provided for @noEventsHint.
  ///
  /// In pt, this message translates to:
  /// **'Mutirão, feira, roda de conversa: toque em Novo evento para chamar os vizinhos.'**
  String get noEventsHint;

  /// No description provided for @reportAlert.
  ///
  /// In pt, this message translates to:
  /// **'Reportar alerta'**
  String get reportAlert;

  /// No description provided for @chooseTerritoryForAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um território para ver alertas.'**
  String get chooseTerritoryForAlerts;

  /// No description provided for @pending.
  ///
  /// In pt, this message translates to:
  /// **'Pendentes'**
  String get pending;

  /// No description provided for @connect.
  ///
  /// In pt, this message translates to:
  /// **'Conectar'**
  String get connect;

  /// No description provided for @searchPeople.
  ///
  /// In pt, this message translates to:
  /// **'Buscar pessoas'**
  String get searchPeople;

  /// No description provided for @statusLabel.
  ///
  /// In pt, this message translates to:
  /// **'Status: {status}'**
  String statusLabel(String status);

  /// No description provided for @statusWordActive.
  ///
  /// In pt, this message translates to:
  /// **'Ativa'**
  String get statusWordActive;

  /// No description provided for @statusWordPending.
  ///
  /// In pt, this message translates to:
  /// **'Pendente'**
  String get statusWordPending;

  /// No description provided for @statusWordCanceled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get statusWordCanceled;

  /// No description provided for @statusWordExpired.
  ///
  /// In pt, this message translates to:
  /// **'Vencida'**
  String get statusWordExpired;

  /// No description provided for @statusWordPaused.
  ///
  /// In pt, this message translates to:
  /// **'Pausada'**
  String get statusWordPaused;

  /// No description provided for @statusWordInactive.
  ///
  /// In pt, this message translates to:
  /// **'Inativa'**
  String get statusWordInactive;

  /// No description provided for @statusWordPastDue.
  ///
  /// In pt, this message translates to:
  /// **'Pagamento atrasado'**
  String get statusWordPastDue;

  /// No description provided for @statusWordSuspended.
  ///
  /// In pt, this message translates to:
  /// **'Suspensa'**
  String get statusWordSuspended;

  /// No description provided for @statusWordClosed.
  ///
  /// In pt, this message translates to:
  /// **'Fechada'**
  String get statusWordClosed;

  /// No description provided for @statusWordOpen.
  ///
  /// In pt, this message translates to:
  /// **'Aberta'**
  String get statusWordOpen;

  /// No description provided for @statusWordArchived.
  ///
  /// In pt, this message translates to:
  /// **'Arquivada'**
  String get statusWordArchived;

  /// No description provided for @statusWordUnpaid.
  ///
  /// In pt, this message translates to:
  /// **'Não paga'**
  String get statusWordUnpaid;

  /// No description provided for @statusWordTrialing.
  ///
  /// In pt, this message translates to:
  /// **'Em período de teste'**
  String get statusWordTrialing;

  /// No description provided for @checkoutWithCount.
  ///
  /// In pt, this message translates to:
  /// **'Checkout ({count})'**
  String checkoutWithCount(int count);

  /// No description provided for @myStore.
  ///
  /// In pt, this message translates to:
  /// **'Minha loja'**
  String get myStore;

  /// No description provided for @itemsTab.
  ///
  /// In pt, this message translates to:
  /// **'Itens'**
  String get itemsTab;

  /// No description provided for @availablePlans.
  ///
  /// In pt, this message translates to:
  /// **'Planos disponíveis'**
  String get availablePlans;

  /// No description provided for @mySubscription.
  ///
  /// In pt, this message translates to:
  /// **'Minha assinatura'**
  String get mySubscription;

  /// No description provided for @subscribe.
  ///
  /// In pt, this message translates to:
  /// **'Assinar'**
  String get subscribe;

  /// No description provided for @cancelSubscription.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar'**
  String get cancelSubscription;

  /// No description provided for @yourRole.
  ///
  /// In pt, this message translates to:
  /// **'Seu papel'**
  String get yourRole;

  /// No description provided for @verificationLabel.
  ///
  /// In pt, this message translates to:
  /// **'Verificação: {value}'**
  String verificationLabel(String value);

  /// No description provided for @requestResidency.
  ///
  /// In pt, this message translates to:
  /// **'Solicitar residência'**
  String get requestResidency;

  /// No description provided for @verifyByLocation.
  ///
  /// In pt, this message translates to:
  /// **'Verificar por localização'**
  String get verifyByLocation;

  /// No description provided for @channelsTab.
  ///
  /// In pt, this message translates to:
  /// **'Canais'**
  String get channelsTab;

  /// No description provided for @groupsTab.
  ///
  /// In pt, this message translates to:
  /// **'Grupos'**
  String get groupsTab;

  /// No description provided for @groupName.
  ///
  /// In pt, this message translates to:
  /// **'Nome do grupo'**
  String get groupName;

  /// No description provided for @openStreetMapAttribution.
  ///
  /// In pt, this message translates to:
  /// **'OpenStreetMap contributors'**
  String get openStreetMapAttribution;

  /// No description provided for @priceLabel.
  ///
  /// In pt, this message translates to:
  /// **'{currency} {amount}'**
  String priceLabel(String currency, String amount);

  /// No description provided for @storeAndPrice.
  ///
  /// In pt, this message translates to:
  /// **'{store} · {price}'**
  String storeAndPrice(String store, String price);

  /// No description provided for @conversationMeta.
  ///
  /// In pt, this message translates to:
  /// **'{kind} · {status}'**
  String conversationMeta(String kind, String status);

  /// No description provided for @noCommentsYet.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum comentário ainda.'**
  String get noCommentsYet;

  /// No description provided for @commentHint.
  ///
  /// In pt, this message translates to:
  /// **'Escreva um comentário'**
  String get commentHint;

  /// No description provided for @errorLoadComments.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar comentários.'**
  String get errorLoadComments;

  /// No description provided for @errorComment.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao comentar.'**
  String get errorComment;

  /// No description provided for @groupCreated.
  ///
  /// In pt, this message translates to:
  /// **'Grupo criado.'**
  String get groupCreated;

  /// No description provided for @errorCreateGroup.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao criar grupo.'**
  String get errorCreateGroup;

  /// No description provided for @errorLoadConversations.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar conversas.'**
  String get errorLoadConversations;

  /// No description provided for @noChannelsAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum canal disponível.'**
  String get noChannelsAvailable;

  /// No description provided for @noGroupsYet.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum grupo ainda. Toque + para criar.'**
  String get noGroupsYet;

  /// No description provided for @conversation.
  ///
  /// In pt, this message translates to:
  /// **'Conversa'**
  String get conversation;

  /// No description provided for @messageHint.
  ///
  /// In pt, this message translates to:
  /// **'Mensagem'**
  String get messageHint;

  /// No description provided for @errorSendMessage.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao enviar mensagem.'**
  String get errorSendMessage;

  /// No description provided for @searchTab.
  ///
  /// In pt, this message translates to:
  /// **'Buscar'**
  String get searchTab;

  /// No description provided for @searchItemsHint.
  ///
  /// In pt, this message translates to:
  /// **'Buscar itens'**
  String get searchItemsHint;

  /// No description provided for @orderSent.
  ///
  /// In pt, this message translates to:
  /// **'Pedido enviado.'**
  String get orderSent;

  /// No description provided for @errorCheckout.
  ///
  /// In pt, this message translates to:
  /// **'Erro no checkout.'**
  String get errorCheckout;

  /// No description provided for @errorSearchItems.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao buscar itens.'**
  String get errorSearchItems;

  /// No description provided for @addedToCart.
  ///
  /// In pt, this message translates to:
  /// **'Adicionado ao carrinho.'**
  String get addedToCart;

  /// No description provided for @errorAddToCart.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao adicionar.'**
  String get errorAddToCart;

  /// No description provided for @createMyStore.
  ///
  /// In pt, this message translates to:
  /// **'Criar minha loja'**
  String get createMyStore;

  /// No description provided for @updateStore.
  ///
  /// In pt, this message translates to:
  /// **'Atualizar loja'**
  String get updateStore;

  /// No description provided for @storeNameLabel.
  ///
  /// In pt, this message translates to:
  /// **'Nome da loja'**
  String get storeNameLabel;

  /// No description provided for @descriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Descrição'**
  String get descriptionLabel;

  /// No description provided for @informStoreName.
  ///
  /// In pt, this message translates to:
  /// **'Informe o nome da loja.'**
  String get informStoreName;

  /// No description provided for @storeCreated.
  ///
  /// In pt, this message translates to:
  /// **'Loja criada.'**
  String get storeCreated;

  /// No description provided for @storeUpdated.
  ///
  /// In pt, this message translates to:
  /// **'Loja atualizada.'**
  String get storeUpdated;

  /// No description provided for @errorSaveStore.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao salvar loja.'**
  String get errorSaveStore;

  /// No description provided for @createStore.
  ///
  /// In pt, this message translates to:
  /// **'Criar loja'**
  String get createStore;

  /// No description provided for @saveChanges.
  ///
  /// In pt, this message translates to:
  /// **'Salvar alterações'**
  String get saveChanges;

  /// No description provided for @requestSent.
  ///
  /// In pt, this message translates to:
  /// **'Solicitação enviada.'**
  String get requestSent;

  /// No description provided for @errorSendRequest.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao enviar solicitação.'**
  String get errorSendRequest;

  /// No description provided for @errorLoadConnections.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar conexões.'**
  String get errorLoadConnections;

  /// No description provided for @noConnectionsYet.
  ///
  /// In pt, this message translates to:
  /// **'Toque em Adicionar para encontrar pessoas do território.'**
  String get noConnectionsYet;

  /// No description provided for @errorLoadSuggestions.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar sugestões.'**
  String get errorLoadSuggestions;

  /// No description provided for @errorSearch.
  ///
  /// In pt, this message translates to:
  /// **'Erro na busca.'**
  String get errorSearch;

  /// No description provided for @searchMinCharsHint.
  ///
  /// In pt, this message translates to:
  /// **'Digite ao menos 2 caracteres ou veja sugestões acima.'**
  String get searchMinCharsHint;

  /// No description provided for @connectionRequestIncoming.
  ///
  /// In pt, this message translates to:
  /// **'Solicitação recebida'**
  String get connectionRequestIncoming;

  /// No description provided for @connectionRequestOutgoing.
  ///
  /// In pt, this message translates to:
  /// **'Solicitação enviada'**
  String get connectionRequestOutgoing;

  /// No description provided for @activeConnection.
  ///
  /// In pt, this message translates to:
  /// **'Conexão ativa'**
  String get activeConnection;

  /// No description provided for @connectionsReceivedSection.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos recebidos'**
  String get connectionsReceivedSection;

  /// No description provided for @connectionsSentSection.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos enviados'**
  String get connectionsSentSection;

  /// No description provided for @connectionsFriendsSection.
  ///
  /// In pt, this message translates to:
  /// **'Suas conexões'**
  String get connectionsFriendsSection;

  /// No description provided for @connectionIncomingSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Quer se conectar com você'**
  String get connectionIncomingSubtitle;

  /// No description provided for @connectionSentSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Aguardando resposta'**
  String get connectionSentSubtitle;

  /// No description provided for @connectionAccept.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar'**
  String get connectionAccept;

  /// No description provided for @connectionDecline.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get connectionDecline;

  /// No description provided for @connectionCancelRequest.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar pedido'**
  String get connectionCancelRequest;

  /// No description provided for @connectionRemove.
  ///
  /// In pt, this message translates to:
  /// **'Desfazer conexão'**
  String get connectionRemove;

  /// No description provided for @connectionKeep.
  ///
  /// In pt, this message translates to:
  /// **'Manter'**
  String get connectionKeep;

  /// No description provided for @connectionCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Pedido cancelado.'**
  String get connectionCancelled;

  /// No description provided for @connectionRemoved.
  ///
  /// In pt, this message translates to:
  /// **'Conexão desfeita.'**
  String get connectionRemoved;

  /// No description provided for @connectionSince.
  ///
  /// In pt, this message translates to:
  /// **'Conectados desde {value}'**
  String connectionSince(String value);

  /// No description provided for @connectionCancelConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar o pedido de conexão para {value}?'**
  String connectionCancelConfirm(String value);

  /// No description provided for @connectionRemoveConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Desfazer a conexão com {value}? Vocês podem se conectar de novo depois.'**
  String connectionRemoveConfirm(String value);

  /// No description provided for @errorAccept.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao aceitar.'**
  String get errorAccept;

  /// No description provided for @errorReject.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao rejeitar.'**
  String get errorReject;

  /// No description provided for @errorRemove.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao remover.'**
  String get errorRemove;

  /// No description provided for @assetCreated.
  ///
  /// In pt, this message translates to:
  /// **'Recurso criado.'**
  String get assetCreated;

  /// No description provided for @errorCreateAsset.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao criar recurso.'**
  String get errorCreateAsset;

  /// No description provided for @errorLoadAssets.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar recursos.'**
  String get errorLoadAssets;

  /// No description provided for @validationRegistered.
  ///
  /// In pt, this message translates to:
  /// **'Validação registrada ({percent}% da comunidade).'**
  String validationRegistered(String percent);

  /// No description provided for @assetArchived.
  ///
  /// In pt, this message translates to:
  /// **'Recurso arquivado.'**
  String get assetArchived;

  /// No description provided for @assetApproved.
  ///
  /// In pt, this message translates to:
  /// **'Recurso aprovado.'**
  String get assetApproved;

  /// No description provided for @assetRejected.
  ///
  /// In pt, this message translates to:
  /// **'Recurso rejeitado.'**
  String get assetRejected;

  /// No description provided for @errorCompleteAction.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível concluir a ação.'**
  String get errorCompleteAction;

  /// No description provided for @assetValidationsMeta.
  ///
  /// In pt, this message translates to:
  /// **'{count} validações ({percent}%)'**
  String assetValidationsMeta(int count, String percent);

  /// No description provided for @alertCreated.
  ///
  /// In pt, this message translates to:
  /// **'Alerta criado.'**
  String get alertCreated;

  /// No description provided for @errorCreateAlert.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao criar alerta.'**
  String get errorCreateAlert;

  /// No description provided for @errorLoadAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar alertas.'**
  String get errorLoadAlerts;

  /// No description provided for @alertsRequireResidency.
  ///
  /// In pt, this message translates to:
  /// **'Os avisos dos vizinhos aparecem para quem confirma residência.'**
  String get alertsRequireResidency;

  /// No description provided for @filterAll.
  ///
  /// In pt, this message translates to:
  /// **'Todos'**
  String get filterAll;

  /// No description provided for @postDefaultTitle.
  ///
  /// In pt, this message translates to:
  /// **'Post'**
  String get postDefaultTitle;

  /// No description provided for @chooseTerritoryBeforePost.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um território antes de publicar.'**
  String get chooseTerritoryBeforePost;

  /// No description provided for @addImage.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar imagem'**
  String get addImage;

  /// No description provided for @changeImage.
  ///
  /// In pt, this message translates to:
  /// **'Trocar imagem'**
  String get changeImage;

  /// No description provided for @moderationQueueTab.
  ///
  /// In pt, this message translates to:
  /// **'Fila'**
  String get moderationQueueTab;

  /// No description provided for @moderationCasesTab.
  ///
  /// In pt, this message translates to:
  /// **'Casos'**
  String get moderationCasesTab;

  /// No description provided for @moderationEvidencesTab.
  ///
  /// In pt, this message translates to:
  /// **'Evidências'**
  String get moderationEvidencesTab;

  /// No description provided for @moderationEmptyDescription.
  ///
  /// In pt, this message translates to:
  /// **'Quando houver itens para curadoria, eles aparecem aqui.'**
  String get moderationEmptyDescription;

  /// No description provided for @moderationCaseTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Caso de moderação'**
  String get moderationCaseTypeLabel;

  /// No description provided for @residencyVerificationTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Verificação de residência'**
  String get residencyVerificationTypeLabel;

  /// No description provided for @moderationStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Pendente'**
  String get moderationStatusPending;

  /// No description provided for @moderationStatusApproved.
  ///
  /// In pt, this message translates to:
  /// **'Aprovado'**
  String get moderationStatusApproved;

  /// No description provided for @moderationStatusRejected.
  ///
  /// In pt, this message translates to:
  /// **'Rejeitado'**
  String get moderationStatusRejected;

  /// No description provided for @noPermissionOrError.
  ///
  /// In pt, this message translates to:
  /// **'Sem permissão ou erro ao carregar.'**
  String get noPermissionOrError;

  /// No description provided for @downloadEvidenceTooltip.
  ///
  /// In pt, this message translates to:
  /// **'Baixar evidência'**
  String get downloadEvidenceTooltip;

  /// No description provided for @approveTooltip.
  ///
  /// In pt, this message translates to:
  /// **'Aprovar'**
  String get approveTooltip;

  /// No description provided for @rejectTooltip.
  ///
  /// In pt, this message translates to:
  /// **'Rejeitar'**
  String get rejectTooltip;

  /// No description provided for @decisionRegistered.
  ///
  /// In pt, this message translates to:
  /// **'Decisão registrada.'**
  String get decisionRegistered;

  /// No description provided for @errorDecideItem.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao decidir item.'**
  String get errorDecideItem;

  /// No description provided for @evidenceDownloaded.
  ///
  /// In pt, this message translates to:
  /// **'Evidência baixada ({size} bytes).'**
  String evidenceDownloaded(int size);

  /// No description provided for @errorDownloadEvidence.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao baixar evidência.'**
  String get errorDownloadEvidence;

  /// No description provided for @errorLoadMembership.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar membership.'**
  String get errorLoadMembership;

  /// No description provided for @enableLocationFirst.
  ///
  /// In pt, this message translates to:
  /// **'Ative a localização primeiro.'**
  String get enableLocationFirst;

  /// No description provided for @residencyVerifiedByGeo.
  ///
  /// In pt, this message translates to:
  /// **'Residência verificada por geo.'**
  String get residencyVerifiedByGeo;

  /// No description provided for @errorResidencyVerification.
  ///
  /// In pt, this message translates to:
  /// **'Erro na verificação.'**
  String get errorResidencyVerification;

  /// No description provided for @alreadyResident.
  ///
  /// In pt, this message translates to:
  /// **'Você já é morador neste território.'**
  String get alreadyResident;

  /// No description provided for @errorLoadPlans.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar planos.'**
  String get errorLoadPlans;

  /// No description provided for @subscriptionCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Assinatura cancelada.'**
  String get subscriptionCancelled;

  /// No description provided for @errorCancelSubscription.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao cancelar.'**
  String get errorCancelSubscription;

  /// No description provided for @subscriptionActivated.
  ///
  /// In pt, this message translates to:
  /// **'Assinatura ativada.'**
  String get subscriptionActivated;

  /// No description provided for @errorSubscribe.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao assinar.'**
  String get errorSubscribe;

  /// No description provided for @errorRequestResidency.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao solicitar residência.'**
  String get errorRequestResidency;

  /// No description provided for @errorUploadProof.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a foto do comprovante. Tente novamente.'**
  String get errorUploadProof;

  /// No description provided for @moderationEvidenceSuffix.
  ///
  /// In pt, this message translates to:
  /// **'evidência'**
  String get moderationEvidenceSuffix;

  /// No description provided for @darkMode.
  ///
  /// In pt, this message translates to:
  /// **'Modo escuro'**
  String get darkMode;

  /// No description provided for @useSystemTheme.
  ///
  /// In pt, this message translates to:
  /// **'Usar tema do sistema'**
  String get useSystemTheme;

  /// No description provided for @viewDetails.
  ///
  /// In pt, this message translates to:
  /// **'Ver detalhes'**
  String get viewDetails;

  /// No description provided for @createFirstPost.
  ///
  /// In pt, this message translates to:
  /// **'Criar primeiro post'**
  String get createFirstPost;

  /// No description provided for @appearance.
  ///
  /// In pt, this message translates to:
  /// **'Aparência'**
  String get appearance;

  /// No description provided for @governance.
  ///
  /// In pt, this message translates to:
  /// **'Votações'**
  String get governance;

  /// No description provided for @governanceSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Decisões coletivas do território.'**
  String get governanceSubtitle;

  /// No description provided for @chooseTerritoryForGovernance.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um território para ver as votações.'**
  String get chooseTerritoryForGovernance;

  /// No description provided for @noVotings.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma votação no momento.'**
  String get noVotings;

  /// No description provided for @errorLoadVotings.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao carregar votações.'**
  String get errorLoadVotings;

  /// No description provided for @createVoting.
  ///
  /// In pt, this message translates to:
  /// **'Nova votação'**
  String get createVoting;

  /// No description provided for @filterAllVotings.
  ///
  /// In pt, this message translates to:
  /// **'Todas'**
  String get filterAllVotings;

  /// No description provided for @filterOpenVotings.
  ///
  /// In pt, this message translates to:
  /// **'Abertas'**
  String get filterOpenVotings;

  /// No description provided for @filterClosedVotings.
  ///
  /// In pt, this message translates to:
  /// **'Fechadas'**
  String get filterClosedVotings;

  /// No description provided for @voteAction.
  ///
  /// In pt, this message translates to:
  /// **'Votar'**
  String get voteAction;

  /// No description provided for @voteRegistered.
  ///
  /// In pt, this message translates to:
  /// **'Voto registrado.'**
  String get voteRegistered;

  /// No description provided for @errorVote.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao registrar voto.'**
  String get errorVote;

  /// No description provided for @alreadyVoted.
  ///
  /// In pt, this message translates to:
  /// **'Você já votou.'**
  String get alreadyVoted;

  /// No description provided for @viewResults.
  ///
  /// In pt, this message translates to:
  /// **'Ver resultados'**
  String get viewResults;

  /// No description provided for @closeVoting.
  ///
  /// In pt, this message translates to:
  /// **'Fechar votação'**
  String get closeVoting;

  /// No description provided for @votingClosedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Votação fechada.'**
  String get votingClosedMsg;

  /// No description provided for @errorCloseVoting.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao fechar votação.'**
  String get errorCloseVoting;

  /// No description provided for @votingCreated.
  ///
  /// In pt, this message translates to:
  /// **'Votação criada.'**
  String get votingCreated;

  /// No description provided for @errorCreateVoting.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao criar votação.'**
  String get errorCreateVoting;

  /// No description provided for @votingTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Título da votação'**
  String get votingTitleLabel;

  /// No description provided for @votingDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Descrição'**
  String get votingDescriptionLabel;

  /// No description provided for @votingTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Tipo'**
  String get votingTypeLabel;

  /// No description provided for @votingVisibilityLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quem pode votar'**
  String get votingVisibilityLabel;

  /// No description provided for @votingOptionsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Opções'**
  String get votingOptionsLabel;

  /// No description provided for @optionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Opção'**
  String get optionLabel;

  /// No description provided for @addOption.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar opção'**
  String get addOption;

  /// No description provided for @removeOption.
  ///
  /// In pt, this message translates to:
  /// **'Remover opção'**
  String get removeOption;

  /// No description provided for @votingNeedsTwoOptions.
  ///
  /// In pt, this message translates to:
  /// **'Informe pelo menos 2 opções.'**
  String get votingNeedsTwoOptions;

  /// No description provided for @requiredField.
  ///
  /// In pt, this message translates to:
  /// **'Campo obrigatório.'**
  String get requiredField;

  /// No description provided for @totalVotesLabel.
  ///
  /// In pt, this message translates to:
  /// **'{count} votos'**
  String totalVotesLabel(int count);

  /// No description provided for @statusOpen.
  ///
  /// In pt, this message translates to:
  /// **'Aberta'**
  String get statusOpen;

  /// No description provided for @statusClosed.
  ///
  /// In pt, this message translates to:
  /// **'Fechada'**
  String get statusClosed;

  /// No description provided for @statusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get statusCancelled;

  /// No description provided for @votingTypeThemePrioritization.
  ///
  /// In pt, this message translates to:
  /// **'Priorização de temas'**
  String get votingTypeThemePrioritization;

  /// No description provided for @votingTypeModerationRule.
  ///
  /// In pt, this message translates to:
  /// **'Regra de moderação'**
  String get votingTypeModerationRule;

  /// No description provided for @votingTypeFeatureFlag.
  ///
  /// In pt, this message translates to:
  /// **'Funcionalidade'**
  String get votingTypeFeatureFlag;

  /// No description provided for @votingTypeTerritoryCharacterization.
  ///
  /// In pt, this message translates to:
  /// **'Caracterização do território'**
  String get votingTypeTerritoryCharacterization;

  /// No description provided for @votingTypeCommunityPolicy.
  ///
  /// In pt, this message translates to:
  /// **'Política comunitária'**
  String get votingTypeCommunityPolicy;

  /// No description provided for @votingVisibilityAllMembers.
  ///
  /// In pt, this message translates to:
  /// **'Todos os membros'**
  String get votingVisibilityAllMembers;

  /// No description provided for @votingVisibilityResidentsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Apenas moradores'**
  String get votingVisibilityResidentsOnly;

  /// No description provided for @votingVisibilityCuratorsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Apenas curadores'**
  String get votingVisibilityCuratorsOnly;

  /// No description provided for @createEvent.
  ///
  /// In pt, this message translates to:
  /// **'Novo evento'**
  String get createEvent;

  /// No description provided for @eventTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Título do evento'**
  String get eventTitleLabel;

  /// No description provided for @eventDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Descrição'**
  String get eventDescriptionLabel;

  /// No description provided for @eventStartLabel.
  ///
  /// In pt, this message translates to:
  /// **'Início'**
  String get eventStartLabel;

  /// No description provided for @eventEndLabel.
  ///
  /// In pt, this message translates to:
  /// **'Término (opcional)'**
  String get eventEndLabel;

  /// No description provided for @eventLocationLabel.
  ///
  /// In pt, this message translates to:
  /// **'Local (opcional)'**
  String get eventLocationLabel;

  /// No description provided for @selectDateTime.
  ///
  /// In pt, this message translates to:
  /// **'Selecionar data e hora'**
  String get selectDateTime;

  /// No description provided for @eventCreated.
  ///
  /// In pt, this message translates to:
  /// **'Evento criado.'**
  String get eventCreated;

  /// No description provided for @errorCreateEvent.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao criar evento.'**
  String get errorCreateEvent;

  /// No description provided for @eventStartRequired.
  ///
  /// In pt, this message translates to:
  /// **'Defina a data e hora de início.'**
  String get eventStartRequired;

  /// No description provided for @eventEndBeforeStart.
  ///
  /// In pt, this message translates to:
  /// **'O término deve ser após o início.'**
  String get eventEndBeforeStart;

  /// No description provided for @close.
  ///
  /// In pt, this message translates to:
  /// **'Fechar'**
  String get close;

  /// No description provided for @searchTerritoriesHint.
  ///
  /// In pt, this message translates to:
  /// **'Buscar território por nome ou cidade'**
  String get searchTerritoriesHint;

  /// No description provided for @noSearchResults.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum território encontrado para a busca.'**
  String get noSearchResults;

  /// No description provided for @clear.
  ///
  /// In pt, this message translates to:
  /// **'Limpar'**
  String get clear;

  /// No description provided for @onboardingSearchTitle.
  ///
  /// In pt, this message translates to:
  /// **'Buscar território'**
  String get onboardingSearchTitle;

  /// No description provided for @postDetailTitle.
  ///
  /// In pt, this message translates to:
  /// **'Publicação'**
  String get postDetailTitle;

  /// No description provided for @feedTypeTip.
  ///
  /// In pt, this message translates to:
  /// **'Dica'**
  String get feedTypeTip;

  /// No description provided for @postNotFound.
  ///
  /// In pt, this message translates to:
  /// **'Publicação não encontrada.'**
  String get postNotFound;

  /// No description provided for @services.
  ///
  /// In pt, this message translates to:
  /// **'Serviços'**
  String get services;

  /// No description provided for @servicesHubSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Tudo que a vida no território precisa — economia, serviços, decisões e cuidado com o lugar.'**
  String get servicesHubSubtitle;

  /// No description provided for @servicesCategoryEconomy.
  ///
  /// In pt, this message translates to:
  /// **'Economia local'**
  String get servicesCategoryEconomy;

  /// No description provided for @servicesCategoryTerritoryServices.
  ///
  /// In pt, this message translates to:
  /// **'Serviços territoriais'**
  String get servicesCategoryTerritoryServices;

  /// No description provided for @servicesCategoryGovernance.
  ///
  /// In pt, this message translates to:
  /// **'Decisões'**
  String get servicesCategoryGovernance;

  /// No description provided for @servicesCategoryLife.
  ///
  /// In pt, this message translates to:
  /// **'Vida no território'**
  String get servicesCategoryLife;

  /// No description provided for @servicesCategoryTools.
  ///
  /// In pt, this message translates to:
  /// **'Ferramentas do território'**
  String get servicesCategoryTools;

  /// No description provided for @statusLive.
  ///
  /// In pt, this message translates to:
  /// **'No ar'**
  String get statusLive;

  /// No description provided for @statusSoon.
  ///
  /// In pt, this message translates to:
  /// **'Em breve'**
  String get statusSoon;

  /// No description provided for @serviceGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Compra coletiva'**
  String get serviceGroupBuy;

  /// No description provided for @serviceHosting.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem'**
  String get serviceHosting;

  /// No description provided for @serviceDemands.
  ///
  /// In pt, this message translates to:
  /// **'Demandas'**
  String get serviceDemands;

  /// No description provided for @serviceTrades.
  ///
  /// In pt, this message translates to:
  /// **'Trocas'**
  String get serviceTrades;

  /// No description provided for @serviceDeliveries.
  ///
  /// In pt, this message translates to:
  /// **'Entregas'**
  String get serviceDeliveries;

  /// No description provided for @serviceWallet.
  ///
  /// In pt, this message translates to:
  /// **'Carteira'**
  String get serviceWallet;

  /// No description provided for @serviceBabysitters.
  ///
  /// In pt, this message translates to:
  /// **'Babás'**
  String get serviceBabysitters;

  /// No description provided for @serviceWellness.
  ///
  /// In pt, this message translates to:
  /// **'Bem-estar'**
  String get serviceWellness;

  /// No description provided for @serviceRentals.
  ///
  /// In pt, this message translates to:
  /// **'Aluguéis'**
  String get serviceRentals;

  /// No description provided for @serviceDigitalHub.
  ///
  /// In pt, this message translates to:
  /// **'Hub digital'**
  String get serviceDigitalHub;

  /// No description provided for @serviceTerritoryHealth.
  ///
  /// In pt, this message translates to:
  /// **'Saúde do território'**
  String get serviceTerritoryHealth;

  /// No description provided for @serviceMetrics.
  ///
  /// In pt, this message translates to:
  /// **'Métricas'**
  String get serviceMetrics;

  /// No description provided for @serviceSeeds.
  ///
  /// In pt, this message translates to:
  /// **'Banco de sementes'**
  String get serviceSeeds;

  /// No description provided for @serviceLearning.
  ///
  /// In pt, this message translates to:
  /// **'Aprendizado'**
  String get serviceLearning;

  /// No description provided for @serviceAiAssistant.
  ///
  /// In pt, this message translates to:
  /// **'Assistente IA'**
  String get serviceAiAssistant;

  /// No description provided for @serviceAchievements.
  ///
  /// In pt, this message translates to:
  /// **'Conquistas'**
  String get serviceAchievements;

  /// No description provided for @visitorBannerTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você está como visitante'**
  String get visitorBannerTitle;

  /// No description provided for @visitorBannerTitleWithTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Você é visitante de {territoryName}'**
  String visitorBannerTitleWithTerritory(String territoryName);

  /// No description provided for @visitorBannerSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Confirme residência para votar e ver tudo.'**
  String get visitorBannerSubtitle;

  /// No description provided for @visitorBannerCta.
  ///
  /// In pt, this message translates to:
  /// **'Confirme residência para votar e ver conteúdo de moradores'**
  String get visitorBannerCta;

  /// No description provided for @territoryMembershipHint.
  ///
  /// In pt, this message translates to:
  /// **'Você participa como morador ou visitante.'**
  String get territoryMembershipHint;

  /// No description provided for @visitor.
  ///
  /// In pt, this message translates to:
  /// **'Visitante'**
  String get visitor;

  /// No description provided for @resident.
  ///
  /// In pt, this message translates to:
  /// **'Morador'**
  String get resident;

  /// No description provided for @curator.
  ///
  /// In pt, this message translates to:
  /// **'Curador'**
  String get curator;

  /// No description provided for @profileTools.
  ///
  /// In pt, this message translates to:
  /// **'Ferramentas'**
  String get profileTools;

  /// No description provided for @profileStatPosts.
  ///
  /// In pt, this message translates to:
  /// **'Publicações'**
  String get profileStatPosts;

  /// No description provided for @profileStatConnections.
  ///
  /// In pt, this message translates to:
  /// **'Conexões'**
  String get profileStatConnections;

  /// No description provided for @profileStatInterests.
  ///
  /// In pt, this message translates to:
  /// **'Interesses'**
  String get profileStatInterests;

  /// No description provided for @profileStatRole.
  ///
  /// In pt, this message translates to:
  /// **'Papel'**
  String get profileStatRole;

  /// No description provided for @profileStatPresence.
  ///
  /// In pt, this message translates to:
  /// **'Presença'**
  String get profileStatPresence;

  /// No description provided for @profileStatUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'—'**
  String get profileStatUnavailable;

  /// No description provided for @residencyJourneyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar residência'**
  String get residencyJourneyTitle;

  /// No description provided for @residencyJourneyBecomeResident.
  ///
  /// In pt, this message translates to:
  /// **'Torne-se morador de {territory}'**
  String residencyJourneyBecomeResident(String territory);

  /// No description provided for @residencyJourneyPresenceSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Moradores acessam conteúdo restrito, votam e participam da gestão.'**
  String get residencyJourneyPresenceSubtitle;

  /// No description provided for @residencyJourneyPresenceTitle.
  ///
  /// In pt, this message translates to:
  /// **'Presença no território'**
  String get residencyJourneyPresenceTitle;

  /// No description provided for @residencyJourneyPresenceHint.
  ///
  /// In pt, this message translates to:
  /// **'Confirmada por GPS · privada'**
  String get residencyJourneyPresenceHint;

  /// No description provided for @residencyJourneyProofTitle.
  ///
  /// In pt, this message translates to:
  /// **'Envie um comprovante'**
  String get residencyJourneyProofTitle;

  /// No description provided for @residencyJourneyProofSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Conta de luz, água, contrato ou declaração da associação. Descreva e, se quiser, anexe uma foto.'**
  String get residencyJourneyProofSubtitle;

  /// No description provided for @residencyJourneyMessageLabel.
  ///
  /// In pt, this message translates to:
  /// **'Mensagem / comprovante'**
  String get residencyJourneyMessageLabel;

  /// No description provided for @residencyJourneyMessageHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: Conta de luz em meu nome, Rua das Palmeiras 120'**
  String get residencyJourneyMessageHint;

  /// No description provided for @residencyJourneyAttachProof.
  ///
  /// In pt, this message translates to:
  /// **'Anexar foto do comprovante'**
  String get residencyJourneyAttachProof;

  /// No description provided for @residencyJourneyChangeProof.
  ///
  /// In pt, this message translates to:
  /// **'Trocar foto'**
  String get residencyJourneyChangeProof;

  /// No description provided for @residencyJourneyRemoveProof.
  ///
  /// In pt, this message translates to:
  /// **'Remover foto'**
  String get residencyJourneyRemoveProof;

  /// No description provided for @residencyJourneyProofAttached.
  ///
  /// In pt, this message translates to:
  /// **'Comprovante anexado'**
  String get residencyJourneyProofAttached;

  /// No description provided for @residencyJourneyProofOptional.
  ///
  /// In pt, this message translates to:
  /// **'Opcional'**
  String get residencyJourneyProofOptional;

  /// No description provided for @residencyJourneyReviewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Revise'**
  String get residencyJourneyReviewTitle;

  /// No description provided for @residencyJourneyReviewTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Território'**
  String get residencyJourneyReviewTerritory;

  /// No description provided for @residencyJourneyReviewPresence.
  ///
  /// In pt, this message translates to:
  /// **'Presença GPS'**
  String get residencyJourneyReviewPresence;

  /// No description provided for @residencyJourneyReviewPresenceValue.
  ///
  /// In pt, this message translates to:
  /// **'Confirmada'**
  String get residencyJourneyReviewPresenceValue;

  /// No description provided for @residencyJourneyReviewMessage.
  ///
  /// In pt, this message translates to:
  /// **'Comprovante'**
  String get residencyJourneyReviewMessage;

  /// No description provided for @residencyJourneyReviewMessageEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Sem mensagem'**
  String get residencyJourneyReviewMessageEmpty;

  /// No description provided for @residencyJourneyReviewProofPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Foto'**
  String get residencyJourneyReviewProofPhoto;

  /// No description provided for @residencyJourneyReviewProofPhotoAttached.
  ///
  /// In pt, this message translates to:
  /// **'Anexada'**
  String get residencyJourneyReviewProofPhotoAttached;

  /// No description provided for @residencyJourneyReviewProofPhotoNone.
  ///
  /// In pt, this message translates to:
  /// **'Não anexada'**
  String get residencyJourneyReviewProofPhotoNone;

  /// No description provided for @residencyJourneyReviewAnalysis.
  ///
  /// In pt, this message translates to:
  /// **'Análise'**
  String get residencyJourneyReviewAnalysis;

  /// No description provided for @residencyJourneyReviewAnalysisValue.
  ///
  /// In pt, this message translates to:
  /// **'Curadoria local'**
  String get residencyJourneyReviewAnalysisValue;

  /// No description provided for @residencyJourneySendRequest.
  ///
  /// In pt, this message translates to:
  /// **'Enviar solicitação'**
  String get residencyJourneySendRequest;

  /// No description provided for @residencyJourneyUnderstood.
  ///
  /// In pt, this message translates to:
  /// **'Entendi'**
  String get residencyJourneyUnderstood;

  /// No description provided for @residencyJourneySuccessTitle.
  ///
  /// In pt, this message translates to:
  /// **'Solicitação enviada!'**
  String get residencyJourneySuccessTitle;

  /// No description provided for @residencyJourneySuccessMessage.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria do território vai analisar seu comprovante. Você será avisado assim que sua residência for confirmada.'**
  String get residencyJourneySuccessMessage;

  /// No description provided for @checkoutJourneyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Checkout'**
  String get checkoutJourneyTitle;

  /// No description provided for @checkoutBagTitle.
  ///
  /// In pt, this message translates to:
  /// **'Sua sacola'**
  String get checkoutBagTitle;

  /// No description provided for @checkoutEmptyCart.
  ///
  /// In pt, this message translates to:
  /// **'Sua sacola está vazia. Volte ao Mercado para adicionar itens.'**
  String get checkoutEmptyCart;

  /// No description provided for @checkoutEmptyCartTitle.
  ///
  /// In pt, this message translates to:
  /// **'Sua sacola está vazia'**
  String get checkoutEmptyCartTitle;

  /// No description provided for @checkoutBackToMarket.
  ///
  /// In pt, this message translates to:
  /// **'Ir ao Mercado'**
  String get checkoutBackToMarket;

  /// No description provided for @checkoutQuantity.
  ///
  /// In pt, this message translates to:
  /// **'Quantidade'**
  String get checkoutQuantity;

  /// No description provided for @checkoutFulfillmentTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como receber'**
  String get checkoutFulfillmentTitle;

  /// No description provided for @checkoutFulfillmentSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Escolha retirada no território ou entrega combinada com a loja.'**
  String get checkoutFulfillmentSubtitle;

  /// No description provided for @checkoutFulfillmentPickup.
  ///
  /// In pt, this message translates to:
  /// **'Retirada'**
  String get checkoutFulfillmentPickup;

  /// No description provided for @checkoutFulfillmentPickupHint.
  ///
  /// In pt, this message translates to:
  /// **'Combine o ponto e horário com a loja.'**
  String get checkoutFulfillmentPickupHint;

  /// No description provided for @checkoutFulfillmentDelivery.
  ///
  /// In pt, this message translates to:
  /// **'Entrega'**
  String get checkoutFulfillmentDelivery;

  /// No description provided for @checkoutFulfillmentDeliveryHint.
  ///
  /// In pt, this message translates to:
  /// **'Combinada localmente (sem frete automático).'**
  String get checkoutFulfillmentDeliveryHint;

  /// No description provided for @checkoutReviewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Revisão e pagamento'**
  String get checkoutReviewTitle;

  /// No description provided for @checkoutItemsCount.
  ///
  /// In pt, this message translates to:
  /// **'Itens'**
  String get checkoutItemsCount;

  /// No description provided for @checkoutPaymentMethod.
  ///
  /// In pt, this message translates to:
  /// **'Pagamento'**
  String get checkoutPaymentMethod;

  /// No description provided for @checkoutPayPix.
  ///
  /// In pt, this message translates to:
  /// **'Pagar com PIX'**
  String get checkoutPayPix;

  /// No description provided for @checkoutPixHint.
  ///
  /// In pt, this message translates to:
  /// **'Geramos um código PIX para você copiar e pagar no app do banco.'**
  String get checkoutPixHint;

  /// No description provided for @checkoutSuccessTitle.
  ///
  /// In pt, this message translates to:
  /// **'PIX gerado'**
  String get checkoutSuccessTitle;

  /// No description provided for @checkoutSuccessMessage.
  ///
  /// In pt, this message translates to:
  /// **'Copie o código, pague no banco e toque em «Já paguei» quando concluir.'**
  String get checkoutSuccessMessage;

  /// No description provided for @checkoutDone.
  ///
  /// In pt, this message translates to:
  /// **'Concluir'**
  String get checkoutDone;

  /// No description provided for @pixPayBanner.
  ///
  /// In pt, this message translates to:
  /// **'Código PIX (copia e cola)'**
  String get pixPayBanner;

  /// No description provided for @pixCopyCode.
  ///
  /// In pt, this message translates to:
  /// **'Copiar código'**
  String get pixCopyCode;

  /// No description provided for @pixCodeCopied.
  ///
  /// In pt, this message translates to:
  /// **'Código PIX copiado'**
  String get pixCodeCopied;

  /// No description provided for @pixCodeUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'Código indisponível. Tente novamente em instantes.'**
  String get pixCodeUnavailable;

  /// No description provided for @pixAlreadyPaid.
  ///
  /// In pt, this message translates to:
  /// **'Já paguei'**
  String get pixAlreadyPaid;

  /// No description provided for @pixPaymentConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Pagamento confirmado'**
  String get pixPaymentConfirmed;

  /// No description provided for @pixPaymentPendingHint.
  ///
  /// In pt, this message translates to:
  /// **'Ainda não confirmamos o pagamento. Se já pagou, aguarde alguns segundos e tente de novo.'**
  String get pixPaymentPendingHint;

  /// No description provided for @openStoreEmptyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não tem loja'**
  String get openStoreEmptyTitle;

  /// No description provided for @openStoreEmptyDescription.
  ///
  /// In pt, this message translates to:
  /// **'Crie sua loja no território para publicar itens e receber pagamentos.'**
  String get openStoreEmptyDescription;

  /// No description provided for @storePaymentsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Pagamentos'**
  String get storePaymentsTitle;

  /// No description provided for @storePaymentsEnabled.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar pagamentos'**
  String get storePaymentsEnabled;

  /// No description provided for @storePaymentsEnabledHint.
  ///
  /// In pt, this message translates to:
  /// **'Clientes podem pagar pedidos desta loja via PIX.'**
  String get storePaymentsEnabledHint;

  /// No description provided for @storePaymentsDisabledHint.
  ///
  /// In pt, this message translates to:
  /// **'Pagamentos desativados — ative para receber via PIX.'**
  String get storePaymentsDisabledHint;

  /// No description provided for @storePixKeyLabel.
  ///
  /// In pt, this message translates to:
  /// **'Chave PIX'**
  String get storePixKeyLabel;

  /// No description provided for @storePixKeyHint.
  ///
  /// In pt, this message translates to:
  /// **'A chave PIX da loja é configurada no gateway de pagamento do território. Aqui você só liga ou desliga a aceitação de pagamentos.'**
  String get storePixKeyHint;

  /// No description provided for @sellerBalanceTitle.
  ///
  /// In pt, this message translates to:
  /// **'Seu saldo'**
  String get sellerBalanceTitle;

  /// No description provided for @sellerBalanceHint.
  ///
  /// In pt, this message translates to:
  /// **'Valores do território após vendas confirmadas. O saque é processado pelo território.'**
  String get sellerBalanceHint;

  /// No description provided for @sellerBalanceLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar o saldo.'**
  String get sellerBalanceLoadError;

  /// No description provided for @sellerBalancePending.
  ///
  /// In pt, this message translates to:
  /// **'Pendente'**
  String get sellerBalancePending;

  /// No description provided for @sellerBalanceReady.
  ///
  /// In pt, this message translates to:
  /// **'Pronto para saque'**
  String get sellerBalanceReady;

  /// No description provided for @sellerBalancePaid.
  ///
  /// In pt, this message translates to:
  /// **'Já pago'**
  String get sellerBalancePaid;

  /// No description provided for @myProductsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Meus produtos'**
  String get myProductsTitle;

  /// No description provided for @myProductsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum produto publicado. Toque em Adicionar para criar o primeiro.'**
  String get myProductsEmpty;

  /// No description provided for @addProduct.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get addProduct;

  /// No description provided for @addProductTitle.
  ///
  /// In pt, this message translates to:
  /// **'Novo produto'**
  String get addProductTitle;

  /// No description provided for @editProductTitle.
  ///
  /// In pt, this message translates to:
  /// **'Editar produto'**
  String get editProductTitle;

  /// No description provided for @addProductDetailsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Detalhes'**
  String get addProductDetailsTitle;

  /// No description provided for @addProductDescriptionTitle.
  ///
  /// In pt, this message translates to:
  /// **'Descrição'**
  String get addProductDescriptionTitle;

  /// No description provided for @addProductPhotoDescriptionTitle.
  ///
  /// In pt, this message translates to:
  /// **'Foto e descrição'**
  String get addProductPhotoDescriptionTitle;

  /// No description provided for @addProductDescriptionHint.
  ///
  /// In pt, this message translates to:
  /// **'Conte o que é, como usar e condições do território.'**
  String get addProductDescriptionHint;

  /// No description provided for @addProductReviewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Revisão'**
  String get addProductReviewTitle;

  /// No description provided for @addProductPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar foto'**
  String get addProductPhoto;

  /// No description provided for @changeProductPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Trocar foto'**
  String get changeProductPhoto;

  /// No description provided for @removeProductPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Remover foto'**
  String get removeProductPhoto;

  /// No description provided for @addProductPhotoHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque para escolher uma foto da galeria'**
  String get addProductPhotoHint;

  /// No description provided for @addProductPhotoOptionalHint.
  ///
  /// In pt, this message translates to:
  /// **'Opcional — produtos com foto vendem melhor'**
  String get addProductPhotoOptionalHint;

  /// No description provided for @productPhotoLabel.
  ///
  /// In pt, this message translates to:
  /// **'Foto'**
  String get productPhotoLabel;

  /// No description provided for @productPhotoAttached.
  ///
  /// In pt, this message translates to:
  /// **'Anexada'**
  String get productPhotoAttached;

  /// No description provided for @productPhotoNone.
  ///
  /// In pt, this message translates to:
  /// **'Sem foto'**
  String get productPhotoNone;

  /// No description provided for @productTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Nome do produto'**
  String get productTitleLabel;

  /// No description provided for @productCategoryLabel.
  ///
  /// In pt, this message translates to:
  /// **'Categoria'**
  String get productCategoryLabel;

  /// No description provided for @productPricingType.
  ///
  /// In pt, this message translates to:
  /// **'Preço'**
  String get productPricingType;

  /// No description provided for @productPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Valor'**
  String get productPriceLabel;

  /// No description provided for @pricingFixed.
  ///
  /// In pt, this message translates to:
  /// **'Fixo'**
  String get pricingFixed;

  /// No description provided for @pricingNegotiable.
  ///
  /// In pt, this message translates to:
  /// **'Negociável'**
  String get pricingNegotiable;

  /// No description provided for @pricingFree.
  ///
  /// In pt, this message translates to:
  /// **'Gratuito'**
  String get pricingFree;

  /// No description provided for @publishProduct.
  ///
  /// In pt, this message translates to:
  /// **'Publicar'**
  String get publishProduct;

  /// No description provided for @productCreated.
  ///
  /// In pt, this message translates to:
  /// **'Produto publicado'**
  String get productCreated;

  /// No description provided for @productUpdated.
  ///
  /// In pt, this message translates to:
  /// **'Produto atualizado'**
  String get productUpdated;

  /// No description provided for @productArchived.
  ///
  /// In pt, this message translates to:
  /// **'Produto arquivado'**
  String get productArchived;

  /// No description provided for @archiveProduct.
  ///
  /// In pt, this message translates to:
  /// **'Arquivar produto'**
  String get archiveProduct;

  /// No description provided for @archiveProductConfirm.
  ///
  /// In pt, this message translates to:
  /// **'O produto deixa de aparecer no Mercado. Você pode criar outro depois.'**
  String get archiveProductConfirm;

  /// No description provided for @errorSaveProduct.
  ///
  /// In pt, this message translates to:
  /// **'Erro ao salvar produto.'**
  String get errorSaveProduct;

  /// No description provided for @errorUploadProductPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a foto. Tente de novo.'**
  String get errorUploadProductPhoto;

  /// No description provided for @comingSoonJourneyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Em breve'**
  String get comingSoonJourneyTitle;

  /// No description provided for @comingSoonVisionTitle.
  ///
  /// In pt, this message translates to:
  /// **'No horizonte do território'**
  String get comingSoonVisionTitle;

  /// No description provided for @comingSoonVisionMessage.
  ///
  /// In pt, this message translates to:
  /// **'{service} fará parte da vida local — estamos desenhando com calma.'**
  String comingSoonVisionMessage(String service);

  /// No description provided for @comingSoonNotifyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Acompanhe o progresso'**
  String get comingSoonNotifyTitle;

  /// No description provided for @comingSoonNotifyMessage.
  ///
  /// In pt, this message translates to:
  /// **'Quando estiver no ar, você encontra aqui no hub Serviços. Sem pressa, com cuidado coletivo.'**
  String get comingSoonNotifyMessage;

  /// No description provided for @comingSoonUnderstood.
  ///
  /// In pt, this message translates to:
  /// **'Entendi'**
  String get comingSoonUnderstood;

  /// No description provided for @topBarTerritoryLabel.
  ///
  /// In pt, this message translates to:
  /// **'Território'**
  String get topBarTerritoryLabel;

  /// No description provided for @feedFilterNotices.
  ///
  /// In pt, this message translates to:
  /// **'Avisos'**
  String get feedFilterNotices;

  /// No description provided for @feedFilterNeighborhood.
  ///
  /// In pt, this message translates to:
  /// **'Vizinhança'**
  String get feedFilterNeighborhood;

  /// No description provided for @feedPinnedByCouncil.
  ///
  /// In pt, this message translates to:
  /// **'Fixado pelo conselho'**
  String get feedPinnedByCouncil;

  /// No description provided for @feedSeenAll.
  ///
  /// In pt, this message translates to:
  /// **'Você viu tudo de {name}'**
  String feedSeenAll(String name);

  /// No description provided for @feedSeenAllWithMembers.
  ///
  /// In pt, this message translates to:
  /// **'Você viu tudo de {name} · {members} moradores'**
  String feedSeenAllWithMembers(String name, String members);

  /// No description provided for @territoryResidentsCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} moradores'**
  String territoryResidentsCount(String count);

  /// No description provided for @onboardingCoordsPrivate.
  ///
  /// In pt, this message translates to:
  /// **'{coords} · privada'**
  String onboardingCoordsPrivate(String coords);

  /// No description provided for @postActionLike.
  ///
  /// In pt, this message translates to:
  /// **'Curtir'**
  String get postActionLike;

  /// No description provided for @postActionComment.
  ///
  /// In pt, this message translates to:
  /// **'Comentar'**
  String get postActionComment;

  /// No description provided for @postActionShare.
  ///
  /// In pt, this message translates to:
  /// **'Compartilhar'**
  String get postActionShare;

  /// No description provided for @comingSoonFallbackService.
  ///
  /// In pt, this message translates to:
  /// **'Este serviço'**
  String get comingSoonFallbackService;

  /// No description provided for @assetsEmptyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum recurso cadastrado'**
  String get assetsEmptyTitle;

  /// No description provided for @connectionsEmptyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma conexão ainda'**
  String get connectionsEmptyTitle;

  /// No description provided for @chatKindChannel.
  ///
  /// In pt, this message translates to:
  /// **'Canal do território'**
  String get chatKindChannel;

  /// No description provided for @chatKindGroup.
  ///
  /// In pt, this message translates to:
  /// **'Grupo'**
  String get chatKindGroup;

  /// No description provided for @chatKindDirect.
  ///
  /// In pt, this message translates to:
  /// **'Conversa direta'**
  String get chatKindDirect;

  /// No description provided for @chatStatusArchived.
  ///
  /// In pt, this message translates to:
  /// **'Arquivada'**
  String get chatStatusArchived;

  /// No description provided for @happeningIn.
  ///
  /// In pt, this message translates to:
  /// **'Acontecendo em '**
  String get happeningIn;

  /// No description provided for @eventParticipate.
  ///
  /// In pt, this message translates to:
  /// **'Participar'**
  String get eventParticipate;

  /// No description provided for @eventGoing.
  ///
  /// In pt, this message translates to:
  /// **'{count} vão'**
  String eventGoing(String count);

  /// No description provided for @servicesHubTitle.
  ///
  /// In pt, this message translates to:
  /// **'Serviços do território'**
  String get servicesHubTitle;

  /// No description provided for @exploreMapTitle.
  ///
  /// In pt, this message translates to:
  /// **'Mapa do território'**
  String get exploreMapTitle;

  /// No description provided for @exploreMapSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Lugares, trilhas, nascentes e mirantes'**
  String get exploreMapSubtitle;

  /// No description provided for @exploreToolsOf.
  ///
  /// In pt, this message translates to:
  /// **'Ferramentas de {territory}'**
  String exploreToolsOf(String territory);

  /// No description provided for @exploreSwitchTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Trocar de território'**
  String get exploreSwitchTerritory;

  /// No description provided for @exploreSwitchHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque em um território para ver o feed da região ou trocar de comunidade.'**
  String get exploreSwitchHint;

  /// No description provided for @badgeNew.
  ///
  /// In pt, this message translates to:
  /// **'Novo'**
  String get badgeNew;

  /// No description provided for @postingIn.
  ///
  /// In pt, this message translates to:
  /// **'Publicando em '**
  String get postingIn;

  /// No description provided for @postMedia.
  ///
  /// In pt, this message translates to:
  /// **'Mídia'**
  String get postMedia;

  /// No description provided for @composerChoosePhotos.
  ///
  /// In pt, this message translates to:
  /// **'Escolher fotos'**
  String get composerChoosePhotos;

  /// No description provided for @composerMediaHint.
  ///
  /// In pt, this message translates to:
  /// **'Escolha até {max} fotos. A primeira é a capa e define o formato do post.'**
  String composerMediaHint(String max);

  /// No description provided for @composerReorderHint.
  ///
  /// In pt, this message translates to:
  /// **'Arraste para mudar a ordem. A primeira foto é a capa.'**
  String get composerReorderHint;

  /// No description provided for @composerAddMore.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get composerAddMore;

  /// No description provided for @composerAspect.
  ///
  /// In pt, this message translates to:
  /// **'Formato'**
  String get composerAspect;

  /// No description provided for @composerTooMany.
  ///
  /// In pt, this message translates to:
  /// **'Até {max} fotos por publicação: algumas ficaram de fora.'**
  String composerTooMany(String max);

  /// No description provided for @composerUnreadablePhotos.
  ///
  /// In pt, this message translates to:
  /// **'{count} foto(s) não abriram (formato não suportado, como HEIC). Escolha outras.'**
  String composerUnreadablePhotos(String count);

  /// No description provided for @composerUploading.
  ///
  /// In pt, this message translates to:
  /// **'Enviando fotos ({progress})…'**
  String composerUploading(String progress);

  /// No description provided for @caption.
  ///
  /// In pt, this message translates to:
  /// **'Legenda'**
  String get caption;

  /// No description provided for @captionHint.
  ///
  /// In pt, this message translates to:
  /// **'Escreva uma legenda…'**
  String get captionHint;

  /// No description provided for @informCaption.
  ///
  /// In pt, this message translates to:
  /// **'Escreva uma legenda'**
  String get informCaption;

  /// No description provided for @titleOptional.
  ///
  /// In pt, this message translates to:
  /// **'Título (opcional)'**
  String get titleOptional;

  /// No description provided for @titleOptionalHint.
  ///
  /// In pt, this message translates to:
  /// **'Se ficar vazio, usamos a primeira linha da legenda'**
  String get titleOptionalHint;

  /// No description provided for @postPhotoOf.
  ///
  /// In pt, this message translates to:
  /// **'Foto {position}'**
  String postPhotoOf(String position);

  /// No description provided for @composerRemovePhoto.
  ///
  /// In pt, this message translates to:
  /// **'Tirar foto'**
  String get composerRemovePhoto;

  /// No description provided for @composerCover.
  ///
  /// In pt, this message translates to:
  /// **'Capa'**
  String get composerCover;

  /// No description provided for @composerAspectSquare.
  ///
  /// In pt, this message translates to:
  /// **'Quadrado'**
  String get composerAspectSquare;

  /// No description provided for @composerAspectPortrait.
  ///
  /// In pt, this message translates to:
  /// **'Retrato'**
  String get composerAspectPortrait;

  /// No description provided for @composerAspectLandscape.
  ///
  /// In pt, this message translates to:
  /// **'Paisagem'**
  String get composerAspectLandscape;

  /// No description provided for @mediaPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Foto'**
  String get mediaPhoto;

  /// No description provided for @mediaCamera.
  ///
  /// In pt, this message translates to:
  /// **'Câmera'**
  String get mediaCamera;

  /// No description provided for @publishInTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Publicar no território'**
  String get publishInTerritory;

  /// No description provided for @removeImage.
  ///
  /// In pt, this message translates to:
  /// **'Remover imagem'**
  String get removeImage;

  /// No description provided for @servicesIntroPrefix.
  ///
  /// In pt, this message translates to:
  /// **'Tudo que a vida em '**
  String get servicesIntroPrefix;

  /// No description provided for @servicesIntroSuffix.
  ///
  /// In pt, this message translates to:
  /// **' precisa: economia, serviços, decisões e cuidado com o lugar.'**
  String get servicesIntroSuffix;

  /// No description provided for @myAccount.
  ///
  /// In pt, this message translates to:
  /// **'Minha conta'**
  String get myAccount;

  /// No description provided for @settings.
  ///
  /// In pt, this message translates to:
  /// **'Configurações'**
  String get settings;

  /// No description provided for @messages.
  ///
  /// In pt, this message translates to:
  /// **'Mensagens'**
  String get messages;

  /// No description provided for @residencyCta.
  ///
  /// In pt, this message translates to:
  /// **'Confirme sua residência para publicar alertas, votar e abrir sua loja.'**
  String get residencyCta;

  /// No description provided for @confirmResidency.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar residência'**
  String get confirmResidency;

  /// No description provided for @editInterests.
  ///
  /// In pt, this message translates to:
  /// **'Editar interesses'**
  String get editInterests;

  /// No description provided for @exploreTools.
  ///
  /// In pt, this message translates to:
  /// **'Ferramentas do território'**
  String get exploreTools;

  /// No description provided for @postingInYourTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Publicando no seu território'**
  String get postingInYourTerritory;

  /// No description provided for @errorPickImage.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível abrir a câmera ou a galeria. Confira as permissões do app.'**
  String get errorPickImage;

  /// No description provided for @commentsCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} comentários'**
  String commentsCount(String count);

  /// No description provided for @commentsOne.
  ///
  /// In pt, this message translates to:
  /// **'1 comentário'**
  String get commentsOne;

  /// No description provided for @saved.
  ///
  /// In pt, this message translates to:
  /// **'Salvos'**
  String get saved;

  /// No description provided for @savedTabPosts.
  ///
  /// In pt, this message translates to:
  /// **'Posts'**
  String get savedTabPosts;

  /// No description provided for @savedTabMarket.
  ///
  /// In pt, this message translates to:
  /// **'Mercado'**
  String get savedTabMarket;

  /// No description provided for @savedEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nada salvo ainda'**
  String get savedEmpty;

  /// No description provided for @savedEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque no marcador de um post para guardá-lo aqui.'**
  String get savedEmptyHint;

  /// No description provided for @savedMarketEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Toque no marcador de um produto do Mercado para guardar e ver depois.'**
  String get savedMarketEmpty;

  /// No description provided for @marketItemSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar'**
  String get marketItemSave;

  /// No description provided for @marketItemUnsave.
  ///
  /// In pt, this message translates to:
  /// **'Tirar dos salvos'**
  String get marketItemUnsave;

  /// No description provided for @marketItemSaved.
  ///
  /// In pt, this message translates to:
  /// **'Salvo. Está em Perfil › Salvos › Mercado.'**
  String get marketItemSaved;

  /// No description provided for @marketItemUnsaved.
  ///
  /// In pt, this message translates to:
  /// **'Tirado dos salvos.'**
  String get marketItemUnsaved;

  /// No description provided for @marketItemSaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar agora.'**
  String get marketItemSaveError;

  /// No description provided for @marketItemUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'Indisponível agora'**
  String get marketItemUnavailable;

  /// No description provided for @productOtherTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Este produto é de outro território. Para comprar, troque para o território dele em Explorar.'**
  String get productOtherTerritory;

  /// No description provided for @savedRemove.
  ///
  /// In pt, this message translates to:
  /// **'Remover dos salvos'**
  String get savedRemove;

  /// No description provided for @settingsAccount.
  ///
  /// In pt, this message translates to:
  /// **'Conta'**
  String get settingsAccount;

  /// No description provided for @settingsPreferences.
  ///
  /// In pt, this message translates to:
  /// **'Preferências'**
  String get settingsPreferences;

  /// No description provided for @themeDark.
  ///
  /// In pt, this message translates to:
  /// **'Escuro'**
  String get themeDark;

  /// No description provided for @themeLight.
  ///
  /// In pt, this message translates to:
  /// **'Claro'**
  String get themeLight;

  /// No description provided for @themeSystem.
  ///
  /// In pt, this message translates to:
  /// **'Sistema'**
  String get themeSystem;

  /// No description provided for @chatEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Diga olá para começar a conversa.'**
  String get chatEmpty;

  /// No description provided for @mapPointsCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} pontos'**
  String mapPointsCount(String count);

  /// No description provided for @mapPointsOne.
  ///
  /// In pt, this message translates to:
  /// **'1 ponto'**
  String get mapPointsOne;

  /// No description provided for @mapLegendPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Lugares'**
  String get mapLegendPlaces;

  /// No description provided for @mapLegendWater.
  ///
  /// In pt, this message translates to:
  /// **'Água'**
  String get mapLegendWater;

  /// No description provided for @mapLegendEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get mapLegendEvents;

  /// No description provided for @mapLegendAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get mapLegendAlerts;

  /// No description provided for @mapLegendPosts.
  ///
  /// In pt, this message translates to:
  /// **'Posts'**
  String get mapLegendPosts;

  /// No description provided for @mapLocate.
  ///
  /// In pt, this message translates to:
  /// **'Minha localização'**
  String get mapLocate;

  /// No description provided for @mapPointsUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'Pontos indisponíveis'**
  String get mapPointsUnavailable;

  /// No description provided for @votingEndsOn.
  ///
  /// In pt, this message translates to:
  /// **'encerra em {date}'**
  String votingEndsOn(String date);

  /// No description provided for @votingEnded.
  ///
  /// In pt, this message translates to:
  /// **'encerrada'**
  String get votingEnded;

  /// No description provided for @chooseOption.
  ///
  /// In pt, this message translates to:
  /// **'Escolha uma opção'**
  String get chooseOption;

  /// No description provided for @confirmVote.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar voto'**
  String get confirmVote;

  /// No description provided for @residentsOnlyVoteNotice.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores votam nas votações de moradores. Confirme residência para participar.'**
  String get residentsOnlyVoteNotice;

  /// No description provided for @votesCountLabel.
  ///
  /// In pt, this message translates to:
  /// **'{count} votos'**
  String votesCountLabel(String count);

  /// No description provided for @oneVoteLabel.
  ///
  /// In pt, this message translates to:
  /// **'1 voto'**
  String get oneVoteLabel;

  /// No description provided for @votingWinner.
  ///
  /// In pt, this message translates to:
  /// **'vencedora'**
  String get votingWinner;

  /// No description provided for @openStoreTitle.
  ///
  /// In pt, this message translates to:
  /// **'Abra sua loja'**
  String get openStoreTitle;

  /// No description provided for @openStoreLead.
  ///
  /// In pt, this message translates to:
  /// **'Venda produtos e serviços direto para a sua comunidade, com pagamento via PIX.'**
  String get openStoreLead;

  /// No description provided for @storeBenefitListTitle.
  ///
  /// In pt, this message translates to:
  /// **'Anuncie produtos e serviços'**
  String get storeBenefitListTitle;

  /// No description provided for @storeBenefitListBody.
  ///
  /// In pt, this message translates to:
  /// **'Comida, artesanato, passeios, aulas.'**
  String get storeBenefitListBody;

  /// No description provided for @storeBenefitPixTitle.
  ///
  /// In pt, this message translates to:
  /// **'Receba via PIX'**
  String get storeBenefitPixTitle;

  /// No description provided for @storeBenefitPixBody.
  ///
  /// In pt, this message translates to:
  /// **'O pagamento acontece no próprio app.'**
  String get storeBenefitPixBody;

  /// No description provided for @storeBenefitLocalTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confiança local'**
  String get storeBenefitLocalTitle;

  /// No description provided for @storeBenefitLocalBody.
  ///
  /// In pt, this message translates to:
  /// **'Compradores e vendedores do mesmo território.'**
  String get storeBenefitLocalBody;

  /// No description provided for @storeBenefitNoFeeTitle.
  ///
  /// In pt, this message translates to:
  /// **'Sem mensalidade'**
  String get storeBenefitNoFeeTitle;

  /// No description provided for @storeBenefitNoFeeBody.
  ///
  /// In pt, this message translates to:
  /// **'Você só paga uma taxa quando vende pelo app.'**
  String get storeBenefitNoFeeBody;

  /// No description provided for @storeFeeTitle.
  ///
  /// In pt, this message translates to:
  /// **'Taxa do Mercado'**
  String get storeFeeTitle;

  /// No description provided for @storeFeeDetailNoRate.
  ///
  /// In pt, this message translates to:
  /// **'Sem mensalidade: taxa só sobre venda confirmada pelo app, descontada no repasse.'**
  String get storeFeeDetailNoRate;

  /// No description provided for @storeFeeSplit.
  ///
  /// In pt, this message translates to:
  /// **'Da taxa, {fund}% vai para o fundo do território, {implementer}% para quem implanta a Arah aqui e {platform}% para a plataforma.'**
  String storeFeeSplit(String fund, String implementer, String platform);

  /// No description provided for @storeFeeOffApp.
  ///
  /// In pt, this message translates to:
  /// **'Venda combinada pelo chat e paga por fora não tem taxa.'**
  String get storeFeeOffApp;

  /// No description provided for @feeItemProducts.
  ///
  /// In pt, this message translates to:
  /// **'Produtos'**
  String get feeItemProducts;

  /// No description provided for @feeItemServices.
  ///
  /// In pt, this message translates to:
  /// **'Serviços'**
  String get feeItemServices;

  /// No description provided for @feePerUnit.
  ///
  /// In pt, this message translates to:
  /// **'{amount} por unidade'**
  String feePerUnit(String amount);

  /// No description provided for @storeFeeDetailList.
  ///
  /// In pt, this message translates to:
  /// **'Sem mensalidade. Taxa só sobre venda confirmada pelo app, descontada no repasse: {list}.'**
  String storeFeeDetailList(String list);

  /// No description provided for @territoryFeesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Taxa e divisão'**
  String get territoryFeesTitle;

  /// No description provided for @territoryFeesLead.
  ///
  /// In pt, this message translates to:
  /// **'Quanto a Arah fica de cada venda confirmada pelo app neste território e para onde vai. A taxa nova vale para pedidos feitos depois de salvar; a divisão nova vale para pagamentos a partir de agora (pedidos já pagos ficam com a divisão da época).'**
  String get territoryFeesLead;

  /// No description provided for @territoryFeesRatesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Taxa por venda'**
  String get territoryFeesRatesTitle;

  /// No description provided for @territoryFeesProductPercent.
  ///
  /// In pt, this message translates to:
  /// **'Produtos (%)'**
  String get territoryFeesProductPercent;

  /// No description provided for @territoryFeesServicePercent.
  ///
  /// In pt, this message translates to:
  /// **'Serviços (%)'**
  String get territoryFeesServicePercent;

  /// No description provided for @territoryFeesSplitTitle.
  ///
  /// In pt, this message translates to:
  /// **'Divisão da taxa'**
  String get territoryFeesSplitTitle;

  /// No description provided for @territoryFeesImplementer.
  ///
  /// In pt, this message translates to:
  /// **'Implementador local (%)'**
  String get territoryFeesImplementer;

  /// No description provided for @territoryFeesFund.
  ///
  /// In pt, this message translates to:
  /// **'Fundo do território (%)'**
  String get territoryFeesFund;

  /// No description provided for @territoryFeesPlatform.
  ///
  /// In pt, this message translates to:
  /// **'Plataforma (%)'**
  String get territoryFeesPlatform;

  /// No description provided for @territoryFeesSum.
  ///
  /// In pt, this message translates to:
  /// **'Soma: {total}% (precisa dar 100%)'**
  String territoryFeesSum(String total);

  /// No description provided for @territoryFeesFloor.
  ///
  /// In pt, this message translates to:
  /// **'A parte da plataforma não pode ficar abaixo de {min}%.'**
  String territoryFeesFloor(String min);

  /// No description provided for @territoryFeesSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar'**
  String get territoryFeesSave;

  /// No description provided for @territoryFeesSaved.
  ///
  /// In pt, this message translates to:
  /// **'Salvo. A taxa vale para pedidos novos e a divisão para pagamentos a partir de agora.'**
  String get territoryFeesSaved;

  /// No description provided for @territoryFeesSaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar.'**
  String get territoryFeesSaveError;

  /// No description provided for @territoryFeesLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar a taxa.'**
  String get territoryFeesLoadError;

  /// No description provided for @territoryFeesReadOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria eleita muda a taxa e a divisão.'**
  String get territoryFeesReadOnly;

  /// No description provided for @saleFeeLine.
  ///
  /// In pt, this message translates to:
  /// **'{status} · taxa {fee}'**
  String saleFeeLine(String status, String fee);

  /// No description provided for @storeFeeDetail.
  ///
  /// In pt, this message translates to:
  /// **'Sem mensalidade: {percent}% de cada venda confirmada pelo app, descontado no repasse.'**
  String storeFeeDetail(String percent);

  /// No description provided for @openMyStore.
  ///
  /// In pt, this message translates to:
  /// **'Abrir minha loja'**
  String get openMyStore;

  /// No description provided for @osStartTitle.
  ///
  /// In pt, this message translates to:
  /// **'Por onde começar?'**
  String get osStartTitle;

  /// No description provided for @osStartEligibility.
  ///
  /// In pt, this message translates to:
  /// **'Para abrir uma loja você precisa ser morador confirmado do território.'**
  String get osStartEligibility;

  /// No description provided for @osFromScratch.
  ///
  /// In pt, this message translates to:
  /// **'Começar do zero'**
  String get osFromScratch;

  /// No description provided for @osFromScratchBody.
  ///
  /// In pt, this message translates to:
  /// **'Você preenche o nome e os contatos.'**
  String get osFromScratchBody;

  /// No description provided for @osFromMap.
  ///
  /// In pt, this message translates to:
  /// **'Meu comércio já está no mapa'**
  String get osFromMap;

  /// No description provided for @osFromMapBody.
  ///
  /// In pt, this message translates to:
  /// **'Escolha o lugar: nome e contatos vêm preenchidos e a curadoria confirma que é seu.'**
  String get osFromMapBody;

  /// No description provided for @osSearchPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Buscar lugar pelo nome'**
  String get osSearchPlaces;

  /// No description provided for @osNoPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum lugar com esse nome no mapa.'**
  String get osNoPlaces;

  /// No description provided for @osPlacesError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar os lugares do mapa.'**
  String get osPlacesError;

  /// No description provided for @osDetailsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Sua loja'**
  String get osDetailsTitle;

  /// No description provided for @osWhatsapp.
  ///
  /// In pt, this message translates to:
  /// **'WhatsApp'**
  String get osWhatsapp;

  /// No description provided for @osPhone.
  ///
  /// In pt, this message translates to:
  /// **'Telefone'**
  String get osPhone;

  /// No description provided for @osInstagram.
  ///
  /// In pt, this message translates to:
  /// **'Instagram'**
  String get osInstagram;

  /// No description provided for @osReceiveTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como você quer receber?'**
  String get osReceiveTitle;

  /// No description provided for @osReceiveChat.
  ///
  /// In pt, this message translates to:
  /// **'Combinar pelo chat'**
  String get osReceiveChat;

  /// No description provided for @osReceiveChatBody.
  ///
  /// In pt, this message translates to:
  /// **'Quem compra fala com você e paga por fora. Sem taxa e sem cadastro.'**
  String get osReceiveChatBody;

  /// No description provided for @osReceiveApp.
  ///
  /// In pt, this message translates to:
  /// **'Receber pelo app'**
  String get osReceiveApp;

  /// No description provided for @osReceiveAppBody.
  ///
  /// In pt, this message translates to:
  /// **'Pix pelo app, com comprovante e repasse. Pede dados fiscais e conta de recebimento; sem mensalidade.'**
  String get osReceiveAppBody;

  /// No description provided for @osReviewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Tudo certo?'**
  String get osReviewTitle;

  /// No description provided for @osReviewPlace.
  ///
  /// In pt, this message translates to:
  /// **'Lugar no mapa: {name} (a curadoria confirma)'**
  String osReviewPlace(String name);

  /// No description provided for @osDoneTitle.
  ///
  /// In pt, this message translates to:
  /// **'Sua loja está no ar!'**
  String get osDoneTitle;

  /// No description provided for @osDoneBody.
  ///
  /// In pt, this message translates to:
  /// **'Ela já aparece no Mercado do território.'**
  String get osDoneBody;

  /// No description provided for @osDoneClaim.
  ///
  /// In pt, this message translates to:
  /// **'Pedimos à curadoria para confirmar que {name} é seu.'**
  String osDoneClaim(String name);

  /// No description provided for @osDoneClaimFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para pedir o lugar agora. Você pode pedir de novo em Minha loja.'**
  String get osDoneClaimFailed;

  /// No description provided for @osFirstProduct.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar primeiro produto'**
  String get osFirstProduct;

  /// No description provided for @osSetupReceiving.
  ///
  /// In pt, this message translates to:
  /// **'Configurar recebimento'**
  String get osSetupReceiving;

  /// No description provided for @osLater.
  ///
  /// In pt, this message translates to:
  /// **'Agora não'**
  String get osLater;

  /// No description provided for @placeClaimRowTitle.
  ///
  /// In pt, this message translates to:
  /// **'Lugar no mapa'**
  String get placeClaimRowTitle;

  /// No description provided for @placeClaimPendingDetail.
  ///
  /// In pt, this message translates to:
  /// **'{name}: esperando a curadoria'**
  String placeClaimPendingDetail(String name);

  /// No description provided for @placeClaimApprovedDetail.
  ///
  /// In pt, this message translates to:
  /// **'{name}: confirmado'**
  String placeClaimApprovedDetail(String name);

  /// No description provided for @placeClaimRejectedDetail.
  ///
  /// In pt, this message translates to:
  /// **'{name}: não confirmado'**
  String placeClaimRejectedDetail(String name);

  /// No description provided for @placeClaimNoneDetail.
  ///
  /// In pt, this message translates to:
  /// **'Ligue sua loja a um lugar do mapa'**
  String get placeClaimNoneDetail;

  /// No description provided for @placeClaimsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Lojas no mapa'**
  String get placeClaimsTitle;

  /// No description provided for @placeClaimsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum pedido esperando.'**
  String get placeClaimsEmpty;

  /// No description provided for @placeClaimsLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar os pedidos.'**
  String get placeClaimsLoadError;

  /// No description provided for @placeClaimApprove.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar'**
  String get placeClaimApprove;

  /// No description provided for @placeClaimReject.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get placeClaimReject;

  /// No description provided for @placeClaimLine.
  ///
  /// In pt, this message translates to:
  /// **'{store} · pedido de {person}'**
  String placeClaimLine(String store, String person);

  /// No description provided for @placeClaimDecided.
  ///
  /// In pt, this message translates to:
  /// **'Pedido decidido.'**
  String get placeClaimDecided;

  /// No description provided for @placeClaimDecideError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível decidir agora.'**
  String get placeClaimDecideError;

  /// No description provided for @placeClaimTaken.
  ///
  /// In pt, this message translates to:
  /// **'Este lugar já tem uma loja confirmada.'**
  String get placeClaimTaken;

  /// No description provided for @placeClaimNeedsStore.
  ///
  /// In pt, this message translates to:
  /// **'Abra sua loja antes de pedir o lugar.'**
  String get placeClaimNeedsStore;

  /// No description provided for @placeStoreOnArah.
  ///
  /// In pt, this message translates to:
  /// **'Loja na Arah: {name}'**
  String placeStoreOnArah(String name);

  /// No description provided for @placeStoreSeeMarket.
  ///
  /// In pt, this message translates to:
  /// **'Ver no Mercado'**
  String get placeStoreSeeMarket;

  /// No description provided for @placeIsYours.
  ///
  /// In pt, this message translates to:
  /// **'É o seu comércio? Abra sua loja aqui'**
  String get placeIsYours;

  /// No description provided for @marketDemoCreate.
  ///
  /// In pt, this message translates to:
  /// **'Criar dados de demonstração'**
  String get marketDemoCreate;

  /// No description provided for @marketDemoCreated.
  ///
  /// In pt, this message translates to:
  /// **'Dados de demonstração criados: {stores} lojas fictícias, um evento e uma votação.'**
  String marketDemoCreated(String stores);

  /// No description provided for @marketDemoAlready.
  ///
  /// In pt, this message translates to:
  /// **'Os dados de demonstração já estavam aqui.'**
  String get marketDemoAlready;

  /// No description provided for @marketDemoError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível criar os dados de demonstração.'**
  String get marketDemoError;

  /// No description provided for @storeActiveIn.
  ///
  /// In pt, this message translates to:
  /// **'Loja ativa em {territory}'**
  String storeActiveIn(String territory);

  /// No description provided for @storeDetailsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Dados da loja'**
  String get storeDetailsTitle;

  /// No description provided for @curatorOf.
  ///
  /// In pt, this message translates to:
  /// **'Você é curador de {territory}'**
  String curatorOf(String territory);

  /// No description provided for @curatorLead.
  ///
  /// In pt, this message translates to:
  /// **'Cuide do feed, do mapa e da comunidade.'**
  String get curatorLead;

  /// No description provided for @provisionalCuratorNote.
  ///
  /// In pt, this message translates to:
  /// **'Curadoria provisória: até a eleição de curadoria, decisões sobre moradores, moderação, créditos, taxas e equipe financeira ficam com a administração do Arah. Você já pode ligar recursos, validar lugares e alertas e convidar vizinhos.'**
  String get provisionalCuratorNote;

  /// No description provided for @curationQueueTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fila de curadoria'**
  String get curationQueueTitle;

  /// No description provided for @curationStatResidents.
  ///
  /// In pt, this message translates to:
  /// **'Moradores'**
  String get curationStatResidents;

  /// No description provided for @curationStatPending.
  ///
  /// In pt, this message translates to:
  /// **'Na curadoria'**
  String get curationStatPending;

  /// No description provided for @curationStatDecided.
  ///
  /// In pt, this message translates to:
  /// **'Decididos'**
  String get curationStatDecided;

  /// No description provided for @curationQueueEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Fila de curadoria zerada. Bom trabalho!'**
  String get curationQueueEmpty;

  /// No description provided for @curationVotingsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Votações do território'**
  String get curationVotingsTitle;

  /// No description provided for @curationOpenVoting.
  ///
  /// In pt, this message translates to:
  /// **'Abrir nova votação'**
  String get curationOpenVoting;

  /// No description provided for @curationOpenVotingHint.
  ///
  /// In pt, this message translates to:
  /// **'Conselho, representantes, consultas'**
  String get curationOpenVotingHint;

  /// No description provided for @moderationStatusDone.
  ///
  /// In pt, this message translates to:
  /// **'Concluído'**
  String get moderationStatusDone;

  /// No description provided for @moderationStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelado'**
  String get moderationStatusCancelled;

  /// No description provided for @moderationStatusAuto.
  ///
  /// In pt, this message translates to:
  /// **'Automático'**
  String get moderationStatusAuto;

  /// No description provided for @addToCartAction.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar à sacola'**
  String get addToCartAction;

  /// No description provided for @marketNotice.
  ///
  /// In pt, this message translates to:
  /// **'Economia local do território: compre de quem mora aqui.'**
  String get marketNotice;

  /// No description provided for @marketDisabledTitle.
  ///
  /// In pt, this message translates to:
  /// **'O Mercado ainda não está ativo aqui'**
  String get marketDisabledTitle;

  /// No description provided for @marketDisabledTitleIn.
  ///
  /// In pt, this message translates to:
  /// **'O Mercado ainda não está ativo em {name}'**
  String marketDisabledTitleIn(String name);

  /// No description provided for @marketDisabledBody.
  ///
  /// In pt, this message translates to:
  /// **'Quem cuida do território liga o Mercado nas funções do território. Quando estiver ligado, as lojas de quem mora aqui aparecem nesta tela.'**
  String get marketDisabledBody;

  /// No description provided for @marketDisabledAction.
  ///
  /// In pt, this message translates to:
  /// **'Ver funções do território'**
  String get marketDisabledAction;

  /// No description provided for @subscriptionsLead.
  ///
  /// In pt, this message translates to:
  /// **'Apoio recorrente que mantém a infraestrutura comunitária viva e independente.'**
  String get subscriptionsLead;

  /// No description provided for @supportTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Apoiar o território'**
  String get supportTerritory;

  /// No description provided for @currentPlan.
  ///
  /// In pt, this message translates to:
  /// **'Plano atual'**
  String get currentPlan;

  /// No description provided for @choosePlan.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um plano'**
  String get choosePlan;

  /// No description provided for @noPlans.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum plano disponível no momento.'**
  String get noPlans;

  /// No description provided for @settingsPrivacySafety.
  ///
  /// In pt, this message translates to:
  /// **'Privacidade e segurança'**
  String get settingsPrivacySafety;

  /// No description provided for @settingsAbout.
  ///
  /// In pt, this message translates to:
  /// **'Sobre e termos'**
  String get settingsAbout;

  /// No description provided for @termsOfUse.
  ///
  /// In pt, this message translates to:
  /// **'Termos de uso'**
  String get termsOfUse;

  /// No description provided for @privacyPolicy.
  ///
  /// In pt, this message translates to:
  /// **'Política de privacidade'**
  String get privacyPolicy;

  /// No description provided for @policyVersionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Versão {version} · vigente desde {date}'**
  String policyVersionLabel(String version, String date);

  /// No description provided for @policyUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum documento vigente publicado por enquanto.'**
  String get policyUnavailable;

  /// No description provided for @policyLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar o documento.'**
  String get policyLoadError;


  /// No description provided for @policyGateTitle.
  ///
  /// In pt, this message translates to:
  /// **'Antes de continuar'**
  String get policyGateTitle;

  /// No description provided for @policyGateIntro.
  ///
  /// In pt, this message translates to:
  /// **'Atualizamos os documentos abaixo. Para seguir usando o Arah, leia e aceite.'**
  String get policyGateIntro;

  /// No description provided for @policyGateRead.
  ///
  /// In pt, this message translates to:
  /// **'Ler'**
  String get policyGateRead;

  /// No description provided for @policyGateAccept.
  ///
  /// In pt, this message translates to:
  /// **'Li e aceito'**
  String get policyGateAccept;

  /// No description provided for @policyGateAcceptError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível registrar o aceite. Tente de novo.'**
  String get policyGateAcceptError;

  /// No description provided for @exportMyData.
  ///
  /// In pt, this message translates to:
  /// **'Exportar meus dados'**
  String get exportMyData;

  /// No description provided for @exportMyDataHint.
  ///
  /// In pt, this message translates to:
  /// **'Uma cópia de tudo que o Arah guarda sobre você (LGPD).'**
  String get exportMyDataHint;

  /// No description provided for @exportReadyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Seus dados estão prontos'**
  String get exportReadyTitle;

  /// No description provided for @exportReadyBody.
  ///
  /// In pt, this message translates to:
  /// **'{size} em JSON, com: {sections}.'**
  String exportReadyBody(String size, String sections);

  /// No description provided for @exportCopy.
  ///
  /// In pt, this message translates to:
  /// **'Copiar JSON'**
  String get exportCopy;

  /// No description provided for @exportCopied.
  ///
  /// In pt, this message translates to:
  /// **'Dados copiados para a área de transferência.'**
  String get exportCopied;

  /// No description provided for @exportError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível exportar seus dados agora.'**
  String get exportError;

  /// No description provided for @deleteAccount.
  ///
  /// In pt, this message translates to:
  /// **'Excluir conta'**
  String get deleteAccount;

  /// No description provided for @deleteAccountTitle.
  ///
  /// In pt, this message translates to:
  /// **'Excluir sua conta?'**
  String get deleteAccountTitle;

  /// No description provided for @deleteAccountBody.
  ///
  /// In pt, this message translates to:
  /// **'Seus dados pessoais serão anonimizados e você sairá de todos os territórios. Isso não pode ser desfeito.'**
  String get deleteAccountBody;

  /// No description provided for @deleteAccountConfirmHint.
  ///
  /// In pt, this message translates to:
  /// **'Digite EXCLUIR para confirmar'**
  String get deleteAccountConfirmHint;

  /// No description provided for @deleteAccountConfirmWord.
  ///
  /// In pt, this message translates to:
  /// **'EXCLUIR'**
  String get deleteAccountConfirmWord;

  /// No description provided for @deleteAccountDone.
  ///
  /// In pt, this message translates to:
  /// **'Conta excluída. Até logo.'**
  String get deleteAccountDone;

  /// No description provided for @deleteAccountError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível excluir a conta agora.'**
  String get deleteAccountError;

  /// No description provided for @blockedAccounts.
  ///
  /// In pt, this message translates to:
  /// **'Contas bloqueadas'**
  String get blockedAccounts;

  /// No description provided for @blockedAccountsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Você não bloqueou ninguém.'**
  String get blockedAccountsEmpty;

  /// No description provided for @unblock.
  ///
  /// In pt, this message translates to:
  /// **'Desbloquear'**
  String get unblock;

  /// No description provided for @unblockedUser.
  ///
  /// In pt, this message translates to:
  /// **'{name} foi desbloqueado.'**
  String unblockedUser(String name);

  /// No description provided for @reportPost.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar post'**
  String get reportPost;

  /// No description provided for @reportUser.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar {name}'**
  String reportUser(String name);

  /// No description provided for @blockUser.
  ///
  /// In pt, this message translates to:
  /// **'Bloquear {name}'**
  String blockUser(String name);

  /// No description provided for @blockUserTitle.
  ///
  /// In pt, this message translates to:
  /// **'Bloquear {name}?'**
  String blockUserTitle(String name);

  /// No description provided for @blockUserBody.
  ///
  /// In pt, this message translates to:
  /// **'Você deixa de ver os posts e mensagens dessa pessoa, e ela não é avisada. Dá para desbloquear em Configurações.'**
  String get blockUserBody;

  /// No description provided for @block.
  ///
  /// In pt, this message translates to:
  /// **'Bloquear'**
  String get block;

  /// No description provided for @blockedUser.
  ///
  /// In pt, this message translates to:
  /// **'{name} foi bloqueado.'**
  String blockedUser(String name);

  /// No description provided for @blockError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível bloquear agora.'**
  String get blockError;

  /// No description provided for @reportTitle.
  ///
  /// In pt, this message translates to:
  /// **'Por que você está denunciando?'**
  String get reportTitle;

  /// No description provided for @reportSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'A denúncia é anônima e vai para a curadoria do território.'**
  String get reportSubtitle;

  /// No description provided for @reportReasonSpam.
  ///
  /// In pt, this message translates to:
  /// **'Spam ou golpe'**
  String get reportReasonSpam;

  /// No description provided for @reportReasonHarassment.
  ///
  /// In pt, this message translates to:
  /// **'Assédio ou ofensa'**
  String get reportReasonHarassment;

  /// No description provided for @reportReasonHate.
  ///
  /// In pt, this message translates to:
  /// **'Discurso de ódio'**
  String get reportReasonHate;

  /// No description provided for @reportReasonMisinformation.
  ///
  /// In pt, this message translates to:
  /// **'Informação falsa'**
  String get reportReasonMisinformation;

  /// No description provided for @reportReasonInappropriate.
  ///
  /// In pt, this message translates to:
  /// **'Conteúdo impróprio'**
  String get reportReasonInappropriate;

  /// No description provided for @reportReasonOther.
  ///
  /// In pt, this message translates to:
  /// **'Outro motivo'**
  String get reportReasonOther;

  /// No description provided for @reportDetailsHint.
  ///
  /// In pt, this message translates to:
  /// **'Conte mais (opcional)'**
  String get reportDetailsHint;

  /// No description provided for @reportSubmit.
  ///
  /// In pt, this message translates to:
  /// **'Enviar denúncia'**
  String get reportSubmit;

  /// No description provided for @reportSent.
  ///
  /// In pt, this message translates to:
  /// **'Denúncia enviada. Obrigado por cuidar do território.'**
  String get reportSent;

  /// No description provided for @reportAlreadySent.
  ///
  /// In pt, this message translates to:
  /// **'Você já tinha denunciado isso; seguimos acompanhando.'**
  String get reportAlreadySent;

  /// No description provided for @reportError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a denúncia.'**
  String get reportError;

  /// No description provided for @someone.
  ///
  /// In pt, this message translates to:
  /// **'esta pessoa'**
  String get someone;

  /// No description provided for @moreActions.
  ///
  /// In pt, this message translates to:
  /// **'Mais ações'**
  String get moreActions;

  /// No description provided for @unblockError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível desbloquear agora.'**
  String get unblockError;

  /// No description provided for @exportCopyError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível copiar. Tente de novo.'**
  String get exportCopyError;

  /// No description provided for @markAllRead.
  ///
  /// In pt, this message translates to:
  /// **'Marcar todas como lidas'**
  String get markAllRead;

  /// No description provided for @markAllReadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível marcar como lidas agora.'**
  String get markAllReadError;

  /// No description provided for @changePhoto.
  ///
  /// In pt, this message translates to:
  /// **'Trocar foto'**
  String get changePhoto;

  /// No description provided for @photoPickError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível abrir a foto.'**
  String get photoPickError;

  /// No description provided for @profileUpdateError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar o perfil agora.'**
  String get profileUpdateError;

  /// No description provided for @appLanguage.
  ///
  /// In pt, this message translates to:
  /// **'Idioma'**
  String get appLanguage;

  /// No description provided for @connectionPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Privacidade das conexões'**
  String get connectionPrivacy;

  /// No description provided for @privacyWhoCanAddMe.
  ///
  /// In pt, this message translates to:
  /// **'Quem pode me adicionar'**
  String get privacyWhoCanAddMe;

  /// No description provided for @privacyAddAnyone.
  ///
  /// In pt, this message translates to:
  /// **'Qualquer pessoa'**
  String get privacyAddAnyone;

  /// No description provided for @privacyAddResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores'**
  String get privacyAddResidents;

  /// No description provided for @privacyAddConnections.
  ///
  /// In pt, this message translates to:
  /// **'Só amigos de amigos'**
  String get privacyAddConnections;

  /// No description provided for @privacyAddNobody.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém'**
  String get privacyAddNobody;

  /// No description provided for @privacyWhoCanSee.
  ///
  /// In pt, this message translates to:
  /// **'Quem vê minhas conexões'**
  String get privacyWhoCanSee;

  /// No description provided for @privacySeeOnlyMe.
  ///
  /// In pt, this message translates to:
  /// **'Só eu'**
  String get privacySeeOnlyMe;

  /// No description provided for @privacySeeConnections.
  ///
  /// In pt, this message translates to:
  /// **'Minhas conexões'**
  String get privacySeeConnections;

  /// No description provided for @privacySeeTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Quem é do território'**
  String get privacySeeTerritory;

  /// No description provided for @privacySeeEveryone.
  ///
  /// In pt, this message translates to:
  /// **'Todo mundo'**
  String get privacySeeEveryone;

  /// No description provided for @privacyShowInProfile.
  ///
  /// In pt, this message translates to:
  /// **'Mostrar conexões no meu perfil'**
  String get privacyShowInProfile;

  /// No description provided for @privacySaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar a privacidade agora.'**
  String get privacySaveError;

  /// No description provided for @eventCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar evento'**
  String get eventCancel;

  /// No description provided for @eventCancelTitle.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar este evento?'**
  String get eventCancelTitle;

  /// No description provided for @eventCancelBody.
  ///
  /// In pt, this message translates to:
  /// **'Quem marcou interesse ou presença vê o evento como cancelado. Isso não pode ser desfeito.'**
  String get eventCancelBody;

  /// No description provided for @eventCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Evento cancelado.'**
  String get eventCancelled;

  /// No description provided for @eventIsCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Este evento foi cancelado.'**
  String get eventIsCancelled;

  /// No description provided for @eventOrganizedBy.
  ///
  /// In pt, this message translates to:
  /// **'Organizado por {name}'**
  String eventOrganizedBy(String name);

  /// No description provided for @eventWhoIsGoing.
  ///
  /// In pt, this message translates to:
  /// **'Quem vai'**
  String get eventWhoIsGoing;

  /// No description provided for @eventCounts.
  ///
  /// In pt, this message translates to:
  /// **'{confirmed} confirmados · {interested} com interesse'**
  String eventCounts(String confirmed, String interested);

  /// No description provided for @eventWithdraw.
  ///
  /// In pt, this message translates to:
  /// **'Desistir'**
  String get eventWithdraw;

  /// No description provided for @eventParticipantsError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar quem vai.'**
  String get eventParticipantsError;

  /// No description provided for @eventNoParticipants.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém confirmou ainda.'**
  String get eventNoParticipants;

  /// No description provided for @eventGoingLabel.
  ///
  /// In pt, this message translates to:
  /// **'vai'**
  String get eventGoingLabel;

  /// No description provided for @eventInterestedLabel.
  ///
  /// In pt, this message translates to:
  /// **'interesse'**
  String get eventInterestedLabel;

  /// No description provided for @eventCancelledChip.
  ///
  /// In pt, this message translates to:
  /// **'Cancelado'**
  String get eventCancelledChip;

  /// No description provided for @membershipVisitorHint.
  ///
  /// In pt, this message translates to:
  /// **'Visitante vê o que é público. Morador participa de tudo que é do território.'**
  String get membershipVisitorHint;

  /// No description provided for @residencyNotVerified.
  ///
  /// In pt, this message translates to:
  /// **'Residência ainda não verificada.'**
  String get residencyNotVerified;

  /// No description provided for @residencyVerifiedLocation.
  ///
  /// In pt, this message translates to:
  /// **'Residência verificada pela localização.'**
  String get residencyVerifiedLocation;

  /// No description provided for @residencyVerifiedLocationOn.
  ///
  /// In pt, this message translates to:
  /// **'Residência verificada pela localização em {date}.'**
  String residencyVerifiedLocationOn(String date);

  /// No description provided for @residencyVerifiedDocument.
  ///
  /// In pt, this message translates to:
  /// **'Residência verificada por comprovante.'**
  String get residencyVerifiedDocument;

  /// No description provided for @residencyVerifiedDocumentOn.
  ///
  /// In pt, this message translates to:
  /// **'Residência verificada por comprovante em {date}.'**
  String residencyVerifiedDocumentOn(String date);

  /// No description provided for @residencyVerifyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Verificar residência'**
  String get residencyVerifyTitle;

  /// No description provided for @residencyVerifyLocationHint.
  ///
  /// In pt, this message translates to:
  /// **'Na hora, se você estiver no território agora.'**
  String get residencyVerifyLocationHint;

  /// No description provided for @residencySendDocument.
  ///
  /// In pt, this message translates to:
  /// **'Enviar comprovante'**
  String get residencySendDocument;

  /// No description provided for @residencySendDocumentHint.
  ///
  /// In pt, this message translates to:
  /// **'Conta de luz, água ou contrato. Fica privado: só a curadoria vê.'**
  String get residencySendDocumentHint;

  /// No description provided for @residencyDocumentSent.
  ///
  /// In pt, this message translates to:
  /// **'Comprovante enviado para a curadoria.'**
  String get residencyDocumentSent;

  /// No description provided for @residencyDocumentSentTitle.
  ///
  /// In pt, this message translates to:
  /// **'Comprovante em análise'**
  String get residencyDocumentSentTitle;

  /// No description provided for @residencyDocumentSentHint.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria do território vai conferir e avisar você.'**
  String get residencyDocumentSentHint;

  /// No description provided for @productDetailTitle.
  ///
  /// In pt, this message translates to:
  /// **'Produto'**
  String get productDetailTitle;

  /// No description provided for @askSeller.
  ///
  /// In pt, this message translates to:
  /// **'Perguntar ao vendedor'**
  String get askSeller;

  /// No description provided for @askSellerHint.
  ///
  /// In pt, this message translates to:
  /// **'O que você quer saber? (entrega, tamanho, retirada…)'**
  String get askSellerHint;

  /// No description provided for @askSellerSent.
  ///
  /// In pt, this message translates to:
  /// **'Pergunta enviada. A loja responde por aqui ou pelo contato dela.'**
  String get askSellerSent;

  /// No description provided for @askSellerError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a pergunta.'**
  String get askSellerError;

  /// No description provided for @sellerContact.
  ///
  /// In pt, this message translates to:
  /// **'Contato da loja'**
  String get sellerContact;

  /// No description provided for @ratingsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Avaliações'**
  String get ratingsTitle;

  /// No description provided for @rateProduct.
  ///
  /// In pt, this message translates to:
  /// **'Avaliar'**
  String get rateProduct;

  /// No description provided for @ratingSummary.
  ///
  /// In pt, this message translates to:
  /// **'{average} · {count} avaliações'**
  String ratingSummary(String average, String count);

  /// No description provided for @ratingsLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar as avaliações.'**
  String get ratingsLoadError;

  /// No description provided for @noRatingsYet.
  ///
  /// In pt, this message translates to:
  /// **'Ainda sem avaliações.'**
  String get noRatingsYet;


  /// No description provided for @starsLabel.
  ///
  /// In pt, this message translates to:
  /// **'{count} estrelas'**
  String starsLabel(String count);

  /// No description provided for @ratingCommentHint.
  ///
  /// In pt, this message translates to:
  /// **'Conte como foi (opcional)'**
  String get ratingCommentHint;

  /// No description provided for @ratingSubmit.
  ///
  /// In pt, this message translates to:
  /// **'Enviar avaliação'**
  String get ratingSubmit;

  /// No description provided for @ratingSent.
  ///
  /// In pt, this message translates to:
  /// **'Avaliação enviada. Obrigado!'**
  String get ratingSent;

  /// No description provided for @ratingError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a avaliação.'**
  String get ratingError;

  /// No description provided for @starsLabelOne.
  ///
  /// In pt, this message translates to:
  /// **'1 estrela'**
  String get starsLabelOne;

  /// No description provided for @ratingSummaryOne.
  ///
  /// In pt, this message translates to:
  /// **'{average} · 1 avaliação'**
  String ratingSummaryOne(String average);

  /// No description provided for @numbersThisMonth.
  ///
  /// In pt, this message translates to:
  /// **'Este mês'**
  String get numbersThisMonth;

  /// No description provided for @numbersSales.
  ///
  /// In pt, this message translates to:
  /// **'Vendas pagas'**
  String get numbersSales;

  /// No description provided for @numbersSold.
  ///
  /// In pt, this message translates to:
  /// **'Soma dos produtos'**
  String get numbersSold;

  /// No description provided for @numbersStays.
  ///
  /// In pt, this message translates to:
  /// **'Estadias que começam'**
  String get numbersStays;

  /// No description provided for @numbersNights.
  ///
  /// In pt, this message translates to:
  /// **'Noites ocupadas'**
  String get numbersNights;

  /// No description provided for @numbersAgreed.
  ///
  /// In pt, this message translates to:
  /// **'Valor combinado'**
  String get numbersAgreed;

  /// No description provided for @numbersWaitingReply.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos esperando sua resposta'**
  String get numbersWaitingReply;

  /// No description provided for @numbersLastMonth.
  ///
  /// In pt, this message translates to:
  /// **'Mês passado: {value}'**
  String numbersLastMonth(String value);

  /// No description provided for @numbersError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar os seus números.'**
  String get numbersError;

  /// No description provided for @storeSalesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Vendas'**
  String get storeSalesTitle;

  /// No description provided for @storeSalesEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma venda ainda. Quando alguém pagar, aparece aqui.'**
  String get storeSalesEmpty;

  /// No description provided for @storeSalesError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar as vendas.'**
  String get storeSalesError;

  /// No description provided for @saleStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Aguardando liberação'**
  String get saleStatusPending;

  /// No description provided for @saleStatusReady.
  ///
  /// In pt, this message translates to:
  /// **'Pronta para repasse'**
  String get saleStatusReady;

  /// No description provided for @saleStatusProcessing.
  ///
  /// In pt, this message translates to:
  /// **'Repasse em andamento'**
  String get saleStatusProcessing;

  /// No description provided for @saleStatusPaid.
  ///
  /// In pt, this message translates to:
  /// **'Repassada'**
  String get saleStatusPaid;

  /// No description provided for @saleStatusFailed.
  ///
  /// In pt, this message translates to:
  /// **'Falhou'**
  String get saleStatusFailed;

  /// No description provided for @saleStatusCanceled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get saleStatusCanceled;

  /// No description provided for @receivedInquiriesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Perguntas recebidas'**
  String get receivedInquiriesTitle;

  /// No description provided for @receivedInquiriesEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma pergunta ainda.'**
  String get receivedInquiriesEmpty;

  /// No description provided for @receivedInquiriesError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar as perguntas.'**
  String get receivedInquiriesError;

  /// No description provided for @inquiryNoMessage.
  ///
  /// In pt, this message translates to:
  /// **'Quer saber mais sobre este produto.'**
  String get inquiryNoMessage;

  /// No description provided for @directTab.
  ///
  /// In pt, this message translates to:
  /// **'Conversas'**
  String get directTab;

  /// No description provided for @noDirectMessages.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma conversa ainda.'**
  String get noDirectMessages;

  /// No description provided for @noDirectMessagesHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque no ⋯ de um post ou comentário para mandar mensagem a alguém do território.'**
  String get noDirectMessagesHint;

  /// No description provided for @directNewConversation.
  ///
  /// In pt, this message translates to:
  /// **'Conversa nova'**
  String get directNewConversation;

  /// No description provided for @directYouPrefix.
  ///
  /// In pt, this message translates to:
  /// **'Você: {text}'**
  String directYouPrefix(String text);

  /// No description provided for @directUnreadLabel.
  ///
  /// In pt, this message translates to:
  /// **'{name}, mensagem não lida'**
  String directUnreadLabel(String name);

  /// No description provided for @sendMessageTo.
  ///
  /// In pt, this message translates to:
  /// **'Mandar mensagem para {name}'**
  String sendMessageTo(String name);

  /// No description provided for @directDisabled.
  ///
  /// In pt, this message translates to:
  /// **'Mensagens diretas estão desligadas neste território.'**
  String get directDisabled;

  /// No description provided for @directOpenError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível abrir a conversa.'**
  String get directOpenError;

  /// No description provided for @mapSuggestPlace.
  ///
  /// In pt, this message translates to:
  /// **'Sugerir lugar'**
  String get mapSuggestPlace;

  /// No description provided for @featuresTitle.
  ///
  /// In pt, this message translates to:
  /// **'Recursos do território'**
  String get featuresTitle;

  /// No description provided for @featuresLead.
  ///
  /// In pt, this message translates to:
  /// **'Território novo começa com tudo desligado. Ligue o que a comunidade vai usar; dá para mudar a qualquer momento.'**
  String get featuresLead;

  /// No description provided for @featuresManageHint.
  ///
  /// In pt, this message translates to:
  /// **'Mercado, chat, conexões e mais'**
  String get featuresManageHint;

  /// No description provided for @featuresLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar os recursos.'**
  String get featuresLoadError;

  /// No description provided for @featuresSaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar. Tente de novo.'**
  String get featuresSaveError;

  /// No description provided for @featureMarketplace.
  ///
  /// In pt, this message translates to:
  /// **'Mercado'**
  String get featureMarketplace;

  /// No description provided for @featureMarketplaceDetail.
  ///
  /// In pt, this message translates to:
  /// **'Moradores abrem lojas e vendem produtos e serviços.'**
  String get featureMarketplaceDetail;

  /// No description provided for @featureChat.
  ///
  /// In pt, this message translates to:
  /// **'Chat'**
  String get featureChat;

  /// No description provided for @featureChatDetail.
  ///
  /// In pt, this message translates to:
  /// **'Liga as conversas do território.'**
  String get featureChatDetail;

  /// No description provided for @featureChatPublicChannel.
  ///
  /// In pt, this message translates to:
  /// **'Canal público'**
  String get featureChatPublicChannel;

  /// No description provided for @featureChatPublicChannelDetail.
  ///
  /// In pt, this message translates to:
  /// **'Conversa aberta a quem visita o território.'**
  String get featureChatPublicChannelDetail;

  /// No description provided for @featureChatResidentsChannel.
  ///
  /// In pt, this message translates to:
  /// **'Canal dos moradores'**
  String get featureChatResidentsChannel;

  /// No description provided for @featureChatResidentsChannelDetail.
  ///
  /// In pt, this message translates to:
  /// **'Conversa só de moradores.'**
  String get featureChatResidentsChannelDetail;

  /// No description provided for @featureChatGroups.
  ///
  /// In pt, this message translates to:
  /// **'Grupos'**
  String get featureChatGroups;

  /// No description provided for @featureChatGroupsDetail.
  ///
  /// In pt, this message translates to:
  /// **'Moradores verificados criam grupos.'**
  String get featureChatGroupsDetail;

  /// No description provided for @featureChatDm.
  ///
  /// In pt, this message translates to:
  /// **'Mensagens diretas'**
  String get featureChatDm;

  /// No description provided for @featureChatDmDetail.
  ///
  /// In pt, this message translates to:
  /// **'Conversa entre duas pessoas.'**
  String get featureChatDmDetail;

  /// No description provided for @featureConnections.
  ///
  /// In pt, this message translates to:
  /// **'Conexões'**
  String get featureConnections;

  /// No description provided for @featureConnectionsDetail.
  ///
  /// In pt, this message translates to:
  /// **'Pessoas se conectam umas com as outras.'**
  String get featureConnectionsDetail;

  /// No description provided for @featureAlertPosts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas no feed'**
  String get featureAlertPosts;

  /// No description provided for @featureAlertPostsDetail.
  ///
  /// In pt, this message translates to:
  /// **'Posts do tipo alerta aparecem no feed.'**
  String get featureAlertPostsDetail;

  /// No description provided for @featureEventPosts.
  ///
  /// In pt, this message translates to:
  /// **'Eventos no feed'**
  String get featureEventPosts;

  /// No description provided for @featureEventPostsDetail.
  ///
  /// In pt, this message translates to:
  /// **'Eventos aparecem no feed.'**
  String get featureEventPostsDetail;

  /// No description provided for @featureImages.
  ///
  /// In pt, this message translates to:
  /// **'Fotos nos posts'**
  String get featureImages;

  /// No description provided for @featureImagesDetail.
  ///
  /// In pt, this message translates to:
  /// **'Moradores anexam fotos.'**
  String get featureImagesDetail;

  /// No description provided for @featurePostEditingDisabled.
  ///
  /// In pt, this message translates to:
  /// **'Travar edição de posts'**
  String get featurePostEditingDisabled;

  /// No description provided for @featurePostEditingDisabledDetail.
  ///
  /// In pt, this message translates to:
  /// **'Quem publicou só pode apagar e publicar de novo.'**
  String get featurePostEditingDisabledDetail;

  /// No description provided for @validationsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Lugares e alertas para validar'**
  String get validationsTitle;

  /// No description provided for @validationsLead.
  ///
  /// In pt, this message translates to:
  /// **'Moradores sugerem lugares e avisam de alertas. Aprovar um lugar o torna oficial e visível para todos; aprovar um alerta o publica no feed quando o território mostra alertas no feed.'**
  String get validationsLead;

  /// No description provided for @validationsManageHint.
  ///
  /// In pt, this message translates to:
  /// **'Lugares sugeridos no mapa e alertas'**
  String get validationsManageHint;

  /// No description provided for @validationsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nada esperando validação.'**
  String get validationsEmpty;

  /// No description provided for @validationsRefresh.
  ///
  /// In pt, this message translates to:
  /// **'Atualizar'**
  String get validationsRefresh;

  /// No description provided for @validationsLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar o que espera validação.'**
  String get validationsLoadError;

  /// No description provided for @validationsPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Lugares sugeridos'**
  String get validationsPlaces;

  /// No description provided for @validationsAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get validationsAlerts;

  /// No description provided for @validationApprove.
  ///
  /// In pt, this message translates to:
  /// **'Aprovar'**
  String get validationApprove;

  /// No description provided for @validationReject.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get validationReject;

  /// No description provided for @validationApproved.
  ///
  /// In pt, this message translates to:
  /// **'Aprovado.'**
  String get validationApproved;

  /// No description provided for @validationRejected.
  ///
  /// In pt, this message translates to:
  /// **'Recusado.'**
  String get validationRejected;

  /// No description provided for @validationError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível registrar a decisão. Tente de novo.'**
  String get validationError;

  /// No description provided for @entryTitle.
  ///
  /// In pt, this message translates to:
  /// **'Seu território'**
  String get entryTitle;

  /// No description provided for @entryLocating.
  ///
  /// In pt, this message translates to:
  /// **'Procurando onde você está…'**
  String get entryLocating;

  /// No description provided for @entryEntering.
  ///
  /// In pt, this message translates to:
  /// **'Entrando em {name}…'**
  String entryEntering(String name);

  /// No description provided for @entryFirstTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você é a primeira pessoa do Arah em {name}'**
  String entryFirstTitle(String name);

  /// No description provided for @entryFirstBody.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém se cadastrou como morador aqui ainda. Ao entrar, este lugar passa a existir no Arah. Se você mora aqui, pode fundar o território e convidar seus vizinhos.'**
  String get entryFirstBody;

  /// No description provided for @entryEnterButton.
  ///
  /// In pt, this message translates to:
  /// **'Entrar em {name}'**
  String entryEnterButton(String name);

  /// No description provided for @entryNotHere.
  ///
  /// In pt, this message translates to:
  /// **'Não é aqui? Buscar outro lugar'**
  String get entryNotHere;

  /// No description provided for @entrySearchTitle.
  ///
  /// In pt, this message translates to:
  /// **'Onde você está?'**
  String get entrySearchTitle;

  /// No description provided for @entrySearchLeadNoLocation.
  ///
  /// In pt, this message translates to:
  /// **'Não conseguimos sua localização. Busque seu bairro ou sua cidade pelo nome.'**
  String get entrySearchLeadNoLocation;

  /// No description provided for @entrySearchLead.
  ///
  /// In pt, this message translates to:
  /// **'Busque seu bairro ou sua cidade pelo nome.'**
  String get entrySearchLead;

  /// No description provided for @entrySearchHint.
  ///
  /// In pt, this message translates to:
  /// **'Bairro ou cidade'**
  String get entrySearchHint;

  /// No description provided for @entrySearchEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nada encontrado com esse nome.'**
  String get entrySearchEmpty;

  /// No description provided for @entryUseLocation.
  ///
  /// In pt, this message translates to:
  /// **'Usar minha localização'**
  String get entryUseLocation;

  /// No description provided for @entryNewPlace.
  ///
  /// In pt, this message translates to:
  /// **'Ainda não está no Arah: você entra primeiro'**
  String get entryNewPlace;

  /// No description provided for @entryNeighborhoodOf.
  ///
  /// In pt, this message translates to:
  /// **'Bairro de {name}'**
  String entryNeighborhoodOf(String name);

  /// No description provided for @entryCity.
  ///
  /// In pt, this message translates to:
  /// **'Cidade'**
  String get entryCity;

  /// No description provided for @entryError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível entrar agora. Tente de novo.'**
  String get entryError;

  /// No description provided for @entryNearby.
  ///
  /// In pt, this message translates to:
  /// **'Perto de você'**
  String get entryNearby;

  /// No description provided for @validationConfirmations.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =0{nenhuma confirmação} =1{1 confirmação} other{{count} confirmações}}'**
  String validationConfirmations(int count);

  /// No description provided for @mapPickHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque no mapa onde fica o lugar.'**
  String get mapPickHint;

  /// No description provided for @mapPickOutside.
  ///
  /// In pt, this message translates to:
  /// **'Toque dentro do contorno do território.'**
  String get mapPickOutside;

  /// No description provided for @mapSuggestHint.
  ///
  /// In pt, this message translates to:
  /// **'Moradores confirmam antes de virar lugar oficial do território.'**
  String get mapSuggestHint;

  /// No description provided for @mapPlaceName.
  ///
  /// In pt, this message translates to:
  /// **'Nome do lugar'**
  String get mapPlaceName;

  /// No description provided for @mapSendSuggestion.
  ///
  /// In pt, this message translates to:
  /// **'Enviar sugestão'**
  String get mapSendSuggestion;

  /// No description provided for @mapPlaceSuggested.
  ///
  /// In pt, this message translates to:
  /// **'Sugestão enviada. Agora é com os moradores.'**
  String get mapPlaceSuggested;

  /// No description provided for @mapSuggestError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a sugestão.'**
  String get mapSuggestError;

  /// No description provided for @mapConfirmPlace.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar que existe'**
  String get mapConfirmPlace;

  /// No description provided for @mapPlaceConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Obrigado por confirmar.'**
  String get mapPlaceConfirmed;

  /// No description provided for @mapConfirmResidentsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores podem confirmar lugares.'**
  String get mapConfirmResidentsOnly;

  /// No description provided for @mapConfirmError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível confirmar.'**
  String get mapConfirmError;

  /// No description provided for @placeCategoryBusiness.
  ///
  /// In pt, this message translates to:
  /// **'Comércio ou serviço'**
  String get placeCategoryBusiness;

  /// No description provided for @placeCategoryGovernment.
  ///
  /// In pt, this message translates to:
  /// **'Órgão público'**
  String get placeCategoryGovernment;

  /// No description provided for @placeCategoryPublic.
  ///
  /// In pt, this message translates to:
  /// **'Espaço público'**
  String get placeCategoryPublic;

  /// No description provided for @placeCategoryNature.
  ///
  /// In pt, this message translates to:
  /// **'Espaço natural'**
  String get placeCategoryNature;

  /// No description provided for @personProfileTitle.
  ///
  /// In pt, this message translates to:
  /// **'Perfil'**
  String get personProfileTitle;

  /// No description provided for @viewProfileOf.
  ///
  /// In pt, this message translates to:
  /// **'Ver perfil de {name}'**
  String viewProfileOf(String name);

  /// No description provided for @personMemberSince.
  ///
  /// In pt, this message translates to:
  /// **'No Arah desde {date}'**
  String personMemberSince(String date);

  /// No description provided for @personSendMessage.
  ///
  /// In pt, this message translates to:
  /// **'Mensagem'**
  String get personSendMessage;

  /// No description provided for @personConnect.
  ///
  /// In pt, this message translates to:
  /// **'Conectar'**
  String get personConnect;

  /// No description provided for @personConnected.
  ///
  /// In pt, this message translates to:
  /// **'Conectados'**
  String get personConnected;

  /// No description provided for @personRequestSent.
  ///
  /// In pt, this message translates to:
  /// **'Pedido enviado'**
  String get personRequestSent;

  /// No description provided for @personRequestReceived.
  ///
  /// In pt, this message translates to:
  /// **'Responder pedido'**
  String get personRequestReceived;

  /// No description provided for @personConnectSent.
  ///
  /// In pt, this message translates to:
  /// **'Pedido de conexão enviado para {name}.'**
  String personConnectSent(String name);

  /// No description provided for @personConnectError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar o pedido de conexão.'**
  String get personConnectError;

  /// No description provided for @personStatEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get personStatEvents;

  /// No description provided for @personStatPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Lugares'**
  String get personStatPlaces;

  /// No description provided for @personProfilePrivate.
  ///
  /// In pt, this message translates to:
  /// **'Perfil privado'**
  String get personProfilePrivate;

  /// No description provided for @personProfilePrivateHint.
  ///
  /// In pt, this message translates to:
  /// **'{name} mostra o perfil só para algumas pessoas.'**
  String personProfilePrivateHint(String name);

  /// No description provided for @personProfileNotFound.
  ///
  /// In pt, this message translates to:
  /// **'Pessoa não encontrada.'**
  String get personProfileNotFound;

  /// No description provided for @personBlockedNotice.
  ///
  /// In pt, this message translates to:
  /// **'Você bloqueou {name}. Desbloqueie em Configurações para conversar de novo.'**
  String personBlockedNotice(String name);

  /// No description provided for @residencyRequestsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos para morar'**
  String get residencyRequestsTitle;

  /// No description provided for @residencyRequestsLead.
  ///
  /// In pt, this message translates to:
  /// **'Quem pediu para ser morador e chegou até você. Aprovar torna a pessoa moradora do território.'**
  String get residencyRequestsLead;

  /// No description provided for @residencyRequestsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum pedido esperando.'**
  String get residencyRequestsEmpty;

  /// No description provided for @residencyRequestsLoadFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível conferir os pedidos agora.'**
  String get residencyRequestsLoadFailed;

  /// No description provided for @residencyRequestsEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando alguém pedir para morar e o pedido chegar a você, ele aparece aqui.'**
  String get residencyRequestsEmptyHint;

  /// No description provided for @residencyRequestAsked.
  ///
  /// In pt, this message translates to:
  /// **'pedido · {time}'**
  String residencyRequestAsked(String time);

  /// No description provided for @residencyRequestApprove.
  ///
  /// In pt, this message translates to:
  /// **'Aprovar'**
  String get residencyRequestApprove;

  /// No description provided for @residencyRequestReject.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get residencyRequestReject;

  /// No description provided for @residencyRequestRejectTitle.
  ///
  /// In pt, this message translates to:
  /// **'Recusar o pedido de {name}?'**
  String residencyRequestRejectTitle(String name);

  /// No description provided for @residencyRequestRejectBody.
  ///
  /// In pt, this message translates to:
  /// **'A pessoa continua como visitante e pode pedir de novo depois.'**
  String get residencyRequestRejectBody;

  /// No description provided for @residencyRequestApproved.
  ///
  /// In pt, this message translates to:
  /// **'{name} agora é morador.'**
  String residencyRequestApproved(String name);

  /// No description provided for @residencyRequestRejected.
  ///
  /// In pt, this message translates to:
  /// **'Pedido de {name} recusado.'**
  String residencyRequestRejected(String name);

  /// No description provided for @residencyRequestForbidden.
  ///
  /// In pt, this message translates to:
  /// **'Esse pedido não está mais com você.'**
  String get residencyRequestForbidden;

  /// No description provided for @residencyRequestError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível responder o pedido.'**
  String get residencyRequestError;

  /// No description provided for @residencyRequestsWaiting.
  ///
  /// In pt, this message translates to:
  /// **'{count} esperando resposta'**
  String residencyRequestsWaiting(String count);

  /// No description provided for @residencyRequestTerritory.
  ///
  /// In pt, this message translates to:
  /// **'para morar em {name}'**
  String residencyRequestTerritory(String name);

  /// No description provided for @residencyRequestAlreadyDecided.
  ///
  /// In pt, this message translates to:
  /// **'Esse pedido já foi respondido por outra pessoa.'**
  String get residencyRequestAlreadyDecided;

  /// No description provided for @couponHave.
  ///
  /// In pt, this message translates to:
  /// **'Tenho um cupom'**
  String get couponHave;

  /// No description provided for @couponCode.
  ///
  /// In pt, this message translates to:
  /// **'Código do cupom'**
  String get couponCode;

  /// No description provided for @couponApply.
  ///
  /// In pt, this message translates to:
  /// **'Aplicar'**
  String get couponApply;

  /// No description provided for @couponRemove.
  ///
  /// In pt, this message translates to:
  /// **'Remover'**
  String get couponRemove;

  /// No description provided for @couponApplied.
  ///
  /// In pt, this message translates to:
  /// **'Cupom {name}: {discount}'**
  String couponApplied(String name, String discount);

  /// No description provided for @couponPercentOff.
  ///
  /// In pt, this message translates to:
  /// **'{value}% de desconto'**
  String couponPercentOff(String value);

  /// No description provided for @couponAmountOff.
  ///
  /// In pt, this message translates to:
  /// **'{amount} de desconto'**
  String couponAmountOff(String amount);

  /// No description provided for @couponYouPay.
  ///
  /// In pt, this message translates to:
  /// **'Você paga {price}'**
  String couponYouPay(String price);

  /// No description provided for @couponNotFound.
  ///
  /// In pt, this message translates to:
  /// **'Cupom não encontrado.'**
  String get couponNotFound;

  /// No description provided for @couponInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Esse cupom venceu ou não vale mais.'**
  String get couponInvalid;

  /// No description provided for @couponCheckError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível conferir o cupom.'**
  String get couponCheckError;

  /// No description provided for @metricsLead.
  ///
  /// In pt, this message translates to:
  /// **'Últimos 30 dias no território. Membros é o total de moradores; novos são quem entrou no período.'**
  String get metricsLead;

  /// No description provided for @metricsLeadNamed.
  ///
  /// In pt, this message translates to:
  /// **'Últimos 30 dias em {name}. Membros é o total de moradores; novos são quem entrou no período.'**
  String metricsLeadNamed(String name);

  /// No description provided for @metricsMembers.
  ///
  /// In pt, this message translates to:
  /// **'Membros'**
  String get metricsMembers;

  /// No description provided for @metricsNewMembers.
  ///
  /// In pt, this message translates to:
  /// **'Novos membros'**
  String get metricsNewMembers;

  /// No description provided for @metricsPosts.
  ///
  /// In pt, this message translates to:
  /// **'Posts'**
  String get metricsPosts;

  /// No description provided for @metricsEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get metricsEvents;

  /// No description provided for @metricsMarket.
  ///
  /// In pt, this message translates to:
  /// **'Mercado'**
  String get metricsMarket;

  /// No description provided for @metricsSales.
  ///
  /// In pt, this message translates to:
  /// **'{count} vendas · {amount}'**
  String metricsSales(String count, String amount);

  /// No description provided for @residencyRequestViewProof.
  ///
  /// In pt, this message translates to:
  /// **'Ver comprovante'**
  String get residencyRequestViewProof;

  /// No description provided for @residencyRequestProofForbidden.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria do território vê o comprovante.'**
  String get residencyRequestProofForbidden;

  /// No description provided for @residencyRequestProofError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível abrir o comprovante.'**
  String get residencyRequestProofError;

  /// No description provided for @residencyRequestProofUnreadable.
  ///
  /// In pt, this message translates to:
  /// **'Esse arquivo não pode ser mostrado aqui.'**
  String get residencyRequestProofUnreadable;

  /// No description provided for @inquiryAnswered.
  ///
  /// In pt, this message translates to:
  /// **'Respondida'**
  String get inquiryAnswered;

  /// No description provided for @inquiryReplyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Responder pergunta'**
  String get inquiryReplyTitle;

  /// No description provided for @inquiryReplyHint.
  ///
  /// In pt, this message translates to:
  /// **'Sua resposta (quem perguntou vê no produto)'**
  String get inquiryReplyHint;

  /// No description provided for @inquiryReplySend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar resposta'**
  String get inquiryReplySend;

  /// No description provided for @inquiryReplyUpdate.
  ///
  /// In pt, this message translates to:
  /// **'Atualizar resposta'**
  String get inquiryReplyUpdate;

  /// No description provided for @inquiryReplySent.
  ///
  /// In pt, this message translates to:
  /// **'Resposta enviada.'**
  String get inquiryReplySent;

  /// No description provided for @inquiryReplyError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível enviar a resposta.'**
  String get inquiryReplyError;

  /// No description provided for @myQuestionsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Suas perguntas'**
  String get myQuestionsTitle;

  /// No description provided for @storeReplied.
  ///
  /// In pt, this message translates to:
  /// **'A loja respondeu: {reply}'**
  String storeReplied(String reply);

  /// No description provided for @waitingStoreReply.
  ///
  /// In pt, this message translates to:
  /// **'Esperando a resposta da loja.'**
  String get waitingStoreReply;

  /// No description provided for @votingTypeElection.
  ///
  /// In pt, this message translates to:
  /// **'Eleição'**
  String get votingTypeElection;

  /// No description provided for @electionCandidatesLabel.
  ///
  /// In pt, this message translates to:
  /// **'Candidatos'**
  String get electionCandidatesLabel;

  /// No description provided for @electionCandidatesHint.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores do território podem concorrer. O nome aparece na cédula.'**
  String get electionCandidatesHint;

  /// No description provided for @addCandidate.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar candidato'**
  String get addCandidate;

  /// No description provided for @removeCandidate.
  ///
  /// In pt, this message translates to:
  /// **'Tirar candidato'**
  String get removeCandidate;

  /// No description provided for @candidatePitchLabel.
  ///
  /// In pt, this message translates to:
  /// **'Proposta (opcional)'**
  String get candidatePitchLabel;

  /// No description provided for @electionNeedsTwoCandidates.
  ///
  /// In pt, this message translates to:
  /// **'A eleição precisa de pelo menos 2 candidatos.'**
  String get electionNeedsTwoCandidates;

  /// No description provided for @searchResidentsHint.
  ///
  /// In pt, this message translates to:
  /// **'Buscar morador pelo nome'**
  String get searchResidentsHint;

  /// No description provided for @noResidentsFound.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum morador encontrado.'**
  String get noResidentsFound;

  /// No description provided for @demandsLead.
  ///
  /// In pt, this message translates to:
  /// **'Peça ao território o que você precisa. Os vizinhos oferecem.'**
  String get demandsLead;

  /// No description provided for @demandsTabOpen.
  ///
  /// In pt, this message translates to:
  /// **'Abertos'**
  String get demandsTabOpen;

  /// No description provided for @demandsTabMine.
  ///
  /// In pt, this message translates to:
  /// **'Meus pedidos'**
  String get demandsTabMine;

  /// No description provided for @demandsEmptyOpen.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum pedido aberto por aqui.'**
  String get demandsEmptyOpen;

  /// No description provided for @demandsEmptyOpenHint.
  ///
  /// In pt, this message translates to:
  /// **'Precisa de algo? Peça ao território.'**
  String get demandsEmptyOpenHint;

  /// No description provided for @demandsEmptyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não pediu nada.'**
  String get demandsEmptyMine;

  /// No description provided for @demandAsk.
  ///
  /// In pt, this message translates to:
  /// **'Pedir'**
  String get demandAsk;

  /// No description provided for @demandNewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Novo pedido'**
  String get demandNewTitle;

  /// No description provided for @demandKindItem.
  ///
  /// In pt, this message translates to:
  /// **'Coisa'**
  String get demandKindItem;

  /// No description provided for @demandKindService.
  ///
  /// In pt, this message translates to:
  /// **'Serviço'**
  String get demandKindService;

  /// No description provided for @demandTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você procura?'**
  String get demandTitleLabel;

  /// No description provided for @demandDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Detalhes (opcional)'**
  String get demandDescriptionLabel;

  /// No description provided for @demandCategoryLabel.
  ///
  /// In pt, this message translates to:
  /// **'Categoria (opcional)'**
  String get demandCategoryLabel;

  /// No description provided for @demandBudgetLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quanto pode pagar (opcional)'**
  String get demandBudgetLabel;

  /// No description provided for @demandResidentsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores veem'**
  String get demandResidentsOnly;

  /// No description provided for @demandPublish.
  ///
  /// In pt, this message translates to:
  /// **'Publicar pedido'**
  String get demandPublish;

  /// No description provided for @demandCreated.
  ///
  /// In pt, this message translates to:
  /// **'Pedido publicado.'**
  String get demandCreated;

  /// No description provided for @demandOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores podem pedir. Confirme sua residência para pedir.'**
  String get demandOnlyResidents;

  /// No description provided for @demandNoOffers.
  ///
  /// In pt, this message translates to:
  /// **'Sem ofertas ainda'**
  String get demandNoOffers;

  /// No description provided for @demandOneOffer.
  ///
  /// In pt, this message translates to:
  /// **'1 oferta'**
  String get demandOneOffer;

  /// No description provided for @demandOffersCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} ofertas'**
  String demandOffersCount(String count);

  /// No description provided for @demandBy.
  ///
  /// In pt, this message translates to:
  /// **'Pedido por {name}'**
  String demandBy(String name);

  /// No description provided for @demandBudget.
  ///
  /// In pt, this message translates to:
  /// **'Até {amount}'**
  String demandBudget(String amount);

  /// No description provided for @demandNeededBy.
  ///
  /// In pt, this message translates to:
  /// **'Precisa até {date}'**
  String demandNeededBy(String date);

  /// No description provided for @demandStatusActive.
  ///
  /// In pt, this message translates to:
  /// **'Aberto'**
  String get demandStatusActive;

  /// No description provided for @demandStatusAccepted.
  ///
  /// In pt, this message translates to:
  /// **'Combinado'**
  String get demandStatusAccepted;

  /// No description provided for @demandStatusFulfilled.
  ///
  /// In pt, this message translates to:
  /// **'Atendido'**
  String get demandStatusFulfilled;

  /// No description provided for @demandStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelado'**
  String get demandStatusCancelled;

  /// No description provided for @offerStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Aguardando'**
  String get offerStatusPending;

  /// No description provided for @offerStatusAccepted.
  ///
  /// In pt, this message translates to:
  /// **'Escolhida'**
  String get offerStatusAccepted;

  /// No description provided for @offerStatusDeclined.
  ///
  /// In pt, this message translates to:
  /// **'Não escolhida'**
  String get offerStatusDeclined;

  /// No description provided for @offerStatusWithdrawn.
  ///
  /// In pt, this message translates to:
  /// **'Você desistiu'**
  String get offerStatusWithdrawn;

  /// No description provided for @demandOffersTitle.
  ///
  /// In pt, this message translates to:
  /// **'Ofertas'**
  String get demandOffersTitle;

  /// No description provided for @demandYourOffer.
  ///
  /// In pt, this message translates to:
  /// **'Sua oferta'**
  String get demandYourOffer;

  /// No description provided for @demandMakeOffer.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer'**
  String get demandMakeOffer;

  /// No description provided for @demandOfferMessageLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você oferece'**
  String get demandOfferMessageLabel;

  /// No description provided for @demandOfferPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Preço (em branco: de graça ou a combinar)'**
  String get demandOfferPriceLabel;

  /// No description provided for @demandOfferAvailabilityLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quando consegue (opcional)'**
  String get demandOfferAvailabilityLabel;

  /// No description provided for @demandOfferSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar oferta'**
  String get demandOfferSend;

  /// No description provided for @demandOfferSent.
  ///
  /// In pt, this message translates to:
  /// **'Oferta enviada.'**
  String get demandOfferSent;

  /// No description provided for @demandOfferFree.
  ///
  /// In pt, this message translates to:
  /// **'De graça ou a combinar'**
  String get demandOfferFree;

  /// No description provided for @demandAccept.
  ///
  /// In pt, this message translates to:
  /// **'Escolher'**
  String get demandAccept;

  /// No description provided for @demandDecline.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get demandDecline;

  /// No description provided for @demandWithdraw.
  ///
  /// In pt, this message translates to:
  /// **'Desistir'**
  String get demandWithdraw;

  /// No description provided for @demandCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar pedido'**
  String get demandCancel;

  /// No description provided for @demandFulfill.
  ///
  /// In pt, this message translates to:
  /// **'Foi atendido'**
  String get demandFulfill;

  /// No description provided for @demandCancelConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar este pedido? As ofertas em aberto serão recusadas.'**
  String get demandCancelConfirm;

  /// No description provided for @demandTalk.
  ///
  /// In pt, this message translates to:
  /// **'Conversar'**
  String get demandTalk;

  /// No description provided for @demandClosedForOffers.
  ///
  /// In pt, this message translates to:
  /// **'Este pedido não recebe mais ofertas.'**
  String get demandClosedForOffers;

  /// No description provided for @demandOfferHint.
  ///
  /// In pt, this message translates to:
  /// **'Só quem pediu vê a sua oferta.'**
  String get demandOfferHint;

  /// No description provided for @demandActionError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível concluir. Tente de novo.'**
  String get demandActionError;

  /// No description provided for @demandAcceptedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Oferta escolhida. Combinem os detalhes por mensagem.'**
  String get demandAcceptedMsg;

  /// No description provided for @demandFulfilledMsg.
  ///
  /// In pt, this message translates to:
  /// **'Pedido marcado como atendido.'**
  String get demandFulfilledMsg;

  /// No description provided for @demandCancelledMsg.
  ///
  /// In pt, this message translates to:
  /// **'Pedido cancelado.'**
  String get demandCancelledMsg;

  /// No description provided for @demandNoOffersForYou.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém ofereceu ainda. Avisamos quando chegar uma oferta.'**
  String get demandNoOffersForYou;

  /// No description provided for @demandDeclinedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Oferta recusada.'**
  String get demandDeclinedMsg;

  /// No description provided for @demandWithdrawnMsg.
  ///
  /// In pt, this message translates to:
  /// **'Você desistiu da oferta.'**
  String get demandWithdrawnMsg;

  /// No description provided for @demandCounter.
  ///
  /// In pt, this message translates to:
  /// **'Contrapropor'**
  String get demandCounter;

  /// No description provided for @demandCounterTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fazer contraproposta'**
  String get demandCounterTitle;

  /// No description provided for @demandCounterHint.
  ///
  /// In pt, this message translates to:
  /// **'Diga a {name} o valor ou o dia que seria melhor. O que ficar em branco não muda.'**
  String demandCounterHint(String name);

  /// No description provided for @demandCounterWhenHint.
  ///
  /// In pt, this message translates to:
  /// **'Diga a {name} quando seria melhor.'**
  String demandCounterWhenHint(String name);

  /// No description provided for @demandCounterPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Novo valor'**
  String get demandCounterPriceLabel;

  /// No description provided for @demandCounterWhenLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quando seria melhor'**
  String get demandCounterWhenLabel;

  /// No description provided for @demandCounterSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar contraproposta'**
  String get demandCounterSend;

  /// No description provided for @demandCounterNothing.
  ///
  /// In pt, this message translates to:
  /// **'Diga o que muda.'**
  String get demandCounterNothing;

  /// No description provided for @demandCounterWaiting.
  ///
  /// In pt, this message translates to:
  /// **'Sua contraproposta: {terms}. Esperando resposta.'**
  String demandCounterWaiting(String terms);

  /// No description provided for @demandCounterReceived.
  ///
  /// In pt, this message translates to:
  /// **'Contraproposta de {name}: {terms}'**
  String demandCounterReceived(String name, String terms);

  /// No description provided for @demandCounterAccept.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar contraproposta'**
  String get demandCounterAccept;

  /// No description provided for @demandCounterDecline.
  ///
  /// In pt, this message translates to:
  /// **'Manter como está'**
  String get demandCounterDecline;

  /// No description provided for @demandCounterSentMsg.
  ///
  /// In pt, this message translates to:
  /// **'Contraproposta enviada.'**
  String get demandCounterSentMsg;

  /// No description provided for @demandCounterAcceptedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Está combinado. Acertem os detalhes por mensagem.'**
  String get demandCounterAcceptedMsg;

  /// No description provided for @demandCounterDeclinedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Contraproposta recusada. O que você ofereceu continua valendo.'**
  String get demandCounterDeclinedMsg;

  /// No description provided for @offerStatusWithdrawnOther.
  ///
  /// In pt, this message translates to:
  /// **'Retirada'**
  String get offerStatusWithdrawnOther;

  /// No description provided for @demandInvalidAmount.
  ///
  /// In pt, this message translates to:
  /// **'Valor inválido. Use só números, como 50 ou 50,90.'**
  String get demandInvalidAmount;

  /// No description provided for @demandLoadMoreFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar mais.'**
  String get demandLoadMoreFailed;

  /// No description provided for @demandRefreshFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível atualizar. Mostrando o que já estava aqui.'**
  String get demandRefreshFailed;

  /// No description provided for @producersTitle.
  ///
  /// In pt, this message translates to:
  /// **'Produtores do território'**
  String get producersTitle;

  /// No description provided for @producersLead.
  ///
  /// In pt, this message translates to:
  /// **'Lojas de quem produz aqui, com o que cada uma tem à venda.'**
  String get producersLead;

  /// No description provided for @producersEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma loja marcou “Produzo aqui” ainda'**
  String get producersEmpty;

  /// No description provided for @producersEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'Se você produz, ligue “Produzo aqui” em Mercado, na aba Minha loja.'**
  String get producersEmptyHint;

  /// No description provided for @producersNothingForSale.
  ///
  /// In pt, this message translates to:
  /// **'Nada à venda agora'**
  String get producersNothingForSale;

  /// No description provided for @storeProducesLocally.
  ///
  /// In pt, this message translates to:
  /// **'Produzo aqui'**
  String get storeProducesLocally;

  /// No description provided for @storeProducesLocallyDetail.
  ///
  /// In pt, this message translates to:
  /// **'A loja aparece em Produtores do território'**
  String get storeProducesLocallyDetail;

  /// No description provided for @groupBuyProductPick.
  ///
  /// In pt, this message translates to:
  /// **'De um produtor do território (opcional)'**
  String get groupBuyProductPick;

  /// No description provided for @groupBuyProductPickHint.
  ///
  /// In pt, this message translates to:
  /// **'Escolha o produto, e quem entrar vê de quem ele vem.'**
  String get groupBuyProductPickHint;

  /// No description provided for @groupBuyProductFrom.
  ///
  /// In pt, this message translates to:
  /// **'De {store}'**
  String groupBuyProductFrom(String store);

  /// No description provided for @groupBuyProductRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar o produto'**
  String get groupBuyProductRemove;

  /// No description provided for @groupBuyNextItemsSaving.
  ///
  /// In pt, this message translates to:
  /// **'Só um instante: atualizando a votação.'**
  String get groupBuyNextItemsSaving;

  /// No description provided for @groupBuysLead.
  ///
  /// In pt, this message translates to:
  /// **'Quanto mais gente entra, menor o preço. Combine o pagamento com quem organiza.'**
  String get groupBuysLead;

  /// No description provided for @groupBuysTabOpen.
  ///
  /// In pt, this message translates to:
  /// **'Abertas'**
  String get groupBuysTabOpen;

  /// No description provided for @groupBuysTabMine.
  ///
  /// In pt, this message translates to:
  /// **'Minhas'**
  String get groupBuysTabMine;

  /// No description provided for @groupBuysEmptyOpen.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma compra coletiva aberta por aqui.'**
  String get groupBuysEmptyOpen;

  /// No description provided for @groupBuysEmptyOpenHint.
  ///
  /// In pt, this message translates to:
  /// **'Junte vizinhos para comprar melhor: abra uma compra coletiva.'**
  String get groupBuysEmptyOpenHint;

  /// No description provided for @groupBuysEmptyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não entrou nem organizou nenhuma.'**
  String get groupBuysEmptyMine;

  /// No description provided for @groupBuyOrganize.
  ///
  /// In pt, this message translates to:
  /// **'Organizar compra coletiva'**
  String get groupBuyOrganize;

  /// No description provided for @groupBuyOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores organizam. Você pode entrar nas compras abertas.'**
  String get groupBuyOnlyResidents;

  /// No description provided for @groupBuyOrganizedBy.
  ///
  /// In pt, this message translates to:
  /// **'Organizado por {name}'**
  String groupBuyOrganizedBy(String name);

  /// No description provided for @groupBuyUntil.
  ///
  /// In pt, this message translates to:
  /// **'até {date}'**
  String groupBuyUntil(String date);

  /// No description provided for @groupBuyProgress.
  ///
  /// In pt, this message translates to:
  /// **'{count}/{goal} {unit}'**
  String groupBuyProgress(String count, String goal, String unit);

  /// No description provided for @groupBuyEach.
  ///
  /// In pt, this message translates to:
  /// **'{price} cada'**
  String groupBuyEach(String price);

  /// No description provided for @groupBuyFrom.
  ///
  /// In pt, this message translates to:
  /// **'a partir de {count}'**
  String groupBuyFrom(String count);

  /// No description provided for @groupBuySaving.
  ///
  /// In pt, this message translates to:
  /// **'Economia de {amount} por unidade com a faixa atual.'**
  String groupBuySaving(String amount);

  /// No description provided for @groupBuyNextTier.
  ///
  /// In pt, this message translates to:
  /// **'Faltam {count} para cair para {price}.'**
  String groupBuyNextTier(String count, String price);

  /// No description provided for @groupBuyJoin.
  ///
  /// In pt, this message translates to:
  /// **'Entrar na compra coletiva'**
  String get groupBuyJoin;

  /// No description provided for @groupBuyUpdate.
  ///
  /// In pt, this message translates to:
  /// **'Mudar para {count}'**
  String groupBuyUpdate(String count);

  /// No description provided for @groupBuyJoined.
  ///
  /// In pt, this message translates to:
  /// **'Você está participando'**
  String get groupBuyJoined;

  /// No description provided for @groupBuyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você entrou com {count}'**
  String groupBuyMine(String count);

  /// No description provided for @groupBuyLeave.
  ///
  /// In pt, this message translates to:
  /// **'Sair da compra'**
  String get groupBuyLeave;

  /// No description provided for @groupBuyQuantity.
  ///
  /// In pt, this message translates to:
  /// **'Quantidade'**
  String get groupBuyQuantity;

  /// No description provided for @groupBuyClosedNotice.
  ///
  /// In pt, this message translates to:
  /// **'Esta compra não recebe mais adesões.'**
  String get groupBuyClosedNotice;

  /// No description provided for @groupBuyParticipants.
  ///
  /// In pt, this message translates to:
  /// **'Quem entrou'**
  String get groupBuyParticipants;

  /// No description provided for @groupBuyNoParticipants.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém entrou ainda.'**
  String get groupBuyNoParticipants;

  /// No description provided for @groupBuyConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Fechar a compra'**
  String get groupBuyConfirm;

  /// No description provided for @groupBuyConfirmAsk.
  ///
  /// In pt, this message translates to:
  /// **'Fechar a compra agora? Ninguém mais entra e todos são avisados com o preço da faixa alcançada.'**
  String get groupBuyConfirmAsk;

  /// No description provided for @groupBuyCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar compra'**
  String get groupBuyCancel;

  /// No description provided for @groupBuyCancelAsk.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar esta compra coletiva? Todos que entraram são avisados.'**
  String get groupBuyCancelAsk;

  /// No description provided for @groupBuyStatusOpen.
  ///
  /// In pt, this message translates to:
  /// **'Aberta'**
  String get groupBuyStatusOpen;

  /// No description provided for @groupBuyStatusConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Fechada'**
  String get groupBuyStatusConfirmed;

  /// No description provided for @groupBuyStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get groupBuyStatusCancelled;

  /// No description provided for @groupBuyStatusEnded.
  ///
  /// In pt, this message translates to:
  /// **'Prazo encerrado'**
  String get groupBuyStatusEnded;

  /// No description provided for @groupBuyJoinedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Pronto, você está na compra.'**
  String get groupBuyJoinedMsg;

  /// No description provided for @groupBuyLeftMsg.
  ///
  /// In pt, this message translates to:
  /// **'Você saiu da compra.'**
  String get groupBuyLeftMsg;

  /// No description provided for @groupBuyConfirmedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Compra fechada. Todos foram avisados.'**
  String get groupBuyConfirmedMsg;

  /// No description provided for @groupBuyCancelledMsg.
  ///
  /// In pt, this message translates to:
  /// **'Compra cancelada.'**
  String get groupBuyCancelledMsg;

  /// No description provided for @groupBuyNewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nova compra coletiva'**
  String get groupBuyNewTitle;

  /// No description provided for @groupBuyTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que vamos comprar juntos?'**
  String get groupBuyTitleLabel;

  /// No description provided for @groupBuyDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Detalhes (fornecedor, entrega, pagamento)'**
  String get groupBuyDescriptionLabel;

  /// No description provided for @groupBuyUnitLabel.
  ///
  /// In pt, this message translates to:
  /// **'Unidade (ex.: famílias, kg, caixas)'**
  String get groupBuyUnitLabel;

  /// No description provided for @groupBuyGoalLabel.
  ///
  /// In pt, this message translates to:
  /// **'Meta (quantidade)'**
  String get groupBuyGoalLabel;

  /// No description provided for @groupBuyDeadlineLabel.
  ///
  /// In pt, this message translates to:
  /// **'Prazo para entrar'**
  String get groupBuyDeadlineLabel;

  /// No description provided for @groupBuyPickDate.
  ///
  /// In pt, this message translates to:
  /// **'Escolher data'**
  String get groupBuyPickDate;

  /// No description provided for @groupBuyTiersLabel.
  ///
  /// In pt, this message translates to:
  /// **'Faixas de preço'**
  String get groupBuyTiersLabel;

  /// No description provided for @groupBuyTiersHint.
  ///
  /// In pt, this message translates to:
  /// **'A partir de quantas unidades, e o preço de cada. Quanto mais gente, menor o preço.'**
  String get groupBuyTiersHint;

  /// No description provided for @groupBuyTierMin.
  ///
  /// In pt, this message translates to:
  /// **'A partir de'**
  String get groupBuyTierMin;

  /// No description provided for @groupBuyTierPrice.
  ///
  /// In pt, this message translates to:
  /// **'Preço de cada'**
  String get groupBuyTierPrice;

  /// No description provided for @groupBuyAddTier.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar faixa'**
  String get groupBuyAddTier;

  /// No description provided for @groupBuyPublish.
  ///
  /// In pt, this message translates to:
  /// **'Abrir compra coletiva'**
  String get groupBuyPublish;

  /// No description provided for @groupBuyCreated.
  ///
  /// In pt, this message translates to:
  /// **'Compra coletiva aberta.'**
  String get groupBuyCreated;

  /// No description provided for @groupBuyInvalidForm.
  ///
  /// In pt, this message translates to:
  /// **'Confira os campos: meta, prazo e pelo menos uma faixa com preço.'**
  String get groupBuyInvalidForm;

  /// No description provided for @groupBuyPricesMustDrop.
  ///
  /// In pt, this message translates to:
  /// **'O preço não pode subir quando a quantidade aumenta.'**
  String get groupBuyPricesMustDrop;

  /// No description provided for @groupBuyActionError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível concluir. Tente de novo.'**
  String get groupBuyActionError;

  /// No description provided for @groupBuyTierHeader.
  ///
  /// In pt, this message translates to:
  /// **'{count}+ {unit}'**
  String groupBuyTierHeader(String count, String unit);

  /// No description provided for @groupBuyDecrease.
  ///
  /// In pt, this message translates to:
  /// **'Diminuir quantidade'**
  String get groupBuyDecrease;

  /// No description provided for @groupBuyIncrease.
  ///
  /// In pt, this message translates to:
  /// **'Aumentar quantidade'**
  String get groupBuyIncrease;

  /// No description provided for @groupBuyInvalidDeadline.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um prazo entre amanhã e 180 dias.'**
  String get groupBuyInvalidDeadline;

  /// No description provided for @groupBuyRepeatLabel.
  ///
  /// In pt, this message translates to:
  /// **'A compra se repete?'**
  String get groupBuyRepeatLabel;

  /// No description provided for @groupBuyRepeatNone.
  ///
  /// In pt, this message translates to:
  /// **'Não se repete'**
  String get groupBuyRepeatNone;

  /// No description provided for @groupBuyRepeatWeekly.
  ///
  /// In pt, this message translates to:
  /// **'Toda semana'**
  String get groupBuyRepeatWeekly;

  /// No description provided for @groupBuyRepeatBiweekly.
  ///
  /// In pt, this message translates to:
  /// **'A cada 2 semanas'**
  String get groupBuyRepeatBiweekly;

  /// No description provided for @groupBuyRepeatFourWeeks.
  ///
  /// In pt, this message translates to:
  /// **'A cada 4 semanas'**
  String get groupBuyRepeatFourWeeks;

  /// No description provided for @groupBuyRepeatHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando esta rodada fechar, a próxima abre com as mesmas condições. Quem entrou decide de novo se participa.'**
  String get groupBuyRepeatHint;

  /// No description provided for @groupBuyRepeatChangedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Repetição atualizada.'**
  String get groupBuyRepeatChangedMsg;

  /// No description provided for @groupBuyNextRound.
  ///
  /// In pt, this message translates to:
  /// **'Ver a próxima rodada'**
  String get groupBuyNextRound;

  /// No description provided for @groupBuyPickup.
  ///
  /// In pt, this message translates to:
  /// **'Retirada: {pickup}'**
  String groupBuyPickup(String pickup);

  /// No description provided for @groupBuyPickupLabel.
  ///
  /// In pt, this message translates to:
  /// **'Onde e quando retirar (opcional)'**
  String get groupBuyPickupLabel;

  /// No description provided for @groupBuyPickupHint.
  ///
  /// In pt, this message translates to:
  /// **'Só quem entrar na compra vê.'**
  String get groupBuyPickupHint;

  /// No description provided for @groupBuyPickupAdd.
  ///
  /// In pt, this message translates to:
  /// **'Dizer onde e quando retirar'**
  String get groupBuyPickupAdd;

  /// No description provided for @groupBuyPickupChange.
  ///
  /// In pt, this message translates to:
  /// **'Mudar onde e quando retirar'**
  String get groupBuyPickupChange;

  /// No description provided for @groupBuyPickupSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar a retirada'**
  String get groupBuyPickupSave;

  /// No description provided for @groupBuyPickupSavedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Retirada atualizada.'**
  String get groupBuyPickupSavedMsg;

  /// No description provided for @groupBuyRequestDelivery.
  ///
  /// In pt, this message translates to:
  /// **'Pedir para um vizinho trazer'**
  String get groupBuyRequestDelivery;

  /// No description provided for @groupBuyDeliveryPickup.
  ///
  /// In pt, this message translates to:
  /// **'Com {name}, que organizou a compra'**
  String groupBuyDeliveryPickup(String name);

  /// No description provided for @groupBuyDeliveryNotice.
  ///
  /// In pt, this message translates to:
  /// **'Todo o território vê este pedido enquanto ele está aberto. Passe o local da retirada só a quem aceitar levar.'**
  String get groupBuyDeliveryNotice;

  /// No description provided for @groupBuyItems.
  ///
  /// In pt, this message translates to:
  /// **'Nesta rodada: {items}.'**
  String groupBuyItems(String items);

  /// No description provided for @groupBuyNextItemsTitle.
  ///
  /// In pt, this message translates to:
  /// **'O que vem na próxima rodada?'**
  String get groupBuyNextItemsTitle;

  /// No description provided for @groupBuyNextItemsHint.
  ///
  /// In pt, this message translates to:
  /// **'Marque quantos quiser. Vem o que pelo menos metade de quem votou escolher; se nada chegar lá, os mais votados.'**
  String get groupBuyNextItemsHint;

  /// No description provided for @groupBuyNextItemsJoinFirst.
  ///
  /// In pt, this message translates to:
  /// **'Entre na compra para votar.'**
  String get groupBuyNextItemsJoinFirst;

  /// No description provided for @groupBuyNextItemsClosed.
  ///
  /// In pt, this message translates to:
  /// **'A votação desta rodada terminou.'**
  String get groupBuyNextItemsClosed;

  /// No description provided for @groupBuyNextItemsVotedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Seu voto foi salvo.'**
  String get groupBuyNextItemsVotedMsg;

  /// No description provided for @groupBuyNextItemsAsk.
  ///
  /// In pt, this message translates to:
  /// **'Perguntar o que vem na próxima'**
  String get groupBuyNextItemsAsk;

  /// No description provided for @groupBuyNextItemsChange.
  ///
  /// In pt, this message translates to:
  /// **'Mudar os itens da votação'**
  String get groupBuyNextItemsChange;

  /// No description provided for @groupBuyNextItemsAskHint.
  ///
  /// In pt, this message translates to:
  /// **'Liste só o que você consegue trazer pelo mesmo preço. Quem entrou na compra vota.'**
  String get groupBuyNextItemsAskHint;

  /// No description provided for @groupBuyNextItemsField.
  ///
  /// In pt, this message translates to:
  /// **'Um item por linha (de 2 a 10)'**
  String get groupBuyNextItemsField;

  /// No description provided for @groupBuyNextItemsInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Escreva de 2 a 10 itens diferentes, um por linha, com até 60 letras cada.'**
  String get groupBuyNextItemsInvalid;

  /// No description provided for @groupBuyNextItemsSave.
  ///
  /// In pt, this message translates to:
  /// **'Abrir a votação'**
  String get groupBuyNextItemsSave;

  /// No description provided for @groupBuyNextItemsSavedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Votação aberta para quem entrou.'**
  String get groupBuyNextItemsSavedMsg;

  /// No description provided for @groupBuyNextItemsRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar a votação'**
  String get groupBuyNextItemsRemove;

  /// No description provided for @groupBuyNextItemsRemovedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Votação tirada.'**
  String get groupBuyNextItemsRemovedMsg;

  /// No description provided for @groupBuyNextItemVotes.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =0{nenhum voto} =1{1 voto} other{{count} votos}}'**
  String groupBuyNextItemVotes(int count);

  /// No description provided for @groupBuyNextItemsVoters.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =0{Ninguém votou ainda.} =1{1 pessoa votou.} other{{count} pessoas votaram.}}'**
  String groupBuyNextItemsVoters(int count);

  /// No description provided for @staysLead.
  ///
  /// In pt, this message translates to:
  /// **'Estadias com quem é do território. Você pede, quem hospeda aprova, e o pagamento é combinado direto com essa pessoa: o app ainda não cobra pela estadia.'**
  String get staysLead;

  /// No description provided for @staysTabExplore.
  ///
  /// In pt, this message translates to:
  /// **'Explorar'**
  String get staysTabExplore;

  /// No description provided for @staysTabTrips.
  ///
  /// In pt, this message translates to:
  /// **'Reservas'**
  String get staysTabTrips;

  /// No description provided for @staysTabHosting.
  ///
  /// In pt, this message translates to:
  /// **'Hospedar'**
  String get staysTabHosting;

  /// No description provided for @staysEmptyExplore.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma hospedagem por aqui ainda'**
  String get staysEmptyExplore;

  /// No description provided for @staysEmptyExploreHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando moradores abrirem as portas, elas aparecem aqui.'**
  String get staysEmptyExploreHint;

  /// No description provided for @staysEmptyTrips.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não pediu nenhuma estadia'**
  String get staysEmptyTrips;

  /// No description provided for @staysEmptyHosting.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não hospeda'**
  String get staysEmptyHosting;

  /// No description provided for @staysEmptyHostingHint.
  ///
  /// In pt, this message translates to:
  /// **'Anuncie uma casa, um quarto, uma cama ou um camping. A hospedagem só aparece para membros do território.'**
  String get staysEmptyHostingHint;

  /// No description provided for @stayHostCta.
  ///
  /// In pt, this message translates to:
  /// **'Anunciar hospedagem'**
  String get stayHostCta;

  /// No description provided for @stayOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores verificados hospedam. Visitantes podem pedir estadias.'**
  String get stayOnlyResidents;

  /// No description provided for @stayRequestsReceived.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos recebidos'**
  String get stayRequestsReceived;

  /// No description provided for @stayNoRequestsReceived.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum pedido por enquanto.'**
  String get stayNoRequestsReceived;

  /// No description provided for @stayMyListings.
  ///
  /// In pt, this message translates to:
  /// **'Minhas hospedagens'**
  String get stayMyListings;

  /// No description provided for @stayKindWholeHome.
  ///
  /// In pt, this message translates to:
  /// **'Casa inteira'**
  String get stayKindWholeHome;

  /// No description provided for @stayKindPrivateRoom.
  ///
  /// In pt, this message translates to:
  /// **'Quarto privativo'**
  String get stayKindPrivateRoom;

  /// No description provided for @stayKindSharedRoom.
  ///
  /// In pt, this message translates to:
  /// **'Cama em quarto compartilhado'**
  String get stayKindSharedRoom;

  /// No description provided for @stayKindCamping.
  ///
  /// In pt, this message translates to:
  /// **'Camping'**
  String get stayKindCamping;

  /// No description provided for @stayPaused.
  ///
  /// In pt, this message translates to:
  /// **'Pausada'**
  String get stayPaused;

  /// No description provided for @stayNight.
  ///
  /// In pt, this message translates to:
  /// **'noite'**
  String get stayNight;

  /// No description provided for @stayBook.
  ///
  /// In pt, this message translates to:
  /// **'Reservar'**
  String get stayBook;

  /// No description provided for @stayGuestsUpTo.
  ///
  /// In pt, this message translates to:
  /// **'até {count} hóspedes'**
  String stayGuestsUpTo(String count);

  /// No description provided for @stayStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Esperando resposta'**
  String get stayStatusPending;

  /// No description provided for @stayStatusAccepted.
  ///
  /// In pt, this message translates to:
  /// **'Aceita'**
  String get stayStatusAccepted;

  /// No description provided for @stayStatusDeclined.
  ///
  /// In pt, this message translates to:
  /// **'Recusada'**
  String get stayStatusDeclined;

  /// No description provided for @stayStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get stayStatusCancelled;

  /// No description provided for @stayGuestLabel.
  ///
  /// In pt, this message translates to:
  /// **'Hóspede: {name}'**
  String stayGuestLabel(String name);

  /// No description provided for @stayHostLabel.
  ///
  /// In pt, this message translates to:
  /// **'Anfitrião: {name}'**
  String stayHostLabel(String name);

  /// No description provided for @stayNights.
  ///
  /// In pt, this message translates to:
  /// **'{count} noites'**
  String stayNights(String count);

  /// No description provided for @stayGuests.
  ///
  /// In pt, this message translates to:
  /// **'Hóspedes'**
  String get stayGuests;

  /// No description provided for @stayTotal.
  ///
  /// In pt, this message translates to:
  /// **'Total'**
  String get stayTotal;

  /// No description provided for @stayAccept.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar'**
  String get stayAccept;

  /// No description provided for @stayDecline.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get stayDecline;

  /// No description provided for @stayDeclineAsk.
  ///
  /// In pt, this message translates to:
  /// **'Recusar este pedido? A pessoa é avisada.'**
  String get stayDeclineAsk;

  /// No description provided for @stayCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar estadia'**
  String get stayCancel;

  /// No description provided for @stayCancelAsk.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar esta estadia? A outra pessoa é avisada e as datas ficam livres.'**
  String get stayCancelAsk;

  /// No description provided for @stayAcceptedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Estadia aceita. As datas ficaram ocupadas.'**
  String get stayAcceptedMsg;

  /// No description provided for @stayDeclinedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Pedido recusado.'**
  String get stayDeclinedMsg;

  /// No description provided for @stayCancelledMsg.
  ///
  /// In pt, this message translates to:
  /// **'Estadia cancelada.'**
  String get stayCancelledMsg;

  /// No description provided for @stayDatesTaken.
  ///
  /// In pt, this message translates to:
  /// **'Essas noites já estão ocupadas. Escolha outras datas.'**
  String get stayDatesTaken;

  /// No description provided for @stayActionError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível concluir. Tente de novo.'**
  String get stayActionError;

  /// No description provided for @stayRequestSent.
  ///
  /// In pt, this message translates to:
  /// **'Pedido enviado. {name} vai responder.'**
  String stayRequestSent(String name);

  /// No description provided for @stayRequestConflict.
  ///
  /// In pt, this message translates to:
  /// **'As datas foram ocupadas ou você já tem um pedido esperando resposta aqui.'**
  String get stayRequestConflict;

  /// No description provided for @stayJourneyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Reservar estadia'**
  String get stayJourneyTitle;

  /// No description provided for @stayJourneySend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar pedido'**
  String get stayJourneySend;

  /// No description provided for @stayJourneyWhen.
  ///
  /// In pt, this message translates to:
  /// **'Quando você vem?'**
  String get stayJourneyWhen;

  /// No description provided for @stayJourneyWho.
  ///
  /// In pt, this message translates to:
  /// **'Quantas pessoas?'**
  String get stayJourneyWho;

  /// No description provided for @stayJourneyReview.
  ///
  /// In pt, this message translates to:
  /// **'Revise o pedido'**
  String get stayJourneyReview;

  /// No description provided for @stayCheckIn.
  ///
  /// In pt, this message translates to:
  /// **'Entrada'**
  String get stayCheckIn;

  /// No description provided for @stayChangeDate.
  ///
  /// In pt, this message translates to:
  /// **'Trocar'**
  String get stayChangeDate;

  /// No description provided for @stayNightsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Noites'**
  String get stayNightsLabel;

  /// No description provided for @stayFewerNights.
  ///
  /// In pt, this message translates to:
  /// **'Menos noites'**
  String get stayFewerNights;

  /// No description provided for @stayMoreNights.
  ///
  /// In pt, this message translates to:
  /// **'Mais noites'**
  String get stayMoreNights;

  /// No description provided for @stayFewerGuests.
  ///
  /// In pt, this message translates to:
  /// **'Menos pessoas'**
  String get stayFewerGuests;

  /// No description provided for @stayMoreGuests.
  ///
  /// In pt, this message translates to:
  /// **'Mais pessoas'**
  String get stayMoreGuests;

  /// No description provided for @stayCheckOutOn.
  ///
  /// In pt, this message translates to:
  /// **'Saída: {date}'**
  String stayCheckOutOn(String date);

  /// No description provided for @stayMinNights.
  ///
  /// In pt, this message translates to:
  /// **'Mínimo de {count} noites'**
  String stayMinNights(String count);

  /// No description provided for @stayVerifiedResident.
  ///
  /// In pt, this message translates to:
  /// **'Morador verificado'**
  String get stayVerifiedResident;

  /// No description provided for @stayMessageLabel.
  ///
  /// In pt, this message translates to:
  /// **'Recado para quem hospeda (opcional)'**
  String get stayMessageLabel;

  /// No description provided for @stayPaymentNotice.
  ///
  /// In pt, this message translates to:
  /// **'O pagamento é combinado direto com {name} (Pix ou dinheiro). O app ainda não cobra pela estadia.'**
  String stayPaymentNotice(String name);

  /// No description provided for @stayNewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Anunciar hospedagem'**
  String get stayNewTitle;

  /// No description provided for @stayEditTitle.
  ///
  /// In pt, this message translates to:
  /// **'Editar hospedagem'**
  String get stayEditTitle;

  /// No description provided for @stayTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Nome da hospedagem'**
  String get stayTitleLabel;

  /// No description provided for @stayDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'Como é o lugar'**
  String get stayDescriptionLabel;

  /// No description provided for @stayPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Preço por noite'**
  String get stayPriceLabel;

  /// No description provided for @stayMaxGuestsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Cabem quantas pessoas'**
  String get stayMaxGuestsLabel;

  /// No description provided for @stayMinNightsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Mínimo de noites'**
  String get stayMinNightsLabel;

  /// No description provided for @stayRulesLabel.
  ///
  /// In pt, this message translates to:
  /// **'Regras da casa (opcional)'**
  String get stayRulesLabel;

  /// No description provided for @stayMapView.
  ///
  /// In pt, this message translates to:
  /// **'Mapa'**
  String get stayMapView;

  /// No description provided for @stayListView.
  ///
  /// In pt, this message translates to:
  /// **'Lista'**
  String get stayListView;

  /// No description provided for @staySearchHere.
  ///
  /// In pt, this message translates to:
  /// **'Buscar nesta área'**
  String get staySearchHere;

  /// No description provided for @stayMapOne.
  ///
  /// In pt, this message translates to:
  /// **'1 hospedagem nesta área'**
  String get stayMapOne;

  /// No description provided for @stayMapCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} hospedagens nesta área'**
  String stayMapCount(String count);

  /// No description provided for @stayMapEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma hospedagem marcada aqui. Mova o mapa ou veja a lista.'**
  String get stayMapEmpty;

  /// No description provided for @stayMapMore.
  ///
  /// In pt, this message translates to:
  /// **'Há mais hospedagens aqui. Aproxime o mapa para ver todas.'**
  String get stayMapMore;

  /// No description provided for @staySearchCta.
  ///
  /// In pt, this message translates to:
  /// **'Quando e quantas pessoas?'**
  String get staySearchCta;

  /// No description provided for @staySearchDates.
  ///
  /// In pt, this message translates to:
  /// **'Usar estas datas'**
  String get staySearchDates;

  /// No description provided for @staySearchDatesHelp.
  ///
  /// In pt, this message translates to:
  /// **'Escolha a entrada e a saída'**
  String get staySearchDatesHelp;

  /// No description provided for @staySearchAnyDates.
  ///
  /// In pt, this message translates to:
  /// **'Qualquer data'**
  String get staySearchAnyDates;

  /// No description provided for @staySearchBadDates.
  ///
  /// In pt, this message translates to:
  /// **'Escolha de 1 a 60 noites.'**
  String get staySearchBadDates;

  /// No description provided for @staySearchPerson.
  ///
  /// In pt, this message translates to:
  /// **'1 pessoa'**
  String get staySearchPerson;

  /// No description provided for @staySearchPeople.
  ///
  /// In pt, this message translates to:
  /// **'{count} pessoas'**
  String staySearchPeople(String count);

  /// No description provided for @staySearchApply.
  ///
  /// In pt, this message translates to:
  /// **'Ver hospedagens'**
  String get staySearchApply;

  /// No description provided for @staySearchClear.
  ///
  /// In pt, this message translates to:
  /// **'Limpar a busca'**
  String get staySearchClear;

  /// No description provided for @staySearchEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nada livre para essa busca'**
  String get staySearchEmpty;

  /// No description provided for @staySearchEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'Mude as datas, o número de pessoas ou o que o lugar precisa ter.'**
  String get staySearchEmptyHint;

  /// No description provided for @stayMapEmptySearch.
  ///
  /// In pt, this message translates to:
  /// **'Nada livre aqui para essa busca. Mova o mapa ou mude as datas.'**
  String get stayMapEmptySearch;

  /// No description provided for @stayWhere.
  ///
  /// In pt, this message translates to:
  /// **'Onde fica'**
  String get stayWhere;

  /// No description provided for @stayRegionGuest.
  ///
  /// In pt, this message translates to:
  /// **'Região aproximada, num raio de {radius}. O ponto exato aparece quando a estadia for aceita.'**
  String stayRegionGuest(String radius);

  /// No description provided for @stayRegionHost.
  ///
  /// In pt, this message translates to:
  /// **'Só você vê o ponto exato. Quem procura vê uma região de {radius} de raio.'**
  String stayRegionHost(String radius);

  /// No description provided for @stayNoPlaceHost.
  ///
  /// In pt, this message translates to:
  /// **'Sem lugar no mapa, esta hospedagem só aparece na lista. Marque o lugar em Editar.'**
  String get stayNoPlaceHost;

  /// No description provided for @stayPlaceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Lugar no mapa'**
  String get stayPlaceLabel;

  /// No description provided for @stayPlaceHint.
  ///
  /// In pt, this message translates to:
  /// **'Marque para quem busca pelo mapa encontrar a hospedagem.'**
  String get stayPlaceHint;

  /// No description provided for @stayMarkPlace.
  ///
  /// In pt, this message translates to:
  /// **'Marcar no mapa'**
  String get stayMarkPlace;

  /// No description provided for @stayChangePlace.
  ///
  /// In pt, this message translates to:
  /// **'Mudar o lugar'**
  String get stayChangePlace;

  /// No description provided for @stayRemovePlace.
  ///
  /// In pt, this message translates to:
  /// **'Tirar do mapa'**
  String get stayRemovePlace;

  /// No description provided for @stayPickTitle.
  ///
  /// In pt, this message translates to:
  /// **'Onde fica a hospedagem'**
  String get stayPickTitle;

  /// No description provided for @stayPickHint.
  ///
  /// In pt, this message translates to:
  /// **'Mova o mapa até o pino ficar no lugar.'**
  String get stayPickHint;

  /// No description provided for @stayRadiusLabel.
  ///
  /// In pt, this message translates to:
  /// **'Região mostrada: raio de {radius}'**
  String stayRadiusLabel(String radius);

  /// No description provided for @stayRadiusHint.
  ///
  /// In pt, this message translates to:
  /// **'Quem procura vê um círculo deste tamanho, deslocado de propósito. O ponto exato só aparece para quem tiver a estadia aceita.'**
  String get stayRadiusHint;

  /// No description provided for @stayUsePoint.
  ///
  /// In pt, this message translates to:
  /// **'Usar este lugar'**
  String get stayUsePoint;

  /// No description provided for @stayLocationFailed.
  ///
  /// In pt, this message translates to:
  /// **'A hospedagem foi salva, mas o lugar no mapa não. Tente de novo em Editar.'**
  String get stayLocationFailed;

  /// No description provided for @stayPrivacyNote.
  ///
  /// In pt, this message translates to:
  /// **'O ponto exato só aparece para quem tiver a estadia aceita. A chegada vocês combinam pela conversa.'**
  String get stayPrivacyNote;

  /// No description provided for @stayPublish.
  ///
  /// In pt, this message translates to:
  /// **'Publicar hospedagem'**
  String get stayPublish;

  /// No description provided for @stayInvalidForm.
  ///
  /// In pt, this message translates to:
  /// **'Preencha o nome e um preço por noite válido.'**
  String get stayInvalidForm;

  /// No description provided for @stayCreated.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem publicada.'**
  String get stayCreated;

  /// No description provided for @staySaved.
  ///
  /// In pt, this message translates to:
  /// **'Alterações salvas.'**
  String get staySaved;

  /// No description provided for @stayAmenitiesTitle.
  ///
  /// In pt, this message translates to:
  /// **'O que o lugar tem'**
  String get stayAmenitiesTitle;

  /// No description provided for @stayAmenitiesSearch.
  ///
  /// In pt, this message translates to:
  /// **'O lugar precisa ter'**
  String get stayAmenitiesSearch;

  /// No description provided for @stayAmenityWifi.
  ///
  /// In pt, this message translates to:
  /// **'Wi-Fi'**
  String get stayAmenityWifi;

  /// No description provided for @stayAmenityKitchen.
  ///
  /// In pt, this message translates to:
  /// **'Cozinha'**
  String get stayAmenityKitchen;

  /// No description provided for @stayAmenityPets.
  ///
  /// In pt, this message translates to:
  /// **'Aceita animais'**
  String get stayAmenityPets;

  /// No description provided for @stayAmenityParking.
  ///
  /// In pt, this message translates to:
  /// **'Estacionamento'**
  String get stayAmenityParking;

  /// No description provided for @stayAmenityWashing.
  ///
  /// In pt, this message translates to:
  /// **'Máquina de lavar'**
  String get stayAmenityWashing;

  /// No description provided for @stayAmenityAir.
  ///
  /// In pt, this message translates to:
  /// **'Ar-condicionado'**
  String get stayAmenityAir;

  /// No description provided for @stayAmenityStepFree.
  ///
  /// In pt, this message translates to:
  /// **'Entrada sem degraus'**
  String get stayAmenityStepFree;

  /// No description provided for @staySave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar hospedagem'**
  String get staySave;

  /// No description provided for @stayUnsave.
  ///
  /// In pt, this message translates to:
  /// **'Tirar das salvas'**
  String get stayUnsave;

  /// No description provided for @staySavedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem salva. Está em Explorar › Salvas.'**
  String get staySavedMsg;

  /// No description provided for @stayUnsavedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem tirada das salvas.'**
  String get stayUnsavedMsg;

  /// No description provided for @staysSavedFilter.
  ///
  /// In pt, this message translates to:
  /// **'Salvas'**
  String get staysSavedFilter;

  /// No description provided for @staysEmptySaved.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma hospedagem salva'**
  String get staysEmptySaved;

  /// No description provided for @staysEmptySavedHint.
  ///
  /// In pt, this message translates to:
  /// **'Toque no marcador de uma hospedagem para guardar aqui. Só você vê.'**
  String get staysEmptySavedHint;

  /// No description provided for @stayRules.
  ///
  /// In pt, this message translates to:
  /// **'Regras da casa'**
  String get stayRules;

  /// No description provided for @stayBooked.
  ///
  /// In pt, this message translates to:
  /// **'Datas ocupadas'**
  String get stayBooked;

  /// No description provided for @stayNoBooked.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma data ocupada.'**
  String get stayNoBooked;

  /// No description provided for @stayBlockDates.
  ///
  /// In pt, this message translates to:
  /// **'Bloquear datas'**
  String get stayBlockDates;

  /// No description provided for @stayBlockHelp.
  ///
  /// In pt, this message translates to:
  /// **'Primeira e última noite bloqueadas'**
  String get stayBlockHelp;

  /// No description provided for @stayBlocked.
  ///
  /// In pt, this message translates to:
  /// **'Bloqueado por você'**
  String get stayBlocked;

  /// No description provided for @stayUnblock.
  ///
  /// In pt, this message translates to:
  /// **'Liberar'**
  String get stayUnblock;

  /// No description provided for @stayBlockedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Datas bloqueadas. Para os vizinhos, elas aparecem ocupadas.'**
  String get stayBlockedMsg;

  /// No description provided for @stayUnblockedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Datas liberadas.'**
  String get stayUnblockedMsg;

  /// No description provided for @stayBlockConflict.
  ///
  /// In pt, this message translates to:
  /// **'Já tem uma estadia aceita nessas noites. Combine com o hóspede antes de bloquear.'**
  String get stayBlockConflict;

  /// No description provided for @stayEdit.
  ///
  /// In pt, this message translates to:
  /// **'Editar hospedagem'**
  String get stayEdit;

  /// No description provided for @stayPause.
  ///
  /// In pt, this message translates to:
  /// **'Pausar hospedagem'**
  String get stayPause;

  /// No description provided for @stayResume.
  ///
  /// In pt, this message translates to:
  /// **'Reativar hospedagem'**
  String get stayResume;

  /// No description provided for @stayPausedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem pausada. Ela some da lista.'**
  String get stayPausedMsg;

  /// No description provided for @stayResumedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem reativada.'**
  String get stayResumedMsg;

  /// No description provided for @stayGuestsUpToOne.
  ///
  /// In pt, this message translates to:
  /// **'até 1 hóspede'**
  String get stayGuestsUpToOne;

  /// No description provided for @stayOneNight.
  ///
  /// In pt, this message translates to:
  /// **'1 noite'**
  String get stayOneNight;

  /// No description provided for @stayNoDates.
  ///
  /// In pt, this message translates to:
  /// **'Não há datas livres nos próximos 12 meses. Converse com quem hospeda.'**
  String get stayNoDates;

  /// No description provided for @stayCleaningLabel.
  ///
  /// In pt, this message translates to:
  /// **'Taxa de limpeza (opcional)'**
  String get stayCleaningLabel;

  /// No description provided for @stayCleaningHint.
  ///
  /// In pt, this message translates to:
  /// **'Cobrada uma vez por estadia, somada ao total.'**
  String get stayCleaningHint;

  /// No description provided for @stayCleaning.
  ///
  /// In pt, this message translates to:
  /// **'Limpeza'**
  String get stayCleaning;

  /// No description provided for @stayCleaningPlus.
  ///
  /// In pt, this message translates to:
  /// **'+ {price} de limpeza'**
  String stayCleaningPlus(String price);

  /// No description provided for @stayWeekPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Preço por noite, 7 noites ou mais (opcional)'**
  String get stayWeekPriceLabel;

  /// No description provided for @stayMonthPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Preço por noite, 28 noites ou mais (opcional)'**
  String get stayMonthPriceLabel;

  /// No description provided for @stayLongStayHint.
  ///
  /// In pt, this message translates to:
  /// **'Menor que o preço por noite. Vale para a estadia inteira.'**
  String get stayLongStayHint;

  /// No description provided for @stayLongStayInvalid.
  ///
  /// In pt, this message translates to:
  /// **'O preço para quem fica mais precisa ser menor que o preço por noite.'**
  String get stayLongStayInvalid;

  /// No description provided for @stayPriceFromNights.
  ///
  /// In pt, this message translates to:
  /// **'{price} / noite a partir de {nights} noites'**
  String stayPriceFromNights(String price, String nights);

  /// No description provided for @stayInstantLabel.
  ///
  /// In pt, this message translates to:
  /// **'Reserva automática'**
  String get stayInstantLabel;

  /// No description provided for @stayInstantHint.
  ///
  /// In pt, this message translates to:
  /// **'Com as datas livres, o pedido já entra aceito, sem você precisar responder.'**
  String get stayInstantHint;

  /// No description provided for @stayInstantBadge.
  ///
  /// In pt, this message translates to:
  /// **'Reserva automática'**
  String get stayInstantBadge;

  /// No description provided for @stayInstantNotice.
  ///
  /// In pt, this message translates to:
  /// **'Esta hospedagem tem reserva automática: com as datas livres, a estadia já fica confirmada.'**
  String get stayInstantNotice;

  /// No description provided for @stayInstantRulesHint.
  ///
  /// In pt, this message translates to:
  /// **'Se quiser, diga quando ela vale. O pedido que não cumprir espera a sua resposta.'**
  String get stayInstantRulesHint;

  /// No description provided for @stayInstantMaxNightsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Até quantas noites (opcional)'**
  String get stayInstantMaxNightsLabel;

  /// No description provided for @stayInstantNoticeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Dias de antecedência (opcional)'**
  String get stayInstantNoticeLabel;

  /// No description provided for @stayInstantVerifiedLabel.
  ///
  /// In pt, this message translates to:
  /// **'Só para quem tem a identidade verificada'**
  String get stayInstantVerifiedLabel;

  /// No description provided for @stayInstantRulesInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Na reserva automática, use de 1 a 60 noites e de 1 a 180 dias de antecedência.'**
  String get stayInstantRulesInvalid;

  /// No description provided for @stayInstantOnlyFor.
  ///
  /// In pt, this message translates to:
  /// **'Reserva automática só para: {rules}. Os outros pedidos esperam a resposta de {name}.'**
  String stayInstantOnlyFor(String rules, String name);

  /// No description provided for @stayInstantRuleNights.
  ///
  /// In pt, this message translates to:
  /// **'estadias de até {nights}'**
  String stayInstantRuleNights(String nights);

  /// No description provided for @stayInstantRuleNoticeOne.
  ///
  /// In pt, this message translates to:
  /// **'pedidos com pelo menos 1 dia de antecedência'**
  String get stayInstantRuleNoticeOne;

  /// No description provided for @stayInstantRuleNotice.
  ///
  /// In pt, this message translates to:
  /// **'pedidos com pelo menos {days} dias de antecedência'**
  String stayInstantRuleNotice(String days);

  /// No description provided for @stayInstantRuleVerified.
  ///
  /// In pt, this message translates to:
  /// **'quem tem a identidade verificada'**
  String get stayInstantRuleVerified;

  /// No description provided for @stayInstantOutside.
  ///
  /// In pt, this message translates to:
  /// **'Este pedido fica fora das regras da reserva automática: espera a resposta de {name}.'**
  String stayInstantOutside(String name);

  /// No description provided for @stayInstantIfVerified.
  ///
  /// In pt, this message translates to:
  /// **'Se a sua identidade estiver verificada, a estadia já fica confirmada. Se não, o pedido espera a resposta de {name}.'**
  String stayInstantIfVerified(String name);

  /// No description provided for @stayJourneyBook.
  ///
  /// In pt, this message translates to:
  /// **'Reservar'**
  String get stayJourneyBook;

  /// No description provided for @stayBookedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Reserva confirmada. {name} foi avisado.'**
  String stayBookedMsg(String name);

  /// No description provided for @stayInstructionsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Instruções de chegada (privadas)'**
  String get stayInstructionsLabel;

  /// No description provided for @stayInstructionsHint.
  ///
  /// In pt, this message translates to:
  /// **'Código da fechadura, Wi-Fi, onde pegar a chave. Só o hóspede confirmado vê, a partir de 2 dias antes da entrada.'**
  String get stayInstructionsHint;

  /// No description provided for @stayInstructionsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como chegar'**
  String get stayInstructionsTitle;

  /// No description provided for @stayCheckInAction.
  ///
  /// In pt, this message translates to:
  /// **'Fazer check-in'**
  String get stayCheckInAction;

  /// No description provided for @stayCheckOutAction.
  ///
  /// In pt, this message translates to:
  /// **'Fazer check-out'**
  String get stayCheckOutAction;

  /// No description provided for @stayCheckOutAsk.
  ///
  /// In pt, this message translates to:
  /// **'Marcar a saída desta estadia? A outra pessoa é avisada.'**
  String get stayCheckOutAsk;

  /// No description provided for @stayCheckedInMsg.
  ///
  /// In pt, this message translates to:
  /// **'Check-in feito. Boa estadia!'**
  String get stayCheckedInMsg;

  /// No description provided for @stayCheckedOutMsg.
  ///
  /// In pt, this message translates to:
  /// **'Check-out feito.'**
  String get stayCheckedOutMsg;

  /// No description provided for @stayStatusInStay.
  ///
  /// In pt, this message translates to:
  /// **'Hospedado agora'**
  String get stayStatusInStay;

  /// No description provided for @stayStatusFinished.
  ///
  /// In pt, this message translates to:
  /// **'Concluída'**
  String get stayStatusFinished;

  /// No description provided for @demandFilterAll.
  ///
  /// In pt, this message translates to:
  /// **'Tudo'**
  String get demandFilterAll;

  /// No description provided for @demandFilterNeeds.
  ///
  /// In pt, this message translates to:
  /// **'Demandas'**
  String get demandFilterNeeds;

  /// No description provided for @demandFilterOffers.
  ///
  /// In pt, this message translates to:
  /// **'Ofertas'**
  String get demandFilterOffers;

  /// No description provided for @demandFilterOpen.
  ///
  /// In pt, this message translates to:
  /// **'Filtrar'**
  String get demandFilterOpen;

  /// No description provided for @demandFilterTitle.
  ///
  /// In pt, this message translates to:
  /// **'Filtrar demandas'**
  String get demandFilterTitle;

  /// No description provided for @demandFilterCategory.
  ///
  /// In pt, this message translates to:
  /// **'Categoria'**
  String get demandFilterCategory;

  /// No description provided for @demandFilterCategoryHint.
  ///
  /// In pt, this message translates to:
  /// **'Como está no pedido, ex.: Horta'**
  String get demandFilterCategoryHint;

  /// No description provided for @demandFilterMaxValue.
  ///
  /// In pt, this message translates to:
  /// **'Valor até'**
  String get demandFilterMaxValue;

  /// No description provided for @demandFilterDeadline.
  ///
  /// In pt, this message translates to:
  /// **'Prazo'**
  String get demandFilterDeadline;

  /// No description provided for @demandFilterAnyDeadline.
  ///
  /// In pt, this message translates to:
  /// **'Qualquer'**
  String get demandFilterAnyDeadline;

  /// No description provided for @demandFilterWithinDays.
  ///
  /// In pt, this message translates to:
  /// **'Próximos {days} dias'**
  String demandFilterWithinDays(String days);

  /// No description provided for @demandNeededByLabel.
  ///
  /// In pt, this message translates to:
  /// **'Precisa até quando? (opcional)'**
  String get demandNeededByLabel;

  /// No description provided for @demandNoDeadline.
  ///
  /// In pt, this message translates to:
  /// **'Sem prazo'**
  String get demandNoDeadline;

  /// No description provided for @demandFilterApply.
  ///
  /// In pt, this message translates to:
  /// **'Ver resultados'**
  String get demandFilterApply;

  /// No description provided for @demandsEmptyFiltered.
  ///
  /// In pt, this message translates to:
  /// **'Nada com esses filtros.'**
  String get demandsEmptyFiltered;

  /// No description provided for @demandsEmptyFilteredHint.
  ///
  /// In pt, this message translates to:
  /// **'Mude ou limpe os filtros para ver mais.'**
  String get demandsEmptyFilteredHint;

  /// No description provided for @demandOfferBadge.
  ///
  /// In pt, this message translates to:
  /// **'Oferta'**
  String get demandOfferBadge;

  /// No description provided for @demandDirectionNeed.
  ///
  /// In pt, this message translates to:
  /// **'Procuro'**
  String get demandDirectionNeed;

  /// No description provided for @demandDirectionOffer.
  ///
  /// In pt, this message translates to:
  /// **'Ofereço'**
  String get demandDirectionOffer;

  /// No description provided for @demandNewOfferTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nova oferta'**
  String get demandNewOfferTitle;

  /// No description provided for @demandOfferTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você oferece?'**
  String get demandOfferTitleLabel;

  /// No description provided for @demandPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Valor (opcional)'**
  String get demandPriceLabel;

  /// No description provided for @demandNoInterested.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém ainda'**
  String get demandNoInterested;

  /// No description provided for @demandOneInterested.
  ///
  /// In pt, this message translates to:
  /// **'1 interessado'**
  String get demandOneInterested;

  /// No description provided for @demandInterestedCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} interessados'**
  String demandInterestedCount(String count);

  /// No description provided for @demandInterestedTitle.
  ///
  /// In pt, this message translates to:
  /// **'Interessados'**
  String get demandInterestedTitle;

  /// No description provided for @demandYourInterest.
  ///
  /// In pt, this message translates to:
  /// **'Seu interesse'**
  String get demandYourInterest;

  /// No description provided for @demandInterest.
  ///
  /// In pt, this message translates to:
  /// **'Tenho interesse'**
  String get demandInterest;

  /// No description provided for @demandInterestHint.
  ///
  /// In pt, this message translates to:
  /// **'Conte o que você precisa; quem ofereceu escolhe com quem combinar.'**
  String get demandInterestHint;

  /// No description provided for @demandInterestMessageLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você precisa'**
  String get demandInterestMessageLabel;

  /// No description provided for @demandInterestSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar interesse'**
  String get demandInterestSend;

  /// No description provided for @demandInterestSent.
  ///
  /// In pt, this message translates to:
  /// **'Interesse enviado.'**
  String get demandInterestSent;

  /// No description provided for @demandPublishOffer.
  ///
  /// In pt, this message translates to:
  /// **'Publicar oferta'**
  String get demandPublishOffer;

  /// No description provided for @demandOfferPriceTerms.
  ///
  /// In pt, this message translates to:
  /// **'Por {amount}'**
  String demandOfferPriceTerms(String amount);

  /// No description provided for @mediaSectionTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fotos e vídeos'**
  String get mediaSectionTitle;

  /// No description provided for @mediaSectionHint.
  ///
  /// In pt, this message translates to:
  /// **'A primeira foto vira a capa. Até 10, com 1 vídeo.'**
  String get mediaSectionHint;

  /// No description provided for @mediaAdd.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get mediaAdd;

  /// No description provided for @mediaPickPhotos.
  ///
  /// In pt, this message translates to:
  /// **'Escolher fotos'**
  String get mediaPickPhotos;

  /// No description provided for @mediaPickVideo.
  ///
  /// In pt, this message translates to:
  /// **'Escolher vídeo'**
  String get mediaPickVideo;

  /// No description provided for @mediaTakePhoto.
  ///
  /// In pt, this message translates to:
  /// **'Tirar foto'**
  String get mediaTakePhoto;

  /// No description provided for @mediaRemove.
  ///
  /// In pt, this message translates to:
  /// **'Remover'**
  String get mediaRemove;

  /// No description provided for @mediaMakeCover.
  ///
  /// In pt, this message translates to:
  /// **'Usar como capa'**
  String get mediaMakeCover;

  /// No description provided for @mediaCoverBadge.
  ///
  /// In pt, this message translates to:
  /// **'Capa'**
  String get mediaCoverBadge;

  /// No description provided for @mediaVideo.
  ///
  /// In pt, this message translates to:
  /// **'Vídeo'**
  String get mediaVideo;

  /// No description provided for @mediaTooMany.
  ///
  /// In pt, this message translates to:
  /// **'Cabem até 10 fotos e vídeos.'**
  String get mediaTooMany;

  /// No description provided for @mediaOneVideo.
  ///
  /// In pt, this message translates to:
  /// **'Cabe 1 vídeo por anúncio.'**
  String get mediaOneVideo;

  /// No description provided for @mediaVideoTooBig.
  ///
  /// In pt, this message translates to:
  /// **'O vídeo passa de 50 MB. Escolha um mais curto.'**
  String get mediaVideoTooBig;

  /// No description provided for @mediaSaveFailed.
  ///
  /// In pt, this message translates to:
  /// **'Salvo, mas as fotos não subiram. Tente de novo editando.'**
  String get mediaSaveFailed;

  /// No description provided for @mediaVideoFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para tocar o vídeo.'**
  String get mediaVideoFailed;

  /// No description provided for @mediaClose.
  ///
  /// In pt, this message translates to:
  /// **'Fechar'**
  String get mediaClose;

  /// No description provided for @mediaOpen.
  ///
  /// In pt, this message translates to:
  /// **'Ver fotos e vídeos'**
  String get mediaOpen;

  /// No description provided for @mediaEdit.
  ///
  /// In pt, this message translates to:
  /// **'Fotos e vídeos'**
  String get mediaEdit;

  /// No description provided for @mediaSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar fotos'**
  String get mediaSave;

  /// No description provided for @mediaSaved.
  ///
  /// In pt, this message translates to:
  /// **'Fotos atualizadas.'**
  String get mediaSaved;

  /// No description provided for @mediaPosition.
  ///
  /// In pt, this message translates to:
  /// **'{current} de {total}'**
  String mediaPosition(String current, String total);

  /// No description provided for @receivingTitle.
  ///
  /// In pt, this message translates to:
  /// **'Receber pelo Arah'**
  String get receivingTitle;

  /// No description provided for @receivingLead.
  ///
  /// In pt, this message translates to:
  /// **'Diga para onde vai o dinheiro do que você vende, hospeda ou organiza. O Arah repassa o valor, já sem a taxa do território, para a sua chave Pix.'**
  String get receivingLead;

  /// No description provided for @receivingSettingsDetail.
  ///
  /// In pt, this message translates to:
  /// **'Para onde vai o dinheiro das suas vendas'**
  String get receivingSettingsDetail;

  /// No description provided for @receivingStatusActive.
  ///
  /// In pt, this message translates to:
  /// **'Pronto para receber'**
  String get receivingStatusActive;

  /// No description provided for @receivingStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Em análise'**
  String get receivingStatusPending;

  /// No description provided for @receivingStatusPendingBody.
  ///
  /// In pt, this message translates to:
  /// **'Seus dados estão guardados. Avisamos quando você puder receber pelo app.'**
  String get receivingStatusPendingBody;

  /// No description provided for @receivingStatusRejected.
  ///
  /// In pt, this message translates to:
  /// **'Não aprovado'**
  String get receivingStatusRejected;

  /// No description provided for @receivingStatusRejectedBody.
  ///
  /// In pt, this message translates to:
  /// **'Confira os dados e envie de novo.'**
  String get receivingStatusRejectedBody;

  /// No description provided for @receivingHolderLabel.
  ///
  /// In pt, this message translates to:
  /// **'Nome do titular'**
  String get receivingHolderLabel;

  /// No description provided for @receivingPerson.
  ///
  /// In pt, this message translates to:
  /// **'Pessoa física'**
  String get receivingPerson;

  /// No description provided for @receivingCompany.
  ///
  /// In pt, this message translates to:
  /// **'Empresa'**
  String get receivingCompany;

  /// No description provided for @receivingCpfLabel.
  ///
  /// In pt, this message translates to:
  /// **'CPF'**
  String get receivingCpfLabel;

  /// No description provided for @receivingCnpjLabel.
  ///
  /// In pt, this message translates to:
  /// **'CNPJ'**
  String get receivingCnpjLabel;

  /// No description provided for @receivingDocumentHint.
  ///
  /// In pt, this message translates to:
  /// **'Digite de novo para salvar'**
  String get receivingDocumentHint;

  /// No description provided for @receivingPixTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Tipo da chave Pix'**
  String get receivingPixTypeLabel;

  /// No description provided for @receivingPixKeyLabel.
  ///
  /// In pt, this message translates to:
  /// **'Chave Pix'**
  String get receivingPixKeyLabel;

  /// No description provided for @receivingPixEmail.
  ///
  /// In pt, this message translates to:
  /// **'E-mail'**
  String get receivingPixEmail;

  /// No description provided for @receivingPixPhone.
  ///
  /// In pt, this message translates to:
  /// **'Celular'**
  String get receivingPixPhone;

  /// No description provided for @receivingPixRandom.
  ///
  /// In pt, this message translates to:
  /// **'Aleatória'**
  String get receivingPixRandom;

  /// No description provided for @receivingSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar'**
  String get receivingSave;

  /// No description provided for @receivingSaved.
  ///
  /// In pt, this message translates to:
  /// **'Dados de recebimento salvos.'**
  String get receivingSaved;

  /// No description provided for @receivingInvalidName.
  ///
  /// In pt, this message translates to:
  /// **'Digite o nome do titular.'**
  String get receivingInvalidName;

  /// No description provided for @receivingInvalidCpf.
  ///
  /// In pt, this message translates to:
  /// **'CPF inválido.'**
  String get receivingInvalidCpf;

  /// No description provided for @receivingInvalidCnpj.
  ///
  /// In pt, this message translates to:
  /// **'CNPJ inválido.'**
  String get receivingInvalidCnpj;

  /// No description provided for @receivingInvalidPix.
  ///
  /// In pt, this message translates to:
  /// **'Chave Pix inválida para esse tipo.'**
  String get receivingInvalidPix;

  /// No description provided for @receivingPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Seu documento fica guardado com segurança e só aparece mascarado.'**
  String get receivingPrivacy;

  /// No description provided for @receivingSetupCta.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar para receber'**
  String get receivingSetupCta;

  /// No description provided for @receivingPixFromDocument.
  ///
  /// In pt, this message translates to:
  /// **'Em branco: usamos o {document} acima'**
  String receivingPixFromDocument(String document);

  /// No description provided for @receivingDocumentCurrent.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrado: {masked}. Digite de novo para salvar.'**
  String receivingDocumentCurrent(String masked);

  /// No description provided for @tradesLead.
  ///
  /// In pt, this message translates to:
  /// **'Troque o que você tem pelo que precisa, sem dinheiro. Diga o que dá e o que quer em troca; os vizinhos propõem.'**
  String get tradesLead;

  /// No description provided for @tradesTabOpen.
  ///
  /// In pt, this message translates to:
  /// **'Abertas'**
  String get tradesTabOpen;

  /// No description provided for @tradesTabMine.
  ///
  /// In pt, this message translates to:
  /// **'Minhas trocas'**
  String get tradesTabMine;

  /// No description provided for @tradeNew.
  ///
  /// In pt, this message translates to:
  /// **'Propor uma troca'**
  String get tradeNew;

  /// No description provided for @tradeNewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nova troca'**
  String get tradeNewTitle;

  /// No description provided for @tradeTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você dá?'**
  String get tradeTitleLabel;

  /// No description provided for @tradeWantsLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você quer em troca?'**
  String get tradeWantsLabel;

  /// No description provided for @tradeWantsHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: mudas de ervas, ajuda na horta'**
  String get tradeWantsHint;

  /// No description provided for @tradeWantsRequired.
  ///
  /// In pt, this message translates to:
  /// **'Diga o que você quer em troca.'**
  String get tradeWantsRequired;

  /// No description provided for @tradePublish.
  ///
  /// In pt, this message translates to:
  /// **'Publicar troca'**
  String get tradePublish;

  /// No description provided for @tradeCreated.
  ///
  /// In pt, this message translates to:
  /// **'Troca publicada.'**
  String get tradeCreated;

  /// No description provided for @tradeProposalsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Propostas'**
  String get tradeProposalsTitle;

  /// No description provided for @tradeYourProposal.
  ///
  /// In pt, this message translates to:
  /// **'Sua proposta'**
  String get tradeYourProposal;

  /// No description provided for @tradePropose.
  ///
  /// In pt, this message translates to:
  /// **'Propor troca'**
  String get tradePropose;

  /// No description provided for @tradeProposeHint.
  ///
  /// In pt, this message translates to:
  /// **'Diga o que você dá em troca. Quem publicou escolhe a proposta.'**
  String get tradeProposeHint;

  /// No description provided for @tradeProposalMessageLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que você oferece em troca'**
  String get tradeProposalMessageLabel;

  /// No description provided for @tradeProposalSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar proposta'**
  String get tradeProposalSend;

  /// No description provided for @tradeProposalSent.
  ///
  /// In pt, this message translates to:
  /// **'Proposta enviada.'**
  String get tradeProposalSent;

  /// No description provided for @tradesEmptyOpen.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma troca aberta ainda.'**
  String get tradesEmptyOpen;

  /// No description provided for @tradesEmptyOpenHint.
  ///
  /// In pt, this message translates to:
  /// **'Comece propondo uma: o que você tem sobrando pode ser o que um vizinho procura.'**
  String get tradesEmptyOpenHint;

  /// No description provided for @tradesEmptyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não propôs trocas.'**
  String get tradesEmptyMine;

  /// No description provided for @tradeMatchesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Combinam com a sua troca'**
  String get tradeMatchesTitle;

  /// No description provided for @tradeMatchBoth.
  ///
  /// In pt, this message translates to:
  /// **'Serve para os dois: dá o que você quer e quer o que você dá'**
  String get tradeMatchBoth;

  /// No description provided for @tradeMatchGives.
  ///
  /// In pt, this message translates to:
  /// **'Dá o que você quer'**
  String get tradeMatchGives;

  /// No description provided for @tradeMatchWants.
  ///
  /// In pt, this message translates to:
  /// **'Quer o que você dá'**
  String get tradeMatchWants;

  /// No description provided for @tradeOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores publicam trocas. Visitantes podem propor.'**
  String get tradeOnlyResidents;

  /// No description provided for @tradeProposeShort.
  ///
  /// In pt, this message translates to:
  /// **'Propor'**
  String get tradeProposeShort;

  /// No description provided for @tradeBadge.
  ///
  /// In pt, this message translates to:
  /// **'Troca'**
  String get tradeBadge;

  /// No description provided for @tradeWants.
  ///
  /// In pt, this message translates to:
  /// **'quer: {wants}'**
  String tradeWants(String wants);

  /// No description provided for @demandPostedBy.
  ///
  /// In pt, this message translates to:
  /// **'Publicado por {name}'**
  String demandPostedBy(String name);

  /// No description provided for @tradeCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar troca'**
  String get tradeCancel;

  /// No description provided for @demandCancelOffer.
  ///
  /// In pt, this message translates to:
  /// **'Encerrar oferta'**
  String get demandCancelOffer;

  /// No description provided for @deliveriesLead.
  ///
  /// In pt, this message translates to:
  /// **'Peça a um vizinho para levar algo dentro do território, ou faça entregas você mesmo. O valor é combinado com quem entrega.'**
  String get deliveriesLead;

  /// No description provided for @deliveriesTabMine.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos'**
  String get deliveriesTabMine;

  /// No description provided for @deliveriesTabOpen.
  ///
  /// In pt, this message translates to:
  /// **'Entregar'**
  String get deliveriesTabOpen;

  /// No description provided for @deliveriesTabRuns.
  ///
  /// In pt, this message translates to:
  /// **'Corridas'**
  String get deliveriesTabRuns;

  /// No description provided for @deliveryRequest.
  ///
  /// In pt, this message translates to:
  /// **'Solicitar entrega'**
  String get deliveryRequest;

  /// No description provided for @deliveryNewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nova entrega'**
  String get deliveryNewTitle;

  /// No description provided for @deliveryPickupLabel.
  ///
  /// In pt, this message translates to:
  /// **'Onde buscar'**
  String get deliveryPickupLabel;

  /// No description provided for @deliveryDropoffLabel.
  ///
  /// In pt, this message translates to:
  /// **'Onde entregar'**
  String get deliveryDropoffLabel;

  /// No description provided for @deliveryDescriptionLabel.
  ///
  /// In pt, this message translates to:
  /// **'O que vai ser levado'**
  String get deliveryDescriptionLabel;

  /// No description provided for @deliverySizeSmall.
  ///
  /// In pt, this message translates to:
  /// **'Pequeno'**
  String get deliverySizeSmall;

  /// No description provided for @deliverySizeMedium.
  ///
  /// In pt, this message translates to:
  /// **'Médio'**
  String get deliverySizeMedium;

  /// No description provided for @deliverySizeLarge.
  ///
  /// In pt, this message translates to:
  /// **'Grande (carro)'**
  String get deliverySizeLarge;

  /// No description provided for @deliveryFeeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quanto paga ao entregador (opcional)'**
  String get deliveryFeeLabel;

  /// No description provided for @deliveryFeeToAgree.
  ///
  /// In pt, this message translates to:
  /// **'A combinar'**
  String get deliveryFeeToAgree;

  /// No description provided for @deliveryInvalidForm.
  ///
  /// In pt, this message translates to:
  /// **'Preencha onde buscar, onde entregar e o que vai ser levado.'**
  String get deliveryInvalidForm;

  /// No description provided for @deliveryCreated.
  ///
  /// In pt, this message translates to:
  /// **'Pedido enviado aos entregadores.'**
  String get deliveryCreated;

  /// No description provided for @deliveryStatusOpen.
  ///
  /// In pt, this message translates to:
  /// **'Esperando entregador'**
  String get deliveryStatusOpen;

  /// No description provided for @deliveryStatusAccepted.
  ///
  /// In pt, this message translates to:
  /// **'Entregador a caminho'**
  String get deliveryStatusAccepted;

  /// No description provided for @deliveryStatusPickedUp.
  ///
  /// In pt, this message translates to:
  /// **'Retirado'**
  String get deliveryStatusPickedUp;

  /// No description provided for @deliveryStatusDelivered.
  ///
  /// In pt, this message translates to:
  /// **'Entregue'**
  String get deliveryStatusDelivered;

  /// No description provided for @deliveryStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelada'**
  String get deliveryStatusCancelled;

  /// No description provided for @deliveryAccept.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar entrega'**
  String get deliveryAccept;

  /// No description provided for @deliveryPickUp.
  ///
  /// In pt, this message translates to:
  /// **'Retirei'**
  String get deliveryPickUp;

  /// No description provided for @deliveryDeliver.
  ///
  /// In pt, this message translates to:
  /// **'Entreguei'**
  String get deliveryDeliver;

  /// No description provided for @deliveryRelease.
  ///
  /// In pt, this message translates to:
  /// **'Não vou poder ir'**
  String get deliveryRelease;

  /// No description provided for @deliveryCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar entrega'**
  String get deliveryCancel;

  /// No description provided for @deliveryCancelConfirm.
  ///
  /// In pt, this message translates to:
  /// **'O entregador, se houver, será avisado.'**
  String get deliveryCancelConfirm;

  /// No description provided for @deliveryDone.
  ///
  /// In pt, this message translates to:
  /// **'Feito.'**
  String get deliveryDone;

  /// No description provided for @deliveryTalk.
  ///
  /// In pt, this message translates to:
  /// **'Conversar'**
  String get deliveryTalk;

  /// No description provided for @deliveryBecomeCourier.
  ///
  /// In pt, this message translates to:
  /// **'Quero entregar'**
  String get deliveryBecomeCourier;

  /// No description provided for @deliveryCourierLead.
  ///
  /// In pt, this message translates to:
  /// **'Entregadores recebem os pedidos do território e escolhem quais pegar.'**
  String get deliveryCourierLead;

  /// No description provided for @deliveryCourierTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como você entrega?'**
  String get deliveryCourierTitle;

  /// No description provided for @deliveryVehicleOnFoot.
  ///
  /// In pt, this message translates to:
  /// **'A pé'**
  String get deliveryVehicleOnFoot;

  /// No description provided for @deliveryVehicleBicycle.
  ///
  /// In pt, this message translates to:
  /// **'Bicicleta'**
  String get deliveryVehicleBicycle;

  /// No description provided for @deliveryVehicleMotorcycle.
  ///
  /// In pt, this message translates to:
  /// **'Moto'**
  String get deliveryVehicleMotorcycle;

  /// No description provided for @deliveryVehicleCar.
  ///
  /// In pt, this message translates to:
  /// **'Carro'**
  String get deliveryVehicleCar;

  /// No description provided for @deliveryAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Disponível para entregas'**
  String get deliveryAvailable;

  /// No description provided for @deliveryCourierSaved.
  ///
  /// In pt, this message translates to:
  /// **'Pronto: você recebe os pedidos.'**
  String get deliveryCourierSaved;

  /// No description provided for @deliveryCourierOff.
  ///
  /// In pt, this message translates to:
  /// **'Você está indisponível. Ligue para ver e pegar pedidos.'**
  String get deliveryCourierOff;

  /// No description provided for @deliveryOnlyResidentsDeliver.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores fazem entregas.'**
  String get deliveryOnlyResidentsDeliver;

  /// No description provided for @deliveriesEmptyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não pediu entregas.'**
  String get deliveriesEmptyMine;

  /// No description provided for @deliveriesEmptyOpen.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum pedido esperando entregador.'**
  String get deliveriesEmptyOpen;

  /// No description provided for @deliveriesEmptyRuns.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não fez entregas.'**
  String get deliveriesEmptyRuns;

  /// No description provided for @deliveryAsCourierSettings.
  ///
  /// In pt, this message translates to:
  /// **'Ajustar'**
  String get deliveryAsCourierSettings;

  /// No description provided for @deliveryShareLocation.
  ///
  /// In pt, this message translates to:
  /// **'Mostrar onde estou'**
  String get deliveryShareLocation;

  /// No description provided for @deliveryShareLocationDetail.
  ///
  /// In pt, this message translates to:
  /// **'Só {name} vê, com esta tela aberta. Desligar apaga.'**
  String deliveryShareLocationDetail(String name);

  /// No description provided for @deliveryLocationUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para saber onde você está. Confira se a localização está ligada e permitida para o Arah.'**
  String get deliveryLocationUnavailable;

  /// No description provided for @deliveryStopLocationFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para parar de mostrar onde você está. Tente de novo.'**
  String get deliveryStopLocationFailed;

  /// No description provided for @deliveryCourierWhere.
  ///
  /// In pt, this message translates to:
  /// **'Onde está {name}'**
  String deliveryCourierWhere(String name);

  /// No description provided for @deliveryCourierSeen.
  ///
  /// In pt, this message translates to:
  /// **'Última posição: {when}'**
  String deliveryCourierSeen(String when);

  /// No description provided for @deliveryTimeline.
  ///
  /// In pt, this message translates to:
  /// **'Andamento'**
  String get deliveryTimeline;

  /// No description provided for @deliveryRequestedAt.
  ///
  /// In pt, this message translates to:
  /// **'Pedido'**
  String get deliveryRequestedAt;

  /// No description provided for @deliverySize.
  ///
  /// In pt, this message translates to:
  /// **'Tamanho'**
  String get deliverySize;

  /// No description provided for @deliveryFee.
  ///
  /// In pt, this message translates to:
  /// **'Valor'**
  String get deliveryFee;

  /// No description provided for @deliveryWaitingCourier.
  ///
  /// In pt, this message translates to:
  /// **'Os entregadores do território foram avisados.'**
  String get deliveryWaitingCourier;

  /// No description provided for @deliveryCourierLine.
  ///
  /// In pt, this message translates to:
  /// **'Entregador: {name}'**
  String deliveryCourierLine(String name);

  /// No description provided for @deliveryRequesterLine.
  ///
  /// In pt, this message translates to:
  /// **'Pedido por {name}'**
  String deliveryRequesterLine(String name);

  /// No description provided for @reportDemand.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar pedido'**
  String get reportDemand;

  /// No description provided for @reportOffer.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar oferta'**
  String get reportOffer;

  /// No description provided for @reportTrade.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar troca'**
  String get reportTrade;

  /// No description provided for @reportStay.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar hospedagem'**
  String get reportStay;

  /// No description provided for @reportGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar compra coletiva'**
  String get reportGroupBuy;

  /// No description provided for @reportDelivery.
  ///
  /// In pt, this message translates to:
  /// **'Denunciar entrega'**
  String get reportDelivery;

  /// No description provided for @reportTargetPost.
  ///
  /// In pt, this message translates to:
  /// **'Post'**
  String get reportTargetPost;

  /// No description provided for @reportTargetUser.
  ///
  /// In pt, this message translates to:
  /// **'Pessoa'**
  String get reportTargetUser;

  /// No description provided for @reportTargetDemand.
  ///
  /// In pt, this message translates to:
  /// **'Pedido ou oferta'**
  String get reportTargetDemand;

  /// No description provided for @reportTargetStay.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem'**
  String get reportTargetStay;

  /// No description provided for @reportTargetGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Compra coletiva'**
  String get reportTargetGroupBuy;

  /// No description provided for @reportTargetDelivery.
  ///
  /// In pt, this message translates to:
  /// **'Entrega'**
  String get reportTargetDelivery;

  /// No description provided for @moderationReportTitle.
  ///
  /// In pt, this message translates to:
  /// **'{target}: {label}'**
  String moderationReportTitle(String target, String label);

  /// No description provided for @moderationReportReason.
  ///
  /// In pt, this message translates to:
  /// **'Motivo: {reason}'**
  String moderationReportReason(String reason);

  /// No description provided for @errorSave.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para salvar. Tente de novo.'**
  String get errorSave;

  /// No description provided for @understood.
  ///
  /// In pt, this message translates to:
  /// **'Entendi'**
  String get understood;

  /// No description provided for @walletTitle.
  ///
  /// In pt, this message translates to:
  /// **'Carteira'**
  String get walletTitle;

  /// No description provided for @walletMembersOnly.
  ///
  /// In pt, this message translates to:
  /// **'Carteira só para membros'**
  String get walletMembersOnly;

  /// No description provided for @walletMembersOnlyHint.
  ///
  /// In pt, this message translates to:
  /// **'Entre no território como morador ou visitante para ter uma carteira aqui.'**
  String get walletMembersOnlyHint;

  /// No description provided for @walletCurrencyOf.
  ///
  /// In pt, this message translates to:
  /// **'{currency} de {territory}'**
  String walletCurrencyOf(String currency, String territory);

  /// No description provided for @walletSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar'**
  String get walletSend;

  /// No description provided for @walletReceive.
  ///
  /// In pt, this message translates to:
  /// **'Receber'**
  String get walletReceive;

  /// No description provided for @walletTopUp.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get walletTopUp;

  /// No description provided for @walletTopUpSoonTitle.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar com reais: em breve'**
  String get walletTopUpSoonTitle;

  /// No description provided for @walletTopUpSoonBody.
  ///
  /// In pt, this message translates to:
  /// **'Por enquanto a moeda nasce dos créditos comunitários que a curadoria dá por contribuições e circula entre vizinhos. Comprar com reais chega quando o modelo estiver definido.'**
  String get walletTopUpSoonBody;

  /// No description provided for @walletGiveCredits.
  ///
  /// In pt, this message translates to:
  /// **'Dar créditos comunitários'**
  String get walletGiveCredits;

  /// No description provided for @walletCreditLeft.
  ///
  /// In pt, this message translates to:
  /// **'Ainda dá para dar {amount} este mês'**
  String walletCreditLeft(String amount);

  /// No description provided for @walletInCirculation.
  ///
  /// In pt, this message translates to:
  /// **'{amount} no território'**
  String walletInCirculation(String amount);

  /// No description provided for @walletCreditedThisMonth.
  ///
  /// In pt, this message translates to:
  /// **'Créditos do mês: {credited} de {cap}'**
  String walletCreditedThisMonth(String credited, String cap);

  /// No description provided for @walletSeeCredits.
  ///
  /// In pt, this message translates to:
  /// **'Ver a lista pública de créditos'**
  String get walletSeeCredits;

  /// No description provided for @walletMovements.
  ///
  /// In pt, this message translates to:
  /// **'Movimentações'**
  String get walletMovements;

  /// No description provided for @walletNoMovements.
  ///
  /// In pt, this message translates to:
  /// **'Nada por aqui ainda'**
  String get walletNoMovements;

  /// No description provided for @walletNoMovementsHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando você enviar, receber ou ganhar créditos, aparece aqui.'**
  String get walletNoMovementsHint;

  /// No description provided for @walletEntryCredit.
  ///
  /// In pt, this message translates to:
  /// **'Crédito comunitário'**
  String get walletEntryCredit;

  /// No description provided for @walletEntryCreditBy.
  ///
  /// In pt, this message translates to:
  /// **'dado por {name}'**
  String walletEntryCreditBy(String name);

  /// No description provided for @walletEntryReversal.
  ///
  /// In pt, this message translates to:
  /// **'Estorno'**
  String get walletEntryReversal;

  /// No description provided for @walletEntryReceivedFrom.
  ///
  /// In pt, this message translates to:
  /// **'Recebido de {name}'**
  String walletEntryReceivedFrom(String name);

  /// No description provided for @walletEntrySentTo.
  ///
  /// In pt, this message translates to:
  /// **'Enviado para {name}'**
  String walletEntrySentTo(String name);

  /// No description provided for @walletSendTitle.
  ///
  /// In pt, this message translates to:
  /// **'Enviar {currency}'**
  String walletSendTitle(String currency);

  /// No description provided for @walletHowMuch.
  ///
  /// In pt, this message translates to:
  /// **'Quanto você quer enviar?'**
  String get walletHowMuch;

  /// No description provided for @walletAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Disponível: {amount}'**
  String walletAvailable(String amount);

  /// No description provided for @walletOverBalance.
  ///
  /// In pt, this message translates to:
  /// **'O valor passa do seu saldo.'**
  String get walletOverBalance;

  /// No description provided for @walletOtherAmount.
  ///
  /// In pt, this message translates to:
  /// **'Outro valor (até {max})'**
  String walletOtherAmount(String max);

  /// No description provided for @walletToWhom.
  ///
  /// In pt, this message translates to:
  /// **'Para quem?'**
  String get walletToWhom;

  /// No description provided for @walletSearchPerson.
  ///
  /// In pt, this message translates to:
  /// **'Buscar pelo nome'**
  String get walletSearchPerson;

  /// No description provided for @walletNoPeople.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém encontrado no território.'**
  String get walletNoPeople;

  /// No description provided for @walletResident.
  ///
  /// In pt, this message translates to:
  /// **'Morador'**
  String get walletResident;

  /// No description provided for @walletVisitor.
  ///
  /// In pt, this message translates to:
  /// **'Visitante'**
  String get walletVisitor;

  /// No description provided for @walletNoteLabel.
  ///
  /// In pt, this message translates to:
  /// **'Recado (opcional)'**
  String get walletNoteLabel;

  /// No description provided for @walletNote.
  ///
  /// In pt, this message translates to:
  /// **'Recado'**
  String get walletNote;

  /// No description provided for @walletConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confira antes de confirmar'**
  String get walletConfirmTitle;

  /// No description provided for @walletToName.
  ///
  /// In pt, this message translates to:
  /// **'para {name}'**
  String walletToName(String name);

  /// No description provided for @walletStaysInTerritory.
  ///
  /// In pt, this message translates to:
  /// **'A moeda circula só dentro deste território.'**
  String get walletStaysInTerritory;

  /// No description provided for @walletConfirmSend.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar envio'**
  String get walletConfirmSend;

  /// No description provided for @walletSent.
  ///
  /// In pt, this message translates to:
  /// **'{amount} enviados para {name}'**
  String walletSent(String amount, String name);

  /// No description provided for @walletInsufficient.
  ///
  /// In pt, this message translates to:
  /// **'Saldo insuficiente.'**
  String get walletInsufficient;

  /// No description provided for @walletRecipientGone.
  ///
  /// In pt, this message translates to:
  /// **'Essa pessoa não está mais no território.'**
  String get walletRecipientGone;

  /// No description provided for @walletSendError.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para concluir. Tente de novo.'**
  String get walletSendError;

  /// No description provided for @walletUnconfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para saber se foi concluído. Tente de novo: nada é lançado duas vezes.'**
  String get walletUnconfirmed;

  /// No description provided for @walletReceiveTitle.
  ///
  /// In pt, this message translates to:
  /// **'Receber {currency}'**
  String walletReceiveTitle(String currency);

  /// No description provided for @walletReceiveLead.
  ///
  /// In pt, this message translates to:
  /// **'Mostre o QR ou mande o link: quem abrir já começa o envio para você.'**
  String get walletReceiveLead;

  /// No description provided for @walletQrLabel.
  ///
  /// In pt, this message translates to:
  /// **'QR para receber'**
  String get walletQrLabel;

  /// No description provided for @walletReceiver.
  ///
  /// In pt, this message translates to:
  /// **'Quem recebe'**
  String get walletReceiver;

  /// No description provided for @walletLabel.
  ///
  /// In pt, this message translates to:
  /// **'Carteira'**
  String get walletLabel;

  /// No description provided for @walletCurrentBalance.
  ///
  /// In pt, this message translates to:
  /// **'Saldo atual'**
  String get walletCurrentBalance;

  /// No description provided for @walletCopyLink.
  ///
  /// In pt, this message translates to:
  /// **'Copiar link'**
  String get walletCopyLink;

  /// No description provided for @walletLinkCopied.
  ///
  /// In pt, this message translates to:
  /// **'Link copiado'**
  String get walletLinkCopied;

  /// No description provided for @walletCreditsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Créditos comunitários'**
  String get walletCreditsTitle;

  /// No description provided for @walletCreditsLead.
  ///
  /// In pt, this message translates to:
  /// **'Todo {currency} nasce aqui: créditos que a curadoria dá por contribuições ao território, com o motivo, à vista de todos os membros.'**
  String walletCreditsLead(String currency);

  /// No description provided for @walletGiveCredit.
  ///
  /// In pt, this message translates to:
  /// **'Dar crédito'**
  String get walletGiveCredit;

  /// No description provided for @walletCapReached.
  ///
  /// In pt, this message translates to:
  /// **'O teto de créditos deste mês já foi atingido.'**
  String get walletCapReached;

  /// No description provided for @walletNoCredits.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum crédito ainda'**
  String get walletNoCredits;

  /// No description provided for @walletNoCreditsHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando a curadoria reconhecer uma contribuição, ela aparece aqui.'**
  String get walletNoCreditsHint;

  /// No description provided for @walletCreditToWhom.
  ///
  /// In pt, this message translates to:
  /// **'Quem contribuiu?'**
  String get walletCreditToWhom;

  /// No description provided for @walletCreditHowMuch.
  ///
  /// In pt, this message translates to:
  /// **'Quanto e por quê?'**
  String get walletCreditHowMuch;

  /// No description provided for @walletCreditReason.
  ///
  /// In pt, this message translates to:
  /// **'Motivo'**
  String get walletCreditReason;

  /// No description provided for @walletCreditReasonHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: mutirão de limpeza do costão'**
  String get walletCreditReasonHint;

  /// No description provided for @walletAmount.
  ///
  /// In pt, this message translates to:
  /// **'Valor'**
  String get walletAmount;

  /// No description provided for @walletCreditIsPublic.
  ///
  /// In pt, this message translates to:
  /// **'Este crédito entra na lista pública, com o motivo e o seu nome.'**
  String get walletCreditIsPublic;

  /// No description provided for @walletConfirmCredit.
  ///
  /// In pt, this message translates to:
  /// **'Dar crédito'**
  String get walletConfirmCredit;

  /// No description provided for @walletCreditGiven.
  ///
  /// In pt, this message translates to:
  /// **'{amount} para {name}'**
  String walletCreditGiven(String amount, String name);

  /// No description provided for @walletCuratorsOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria pode fazer isso.'**
  String get walletCuratorsOnly;

  /// No description provided for @walletSettingsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Ajustes da moeda'**
  String get walletSettingsTitle;

  /// No description provided for @walletSettingsDefaults.
  ///
  /// In pt, this message translates to:
  /// **'O território usa os valores padrão. Ajuste o que fizer sentido para a comunidade.'**
  String get walletSettingsDefaults;

  /// No description provided for @walletSettingsCustomized.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria já ajustou a moeda deste território.'**
  String get walletSettingsCustomized;

  /// No description provided for @walletSettingsCurrency.
  ///
  /// In pt, this message translates to:
  /// **'Moeda'**
  String get walletSettingsCurrency;

  /// No description provided for @walletSettingsName.
  ///
  /// In pt, this message translates to:
  /// **'Nome'**
  String get walletSettingsName;

  /// No description provided for @walletSettingsSymbol.
  ///
  /// In pt, this message translates to:
  /// **'Símbolo'**
  String get walletSettingsSymbol;

  /// No description provided for @walletSettingsLimits.
  ///
  /// In pt, this message translates to:
  /// **'Limites'**
  String get walletSettingsLimits;

  /// No description provided for @walletSettingsMonthlyCap.
  ///
  /// In pt, this message translates to:
  /// **'Teto de créditos por mês'**
  String get walletSettingsMonthlyCap;

  /// No description provided for @walletSettingsMonthlyCapHint.
  ///
  /// In pt, this message translates to:
  /// **'0 = a curadoria não cria moeda neste mês.'**
  String get walletSettingsMonthlyCapHint;

  /// No description provided for @walletSettingsMaxTransfer.
  ///
  /// In pt, this message translates to:
  /// **'Máximo por envio'**
  String get walletSettingsMaxTransfer;

  /// No description provided for @walletSettingsMaxCredit.
  ///
  /// In pt, this message translates to:
  /// **'Máximo por crédito'**
  String get walletSettingsMaxCredit;

  /// No description provided for @walletSettingsShortcuts.
  ///
  /// In pt, this message translates to:
  /// **'Atalhos de valor'**
  String get walletSettingsShortcuts;

  /// No description provided for @walletSettingsTransferPresets.
  ///
  /// In pt, this message translates to:
  /// **'Atalhos do Enviar'**
  String get walletSettingsTransferPresets;

  /// No description provided for @walletSettingsCreditPresets.
  ///
  /// In pt, this message translates to:
  /// **'Atalhos do Dar crédito'**
  String get walletSettingsCreditPresets;

  /// No description provided for @walletSettingsPresetsHint.
  ///
  /// In pt, this message translates to:
  /// **'Até 6 valores separados por vírgula, dentro do máximo.'**
  String get walletSettingsPresetsHint;

  /// No description provided for @walletSettingsNameInvalid.
  ///
  /// In pt, this message translates to:
  /// **'O nome precisa ter de 1 a 40 caracteres.'**
  String get walletSettingsNameInvalid;

  /// No description provided for @walletSettingsSymbolInvalid.
  ///
  /// In pt, this message translates to:
  /// **'O símbolo precisa ter de 1 a 6 caracteres.'**
  String get walletSettingsSymbolInvalid;

  /// No description provided for @walletSettingsAmountsInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Os máximos precisam ser pelo menos 1 (o teto pode ser 0).'**
  String get walletSettingsAmountsInvalid;

  /// No description provided for @walletSettingsPresetsInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Use até 6 atalhos, cada um dentro do máximo.'**
  String get walletSettingsPresetsInvalid;

  /// No description provided for @walletSettingsSaved.
  ///
  /// In pt, this message translates to:
  /// **'Ajustes salvos'**
  String get walletSettingsSaved;

  /// No description provided for @walletRulesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Regras da moeda'**
  String get walletRulesTitle;

  /// No description provided for @walletRulesSee.
  ///
  /// In pt, this message translates to:
  /// **'Ver as regras da moeda'**
  String get walletRulesSee;

  /// No description provided for @walletRulesNow.
  ///
  /// In pt, this message translates to:
  /// **'O que vale hoje'**
  String get walletRulesNow;

  /// No description provided for @walletRulesHistory.
  ///
  /// In pt, this message translates to:
  /// **'O que já mudou'**
  String get walletRulesHistory;

  /// No description provided for @walletRulesNoHistory.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma mudança registrada'**
  String get walletRulesNoHistory;

  /// No description provided for @walletRulesNoHistoryHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando a curadoria mudar uma regra, aparece aqui o que mudou e quem mudou.'**
  String get walletRulesNoHistoryHint;

  /// No description provided for @walletRulesChange.
  ///
  /// In pt, this message translates to:
  /// **'{rule}: de {from} para {to}'**
  String walletRulesChange(String rule, String from, String to);

  /// No description provided for @walletRulesNoPresets.
  ///
  /// In pt, this message translates to:
  /// **'nenhum'**
  String get walletRulesNoPresets;

  /// No description provided for @fundTitle.
  ///
  /// In pt, this message translates to:
  /// **'Caixa comum'**
  String get fundTitle;

  /// No description provided for @fundSee.
  ///
  /// In pt, this message translates to:
  /// **'Veja quanto há e em que já foi usada'**
  String get fundSee;

  /// No description provided for @fundLead.
  ///
  /// In pt, this message translates to:
  /// **'Cada pessoa põe o que quiser, e a curadoria usa para apoiar alguém do território. Tudo o que sai fica à vista dos membros, com o motivo.'**
  String get fundLead;

  /// No description provided for @fundBalance.
  ///
  /// In pt, this message translates to:
  /// **'Na caixa agora'**
  String get fundBalance;

  /// No description provided for @fundMyBalance.
  ///
  /// In pt, this message translates to:
  /// **'Seu saldo: {amount}'**
  String fundMyBalance(String amount);

  /// No description provided for @fundContribute.
  ///
  /// In pt, this message translates to:
  /// **'Pôr na caixa'**
  String get fundContribute;

  /// No description provided for @fundContributeTitle.
  ///
  /// In pt, this message translates to:
  /// **'Quanto você quer pôr na caixa?'**
  String get fundContributeTitle;

  /// No description provided for @fundContributePrivate.
  ///
  /// In pt, this message translates to:
  /// **'Na lista aparece só o valor, sem o seu nome.'**
  String get fundContributePrivate;

  /// No description provided for @fundContributed.
  ///
  /// In pt, this message translates to:
  /// **'Você pôs {amount} na caixa comum'**
  String fundContributed(String amount);

  /// No description provided for @fundAllocate.
  ///
  /// In pt, this message translates to:
  /// **'Apoiar alguém'**
  String get fundAllocate;

  /// No description provided for @fundToWhom.
  ///
  /// In pt, this message translates to:
  /// **'Quem vai receber o apoio?'**
  String get fundToWhom;

  /// No description provided for @fundHowMuch.
  ///
  /// In pt, this message translates to:
  /// **'Quanto e para quê?'**
  String get fundHowMuch;

  /// No description provided for @fundAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Na caixa: {amount}'**
  String fundAvailable(String amount);

  /// No description provided for @fundPurpose.
  ///
  /// In pt, this message translates to:
  /// **'Para quê'**
  String get fundPurpose;

  /// No description provided for @fundPurposeHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: conserto do telhado depois da chuva'**
  String get fundPurposeHint;

  /// No description provided for @fundIsPublic.
  ///
  /// In pt, this message translates to:
  /// **'Todos os membros veem este apoio: o valor, o motivo, quem recebe e o seu nome.'**
  String get fundIsPublic;

  /// No description provided for @fundConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar apoio'**
  String get fundConfirm;

  /// No description provided for @fundNotEnough.
  ///
  /// In pt, this message translates to:
  /// **'A caixa não tem mais esse valor.'**
  String get fundNotEnough;

  /// No description provided for @fundMovements.
  ///
  /// In pt, this message translates to:
  /// **'O que entrou e saiu'**
  String get fundMovements;

  /// No description provided for @fundEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nada na caixa ainda'**
  String get fundEmpty;

  /// No description provided for @fundEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'A primeira contribuição aparece aqui.'**
  String get fundEmptyHint;

  /// No description provided for @fundEntryIn.
  ///
  /// In pt, this message translates to:
  /// **'Contribuição'**
  String get fundEntryIn;

  /// No description provided for @fundEntryMine.
  ///
  /// In pt, this message translates to:
  /// **'Sua contribuição'**
  String get fundEntryMine;

  /// No description provided for @fundEntryOut.
  ///
  /// In pt, this message translates to:
  /// **'Apoio para {name}'**
  String fundEntryOut(String name);

  /// No description provided for @fundEntryReleasedBy.
  ///
  /// In pt, this message translates to:
  /// **'liberado por {name}'**
  String fundEntryReleasedBy(String name);

  /// No description provided for @walletEntryFundIn.
  ///
  /// In pt, this message translates to:
  /// **'Posto na caixa comum'**
  String get walletEntryFundIn;

  /// No description provided for @walletEntryFundOut.
  ///
  /// In pt, this message translates to:
  /// **'Apoio da caixa comum'**
  String get walletEntryFundOut;
  /// No description provided for @foundingTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fundar o território'**
  String get foundingTitle;

  /// No description provided for @foundingUseLocation.
  ///
  /// In pt, this message translates to:
  /// **'Usar minha localização'**
  String get foundingUseLocation;

  /// No description provided for @foundingGoToTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Ir para o território'**
  String get foundingGoToTerritory;

  /// No description provided for @foundingCopyInvite.
  ///
  /// In pt, this message translates to:
  /// **'Copiar convite para vizinhos'**
  String get foundingCopyInvite;

  /// No description provided for @foundingInviteText.
  ///
  /// In pt, this message translates to:
  /// **'Acabei de fundar {territory} no Arah, o app do nosso território. Baixe e entre: vamos cuidar daqui juntos.'**
  String foundingInviteText(String territory);

  /// No description provided for @foundingInviteCopied.
  ///
  /// In pt, this message translates to:
  /// **'Convite copiado. Mande para quem mora aqui.'**
  String get foundingInviteCopied;

  /// No description provided for @foundingNoLocation.
  ///
  /// In pt, this message translates to:
  /// **'Não conseguimos sua localização. Ative a localização e tente de novo.'**
  String get foundingNoLocation;

  /// No description provided for @foundingOutside.
  ///
  /// In pt, this message translates to:
  /// **'Sua localização está fora de {territory}. Para fundar, você precisa estar no território.'**
  String foundingOutside(String territory);

  /// No description provided for @foundingTaken.
  ///
  /// In pt, this message translates to:
  /// **'Alguém já fundou {territory}. Peça para morar aqui pela confirmação de residência.'**
  String foundingTaken(String territory);

  /// No description provided for @foundingTakenTitle.
  ///
  /// In pt, this message translates to:
  /// **'{territory} já foi fundado'**
  String foundingTakenTitle(String territory);

  /// No description provided for @foundingDisabled.
  ///
  /// In pt, this message translates to:
  /// **'A fundação de territórios está desligada no momento.'**
  String get foundingDisabled;

  /// No description provided for @foundingError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível fundar agora. Tente de novo.'**
  String get foundingError;

  /// No description provided for @foundingIntroTitle.
  ///
  /// In pt, this message translates to:
  /// **'Seja a primeira pessoa de {territory}'**
  String foundingIntroTitle(String territory);

  /// No description provided for @foundingIntroLead.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém mora aqui no Arah ainda. Quem funda abre o caminho para os vizinhos.'**
  String get foundingIntroLead;

  /// No description provided for @foundingPointLocation.
  ///
  /// In pt, this message translates to:
  /// **'Você confirma pela localização que está dentro do território.'**
  String get foundingPointLocation;

  /// No description provided for @foundingPointCurator.
  ///
  /// In pt, this message translates to:
  /// **'Você vira moradora verificada e cuida da curadoria provisória: aprova os próximos moradores e a moderação.'**
  String get foundingPointCurator;

  /// No description provided for @foundingPointUntil.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria provisória vale até o território ter {goal} ou por {days}.'**
  String foundingPointUntil(String goal, String days);

  /// No description provided for @foundingPointElection.
  ///
  /// In pt, this message translates to:
  /// **'Depois, os moradores elegem a curadoria. Até lá, você segue cuidando.'**
  String get foundingPointElection;

  /// No description provided for @foundingOneResident.
  ///
  /// In pt, this message translates to:
  /// **'1 morador'**
  String get foundingOneResident;

  /// No description provided for @foundingResidentsCount.
  ///
  /// In pt, this message translates to:
  /// **'{value} moradores'**
  String foundingResidentsCount(String value);

  /// No description provided for @foundingOneDay.
  ///
  /// In pt, this message translates to:
  /// **'1 dia'**
  String get foundingOneDay;

  /// No description provided for @foundingDaysCount.
  ///
  /// In pt, this message translates to:
  /// **'{value} dias'**
  String foundingDaysCount(String value);

  /// No description provided for @foundingNotForYou.
  ///
  /// In pt, this message translates to:
  /// **'Você não pode fundar este território (por exemplo, se já mora em outro).'**
  String get foundingNotForYou;

  /// No description provided for @foundingConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confirme que você está aqui'**
  String get foundingConfirmTitle;

  /// No description provided for @foundingConfirmLead.
  ///
  /// In pt, this message translates to:
  /// **'Vamos usar sua localização uma vez para conferir que você está em {territory}.'**
  String foundingConfirmLead(String territory);

  /// No description provided for @foundingPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Sua localização exata não fica visível para ninguém.'**
  String get foundingPrivacy;

  /// No description provided for @foundingWelcomeTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você fundou {territory}!'**
  String foundingWelcomeTitle(String territory);

  /// No description provided for @foundingWelcomeBody.
  ///
  /// In pt, this message translates to:
  /// **'Agora convide quem mora aqui. Você cuida da curadoria até chegarmos a {goal} ou por {days}; depois, a comunidade elege quem cuida.'**
  String foundingWelcomeBody(String goal, String days);

  /// No description provided for @foundingProgress.
  ///
  /// In pt, this message translates to:
  /// **'{count} de {goal} moradores'**
  String foundingProgress(String count, String goal);

  /// No description provided for @foundingBannerOpenTitle.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém fundou {territory} ainda'**
  String foundingBannerOpenTitle(String territory);

  /// No description provided for @foundingBannerOpenBody.
  ///
  /// In pt, this message translates to:
  /// **'Mora aqui? Seja a primeira pessoa.'**
  String get foundingBannerOpenBody;

  /// No description provided for @foundingBannerFounderTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você fundou {territory}'**
  String foundingBannerFounderTitle(String territory);

  /// No description provided for @foundingBannerUntil.
  ///
  /// In pt, this message translates to:
  /// **'você modera até {date}'**
  String foundingBannerUntil(String date);

  /// No description provided for @foundingBannerFormingTitle.
  ///
  /// In pt, this message translates to:
  /// **'{territory} em formação'**
  String foundingBannerFormingTitle(String territory);

  /// No description provided for @foundingBannerBy.
  ///
  /// In pt, this message translates to:
  /// **'fundado por {name}'**
  String foundingBannerBy(String name);

  /// No description provided for @foundingBannerElectionTitle.
  ///
  /// In pt, this message translates to:
  /// **'Hora de eleger a curadoria de {territory}'**
  String foundingBannerElectionTitle(String territory);

  /// No description provided for @foundingBannerElectionFounder.
  ///
  /// In pt, this message translates to:
  /// **'A fundação terminou. Abra a eleição de curadoria em Votações.'**
  String get foundingBannerElectionFounder;

  /// No description provided for @foundingBannerElectionMember.
  ///
  /// In pt, this message translates to:
  /// **'A fundação terminou. Os moradores vão eleger quem cuida da curadoria.'**
  String get foundingBannerElectionMember;

  /// No description provided for @votingTypeCuratorElection.
  ///
  /// In pt, this message translates to:
  /// **'Eleição de curadoria'**
  String get votingTypeCuratorElection;

  /// No description provided for @curatorElectionHint.
  ///
  /// In pt, this message translates to:
  /// **'Ao fechar, as pessoas mais votadas viram curadoras do território. Num território em fundação, a eleição encerra a curadoria provisória de quem fundou, se ela não for eleita.'**
  String get curatorElectionHint;

  /// No description provided for @fiscalTitle.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro fiscal'**
  String get fiscalTitle;

  /// No description provided for @fiscalStatusMissing.
  ///
  /// In pt, this message translates to:
  /// **'Falta enviar'**
  String get fiscalStatusMissing;

  /// No description provided for @fiscalStatusPending.
  ///
  /// In pt, this message translates to:
  /// **'Em conferência'**
  String get fiscalStatusPending;

  /// No description provided for @fiscalStatusApproved.
  ///
  /// In pt, this message translates to:
  /// **'Aprovado'**
  String get fiscalStatusApproved;

  /// No description provided for @fiscalStatusRejected.
  ///
  /// In pt, this message translates to:
  /// **'Recusado: corrija e envie de novo'**
  String get fiscalStatusRejected;

  /// No description provided for @fiscalLeadRequired.
  ///
  /// In pt, this message translates to:
  /// **'Este território pede o cadastro fiscal das lojas. Envie seu CPF ou CNPJ: depois da conferência, sua loja pode publicar produtos e receber pelo app.'**
  String get fiscalLeadRequired;

  /// No description provided for @fiscalLeadOptional.
  ///
  /// In pt, this message translates to:
  /// **'Seus dados fiscais ficam guardados para quando o território passar a pedir.'**
  String get fiscalLeadOptional;

  /// No description provided for @fiscalPendingBody.
  ///
  /// In pt, this message translates to:
  /// **'Recebemos seu cadastro. Avisamos quando a conferência terminar.'**
  String get fiscalPendingBody;

  /// No description provided for @fiscalApprovedBody.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro aprovado: sua loja pode vender neste território.'**
  String get fiscalApprovedBody;

  /// No description provided for @fiscalRejectedBody.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro recusado: {reason}. Corrija e envie de novo.'**
  String fiscalRejectedBody(String reason);

  /// No description provided for @fiscalDocument.
  ///
  /// In pt, this message translates to:
  /// **'Documento'**
  String get fiscalDocument;

  /// No description provided for @fiscalCpf.
  ///
  /// In pt, this message translates to:
  /// **'CPF'**
  String get fiscalCpf;

  /// No description provided for @fiscalCnpj.
  ///
  /// In pt, this message translates to:
  /// **'CNPJ'**
  String get fiscalCnpj;

  /// No description provided for @fiscalFullName.
  ///
  /// In pt, this message translates to:
  /// **'Nome completo'**
  String get fiscalFullName;

  /// No description provided for @fiscalLegalName.
  ///
  /// In pt, this message translates to:
  /// **'Razão social'**
  String get fiscalLegalName;

  /// No description provided for @fiscalRegime.
  ///
  /// In pt, this message translates to:
  /// **'Regime'**
  String get fiscalRegime;

  /// No description provided for @fiscalRegimePessoaFisica.
  ///
  /// In pt, this message translates to:
  /// **'Pessoa física'**
  String get fiscalRegimePessoaFisica;

  /// No description provided for @fiscalRegimeMei.
  ///
  /// In pt, this message translates to:
  /// **'MEI'**
  String get fiscalRegimeMei;

  /// No description provided for @fiscalRegimeSimples.
  ///
  /// In pt, this message translates to:
  /// **'Simples Nacional'**
  String get fiscalRegimeSimples;

  /// No description provided for @fiscalRegimePresumido.
  ///
  /// In pt, this message translates to:
  /// **'Lucro presumido'**
  String get fiscalRegimePresumido;

  /// No description provided for @fiscalRegimeReal.
  ///
  /// In pt, this message translates to:
  /// **'Lucro real'**
  String get fiscalRegimeReal;

  /// No description provided for @fiscalWhere.
  ///
  /// In pt, this message translates to:
  /// **'Onde a loja recolhe o ISS'**
  String get fiscalWhere;

  /// No description provided for @fiscalIbge.
  ///
  /// In pt, this message translates to:
  /// **'Código IBGE do município'**
  String get fiscalIbge;

  /// No description provided for @fiscalIbgeHint.
  ///
  /// In pt, this message translates to:
  /// **'7 dígitos. Já vem com o município do território.'**
  String get fiscalIbgeHint;

  /// No description provided for @fiscalCnae.
  ///
  /// In pt, this message translates to:
  /// **'CNAE principal (opcional)'**
  String get fiscalCnae;

  /// No description provided for @fiscalCnaeHint.
  ///
  /// In pt, this message translates to:
  /// **'7 dígitos, como no cartão do CNPJ.'**
  String get fiscalCnaeHint;

  /// No description provided for @fiscalPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Só você e a equipe que confere veem esses dados. Eles não aparecem na loja.'**
  String get fiscalPrivacy;

  /// No description provided for @fiscalSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar para conferência'**
  String get fiscalSend;

  /// No description provided for @fiscalResend.
  ///
  /// In pt, this message translates to:
  /// **'Atualizar e enviar de novo'**
  String get fiscalResend;

  /// No description provided for @fiscalSent.
  ///
  /// In pt, this message translates to:
  /// **'Cadastro enviado para conferência'**
  String get fiscalSent;

  /// No description provided for @fiscalInvalidCpf.
  ///
  /// In pt, this message translates to:
  /// **'Confira o CPF: os dígitos não batem.'**
  String get fiscalInvalidCpf;

  /// No description provided for @fiscalInvalidCnpj.
  ///
  /// In pt, this message translates to:
  /// **'Confira o CNPJ: os dígitos não batem.'**
  String get fiscalInvalidCnpj;

  /// No description provided for @fiscalInvalidName.
  ///
  /// In pt, this message translates to:
  /// **'Informe o nome ou a razão social.'**
  String get fiscalInvalidName;

  /// No description provided for @fiscalInvalidIbge.
  ///
  /// In pt, this message translates to:
  /// **'O código do município tem 7 dígitos.'**
  String get fiscalInvalidIbge;

  /// No description provided for @fiscalInvalidCnae.
  ///
  /// In pt, this message translates to:
  /// **'O CNAE tem 7 dígitos.'**
  String get fiscalInvalidCnae;

  /// No description provided for @fiscalLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para carregar. Toque para tentar de novo.'**
  String get fiscalLoadError;

  /// No description provided for @territoryProposalTitle.
  ///
  /// In pt, this message translates to:
  /// **'Proposta de território: {name}'**
  String territoryProposalTitle(String name);

  /// No description provided for @territoryProposalPlace.
  ///
  /// In pt, this message translates to:
  /// **'Desenhado no mapa em {place}'**
  String territoryProposalPlace(String place);

  /// No description provided for @territoryProposalTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Proposta de território'**
  String get territoryProposalTypeLabel;

  /// No description provided for @signalScore.
  ///
  /// In pt, this message translates to:
  /// **'nota {score}'**
  String signalScore(String score);

  /// No description provided for @signalReviewTypeLabel.
  ///
  /// In pt, this message translates to:
  /// **'Sinal externo'**
  String get signalReviewTypeLabel;

  /// No description provided for @signalNoValidity.
  ///
  /// In pt, this message translates to:
  /// **'sem validade informada'**
  String get signalNoValidity;

  /// No description provided for @signalValidUntil.
  ///
  /// In pt, this message translates to:
  /// **'válido até {date}'**
  String signalValidUntil(String date);

  /// No description provided for @signalSource.
  ///
  /// In pt, this message translates to:
  /// **'Fonte: {source}'**
  String signalSource(String source);

  /// No description provided for @signalPublished.
  ///
  /// In pt, this message translates to:
  /// **'Alerta publicado no território'**
  String get signalPublished;

  /// No description provided for @signalAlreadyReviewed.
  ///
  /// In pt, this message translates to:
  /// **'Esse sinal já foi decidido por outra pessoa da curadoria'**
  String get signalAlreadyReviewed;

  /// No description provided for @signalDecisionTitle.
  ///
  /// In pt, this message translates to:
  /// **'Decidir sinal'**
  String get signalDecisionTitle;

  /// No description provided for @signalApprove.
  ///
  /// In pt, this message translates to:
  /// **'Aprovar'**
  String get signalApprove;

  /// No description provided for @signalAdjust.
  ///
  /// In pt, this message translates to:
  /// **'Ajustar'**
  String get signalAdjust;

  /// No description provided for @signalTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Título'**
  String get signalTitleLabel;

  /// No description provided for @signalSummaryLabel.
  ///
  /// In pt, this message translates to:
  /// **'Resumo'**
  String get signalSummaryLabel;

  /// No description provided for @signalSeverityLabel.
  ///
  /// In pt, this message translates to:
  /// **'Gravidade'**
  String get signalSeverityLabel;

  /// No description provided for @signalSeverityInfo.
  ///
  /// In pt, this message translates to:
  /// **'Informativo'**
  String get signalSeverityInfo;

  /// No description provided for @signalSeverityWatch.
  ///
  /// In pt, this message translates to:
  /// **'Atenção'**
  String get signalSeverityWatch;

  /// No description provided for @signalSeverityWarning.
  ///
  /// In pt, this message translates to:
  /// **'Alerta'**
  String get signalSeverityWarning;

  /// No description provided for @signalSeverityEmergency.
  ///
  /// In pt, this message translates to:
  /// **'Emergência'**
  String get signalSeverityEmergency;

  /// No description provided for @signalValidFor.
  ///
  /// In pt, this message translates to:
  /// **'O sinal veio sem validade. Vale por:'**
  String get signalValidFor;

  /// No description provided for @signalHours.
  ///
  /// In pt, this message translates to:
  /// **'{hours} h'**
  String signalHours(String hours);

  /// No description provided for @signalNotesOptional.
  ///
  /// In pt, this message translates to:
  /// **'Comentário (opcional)'**
  String get signalNotesOptional;

  /// No description provided for @signalNotesRequired.
  ///
  /// In pt, this message translates to:
  /// **'Justificativa (obrigatória)'**
  String get signalNotesRequired;

  /// No description provided for @signalJustificationRequired.
  ///
  /// In pt, this message translates to:
  /// **'Escreva a justificativa'**
  String get signalJustificationRequired;

  /// No description provided for @signalKeepValidity.
  ///
  /// In pt, this message translates to:
  /// **'Manter'**
  String get signalKeepValidity;

  /// No description provided for @signalTextRequired.
  ///
  /// In pt, this message translates to:
  /// **'Não deixe o título nem o resumo em branco'**
  String get signalTextRequired;

  /// No description provided for @signalValidForAdjust.
  ///
  /// In pt, this message translates to:
  /// **'Validade:'**
  String get signalValidForAdjust;

  /// No description provided for @signalPublish.
  ///
  /// In pt, this message translates to:
  /// **'Publicar no território'**
  String get signalPublish;

  /// No description provided for @intelligenceAlertTitle.
  ///
  /// In pt, this message translates to:
  /// **'Alerta do território'**
  String get intelligenceAlertTitle;

  /// No description provided for @intelligenceAlertLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar o alerta'**
  String get intelligenceAlertLoadError;

  /// No description provided for @intelligenceAlertNotFound.
  ///
  /// In pt, this message translates to:
  /// **'Alerta não encontrado'**
  String get intelligenceAlertNotFound;

  /// No description provided for @intelligenceUpdateAdded.
  ///
  /// In pt, this message translates to:
  /// **'Atualização publicada'**
  String get intelligenceUpdateAdded;

  /// No description provided for @intelligenceAddUpdate.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar atualização'**
  String get intelligenceAddUpdate;

  /// No description provided for @intelligenceUpdateHint.
  ///
  /// In pt, this message translates to:
  /// **'O que mudou?'**
  String get intelligenceUpdateHint;

  /// No description provided for @intelligenceResolve.
  ///
  /// In pt, this message translates to:
  /// **'Encerrar o alerta (some do feed e do mapa)'**
  String get intelligenceResolve;

  /// No description provided for @intelligenceActive.
  ///
  /// In pt, this message translates to:
  /// **'No ar'**
  String get intelligenceActive;

  /// No description provided for @intelligenceEnded.
  ///
  /// In pt, this message translates to:
  /// **'Encerrado'**
  String get intelligenceEnded;

  /// No description provided for @intelligenceAutoPublished.
  ///
  /// In pt, this message translates to:
  /// **'Publicado automaticamente'**
  String get intelligenceAutoPublished;

  /// No description provided for @intelligenceTimeline.
  ///
  /// In pt, this message translates to:
  /// **'LINHA DO TEMPO'**
  String get intelligenceTimeline;

  /// No description provided for @intelligenceKindPublished.
  ///
  /// In pt, this message translates to:
  /// **'Publicado'**
  String get intelligenceKindPublished;

  /// No description provided for @intelligenceKindUpdate.
  ///
  /// In pt, this message translates to:
  /// **'Atualização'**
  String get intelligenceKindUpdate;

  /// No description provided for @intelligenceKindResolved.
  ///
  /// In pt, this message translates to:
  /// **'Encerrado'**
  String get intelligenceKindResolved;

  /// No description provided for @intelligenceKindExpired.
  ///
  /// In pt, this message translates to:
  /// **'Venceu'**
  String get intelligenceKindExpired;

  /// No description provided for @intelligenceOpenAlert.
  ///
  /// In pt, this message translates to:
  /// **'Ver alerta, fonte e atualizações'**
  String get intelligenceOpenAlert;

  /// No description provided for @featureIntelligence.
  ///
  /// In pt, this message translates to:
  /// **'Inteligência territorial'**
  String get featureIntelligence;

  /// No description provided for @featureIntelligenceDetail.
  ///
  /// In pt, this message translates to:
  /// **'Alertas de fontes externas (clima, desastres) chegam à curadoria para aprovar antes de publicar'**
  String get featureIntelligenceDetail;

  /// No description provided for @intelligencePolicyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Política da inteligência'**
  String get intelligencePolicyTitle;

  /// No description provided for @intelligencePolicyLead.
  ///
  /// In pt, this message translates to:
  /// **'Alertas de fontes externas (clima, desastres) passam pela curadoria antes de chegar a todo mundo, exceto as categorias que o território escolher publicar sem revisão. Aqui o território decide o que entra, em quanto tempo a curadoria decide e quem é avisado.'**
  String get intelligencePolicyLead;

  /// No description provided for @intelligencePolicyLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar a política.'**
  String get intelligencePolicyLoadError;

  /// No description provided for @intelligencePolicyReadOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria muda a política. Você vê como ela está.'**
  String get intelligencePolicyReadOnly;

  /// No description provided for @intelligencePolicyDefault.
  ///
  /// In pt, this message translates to:
  /// **'Usando o modelo do piloto (ainda não ajustada pelo território).'**
  String get intelligencePolicyDefault;

  /// No description provided for @intelligencePolicyCategories.
  ///
  /// In pt, this message translates to:
  /// **'O que entra'**
  String get intelligencePolicyCategories;

  /// No description provided for @intelligencePolicyCategoriesHint.
  ///
  /// In pt, this message translates to:
  /// **'Categoria desligada é ignorada: nem chega à fila.'**
  String get intelligencePolicyCategoriesHint;

  /// No description provided for @intelligenceCategoryClima.
  ///
  /// In pt, this message translates to:
  /// **'Clima'**
  String get intelligenceCategoryClima;

  /// No description provided for @intelligenceCategoryDesastre.
  ///
  /// In pt, this message translates to:
  /// **'Desastres'**
  String get intelligenceCategoryDesastre;

  /// No description provided for @intelligenceCategoryInfraestrutura.
  ///
  /// In pt, this message translates to:
  /// **'Infraestrutura (água, luz, estradas)'**
  String get intelligenceCategoryInfraestrutura;

  /// No description provided for @intelligenceCategoryDeslocamento.
  ///
  /// In pt, this message translates to:
  /// **'Deslocamento e trânsito'**
  String get intelligenceCategoryDeslocamento;

  /// No description provided for @intelligenceCategorySaude.
  ///
  /// In pt, this message translates to:
  /// **'Saúde'**
  String get intelligenceCategorySaude;

  /// No description provided for @intelligenceCategoryNoticias.
  ///
  /// In pt, this message translates to:
  /// **'Notícias'**
  String get intelligenceCategoryNoticias;

  /// No description provided for @intelligenceCategoryOutros.
  ///
  /// In pt, this message translates to:
  /// **'Outros'**
  String get intelligenceCategoryOutros;

  /// No description provided for @intelligenceCategorySensitive.
  ///
  /// In pt, this message translates to:
  /// **'Sensível: sempre passa pela curadoria'**
  String get intelligenceCategorySensitive;

  /// No description provided for @intelligencePolicyQueue.
  ///
  /// In pt, this message translates to:
  /// **'Fila da curadoria'**
  String get intelligencePolicyQueue;

  /// No description provided for @intelligencePolicyThresholdHint.
  ///
  /// In pt, this message translates to:
  /// **'Sinais com nota menor ficam registrados, mas não pedem decisão.'**
  String get intelligencePolicyThresholdHint;

  /// No description provided for @intelligencePolicySla.
  ///
  /// In pt, this message translates to:
  /// **'Prazo para decidir'**
  String get intelligencePolicySla;

  /// No description provided for @intelligencePolicyNotify.
  ///
  /// In pt, this message translates to:
  /// **'Avisar as pessoas a partir de'**
  String get intelligencePolicyNotify;

  /// No description provided for @intelligencePolicyNotifyHint.
  ///
  /// In pt, this message translates to:
  /// **'Abaixo disso, o alerta aparece no feed e no mapa, sem notificação.'**
  String get intelligencePolicyNotifyHint;

  /// No description provided for @intelligencePolicyAuto.
  ///
  /// In pt, this message translates to:
  /// **'Publicar sem revisão'**
  String get intelligencePolicyAuto;

  /// No description provided for @intelligencePolicyAutoHint.
  ///
  /// In pt, this message translates to:
  /// **'Publica na hora, com o selo "publicado automaticamente". Use só para fontes oficiais e objetivas.'**
  String get intelligencePolicyAutoHint;

  /// No description provided for @intelligencePolicyAutoEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma categoria ligada pode publicar sozinha.'**
  String get intelligencePolicyAutoEmpty;

  /// No description provided for @intelligencePolicySave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar política'**
  String get intelligencePolicySave;

  /// No description provided for @intelligencePolicySaved.
  ///
  /// In pt, this message translates to:
  /// **'Política salva.'**
  String get intelligencePolicySaved;

  /// No description provided for @intelligencePolicySaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar a política.'**
  String get intelligencePolicySaveError;

  /// No description provided for @intelligencePolicyHistory.
  ///
  /// In pt, this message translates to:
  /// **'Mudanças'**
  String get intelligencePolicyHistory;

  /// No description provided for @intelligencePolicyNoChanges.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma mudança ainda.'**
  String get intelligencePolicyNoChanges;

  /// No description provided for @intelligenceOpsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Operação (administração)'**
  String get intelligenceOpsTitle;

  /// No description provided for @intelligenceOpsEmergency.
  ///
  /// In pt, this message translates to:
  /// **'Desligamento de emergência'**
  String get intelligenceOpsEmergency;

  /// No description provided for @intelligenceOpsEmergencyDetail.
  ///
  /// In pt, this message translates to:
  /// **'Para a busca de sinais em todas as instâncias, na hora.'**
  String get intelligenceOpsEmergencyDetail;

  /// No description provided for @intelligenceOpsIngestOff.
  ///
  /// In pt, this message translates to:
  /// **'A busca de sinais está desligada na configuração do servidor.'**
  String get intelligenceOpsIngestOff;

  /// No description provided for @intelligenceOpsNeverRun.
  ///
  /// In pt, this message translates to:
  /// **'ainda não buscou'**
  String get intelligenceOpsNeverRun;

  /// No description provided for @intelligenceOpsLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível ler a situação dos provedores.'**
  String get intelligenceOpsLoadError;

  /// No description provided for @intelligenceScenario.
  ///
  /// In pt, this message translates to:
  /// **'Gerar sinais de demonstração'**
  String get intelligenceScenario;

  /// No description provided for @intelligenceScenarioDetail.
  ///
  /// In pt, this message translates to:
  /// **'Cria 3 sinais fictícios sobre o território e manda para a fila, para testar o fluxo inteiro. A fonte diz que são fictícios.'**
  String get intelligenceScenarioDetail;

  /// No description provided for @intelligenceVerifiedAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas verificados'**
  String get intelligenceVerifiedAlerts;

  /// No description provided for @intelligenceVerifiedAlertsHint.
  ///
  /// In pt, this message translates to:
  /// **'De fontes externas: aprovados pela curadoria ou publicados automaticamente pela política do território (com selo).'**
  String get intelligenceVerifiedAlertsHint;

  /// No description provided for @intelligenceVerifiedAlertsLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar os alertas verificados. Toque para tentar de novo.'**
  String get intelligenceVerifiedAlertsLoadError;

  /// No description provided for @featureIntelligencePolicyDetail.
  ///
  /// In pt, this message translates to:
  /// **'O que entra, prazo da curadoria e quem é avisado'**
  String get featureIntelligencePolicyDetail;

  /// No description provided for @intelligencePolicyThreshold.
  ///
  /// In pt, this message translates to:
  /// **'Nota mínima: {value}'**
  String intelligencePolicyThreshold(String value);

  /// No description provided for @intelligencePolicyMinutes.
  ///
  /// In pt, this message translates to:
  /// **'{value} min'**
  String intelligencePolicyMinutes(String value);

  /// No description provided for @intelligencePolicyHours.
  ///
  /// In pt, this message translates to:
  /// **'{value} h'**
  String intelligencePolicyHours(String value);

  /// No description provided for @intelligenceChangeThreshold.
  ///
  /// In pt, this message translates to:
  /// **'nota mínima {value}'**
  String intelligenceChangeThreshold(String value);

  /// No description provided for @intelligenceChangeSla.
  ///
  /// In pt, this message translates to:
  /// **'prazo {value}'**
  String intelligenceChangeSla(String value);

  /// No description provided for @intelligenceChangeNotify.
  ///
  /// In pt, this message translates to:
  /// **'avisar a partir de {value}'**
  String intelligenceChangeNotify(String value);

  /// No description provided for @intelligenceChangeCategories.
  ///
  /// In pt, this message translates to:
  /// **'categorias: {value}'**
  String intelligenceChangeCategories(String value);

  /// No description provided for @intelligenceChangeAuto.
  ///
  /// In pt, this message translates to:
  /// **'sem revisão: {value}'**
  String intelligenceChangeAuto(String value);

  /// No description provided for @intelligenceOpsQuota.
  ///
  /// In pt, this message translates to:
  /// **'cota de hoje {value}'**
  String intelligenceOpsQuota(String value);

  /// No description provided for @intelligenceOpsLastRun.
  ///
  /// In pt, this message translates to:
  /// **'última busca {value}'**
  String intelligenceOpsLastRun(String value);

  /// No description provided for @intelligenceOpsDrift.
  ///
  /// In pt, this message translates to:
  /// **'O formato da resposta mudou: {value}'**
  String intelligenceOpsDrift(String value);

  /// No description provided for @intelligenceScenarioDone.
  ///
  /// In pt, this message translates to:
  /// **'{value} sinais de demonstração na fila da curadoria.'**
  String intelligenceScenarioDone(String value);

  /// No description provided for @timeJustNow.
  ///
  /// In pt, this message translates to:
  /// **'agora'**
  String get timeJustNow;

  /// No description provided for @timeAgoMinutes.
  ///
  /// In pt, this message translates to:
  /// **'há {value} min'**
  String timeAgoMinutes(String value);

  /// No description provided for @timeAgoHours.
  ///
  /// In pt, this message translates to:
  /// **'há {value} h'**
  String timeAgoHours(String value);

  /// No description provided for @timeToday.
  ///
  /// In pt, this message translates to:
  /// **'hoje {value}'**
  String timeToday(String value);

  /// No description provided for @timeTomorrow.
  ///
  /// In pt, this message translates to:
  /// **'amanhã {value}'**
  String timeTomorrow(String value);

  /// No description provided for @timeYesterday.
  ///
  /// In pt, this message translates to:
  /// **'ontem {value}'**
  String timeYesterday(String value);

  /// No description provided for @intelligenceValidUntil.
  ///
  /// In pt, this message translates to:
  /// **'vale até {value}'**
  String intelligenceValidUntil(String value);

  /// No description provided for @intelligenceEndedAt.
  ///
  /// In pt, this message translates to:
  /// **'encerrado {value}'**
  String intelligenceEndedAt(String value);

  /// No description provided for @intelligenceSeeAlert.
  ///
  /// In pt, this message translates to:
  /// **'Ver alerta'**
  String get intelligenceSeeAlert;

  /// No description provided for @intelligenceSeeOnMap.
  ///
  /// In pt, this message translates to:
  /// **'Ver no mapa'**
  String get intelligenceSeeOnMap;

  /// No description provided for @intelligenceEndAlert.
  ///
  /// In pt, this message translates to:
  /// **'Encerrar alerta'**
  String get intelligenceEndAlert;

  /// No description provided for @intelligenceEndConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Encerrar este alerta?'**
  String get intelligenceEndConfirmTitle;

  /// No description provided for @intelligenceEndConfirmBody.
  ///
  /// In pt, this message translates to:
  /// **'O alerta sai do feed e do mapa e não recebe mais atualizações. A linha do tempo continua guardada.'**
  String get intelligenceEndConfirmBody;

  /// No description provided for @intelligenceEndConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Encerrar'**
  String get intelligenceEndConfirm;

  /// No description provided for @intelligenceEndNote.
  ///
  /// In pt, this message translates to:
  /// **'Encerrado pela curadoria.'**
  String get intelligenceEndNote;

  /// No description provided for @intelligenceAlertEnded.
  ///
  /// In pt, this message translates to:
  /// **'Alerta encerrado.'**
  String get intelligenceAlertEnded;

  /// No description provided for @intelligenceScoreHow.
  ///
  /// In pt, this message translates to:
  /// **'Como a nota foi calculada'**
  String get intelligenceScoreHow;

  /// No description provided for @intelligenceScoreBadge.
  ///
  /// In pt, this message translates to:
  /// **'nota {value}'**
  String intelligenceScoreBadge(String value);

  /// No description provided for @intelligencePolicySummaryTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como funciona aqui'**
  String get intelligencePolicySummaryTitle;

  /// No description provided for @intelligencePolicySummaryCategories.
  ///
  /// In pt, this message translates to:
  /// **'Entram: {value}.'**
  String intelligencePolicySummaryCategories(String value);

  /// No description provided for @intelligencePolicySummaryQueue.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria decide em até {value}.'**
  String intelligencePolicySummaryQueue(String value);

  /// No description provided for @intelligencePolicySummaryThreshold.
  ///
  /// In pt, this message translates to:
  /// **'Pedem decisão os sinais com nota a partir de {value}; os de nota menor só ficam registrados.'**
  String intelligencePolicySummaryThreshold(String value);

  /// No description provided for @intelligencePolicySummaryNotify.
  ///
  /// In pt, this message translates to:
  /// **'Avisa as pessoas a partir de {value}; abaixo disso, só no feed e no mapa.'**
  String intelligencePolicySummaryNotify(String value);

  /// No description provided for @intelligencePolicySummaryAuto.
  ///
  /// In pt, this message translates to:
  /// **'Publicam sem revisão (com selo): {value}.'**
  String intelligencePolicySummaryAuto(String value);

  /// No description provided for @intelligencePolicySummaryNoAuto.
  ///
  /// In pt, this message translates to:
  /// **'Nada publica sem a curadoria.'**
  String get intelligencePolicySummaryNoAuto;

  /// No description provided for @intelligencePolicyUnsaved.
  ///
  /// In pt, this message translates to:
  /// **'Mudanças não salvas'**
  String get intelligencePolicyUnsaved;

  /// No description provided for @intelligencePolicyDiscard.
  ///
  /// In pt, this message translates to:
  /// **'Descartar'**
  String get intelligencePolicyDiscard;

  /// No description provided for @intelligenceHealthHealthy.
  ///
  /// In pt, this message translates to:
  /// **'Saudável'**
  String get intelligenceHealthHealthy;

  /// No description provided for @intelligenceHealthDegraded.
  ///
  /// In pt, this message translates to:
  /// **'Instável'**
  String get intelligenceHealthDegraded;

  /// No description provided for @intelligenceHealthUnhealthy.
  ///
  /// In pt, this message translates to:
  /// **'Fora do ar'**
  String get intelligenceHealthUnhealthy;

  /// No description provided for @intelligenceHealthUnknown.
  ///
  /// In pt, this message translates to:
  /// **'Sem informação'**
  String get intelligenceHealthUnknown;

  /// No description provided for @wellnessActionError.
  ///
  /// In pt, this message translates to:
  /// **'Não deu certo. Tente de novo.'**
  String get wellnessActionError;

  /// No description provided for @wellnessActiveLabel.
  ///
  /// In pt, this message translates to:
  /// **'Visível para o território'**
  String get wellnessActiveLabel;

  /// No description provided for @wellnessAddress.
  ///
  /// In pt, this message translates to:
  /// **'Endereço ou referência'**
  String get wellnessAddress;

  /// No description provided for @wellnessAddressHint.
  ///
  /// In pt, this message translates to:
  /// **'Aparece para quem agenda'**
  String get wellnessAddressHint;

  /// No description provided for @wellnessAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Agenda'**
  String get wellnessAgenda;

  /// No description provided for @wellnessAllCategories.
  ///
  /// In pt, this message translates to:
  /// **'Todos'**
  String get wellnessAllCategories;

  /// No description provided for @wellnessAudienceAll.
  ///
  /// In pt, this message translates to:
  /// **'Moradores e visitantes'**
  String get wellnessAudienceAll;

  /// No description provided for @wellnessAudienceResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores'**
  String get wellnessAudienceResidents;

  /// No description provided for @wellnessAvailable.
  ///
  /// In pt, this message translates to:
  /// **'Liberado'**
  String get wellnessAvailable;

  /// No description provided for @wellnessAvailableTimes.
  ///
  /// In pt, this message translates to:
  /// **'Horários disponíveis'**
  String get wellnessAvailableTimes;

  /// No description provided for @wellnessBook.
  ///
  /// In pt, this message translates to:
  /// **'Agendar'**
  String get wellnessBook;

  /// No description provided for @wellnessBookConflict.
  ///
  /// In pt, this message translates to:
  /// **'Esse horário não está mais disponível. Escolha outro.'**
  String get wellnessBookConflict;

  /// No description provided for @wellnessBookForbidden.
  ///
  /// In pt, this message translates to:
  /// **'Este serviço é só para moradores.'**
  String get wellnessBookForbidden;

  /// No description provided for @wellnessBookedMsg.
  ///
  /// In pt, this message translates to:
  /// **'Sessão agendada! Você recebe a confirmação nos avisos.'**
  String get wellnessBookedMsg;

  /// No description provided for @wellnessCancel.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar'**
  String get wellnessCancel;

  /// No description provided for @wellnessCancelAnytime.
  ///
  /// In pt, this message translates to:
  /// **'Até o início'**
  String get wellnessCancelAnytime;

  /// No description provided for @wellnessCancelBody.
  ///
  /// In pt, this message translates to:
  /// **'A vaga fica livre para outra pessoa.'**
  String get wellnessCancelBody;

  /// No description provided for @wellnessCancelConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar'**
  String get wellnessCancelConfirm;

  /// No description provided for @wellnessCancelNoRefund.
  ///
  /// In pt, this message translates to:
  /// **'O prazo para reembolso já passou: cancelando agora, o valor não volta.'**
  String get wellnessCancelNoRefund;

  /// No description provided for @wellnessCancelSlot.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar horário'**
  String get wellnessCancelSlot;

  /// No description provided for @wellnessCancelSlotBody.
  ///
  /// In pt, this message translates to:
  /// **'Todas as vagas são canceladas, quem pagou recebe o valor de volta e todos são avisados.'**
  String get wellnessCancelSlotBody;

  /// No description provided for @wellnessCancelSlotTitle.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar este horário?'**
  String get wellnessCancelSlotTitle;

  /// No description provided for @wellnessCancelTitle.
  ///
  /// In pt, this message translates to:
  /// **'Cancelar agendamento?'**
  String get wellnessCancelTitle;

  /// No description provided for @wellnessCancellation.
  ///
  /// In pt, this message translates to:
  /// **'Cancelamento com reembolso'**
  String get wellnessCancellation;

  /// No description provided for @wellnessCancellationLabel.
  ///
  /// In pt, this message translates to:
  /// **'Reembolso até'**
  String get wellnessCancellationLabel;

  /// No description provided for @wellnessCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Agendamento cancelado.'**
  String get wellnessCancelled;

  /// No description provided for @wellnessCapacityLabel.
  ///
  /// In pt, this message translates to:
  /// **'Vagas por horário'**
  String get wellnessCapacityLabel;

  /// No description provided for @wellnessCategories.
  ///
  /// In pt, this message translates to:
  /// **'Tipos de serviço'**
  String get wellnessCategories;

  /// No description provided for @wellnessCategory.
  ///
  /// In pt, this message translates to:
  /// **'Categoria'**
  String get wellnessCategory;

  /// No description provided for @wellnessChooseService.
  ///
  /// In pt, this message translates to:
  /// **'Escolha o serviço'**
  String get wellnessChooseService;

  /// No description provided for @wellnessConfirmBooking.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar agendamento'**
  String get wellnessConfirmBooking;

  /// No description provided for @wellnessConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confirme'**
  String get wellnessConfirmTitle;

  /// No description provided for @wellnessDescription.
  ///
  /// In pt, this message translates to:
  /// **'Descrição'**
  String get wellnessDescription;

  /// No description provided for @wellnessDurationLabel.
  ///
  /// In pt, this message translates to:
  /// **'Duração'**
  String get wellnessDurationLabel;

  /// No description provided for @wellnessEditService.
  ///
  /// In pt, this message translates to:
  /// **'Editar serviço'**
  String get wellnessEditService;

  /// No description provided for @wellnessEditSpace.
  ///
  /// In pt, this message translates to:
  /// **'Editar espaço'**
  String get wellnessEditSpace;

  /// No description provided for @wellnessEmptyAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Nada agendado ainda'**
  String get wellnessEmptyAgenda;

  /// No description provided for @wellnessEmptyAgendaHint.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um espaço ou profissional e agende um horário.'**
  String get wellnessEmptyAgendaHint;

  /// No description provided for @wellnessEmptyProviders.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum profissional por aqui ainda'**
  String get wellnessEmptyProviders;

  /// No description provided for @wellnessEmptyProvidersHint.
  ///
  /// In pt, this message translates to:
  /// **'Moradores que atendem podem oferecer seus serviços pela área de quem atende.'**
  String get wellnessEmptyProvidersHint;

  /// No description provided for @wellnessEmptySpaces.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum espaço cadastrado ainda'**
  String get wellnessEmptySpaces;

  /// No description provided for @wellnessEmptySpacesHint.
  ///
  /// In pt, this message translates to:
  /// **'Estúdios, salas e casas holísticas do território aparecem aqui com a agenda.'**
  String get wellnessEmptySpacesHint;

  /// No description provided for @wellnessFormatGroup.
  ///
  /// In pt, this message translates to:
  /// **'Em grupo'**
  String get wellnessFormatGroup;

  /// No description provided for @wellnessFormatIndividual.
  ///
  /// In pt, this message translates to:
  /// **'Individual'**
  String get wellnessFormatIndividual;

  /// No description provided for @wellnessFree.
  ///
  /// In pt, this message translates to:
  /// **'Gratuito'**
  String get wellnessFree;

  /// No description provided for @wellnessFreeNotice.
  ///
  /// In pt, this message translates to:
  /// **'É gratuito: sua vaga já fica confirmada.'**
  String get wellnessFreeNotice;

  /// No description provided for @wellnessFrom.
  ///
  /// In pt, this message translates to:
  /// **'a partir de'**
  String get wellnessFrom;

  /// No description provided for @wellnessHoldExpired.
  ///
  /// In pt, this message translates to:
  /// **'O prazo do Pix acabou. Agende de novo.'**
  String get wellnessHoldExpired;

  /// No description provided for @wellnessHowToPay.
  ///
  /// In pt, this message translates to:
  /// **'Como quem agenda paga'**
  String get wellnessHowToPay;

  /// No description provided for @wellnessIPaid.
  ///
  /// In pt, this message translates to:
  /// **'Já paguei'**
  String get wellnessIPaid;

  /// No description provided for @wellnessInvalidForm.
  ///
  /// In pt, this message translates to:
  /// **'Preencha os campos obrigatórios.'**
  String get wellnessInvalidForm;

  /// No description provided for @wellnessJourneyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Agendar bem-estar'**
  String get wellnessJourneyTitle;

  /// No description provided for @wellnessKeep.
  ///
  /// In pt, this message translates to:
  /// **'Manter'**
  String get wellnessKeep;

  /// No description provided for @wellnessLead.
  ///
  /// In pt, this message translates to:
  /// **'Espaços e profissionais do território, com agenda e pagamento pelo app.'**
  String get wellnessLead;

  /// No description provided for @wellnessMyNextSlots.
  ///
  /// In pt, this message translates to:
  /// **'Meus próximos horários'**
  String get wellnessMyNextSlots;

  /// No description provided for @wellnessMyServices.
  ///
  /// In pt, this message translates to:
  /// **'Meus serviços'**
  String get wellnessMyServices;

  /// No description provided for @wellnessMySpaces.
  ///
  /// In pt, this message translates to:
  /// **'Meus espaços'**
  String get wellnessMySpaces;

  /// No description provided for @wellnessNeedsReceivingAccount.
  ///
  /// In pt, this message translates to:
  /// **'Para cobrar pelo app, cadastre onde receber.'**
  String get wellnessNeedsReceivingAccount;

  /// No description provided for @wellnessNewService.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer serviço'**
  String get wellnessNewService;

  /// No description provided for @wellnessNewSpace.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar espaço'**
  String get wellnessNewSpace;

  /// No description provided for @wellnessNextSlots.
  ///
  /// In pt, this message translates to:
  /// **'Próximos horários'**
  String get wellnessNextSlots;

  /// No description provided for @wellnessNoMyServices.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não oferece serviços.'**
  String get wellnessNoMyServices;

  /// No description provided for @wellnessNoMySlots.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum horário aberto.'**
  String get wellnessNoMySlots;

  /// No description provided for @wellnessNoOpenSlots.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum horário com vaga agora.'**
  String get wellnessNoOpenSlots;

  /// No description provided for @wellnessNoSlots.
  ///
  /// In pt, this message translates to:
  /// **'Sem horários abertos'**
  String get wellnessNoSlots;

  /// No description provided for @wellnessNoSlotsProviderHint.
  ///
  /// In pt, this message translates to:
  /// **'Abra um horário para as pessoas agendarem.'**
  String get wellnessNoSlotsProviderHint;

  /// No description provided for @wellnessNoSlotsSpace.
  ///
  /// In pt, this message translates to:
  /// **'Agenda livre nos próximos 30 dias'**
  String get wellnessNoSlotsSpace;

  /// No description provided for @wellnessNoSlotsSpaceHint.
  ///
  /// In pt, this message translates to:
  /// **'Os horários dos serviços marcados aqui aparecem nesta agenda.'**
  String get wellnessNoSlotsSpaceHint;

  /// No description provided for @wellnessNobodyYet.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém agendou ainda.'**
  String get wellnessNobodyYet;

  /// No description provided for @wellnessOfferHere.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer um serviço aqui'**
  String get wellnessOfferHere;

  /// No description provided for @wellnessOneSpot.
  ///
  /// In pt, this message translates to:
  /// **'1 vaga'**
  String get wellnessOneSpot;

  /// No description provided for @wellnessOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores verificados cadastram espaços e oferecem serviços.'**
  String get wellnessOnlyResidents;

  /// No description provided for @wellnessOpenSlot.
  ///
  /// In pt, this message translates to:
  /// **'Abrir horário'**
  String get wellnessOpenSlot;

  /// No description provided for @wellnessOpenToProvidersHint.
  ///
  /// In pt, this message translates to:
  /// **'Outros profissionais podem marcar serviços aqui; os horários entram na agenda do espaço.'**
  String get wellnessOpenToProvidersHint;

  /// No description provided for @wellnessOpenToProvidersLabel.
  ///
  /// In pt, this message translates to:
  /// **'Aberto a outros profissionais'**
  String get wellnessOpenToProvidersLabel;

  /// No description provided for @wellnessPastBookings.
  ///
  /// In pt, this message translates to:
  /// **'Passados'**
  String get wellnessPastBookings;

  /// No description provided for @wellnessPaused.
  ///
  /// In pt, this message translates to:
  /// **'Pausado'**
  String get wellnessPaused;

  /// No description provided for @wellnessPayNow.
  ///
  /// In pt, this message translates to:
  /// **'Pagar'**
  String get wellnessPayNow;

  /// No description provided for @wellnessPayTitle.
  ///
  /// In pt, this message translates to:
  /// **'Pagamento'**
  String get wellnessPayTitle;

  /// No description provided for @wellnessPaymentDirect.
  ///
  /// In pt, this message translates to:
  /// **'No local'**
  String get wellnessPaymentDirect;

  /// No description provided for @wellnessPaymentFree.
  ///
  /// In pt, this message translates to:
  /// **'Gratuito'**
  String get wellnessPaymentFree;

  /// No description provided for @wellnessPaymentInApp.
  ///
  /// In pt, this message translates to:
  /// **'Pix pelo app'**
  String get wellnessPaymentInApp;

  /// No description provided for @wellnessPixPending.
  ///
  /// In pt, this message translates to:
  /// **'O pagamento ainda não caiu. Espere um pouco e tente de novo.'**
  String get wellnessPixPending;

  /// No description provided for @wellnessPlace.
  ///
  /// In pt, this message translates to:
  /// **'Local'**
  String get wellnessPlace;

  /// No description provided for @wellnessPlaceToArrange.
  ///
  /// In pt, this message translates to:
  /// **'A combinar com o profissional'**
  String get wellnessPlaceToArrange;

  /// No description provided for @wellnessPriceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Preço por pessoa'**
  String get wellnessPriceLabel;

  /// No description provided for @wellnessProfessional.
  ///
  /// In pt, this message translates to:
  /// **'Profissional'**
  String get wellnessProfessional;

  /// No description provided for @wellnessProviderArea.
  ///
  /// In pt, this message translates to:
  /// **'Para quem atende'**
  String get wellnessProviderArea;

  /// No description provided for @wellnessProviderLead.
  ///
  /// In pt, this message translates to:
  /// **'Seus serviços, horários e o que você tem a receber.'**
  String get wellnessProviderLead;

  /// No description provided for @wellnessReceivables.
  ///
  /// In pt, this message translates to:
  /// **'Recebimentos'**
  String get wellnessReceivables;

  /// No description provided for @wellnessRefundPolicyHint.
  ///
  /// In pt, this message translates to:
  /// **'Cancelando dentro do prazo do serviço, o valor volta. Se o profissional cancelar, sempre volta.'**
  String get wellnessRefundPolicyHint;

  /// No description provided for @wellnessReleased.
  ///
  /// In pt, this message translates to:
  /// **'Liberado'**
  String get wellnessReleased;

  /// No description provided for @wellnessResidentsOnlyShort.
  ///
  /// In pt, this message translates to:
  /// **'só moradores'**
  String get wellnessResidentsOnlyShort;

  /// No description provided for @wellnessSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar'**
  String get wellnessSave;

  /// No description provided for @wellnessSaved.
  ///
  /// In pt, this message translates to:
  /// **'Salvo.'**
  String get wellnessSaved;

  /// No description provided for @wellnessScheduled.
  ///
  /// In pt, this message translates to:
  /// **'A liberar'**
  String get wellnessScheduled;

  /// No description provided for @wellnessSeeAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Ver agenda'**
  String get wellnessSeeAgenda;

  /// No description provided for @wellnessSelectedSpace.
  ///
  /// In pt, this message translates to:
  /// **'Espaço escolhido'**
  String get wellnessSelectedSpace;

  /// No description provided for @wellnessService.
  ///
  /// In pt, this message translates to:
  /// **'Serviço'**
  String get wellnessService;

  /// No description provided for @wellnessServiceTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nome do serviço'**
  String get wellnessServiceTitle;

  /// No description provided for @wellnessServiceTitleHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: Yoga ao nascer do sol'**
  String get wellnessServiceTitleHint;

  /// No description provided for @wellnessSessionCancelled.
  ///
  /// In pt, this message translates to:
  /// **'cancelado'**
  String get wellnessSessionCancelled;

  /// No description provided for @wellnessSetUp.
  ///
  /// In pt, this message translates to:
  /// **'Cadastrar'**
  String get wellnessSetUp;

  /// No description provided for @wellnessSlotActions.
  ///
  /// In pt, this message translates to:
  /// **'Ações do horário'**
  String get wellnessSlotActions;

  /// No description provided for @wellnessSlotCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Horário cancelado. Quem agendou foi avisado.'**
  String get wellnessSlotCancelled;

  /// No description provided for @wellnessSlotOpened.
  ///
  /// In pt, this message translates to:
  /// **'Horário aberto.'**
  String get wellnessSlotOpened;

  /// No description provided for @wellnessSlotOverlap.
  ///
  /// In pt, this message translates to:
  /// **'Você já tem um horário que cruza com este.'**
  String get wellnessSlotOverlap;

  /// No description provided for @wellnessSoldOut.
  ///
  /// In pt, this message translates to:
  /// **'Esgotado'**
  String get wellnessSoldOut;

  /// No description provided for @wellnessSpaceName.
  ///
  /// In pt, this message translates to:
  /// **'Nome do espaço'**
  String get wellnessSpaceName;

  /// No description provided for @wellnessSpaceOpenToProviders.
  ///
  /// In pt, this message translates to:
  /// **'Agenda compartilhada'**
  String get wellnessSpaceOpenToProviders;

  /// No description provided for @wellnessSpaceOwnAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Agenda do espaço'**
  String get wellnessSpaceOwnAgenda;

  /// No description provided for @wellnessStatusAwaitingPayment.
  ///
  /// In pt, this message translates to:
  /// **'Aguardando Pix'**
  String get wellnessStatusAwaitingPayment;

  /// No description provided for @wellnessStatusCancelled.
  ///
  /// In pt, this message translates to:
  /// **'Cancelado'**
  String get wellnessStatusCancelled;

  /// No description provided for @wellnessStatusConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Confirmado'**
  String get wellnessStatusConfirmed;

  /// No description provided for @wellnessStatusRefunded.
  ///
  /// In pt, this message translates to:
  /// **'Reembolsado'**
  String get wellnessStatusRefunded;

  /// No description provided for @wellnessTabAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Minha agenda'**
  String get wellnessTabAgenda;

  /// No description provided for @wellnessTabProviders.
  ///
  /// In pt, this message translates to:
  /// **'Profissionais'**
  String get wellnessTabProviders;

  /// No description provided for @wellnessTabSpaces.
  ///
  /// In pt, this message translates to:
  /// **'Espaços'**
  String get wellnessTabSpaces;

  /// No description provided for @wellnessTime.
  ///
  /// In pt, this message translates to:
  /// **'Horário'**
  String get wellnessTime;

  /// No description provided for @wellnessValue.
  ///
  /// In pt, this message translates to:
  /// **'Valor'**
  String get wellnessValue;

  /// No description provided for @wellnessWhoBooked.
  ///
  /// In pt, this message translates to:
  /// **'Quem agendou'**
  String get wellnessWhoBooked;

  /// No description provided for @wellnessWhoCanBook.
  ///
  /// In pt, this message translates to:
  /// **'Quem pode agendar'**
  String get wellnessWhoCanBook;

  /// No description provided for @wellnessCancelUntil.
  ///
  /// In pt, this message translates to:
  /// **'Até {hours} h antes'**
  String wellnessCancelUntil(String hours);

  /// No description provided for @wellnessCancelWithRefund.
  ///
  /// In pt, this message translates to:
  /// **'Você recebe {amount} de volta.'**
  String wellnessCancelWithRefund(String amount);

  /// No description provided for @wellnessDirectNotice.
  ///
  /// In pt, this message translates to:
  /// **'O pagamento é combinado direto com {name}, no local. Sua vaga já fica confirmada.'**
  String wellnessDirectNotice(String name);

  /// No description provided for @wellnessFeeInfo.
  ///
  /// In pt, this message translates to:
  /// **'Taxa da plataforma de {percent}%: você recebe {net} por pessoa, depois do atendimento.'**
  String wellnessFeeInfo(String percent, String net);

  /// No description provided for @wellnessFeeShort.
  ///
  /// In pt, this message translates to:
  /// **'taxa {amount}'**
  String wellnessFeeShort(String amount);

  /// No description provided for @wellnessHoldUntil.
  ///
  /// In pt, this message translates to:
  /// **'Sua vaga fica guardada até {time}. Depois disso, ela volta a ficar livre.'**
  String wellnessHoldUntil(String time);

  /// No description provided for @wellnessHoursBefore.
  ///
  /// In pt, this message translates to:
  /// **'{hours} h antes'**
  String wellnessHoursBefore(String hours);

  /// No description provided for @wellnessInAppNotice.
  ///
  /// In pt, this message translates to:
  /// **'Pagamento por Pix pelo app. Sua vaga fica guardada por {minutes} minutos enquanto o pagamento cai.'**
  String wellnessInAppNotice(String minutes);

  /// No description provided for @wellnessPayOnSite.
  ///
  /// In pt, this message translates to:
  /// **'{price} no local'**
  String wellnessPayOnSite(String price);

  /// No description provided for @wellnessPayWithPix.
  ///
  /// In pt, this message translates to:
  /// **'Pagar {price} com Pix'**
  String wellnessPayWithPix(String price);

  /// No description provided for @wellnessPriceTooHigh.
  ///
  /// In pt, this message translates to:
  /// **'O preço máximo é {max}.'**
  String wellnessPriceTooHigh(String max);

  /// No description provided for @wellnessReceivablesHint.
  ///
  /// In pt, this message translates to:
  /// **'Valores já sem a taxa da plataforma ({fees} no total). A sua parte vai direto para a sua conta de recebimento pelo provedor de pagamento; fica "a liberar" até o atendimento acontecer.'**
  String wellnessReceivablesHint(String fees);

  /// No description provided for @wellnessRefundInfo.
  ///
  /// In pt, this message translates to:
  /// **'Reembolso de {amount}'**
  String wellnessRefundInfo(String amount);

  /// No description provided for @wellnessReleaseOn.
  ///
  /// In pt, this message translates to:
  /// **'Liberado em {when}'**
  String wellnessReleaseOn(String when);

  /// No description provided for @wellnessSpaceBy.
  ///
  /// In pt, this message translates to:
  /// **'Cuidado por {name}'**
  String wellnessSpaceBy(String name);

  /// No description provided for @wellnessSpots.
  ///
  /// In pt, this message translates to:
  /// **'{count} vagas'**
  String wellnessSpots(String count);

  /// No description provided for @wellnessRefundWindowPassed.
  ///
  /// In pt, this message translates to:
  /// **'O prazo do reembolso acabou enquanto você decidia. Nada foi cancelado; confira de novo.'**
  String get wellnessRefundWindowPassed;

  /// No description provided for @wellnessCancelledRefund.
  ///
  /// In pt, this message translates to:
  /// **'Agendamento cancelado. {amount} volta para você.'**
  String wellnessCancelledRefund(String amount);

  /// No description provided for @wellnessReviews.
  ///
  /// In pt, this message translates to:
  /// **'Avaliações'**
  String get wellnessReviews;

  /// No description provided for @wellnessSpaceRequests.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos para atender aqui'**
  String get wellnessSpaceRequests;

  /// No description provided for @wellnessAccept.
  ///
  /// In pt, this message translates to:
  /// **'Aceitar'**
  String get wellnessAccept;

  /// No description provided for @wellnessReject.
  ///
  /// In pt, this message translates to:
  /// **'Recusar'**
  String get wellnessReject;

  /// No description provided for @wellnessRequestApproved.
  ///
  /// In pt, this message translates to:
  /// **'Serviço aceito. O profissional foi avisado.'**
  String get wellnessRequestApproved;

  /// No description provided for @wellnessRequestRejected.
  ///
  /// In pt, this message translates to:
  /// **'Pedido recusado. O profissional foi avisado.'**
  String get wellnessRequestRejected;

  /// No description provided for @wellnessPhotos.
  ///
  /// In pt, this message translates to:
  /// **'Fotos e vídeo'**
  String get wellnessPhotos;

  /// No description provided for @wellnessSavedAwaitingSpace.
  ///
  /// In pt, this message translates to:
  /// **'Salvo. O espaço precisa aceitar antes de você abrir horários lá.'**
  String get wellnessSavedAwaitingSpace;

  /// No description provided for @wellnessSpaceApprovalHint.
  ///
  /// In pt, this message translates to:
  /// **'Quem cuida do espaço recebe um pedido e precisa aceitar antes de você abrir horários lá.'**
  String get wellnessSpaceApprovalHint;

  /// No description provided for @wellnessRepeatWeekly.
  ///
  /// In pt, this message translates to:
  /// **'Repetir toda semana'**
  String get wellnessRepeatWeekly;

  /// No description provided for @wellnessOnlyOnce.
  ///
  /// In pt, this message translates to:
  /// **'Só esta vez'**
  String get wellnessOnlyOnce;

  /// No description provided for @wellnessReview.
  ///
  /// In pt, this message translates to:
  /// **'Avaliar'**
  String get wellnessReview;

  /// No description provided for @wellnessReviewTitle.
  ///
  /// In pt, this message translates to:
  /// **'Como foi?'**
  String get wellnessReviewTitle;

  /// No description provided for @wellnessReviewComment.
  ///
  /// In pt, this message translates to:
  /// **'Comentário (opcional)'**
  String get wellnessReviewComment;

  /// No description provided for @wellnessReviewThanks.
  ///
  /// In pt, this message translates to:
  /// **'Obrigado pela avaliação!'**
  String get wellnessReviewThanks;

  /// No description provided for @wellnessSend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar'**
  String get wellnessSend;

  /// No description provided for @wellnessAwaitingSpace.
  ///
  /// In pt, this message translates to:
  /// **'Esperando {space} aceitar o serviço. Você abre horários lá depois do aceite.'**
  String wellnessAwaitingSpace(String space);

  /// No description provided for @wellnessRejectedBySpace.
  ///
  /// In pt, this message translates to:
  /// **'{space} não vai receber este serviço. Escolha outro lugar para abrir horários.'**
  String wellnessRejectedBySpace(String space);

  /// No description provided for @wellnessSlotsOpened.
  ///
  /// In pt, this message translates to:
  /// **'{count} horários abertos.'**
  String wellnessSlotsOpened(String count);

  /// No description provided for @wellnessSlotsOpenedSkipped.
  ///
  /// In pt, this message translates to:
  /// **'{count} horários abertos; {skipped} semanas ficaram de fora (cruzam com outro horário ou passam do limite).'**
  String wellnessSlotsOpenedSkipped(String count, String skipped);

  /// No description provided for @wellnessWeeksCount.
  ///
  /// In pt, this message translates to:
  /// **'{count} semanas'**
  String wellnessWeeksCount(String count);

  /// No description provided for @wellnessStars.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{1 estrela} other{{count} estrelas}}'**
  String wellnessStars(int count);

  /// No description provided for @productStockLabel.
  ///
  /// In pt, this message translates to:
  /// **'Estoque (opcional)'**
  String get productStockLabel;

  /// No description provided for @productStockHint.
  ///
  /// In pt, this message translates to:
  /// **'Deixe em branco se não controla quantidade.'**
  String get productStockHint;

  /// No description provided for @productSoldOut.
  ///
  /// In pt, this message translates to:
  /// **'Esgotado'**
  String get productSoldOut;

  /// No description provided for @productStockLeft.
  ///
  /// In pt, this message translates to:
  /// **'Restam {count}'**
  String productStockLeft(String count);

  /// No description provided for @forgotPassword.
  ///
  /// In pt, this message translates to:
  /// **'Esqueci minha senha'**
  String get forgotPassword;

  /// No description provided for @forgotPasswordSent.
  ///
  /// In pt, this message translates to:
  /// **'Se houver conta com senha neste e-mail, enviamos um link para criar uma nova senha.'**
  String get forgotPasswordSent;

  /// No description provided for @resetPasswordTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nova senha'**
  String get resetPasswordTitle;

  /// No description provided for @resetPasswordSubtitle.
  ///
  /// In pt, this message translates to:
  /// **'Abra o link do e-mail neste aparelho ou cole o código dele aqui.'**
  String get resetPasswordSubtitle;

  /// No description provided for @resetPasswordCode.
  ///
  /// In pt, this message translates to:
  /// **'Código do e-mail'**
  String get resetPasswordCode;

  /// No description provided for @resetPasswordCodeHint.
  ///
  /// In pt, this message translates to:
  /// **'Cole o código que veio no link'**
  String get resetPasswordCodeHint;

  /// No description provided for @resetPasswordNew.
  ///
  /// In pt, this message translates to:
  /// **'Nova senha'**
  String get resetPasswordNew;

  /// No description provided for @resetPasswordSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar nova senha'**
  String get resetPasswordSave;

  /// No description provided for @resetPasswordDone.
  ///
  /// In pt, this message translates to:
  /// **'Senha trocada. Entre com a nova senha.'**
  String get resetPasswordDone;

  /// No description provided for @resetPasswordInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Este link venceu ou já foi usado. Peça outro.'**
  String get resetPasswordInvalid;

  /// No description provided for @resetPasswordResend.
  ///
  /// In pt, this message translates to:
  /// **'Enviar outro link'**
  String get resetPasswordResend;

  /// No description provided for @emailConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar e-mail'**
  String get emailConfirmTitle;

  /// No description provided for @emailConfirmWorking.
  ///
  /// In pt, this message translates to:
  /// **'Confirmando seu e-mail…'**
  String get emailConfirmWorking;

  /// No description provided for @emailConfirmDone.
  ///
  /// In pt, this message translates to:
  /// **'E-mail confirmado. Agora você pode publicar, vender e pedir residência.'**
  String get emailConfirmDone;

  /// No description provided for @emailConfirmInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Este link de confirmação é inválido ou venceu. Entre no app e peça um novo.'**
  String get emailConfirmInvalid;

  /// No description provided for @emailConfirmContinue.
  ///
  /// In pt, this message translates to:
  /// **'Continuar'**
  String get emailConfirmContinue;

  /// No description provided for @emailConfirmBanner.
  ///
  /// In pt, this message translates to:
  /// **'Confirme seu e-mail para publicar, vender e pedir residência. Enviamos um link para você.'**
  String get emailConfirmBanner;

  /// No description provided for @emailConfirmResend.
  ///
  /// In pt, this message translates to:
  /// **'Reenviar link'**
  String get emailConfirmResend;

  /// No description provided for @emailConfirmResent.
  ///
  /// In pt, this message translates to:
  /// **'Link reenviado. Confira sua caixa de entrada.'**
  String get emailConfirmResent;

  /// No description provided for @logoutAllDevices.
  ///
  /// In pt, this message translates to:
  /// **'Sair de todos os aparelhos'**
  String get logoutAllDevices;

  /// No description provided for @logoutAllDevicesBody.
  ///
  /// In pt, this message translates to:
  /// **'Todas as sessões abertas desta conta, inclusive esta, serão encerradas.'**
  String get logoutAllDevicesBody;

  /// No description provided for @territoryFinance.
  ///
  /// In pt, this message translates to:
  /// **'Finanças do território'**
  String get territoryFinance;

  /// No description provided for @territoryFinanceLead.
  ///
  /// In pt, this message translates to:
  /// **'Vendas pagas, taxa e divisão no território nos últimos {days} dias.'**
  String territoryFinanceLead(String days);

  /// No description provided for @territoryFinanceSales.
  ///
  /// In pt, this message translates to:
  /// **'Vendas pagas'**
  String get territoryFinanceSales;

  /// No description provided for @territoryFinanceGross.
  ///
  /// In pt, this message translates to:
  /// **'Vendido'**
  String get territoryFinanceGross;

  /// No description provided for @territoryFinanceFee.
  ///
  /// In pt, this message translates to:
  /// **'Taxa'**
  String get territoryFinanceFee;

  /// No description provided for @territoryFinanceSplit.
  ///
  /// In pt, this message translates to:
  /// **'Divisão da taxa'**
  String get territoryFinanceSplit;

  /// No description provided for @territoryFinanceImplementer.
  ///
  /// In pt, this message translates to:
  /// **'Quem implanta'**
  String get territoryFinanceImplementer;

  /// No description provided for @territoryFinanceFund.
  ///
  /// In pt, this message translates to:
  /// **'Fundo do território'**
  String get territoryFinanceFund;

  /// No description provided for @territoryFinancePlatform.
  ///
  /// In pt, this message translates to:
  /// **'Plataforma'**
  String get territoryFinancePlatform;

  /// No description provided for @territoryFinanceNet.
  ///
  /// In pt, this message translates to:
  /// **'Saldo da plataforma no território'**
  String get territoryFinanceNet;

  /// No description provided for @territoryFinanceNoSales.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma venda paga no período.'**
  String get territoryFinanceNoSales;

  /// No description provided for @territoryFinanceTeam.
  ///
  /// In pt, this message translates to:
  /// **'Gestão financeira'**
  String get territoryFinanceTeam;

  /// No description provided for @territoryFinanceTeamLead.
  ///
  /// In pt, this message translates to:
  /// **'Moradores nomeados pela curadoria para cuidar das finanças do território. Até {max} pessoas.'**
  String territoryFinanceTeamLead(String max);

  /// No description provided for @territoryFinanceTeamLeadNoMax.
  ///
  /// In pt, this message translates to:
  /// **'Moradores nomeados pela curadoria para cuidar das finanças do território.'**
  String get territoryFinanceTeamLeadNoMax;

  /// No description provided for @territoryFinanceTeamEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém na gestão financeira ainda.'**
  String get territoryFinanceTeamEmpty;

  /// No description provided for @territoryFinanceSince.
  ///
  /// In pt, this message translates to:
  /// **'Desde {date}'**
  String territoryFinanceSince(String date);

  /// No description provided for @territoryFinanceAppoint.
  ///
  /// In pt, this message translates to:
  /// **'Nomear morador'**
  String get territoryFinanceAppoint;

  /// No description provided for @territoryFinanceAppointSearch.
  ///
  /// In pt, this message translates to:
  /// **'Buscar morador pelo nome'**
  String get territoryFinanceAppointSearch;

  /// No description provided for @territoryFinanceAppointNone.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum morador encontrado.'**
  String get territoryFinanceAppointNone;

  /// No description provided for @territoryFinanceAppointed.
  ///
  /// In pt, this message translates to:
  /// **'{name} agora faz parte da gestão financeira.'**
  String territoryFinanceAppointed(String name);

  /// No description provided for @territoryFinanceRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar da gestão'**
  String get territoryFinanceRemove;

  /// No description provided for @territoryFinanceLeave.
  ///
  /// In pt, this message translates to:
  /// **'Sair da gestão'**
  String get territoryFinanceLeave;

  /// No description provided for @territoryFinanceRemoved.
  ///
  /// In pt, this message translates to:
  /// **'Gestão financeira atualizada.'**
  String get territoryFinanceRemoved;

  /// No description provided for @territoryFinanceFull.
  ///
  /// In pt, this message translates to:
  /// **'A gestão está completa.'**
  String get territoryFinanceFull;

  /// No description provided for @territoryFinanceOnlyCurators.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria vê a gestão; os números ficam com quem ela nomear.'**
  String get territoryFinanceOnlyCurators;

  /// No description provided for @territoryFinanceYou.
  ///
  /// In pt, this message translates to:
  /// **'Você'**
  String get territoryFinanceYou;

  /// No description provided for @dataSourcesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fontes de dados'**
  String get dataSourcesTitle;

  /// No description provided for @dataSourcesManageHint.
  ///
  /// In pt, this message translates to:
  /// **'Mapa e alertas vindos de dados abertos'**
  String get dataSourcesManageHint;

  /// No description provided for @dataSourcesLead.
  ///
  /// In pt, this message translates to:
  /// **'O território já nasce com o que existe em dados abertos. Lugares entram no mapa como sugestão, para os moradores confirmarem. Cada fonte vem ligada; desligue o que não faz sentido aqui.'**
  String get dataSourcesLead;

  /// No description provided for @dataSourcesEmptyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma fonte de dados para este território'**
  String get dataSourcesEmptyTitle;

  /// No description provided for @dataSourcesEmptyHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando houver dados abertos sobre esta região (lugares, alertas, referências), eles aparecem aqui para a curadoria ligar ou desligar.'**
  String get dataSourcesEmptyHint;

  /// No description provided for @dataSourcesKindAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get dataSourcesKindAlerts;

  /// No description provided for @dataSourcesKindPlaces.
  ///
  /// In pt, this message translates to:
  /// **'Lugares'**
  String get dataSourcesKindPlaces;

  /// No description provided for @dataSourcesKindReference.
  ///
  /// In pt, this message translates to:
  /// **'Dados oficiais'**
  String get dataSourcesKindReference;

  /// No description provided for @dataSourcesKindKnowledge.
  ///
  /// In pt, this message translates to:
  /// **'Conhecimento'**
  String get dataSourcesKindKnowledge;

  /// No description provided for @dataSourcesComingSoon.
  ///
  /// In pt, this message translates to:
  /// **'Em breve'**
  String get dataSourcesComingSoon;

  /// No description provided for @dataSourcesNeverRun.
  ///
  /// In pt, this message translates to:
  /// **'Ainda não atualizada'**
  String get dataSourcesNeverRun;

  /// No description provided for @dataSourcesLastRun.
  ///
  /// In pt, this message translates to:
  /// **'Atualizada em {date} · {count} novos'**
  String dataSourcesLastRun(String date, String count);

  /// No description provided for @dataSourcesLastError.
  ///
  /// In pt, this message translates to:
  /// **'A última atualização falhou; tentamos de novo em breve.'**
  String get dataSourcesLastError;

  /// No description provided for @dataSourcesEvery.
  ///
  /// In pt, this message translates to:
  /// **'A cada {interval}'**
  String dataSourcesEvery(String interval);

  /// No description provided for @dataSourcesFrequency.
  ///
  /// In pt, this message translates to:
  /// **'Frequência de atualização'**
  String get dataSourcesFrequency;

  /// No description provided for @dataSourcesDefault.
  ///
  /// In pt, this message translates to:
  /// **'Padrão ({interval})'**
  String dataSourcesDefault(String interval);

  /// No description provided for @dataSourcesRunNow.
  ///
  /// In pt, this message translates to:
  /// **'Atualizar agora'**
  String get dataSourcesRunNow;

  /// No description provided for @dataSourcesRunDone.
  ///
  /// In pt, this message translates to:
  /// **'Pronto: {count} novidades no território.'**
  String dataSourcesRunDone(String count);

  /// No description provided for @dataSourcesLicense.
  ///
  /// In pt, this message translates to:
  /// **'Licença: {license}'**
  String dataSourcesLicense(String license);

  /// No description provided for @dataSourcesAdminOnly.
  ///
  /// In pt, this message translates to:
  /// **'Alerta oficial de risco: só a administração da plataforma pode desligar.'**
  String get dataSourcesAdminOnly;

  /// No description provided for @dataSourcesComingSoonDetail.
  ///
  /// In pt, this message translates to:
  /// **'Ainda sem conector. A sua escolha fica guardada e vale quando a fonte chegar.'**
  String get dataSourcesComingSoonDetail;

  /// No description provided for @dataSourcesLoadError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível carregar as fontes.'**
  String get dataSourcesLoadError;

  /// No description provided for @dataSourcesSaveError.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível salvar. Tente de novo.'**
  String get dataSourcesSaveError;

  /// No description provided for @dataSourcesMinutes.
  ///
  /// In pt, this message translates to:
  /// **'{count} min'**
  String dataSourcesMinutes(String count);

  /// No description provided for @dataSourcesHours.
  ///
  /// In pt, this message translates to:
  /// **'{count} h'**
  String dataSourcesHours(String count);

  /// No description provided for @dataSourcesOneDay.
  ///
  /// In pt, this message translates to:
  /// **'1 dia'**
  String get dataSourcesOneDay;

  /// No description provided for @dataSourcesDays.
  ///
  /// In pt, this message translates to:
  /// **'{count} dias'**
  String dataSourcesDays(String count);

  /// No description provided for @mapPlaceCopied.
  ///
  /// In pt, this message translates to:
  /// **'Copiado'**
  String get mapPlaceCopied;

  /// No description provided for @mapPlaceDataCredit.
  ///
  /// In pt, this message translates to:
  /// **'Dados: © OpenStreetMap contributors'**
  String get mapPlaceDataCredit;

  /// No description provided for @mapPlaceKind.
  ///
  /// In pt, this message translates to:
  /// **'{kind, select, waterfall{Cachoeira} beach{Praia} peak{Pico / morro} viewpoint{Mirante} nature{Área natural} park{Parque / praça} camping{Camping} lodging{Hospedagem} food{Comer e beber} shop{Comércio} health{Saúde} school{Escola} worship{Templo / igreja} government{Órgão público} bank{Banco} fuel{Posto de combustível} attraction{Atração turística} sport{Esporte e lazer} service{Serviço} other{Lugar no mapa}}'**
  String mapPlaceKind(String kind);

  /// No description provided for @mapPlaceToConfirm.
  ///
  /// In pt, this message translates to:
  /// **'a confirmar'**
  String get mapPlaceToConfirm;

  /// No description provided for @mapFilterNature.
  ///
  /// In pt, this message translates to:
  /// **'Natureza'**
  String get mapFilterNature;

  /// No description provided for @mapFilterFood.
  ///
  /// In pt, this message translates to:
  /// **'Comer'**
  String get mapFilterFood;

  /// No description provided for @mapFilterLodging.
  ///
  /// In pt, this message translates to:
  /// **'Hospedagem'**
  String get mapFilterLodging;

  /// No description provided for @mapFilterShopping.
  ///
  /// In pt, this message translates to:
  /// **'Compras'**
  String get mapFilterShopping;

  /// No description provided for @mapFilterHealth.
  ///
  /// In pt, this message translates to:
  /// **'Saúde'**
  String get mapFilterHealth;

  /// No description provided for @mapFilterServices.
  ///
  /// In pt, this message translates to:
  /// **'Serviços'**
  String get mapFilterServices;

  /// No description provided for @mapFilterTours.
  ///
  /// In pt, this message translates to:
  /// **'Passeios'**
  String get mapFilterTours;

  /// No description provided for @mapFilterAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas'**
  String get mapFilterAlerts;

  /// No description provided for @mapFilterEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos'**
  String get mapFilterEvents;

  /// No description provided for @navCreate.
  ///
  /// In pt, this message translates to:
  /// **'Criar'**
  String get navCreate;

  /// No description provided for @navTerritory.
  ///
  /// In pt, this message translates to:
  /// **'Território'**
  String get navTerritory;

  /// No description provided for @myTerritoryTitle.
  ///
  /// In pt, this message translates to:
  /// **'Meu Território'**
  String get myTerritoryTitle;

  /// No description provided for @myTerritoryIntroPrefix.
  ///
  /// In pt, this message translates to:
  /// **'O que está acontecendo em '**
  String get myTerritoryIntroPrefix;

  /// No description provided for @myTerritoryIntroSuffix.
  ///
  /// In pt, this message translates to:
  /// **' e como você pode ajudar.'**
  String get myTerritoryIntroSuffix;

  /// No description provided for @myTerritoryIntro.
  ///
  /// In pt, this message translates to:
  /// **'O que está acontecendo no território e como você pode ajudar.'**
  String get myTerritoryIntro;

  /// No description provided for @intentCooperate.
  ///
  /// In pt, this message translates to:
  /// **'Cooperar'**
  String get intentCooperate;

  /// No description provided for @intentTrade.
  ///
  /// In pt, this message translates to:
  /// **'Trocar e comprar'**
  String get intentTrade;

  /// No description provided for @intentCare.
  ///
  /// In pt, this message translates to:
  /// **'Cuidar'**
  String get intentCare;

  /// No description provided for @intentParticipate.
  ///
  /// In pt, this message translates to:
  /// **'Participar'**
  String get intentParticipate;

  /// No description provided for @needsYouTitle.
  ///
  /// In pt, this message translates to:
  /// **'Precisa de você'**
  String get needsYouTitle;

  /// No description provided for @needsYouEmptyTitle.
  ///
  /// In pt, this message translates to:
  /// **'Nada pedindo ajuda agora'**
  String get needsYouEmptyTitle;

  /// No description provided for @needsYouEmptyText.
  ///
  /// In pt, this message translates to:
  /// **'Peça ou ofereça algo: os vizinhos respondem.'**
  String get needsYouEmptyText;

  /// No description provided for @needsYouAskOrOffer.
  ///
  /// In pt, this message translates to:
  /// **'Pedir ou oferecer'**
  String get needsYouAskOrOffer;

  /// No description provided for @needsYouEventMeta.
  ///
  /// In pt, this message translates to:
  /// **'Evento · confirme presença'**
  String get needsYouEventMeta;

  /// No description provided for @needsYouVotingMeta.
  ///
  /// In pt, this message translates to:
  /// **'Votação aberta · seu voto conta'**
  String get needsYouVotingMeta;

  /// No description provided for @allFeaturesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Todas as funcionalidades'**
  String get allFeaturesTitle;

  /// No description provided for @allFeaturesHint.
  ///
  /// In pt, this message translates to:
  /// **'O diretório completo, para ir direto ao que procura.'**
  String get allFeaturesHint;

  /// No description provided for @createSheetTitle.
  ///
  /// In pt, this message translates to:
  /// **'O que você quer fazer?'**
  String get createSheetTitle;

  /// No description provided for @createShareTitle.
  ///
  /// In pt, this message translates to:
  /// **'Compartilhar um momento'**
  String get createShareTitle;

  /// No description provided for @createShareHint.
  ///
  /// In pt, this message translates to:
  /// **'Foto ou texto'**
  String get createShareHint;

  /// No description provided for @createOfferTitle.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer algo'**
  String get createOfferTitle;

  /// No description provided for @createOfferHint.
  ///
  /// In pt, this message translates to:
  /// **'Doar, emprestar ou oferecer o que você faz'**
  String get createOfferHint;

  /// No description provided for @createAskTitle.
  ///
  /// In pt, this message translates to:
  /// **'Pedir algo'**
  String get createAskTitle;

  /// No description provided for @createAskHint.
  ///
  /// In pt, this message translates to:
  /// **'Os vizinhos respondem'**
  String get createAskHint;

  /// No description provided for @createGroupOrganize.
  ///
  /// In pt, this message translates to:
  /// **'Organizar'**
  String get createGroupOrganize;

  /// No description provided for @createGroupTrade.
  ///
  /// In pt, this message translates to:
  /// **'Trocar e vender'**
  String get createGroupTrade;

  /// No description provided for @createIntentEvent.
  ///
  /// In pt, this message translates to:
  /// **'Evento'**
  String get createIntentEvent;

  /// No description provided for @createProposal.
  ///
  /// In pt, this message translates to:
  /// **'Proposta comunitária'**
  String get createProposal;

  /// No description provided for @createTrade.
  ///
  /// In pt, this message translates to:
  /// **'Troca'**
  String get createTrade;

  /// No description provided for @createSell.
  ///
  /// In pt, this message translates to:
  /// **'Vender no mercado'**
  String get createSell;

  /// No description provided for @feedCtxEvent.
  ///
  /// In pt, this message translates to:
  /// **'Evento'**
  String get feedCtxEvent;

  /// No description provided for @feedCtxVoting.
  ///
  /// In pt, this message translates to:
  /// **'Votação'**
  String get feedCtxVoting;

  /// No description provided for @feedCtxGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Compra coletiva'**
  String get feedCtxGroupBuy;

  /// No description provided for @feedCtxNeed.
  ///
  /// In pt, this message translates to:
  /// **'Pedido'**
  String get feedCtxNeed;

  /// No description provided for @feedCtxOffer.
  ///
  /// In pt, this message translates to:
  /// **'Oferta'**
  String get feedCtxOffer;

  /// No description provided for @feedCtxTrade.
  ///
  /// In pt, this message translates to:
  /// **'Troca'**
  String get feedCtxTrade;

  /// No description provided for @feedCtxActParticipate.
  ///
  /// In pt, this message translates to:
  /// **'Participar'**
  String get feedCtxActParticipate;

  /// No description provided for @feedCtxActVote.
  ///
  /// In pt, this message translates to:
  /// **'Votar'**
  String get feedCtxActVote;

  /// No description provided for @feedCtxActJoinBuy.
  ///
  /// In pt, this message translates to:
  /// **'Entrar na compra'**
  String get feedCtxActJoinBuy;

  /// No description provided for @feedCtxActHelp.
  ///
  /// In pt, this message translates to:
  /// **'Posso ajudar'**
  String get feedCtxActHelp;

  /// No description provided for @feedCtxActInterest.
  ///
  /// In pt, this message translates to:
  /// **'Tenho interesse'**
  String get feedCtxActInterest;

  /// No description provided for @feedCtxActTrade.
  ///
  /// In pt, this message translates to:
  /// **'Propor troca'**
  String get feedCtxActTrade;

  /// No description provided for @createProject.
  ///
  /// In pt, this message translates to:
  /// **'Projeto'**
  String get createProject;

  /// No description provided for @needsYouProjectMeta.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{Projeto · 1 necessidade em aberto} other{Projeto · {count} necessidades em aberto}}'**
  String needsYouProjectMeta(int count);

  /// No description provided for @projectsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Projetos'**
  String get projectsTitle;

  /// No description provided for @projectsLead.
  ///
  /// In pt, this message translates to:
  /// **'Projetos de vizinhos para cuidar do território. Participe, siga ou ofereça o que você tem.'**
  String get projectsLead;

  /// No description provided for @projectsTabNear.
  ///
  /// In pt, this message translates to:
  /// **'Perto'**
  String get projectsTabNear;

  /// No description provided for @projectsTabMine.
  ///
  /// In pt, this message translates to:
  /// **'Participo'**
  String get projectsTabMine;

  /// No description provided for @projectsEmptyNear.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum projeto por aqui ainda.'**
  String get projectsEmptyNear;

  /// No description provided for @projectsEmptyNearHint.
  ///
  /// In pt, this message translates to:
  /// **'Uma horta, um mutirão, um curso: comece com três pessoas.'**
  String get projectsEmptyNearHint;

  /// No description provided for @projectsEmptyMine.
  ///
  /// In pt, this message translates to:
  /// **'Você ainda não participa de nenhum projeto.'**
  String get projectsEmptyMine;

  /// No description provided for @projectPropose.
  ///
  /// In pt, this message translates to:
  /// **'Propor um projeto'**
  String get projectPropose;

  /// No description provided for @projectProposeFirst.
  ///
  /// In pt, this message translates to:
  /// **'Propor o primeiro'**
  String get projectProposeFirst;

  /// No description provided for @projectOnlyResidentsPropose.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores propõem e participam. Todos podem seguir e oferecer ajuda.'**
  String get projectOnlyResidentsPropose;

  /// No description provided for @projectOnlyResidents.
  ///
  /// In pt, this message translates to:
  /// **'Só moradores podem fazer isso.'**
  String get projectOnlyResidents;

  /// No description provided for @projectConflict.
  ///
  /// In pt, this message translates to:
  /// **'Isso já mudou. Atualize e tente de novo.'**
  String get projectConflict;

  /// No description provided for @projectNotFound.
  ///
  /// In pt, this message translates to:
  /// **'Projeto não encontrado.'**
  String get projectNotFound;

  /// No description provided for @projectActionError.
  ///
  /// In pt, this message translates to:
  /// **'Não deu certo agora. Tente de novo.'**
  String get projectActionError;

  /// No description provided for @projectTitle.
  ///
  /// In pt, this message translates to:
  /// **'Projeto'**
  String get projectTitle;

  /// No description provided for @projectProposeTitle.
  ///
  /// In pt, this message translates to:
  /// **'Propor um projeto'**
  String get projectProposeTitle;

  /// No description provided for @projectProposeLead.
  ///
  /// In pt, this message translates to:
  /// **'Diga o que quer fazer e para quê. As necessidades entram depois, no próprio projeto.'**
  String get projectProposeLead;

  /// No description provided for @projectTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Nome do projeto'**
  String get projectTitleLabel;

  /// No description provided for @projectGoalLabel.
  ///
  /// In pt, this message translates to:
  /// **'Objetivo'**
  String get projectGoalLabel;

  /// No description provided for @projectAreaLabel.
  ///
  /// In pt, this message translates to:
  /// **'Área'**
  String get projectAreaLabel;

  /// No description provided for @projectStepsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Etapas'**
  String get projectStepsLabel;

  /// No description provided for @projectStepsHint.
  ///
  /// In pt, this message translates to:
  /// **'Uma por linha. A primeira é a de agora.'**
  String get projectStepsHint;

  /// No description provided for @projectFormingNotice.
  ///
  /// In pt, this message translates to:
  /// **'O projeto nasce em formação e começa quando três moradores participarem.'**
  String get projectFormingNotice;

  /// No description provided for @projectCreated.
  ///
  /// In pt, this message translates to:
  /// **'Projeto proposto.'**
  String get projectCreated;

  /// No description provided for @projectAreaRegeneration.
  ///
  /// In pt, this message translates to:
  /// **'Regeneração'**
  String get projectAreaRegeneration;

  /// No description provided for @projectAreaFood.
  ///
  /// In pt, this message translates to:
  /// **'Alimento'**
  String get projectAreaFood;

  /// No description provided for @projectAreaCare.
  ///
  /// In pt, this message translates to:
  /// **'Cuidado'**
  String get projectAreaCare;

  /// No description provided for @projectAreaCulture.
  ///
  /// In pt, this message translates to:
  /// **'Cultura'**
  String get projectAreaCulture;

  /// No description provided for @projectAreaKnowledge.
  ///
  /// In pt, this message translates to:
  /// **'Saberes'**
  String get projectAreaKnowledge;

  /// No description provided for @projectAreaInfrastructure.
  ///
  /// In pt, this message translates to:
  /// **'Infraestrutura'**
  String get projectAreaInfrastructure;

  /// No description provided for @projectAreaOther.
  ///
  /// In pt, this message translates to:
  /// **'Outro'**
  String get projectAreaOther;

  /// No description provided for @projectStatusForming.
  ///
  /// In pt, this message translates to:
  /// **'Em formação'**
  String get projectStatusForming;

  /// No description provided for @projectStatusActive.
  ///
  /// In pt, this message translates to:
  /// **'Em andamento'**
  String get projectStatusActive;

  /// No description provided for @projectStatusCompleted.
  ///
  /// In pt, this message translates to:
  /// **'Concluído'**
  String get projectStatusCompleted;

  /// No description provided for @projectStatusClosed.
  ///
  /// In pt, this message translates to:
  /// **'Encerrado'**
  String get projectStatusClosed;

  /// No description provided for @projectNeedMaterial.
  ///
  /// In pt, this message translates to:
  /// **'Material'**
  String get projectNeedMaterial;

  /// No description provided for @projectNeedTool.
  ///
  /// In pt, this message translates to:
  /// **'Ferramenta'**
  String get projectNeedTool;

  /// No description provided for @projectNeedPeople.
  ///
  /// In pt, this message translates to:
  /// **'Pessoas'**
  String get projectNeedPeople;

  /// No description provided for @projectNeedTransport.
  ///
  /// In pt, this message translates to:
  /// **'Transporte'**
  String get projectNeedTransport;

  /// No description provided for @projectNeedKnowledge.
  ///
  /// In pt, this message translates to:
  /// **'Saber'**
  String get projectNeedKnowledge;

  /// No description provided for @projectNeedOther.
  ///
  /// In pt, this message translates to:
  /// **'Outro'**
  String get projectNeedOther;

  /// No description provided for @projectCommitmentOffered.
  ///
  /// In pt, this message translates to:
  /// **'Oferecido'**
  String get projectCommitmentOffered;

  /// No description provided for @projectCommitmentConfirmed.
  ///
  /// In pt, this message translates to:
  /// **'Confirmado'**
  String get projectCommitmentConfirmed;

  /// No description provided for @projectCommitmentFulfilled.
  ///
  /// In pt, this message translates to:
  /// **'Cumprido'**
  String get projectCommitmentFulfilled;

  /// No description provided for @projectCommitmentWithdrawn.
  ///
  /// In pt, this message translates to:
  /// **'Retirado'**
  String get projectCommitmentWithdrawn;

  /// No description provided for @projectPeopleCount.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{1 pessoa} other{{count} pessoas}}'**
  String projectPeopleCount(int count);

  /// No description provided for @projectOpenNeeds.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{1 necessidade em aberto} other{{count} necessidades em aberto}}'**
  String projectOpenNeeds(int count);

  /// No description provided for @projectMissingPeople.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{Falta 1 pessoa para o projeto começar.} other{Faltam {count} pessoas para o projeto começar.}}'**
  String projectMissingPeople(int count);

  /// No description provided for @projectProgress.
  ///
  /// In pt, this message translates to:
  /// **'{percent}% das etapas'**
  String projectProgress(int percent);

  /// No description provided for @projectStepsDone.
  ///
  /// In pt, this message translates to:
  /// **'{done} de {total} etapas concluídas'**
  String projectStepsDone(int done, int total);

  /// No description provided for @projectNowStep.
  ///
  /// In pt, this message translates to:
  /// **'Agora: {step}'**
  String projectNowStep(String step);

  /// No description provided for @projectProposedBy.
  ///
  /// In pt, this message translates to:
  /// **'Proposto por {name}'**
  String projectProposedBy(String name);

  /// No description provided for @projectOrganizerName.
  ///
  /// In pt, this message translates to:
  /// **'{name} · organiza'**
  String projectOrganizerName(String name);

  /// No description provided for @projectYouParticipate.
  ///
  /// In pt, this message translates to:
  /// **'Você participa'**
  String get projectYouParticipate;

  /// No description provided for @projectJoin.
  ///
  /// In pt, this message translates to:
  /// **'Participar'**
  String get projectJoin;

  /// No description provided for @projectJoined.
  ///
  /// In pt, this message translates to:
  /// **'Você agora participa do projeto.'**
  String get projectJoined;

  /// No description provided for @projectLeave.
  ///
  /// In pt, this message translates to:
  /// **'Sair do projeto'**
  String get projectLeave;

  /// No description provided for @projectLastOrganizer.
  ///
  /// In pt, this message translates to:
  /// **'Quem organiza sozinho não sai: passe a organização antes.'**
  String get projectLastOrganizer;

  /// No description provided for @projectFollow.
  ///
  /// In pt, this message translates to:
  /// **'Seguir'**
  String get projectFollow;

  /// No description provided for @projectFollowing.
  ///
  /// In pt, this message translates to:
  /// **'Seguindo'**
  String get projectFollowing;

  /// No description provided for @projectStepsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Etapas'**
  String get projectStepsTitle;

  /// No description provided for @projectStepDone.
  ///
  /// In pt, this message translates to:
  /// **'Concluída'**
  String get projectStepDone;

  /// No description provided for @projectStepNow.
  ///
  /// In pt, this message translates to:
  /// **'Agora'**
  String get projectStepNow;

  /// No description provided for @projectStepPlanned.
  ///
  /// In pt, this message translates to:
  /// **'Depois'**
  String get projectStepPlanned;

  /// No description provided for @projectNeedsTitle.
  ///
  /// In pt, this message translates to:
  /// **'O que falta'**
  String get projectNeedsTitle;

  /// No description provided for @projectNeedsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma necessidade aberta agora.'**
  String get projectNeedsEmpty;

  /// No description provided for @projectNeedsEmptyOrganizer.
  ///
  /// In pt, this message translates to:
  /// **'Diga do que o projeto precisa: material, ferramenta, gente, transporte, saber.'**
  String get projectNeedsEmptyOrganizer;

  /// No description provided for @projectNeedProgress.
  ///
  /// In pt, this message translates to:
  /// **'{count} de {goal} {unit}'**
  String projectNeedProgress(String count, String goal, String unit);

  /// No description provided for @projectNeedCovered.
  ///
  /// In pt, this message translates to:
  /// **'Coberto. Obrigado!'**
  String get projectNeedCovered;

  /// No description provided for @projectNeedMissing.
  ///
  /// In pt, this message translates to:
  /// **'Faltam {count} {unit}'**
  String projectNeedMissing(String count, String unit);

  /// No description provided for @projectYouOffered.
  ///
  /// In pt, this message translates to:
  /// **'Você ofereceu {quantity} {unit} · {status}'**
  String projectYouOffered(String quantity, String unit, String status);

  /// No description provided for @projectWithdraw.
  ///
  /// In pt, this message translates to:
  /// **'Desistir'**
  String get projectWithdraw;

  /// No description provided for @projectWithdrawn.
  ///
  /// In pt, this message translates to:
  /// **'Você desistiu da oferta.'**
  String get projectWithdrawn;

  /// No description provided for @projectOfferHelp.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer ajuda'**
  String get projectOfferHelp;

  /// No description provided for @projectOfferHelpTitle.
  ///
  /// In pt, this message translates to:
  /// **'Oferecer ajuda'**
  String get projectOfferHelpTitle;

  /// No description provided for @projectQuantityLabel.
  ///
  /// In pt, this message translates to:
  /// **'Quantidade'**
  String get projectQuantityLabel;

  /// No description provided for @projectQuantityInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Informe uma quantidade maior que zero.'**
  String get projectQuantityInvalid;

  /// No description provided for @projectNoteLabel.
  ///
  /// In pt, this message translates to:
  /// **'Recado (opcional)'**
  String get projectNoteLabel;

  /// No description provided for @projectNoteHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando e como você entrega'**
  String get projectNoteHint;

  /// No description provided for @projectOfferPrivacy.
  ///
  /// In pt, this message translates to:
  /// **'Só você e a organização veem o que você ofereceu.'**
  String get projectOfferPrivacy;

  /// No description provided for @projectHelpOffered.
  ///
  /// In pt, this message translates to:
  /// **'Ajuda oferecida. A organização vai confirmar.'**
  String get projectHelpOffered;

  /// No description provided for @projectAlreadyOffered.
  ///
  /// In pt, this message translates to:
  /// **'Você já ofereceu ajuda nessa necessidade.'**
  String get projectAlreadyOffered;

  /// No description provided for @projectAddNeed.
  ///
  /// In pt, this message translates to:
  /// **'Acrescentar necessidade'**
  String get projectAddNeed;

  /// No description provided for @projectNeedTitleLabel.
  ///
  /// In pt, this message translates to:
  /// **'Do que o projeto precisa'**
  String get projectNeedTitleLabel;

  /// No description provided for @projectUnitLabel.
  ///
  /// In pt, this message translates to:
  /// **'Unidade'**
  String get projectUnitLabel;

  /// No description provided for @projectUnitHint.
  ///
  /// In pt, this message translates to:
  /// **'mudas, horas, pessoas'**
  String get projectUnitHint;

  /// No description provided for @projectHelpOfferedTitle.
  ///
  /// In pt, this message translates to:
  /// **'Ajuda oferecida'**
  String get projectHelpOfferedTitle;

  /// No description provided for @projectCommitmentLine.
  ///
  /// In pt, this message translates to:
  /// **'{name}: {quantity} {unit} · {need}'**
  String projectCommitmentLine(String name, String quantity, String unit, String need);

  /// No description provided for @projectConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Confirmar'**
  String get projectConfirm;

  /// No description provided for @projectMarkFulfilled.
  ///
  /// In pt, this message translates to:
  /// **'Cumprido'**
  String get projectMarkFulfilled;

  /// No description provided for @projectThanked.
  ///
  /// In pt, this message translates to:
  /// **'Marcado como cumprido.'**
  String get projectThanked;

  /// No description provided for @projectPeopleTitle.
  ///
  /// In pt, this message translates to:
  /// **'Quem está junto'**
  String get projectPeopleTitle;

  /// No description provided for @projectHistoryTitle.
  ///
  /// In pt, this message translates to:
  /// **'Histórico'**
  String get projectHistoryTitle;

  /// No description provided for @projectPhotosLabel.
  ///
  /// In pt, this message translates to:
  /// **'Fotos: o lugar, o antes e o andamento'**
  String get projectPhotosLabel;

  /// No description provided for @projectAddPhotos.
  ///
  /// In pt, this message translates to:
  /// **'Pôr fotos'**
  String get projectAddPhotos;

  /// No description provided for @feedCtxProject.
  ///
  /// In pt, this message translates to:
  /// **'Projeto'**
  String get feedCtxProject;

  /// No description provided for @feedCtxActProject.
  ///
  /// In pt, this message translates to:
  /// **'Ver o que falta'**
  String get feedCtxActProject;

  /// No description provided for @eventPhotosLabel.
  ///
  /// In pt, this message translates to:
  /// **'Fotos do evento (a primeira é a capa)'**
  String get eventPhotosLabel;

  /// No description provided for @eventPhotosTooMany.
  ///
  /// In pt, this message translates to:
  /// **'Até {count} fotos por evento. Tire algumas para continuar.'**
  String eventPhotosTooMany(int count);

  /// No description provided for @mediaPhotosTitle.
  ///
  /// In pt, this message translates to:
  /// **'Fotos'**
  String get mediaPhotosTitle;

  /// No description provided for @mediaPhotosLimit.
  ///
  /// In pt, this message translates to:
  /// **'A primeira foto vira a capa. Até {count}.'**
  String mediaPhotosLimit(int count);

  /// No description provided for @mapFilterProjects.
  ///
  /// In pt, this message translates to:
  /// **'Projetos'**
  String get mapFilterProjects;

  /// No description provided for @mapProject.
  ///
  /// In pt, this message translates to:
  /// **'Projeto do território'**
  String get mapProject;

  /// No description provided for @projectPlaceLabel.
  ///
  /// In pt, this message translates to:
  /// **'Onde acontece (opcional)'**
  String get projectPlaceLabel;

  /// No description provided for @projectPlaceChoose.
  ///
  /// In pt, this message translates to:
  /// **'Escolher o lugar'**
  String get projectPlaceChoose;

  /// No description provided for @projectPlaceHint.
  ///
  /// In pt, this message translates to:
  /// **'Com lugar, o projeto aparece no mapa'**
  String get projectPlaceHint;

  /// No description provided for @projectPlaceOnMap.
  ///
  /// In pt, this message translates to:
  /// **'Aparece no mapa'**
  String get projectPlaceOnMap;

  /// No description provided for @projectPlaceUnnamed.
  ///
  /// In pt, this message translates to:
  /// **'Lugar no mapa'**
  String get projectPlaceUnnamed;

  /// No description provided for @projectPlaceRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar o lugar'**
  String get projectPlaceRemove;

  /// No description provided for @projectPlaceTitle.
  ///
  /// In pt, this message translates to:
  /// **'Onde o projeto acontece'**
  String get projectPlaceTitle;

  /// No description provided for @projectPlaceLead.
  ///
  /// In pt, this message translates to:
  /// **'Escolha um dos lugares do mapa do território.'**
  String get projectPlaceLead;

  /// No description provided for @projectPlaceSaved.
  ///
  /// In pt, this message translates to:
  /// **'Lugar salvo. O projeto aparece no mapa.'**
  String get projectPlaceSaved;
  /// No description provided for @chatAttachPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Anexar foto'**
  String get chatAttachPhoto;

  /// No description provided for @chatPickPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Escolher da galeria'**
  String get chatPickPhoto;

  /// No description provided for @chatPhoto.
  ///
  /// In pt, this message translates to:
  /// **'Foto'**
  String get chatPhoto;

  /// No description provided for @chatPhotoReady.
  ///
  /// In pt, this message translates to:
  /// **'Foto pronta. Escreva algo, se quiser, e envie.'**
  String get chatPhotoReady;

  /// No description provided for @chatPhotoRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar a foto'**
  String get chatPhotoRemove;

  /// No description provided for @feedCtxByOrganizes.
  ///
  /// In pt, this message translates to:
  /// **'{name} organiza'**
  String feedCtxByOrganizes(String name);

  /// No description provided for @feedCtxByAsks.
  ///
  /// In pt, this message translates to:
  /// **'{name} pede'**
  String feedCtxByAsks(String name);

  /// No description provided for @feedCtxByOffers.
  ///
  /// In pt, this message translates to:
  /// **'{name} oferece'**
  String feedCtxByOffers(String name);

  /// No description provided for @feedCtxByTrades.
  ///
  /// In pt, this message translates to:
  /// **'{name} propõe troca'**
  String feedCtxByTrades(String name);

  /// No description provided for @feedCtxByProposes.
  ///
  /// In pt, this message translates to:
  /// **'Proposto por {name}'**
  String feedCtxByProposes(String name);

  /// No description provided for @eventLinkMissing.
  ///
  /// In pt, this message translates to:
  /// **'Este evento não está mais na agenda.'**
  String get eventLinkMissing;

  /// No description provided for @eventTradeFair.
  ///
  /// In pt, this message translates to:
  /// **'Feira de trocas'**
  String get eventTradeFair;

  /// No description provided for @eventTradeFairSwitch.
  ///
  /// In pt, this message translates to:
  /// **'É uma feira de trocas'**
  String get eventTradeFairSwitch;

  /// No description provided for @eventTradeFairHint.
  ///
  /// In pt, this message translates to:
  /// **'Cada pessoa pode dizer o que vai levar.'**
  String get eventTradeFairHint;

  /// No description provided for @eventBringingTitle.
  ///
  /// In pt, this message translates to:
  /// **'O que você vai levar'**
  String get eventBringingTitle;

  /// No description provided for @eventBringingEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Conte aos vizinhos o que você leva para trocar.'**
  String get eventBringingEmpty;

  /// No description provided for @eventBringingAdd.
  ///
  /// In pt, this message translates to:
  /// **'Contar'**
  String get eventBringingAdd;

  /// No description provided for @eventBringingChange.
  ///
  /// In pt, this message translates to:
  /// **'Mudar'**
  String get eventBringingChange;

  /// No description provided for @eventBringingHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: mudas, livros, roupas de criança'**
  String get eventBringingHint;

  /// No description provided for @eventBringingPerson.
  ///
  /// In pt, this message translates to:
  /// **'leva: {what}'**
  String eventBringingPerson(String what);

  /// No description provided for @tradeFairsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Próximas feiras de trocas'**
  String get tradeFairsTitle;

  /// No description provided for @tradeFairsNew.
  ///
  /// In pt, this message translates to:
  /// **'Marcar uma feira de trocas'**
  String get tradeFairsNew;

  /// No description provided for @eventsSeeAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Ver a agenda'**
  String get eventsSeeAgenda;

  /// No description provided for @votingsSeeAll.
  ///
  /// In pt, this message translates to:
  /// **'Ver todas as votações'**
  String get votingsSeeAll;

  /// No description provided for @searchTitle.
  ///
  /// In pt, this message translates to:
  /// **'Buscar'**
  String get searchTitle;

  /// No description provided for @searchHint.
  ///
  /// In pt, this message translates to:
  /// **'Projetos, eventos, pedidos, produtos, funções…'**
  String get searchHint;

  /// No description provided for @searchClear.
  ///
  /// In pt, this message translates to:
  /// **'Limpar a busca'**
  String get searchClear;

  /// No description provided for @searchTypeMore.
  ///
  /// In pt, this message translates to:
  /// **'Digite mais uma letra para buscar no território.'**
  String get searchTypeMore;

  /// No description provided for @searchInTerritory.
  ///
  /// In pt, this message translates to:
  /// **'No território'**
  String get searchInTerritory;

  /// No description provided for @searchFunctions.
  ///
  /// In pt, this message translates to:
  /// **'Funções'**
  String get searchFunctions;

  /// No description provided for @searchAllFunctions.
  ///
  /// In pt, this message translates to:
  /// **'Todas as funções'**
  String get searchAllFunctions;

  /// No description provided for @searchNoFunctions.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma função com esse nome.'**
  String get searchNoFunctions;

  /// No description provided for @searchNothingFound.
  ///
  /// In pt, this message translates to:
  /// **'Nada no território com “{query}”.'**
  String searchNothingFound(String query);

  /// No description provided for @searchProduct.
  ///
  /// In pt, this message translates to:
  /// **'Produto'**
  String get searchProduct;

  /// No description provided for @searchOpen.
  ///
  /// In pt, this message translates to:
  /// **'Buscar'**
  String get searchOpen;

  /// No description provided for @searchKwProjects.
  ///
  /// In pt, this message translates to:
  /// **'projeto mutirão regeneração horta ajudar voluntário'**
  String get searchKwProjects;

  /// No description provided for @searchKwEvents.
  ///
  /// In pt, this message translates to:
  /// **'evento agenda encontro festa reunião oficina'**
  String get searchKwEvents;

  /// No description provided for @searchKwDemands.
  ///
  /// In pt, this message translates to:
  /// **'pedido oferta ajuda serviço emprestar preciso ofereço demanda'**
  String get searchKwDemands;

  /// No description provided for @searchKwTrades.
  ///
  /// In pt, this message translates to:
  /// **'troca trocar escambo'**
  String get searchKwTrades;

  /// No description provided for @searchKwMarket.
  ///
  /// In pt, this message translates to:
  /// **'mercado loja produto comprar vender feira'**
  String get searchKwMarket;

  /// No description provided for @searchKwGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'compra coletiva grupo juntos'**
  String get searchKwGroupBuy;

  /// No description provided for @searchKwDeliveries.
  ///
  /// In pt, this message translates to:
  /// **'entrega carona frete levar transporte'**
  String get searchKwDeliveries;

  /// No description provided for @searchKwHosting.
  ///
  /// In pt, this message translates to:
  /// **'hospedagem quarto casa pousada'**
  String get searchKwHosting;

  /// No description provided for @searchKwGovernance.
  ///
  /// In pt, this message translates to:
  /// **'votação votar proposta governança conselho decisão'**
  String get searchKwGovernance;

  /// No description provided for @searchKwMap.
  ///
  /// In pt, this message translates to:
  /// **'mapa lugar onde trilha mirante'**
  String get searchKwMap;

  /// No description provided for @searchKwAssets.
  ///
  /// In pt, this message translates to:
  /// **'rio nascente água recurso natureza mata'**
  String get searchKwAssets;

  /// No description provided for @searchKwAlerts.
  ///
  /// In pt, this message translates to:
  /// **'alerta aviso risco chuva'**
  String get searchKwAlerts;

  /// No description provided for @searchKwWellness.
  ///
  /// In pt, this message translates to:
  /// **'bem-estar yoga terapia saúde meditação'**
  String get searchKwWellness;

  /// No description provided for @searchKwWallet.
  ///
  /// In pt, this message translates to:
  /// **'carteira dinheiro pagar saldo pix'**
  String get searchKwWallet;

  /// No description provided for @searchKwChat.
  ///
  /// In pt, this message translates to:
  /// **'chat conversa mensagem canal grupo'**
  String get searchKwChat;

  /// No description provided for @projectNeedsSummary.
  ///
  /// In pt, this message translates to:
  /// **'{covered} de {total} atendidas'**
  String projectNeedsSummary(int covered, int total);

  /// No description provided for @projectCollaborators.
  ///
  /// In pt, this message translates to:
  /// **'{count, plural, =1{1 pessoa colabora} other{{count} pessoas colaboram}}'**
  String projectCollaborators(int count);

  /// No description provided for @myTerritorySearchTitle.
  ///
  /// In pt, this message translates to:
  /// **'Procurar no território'**
  String get myTerritorySearchTitle;

  /// No description provided for @myTerritorySearchHint.
  ///
  /// In pt, this message translates to:
  /// **'Funções, projetos, pedidos, produtos'**
  String get myTerritorySearchHint;

  /// No description provided for @myTerritoryThisWeek.
  ///
  /// In pt, this message translates to:
  /// **'Esta semana'**
  String get myTerritoryThisWeek;

  /// No description provided for @myTerritoryAgenda.
  ///
  /// In pt, this message translates to:
  /// **'Agenda'**
  String get myTerritoryAgenda;

  /// No description provided for @myTerritoryOpportunities.
  ///
  /// In pt, this message translates to:
  /// **'Oportunidades'**
  String get myTerritoryOpportunities;

  /// No description provided for @myTerritorySeeAll.
  ///
  /// In pt, this message translates to:
  /// **'Ver todas'**
  String get myTerritorySeeAll;

  /// No description provided for @myTerritoryMadeNearby.
  ///
  /// In pt, this message translates to:
  /// **'Feito aqui perto'**
  String get myTerritoryMadeNearby;

  /// No description provided for @myTerritoryToKnow.
  ///
  /// In pt, this message translates to:
  /// **'Para saber'**
  String get myTerritoryToKnow;

  /// No description provided for @myTerritoryProjectNeedsYou.
  ///
  /// In pt, this message translates to:
  /// **'Projeto · precisa de você'**
  String get myTerritoryProjectNeedsYou;

  /// No description provided for @myTerritoryProposedWith.
  ///
  /// In pt, this message translates to:
  /// **'Proposto por {name} · {count} participando'**
  String myTerritoryProposedWith(String name, int count);

  /// No description provided for @cycleDemoAlready.
  ///
  /// In pt, this message translates to:
  /// **'A demonstração do Rio do Peixe já estava aqui.'**
  String get cycleDemoAlready;

  /// No description provided for @cycleDemoCreate.
  ///
  /// In pt, this message translates to:
  /// **'Criar demonstração do Rio do Peixe'**
  String get cycleDemoCreate;

  /// No description provided for @cycleDemoDone.
  ///
  /// In pt, this message translates to:
  /// **'Demonstração criada: alertas, pedidos, mutirão e projetos do Rio do Peixe.'**
  String get cycleDemoDone;

  /// No description provided for @insightActionAnswer.
  ///
  /// In pt, this message translates to:
  /// **'Ver o pedido'**
  String get insightActionAnswer;

  /// No description provided for @insightActionConnect.
  ///
  /// In pt, this message translates to:
  /// **'Ver o projeto'**
  String get insightActionConnect;

  /// No description provided for @insightActionContribute.
  ///
  /// In pt, this message translates to:
  /// **'Contribuir com o projeto'**
  String get insightActionContribute;

  /// No description provided for @insightActionCreateProject.
  ///
  /// In pt, this message translates to:
  /// **'Criar um projeto'**
  String get insightActionCreateProject;

  /// No description provided for @insightActionDecide.
  ///
  /// In pt, this message translates to:
  /// **'Decidir o projeto'**
  String get insightActionDecide;

  /// No description provided for @insightActionGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Organizar uma compra coletiva'**
  String get insightActionGroupBuy;

  /// No description provided for @insightActionOpen.
  ///
  /// In pt, this message translates to:
  /// **'Abrir'**
  String get insightActionOpen;

  /// No description provided for @insightActionVote.
  ///
  /// In pt, this message translates to:
  /// **'Participar da decisão'**
  String get insightActionVote;

  /// No description provided for @insightAlerts.
  ///
  /// In pt, this message translates to:
  /// **'{count} alertas confirmados no território'**
  String insightAlerts(String count);

  /// No description provided for @insightAlertsWhy.
  ///
  /// In pt, this message translates to:
  /// **'Alertas confirmados pedem cuidado. Um projeto organiza quem faz o quê.'**
  String get insightAlertsWhy;

  /// No description provided for @insightConfidenceHigh.
  ///
  /// In pt, this message translates to:
  /// **'Confiança alta: contagem direta dos dados.'**
  String get insightConfidenceHigh;

  /// No description provided for @insightConfidenceMedium.
  ///
  /// In pt, this message translates to:
  /// **'Confiança média: depende de comparação aproximada.'**
  String get insightConfidenceMedium;

  /// No description provided for @insightDismiss.
  ///
  /// In pt, this message translates to:
  /// **'Não mostrar'**
  String get insightDismiss;

  /// No description provided for @insightDismissed.
  ///
  /// In pt, this message translates to:
  /// **'Esta sugestão não aparece mais para você.'**
  String get insightDismissed;

  /// No description provided for @insightEvidence.
  ///
  /// In pt, this message translates to:
  /// **'Com base em'**
  String get insightEvidence;

  /// No description provided for @insightLimitAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Limitação: ainda não agrupa os alertas por lugar.'**
  String get insightLimitAlerts;

  /// No description provided for @insightLimitText.
  ///
  /// In pt, this message translates to:
  /// **'Limitação: compara palavras dos títulos; pode juntar coisas diferentes com o mesmo nome.'**
  String get insightLimitText;

  /// No description provided for @insightNeedMeetsOffer.
  ///
  /// In pt, this message translates to:
  /// **'Pedido e oferta combinam: "{keyword}"'**
  String insightNeedMeetsOffer(String keyword);

  /// No description provided for @insightNeedMeetsOfferWhy.
  ///
  /// In pt, this message translates to:
  /// **'Alguém do território oferece algo parecido com o que outra pessoa pediu.'**
  String get insightNeedMeetsOfferWhy;

  /// No description provided for @insightOpenDecision.
  ///
  /// In pt, this message translates to:
  /// **'{count} votações abertas'**
  String insightOpenDecision(String count);

  /// No description provided for @insightOpenDecisionWhy.
  ///
  /// In pt, this message translates to:
  /// **'A comunidade está decidindo. Sua voz conta.'**
  String get insightOpenDecisionWhy;

  /// No description provided for @insightPendingApproval.
  ///
  /// In pt, this message translates to:
  /// **'{count} projetos esperando a curadoria'**
  String insightPendingApproval(String count);

  /// No description provided for @insightPendingApprovalWhy.
  ///
  /// In pt, this message translates to:
  /// **'Projeto comunitário que pede o fundo espera a curadoria.'**
  String get insightPendingApprovalWhy;

  /// No description provided for @insightProjectNeedMeetsOffer.
  ///
  /// In pt, this message translates to:
  /// **'"{need}" pode vir de: {offer}'**
  String insightProjectNeedMeetsOffer(String need, String offer);

  /// No description provided for @insightProjectNeedMeetsOfferWhy.
  ///
  /// In pt, this message translates to:
  /// **'O projeto {project} precisa disso e alguém do território oferece. Quem cuida do projeto pode ligar a oferta e combinar.'**
  String insightProjectNeedMeetsOfferWhy(String project);

  /// No description provided for @insightProjectNeedsHelp.
  ///
  /// In pt, this message translates to:
  /// **'{project} precisa de: {needs}'**
  String insightProjectNeedsHelp(String project, String needs);

  /// No description provided for @insightProjectNeedsHelpWhy.
  ///
  /// In pt, this message translates to:
  /// **'O projeto registrou o que falta. Quem tem pode ajudar.'**
  String get insightProjectNeedsHelpWhy;

  /// No description provided for @insightRuleAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas que pedem cuidado'**
  String get insightRuleAlerts;

  /// No description provided for @insightRuleNeedMeetsOffer.
  ///
  /// In pt, this message translates to:
  /// **'Pedido que combina com oferta'**
  String get insightRuleNeedMeetsOffer;

  /// No description provided for @insightRuleOpenDecision.
  ///
  /// In pt, this message translates to:
  /// **'Votação aberta'**
  String get insightRuleOpenDecision;

  /// No description provided for @insightRulePendingApproval.
  ///
  /// In pt, this message translates to:
  /// **'Projeto esperando a curadoria'**
  String get insightRulePendingApproval;

  /// No description provided for @insightRuleProjectNeedMeetsOffer.
  ///
  /// In pt, this message translates to:
  /// **'Necessidade de projeto que combina com oferta'**
  String get insightRuleProjectNeedMeetsOffer;

  /// No description provided for @insightRuleProjectNeedsHelp.
  ///
  /// In pt, this message translates to:
  /// **'Projeto precisando de ajuda'**
  String get insightRuleProjectNeedsHelp;

  /// No description provided for @insightRuleSimilarNeeds.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos parecidos'**
  String get insightRuleSimilarNeeds;

  /// No description provided for @insightRulesLead.
  ///
  /// In pt, this message translates to:
  /// **'A curadoria escolhe quais sugestões aparecem no território. Desligada, a regra some para todos.'**
  String get insightRulesLead;

  /// No description provided for @insightRulesTitle.
  ///
  /// In pt, this message translates to:
  /// **'Regras de sugestão'**
  String get insightRulesTitle;

  /// No description provided for @insightSimilarNeeds.
  ///
  /// In pt, this message translates to:
  /// **'{count} pedidos parecidos: "{keyword}"'**
  String insightSimilarNeeds(String count, String keyword);

  /// No description provided for @insightSimilarNeedsWhy.
  ///
  /// In pt, this message translates to:
  /// **'Várias pessoas precisam da mesma coisa: juntas compram melhor ou resolvem com um projeto.'**
  String get insightSimilarNeedsWhy;

  /// No description provided for @insightsActiveAlerts.
  ///
  /// In pt, this message translates to:
  /// **'Alertas confirmados'**
  String get insightsActiveAlerts;

  /// No description provided for @insightsActiveProjects.
  ///
  /// In pt, this message translates to:
  /// **'Projetos em andamento'**
  String get insightsActiveProjects;

  /// No description provided for @insightsActiveStores.
  ///
  /// In pt, this message translates to:
  /// **'Lojas no Mercado'**
  String get insightsActiveStores;

  /// No description provided for @insightsCareProjects.
  ///
  /// In pt, this message translates to:
  /// **'Projetos de regeneração e cuidado'**
  String get insightsCareProjects;

  /// No description provided for @insightsCompletedProjects.
  ///
  /// In pt, this message translates to:
  /// **'Projetos concluídos'**
  String get insightsCompletedProjects;

  /// No description provided for @insightsDimCommunity.
  ///
  /// In pt, this message translates to:
  /// **'Comunidade'**
  String get insightsDimCommunity;

  /// No description provided for @insightsDimEconomy.
  ///
  /// In pt, this message translates to:
  /// **'Economia local'**
  String get insightsDimEconomy;

  /// No description provided for @insightsDimGovernance.
  ///
  /// In pt, this message translates to:
  /// **'Decisões'**
  String get insightsDimGovernance;

  /// No description provided for @insightsDimNature.
  ///
  /// In pt, this message translates to:
  /// **'Natureza e regeneração'**
  String get insightsDimNature;

  /// No description provided for @insightsLead.
  ///
  /// In pt, this message translates to:
  /// **'O que o Ará sabe do território agora, juntando pedidos, ofertas, projetos, eventos, natureza e decisões — e o que dá para fazer com isso.'**
  String get insightsLead;

  /// No description provided for @insightsMethod.
  ///
  /// In pt, this message translates to:
  /// **'Como funciona: regras públicas e simples sobre os dados do território, sem placar nem ranking. Número com "—" é fonte indisponível; com "+", há pelo menos isso. Nenhuma sugestão age sozinha.'**
  String get insightsMethod;

  /// No description provided for @insightsNaturalAssets.
  ///
  /// In pt, this message translates to:
  /// **'Recursos naturais no mapa'**
  String get insightsNaturalAssets;

  /// No description provided for @insightsNone.
  ///
  /// In pt, this message translates to:
  /// **'Nenhuma sugestão por enquanto.'**
  String get insightsNone;

  /// No description provided for @insightsNoneHint.
  ///
  /// In pt, this message translates to:
  /// **'Quando pedidos se repetem, projetos precisam de ajuda ou há decisões abertas, aparece aqui.'**
  String get insightsNoneHint;

  /// No description provided for @insightsOpenGroupBuys.
  ///
  /// In pt, this message translates to:
  /// **'Compras coletivas abertas'**
  String get insightsOpenGroupBuys;

  /// No description provided for @insightsOpenNeeds.
  ///
  /// In pt, this message translates to:
  /// **'Pedidos abertos'**
  String get insightsOpenNeeds;

  /// No description provided for @insightsOpenOffers.
  ///
  /// In pt, this message translates to:
  /// **'Ofertas de vizinhos'**
  String get insightsOpenOffers;

  /// No description provided for @insightsOpenProjectNeeds.
  ///
  /// In pt, this message translates to:
  /// **'Necessidades de projetos em aberto'**
  String get insightsOpenProjectNeeds;

  /// No description provided for @insightsOpenTrades.
  ///
  /// In pt, this message translates to:
  /// **'Trocas abertas'**
  String get insightsOpenTrades;

  /// No description provided for @insightsOpenVotings.
  ///
  /// In pt, this message translates to:
  /// **'Votações abertas'**
  String get insightsOpenVotings;

  /// No description provided for @insightsProposedProjects.
  ///
  /// In pt, this message translates to:
  /// **'Projetos aguardando decisão'**
  String get insightsProposedProjects;

  /// No description provided for @insightsSuggestions.
  ///
  /// In pt, this message translates to:
  /// **'O que dá para fazer'**
  String get insightsSuggestions;

  /// No description provided for @insightsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Visão do território'**
  String get insightsTitle;

  /// No description provided for @insightsUnavailable.
  ///
  /// In pt, this message translates to:
  /// **'—'**
  String get insightsUnavailable;

  /// No description provided for @insightsUpcomingEvents.
  ///
  /// In pt, this message translates to:
  /// **'Eventos nos próximos 30 dias'**
  String get insightsUpcomingEvents;

  /// No description provided for @insightsUpdated.
  ///
  /// In pt, this message translates to:
  /// **'Atualizado {when}'**
  String insightsUpdated(String when);

  /// No description provided for @myTerritoryInsightsHint.
  ///
  /// In pt, this message translates to:
  /// **'Números do território e sugestões do que fazer'**
  String get myTerritoryInsightsHint;

  /// No description provided for @searchKwInsights.
  ///
  /// In pt, this message translates to:
  /// **'visão insights números indicadores sugestões resumo'**
  String get searchKwInsights;

  /// No description provided for @insightOpenDecisionOne.
  ///
  /// In pt, this message translates to:
  /// **'1 votação aberta'**
  String get insightOpenDecisionOne;

  /// No description provided for @offerConditionsHint.
  ///
  /// In pt, this message translates to:
  /// **'Ex.: devolver em 3 dias, retirar no local'**
  String get offerConditionsHint;

  /// No description provided for @offerConditionsLabel.
  ///
  /// In pt, this message translates to:
  /// **'Condições (opcional)'**
  String get offerConditionsLabel;

  /// No description provided for @offerConditionsLine.
  ///
  /// In pt, this message translates to:
  /// **'Condições: {conditions}'**
  String offerConditionsLine(String conditions);

  /// No description provided for @offerModeCommons.
  ///
  /// In pt, this message translates to:
  /// **'Bem comum'**
  String get offerModeCommons;

  /// No description provided for @offerModeCommonsHelp.
  ///
  /// In pt, this message translates to:
  /// **'Bem comum é do território: não tem dono nem preço (uma trilha, uma nascente, uma biblioteca comunitária).'**
  String get offerModeCommonsHelp;

  /// No description provided for @offerModeDonate.
  ///
  /// In pt, this message translates to:
  /// **'Doar'**
  String get offerModeDonate;

  /// No description provided for @offerModeLend.
  ///
  /// In pt, this message translates to:
  /// **'Emprestar'**
  String get offerModeLend;

  /// No description provided for @offerModeQuestion.
  ///
  /// In pt, this message translates to:
  /// **'Como fica disponível?'**
  String get offerModeQuestion;

  /// No description provided for @offerModeSell.
  ///
  /// In pt, this message translates to:
  /// **'Vender'**
  String get offerModeSell;

  /// No description provided for @offerModeShare.
  ///
  /// In pt, this message translates to:
  /// **'Compartilhar'**
  String get offerModeShare;

  /// No description provided for @weeklySlotAdd.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar horário'**
  String get weeklySlotAdd;

  /// No description provided for @weeklySlotAddConfirm.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar'**
  String get weeklySlotAddConfirm;

  /// No description provided for @weeklySlotDays.
  ///
  /// In pt, this message translates to:
  /// **'Em que dias?'**
  String get weeklySlotDays;

  /// No description provided for @weeklySlotEndsBeforeStart.
  ///
  /// In pt, this message translates to:
  /// **'O fim precisa vir depois do começo.'**
  String get weeklySlotEndsBeforeStart;

  /// No description provided for @weeklySlotFrom.
  ///
  /// In pt, this message translates to:
  /// **'Das'**
  String get weeklySlotFrom;

  /// No description provided for @weeklySlotLine.
  ///
  /// In pt, this message translates to:
  /// **'{day}, das {from} às {to}'**
  String weeklySlotLine(String day, String from, String to);

  /// No description provided for @weeklySlotNoDay.
  ///
  /// In pt, this message translates to:
  /// **'Escolha pelo menos um dia.'**
  String get weeklySlotNoDay;

  /// No description provided for @weeklySlotOverlap.
  ///
  /// In pt, this message translates to:
  /// **'Esse horário cruza com outro do mesmo dia.'**
  String get weeklySlotOverlap;

  /// No description provided for @weeklySlotRemove.
  ///
  /// In pt, this message translates to:
  /// **'Tirar {slot}'**
  String weeklySlotRemove(String slot);

  /// No description provided for @weeklySlotTo.
  ///
  /// In pt, this message translates to:
  /// **'Às'**
  String get weeklySlotTo;

  /// No description provided for @weeklySlotTooMany.
  ///
  /// In pt, this message translates to:
  /// **'Cabem até {max} horários por semana.'**
  String weeklySlotTooMany(String max);

  /// No description provided for @weeklySlotsEdit.
  ///
  /// In pt, this message translates to:
  /// **'Dias e horários'**
  String get weeklySlotsEdit;

  /// No description provided for @weeklySlotsHelp.
  ///
  /// In pt, this message translates to:
  /// **'Quem vê a oferta vê os horários. O dia certo vocês combinam.'**
  String get weeklySlotsHelp;

  /// No description provided for @weeklySlotsPick.
  ///
  /// In pt, this message translates to:
  /// **'Toque num horário para preencher quando:'**
  String get weeklySlotsPick;

  /// No description provided for @weeklySlotsQuestion.
  ///
  /// In pt, this message translates to:
  /// **'Quando você atende? (opcional)'**
  String get weeklySlotsQuestion;

  /// No description provided for @weeklySlotsSave.
  ///
  /// In pt, this message translates to:
  /// **'Salvar horários'**
  String get weeklySlotsSave;

  /// No description provided for @weeklySlotsSaved.
  ///
  /// In pt, this message translates to:
  /// **'Horários salvos.'**
  String get weeklySlotsSaved;

  /// No description provided for @feeLayersSplit.
  ///
  /// In pt, this message translates to:
  /// **'De cada venda, {platform}% ficam com o Arah (igual em todo território) e {territory}% vão para o fundo do território.'**
  String feeLayersSplit(String platform, String territory);

  /// No description provided for @feeLayersScheduled.
  ///
  /// In pt, this message translates to:
  /// **'Aviso: a parte do Arah passa a {percent}% em {date}.'**
  String feeLayersScheduled(String percent, String date);

  /// No description provided for @territoryFeesLayerTitle.
  ///
  /// In pt, this message translates to:
  /// **'Parte do território (vai ao fundo)'**
  String get territoryFeesLayerTitle;

  /// No description provided for @territoryFeesLayerHint.
  ///
  /// In pt, this message translates to:
  /// **'De 0 a {max}% por venda, somada à parte do Arah ({platform}%), que é igual em todo território e não muda aqui.'**
  String territoryFeesLayerHint(String max, String platform);

  /// No description provided for @territoryFeesLayerTotal.
  ///
  /// In pt, this message translates to:
  /// **'Taxa total de produtos: {total}%'**
  String territoryFeesLayerTotal(String total);

  /// No description provided for @territoryFeesLayersSaved.
  ///
  /// In pt, this message translates to:
  /// **'Salvo. Vale para pedidos feitos a partir de agora.'**
  String get territoryFeesLayersSaved;

  /// No description provided for @territoryFeesLayersReadOnly.
  ///
  /// In pt, this message translates to:
  /// **'Só a curadoria eleita muda a parte do território.'**
  String get territoryFeesLayersReadOnly;

  /// No description provided for @feeLayersSplitFixed.
  ///
  /// In pt, this message translates to:
  /// **'De cada venda, {platform}% ficam com o Arah (igual em todo território) e o restante da taxa vai para o fundo do território.'**
  String feeLayersSplitFixed(String platform);

  /// No description provided for @territoryFeesLayersLead.
  ///
  /// In pt, this message translates to:
  /// **'Quanto sai de cada venda confirmada pelo app neste território e para onde vai. Mudanças valem para pedidos feitos depois de salvar; pedidos anteriores ficam como foram cobrados.'**
  String get territoryFeesLayersLead;

  /// No description provided for @officialAlertsSection.
  ///
  /// In pt, this message translates to:
  /// **'Oficiais'**
  String get officialAlertsSection;

  /// No description provided for @officialAlertsSectionHint.
  ///
  /// In pt, this message translates to:
  /// **'De órgãos públicos, enquanto estão em vigor.'**
  String get officialAlertsSectionHint;

  /// No description provided for @communityAlertsSection.
  ///
  /// In pt, this message translates to:
  /// **'Da comunidade'**
  String get communityAlertsSection;

  /// No description provided for @communityAlertsEmpty.
  ///
  /// In pt, this message translates to:
  /// **'Nenhum aviso dos vizinhos agora.'**
  String get communityAlertsEmpty;

  /// No description provided for @officialAlertWatch.
  ///
  /// In pt, this message translates to:
  /// **'Perigo potencial'**
  String get officialAlertWatch;

  /// No description provided for @officialAlertWarning.
  ///
  /// In pt, this message translates to:
  /// **'Perigo'**
  String get officialAlertWarning;

  /// No description provided for @officialAlertEmergency.
  ///
  /// In pt, this message translates to:
  /// **'Grande perigo'**
  String get officialAlertEmergency;

  /// No description provided for @officialAlertUntil.
  ///
  /// In pt, this message translates to:
  /// **'Vale até {value}'**
  String officialAlertUntil(String value);

  /// No description provided for @officialAlertSeeFull.
  ///
  /// In pt, this message translates to:
  /// **'Ver completo'**
  String get officialAlertSeeFull;

  /// No description provided for @officialAlertCallCivilDefense.
  ///
  /// In pt, this message translates to:
  /// **'Defesa Civil 199'**
  String get officialAlertCallCivilDefense;

  /// No description provided for @officialAlertCallFire.
  ///
  /// In pt, this message translates to:
  /// **'Bombeiros 193'**
  String get officialAlertCallFire;

  /// No description provided for @officialAlertPhoneCopied.
  ///
  /// In pt, this message translates to:
  /// **'Número copiado: {number}'**
  String officialAlertPhoneCopied(String number);

  /// No description provided for @alertsUncheckedTitle.
  ///
  /// In pt, this message translates to:
  /// **'Não deu para conferir os alertas oficiais'**
  String get alertsUncheckedTitle;

  /// No description provided for @alertsUncheckedBody.
  ///
  /// In pt, this message translates to:
  /// **'Sem resposta agora de: {sources}. Em caso de risco, ligue para a Defesa Civil: 199.'**
  String alertsUncheckedBody(String sources);

  /// No description provided for @alertsUncheckedOffline.
  ///
  /// In pt, this message translates to:
  /// **'Confira sua internet e toque para tentar de novo. Em caso de risco, ligue para a Defesa Civil: 199.'**
  String get alertsUncheckedOffline;

  /// No description provided for @voteSecrecyNote.
  ///
  /// In pt, this message translates to:
  /// **'Ninguém vê sua escolha no app, só o total. O sistema registra quem votou para impedir voto repetido. Depois de votar, não dá para trocar.'**
  String get voteSecrecyNote;

  /// No description provided for @offerModeRequired.
  ///
  /// In pt, this message translates to:
  /// **'Escolha como fica disponível: vender, emprestar, doar...'**
  String get offerModeRequired;

  /// No description provided for @walletCurrencyHelp.
  ///
  /// In pt, this message translates to:
  /// **'É o crédito deste território, para usar entre vizinhos daqui.'**
  String get walletCurrencyHelp;

  /// No description provided for @shareAction.
  ///
  /// In pt, this message translates to:
  /// **'Compartilhar'**
  String get shareAction;

  /// No description provided for @shareLinkCopied.
  ///
  /// In pt, this message translates to:
  /// **'Link copiado. Cole no WhatsApp ou onde quiser.'**
  String get shareLinkCopied;

  /// No description provided for @inviteNeighbors.
  ///
  /// In pt, this message translates to:
  /// **'Convidar vizinhos'**
  String get inviteNeighbors;

  /// No description provided for @inviteNeighborsHint.
  ///
  /// In pt, this message translates to:
  /// **'Mande o link para quem mora aqui.'**
  String get inviteNeighborsHint;

  /// No description provided for @inviteNeighborsText.
  ///
  /// In pt, this message translates to:
  /// **'Estou no Arah, o app de {territory}. Entre e vamos cuidar daqui juntos:'**
  String inviteNeighborsText(String territory);

  /// No description provided for @joinTitle.
  ///
  /// In pt, this message translates to:
  /// **'Você recebeu um convite'**
  String get joinTitle;

  /// No description provided for @joinLead.
  ///
  /// In pt, this message translates to:
  /// **'Entre em {territory} para ver o que os vizinhos estão fazendo.'**
  String joinLead(String territory);

  /// No description provided for @joinContentLead.
  ///
  /// In pt, this message translates to:
  /// **'O que mandaram para você está em {territory}. Entre como visitante para ver.'**
  String joinContentLead(String territory);

  /// No description provided for @joinAction.
  ///
  /// In pt, this message translates to:
  /// **'Entrar em {territory}'**
  String joinAction(String territory);

  /// No description provided for @joinNotNow.
  ///
  /// In pt, this message translates to:
  /// **'Agora não'**
  String get joinNotNow;

  /// No description provided for @joinInvalid.
  ///
  /// In pt, this message translates to:
  /// **'Este convite não abre mais. Peça outro a quem mandou.'**
  String get joinInvalid;

  /// No description provided for @joinFailed.
  ///
  /// In pt, this message translates to:
  /// **'Não foi possível entrar agora. Tente de novo.'**
  String get joinFailed;

  /// No description provided for @searchPlace.
  ///
  /// In pt, this message translates to:
  /// **'Lugar'**
  String get searchPlace;

  /// No description provided for @searchAskNeighbors.
  ///
  /// In pt, this message translates to:
  /// **'Pedir aos vizinhos'**
  String get searchAskNeighbors;

  /// No description provided for @searchSuggestPlace.
  ///
  /// In pt, this message translates to:
  /// **'Sugerir um lugar no mapa'**
  String get searchSuggestPlace;

  /// No description provided for @distanceMeters.
  ///
  /// In pt, this message translates to:
  /// **'{value} m'**
  String distanceMeters(String value);

  /// No description provided for @distanceKm.
  ///
  /// In pt, this message translates to:
  /// **'{value} km'**
  String distanceKm(String value);

  /// No description provided for @createGroupWarn.
  ///
  /// In pt, this message translates to:
  /// **'Avisar'**
  String get createGroupWarn;

  /// No description provided for @createWarnDanger.
  ///
  /// In pt, this message translates to:
  /// **'Avisar de um perigo'**
  String get createWarnDanger;

  /// No description provided for @createGroupBuy.
  ///
  /// In pt, this message translates to:
  /// **'Compra coletiva'**
  String get createGroupBuy;

  /// No description provided for @productNoPhotoTitle.
  ///
  /// In pt, this message translates to:
  /// **'Publicar sem foto?'**
  String get productNoPhotoTitle;

  /// No description provided for @productNoPhotoBody.
  ///
  /// In pt, this message translates to:
  /// **'Produtos com foto aparecem primeiro no Mercado e ajudam quem compra a decidir.'**
  String get productNoPhotoBody;

  /// No description provided for @productNoPhotoAdd.
  ///
  /// In pt, this message translates to:
  /// **'Adicionar foto'**
  String get productNoPhotoAdd;

  /// No description provided for @productNoPhotoPublish.
  ///
  /// In pt, this message translates to:
  /// **'Publicar assim'**
  String get productNoPhotoPublish;

  /// No description provided for @productLinkMissing.
  ///
  /// In pt, this message translates to:
  /// **'Este produto não está mais à venda.'**
  String get productLinkMissing;

  /// No description provided for @projectPublicOff.
  ///
  /// In pt, this message translates to:
  /// **'Mostrar para quem não tem conta'**
  String get projectPublicOff;

  /// No description provided for @projectPublicOffHint.
  ///
  /// In pt, this message translates to:
  /// **'Cria uma página que qualquer pessoa com o link pode ler.'**
  String get projectPublicOffHint;

  /// No description provided for @projectPublicOn.
  ///
  /// In pt, this message translates to:
  /// **'Página pública ligada'**
  String get projectPublicOn;

  /// No description provided for @projectPublicOnHint.
  ///
  /// In pt, this message translates to:
  /// **'Quem tem o link vê o projeto sem conta. Toque para desligar.'**
  String get projectPublicOnHint;

  /// No description provided for @projectPublicConfirmTitle.
  ///
  /// In pt, this message translates to:
  /// **'Abrir uma página pública?'**
  String get projectPublicConfirmTitle;

  /// No description provided for @projectPublicConfirmBody.
  ///
  /// In pt, this message translates to:
  /// **'Qualquer pessoa com o link vai ver o título, o objetivo, a foto de capa, as etapas e o que falta. Nomes de participantes, ofertas e o local não aparecem. Confira se o texto e a foto podem ser vistos por todo mundo.'**
  String get projectPublicConfirmBody;

  /// No description provided for @projectPublicConfirmAction.
  ///
  /// In pt, this message translates to:
  /// **'Abrir página'**
  String get projectPublicConfirmAction;

  /// No description provided for @todayTitle.
  ///
  /// In pt, this message translates to:
  /// **'Hoje no território'**
  String get todayTitle;

  /// No description provided for @todayProjectNeeds.
  ///
  /// In pt, this message translates to:
  /// **'Precisa de ajuda'**
  String get todayProjectNeeds;

  /// No description provided for @mapClusterLabel.
  ///
  /// In pt, this message translates to:
  /// **'{count} lugares juntos. Toque para aproximar.'**
  String mapClusterLabel(String count);

  /// No description provided for @welcomeStepsTitle.
  ///
  /// In pt, this message translates to:
  /// **'Comece por algo pequeno'**
  String get welcomeStepsTitle;

  /// No description provided for @welcomeHello.
  ///
  /// In pt, this message translates to:
  /// **'Dizer oi'**
  String get welcomeHello;

  /// No description provided for @welcomeHelloHint.
  ///
  /// In pt, this message translates to:
  /// **'Uma linha para os vizinhos saberem que você chegou.'**
  String get welcomeHelloHint;

  /// No description provided for @welcomeHelloText.
  ///
  /// In pt, this message translates to:
  /// **'Oi, vizinhança! Acabei de chegar por aqui.'**
  String get welcomeHelloText;

  /// No description provided for @welcomeInterests.
  ///
  /// In pt, this message translates to:
  /// **'Escolher interesses'**
  String get welcomeInterests;

  /// No description provided for @welcomeInterestsHint.
  ///
  /// In pt, this message translates to:
  /// **'Para ver primeiro o que combina com você.'**
  String get welcomeInterestsHint;

  /// No description provided for @welcomePlace.
  ///
  /// In pt, this message translates to:
  /// **'Contar de um lugar querido'**
  String get welcomePlace;

  /// No description provided for @welcomePlaceHint.
  ///
  /// In pt, this message translates to:
  /// **'Uma foto e por que ele é especial.'**
  String get welcomePlaceHint;

  /// No description provided for @welcomePlaceText.
  ///
  /// In pt, this message translates to:
  /// **'Um lugar daqui de que eu gosto muito: '**
  String get welcomePlaceText;

  /// No description provided for @notifMarketplace.
  ///
  /// In pt, this message translates to:
  /// **'Mercado, pedidos e projetos que combinam com você'**
  String get notifMarketplace;

  /// No description provided for @insightsSameAsBefore.
  ///
  /// In pt, this message translates to:
  /// **'igual ao mês passado'**
  String get insightsSameAsBefore;

  /// No description provided for @insightsUpBy.
  ///
  /// In pt, this message translates to:
  /// **'↑ {value} desde o mês passado'**
  String insightsUpBy(String value);

  /// No description provided for @insightsDownBy.
  ///
  /// In pt, this message translates to:
  /// **'↓ {value} desde o mês passado'**
  String insightsDownBy(String value);

  /// No description provided for @insightsMeasuringSince.
  ///
  /// In pt, this message translates to:
  /// **'Medindo desde {month}. A comparação aparece no mês seguinte.'**
  String insightsMeasuringSince(String month);
}

class _AppLocalizationsDelegate
    extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['en', 'pt'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'en':
      return AppLocalizationsEn();
    case 'pt':
      return AppLocalizationsPt();
  }

  throw FlutterError(
      'AppLocalizations.delegate failed to load unsupported locale "$locale". This is likely '
      'an issue with the localizations generation tool. Please file an issue '
      'on GitHub with a reproducible sample app and the gen-l10n configuration '
      'that was used.');
}
