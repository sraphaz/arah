import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/design_system.dart';
import '../../../core/geo/geo_location_provider.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/relative_time.dart';
import '../../../core/widgets/app_snackbar.dart';
import '../../../l10n/app_localizations.dart';
import '../../stays/data/stay.dart' show StayLocation;
import '../../stays/presentation/stay_map.dart' show StayLocationMap;
import '../data/delivery.dart';
import 'deliveries_providers.dart';

/// De quanto em quanto tempo a posição é enviada (entregador) e consultada (quem pediu).
const courierLocationInterval = Duration(seconds: 15);

/// Onde o aparelho está agora; null sem serviço, sem permissão ou com falha. Não passa pela posição do app
/// inteiro: a cada mudança dela, todas as telas buscam de novo.
final courierPositionProvider = Provider<Future<GeoPosition?> Function()>((ref) => () async {
      final reader = GeoLocationNotifier();
      try {
        return await reader.fetch();
      } finally {
        reader.dispose();
      }
    });

/// Chama [onTick] a cada [courierLocationInterval], só com o app à vista: em segundo plano nada é enviado
/// nem consultado, e ao voltar a primeira chamada é na hora.
mixin _WhileVisible<T extends ConsumerStatefulWidget> on ConsumerState<T> {
  Timer? _timer;
  late final AppLifecycleListener _lifecycle;
  bool _running = false;
  bool _visible = true;

  /// Ligado e com o app à vista. Confira de novo depois de esperar por algo: o app pode ter saído da vista no meio.
  bool get isTicking => _running && _visible;

  void onTick();

  @override
  void initState() {
    super.initState();
    _lifecycle = AppLifecycleListener(
      onHide: () {
        _visible = false;
        _pause();
      },
      onShow: () {
        _visible = true;
        _resume();
      },
    );
  }

  void startTicking() {
    _running = true;
    _resume();
  }

  void stopTicking() {
    _running = false;
    _pause();
  }

  void _resume() {
    if (!isTicking) return;
    _timer?.cancel();
    _timer = Timer.periodic(courierLocationInterval, (_) => onTick());
    onTick();
  }

  void _pause() => _timer?.cancel();

  @override
  void dispose() {
    _timer?.cancel();
    _lifecycle.dispose();
    super.dispose();
  }
}

/// Para o entregador: mostrar onde está a quem pediu. Começa desligado a cada vez que a tela abre e envia só com
/// ela aberta. Desligar apaga a posição; fechar a tela deixa a última.
class ShareCourierLocation extends ConsumerStatefulWidget {
  const ShareCourierLocation({super.key, required this.delivery});

  final Delivery delivery;

  @override
  ConsumerState<ShareCourierLocation> createState() => _ShareCourierLocationState();
}

class _ShareCourierLocationState extends ConsumerState<ShareCourierLocation>
    with _WhileVisible, AutomaticKeepAliveClientMixin {
  /// Rolar a lista até este cartão sair da vista não o desmonta: pararia de enviar em silêncio.
  @override
  bool get wantKeepAlive => true;

  bool _on = false;
  bool _busy = false;

  /// O envio em andamento: parar espera por ele, para uma posição atrasada não chegar depois da que apaga.
  Future<void>? _sending;

  @override
  void onTick() {
    if (_sending != null) return;
    _sending = _send().whenComplete(() => _sending = null);
  }

  Future<void> _send() async {
    final position = await ref.read(courierPositionProvider)();
    // A pessoa pode ter desligado, fechado a tela ou saído do app enquanto o aparelho procurava a posição.
    if (!mounted || !isTicking || position == null) return;
    try {
      await ref.read(deliveriesRepositoryProvider).shareLocation(widget.delivery.id, latitude: position.latitude, longitude: position.longitude);
    } on ApiException catch (e) {
      if (e.statusCode != 409 || !mounted) return; // falha passageira: o próximo envio tenta de novo
      // A corrida acabou (quem pediu cancelou, por exemplo).
      stopTicking();
      setState(() => _on = false);
      ref.invalidate(deliveryDetailProvider(widget.delivery.id));
    }
  }

  Future<void> _set(bool on) async {
    setState(() => _busy = true);
    try {
      await (on ? _start() : _stop());
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _start() async {
    final l10n = AppLocalizations.of(context)!;
    final position = await ref.read(courierPositionProvider)();
    if (!mounted) return;
    if (position == null) {
      showErrorSnackBar(context, l10n.deliveryLocationUnavailable);
      return;
    }
    setState(() => _on = true);
    startTicking();
  }

  Future<void> _stop() async {
    final l10n = AppLocalizations.of(context)!;
    // Lido antes de esperar: a tela pode fechar no meio, e a posição precisa ser apagada mesmo assim.
    final repo = ref.read(deliveriesRepositoryProvider);
    stopTicking();
    await _sending;
    try {
      await repo.stopSharingLocation(widget.delivery.id);
      if (mounted) setState(() => _on = false);
    } on ApiException catch (e) {
      if (!mounted) return;
      if (e.statusCode == 409) {
        setState(() => _on = false); // a corrida acabou, e com ela a posição
        return;
      }
      // Ainda está à vista de quem pediu: a chave continua ligada para a pessoa tentar de novo.
      startTicking();
      showErrorSnackBar(context, l10n.deliveryStopLocationFailed);
    }
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    final l10n = AppLocalizations.of(context)!;
    return ArahCard(
      padding: EdgeInsets.zero,
      child: ArahSettingsRow(
        symbol: 'my_location',
        label: l10n.deliveryShareLocation,
        detail: l10n.deliveryShareLocationDetail(widget.delivery.requesterName),
        trailing: Switch(value: _on, onChanged: _busy ? null : _set),
      ),
    );
  }
}

/// Para quem pediu: a última posição do entregador e a hora. Enquanto ele não mostra, nada aparece.
class CourierWhereabouts extends ConsumerStatefulWidget {
  const CourierWhereabouts({super.key, required this.delivery});

  final Delivery delivery;

  @override
  ConsumerState<CourierWhereabouts> createState() => _CourierWhereaboutsState();
}

class _CourierWhereaboutsState extends ConsumerState<CourierWhereabouts> with _WhileVisible {
  CourierLocation? _last;

  @override
  void initState() {
    super.initState();
    startTicking();
  }

  @override
  void onTick() => unawaited(_load());

  Future<void> _load() async {
    try {
      final last = await ref.read(deliveriesRepositoryProvider).courierLocation(widget.delivery.id);
      if (mounted) setState(() => _last = last);
    } on ApiException {
      // Sem resposta, fica a última posição, com a hora dela; a próxima consulta tenta de novo.
    }
  }

  @override
  Widget build(BuildContext context) {
    final last = _last;
    if (last == null) return const SizedBox.shrink();
    final l10n = AppLocalizations.of(context)!;
    final name = widget.delivery.courierName?.trim() ?? '';
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ArahEyebrow(l10n.deliveryCourierWhere(name.isEmpty ? l10n.someone : name)),
        const SizedBox(height: ArahSpace.sm),
        StayLocationMap(
          location: StayLocation(latitude: last.latitude, longitude: last.longitude, isExact: true),
          symbol: deliveryVehicleSymbol(widget.delivery.courierVehicle),
        ),
        const SizedBox(height: ArahSpace.xs),
        Text(l10n.deliveryCourierSeen(relativeAgoLabel(context, last.at)), style: context.type.caption),
      ],
    );
  }
}
