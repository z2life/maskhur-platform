// // // import 'dart:async';
// // // import 'package:flutter/material.dart';
// // // import 'package:flutter_localizations/flutter_localizations.dart';
// // // import 'package:flutter_riverpod/flutter_riverpod.dart';
// // // import 'package:go_router/go_router.dart';
// // // import 'core/api.dart';
// // // import 'core/providers.dart';
// // // import 'core/strings.dart';
// // // import 'core/ui.dart';
// // // import 'screens/account.dart';
// // // import 'screens/auth.dart';
// // // import 'screens/card.dart';
// // // import 'screens/explore.dart';
// // // import 'screens/home.dart';
// // // import 'screens/tier.dart';

// // // Future<void> main() async {
// // //   WidgetsFlutterBinding.ensureInitialized();
// // //   final session = Session();
// // //   await session.load();
// // //   runApp(ProviderScope(overrides: [sessionProvider.overrideWith((ref) => session)], child: const MaskhurApp()));
// // // }

// // // final routerProvider = Provider<GoRouter>((ref) {
// // //   final session = ref.read(sessionProvider);
// // //   Map<String, dynamic> extra(GoRouterState s) => s.extra as Map<String, dynamic>;
// // //   GoRoute page(String path, Widget Function(GoRouterState) build) => GoRoute(path: path, builder: (_, s) => build(s));
// // //   // Detail routes need an object; without one (for example after a restart) go home.
// // //   GoRoute detail(String path, Widget Function(Map<String, dynamic>) build) =>
// // //       GoRoute(path: path, redirect: (_, s) => s.extra is Map<String, dynamic> ? null : '/', builder: (_, s) => build(extra(s)));
// // //   return GoRouter(
// // //     refreshListenable: session,
// // //     redirect: (_, state) {
// // //       final atAuth = state.matchedLocation == '/auth';
// // //       if (!session.signedIn) return atAuth ? null : '/auth';
// // //       return atAuth ? '/' : null;
// // //     },
// // //     routes: [
// // //       page('/auth', (_) => const AuthScreen()),
// // //       ShellRoute(
// // //         builder: (_, state, child) => Shell(state.matchedLocation, child),
// // //         routes: [
// // //           page('/', (_) => const HomeScreen()),
// // //           page('/explore', (_) => const ExploreScreen()),
// // //           page('/card', (_) => const CardScreen()),
// // //           page('/history', (_) => const HistoryScreen()),
// // //           page('/profile', (_) => const ProfileScreen()),
// // //         ],
// // //       ),
// // //       page('/tier', (_) => const TierScreen()),
// // //       page('/notifications', (_) => const NotificationsScreen()),
// // //       page('/support', (_) => const SupportScreen()),
// // //       detail('/business', BusinessScreen.new),
// // //       detail('/offer', OfferScreen.new),
// // //       detail('/ticket', TicketScreen.new),
// // //     ],
// // //   );
// // // });

// // // class Shell extends ConsumerStatefulWidget {
// // //   const Shell(this.location, this.child, {super.key});
// // //   final String location;
// // //   final Widget child;
// // //   static const tabs = [('/', Icons.home_outlined, 'Home'), ('/explore', Icons.storefront_outlined, 'Explore'), ('/card', Icons.qr_code_2, 'Card'), ('/history', Icons.receipt_long_outlined, 'History'), ('/profile', Icons.person_outline, 'Profile')];
// // //   @override
// // //   ConsumerState<Shell> createState() => _ShellState();
// // // }

// // // class _ShellState extends ConsumerState<Shell> {
// // //   Timer? _timer;
// // //   bool _asking = false;
// // //   final _asked = <String>{};
// // //   final _seenNotes = <String>{};
// // //   bool _primed = false;

// // //   @override
// // //   void initState() {
// // //     super.initState();
// // //     // While the app is open, look for a cashier's "use my points" request and show a pop-up for it.
// // //     _timer = Timer.periodic(const Duration(seconds: 4), (_) => _check());
// // //   }

// // //   @override
// // //   void dispose() {
// // //     _timer?.cancel();
// // //     super.dispose();
// // //   }

// // //   Future<void> _check() async {
// // //     if (_asking || !mounted) return;
// // //     _asking = true;
// // //     try {
// // //       await _checkRedemption();
// // //       await _checkNotes();
// // //     } catch (_) {
// // //       // not signed in yet or offline: try again on the next tick
// // //     } finally {
// // //       _asking = false;
// // //     }
// // //   }

