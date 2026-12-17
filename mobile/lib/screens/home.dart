// // // // import 'package:flutter/material.dart';
// // // // import 'package:flutter_riverpod/flutter_riverpod.dart';
// // // // import 'package:go_router/go_router.dart';
// // // // import '../core/providers.dart';
// // // // import '../core/strings.dart';
// // // // import '../core/ui.dart';

// // // // class HomeScreen extends ConsumerWidget {
// // // //   const HomeScreen({super.key});
// // // //   @override
// // // //   Widget build(BuildContext context, WidgetRef ref) => Scaffold(
// // // //         appBar: AppBar(title: const Text('Maskhur', style: TextStyle(fontWeight: FontWeight.bold)), actions: [
// // // //           IconButton(tooltip: context.t('Notifications'), onPressed: () => context.push('/notifications'), icon: const Icon(Icons.notifications_outlined)),
// // // //         ]),
// // // //         body: Body(paths: const ['/me/wallet', '/me/redemptions', '/offers', '/banners'], children: [
// // // //           Fetch('/me/wallet', builder: (w) => Container(
// // // //                 padding: const EdgeInsets.all(22),
// // // //                 decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
// // // //                 child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
// // // //                   Text(context.t('Available points'), style: const TextStyle(color: Colors.white70)),
// // // //                   Text(points(w['availablePoints'] as num?), style: const TextStyle(color: gold, fontSize: 46, fontWeight: FontWeight.bold)),
// // // //                   Row(children: [
// // // //                     for (final (label, key) in const [('Pending', 'pendingPoints'), ('Expiring', 'expiringPoints')])
// // // //                       Expanded(child: Text('${context.t(label)}: ${points(w[key] as num?)}', style: const TextStyle(color: Colors.white))),
// // // //                   ]),
// // // //                   const SizedBox(height: 16),
// // // //                   FilledButton.icon(style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep), onPressed: () => context.go('/card'), icon: const Icon(Icons.qr_code), label: Text(context.t('Show card'))),
// // // //                   TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/tier'), icon: const Icon(Icons.workspace_premium_outlined), label: Text(context.t('My level'))),
// // // //                 ]),
// // // //               )),
// // // //           const SizedBox(height: 14),
// // // //           // A failed redemption check must not take over the home screen.
// // // //           ref.watch(fetchProvider('/me/redemptions')).maybeWhen(
// // // //                 orElse: () => const SizedBox.shrink(),
// // // //                 data: (d) => Column(children: [
// // // //                   for (final r in rows(d).where((r) => r['status'] == 'Hold' && r['memberConfirmed'] != true && (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false)))
// // // //                     Tile(icon: Icons.verified_user_outlined, title: context.t('A cashier is asking to use your points'), subtitle: '${points(r['points'] as num?)} ${context.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', onTap: () => _confirm(context, ref, r)),
// // // //                 ]),
// // // //               ),
// // // //           // Banners are optional: if they fail to load, the rest of the screen still works.
// // // //           ref.watch(fetchProvider('/banners')).maybeWhen(
// // // //                 orElse: () => const SizedBox.shrink(),
// // // //                 data: (d) {
// // // //                   final list = rows(d);
// // // //                   if (list.isEmpty) return const SizedBox.shrink();
// // // //                   return SizedBox(
// // // //                     height: 120,
// // // //                     child: ListView(scrollDirection: Axis.horizontal, children: [
// // // //                       for (final b in list)
// // // //                         Container(
// // // //                           width: 280,
// // // //                           margin: const EdgeInsetsDirectional.only(end: 10),
// // // //                           clipBehavior: Clip.antiAlias,
// // // //                           decoration: BoxDecoration(borderRadius: BorderRadius.circular(16), color: deep),
// // // //                           child: Stack(fit: StackFit.expand, children: [
// // // //                             Image.network('${b['imageUrl']}', fit: BoxFit.cover, errorBuilder: (_, __, ___) => const SizedBox.shrink()),
// // // //                             Container(alignment: AlignmentDirectional.bottomStart, padding: const EdgeInsets.all(12), decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black54], begin: Alignment.topCenter, end: Alignment.bottomCenter)),
// // // //                                 child: Text('${b['title']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold))),
// // // //                           ]),
// // // //                         ),
// // // //                     ]),
// // // //                   );
// // // //                 },
// // // //               ),
// // // //           const SizedBox(height: 14),
// // // //           Text(context.t('Offers'), style: Theme.of(context).textTheme.titleLarge),
// // // //           const SizedBox(height: 10),
// // // //           ListOf('/offers', item: (o) => Tile(icon: Icons.local_offer_outlined, title: '${o['title']}', subtitle: '${context.t('Valid until')} ${day(o['endsAt'])}', onTap: () => context.push('/offer', extra: o))),
// // // //         ]),
// // // //       );

