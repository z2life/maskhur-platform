// import 'package:dio/dio.dart';
// import 'package:flutter/foundation.dart';
// import 'package:flutter_secure_storage/flutter_secure_storage.dart';
// import 'demo.dart';

// /// Default server. Can be changed inside the app (login screen -> server icon), so one release APK works on any network.
// const apiUrl = String.fromEnvironment('API_URL', defaultValue: 'http://192.168.8.107:5001/api/v1');

// /// Turns "192.168.8.107:5001", "http://host:5001" or a full URL into ".../api/v1". Returns null if it is not a valid address.
// String? normalizeServer(String input) {
//   var v = input.trim();
//   if (v.isEmpty) return null;
//   if (!v.startsWith('http://') && !v.startsWith('https://')) v = 'http://$v';
//   while (v.endsWith('/')) {
//     v = v.substring(0, v.length - 1);
//   }
//   if (!v.endsWith('/api/v1')) v = '$v/api/v1';
//   final u = Uri.tryParse(v);
//   return u == null || u.host.isEmpty ? null : v;
// }
// const demoMode = bool.fromEnvironment('DEMO');

// class ApiException implements Exception {
//   ApiException(this.message);
//   final String message;
//   @override
//   String toString() => message;
// }

// /// Signed-in state. The router listens to this.
// class Session extends ChangeNotifier {
//   static const _storage = FlutterSecureStorage();
//   String? access;
//   String? refresh;
//   String serverUrl = apiUrl;
//   bool get signedIn => access != null;

//   Future<void> setServer(String url) async {
//     serverUrl = url;
//     if (!demoMode) await _storage.write(key: 'server', value: url);
//     notifyListeners();
//   }

//   Future<void> load() async {
//     if (demoMode) return;
//     try {
//       access = await _storage.read(key: 'access');
//       refresh = await _storage.read(key: 'refresh');
//       serverUrl = await _storage.read(key: 'server') ?? apiUrl;
//     } catch (_) {
//       access = refresh = null;
//     }
//     notifyListeners();
//   }

//   Future<void> save(Map<String, dynamic> tokens) async {
//     access = tokens['accessToken'] as String;
//     refresh = tokens['refreshToken'] as String;
//     if (!demoMode) {
//       await _storage.write(key: 'access', value: access);
//       await _storage.write(key: 'refresh', value: refresh);
//     }
//     notifyListeners();
//   }

//   Future<void> clear() async {
//     access = refresh = null;
//     if (!demoMode) {
//       await _storage.delete(key: 'access');
//       await _storage.delete(key: 'refresh');
//     }
//     notifyListeners();
//   }
// }

// class Api {
//   Api(this.session);
//   final Session session;
//   final _dio = Dio(BaseOptions(
//     connectTimeout: const Duration(seconds: 10),
//     receiveTimeout: const Duration(seconds: 15),
//     validateStatus: (_) => true,
//   ));
//   Future<bool>? _refreshing;

//   Future<dynamic> get(String path) => _send('GET', path);
//   Future<dynamic> post(String path, [Object? body]) => _send('POST', path, body);
//   Future<dynamic> patch(String path, [Object? body]) => _send('PATCH', path, body);

//   Future<dynamic> _send(String method, String path, [Object? body, bool retried = false]) async {
//     if (demoMode) return demoRequest(method, path, body);
//     Response<dynamic> r;
//     _dio.options.baseUrl = session.serverUrl;
//     try {
//       r = await _dio.request<dynamic>(path,
//           data: body,
//           options: Options(method: method, headers: {
//             if (session.access != null) 'Authorization': 'Bearer ${session.access}',
//           }));
//     } on DioException catch (e) {
//       // Show where the app tried to connect and why it failed, so the cause can be found.
//       final why = e.type == DioExceptionType.connectionTimeout
//           ? 'timed out (wrong IP, other Wi-Fi, or firewall)'
//           : e.type == DioExceptionType.connectionError
//               ? 'connection refused or blocked (server stopped, wrong IP/port, firewall, or http not allowed)'
//               : e.type.name;
//       throw ApiException('Cannot reach the server at ${session.serverUrl}\n$why');
//     }
//     final status = r.statusCode ?? 0;
//     if (status == 401 && !retried && session.refresh != null && !path.startsWith('/auth/')) {
//       if (await _refresh()) return _send(method, path, body, true);
//     }
//     final data = r.data;
//     if (status >= 200 && status < 300) return data is Map ? data['data'] : null;
//     if (status >= 500) throw ApiException('This service is not available right now.');
//     throw ApiException(data is Map && data['message'] != null ? '${data['message']}' : 'Request failed ($status).');
//   }

//   /// Refresh tokens rotate and reuse revokes all sessions, so only one refresh runs at a time.
//   Future<bool> _refresh() => _refreshing ??= () async {
//         try {
//           _dio.options.baseUrl = session.serverUrl;
//           final r = await _dio.post<dynamic>('/auth/token/refresh', data: {'refreshToken': session.refresh});
//           if (r.statusCode == 200) {
//             await session.save(Map<String, dynamic>.from(r.data['data'] as Map));
//             return true;
//           }
//           if (r.statusCode == 401 || r.statusCode == 403) await session.clear();
//           return false;
//         } on DioException {
//           return false;
//         }
//       }()
//           .whenComplete(() => _refreshing = null);
// }