// // //   Future<void> _checkRedemption() async {
// // //     final d = await ref.read(apiProvider).get('/me/redemptions');
// // //     final open = rows(d).where((r) =>
// // //         r['status'] == 'Hold' && r['memberConfirmed'] != true && !_asked.contains('${r['id']}') &&
// // //         (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false));
// // //     if (open.isEmpty || !mounted) return;
// // //     final r = open.first;
// // //     _asked.add('${r['id']}');
// // //     await confirmRedemption(context, ref, Map<String, dynamic>.from(r));
// // //   }

// // //   /// Shows a pop-up for each new message from the programme (points earned, points redeemed, refund, level up...).
// // //   Future<void> _checkNotes() async {
// // //     final d = await ref.read(apiProvider).get('/me/notifications?page=1&pageSize=10');
// // //     final list = rows(d);
// // //     if (!_primed) {
// // //       // The first look only remembers what is already there, so old messages do not pop up on every start.
// // //       for (final n in list) {
// // //         _seenNotes.add('${n['id']}');
// // //       }
// // //       _primed = true;
// // //       return;
// // //     }
// // //     final fresh = list.where((n) => n['isRead'] != true && !_seenNotes.contains('${n['id']}')).toList().reversed;
// // //     for (final n in fresh) {
// // //       _seenNotes.add('${n['id']}');
// // //       if ('${n['title']}' == 'Confirm your points redemption') continue; // that one has its own approve dialog
// // //       if (!mounted) return;
// // //       await showNoteDialog(context, ref, Map<String, dynamic>.from(n));
// // //     }
// // //   }

// // //   @override
// // //   Widget build(BuildContext context) {
// // //     final index = Shell.tabs.indexWhere((t) => t.$1 == widget.location);
// // //     return Scaffold(
// // //       body: widget.child,
// // //       bottomNavigationBar: NavigationBar(
// // //         selectedIndex: index < 0 ? 0 : index,
// // //         onDestinationSelected: (i) => context.go(Shell.tabs[i].$1),
// // //         destinations: [for (final t in Shell.tabs) NavigationDestination(icon: Icon(t.$2), label: context.t(t.$3))],
// // //       ),
// // //     );
// // //   }
// // // }

// // // class MaskhurApp extends ConsumerWidget {
// // //   const MaskhurApp({super.key});
// // //   @override
// // //   Widget build(BuildContext context, WidgetRef ref) => MaterialApp.router(
// // //         title: 'Maskhur',
// // //         debugShowCheckedModeBanner: false,
// // //         theme: appTheme(),
// // //         locale: ref.watch(localeProvider),
// // //         supportedLocales: const [Locale('en'), Locale('ar')],
// // //         localizationsDelegates: GlobalMaterialLocalizations.delegates,
// // //         routerConfig: ref.watch(routerProvider),
// // //       );
// // // }


// // import 'dart:async';
// // import 'package:flutter/material.dart';
// // import 'package:flutter_localizations/flutter_localizations.dart';
// // import 'package:flutter_riverpod/flutter_riverpod.dart';
// // import 'package:go_router/go_router.dart';
// // import 'core/api.dart';
// // import 'core/providers.dart';
// // import 'core/strings.dart';
// // import 'core/ui.dart';
// // import 'screens/account.dart';
// // import 'screens/auth.dart';
// // import 'screens/card.dart';
// // import 'screens/explore.dart';
// // import 'screens/home.dart';
// // import 'screens/online.dart';
// // import 'screens/tier.dart';

// // Future<void> main() async {
// //   WidgetsFlutterBinding.ensureInitialized();
// //   final session = Session();
// //   await session.load();
// //   runApp(ProviderScope(overrides: [sessionProvider.overrideWith((ref) => session)], child: const MaskhurApp()));
// // }