// // // //   Future<void> _confirm(BuildContext context, WidgetRef ref, Map<String, dynamic> r) => confirmRedemption(context, ref, r);
// // // // }

// // // // /// Asks the member to approve a cashier's "use my points" request. Used by the Home tile and by the pop-up that appears anywhere in the app.
// // // // Future<void> confirmRedemption(BuildContext context, WidgetRef ref, Map<String, dynamic> r) async {
// // // //   final yes = await showDialog<bool>(
// // // //     context: context,
// // // //     builder: (c) => AlertDialog(
// // // //       icon: const Icon(Icons.verified_user_outlined, size: 36),
// // // //       title: Text(c.t('A cashier is asking to use your points')),
// // // //       content: Text('${points(r['points'] as num?)} ${c.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', style: Theme.of(c).textTheme.titleMedium),
// // // //       actions: [
// // // //         TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
// // // //         FilledButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
// // // //       ],
// // // //     ),
// // // //   );
// // // //   if (yes != true) return;
// // // //   try {
// // // //     await ref.read(apiProvider).post('/me/redemptions/${r['id']}/confirm');
// // // //   } catch (e) {
// // // //     if (context.mounted) toast(context, e);
// // // //   }
// // // //   if (!context.mounted) return;
// // // //   ref.invalidate(fetchProvider('/me/redemptions'));
// // // //   ref.invalidate(fetchProvider('/me/wallet'));
// // // // }

// // // // /// A friendly pop-up for a new message from the programme.
// // // // Future<void> showNoteDialog(BuildContext context, WidgetRef ref, Map<String, dynamic> n) async {
// // // //   final title = '${n['title']}';
// // // //   final lower = title.toLowerCase();
// // // //   final IconData icon = lower.contains('refund') ? Icons.assignment_return_outlined : lower.contains('redeemed') ? Icons.redeem : lower.contains('earned') ? Icons.stars_rounded : lower.contains('level') || lower.contains('upgrade') ? Icons.workspace_premium : Icons.notifications_active;
// // // //   await showDialog<void>(
// // // //     context: context,
// // // //     builder: (c) => AlertDialog(
// // // //       icon: Icon(icon, size: 40, color: Theme.of(c).colorScheme.primary),
// // // //       title: Text(title, textAlign: TextAlign.center),
// // // //       content: Text('${n['body']}', textAlign: TextAlign.center),
// // // //       actionsAlignment: MainAxisAlignment.center,
// // // //       actions: [FilledButton(onPressed: () => Navigator.pop(c), child: Text(c.t('OK')))],
// // // //     ),
// // // //   );
// // // //   try {
// // // //     await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
// // // //   } catch (_) {}
// // // //   if (!context.mounted) return;
// // // //   ref.invalidate(fetchProvider('/me/wallet'));
// // // //   ref.invalidate(fetchProvider('/me/notifications'));
// // // //   ref.invalidate(fetchProvider('/me/redemptions'));
// // // // }


// // // import 'package:flutter/material.dart';
// // // import 'package:flutter_riverpod/flutter_riverpod.dart';
// // // import 'package:go_router/go_router.dart';
// // // import '../core/providers.dart';
// // // import '../core/strings.dart';
// // // import '../core/ui.dart';

