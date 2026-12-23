import 'dart:async';
import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;
import 'package:eautoshop_mobile/providers/base_provider.dart';
import 'package:eautoshop_mobile/services/signalr_notifications_service.dart';
import 'package:eautoshop_mobile/utilities/custom_exception.dart';
import 'package:eautoshop_mobile/constants.dart';

class AuthProvider extends BaseProvider<AuthProvider, AuthProvider> {
  AuthProvider(this._signalRService) : super('Auth');

  final SignalRNotificationsService _signalRService;

  String? _activeToken;
  Future<void>? _clearing;
  bool _sessionExpired = false;

  bool get sessionExpired => _sessionExpired;

  bool handleUnauthorized(String authorization) {
    if (!_isLoggedIn ||
        _activeToken == null ||
        authorization != 'Bearer $_activeToken') {
      return false;
    }

    if (_clearing == null) {
      _sessionExpired = true;
      unawaited(
        clearSession().catchError((Object error) {
          debugPrint('Greška pri brisanju lokalne sesije.');
        }),
      );
    }
    return true;
  }

  bool _isLoggedIn = false;
  bool _isInitialized = false;

  bool get isLoggedIn => _isLoggedIn;
  bool get isInitialized => _isInitialized;

  void _setLoggedIn(bool value) {
    _isLoggedIn = value;
    notifyListeners();
  }

  Future<void> initializeSession() async {
    if (_isInitialized) {
      return;
    }

    try {
      final token = await storage.read(key: 'jwt_token');

      if (token == null || token.trim().isEmpty) {
        await storage.delete(key: 'jwt_token');
        _isLoggedIn = false;
        return;
      }

      final currentUser = await _getCurrentUser(token);

      final roleName = currentUser['roleName']?.toString().trim().toLowerCase();

      if (roleName != UserRoles.customer) {
        debugPrint('Sačuvana mobilna sesija ne pripada customer korisniku.');

        await _clearLocalSession();
        return;
      }

      _activeToken = token;
      _isLoggedIn = true;

      try {
        await _signalRService.startConnection(token);
      } catch (error) {
        debugPrint(
          'Sesija je obnovljena, ali SignalR povezivanje nije uspjelo: $error',
        );
      }
    } catch (error) {
      debugPrint('Sačuvana sesija nije validna: $error');
      await _clearLocalSession();
    } finally {
      _isInitialized = true;
      notifyListeners();
    }
  }

  Future<void> login(String username, String password) async {
    await _clearing;
    String? token;

    try {
      final response = await http
          .post(
            Uri.parse('${BaseProvider.baseUrl}/AuthToken/login'),
            headers: const {'Content-Type': 'application/json; charset=UTF-8'},
            body: jsonEncode({'username': username, 'password': password}),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode == 401) {
        throw CustomException('Pogrešno korisničko ime ili lozinka.');
      }

      if (response.statusCode != 200) {
        handleHttpError(response);
      }

      final responseBody = jsonDecode(response.body) as Map<String, dynamic>;

      token = responseBody['token']?.toString();

      if (token == null || token.trim().isEmpty) {
        throw CustomException('Server nije vratio ispravan JWT token.');
      }

      await storage.write(key: 'jwt_token', value: token);

      try {
        final currentUser = await _getCurrentUser(token);

        final roleName = currentUser['roleName']
            ?.toString()
            .trim()
            .toLowerCase();

        if (roleName != UserRoles.customer) {
          throw CustomException('Mobilna aplikacija je dostupna samo kupcima.');
        }
      } catch (_) {
        await _clearLocalSession();
        rethrow;
      }

      _activeToken = token;
      _sessionExpired = false;
      _setLoggedIn(true);

      try {
        await _signalRService.startConnection(token);
      } catch (error) {
        debugPrint(
          'Prijava je uspješna, ali SignalR povezivanje nije uspjelo: $error',
        );
      }
    } on CustomException {
      rethrow;
    } catch (error) {
      if (token != null) {
        await _clearLocalSession();
      }

      debugPrint('Greška prilikom prijave: $error');

      throw CustomException(
        "Can't reach the server. Please check your internet connection.",
      );
    }
  }

  Future<void> forgotPassword(String email) async {
    try {
      final response = await http
          .post(
            Uri.parse('${BaseProvider.baseUrl}/User/ForgotPassword'),
            headers: const {
              'Content-Type': 'application/json; charset=UTF-8',
              'Accept': 'application/json',
            },
            body: jsonEncode({'email': email.trim()}),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode < 200 || response.statusCode >= 300) {
        handleHttpError(response);
      }
    } on CustomException {
      rethrow;
    } catch (error) {
      debugPrint('Greška prilikom slanja reset koda: $error');

      throw CustomException(
        'Nije moguće pristupiti serveru. '
        'Provjerite internet konekciju.',
      );
    }
  }

  Future<void> resetPassword({
    required String email,
    required String code,
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    try {
      final response = await http
          .post(
            Uri.parse('${BaseProvider.baseUrl}/User/ResetPassword'),
            headers: const {
              'Content-Type': 'application/json; charset=UTF-8',
              'Accept': 'application/json',
            },
            body: jsonEncode({
              'email': email.trim(),
              'code': code.trim(),
              'newPassword': newPassword,
              'confirmNewPassword': confirmNewPassword,
            }),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode < 200 || response.statusCode >= 300) {
        handleHttpError(response);
      }
    } on CustomException {
      rethrow;
    } catch (error) {
      debugPrint('Greška prilikom resetovanja lozinke: $error');

      throw CustomException(
        'Nije moguće pristupiti serveru. '
        'Provjerite internet konekciju.',
      );
    }
  }

  Future<void> logout() async {
    try {
      final response = await http
          .post(
            Uri.parse('${BaseProvider.baseUrl}/AuthToken/logout'),
            headers: await createHeaders(),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode < 200 || response.statusCode >= 300) {
        debugPrint(
          'Server-side logout nije uspio. '
          'Status: ${response.statusCode}.',
        );
      }
    } catch (error) {
      debugPrint(
        'Server nije dostupan tokom odjave. '
        'Lokalna sesija će ipak biti obrisana: $error',
      );
    } finally {
      await _clearLocalSession();
    }
  }

  Future<void> clearSession() async {
    await _clearLocalSession();
  }

  Future<Map<String, dynamic>> _getCurrentUser(String token) async {
    final response = await http
        .get(
          Uri.parse('${BaseProvider.baseUrl}/User/Me'),
          headers: {
            'Content-Type': 'application/json; charset=UTF-8',
            'Accept': 'application/json',
            'Authorization': 'Bearer $token',
          },
        )
        .timeout(const Duration(seconds: 10));

    if (response.statusCode != 200) {
      handleHttpError(response);
    }

    final responseBody = jsonDecode(response.body);

    if (responseBody is! Map<String, dynamic>) {
      throw CustomException('Server nije vratio ispravne podatke o korisniku.');
    }

    return responseBody;
  }

  Future<void> _clearLocalSession() {
    return _clearing ??= _finishLogout().whenComplete(() {
      _clearing = null;
    });
  }

  Future<void> _finishLogout() async {
    try {
      await _signalRService.stopConnection().timeout(
        const Duration(seconds: 3),
      );
    } catch (error) {
      debugPrint('SignalR konekcija nije pravilno zaustavljena: $error');
    }

    try {
      await storage.delete(key: 'jwt_token');
    } finally {
      _activeToken = null;
      _setLoggedIn(false);
    }
  }
}
