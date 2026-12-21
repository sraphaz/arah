import '../../../core/design_system.dart';
import '../../../l10n/app_localizations.dart';

/// Áreas, na ordem em que aparecem ao propor um projeto.
const projectAreas = ['Regeneration', 'Food', 'Care', 'Culture', 'Knowledge', 'Infrastructure', 'Other'];

/// Tipos de necessidade, na ordem do formulário.
const projectNeedKinds = ['Material', 'Tool', 'People', 'Transport', 'Knowledge', 'Other'];

String projectAreaLabel(AppLocalizations l10n, String area) => switch (area) {
      'Regeneration' => l10n.projectAreaRegeneration,
      'Food' => l10n.projectAreaFood,
      'Care' => l10n.projectAreaCare,
      'Culture' => l10n.projectAreaCulture,
      'Knowledge' => l10n.projectAreaKnowledge,
      'Infrastructure' => l10n.projectAreaInfrastructure,
      _ => l10n.projectAreaOther,
    };

String projectAreaSymbol(String area) {
  switch (area) {
    case 'Regeneration':
      return 'forest';
    case 'Food':
      return 'eco';
    case 'Care':
      return 'favorite';
    case 'Culture':
      return 'palette';
    case 'Knowledge':
      return 'school';
    case 'Infrastructure':
      return 'construction';
    default:
      return 'category';
  }
}

ArahTone projectAreaTone(String area) => switch (area) {
      'Regeneration' || 'Food' => ArahTone.canopy,
      'Care' || 'Culture' => ArahTone.event,
      'Knowledge' => ArahTone.water,
      _ => ArahTone.alert,
    };

(String, ArahTone) projectStatusLabel(AppLocalizations l10n, String status) => switch (status) {
      'Forming' => (l10n.projectStatusForming, ArahTone.event),
      'Active' => (l10n.projectStatusActive, ArahTone.canopy),
      'Completed' => (l10n.projectStatusCompleted, ArahTone.water),
      _ => (l10n.projectStatusClosed, ArahTone.neutral),
    };

String projectNeedKindLabel(AppLocalizations l10n, String kind) => switch (kind) {
      'Material' => l10n.projectNeedMaterial,
      'Tool' => l10n.projectNeedTool,
      'People' => l10n.projectNeedPeople,
      'Transport' => l10n.projectNeedTransport,
      'Knowledge' => l10n.projectNeedKnowledge,
      _ => l10n.projectNeedOther,
    };

String projectNeedSymbol(String kind) {
  switch (kind) {
    case 'Material':
      return 'inventory_2';
    case 'Tool':
      return 'handyman';
    case 'People':
      return 'groups';
    case 'Transport':
      return 'directions_car';
    case 'Knowledge':
      return 'school';
    default:
      return 'category';
  }
}

(String, ArahTone) projectCommitmentStatusLabel(AppLocalizations l10n, String status) => switch (status) {
      'Offered' => (l10n.projectCommitmentOffered, ArahTone.event),
      'Confirmed' => (l10n.projectCommitmentConfirmed, ArahTone.canopy),
      'Fulfilled' => (l10n.projectCommitmentFulfilled, ArahTone.water),
      _ => (l10n.projectCommitmentWithdrawn, ArahTone.neutral),
    };