// // // class HomeScreen extends ConsumerWidget {
// // //   const HomeScreen({super.key});
// // //   @override
// // //   Widget build(BuildContext context, WidgetRef ref) => Scaffold(
// // //         appBar: AppBar(title: const Text('Maskhur', style: TextStyle(fontWeight: FontWeight.bold)), actions: [
// // //           IconButton(tooltip: context.t('Notifications'), onPressed: () => context.push('/notifications'), icon: const Icon(Icons.notifications_outlined)),
// // //         ]),
// // //         body: Body(paths: const ['/me/wallet', '/me/redemptions', '/offers', '/banners'], children: [
// // //           Fetch('/me/wallet', builder: (w) => Container(
// // //                 padding: const EdgeInsets.all(22),
// // //                 decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
// // //                 child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
// // //                   Text(context.t('Available points'), style: const TextStyle(color: Colors.white70)),
// // //                   Text(points(w['availablePoints'] as num?), style: const TextStyle(color: gold, fontSize: 46, fontWeight: FontWeight.bold)),
// // //                   Row(children: [
// // //                     for (final (label, key) in const [('Pending', 'pendingPoints'), ('Expiring', 'expiringPoints')])
// // //                       Expanded(child: Text('${context.t(label)}: ${points(w[key] as num?)}', style: const TextStyle(color: Colors.white))),
// // //                   ]),
// // //                   const SizedBox(height: 16),
// // //                   FilledButton.icon(style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep), onPressed: () => context.go('/card'), icon: const Icon(Icons.qr_code), label: Text(context.t('Show card'))),
// // //                   TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/tier'), icon: const Icon(Icons.workspace_premium_outlined), label: Text(context.t('My level'))),
// // //                   TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/online'), icon: const Icon(Icons.shopping_cart_outlined), label: Text(context.t('Use points online'))),
// // //                 ]),
// // //               )),
// // //           const SizedBox(height: 14),
// // //           // A failed redemption check must not take over the home screen.
// // //           ref.watch(fetchProvider('/me/redemptions')).maybeWhen(
// // //                 orElse: () => const SizedBox.shrink(),
// // //                 data: (d) => Column(children: [
// // //                   for (final r in rows(d).where((r) => r['status'] == 'Hold' && r['memberConfirmed'] != true && (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false)))
// // //                     Tile(icon: Icons.verified_user_outlined, title: context.t('A shop is asking to use your points'), subtitle: '${points(r['points'] as num?)} ${context.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', onTap: () => _confirm(context, ref, r)),
// // //                 ]),
// // //               ),
// // //           // Banners are optional: if they fail to load, the rest of the screen still works.
// // //           ref.watch(fetchProvider('/banners')).maybeWhen(
// // //                 orElse: () => const SizedBox.shrink(),
// // //                 data: (d) {
// // //                   final list = rows(d);
// // //                   if (list.isEmpty) return const SizedBox.shrink();
// // //                   return SizedBox(
// // //                     height: 120,
// // //                     child: ListView(scrollDirection: Axis.horizontal, children: [
// // //                       for (final b in list)
// // //                         Container(
// // //                           width: 280,
// // //                           margin: const EdgeInsetsDirectional.only(end: 10),
// // //                           clipBehavior: Clip.antiAlias,
// // //                           decoration: BoxDecoration(borderRadius: BorderRadius.circular(16), color: deep),
// // //                           child: Stack(fit: StackFit.expand, children: [
// // //                             Image.network('${b['imageUrl']}', fit: BoxFit.cover, errorBuilder: (_, __, ___) => const SizedBox.shrink()),
// // //                             Container(alignment: AlignmentDirectional.bottomStart, padding: const EdgeInsets.all(12), decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black54], begin: Alignment.topCenter, end: Alignment.bottomCenter)),
// // //                                 child: Text('${b['title']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold))),
// // //                           ]),
// // //                         ),
// // //                     ]),
// // //                   );
// // //                 },
// // //               ),
// // //           const SizedBox(height: 14),
// // //           Text(context.t('Offers'), style: Theme.of(context).textTheme.titleLarge),
// // //           const SizedBox(height: 10),
// // //           ListOf('/offers', item: (o) => Tile(icon: Icons.local_offer_outlined, title: '${o['title']}', subtitle: '${context.t('Valid until')} ${day(o['endsAt'])}', onTap: () => context.push('/offer', extra: o))),
// // //         ]),
// // //       );

// // //   Future<void> _confirm(BuildContext context, WidgetRef ref, Map<String, dynamic> r) => confirmRedemption(context, ref, r);
// // // }

// // // /// Asks the member to approve a cashier's "use my points" request. Used by the Home tile and by the pop-up that appears anywhere in the app.
// // // Future<void> confirmRedemption(BuildContext context, WidgetRef ref, Map<String, dynamic> r) async {
// // //   final yes = await showDialog<bool>(
// // //     context: context,
// // //     builder: (c) => AlertDialog(
// // //       icon: const Icon(Icons.verified_user_outlined, size: 36),
// // //       title: Text(c.t('A shop is asking to use your points')),
// // //       content: Text('${points(r['points'] as num?)} ${c.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', style: Theme.of(c).textTheme.titleMedium),
// // //       actions: [
// // //         TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
// // //         FilledButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
// // //       ],
// // //     ),
// // //   );
// // //   if (yes != true) return;
// // //   try {
// // //     await ref.read(apiProvider).post('/me/redemptions/${r['id']}/confirm');
// // //   } catch (e) {
// // //     if (context.mounted) toast(context, e);
// // //   }
// // //   if (!context.mounted) return;
// // //   ref.invalidate(fetchProvider('/me/redemptions'));
// // //   ref.invalidate(fetchProvider('/me/wallet'));
// // // }

