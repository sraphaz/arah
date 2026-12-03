import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import 'package:intl/intl.dart';

import '../../../../core/design_system.dart';
import '../../../../core/geo/geo_location_provider.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/providers/current_territory_name_provider.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../core/utils/image_mime.dart';
import '../../../../core/widgets/app_snackbar.dart';
import '../../../../core/widgets/arah_role_badge.dart';
import '../../../../l10n/app_localizations.dart';
import '../../data/models/membership_info.dart';
import '../providers/membership_provider.dart';

/// Sua participação no território: o papel e, para quem já é morador, a
/// verificação de residência — pela localização (na hora) ou por comprovante
/// (privado, analisado pela curadoria).
class MembershipScreen extends ConsumerStatefulWidget {
  const MembershipScreen({super.key});

  @override
  ConsumerState<MembershipScreen> createState() => _MembershipScreenState();
}

class _MembershipScreenState extends ConsumerState<MembershipScreen> {
  bool _busy = false;
  bool _documentSent = false;

  Future<void> _verifyByLocation() async {
    final l10n = AppLocalizations.of(context)!;
    setState(() => _busy = true);
    try {
      // Posição de agora, não a última guardada.
      await ref.read(geoLocationStateProvider.notifier).fetch();
      final geo = ref.read(geoLocationStateProvider);
      if (geo == null) {
        if (mounted) showErrorSnackBar(context, l10n.enableLocationFirst);
        return;
      }
      await ref
          .read(membershipProvider.notifier)
          .verifyByGeo(geo.latitude, geo.longitude);
      if (mounted) showSuccessSnackBar(context, l10n.residencyVerifiedByGeo);
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
          context,
          e is ApiException ? e.userMessage : l10n.errorResidencyVerification,
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _sendDocument() async {
    final l10n = AppLocalizations.of(context)!;
    final XFile? file;
    try {
      file = await ImagePicker().pickImage(
        source: ImageSource.gallery,
        maxWidth: 2000,
        maxHeight: 2000,
        imageQuality: 85,
      );
    } catch (_) {
      if (mounted) showErrorSnackBar(context, l10n.photoPickError);
      return;
    }
    if (file == null || !mounted) return;
    setState(() => _busy = true);
    try {
      final bytes = await file.readAsBytes();
      final name = file.name.isEmpty ? 'comprovante.jpg' : file.name;
      await ref.read(membershipProvider.notifier).uploadResidencyDocument(
            bytes: bytes,
            fileName: name,
            mimeType: imageMimeType(bytes, file.mimeType, name),
          );
      if (!mounted) return;
      setState(() => _documentSent = true);
      showSuccessSnackBar(context, l10n.residencyDocumentSent);
    } catch (e) {
      if (mounted) {
        showErrorSnackBar(
          context,
          e is ApiException ? e.userMessage : l10n.errorUploadProof,
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context)!;
    final territoryId = ref.watch(selectedTerritoryIdValueProvider);
    final territoryName = ref.watch(currentTerritoryNameProvider);
    final state = ref.watch(membershipProvider);
    final notifier = ref.read(membershipProvider.notifier);

    if (territoryId == null || territoryId.isEmpty) {
      return ArahPage(
        title: l10n.membership,
        body: ArahEmptyState(symbol: 'landscape', title: l10n.chooseTerritoryFirst),
      );
    }

    final Widget body;
    if (state.isLoading && state.membership == null && state.error == null) {
      body = const ArahListSkeleton(itemCount: 2, itemHeight: 120);
    } else if (state.error != null && state.membership == null) {
      final error = state.error;
      body = ArahPageMessage(
        onRefresh: notifier.refresh,
        child: ArahErrorState(
          message: error is ApiException ? error.userMessage : l10n.errorLoadMembership,
          retryLabel: l10n.tryAgain,
          onRetry: notifier.refresh,
        ),
      );
    } else {
      body = ArahPageList(
        onRefresh: notifier.refresh,
        children: _content(context, l10n, state.membership),
      );
    }

    return ArahPage(
      title: l10n.membership,
      subtitle: territoryName == null || territoryName.isEmpty
          ? null
          : ArahContextLine(text: l10n.happeningIn, highlight: territoryName),
      body: body,
    );
  }

  List<Widget> _content(
    BuildContext context,
    AppLocalizations l10n,
    MembershipInfo? membership,
  ) {
    final role = membership?.role ?? 'VISITOR';
    final isResident = membership?.isResident ?? false;
    final locale = Localizations.localeOf(context).toLanguageTag();
    String? day(DateTime? d) => d == null ? null : DateFormat.yMMMd(locale).format(d);

    final String statusText;
    if (!isResident) {
      statusText = l10n.membershipVisitorHint;
    } else if (membership!.isDocumentVerified) {
      final when = day(membership.lastDocumentVerifiedAt);
      statusText = when == null
          ? l10n.residencyVerifiedDocument
          : l10n.residencyVerifiedDocumentOn(when);
    } else if (membership.isGeoVerified) {
      final when = day(membership.lastGeoVerifiedAt);
      statusText = when == null
          ? l10n.residencyVerifiedLocation
          : l10n.residencyVerifiedLocationOn(when);
    } else {
      statusText = l10n.residencyNotVerified;
    }

    return [
      ArahCard(
        tone: ArahCardTone.hi,
        child: Row(
          children: [
            ArahIconTile(
              symbol: isResident ? 'home' : 'person',
              tone: isResident ? ArahTone.canopy : ArahTone.water,
            ),
            const SizedBox(width: ArahSpace.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  ArahEyebrow(l10n.yourRole),
                  const SizedBox(height: ArahSpace.xs),
                  Text(
                    ArahRoleBadge.labelFor(context, ArahRoleBadge.kindFrom(role)),
                    style: context.type.title,
                  ),
                  const SizedBox(height: ArahSpace.xs),
                  Text(statusText, style: context.type.bodySm),
                ],
              ),
            ),
          ],
        ),
      ),
      if (!isResident)
        ArahButton(
          label: l10n.requestResidency,
          symbol: 'home',
          expand: true,
          onPressed: () => context.push('/residency-journey'),
        )
      else if (!(membership?.isVerified ?? false)) ...[
        ArahEyebrow(l10n.residencyVerifyTitle),
        ArahListItem(
          leading: const ArahIconTile(symbol: 'my_location', tone: ArahTone.canopy),
          title: l10n.verifyByLocation,
          subtitle: l10n.residencyVerifyLocationHint,
          onTap: _busy ? null : _verifyByLocation,
        ),
        ArahListItem(
          leading: const ArahIconTile(symbol: 'description', tone: ArahTone.water),
          title: _documentSent ? l10n.residencyDocumentSentTitle : l10n.residencySendDocument,
          subtitle: _documentSent
              ? l10n.residencyDocumentSentHint
              : l10n.residencySendDocumentHint,
          onTap: _busy || _documentSent ? null : _sendDocument,
        ),
        if (_busy) const Center(child: CircularProgressIndicator()),
      ],
    ];
  }
}