// // final routerProvider = Provider<GoRouter>((ref) {
// //   final session = ref.read(sessionProvider);
// //   Map<String, dynamic> extra(GoRouterState s) => s.extra as Map<String, dynamic>;
// //   GoRoute page(String path, Widget Function(GoRouterState) build) => GoRoute(path: path, builder: (_, s) => build(s));
// //   // Detail routes need an object; without one (for example after a restart) go home.
// //   GoRoute detail(String path, Widget Function(Map<String, dynamic>) build) =>
// //       GoRoute(path: path, redirect: (_, s) => s.extra is Map<String, dynamic> ? null : '/', builder: (_, s) => build(extra(s)));
// //   return GoRouter(
// //     refreshListenable: session,
// //     redirect: (_, state) {
// //       final atAuth = state.matchedLocation == '/auth';
// //       if (!session.signedIn) return atAuth ? null : '/auth';
// //       return atAuth ? '/' : null;
// //     },
// //     routes: [
// //       page('/auth', (_) => const AuthScreen()),
// //       ShellRoute(
// //         builder: (_, state, child) => Shell(state.matchedLocation, child),
// //         routes: [
// //           page('/', (_) => const HomeScreen()),
// //           page('/explore', (_) => const ExploreScreen()),
// //           page('/card', (_) => const CardScreen()),
// //           page('/history', (_) => const HistoryScreen()),
// //           page('/profile', (_) => const ProfileScreen()),
// //         ],
// //       ),
// //       page('/tier', (_) => const TierScreen()),
// //       page('/online', (_) => const OnlineRedeemScreen()),
// //       page('/notifications', (_) => const NotificationsScreen()),
// //       page('/support', (_) => const SupportScreen()),
// //       detail('/business', BusinessScreen.new),
// //       detail('/offer', OfferScreen.new),
// //       detail('/ticket', TicketScreen.new),
// //     ],
// //   );
// // });

// // class Shell extends ConsumerStatefulWidget {
// //   const Shell(this.location, this.child, {super.key});
// //   final String location;
// //   final Widget child;
// //   static const tabs = [('/', Icons.home_outlined, 'Home'), ('/explore', Icons.storefront_outlined, 'Explore'), ('/card', Icons.qr_code_2, 'Card'), ('/history', Icons.receipt_long_outlined, 'History'), ('/profile', Icons.person_outline, 'Profile')];
// //   @override
// //   ConsumerState<Shell> createState() => _ShellState();
// // }

// // class _ShellState extends ConsumerState<Shell> {
// //   Timer? _timer;
// //   bool _asking = false;
// //   final _asked = <String>{};
// //   final _seenNotes = <String>{};
// //   bool _primed = false;

// //   @override
// //   void initState() {
// //     super.initState();
// //     // While the app is open, look for a cashier's "use my points" request and show a pop-up for it.
// //     _timer = Timer.periodic(const Duration(seconds: 4), (_) => _check());
// //   }

// //   @override
// //   void dispose() {
// //     _timer?.cancel();
// //     super.dispose();
// //   }

// //   Future<void> _check() async {
// //     if (_asking || !mounted) return;
// //     _asking = true;
// //     try {
// //       await _checkRedemption();
// //       await _checkNotes();
// //     } catch (_) {
// //       // not signed in yet or offline: try again on the next tick
// //     } finally {
// //       _asking = false;
// //     }
// //   }

// //   Future<void> _checkRedemption() async {
// //     final d = await ref.read(apiProvider).get('/me/redemptions');
// //     final open = rows(d).where((r) =>
// //         r['status'] == 'Hold' && r['memberConfirmed'] != true && !_asked.contains('${r['id']}') &&
// //         (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false));
// //     if (open.isEmpty || !mounted) return;
// //     final r = open.first;
// //     _asked.add('${r['id']}');
// //     await confirmRedemption(context, ref, Map<String, dynamic>.from(r));
// //   }

// //   /// Shows a pop-up for each new message from the programme (points earned, points redeemed, refund, level up...).
// //   Future<void> _checkNotes() async {
// //     final d = await ref.read(apiProvider).get('/me/notifications?page=1&pageSize=10');
// //     final list = rows(d);
// //     if (!_primed) {
// //       // The first look only remembers what is already there, so old messages do not pop up on every start.
// //       for (final n in list) {
// //         _seenNotes.add('${n['id']}');
// //       }
// //       _primed = true;
// //       return;
// //     }
// //     final fresh = list.where((n) => n['isRead'] != true && !_seenNotes.contains('${n['id']}')).toList().reversed;
// //     for (final n in fresh) {
// //       _seenNotes.add('${n['id']}');
// //       if ('${n['title']}' == 'Confirm your points redemption') continue; // that one has its own approve dialog
// //       if (!mounted) return;
// //       await showNoteDialog(context, ref, Map<String, dynamic>.from(n));
// //     }
// //   }