// // // /// A friendly pop-up for a new message from the programme.
// // // Future<void> showNoteDialog(BuildContext context, WidgetRef ref, Map<String, dynamic> n) async {
// // //   final title = '${n['title']}';
// // //   final lower = title.toLowerCase();
// // //   final IconData icon = lower.contains('refund') ? Icons.assignment_return_outlined : lower.contains('redeemed') ? Icons.redeem : lower.contains('earned') ? Icons.stars_rounded : lower.contains('level') || lower.contains('upgrade') ? Icons.workspace_premium : Icons.notifications_active;
// // //   await showDialog<void>(
// // //     context: context,
// // //     builder: (c) => AlertDialog(
// // //       icon: Icon(icon, size: 40, color: Theme.of(c).colorScheme.primary),
// // //       title: Text(title, textAlign: TextAlign.center),
// // //       content: Text('${n['body']}', textAlign: TextAlign.center),
// // //       actionsAlignment: MainAxisAlignment.center,
// // //       actions: [FilledButton(onPressed: () => Navigator.pop(c), child: Text(c.t('OK')))],
// // //     ),
// // //   );
// // //   try {
// // //     await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
// // //   } catch (_) {}
// // //   if (!context.mounted) return;
// // //   ref.invalidate(fetchProvider('/me/wallet'));
// // //   ref.invalidate(fetchProvider('/me/notifications'));
// // //   ref.invalidate(fetchProvider('/me/redemptions'));
// // // }

// // import 'package:flutter/material.dart';
// // import 'package:flutter_riverpod/flutter_riverpod.dart';
// // import 'package:go_router/go_router.dart';
// // import '../core/providers.dart';
// // import '../core/strings.dart';
// // import '../core/ui.dart';

// // class HomeScreen extends ConsumerWidget {
// //   const HomeScreen({super.key});
// //   @override
// //   Widget build(BuildContext context, WidgetRef ref) => Scaffold(
// //         appBar: AppBar(title: const Text('Maskhur', style: TextStyle(fontWeight: FontWeight.bold)), actions: [
// //           IconButton(tooltip: context.t('Notifications'), onPressed: () => context.push('/notifications'), icon: const Icon(Icons.notifications_outlined)),
// //         ]),
// //         body: Body(paths: const ['/me/wallet', '/me/redemptions', '/offers', '/banners'], children: [
// //           Fetch('/me/wallet', builder: (w) => Container(
// //                 padding: const EdgeInsets.all(22),
// //                 decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
// //                 child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
// //                   Text(context.t('Available points'), style: const TextStyle(color: Colors.white70)),
// //                   Text(points(w['availablePoints'] as num?), style: const TextStyle(color: gold, fontSize: 46, fontWeight: FontWeight.bold)),
// //                   Row(children: [
// //                     for (final (label, key) in const [('Pending', 'pendingPoints'), ('Expiring', 'expiringPoints')])
// //                       Expanded(child: Text('${context.t(label)}: ${points(w[key] as num?)}', style: const TextStyle(color: Colors.white))),
// //                   ]),
// //                   const SizedBox(height: 16),
// //                   FilledButton.icon(style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep), onPressed: () => context.go('/card'), icon: const Icon(Icons.qr_code), label: Text(context.t('Show card'))),
// //                   TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/tier'), icon: const Icon(Icons.workspace_premium_outlined), label: Text(context.t('My level'))),
// //                 ]),
// //               )),
// //           const SizedBox(height: 14),
// //           // A failed redemption check must not take over the home screen.
// //           ref.watch(fetchProvider('/me/redemptions')).maybeWhen(
// //                 orElse: () => const SizedBox.shrink(),
// //                 data: (d) => Column(children: [
// //                   for (final r in rows(d).where((r) => r['status'] == 'Hold' && r['memberConfirmed'] != true && (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false)))
// //                     Tile(icon: Icons.verified_user_outlined, title: context.t('A shop is asking to use your points'), subtitle: '${points(r['points'] as num?)} ${context.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', onTap: () => _confirm(context, ref, r)),
// //                 ]),
// //               ),
// //           // Banners are optional: if they fail to load, the rest of the screen still works.
// //           ref.watch(fetchProvider('/banners')).maybeWhen(
// //                 orElse: () => const SizedBox.shrink(),
// //                 data: (d) {
// //                   final list = rows(d);
// //                   if (list.isEmpty) return const SizedBox.shrink();
// //                   return SizedBox(
// //                     height: 120,
// //                     child: ListView(scrollDirection: Axis.horizontal, children: [
// //                       for (final b in list)
// //                         Container(
// //                           width: 280,
// //                           margin: const EdgeInsetsDirectional.only(end: 10),
// //                           clipBehavior: Clip.antiAlias,
// //                           decoration: BoxDecoration(borderRadius: BorderRadius.circular(16), color: deep),
// //                           child: Stack(fit: StackFit.expand, children: [
// //                             Image.network('${b['imageUrl']}', fit: BoxFit.cover, errorBuilder: (_, __, ___) => const SizedBox.shrink()),
// //                             Container(alignment: AlignmentDirectional.bottomStart, padding: const EdgeInsets.all(12), decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black54], begin: Alignment.topCenter, end: Alignment.bottomCenter)),
// //                                 child: Text('${b['title']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold))),
// //                           ]),
// //                         ),
// //                     ]),
// //                   );
// //                 },
// //               ),
// //           const SizedBox(height: 14),
// //           Text(context.t('Offers'), style: Theme.of(context).textTheme.titleLarge),
// //           const SizedBox(height: 10),
// //           ListOf('/offers', item: (o) => Tile(icon: Icons.local_offer_outlined, title: '${o['title']}', subtitle: '${context.t('Valid until')} ${day(o['endsAt'])}', onTap: () => context.push('/offer', extra: o))),
// //         ]),
// //       );

