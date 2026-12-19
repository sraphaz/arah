import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

import '../config/app_config.dart';
import 'api_exception.dart';
import 'email_confirmation_signal.dart';

/// Nomes dos headers de geolocalização (alinhados ao backend [ApiHeaders]).
const String headerGeoLatitude = 'X-Geo-Latitude';
const String headerGeoLongitude = 'X-Geo-Longitude';

/// Cliente HTTP para jornadas BFF (Dio). Injetado com token, sessionId e geo.
/// Interceptors: retry em 429, callback em 401, timeout e erros centralizados.
class BffClient {
  BffClient({
    required this.config,
    this.accessToken,
    this.sessionId,
    this.latitude,
    this.longitude,
    this.onUnauthorized,
    this.onRefreshToken,
    this.isRefreshTransient,
  }) : _dio = _createDio(
          '${config.bffBaseUrl.replaceAll(RegExp(r'/$'), '')}/api/v2/journeys/',
          onUnauthorized,
          onRefreshToken,
          isRefreshTransient,
        );

  final AppConfig config;
  final String? accessToken;
  final String? sessionId;
  final double? latitude;
  final double? longitude;
  final void Function()? onUnauthorized;

  /// Renova o acesso com o refresh token e devolve o novo token (null se não deu).
  /// O token de acesso dura 1 h: sem isso, o primeiro pedido depois de 1 h de uso deslogava.
  final Future<String?> Function()? onRefreshToken;

  /// Se a renovação que acabou de falhar foi passageira (sem rede, servidor fora): aí o 401 vira erro
  /// comum, sem tirar a pessoa da conta.
  final bool Function()? isRefreshTransient;

  final Dio _dio;

  /// Só para testes: trocar o adaptador HTTP.
  @visibleForTesting
  Dio get dio => _dio;
  static const _timeout = Duration(seconds: 30);

  static const _authRetriedKey = '_auth_retried';

  static Dio _createDio(
    String baseUrl,
    void Function()? onUnauthorized,
    Future<String?> Function()? onRefreshToken,
    bool Function()? isRefreshTransient,
  ) {
    final dio = Dio(BaseOptions(
      baseUrl: baseUrl,
      connectTimeout: _timeout,
      receiveTimeout: _timeout,
      sendTimeout: _timeout,
      headers: {
        'Accept': 'application/json',
        'Content-Type': 'application/json',
      },
    ));
    if (kDebugMode) {
      dio.interceptors.add(LogInterceptor(
        request: true,
        requestHeader: true,
        requestBody: true,
        responseHeader: true,
        responseBody: true,
        error: true,
        logPrint: (obj) => debugPrint(obj.toString()),
      ));
    }
    dio.interceptors.add(InterceptorsWrapper(
      onError: (error, handler) async {
        if (error.response?.statusCode == 401) {
          final options = error.requestOptions;
          final hadToken = (options.headers['Authorization']?.toString() ?? '').isNotEmpty;
          final isAuthCall = options.path.startsWith('auth/');
          final alreadyRetried = options.extra[_authRetriedKey] == true;
          if (hadToken && !isAuthCall && !alreadyRetried && onRefreshToken != null) {
            final newToken = await onRefreshToken();
            if (newToken != null && newToken.isNotEmpty) {
              options.headers['Authorization'] = 'Bearer $newToken';
              options.extra[_authRetriedKey] = true;
              // Corpo multipart já foi consumido no primeiro envio: reenviar uma cópia.
              if (options.data is FormData) {
                options.data = (options.data as FormData).clone();
              }
              try {
                return handler.resolve(await dio.fetch(options));
              } on DioException catch (retryError) {
                return handler.next(retryError);
              }
            }
            // Não renovou por falha passageira: a sessão continua; o pedido falha como erro comum.
            if (isRefreshTransient?.call() == true) return handler.next(error);
          }
          onUnauthorized?.call();
        }
        if (error.response?.statusCode == 429) {
          // Bound retries to avoid endless loops when backend keeps returning 429.
          const maxRetries = 2;
          const retryCountKey = '_429_retries';
          final retries = (error.requestOptions.extra[retryCountKey] as int?) ?? 0;
          if (retries >= maxRetries) {
            return handler.next(error);
          }
          error.requestOptions.extra[retryCountKey] = retries + 1;
          final retryAfter = error.response?.headers.value('Retry-After');
          final seconds = retryAfter != null ? int.tryParse(retryAfter) ?? 2 : 2;
          await Future<void>.delayed(Duration(seconds: seconds.clamp(1, 10)));
          try {
            final response = await dio.fetch(error.requestOptions);
            return handler.resolve(response);
          } catch (e) {
            return handler.next(error);
          }
        }
        return handler.next(error);
      },
    ));
    return dio;
  }

  Map<String, String> _headersFor({String? sessionIdOverride}) {
    final map = <String, String>{
      'Accept': 'application/json',
      'Content-Type': 'application/json',
    };
    if (accessToken != null && accessToken!.isNotEmpty) {
      map['Authorization'] = 'Bearer $accessToken';
    }
    final sid = sessionIdOverride ?? sessionId;
    if (sid != null && sid.isNotEmpty) {
      map['X-Session-Id'] = sid;
    }
    if (latitude != null && longitude != null) {
      map[headerGeoLatitude] = latitude!.toString();
      map[headerGeoLongitude] = longitude!.toString();
    }
    return map;
  }

