import 'package:intl/intl.dart';

import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';

const projectCategories = ['Regeneration', 'Care', 'Community', 'Economy', 'Culture', 'Education', 'Infrastructure', 'Other'];

const projectNeedKinds = ['Material', 'Tool', 'Transport', 'Volunteers', 'Service', 'Knowledge', 'Other'];

String projectCategoryLabel(AppLocalizations l10n, String category) => switch (category) {
      'Regeneration' => l10n.projectCategoryRegeneration,
      'Care' => l10n.projectCategoryCare,
      'Community' => l10n.projectCategoryCommunity,
      'Economy' => l10n.projectCategoryEconomy,
      'Culture' => l10n.projectCategoryCulture,
      'Education' => l10n.projectCategoryEducation,
      'Infrastructure' => l10n.projectCategoryInfrastructure,
      _ => l10n.projectCategoryOther,
    };

String projectCategorySymbol(String category) => switch (category) {
      'Regeneration' => 'forest',
      'Care' => 'water_drop',
      'Community' => 'groups',
      'Economy' => 'storefront',
      'Culture' => 'palette',
      'Education' => 'school',
      'Infrastructure' => 'construction',
      _ => 'interests',
    };

ArahTone projectCategoryTone(String category) => switch (category) {
      'Regeneration' => ArahTone.canopy,
      'Care' => ArahTone.water,
      'Community' || 'Culture' || 'Education' => ArahTone.event,
      'Economy' || 'Infrastructure' => ArahTone.alert,
      _ => ArahTone.neutral,
    };

String projectStatusLabel(AppLocalizations l10n, String status) => switch (status) {
      'Proposed' => l10n.projectStatusProposed,
      'Active' => l10n.projectStatusActive,
      'Completed' => l10n.projectStatusCompleted,
      'Cancelled' => l10n.projectStatusCancelled,
      _ => l10n.projectStatusArchived,
    };

ArahTone projectStatusTone(String status) => switch (status) {
      'Proposed' => ArahTone.alert,
      'Active' => ArahTone.canopy,
      'Completed' => ArahTone.water,
      _ => ArahTone.neutral,
    };

String projectOriginLabel(AppLocalizations l10n, String origin) => switch (origin) {
      'Organization' => l10n.projectOriginOrganization,
      'Community' => l10n.projectOriginCommunity,
      _ => l10n.projectOriginPersonal,
    };

String projectRoleLabel(AppLocalizations l10n, String role) => switch (role) {
      'Lead' => l10n.projectRoleLead,
      'Collaborator' => l10n.projectRoleCollaborator,
      _ => l10n.projectRoleParticipant,
    };

String projectNeedKindLabel(AppLocalizations l10n, String kind) => switch (kind) {
      'Material' => l10n.projectNeedMaterial,
      'Tool' => l10n.projectNeedTool,
      'Service' => l10n.projectNeedService,
      'Knowledge' => l10n.projectNeedKnowledge,
      'Transport' => l10n.projectNeedTransport,
      'Volunteers' => l10n.projectNeedVolunteers,
      _ => l10n.projectNeedOther,
    };

String projectNeedKindSymbol(String kind) => switch (kind) {
      'Material' => 'inventory_2',
      'Tool' => 'handyman',
      'Service' => 'handshake',
      'Knowledge' => 'school',
      'Transport' => 'local_shipping',
      'Volunteers' => 'groups_2',
      _ => 'category',
    };

String projectLinkKindLabel(AppLocalizations l10n, String kind) => switch (kind) {
      'Event' => l10n.projectLinkEvent,
      'Demand' => l10n.projectLinkDemand,
      'GroupBuy' => l10n.projectLinkGroupBuy,
      'Voting' => l10n.projectLinkVoting,
      'NaturalAsset' => l10n.projectLinkNaturalAsset,
      'Place' => l10n.projectLinkPlace,
      _ => l10n.projectLinkAlert,
    };

String projectLinkKindSymbol(String kind) => switch (kind) {
      'Event' => 'event',
      'Demand' => 'campaign',
      'GroupBuy' => 'shopping_basket',
      'Voting' => 'how_to_vote',
      'NaturalAsset' => 'water',
      'Place' => 'place',
      _ => 'warning',
    };

/// Para onde o vínculo leva no app (nulo se não há tela própria).
String? projectLinkRoute(String kind, String targetId) => switch (kind) {
      'Event' => '/events',
      'Demand' => '/demands/$targetId',
      'GroupBuy' => '/group-buys/$targetId',
      'Voting' => '/governance',
      'NaturalAsset' || 'Place' => '/map',
      'Alert' => '/alerts',
      _ => null,
    };

/// Texto da linha do tempo para entradas geradas pelo sistema (o texto guardado é um código).
String projectUpdateText(AppLocalizations l10n, String kind, String text) => switch ((kind, text)) {
      ('Created', 'proposed') => l10n.projectUpdateCreatedProposed,
      ('Created', _) => l10n.projectUpdateCreated,
      ('StatusChanged', 'completed') => l10n.projectUpdateCompleted,
      ('StatusChanged', 'cancelled') => l10n.projectUpdateCancelled,
      ('StatusChanged', 'archived') => l10n.projectUpdateArchived,
      ('Decision', 'approved') => l10n.projectUpdateApproved,
      ('Decision', 'rejected') => l10n.projectUpdateRejected,
      ('StepDone', _) => l10n.projectUpdateStepDone(text),
      ('ContributionConfirmed', _) => l10n.projectUpdateContribution(text),
      _ => text,
    };

String projectUpdateSymbol(String kind) => switch (kind) {
      'Evidence' => 'photo_camera',
      'StepDone' => 'task_alt',
      'ContributionConfirmed' => 'volunteer_activism',
      'Decision' => 'gavel',
      'StatusChanged' => 'flag',
      'Created' => 'flag',
      _ => 'chat',
    };

/// Quantidade no formato do idioma, sem casas decimais quando é inteira.
String projectQuantity(double value, String locale) =>
    NumberFormat.decimalPatternDigits(locale: locale, decimalDigits: value == value.roundToDouble() ? 0 : 2).format(value);