// //   Future<void> _confirm(BuildContext context, WidgetRef ref, Map<String, dynamic> r) => confirmRedemption(context, ref, r);
// // }

// // /// Asks the member to approve a cashier's "use my points" request. Used by the Home tile and by the pop-up that appears anywhere in the app.
// // Future<void> confirmRedemption(BuildContext context, WidgetRef ref, Map<String, dynamic> r) async {
// //   final yes = await showDialog<bool>(
// //     context: context,
// //     builder: (c) => AlertDialog(
// //       icon: const Icon(Icons.verified_user_outlined, size: 36),
// //       title: Text(c.t('A shop is asking to use your points')),
// //       content: Text('${points(r['points'] as num?)} ${c.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', style: Theme.of(c).textTheme.titleMedium),
// //       actions: [
// //         TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
// //         FilledButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
// //       ],
// //     ),
// //   );
// //   if (yes != true) return;
// //   try {
// //     await ref.read(apiProvider).post('/me/redemptions/${r['id']}/confirm');
// //   } catch (e) {
// //     if (context.mounted) toast(context, e);
// //   }
// //   if (!context.mounted) return;
// //   ref.invalidate(fetchProvider('/me/redemptions'));
// //   ref.invalidate(fetchProvider('/me/wallet'));
// // }

// // /// A friendly pop-up for a new message from the programme.
// // Future<void> showNoteDialog(BuildContext context, WidgetRef ref, Map<String, dynamic> n) async {
// //   final title = '${n['title']}';
// //   final lower = title.toLowerCase();
// //   final IconData icon = lower.contains('refund') ? Icons.assignment_return_outlined : lower.contains('redeemed') ? Icons.redeem : lower.contains('earned') ? Icons.stars_rounded : lower.contains('level') || lower.contains('upgrade') ? Icons.workspace_premium : Icons.notifications_active;
// //   await showDialog<void>(
// //     context: context,
// //     builder: (c) => AlertDialog(
// //       icon: Icon(icon, size: 40, color: Theme.of(c).colorScheme.primary),
// //       title: Text(title, textAlign: TextAlign.center),
// //       content: Text('${n['body']}', textAlign: TextAlign.center),
// //       actionsAlignment: MainAxisAlignment.center,
// //       actions: [FilledButton(onPressed: () => Navigator.pop(c), child: Text(c.t('OK')))],
// //     ),
// //   );
// //   try {
// //     await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
// //   } catch (_) {}
// //   if (!context.mounted) return;
// //   ref.invalidate(fetchProvider('/me/wallet'));
// //   ref.invalidate(fetchProvider('/me/notifications'));
// //   ref.invalidate(fetchProvider('/me/redemptions'));
// // }

