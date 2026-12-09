import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'api.dart';

final sessionProvider = ChangeNotifierProvider<Session>((ref) => throw UnimplementedError('overridden in main'));
final apiProvider = Provider<Api>((ref) => Api(ref.read(sessionProvider)));
final localeProvider = StateProvider<Locale>((ref) => const Locale('en'));

/// One GET per path. Invalidate to reload.
final fetchProvider = FutureProvider.autoDispose.family<dynamic, String>((ref, path) => ref.watch(apiProvider).get(path));

List<Map<String, dynamic>> rows(dynamic data) =>
    ((data is Map ? data['items'] : data) as List? ?? const []).map((e) => Map<String, dynamic>.from(e as Map)).toList();
