// import 'dart:async';
// import 'package:barcode_widget/barcode_widget.dart';
// import 'package:flutter/material.dart';
// import 'package:flutter_riverpod/flutter_riverpod.dart';
// import 'package:go_router/go_router.dart';
// import 'package:qr_flutter/qr_flutter.dart';
// import '../core/providers.dart';
// import '../core/strings.dart';
// import '../core/ui.dart';
// import 'tier.dart';

// /// Digital membership card. The QR holds a short-lived token that is renewed when it expires.
// class CardScreen extends ConsumerStatefulWidget {
//   const CardScreen({super.key});
//   @override
//   ConsumerState<CardScreen> createState() => _CardScreenState();
// }

// class _CardScreenState extends ConsumerState<CardScreen> {
//   Timer? timer;
//   String? token, error;
//   DateTime? expires;
//   bool loading = false;
//   int left = 0;

//   @override
//   void initState() {
//     super.initState();
//     renew();
//     timer = Timer.periodic(const Duration(seconds: 1), (_) {
//       if (expires == null) return;
//       final s = expires!.difference(DateTime.now()).inSeconds;
//       setState(() => left = s < 0 ? 0 : s);
//       if (s <= 0) renew();
//     });
//   }

//   @override
//   void dispose() {
//     timer?.cancel();
//     super.dispose();
//   }

//   Future<void> renew() async {
//     if (loading) return;
//     loading = true;
//     expires = null;
//     try {
//       final r = await ref.read(apiProvider).post('/me/card-token') as Map;
//       if (!mounted) return;
//       setState(() {
//         token = r['token'] as String;
//         expires = DateTime.parse(r['expiresAt'] as String);
//         left = expires!.difference(DateTime.now()).inSeconds;
//         error = null;
//       });
//     } catch (e) {
//       // Never leave an expired code on screen.
//       if (mounted) setState(() { token = null; error = '$e'; });
//     } finally {
//       loading = false;
//     }
//   }

//   @override
//   Widget build(BuildContext context) => Scaffold(
//         appBar: AppBar(title: Text(context.t('Card'))),
//         body: Body(paths: const ['/me/card'], children: [
//           Fetch('/me/card', builder: (c) => _shell(c, context)),
//         ]),
//       );

//   // The card is drawn in the member's level colour; the barcode is the customer number the POS scans.
//   Widget _shell(dynamic c, BuildContext context) => Container(
//             padding: const EdgeInsets.all(22),
//             decoration: BoxDecoration(gradient: LinearGradient(colors: [tierColor(c['tierColor']), deep], begin: Alignment.topLeft, end: Alignment.bottomRight), borderRadius: BorderRadius.circular(24)),
//             child: Column(children: [
//               Column(children: [
//                     if ('${c['tierName'] ?? ''}'.isNotEmpty)
//                       ActionChip(
//                         backgroundColor: Colors.white24,
//                         side: BorderSide.none,
//                         label: Text('${context.isArabic && '${c['tierNameAr'] ?? ''}'.isNotEmpty ? c['tierNameAr'] : c['tierName']}  ·  ×${c['earnMultiplier']}', style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold)),
//                         onPressed: () => context.push('/tier'),
//                       ),
//                     Text('${c['fullName']}', style: const TextStyle(color: Colors.white, fontSize: 20, fontWeight: FontWeight.bold)),
//                     Text('${c['membershipNumber']}', style: const TextStyle(color: gold)),
//                     const SizedBox(height: 14),
//                     Container(color: Colors.white, padding: const EdgeInsets.all(12), child: BarcodeWidget(barcode: Barcode.code128(), data: '${c['barcodeValue']}', height: 70, drawText: false)),
//                   ]),
//               const SizedBox(height: 18),
//               Container(
//                 padding: const EdgeInsets.all(14),
//                 decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(16)),
//                 child: SizedBox.square(
//                   dimension: 210,
//                   child: token != null
//                       ? QrImageView(data: token!, padding: EdgeInsets.zero)
//                       : Center(child: error == null ? const CircularProgressIndicator() : TextButton(onPressed: renew, child: Text('$error\n${context.t('Try again')}', textAlign: TextAlign.center))),
//                 ),
//               ),
//               const SizedBox(height: 12),
//               if (token != null) Text('${context.t('Code refreshes in')} $left ${context.t('seconds')}', style: const TextStyle(color: Colors.white70)),
//             ]),
//           );
// }

import 'package:barcode_widget/barcode_widget.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../core/strings.dart';
import '../core/ui.dart';
import 'tier.dart';

/// Digital membership card. Shows the customer number as a barcode that the POS scans (no QR code).
class CardScreen extends StatelessWidget {
  const CardScreen({super.key});

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('Card'))),
        body: Body(paths: const ['/me/card'], children: [
          Fetch('/me/card', builder: (c) => _card(c, context)),
        ]),
      );

  // The card is drawn in the member's level colour; the barcode is the customer number the POS scans.
  Widget _card(dynamic c, BuildContext context) => Container(
        padding: const EdgeInsets.all(22),
        decoration: BoxDecoration(
          gradient: LinearGradient(colors: [tierColor(c['tierColor'], brand), deep], begin: Alignment.topLeft, end: Alignment.bottomRight),
          borderRadius: BorderRadius.circular(24),
        ),
        child: Column(children: [
          if ('${c['tierName'] ?? ''}'.isNotEmpty)
            ActionChip(
              backgroundColor: Colors.white24,
              side: BorderSide.none,
              label: Text('${context.isArabic && '${c['tierNameAr'] ?? ''}'.isNotEmpty ? c['tierNameAr'] : c['tierName']}  ·  ×${c['earnMultiplier']}',
                  style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold)),
              onPressed: () => context.push('/tier'),
            ),
          const SizedBox(height: 6),
          Text('${c['fullName']}', style: const TextStyle(color: Colors.white, fontSize: 22, fontWeight: FontWeight.bold)),
          const SizedBox(height: 2),
          Text('${c['membershipNumber']}', style: const TextStyle(color: gold, fontSize: 16, letterSpacing: 1)),
          const SizedBox(height: 22),
          Container(
            width: double.infinity,
            decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(16)),
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 22),
            child: Column(children: [
              BarcodeWidget(barcode: Barcode.code128(), data: '${c['barcodeValue']}', height: 110, drawText: false),
              const SizedBox(height: 8),
              Text('${c['barcodeValue']}', textDirection: TextDirection.ltr, style: const TextStyle(color: Colors.black87, letterSpacing: 2, fontSize: 14)),
            ]),
          ),
          const SizedBox(height: 14),
          Text(context.t('Show this barcode to the cashier'), textAlign: TextAlign.center, style: const TextStyle(color: Colors.white70)),
        ]),
      );
}