// import 'package:flutter/material.dart';
// import 'package:flutter_riverpod/flutter_riverpod.dart';
// import 'package:go_router/go_router.dart';
// import '../core/providers.dart';
// import '../core/strings.dart';
// import '../core/ui.dart';

// class HomeScreen extends ConsumerWidget {
//   const HomeScreen({super.key});
//   @override
//   Widget build(BuildContext context, WidgetRef ref) => Scaffold(
//         appBar: AppBar(title: const Text('Maskhur', style: TextStyle(fontWeight: FontWeight.bold)), actions: [
//           IconButton(tooltip: context.t('Notifications'), onPressed: () => context.push('/notifications'), icon: const Icon(Icons.notifications_outlined)),
//         ]),
//         body: Body(paths: const ['/me/wallet', '/me/redemptions', '/offers', '/banners'], children: [
//           Fetch('/me/wallet', builder: (w) => Container(
//                 padding: const EdgeInsets.all(22),
//                 decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [brand, deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
//                 child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
//                   Text(context.t('Available points'), style: const TextStyle(color: Colors.white70)),
//                   Text(points(w['availablePoints'] as num?), style: const TextStyle(color: gold, fontSize: 46, fontWeight: FontWeight.bold)),
//                   Row(children: [
//                     for (final (label, key) in const [('Pending', 'pendingPoints'), ('Expiring', 'expiringPoints')])
//                       Expanded(child: Text('${context.t(label)}: ${points(w[key] as num?)}', style: const TextStyle(color: Colors.white))),
//                   ]),
//                   const SizedBox(height: 16),
//                   FilledButton.icon(style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep), onPressed: () => context.go('/card'), icon: const Icon(Icons.credit_card), label: Text(context.t('Show card'))),
//                   TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/tier'), icon: const Icon(Icons.workspace_premium_outlined), label: Text(context.t('My level'))),
//                 ]),
//               )),
//           const SizedBox(height: 14),
//           // A failed redemption check must not take over the home screen.
//           ref.watch(fetchProvider('/me/redemptions')).maybeWhen(
//                 orElse: () => const SizedBox.shrink(),
//                 data: (d) => Column(children: [
//                   for (final r in rows(d).where((r) => r['status'] == 'Hold' && r['memberConfirmed'] != true && (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false)))
//                     Tile(icon: Icons.verified_user_outlined, title: context.t('A shop is asking to use your points'), subtitle: '${points(r['points'] as num?)} ${context.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', onTap: () => _confirm(context, ref, r)),
//                 ]),
//               ),
//           // Banners are optional: if they fail to load, the rest of the screen still works.
//           ref.watch(fetchProvider('/banners')).maybeWhen(
//                 orElse: () => const SizedBox.shrink(),
//                 data: (d) {
//                   final list = rows(d);
//                   if (list.isEmpty) return const SizedBox.shrink();
//                   return SizedBox(
//                     height: 120,
//                     child: ListView(scrollDirection: Axis.horizontal, children: [
//                       for (final b in list)
//                         Container(
//                           width: 280,
//                           margin: const EdgeInsetsDirectional.only(end: 10),
//                           clipBehavior: Clip.antiAlias,
//                           decoration: BoxDecoration(borderRadius: BorderRadius.circular(16), color: deep),
//                           child: Stack(fit: StackFit.expand, children: [
//                             Image.network('${b['imageUrl']}', fit: BoxFit.cover, errorBuilder: (_, __, ___) => const SizedBox.shrink()),
//                             Container(alignment: AlignmentDirectional.bottomStart, padding: const EdgeInsets.all(12), decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black54], begin: Alignment.topCenter, end: Alignment.bottomCenter)),
//                                 child: Text('${b['title']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold))),
//                           ]),
//                         ),
//                     ]),
//                   );
//                 },
//               ),
//           const SizedBox(height: 14),
//           Text(context.t('Offers'), style: Theme.of(context).textTheme.titleLarge),
//           const SizedBox(height: 10),
//           ListOf('/offers', item: (o) => Tile(icon: Icons.local_offer_outlined, title: '${o['title']}', subtitle: '${context.t('Valid until')} ${day(o['endsAt'])}', onTap: () => context.push('/offer', extra: o))),
//         ]),
//       );

//   Future<void> _confirm(BuildContext context, WidgetRef ref, Map<String, dynamic> r) => confirmRedemption(context, ref, r);
// }