// //   @override
// //   Widget build(BuildContext context) {
// //     final index = Shell.tabs.indexWhere((t) => t.$1 == widget.location);
// //     return Scaffold(
// //       body: widget.child,
// //       bottomNavigationBar: NavigationBar(
// //         selectedIndex: index < 0 ? 0 : index,
// //         onDestinationSelected: (i) => context.go(Shell.tabs[i].$1),
// //         destinations: [for (final t in Shell.tabs) NavigationDestination(icon: Icon(t.$2), label: context.t(t.$3))],
// //       ),
// //     );
// //   }
// // }

// // class MaskhurApp extends ConsumerWidget {
// //   const MaskhurApp({super.key});
// //   @override
// //   Widget build(BuildContext context, WidgetRef ref) => MaterialApp.router(
// //         title: 'Maskhur',
// //         debugShowCheckedModeBanner: false,
// //         theme: appTheme(),
// //         locale: ref.watch(localeProvider),
// //         supportedLocales: const [Locale('en'), Locale('ar')],
// //         localizationsDelegates: GlobalMaterialLocalizations.delegates,
// //         routerConfig: ref.watch(routerProvider),
// //       );
// // }

// import 'dart:async';
// import 'package:flutter/material.dart';
// import 'package:flutter_localizations/flutter_localizations.dart';
// import 'package:flutter_riverpod/flutter_riverpod.dart';
// import 'package:go_router/go_router.dart';
// import 'core/api.dart';
// import 'core/providers.dart';
// import 'core/strings.dart';
// import 'core/ui.dart';
// import 'screens/account.dart';
// import 'screens/auth.dart';
// import 'screens/card.dart';
// import 'screens/explore.dart';
// import 'screens/home.dart';
// import 'screens/tier.dart';

// Future<void> main() async {
//   WidgetsFlutterBinding.ensureInitialized();
//   final session = Session();
//   await session.load();
//   runApp(ProviderScope(overrides: [sessionProvider.overrideWith((ref) => session)], child: const MaskhurApp()));
// }

// final routerProvider = Provider<GoRouter>((ref) {
//   final session = ref.read(sessionProvider);
//   Map<String, dynamic> extra(GoRouterState s) => s.extra as Map<String, dynamic>;
//   GoRoute page(String path, Widget Function(GoRouterState) build) => GoRoute(path: path, builder: (_, s) => build(s));
//   // Detail routes need an object; without one (for example after a restart) go home.
//   GoRoute detail(String path, Widget Function(Map<String, dynamic>) build) =>
//       GoRoute(path: path, redirect: (_, s) => s.extra is Map<String, dynamic> ? null : '/', builder: (_, s) => build(extra(s)));
//   return GoRouter(
//     refreshListenable: session,
//     redirect: (_, state) {
//       final atAuth = state.matchedLocation == '/auth';
//       if (!session.signedIn) return atAuth ? null : '/auth';
//       return atAuth ? '/' : null;
//     },
//     routes: [
//       page('/auth', (_) => const AuthScreen()),
//       ShellRoute(
//         builder: (_, state, child) => Shell(state.matchedLocation, child),
//         routes: [
//           page('/', (_) => const HomeScreen()),
//           page('/explore', (_) => const ExploreScreen()),
//           page('/card', (_) => const CardScreen()),
//           page('/history', (_) => const HistoryScreen()),
//           page('/profile', (_) => const ProfileScreen()),
//         ],
//       ),
//       page('/tier', (_) => const TierScreen()),
//       page('/notifications', (_) => const NotificationsScreen()),
//       page('/support', (_) => const SupportScreen()),
//       detail('/business', BusinessScreen.new),
//       detail('/offer', OfferScreen.new),
//       detail('/ticket', TicketScreen.new),
//     ],
//   );
// });

// class Shell extends ConsumerStatefulWidget {
//   const Shell(this.location, this.child, {super.key});
//   final String location;
//   final Widget child;
//   static const tabs = [('/', Icons.home_outlined, 'Home'), ('/explore', Icons.storefront_outlined, 'Explore'), ('/card', Icons.credit_card_outlined, 'Card'), ('/history', Icons.receipt_long_outlined, 'History'), ('/profile', Icons.person_outline, 'Profile')];
//   @override
//   ConsumerState<Shell> createState() => _ShellState();
// }

// class _ShellState extends ConsumerState<Shell> {
//   Timer? _timer;
//   bool _asking = false;
//   final _asked = <String>{};
//   final _seenNotes = <String>{};
//   bool _primed = false;

//   @override
//   void initState() {
//     super.initState();
//     // While the app is open, look for a cashier's "use my points" request and show a pop-up for it.
//     _timer = Timer.periodic(const Duration(seconds: 4), (_) => _check());
//   }