import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'demo.dart';

/// Default server. Can be changed inside the app (login screen -> server icon), so one release APK works on any network.
const apiUrl = String.fromEnvironment('API_URL', defaultValue: 'https://maskhur-api-t1hd.onrender.com/api/v1');

/// Turns "192.168.8.107:5001", "http://host:5001" or a full URL into ".../api/v1". Returns null if it is not a valid address.
String? normalizeServer(String input) {
  var v = input.trim();
  if (v.isEmpty) return null;
  if (!v.startsWith('http://') && !v.startsWith('https://')) v = 'http://$v';
  while (v.endsWith('/')) {
    v = v.substring(0, v.length - 1);
  }
  if (!v.endsWith('/api/v1')) v = '$v/api/v1';
  final u = Uri.tryParse(v);
  return u == null || u.host.isEmpty ? null : v;
}
const demoMode = bool.fromEnvironment('DEMO');

class ApiException implements Exception {
  ApiException(this.message);
  final String message;
  @override
  String toString() => message;
}

/// Signed-in state. The router listens to this.
class Session extends ChangeNotifier {
  static const _storage = FlutterSecureStorage();
  String? access;
  String? refresh;
  String serverUrl = apiUrl;
  bool get signedIn => access != null;

  Future<void> setServer(String url) async {
    serverUrl = url;
    if (!demoMode) await _storage.write(key: 'server', value: url);
    notifyListeners();
  }

  Future<void> load() async {
    if (demoMode) return;
    try {
      access = await _storage.read(key: 'access');
      refresh = await _storage.read(key: 'refresh');
      serverUrl = await _storage.read(key: 'server') ?? apiUrl;
    } catch (_) {
      access = refresh = null;
    }
    notifyListeners();
  }

  Future<void> save(Map<String, dynamic> tokens) async {
    access = tokens['accessToken'] as String;
    refresh = tokens['refreshToken'] as String;
    if (!demoMode) {
      await _storage.write(key: 'access', value: access);
      await _storage.write(key: 'refresh', value: refresh);
    }
    notifyListeners();
  }

  Future<void> clear() async {
    access = refresh = null;
    if (!demoMode) {
      await _storage.delete(key: 'access');
      await _storage.delete(key: 'refresh');
    }
    notifyListeners();
  }
}

class Api {
  Api(this.session);
  final Session session;
  final _dio = Dio(BaseOptions(
    connectTimeout: const Duration(seconds: 10),
    receiveTimeout: const Duration(seconds: 15),
    validateStatus: (_) => true,
  ));
  Future<bool>? _refreshing;

  Future<dynamic> get(String path) => _send('GET', path);
  Future<dynamic> post(String path, [Object? body, Map<String, String>? headers]) => _send('POST', path, body, false, headers);
  Future<dynamic> patch(String path, [Object? body]) => _send('PATCH', path, body);

  Future<dynamic> _send(String method, String path, [Object? body, bool retried = false, Map<String, String>? extraHeaders]) async {
    if (demoMode) return demoRequest(method, path, body);
    Response<dynamic> r;
    _dio.options.baseUrl = session.serverUrl;
    try {
      r = await _dio.request<dynamic>(path,
          data: body,
          options: Options(method: method, headers: {
            if (session.access != null) 'Authorization': 'Bearer ${session.access}',
            ...?extraHeaders,
          }));
    } on DioException catch (e) {
      // Show where the app tried to connect and why it failed, so the cause can be found.
      final why = e.type == DioExceptionType.connectionTimeout
          ? 'timed out (wrong IP, other Wi-Fi, or firewall)'
          : e.type == DioExceptionType.connectionError
              ? 'connection refused or blocked (server stopped, wrong IP/port, firewall, or http not allowed)'
              : e.type.name;
      throw ApiException('Cannot reach the server at ${session.serverUrl}\n$why');
    }
    final status = r.statusCode ?? 0;
    if (status == 401 && !retried && session.refresh != null && !path.startsWith('/auth/')) {
      if (await _refresh()) return _send(method, path, body, true, extraHeaders);
    }
    final data = r.data;
    if (status >= 200 && status < 300) return data is Map ? data['data'] : null;
    if (status >= 500) throw ApiException('This service is not available right now.');
    throw ApiException(data is Map && data['message'] != null ? '${data['message']}' : 'Request failed ($status).');
  }

  /// Refresh tokens rotate and reuse revokes all sessions, so only one refresh runs at a time.
  Future<bool> _refresh() => _refreshing ??= () async {
        try {
          _dio.options.baseUrl = session.serverUrl;
          final r = await _dio.post<dynamic>('/auth/token/refresh', data: {'refreshToken': session.refresh});
          if (r.statusCode == 200) {
            await session.save(Map<String, dynamic>.from(r.data['data'] as Map));
            return true;
          }
          if (r.statusCode == 401 || r.statusCode == 403) await session.clear();
          return false;
        } on DioException {
          return false;
        }
      }()
          .whenComplete(() => _refreshing = null);
}