// /// Asks the member to approve a cashier's "use my points" request. Used by the Home tile and by the pop-up that appears anywhere in the app.
// Future<void> confirmRedemption(BuildContext context, WidgetRef ref, Map<String, dynamic> r) async {
//   final yes = await showDialog<bool>(
//     context: context,
//     builder: (c) => AlertDialog(
//       icon: const Icon(Icons.verified_user_outlined, size: 36),
//       title: Text(c.t('A shop is asking to use your points')),
//       content: Text('${points(r['points'] as num?)} ${c.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', style: Theme.of(c).textTheme.titleMedium),
//       actions: [
//         TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
//         FilledButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
//       ],
//     ),
//   );
//   if (yes != true) return;
//   try {
//     await ref.read(apiProvider).post('/me/redemptions/${r['id']}/confirm');
//   } catch (e) {
//     if (context.mounted) toast(context, e);
//   }
//   if (!context.mounted) return;
//   ref.invalidate(fetchProvider('/me/redemptions'));
//   ref.invalidate(fetchProvider('/me/wallet'));
// }

// /// A friendly pop-up for a new message from the programme.
// Future<void> showNoteDialog(BuildContext context, WidgetRef ref, Map<String, dynamic> n) async {
//   final title = '${n['title']}';
//   final lower = title.toLowerCase();
//   final IconData icon = lower.contains('refund') ? Icons.assignment_return_outlined : lower.contains('redeemed') ? Icons.redeem : lower.contains('earned') ? Icons.stars_rounded : lower.contains('level') || lower.contains('upgrade') ? Icons.workspace_premium : Icons.notifications_active;
//   await showDialog<void>(
//     context: context,
//     builder: (c) => AlertDialog(
//       icon: Icon(icon, size: 40, color: Theme.of(c).colorScheme.primary),
//       title: Text(title, textAlign: TextAlign.center),
//       content: Text('${n['body']}', textAlign: TextAlign.center),
//       actionsAlignment: MainAxisAlignment.center,
//       actions: [FilledButton(onPressed: () => Navigator.pop(c), child: Text(c.t('OK')))],
//     ),
//   );
//   try {
//     await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
//   } catch (_) {}
//   if (!context.mounted) return;
//   ref.invalidate(fetchProvider('/me/wallet'));
//   ref.invalidate(fetchProvider('/me/notifications'));
//   ref.invalidate(fetchProvider('/me/redemptions'));
// }
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../core/offer_slider.dart';
import '../core/providers.dart';
import '../core/strings.dart';
import '../core/ui.dart';