//   @override
//   void dispose() {
//     _timer?.cancel();
//     super.dispose();
//   }

//   Future<void> _check() async {
//     if (_asking || !mounted) return;
//     _asking = true;
//     try {
//       await _checkRedemption();
//       await _checkNotes();
//     } catch (_) {
//       // not signed in yet or offline: try again on the next tick
//     } finally {
//       _asking = false;
//     }
//   }

//   Future<void> _checkRedemption() async {
//     final d = await ref.read(apiProvider).get('/me/redemptions');
//     final open = rows(d).where((r) =>
//         r['status'] == 'Hold' && r['memberConfirmed'] != true && !_asked.contains('${r['id']}') &&
//         (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false));
//     if (open.isEmpty || !mounted) return;
//     final r = open.first;
//     _asked.add('${r['id']}');
//     await confirmRedemption(context, ref, Map<String, dynamic>.from(r));
//   }

//   /// Shows a pop-up for each new message from the programme (points earned, points redeemed, refund, level up...).
//   Future<void> _checkNotes() async {
//     final d = await ref.read(apiProvider).get('/me/notifications?page=1&pageSize=10');
//     final list = rows(d);
//     if (!_primed) {
//       // The first look only remembers what is already there, so old messages do not pop up on every start.
//       for (final n in list) {
//         _seenNotes.add('${n['id']}');
//       }
//       _primed = true;
//       return;
//     }
//     final fresh = list.where((n) => n['isRead'] != true && !_seenNotes.contains('${n['id']}')).toList().reversed;
//     for (final n in fresh) {
//       _seenNotes.add('${n['id']}');
//       if ('${n['title']}' == 'Confirm your points redemption') continue; // that one has its own approve dialog
//       if (!mounted) return;
//       await showNoteDialog(context, ref, Map<String, dynamic>.from(n));
//     }
//   }

//   @override
//   Widget build(BuildContext context) {
//     final index = Shell.tabs.indexWhere((t) => t.$1 == widget.location);
//     return Scaffold(
//       body: widget.child,
//       bottomNavigationBar: NavigationBar(
//         selectedIndex: index < 0 ? 0 : index,
//         onDestinationSelected: (i) => context.go(Shell.tabs[i].$1),
//         destinations: [for (final t in Shell.tabs) NavigationDestination(icon: Icon(t.$2), label: context.t(t.$3))],
//       ),
//     );
//   }
// }

// class MaskhurApp extends ConsumerWidget {
//   const MaskhurApp({super.key});
//   @override
//   Widget build(BuildContext context, WidgetRef ref) => MaterialApp.router(
//         title: 'Maskhur',
//         debugShowCheckedModeBanner: false,
//         theme: appTheme(),
//         locale: ref.watch(localeProvider),
//         supportedLocales: const [Locale('en'), Locale('ar')],
//         localizationsDelegates: GlobalMaterialLocalizations.delegates,
//         routerConfig: ref.watch(routerProvider),
//       );
// }

import 'dart:async';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'core/api.dart';
import 'core/providers.dart';
import 'core/strings.dart';
import 'core/ui.dart';
import 'screens/account.dart';
import 'screens/auth.dart';
import 'screens/card.dart';
import 'screens/explore.dart';
import 'screens/home.dart';
import 'screens/splash.dart';
import 'screens/tier.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final session = Session();
  await session.load();
  runApp(ProviderScope(overrides: [sessionProvider.overrideWith((ref) => session)], child: const MaskhurApp()));
}

final routerProvider = Provider<GoRouter>((ref) {
  final session = ref.read(sessionProvider);
  Map<String, dynamic> extra(GoRouterState s) => s.extra as Map<String, dynamic>;
  GoRoute page(String path, Widget Function(GoRouterState) build) => GoRoute(path: path, builder: (_, s) => build(s));
  // Detail routes need an object; without one (for example after a restart) go home.
  GoRoute detail(String path, Widget Function(Map<String, dynamic>) build) =>
      GoRoute(path: path, redirect: (_, s) => s.extra is Map<String, dynamic> ? null : '/', builder: (_, s) => build(extra(s)));
  return GoRouter(
    refreshListenable: session,
    redirect: (_, state) {
      final atAuth = state.matchedLocation == '/auth';
      if (!session.signedIn) return atAuth ? null : '/auth';
      return atAuth ? '/' : null;
    },
    routes: [
      page('/auth', (_) => const AuthScreen()),
      ShellRoute(
        builder: (_, state, child) => Shell(state.matchedLocation, child),
        routes: [
          page('/', (_) => const HomeScreen()),
          page('/explore', (_) => const ExploreScreen()),
          page('/card', (_) => const CardScreen()),
          page('/history', (_) => const HistoryScreen()),
          page('/profile', (_) => const ProfileScreen()),
        ],
      ),
      page('/tier', (_) => const TierScreen()),
      page('/notifications', (_) => const NotificationsScreen()),
      page('/support', (_) => const SupportScreen()),
      detail('/business', BusinessScreen.new),
      detail('/offer', OfferScreen.new),
      detail('/ticket', TicketScreen.new),
    ],
  );
});