  /// GET binário (ex: moderation/evidences/{id}/download).
  Future<List<int>> getBytes(
    String journey,
    String pathAndQuery, {
    String? sessionIdOverride,
    Map<String, dynamic>? queryParameters,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.get<List<int>>(
        path,
        queryParameters: queryParameters,
        options: Options(
          headers: _headersFor(sessionIdOverride: sessionIdOverride),
          responseType: ResponseType.bytes,
        ),
      );
      return response.data ?? const [];
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// GET jornada (ex: feed/territory-feed, me/profile).
  Future<BffResponse> get(
    String journey,
    String pathAndQuery, {
    String? sessionIdOverride,
    Map<String, dynamic>? queryParameters,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.get<dynamic>(
        path,
        queryParameters: queryParameters,
        options: Options(headers: _headersFor(sessionIdOverride: sessionIdOverride)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// POST jornada (ex: auth/login, onboarding/complete).
  Future<BffResponse> post(
    String journey,
    String pathAndQuery, {
    Map<String, dynamic>? body,
    String? sessionIdOverride,
    Map<String, dynamic>? queryParameters,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.post<dynamic>(
        path,
        data: body,
        queryParameters: queryParameters,
        options: Options(headers: _headersFor(sessionIdOverride: sessionIdOverride)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// PUT jornada (ex: me/profile/display-name).
  Future<BffResponse> put(
    String journey,
    String pathAndQuery, {
    Map<String, dynamic>? body,
    String? sessionIdOverride,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.put<dynamic>(
        path,
        data: body,
        options: Options(headers: _headersFor(sessionIdOverride: sessionIdOverride)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// PATCH jornada (ex: marketplace-v1/items/{id}).
  Future<BffResponse> patch(
    String journey,
    String pathAndQuery, {
    Map<String, dynamic>? body,
    String? sessionIdOverride,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.patch<dynamic>(
        path,
        data: body,
        options: Options(headers: _headersFor(sessionIdOverride: sessionIdOverride)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// DELETE jornada (ex: me/interests/{tag}).
  Future<BffResponse> delete(
    String journey,
    String pathAndQuery, {
    String? sessionIdOverride,
  }) async {
    final path = '$journey/$pathAndQuery';
    try {
      final response = await _dio.delete<dynamic>(
        path,
        options: Options(headers: _headersFor(sessionIdOverride: sessionIdOverride)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  /// POST multipart (ex: media/upload).
  Future<BffResponse> postMultipart(
    String journey,
    String pathAndQuery, {
    required FormData formData,
    String? sessionIdOverride,
  }) async {
    final path = '$journey/$pathAndQuery';
    final headers = _headersFor(sessionIdOverride: sessionIdOverride);
    headers.remove('Content-Type');
    try {
      final response = await _dio.post<dynamic>(
        path,
        data: formData,
        // Vídeos podem levar minutos para subir em conexão lenta.
        options: Options(headers: headers, sendTimeout: const Duration(minutes: 5)),
      );
      return _fromResponse(response);
    } on DioException catch (e, stackTrace) {
      throw _toApiException(e, stackTrace);
    }
  }

  static BffResponse _fromResponse(Response<dynamic> response) {
    return BffResponse(
      statusCode: response.statusCode ?? 0,
      data: response.data,
    );
  }

  static ApiException _toApiException(DioException e, [StackTrace? stackTrace]) {
    final statusCode = e.response?.statusCode;
    final rawData = e.response?.data;
    String? body;
    String? serverError;
    String? code;
    if (rawData is String) {
      body = rawData;
      try {
        final decoded = jsonDecode(rawData) as Map<String, dynamic>?;
        serverError = decoded?['error'] as String?;
        code = decoded?['code'] as String?;
      } catch (_) {}
    } else if (rawData is Map<String, dynamic>) {
      body = jsonEncode(rawData);
      serverError = rawData['error'] as String?;
      code = rawData['code'] as String?;
    } else if (rawData != null) {
      body = jsonEncode(rawData);
    }
    final message = e.type == DioExceptionType.connectionTimeout ||
            e.type == DioExceptionType.receiveTimeout ||
            e.type == DioExceptionType.sendTimeout
        ? 'Timeout ao conectar'
        : e.type == DioExceptionType.badResponse
            // A mensagem do Dio para status HTTP é um parágrafo técnico em inglês: não chega à tela.
            ? (statusCode == 404
                ? 'Não encontramos o que você procurou. Tente de novo mais tarde.'
                : 'Não foi possível concluir agora. Tente de novo.')
            : (e.message ?? 'Erro de rede');
    final exception = ApiException(
      message,
      statusCode: statusCode,
      body: body != null && body.length > 500 ? null : body,
      originalError: e,
      serverError: serverError,
      code: code,
    );
    if (exception.isEmailNotConfirmed) emailNotConfirmedSignal.value++;
    // Log em debug: detalhes para diagnóstico (tipo Dio, URL tentada, erro subjacente).
    if (kDebugMode) {
      final dioType = e.type.name;
      final url = e.requestOptions.uri.toString();
      final underlying = e.error?.toString() ?? '';
      if (statusCode == null) {
        debugPrint('[ApiException] type=$dioType url=$url message=$message');
        if (underlying.isNotEmpty) debugPrint('[ApiException] error=$underlying');
        debugPrint('[ApiException] (BFF inacessível? Backend rodando? CORS para web?)');
      } else {
        debugPrint(
          '[ApiException] statusCode=$statusCode type=$dioType url=$url message=$message serverError=$serverError body=${exception.body ?? "(truncated or null)"}',
        );
        if (underlying.isNotEmpty) debugPrint('[ApiException] error=$underlying');
        if (stackTrace != null) debugPrint('[ApiException] stackTrace:\n$stackTrace');
      }
    }
    return exception;
  }
}

class BffResponse {
  BffResponse({required this.statusCode, this.data});
  final int statusCode;
  final dynamic data;
}