class HomeScreen extends ConsumerWidget {
  const HomeScreen({super.key});
  @override
  Widget build(BuildContext context, WidgetRef ref) => Scaffold(
        appBar: AppBar(title: const Text('Maskhur', style: TextStyle(fontWeight: FontWeight.bold)), actions: [
          IconButton(tooltip: context.t('Notifications'), onPressed: () => context.push('/notifications'), icon: const Icon(Icons.notifications_outlined)),
        ]),
        body: Body(paths: const ['/me/wallet', '/me/redemptions', '/offers', '/banners'], children: [
          Fetch('/me/wallet', builder: (w) => Container(
                padding: const EdgeInsets.all(22),
                decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  Text(context.t('Available points'), style: const TextStyle(color: Colors.white70)),
                  Text(points(w['availablePoints'] as num?), style: const TextStyle(color: gold, fontSize: 46, fontWeight: FontWeight.bold)),
                  Row(children: [
                    for (final (label, key) in const [('Pending', 'pendingPoints'), ('Expiring', 'expiringPoints')])
                      Expanded(child: Text('${context.t(label)}: ${points(w[key] as num?)}', style: const TextStyle(color: Colors.white))),
                  ]),
                  const SizedBox(height: 16),
                  FilledButton.icon(style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep), onPressed: () => context.go('/card'), icon: const Icon(Icons.qr_code), label: Text(context.t('Show card'))),
                  TextButton.icon(style: TextButton.styleFrom(foregroundColor: Colors.white), onPressed: () => context.push('/tier'), icon: const Icon(Icons.workspace_premium_outlined), label: Text(context.t('My level'))),
                ]),
              )),
          const SizedBox(height: 14),
          // A failed redemption check must not take over the home screen.
          ref.watch(fetchProvider('/me/redemptions')).maybeWhen(
                orElse: () => const SizedBox.shrink(),
                data: (d) => Column(children: [
                  for (final r in rows(d).where((r) => r['status'] == 'Hold' && r['memberConfirmed'] != true && (parseUtc('${r['holdExpiresAt']}')?.isAfter(DateTime.now()) ?? false)))
                    Tile(icon: Icons.verified_user_outlined, title: context.t('A cashier is asking to use your points'), subtitle: '${points(r['points'] as num?)} ${context.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', onTap: () => _confirm(context, ref, r)),
                ]),
              ),
          // Banners are optional: if they fail to load, the rest of the screen still works.
          ref.watch(fetchProvider('/banners')).maybeWhen(
                orElse: () => const SizedBox.shrink(),
                data: (d) {
                  final list = rows(d);
                  if (list.isEmpty) return const SizedBox.shrink();
                  return SizedBox(
                    height: 120,
                    child: ListView(scrollDirection: Axis.horizontal, children: [
                      for (final b in list)
                        Container(
                          width: 280,
                          margin: const EdgeInsetsDirectional.only(end: 10),
                          clipBehavior: Clip.antiAlias,
                          decoration: BoxDecoration(borderRadius: BorderRadius.circular(16), color: deep),
                          child: Stack(fit: StackFit.expand, children: [
                            Image.network('${b['imageUrl']}', fit: BoxFit.cover, errorBuilder: (_, __, ___) => const SizedBox.shrink()),
                            Container(alignment: AlignmentDirectional.bottomStart, padding: const EdgeInsets.all(12), decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black54], begin: Alignment.topCenter, end: Alignment.bottomCenter)),
                                child: Text('${b['title']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold))),
                          ]),
                        ),
                    ]),
                  );
                },
              ),
          const SizedBox(height: 14),
          Text(context.t('Offers'), style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 10),
          Fetch('/offers', builder: (d) {
            final list = rows(d);
            if (list.isEmpty) return Padding(padding: const EdgeInsets.all(32), child: Center(child: Text(context.t('Nothing here yet'))));
            return OfferSlider(offers: list);
          }),
        ]),
      );

  Future<void> _confirm(BuildContext context, WidgetRef ref, Map<String, dynamic> r) => confirmRedemption(context, ref, r);
}

/// Asks the member to approve a cashier's "use my points" request. Used by the Home tile and by the pop-up that appears anywhere in the app.
Future<void> confirmRedemption(BuildContext context, WidgetRef ref, Map<String, dynamic> r) async {
  final yes = await showDialog<bool>(
    context: context,
    builder: (c) => AlertDialog(
      icon: const Icon(Icons.verified_user_outlined, size: 36),
      title: Text(c.t('A cashier is asking to use your points')),
      content: Text('${points(r['points'] as num?)} ${c.t('Points')} · KWD ${(r['discountAmount'] as num).toStringAsFixed(3)}', style: Theme.of(c).textTheme.titleMedium),
      actions: [
        TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
        FilledButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
      ],
    ),
  );
  if (yes != true) return;
  try {
    await ref.read(apiProvider).post('/me/redemptions/${r['id']}/confirm');
  } catch (e) {
    if (context.mounted) toast(context, e);
  }
  if (!context.mounted) return;
  ref.invalidate(fetchProvider('/me/redemptions'));
  ref.invalidate(fetchProvider('/me/wallet'));
}

/// A friendly pop-up for a new message from the programme.
Future<void> showNoteDialog(BuildContext context, WidgetRef ref, Map<String, dynamic> n) async {
  final title = '${n['title']}';
  final lower = title.toLowerCase();
  final IconData icon = lower.contains('refund') ? Icons.assignment_return_outlined : lower.contains('redeemed') ? Icons.redeem : lower.contains('earned') ? Icons.stars_rounded : lower.contains('level') || lower.contains('upgrade') ? Icons.workspace_premium : Icons.notifications_active;
  await showDialog<void>(
    context: context,
    builder: (c) => AlertDialog(
      icon: Icon(icon, size: 40, color: Theme.of(c).colorScheme.primary),
      title: Text(title, textAlign: TextAlign.center),
      content: Text('${n['body']}', textAlign: TextAlign.center),
      actionsAlignment: MainAxisAlignment.center,
      actions: [FilledButton(onPressed: () => Navigator.pop(c), child: Text(c.t('OK')))],
    ),
  );
  try {
    await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
  } catch (_) {}
  if (!context.mounted) return;
  ref.invalidate(fetchProvider('/me/wallet'));
  ref.invalidate(fetchProvider('/me/notifications'));
  ref.invalidate(fetchProvider('/me/redemptions'));
}