class Shell extends ConsumerStatefulWidget {
  const Shell(this.location, this.child, {super.key});
  final String location;
  final Widget child;
  static const tabs = [('/', Icons.home_outlined, 'Home'), ('/explore', Icons.storefront_outlined, 'Explore'), ('/card', Icons.qr_code_2, 'Card'), ('/history', Icons.receipt_long_outlined, 'History'), ('/profile', Icons.person_outline, 'Profile')];
  @override
  ConsumerState<Shell> createState() => _ShellState();
}

class _ShellState extends ConsumerState<Shell> {
  Timer? _timer;
  bool _asking = false;
  final _asked = <String>{};
  final _seenNotes = <String>{};
  bool _primed = false;

  @override
  void initState() {
    super.initState();
    // While the app is open, look for a cashier's "use my points" request and show a pop-up for it.
    _timer = Timer.periodic(const Duration(seconds: 4), (_) => _check());
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  Future<void> _check() async {
    if (_asking || !mounted) return;
    _asking = true;
    try {
      await _checkRedemption();
      await _checkNotes();
    } catch (_) {
      // not signed in yet or offline: try again on the next tick
    } finally {
      _asking = false;
    }
  }

  Future<void> _checkRedemption() async {
    final d = await ref.read(apiProvider).get('/me/redemptions');
    final open = rows(d).where((r) =>
        r['status'] == 'Hold' && r['memberConfirmed'] != true && !_asked.contains('${r['id']}') &&
        (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false));
    if (open.isEmpty || !mounted) return;
    final r = open.first;
    _asked.add('${r['id']}');
    await confirmRedemption(context, ref, Map<String, dynamic>.from(r));
  }

  /// Shows a pop-up for each new message from the programme (points earned, points redeemed, refund, level up...).
  Future<void> _checkNotes() async {
    final d = await ref.read(apiProvider).get('/me/notifications?page=1&pageSize=10');
    final list = rows(d);
    if (!_primed) {
      // The first look only remembers what is already there, so old messages do not pop up on every start.
      for (final n in list) {
        _seenNotes.add('${n['id']}');
      }
      _primed = true;
      return;
    }
    final fresh = list.where((n) => n['isRead'] != true && !_seenNotes.contains('${n['id']}')).toList().reversed;
    for (final n in fresh) {
      _seenNotes.add('${n['id']}');
      if ('${n['title']}' == 'Confirm your points redemption') continue; // that one has its own approve dialog
      if (!mounted) return;
      await showNoteDialog(context, ref, Map<String, dynamic>.from(n));
    }
  }

  @override
  Widget build(BuildContext context) {
    final index = Shell.tabs.indexWhere((t) => t.$1 == widget.location);
    return Scaffold(
      body: widget.child,
      bottomNavigationBar: NavigationBar(
        selectedIndex: index < 0 ? 0 : index,
        onDestinationSelected: (i) => context.go(Shell.tabs[i].$1),
        destinations: [for (final t in Shell.tabs) NavigationDestination(icon: Icon(t.$2), label: context.t(t.$3))],
      ),
    );
  }
}

class MaskhurApp extends ConsumerWidget {
  const MaskhurApp({super.key});
  @override
  Widget build(BuildContext context, WidgetRef ref) => MaterialApp.router(
        title: 'Maskhur',
        debugShowCheckedModeBanner: false,
        theme: appTheme(),
        locale: ref.watch(localeProvider),
        supportedLocales: const [Locale('en'), Locale('ar')],
        localizationsDelegates: GlobalMaterialLocalizations.delegates,
        routerConfig: ref.watch(routerProvider),
        builder: (context, child) => SplashGate(child: child ?? const SizedBox.shrink()),
      );
}