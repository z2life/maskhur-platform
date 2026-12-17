// import 'package:flutter/material.dart';
// import 'package:flutter_riverpod/flutter_riverpod.dart';
// import '../core/api.dart';
// import '../core/providers.dart';
// import '../core/strings.dart';
// import '../core/ui.dart';

// /// Phone -> OTP -> (new members) profile.
// class AuthScreen extends ConsumerStatefulWidget {
//   const AuthScreen({super.key});
//   @override
//   ConsumerState<AuthScreen> createState() => _AuthScreenState();
// }

// class _AuthScreenState extends ConsumerState<AuthScreen> {
//   final phone = TextEditingController(text: '+965 ');
//   final code = TextEditingController();
//   final name = TextEditingController();
//   final email = TextEditingController();
//   int step = 0;
//   String? registration;
//   bool terms = false, marketing = false;

//   @override
//   void dispose() {
//     for (final c in [phone, code, name, email]) {
//       c.dispose();
//     }
//     super.dispose();
//   }

//   Future<void> send([String path = '/auth/otp/request']) async {
//     await ref.read(apiProvider).post(path, {'phoneNumber': phone.text.trim(), 'purpose': 'login'});
//     if (mounted) setState(() => step = 1);
//   }

//   Future<void> verify() async {
//     final r = Map<String, dynamic>.from(await ref.read(apiProvider).post('/auth/otp/verify', {'phoneNumber': phone.text.trim(), 'code': code.text.trim()}) as Map);
//     if (r['isNewMember'] == true) {
//       if (mounted) setState(() { registration = r['registrationToken'] as String?; step = 2; });
//     } else {
//       await ref.read(sessionProvider).save(r);
//     }
//   }

//   /// Lets the address be changed without building a new APK (for example when the PC's IP changes).
//   Future<void> _editServer() async {
//     final session = ref.read(sessionProvider);
//     final ctrl = TextEditingController(text: session.serverUrl.replaceAll('/api/v1', ''));
//     final saved = await showDialog<String>(
//       context: context,
//       builder: (ctx) => AlertDialog(
//         title: Text(ctx.t('Server address')),
//         content: Column(mainAxisSize: MainAxisSize.min, children: [
//           TextField(controller: ctrl, autofocus: true, keyboardType: TextInputType.url, textDirection: TextDirection.ltr, decoration: const InputDecoration(hintText: '192.168.8.107:5001')),
//           const SizedBox(height: 8),
//           Text(ctx.t('Example: 192.168.8.107:5001 or https://api.yourdomain.com'), style: const TextStyle(fontSize: 12, color: Colors.black54)),
//         ]),
//         actions: [
//           TextButton(onPressed: () => Navigator.pop(ctx), child: Text(ctx.t('Cancel'))),
//           TextButton(onPressed: () => Navigator.pop(ctx, '__default__'), child: Text(ctx.t('Reset'))),
//           FilledButton(onPressed: () => Navigator.pop(ctx, ctrl.text), child: Text(ctx.t('Save'))),
//         ],
//       ),
//     );
//     ctrl.dispose();
//     if (saved == null || !mounted) return;
//     final url = saved == '__default__' ? apiUrl : normalizeServer(saved);
//     if (url == null) {
//       toast(context, context.t('Enter a valid address'));
//       return;
//     }
//     await session.setServer(url);
//     if (mounted) toast(context, '${context.t('Server')}: $url');
//   }

//   Future<void> register() async {
//     if (name.text.trim().isEmpty) throw Exception(context.t('Full name'));
//     final r = await ref.read(apiProvider).post('/members/register', {
//       'registrationToken': registration,
//       'fullName': name.text.trim(),
//       'email': email.text.trim().isEmpty ? null : email.text.trim(),
//       'acceptTerms': terms,
//       'acceptMarketing': marketing,
//     });
//     await ref.read(sessionProvider).save(Map<String, dynamic>.from((r as Map)['tokens'] as Map));
//   }

//   @override
//   Widget build(BuildContext context) {
//     final locale = ref.watch(localeProvider);
//     return Scaffold(
//       backgroundColor: deep,
//       body: SafeArea(
//         bottom: false,
//         child: Column(children: [
//           Row(children: [
//             IconButton(tooltip: context.t('Server address'), onPressed: _editServer, icon: const Icon(Icons.settings_ethernet, color: gold)),
//             const Spacer(),
//             TextButton(
//               onPressed: () => ref.read(localeProvider.notifier).state = Locale(locale.languageCode == 'en' ? 'ar' : 'en'),
//               child: Text(locale.languageCode == 'en' ? 'العربية' : 'English', style: const TextStyle(color: gold)),
//             ),
//           ]),
//           const CircleAvatar(radius: 38, backgroundColor: gold, child: Text('م', style: TextStyle(fontSize: 36, color: deep, fontWeight: FontWeight.bold))),
//           const SizedBox(height: 14),
//           const Text('Maskhur', style: TextStyle(color: Colors.white, fontSize: 32, fontWeight: FontWeight.bold)),
//           Text(context.t('One wallet. Thirteen businesses.'), style: const TextStyle(color: Colors.white70)),
//           const SizedBox(height: 28),
//           Expanded(
//             child: Container(
//               width: double.infinity,
//               decoration: const BoxDecoration(color: paper, borderRadius: BorderRadius.vertical(top: Radius.circular(28))),
//               child: ListView(padding: const EdgeInsets.all(24), children: [
//                 if (step == 0) ...[
//                   TextField(controller: phone, keyboardType: TextInputType.phone, textDirection: TextDirection.ltr, decoration: InputDecoration(labelText: context.t('Mobile number'))),
//                   const SizedBox(height: 16),
//                   BusyButton(key: const ValueKey('send'), label: context.t('Send code'), onPressed: send),
//                 ] else if (step == 1) ...[
//                   Text(phone.text, textDirection: TextDirection.ltr, textAlign: TextAlign.center),
//                   const SizedBox(height: 12),
//                   TextField(controller: code, keyboardType: TextInputType.number, maxLength: 6, textAlign: TextAlign.center, autofillHints: const [AutofillHints.oneTimeCode], style: const TextStyle(fontSize: 24, letterSpacing: 10), decoration: InputDecoration(labelText: context.t('Verification code'))),
//                   BusyButton(key: const ValueKey('verify'), label: context.t('Verify'), onPressed: verify),
//                   TextButton(onPressed: () => send('/auth/otp/resend').catchError((Object e) { if (context.mounted) toast(context, e); }), child: Text(context.t('Resend code'))),
//                   TextButton(onPressed: () => setState(() => step = 0), child: Text(context.t('Change number'))),
//                 ] else ...[
//                   Text(context.t('Create your profile'), style: Theme.of(context).textTheme.titleLarge),
//                   const SizedBox(height: 16),
//                   TextField(controller: name, decoration: InputDecoration(labelText: context.t('Full name'))),
//                   const SizedBox(height: 12),
//                   TextField(controller: email, keyboardType: TextInputType.emailAddress, decoration: InputDecoration(labelText: context.t('Email (optional)'))),
//                   CheckboxListTile(contentPadding: EdgeInsets.zero, value: terms, onChanged: (v) => setState(() => terms = v ?? false), title: Text(context.t('I accept the terms and privacy policy'))),
//                   CheckboxListTile(contentPadding: EdgeInsets.zero, value: marketing, onChanged: (v) => setState(() => marketing = v ?? false), title: Text(context.t('Send me offers and news'))),
//                   BusyButton(key: const ValueKey('join'), label: context.t('Join Maskhur'), onPressed: terms ? register : null),
//                 ],
//               ]),
//             ),
//           ),
//         ]),
//       ),
//     );
//   }
// }

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../core/api.dart';
import '../core/providers.dart';
import '../core/strings.dart';
import '../core/ui.dart';

/// Phone -> OTP -> (new members) profile.
class AuthScreen extends ConsumerStatefulWidget {
  const AuthScreen({super.key});
  @override
  ConsumerState<AuthScreen> createState() => _AuthScreenState();
}

class _AuthScreenState extends ConsumerState<AuthScreen> {
  final phone = TextEditingController(text: '+965 ');
  final code = TextEditingController();
  final name = TextEditingController();
  final email = TextEditingController();
  int step = 0;
  String? registration;
  bool terms = false, marketing = false;

  @override
  void dispose() {
    for (final c in [phone, code, name, email]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> send([String path = '/auth/otp/request']) async {
    await ref.read(apiProvider).post(path, {'phoneNumber': phone.text.trim(), 'purpose': 'login'});
    if (mounted) setState(() => step = 1);
  }

  Future<void> verify() async {
    final r = Map<String, dynamic>.from(await ref.read(apiProvider).post('/auth/otp/verify', {'phoneNumber': phone.text.trim(), 'code': code.text.trim()}) as Map);
    if (r['isNewMember'] == true) {
      if (mounted) setState(() { registration = r['registrationToken'] as String?; step = 2; });
    } else {
      await ref.read(sessionProvider).save(r);
    }
  }

  /// Lets the address be changed without building a new APK (for example when the PC's IP changes).
  Future<void> _editServer() async {
    final session = ref.read(sessionProvider);
    final ctrl = TextEditingController(text: session.serverUrl.replaceAll('/api/v1', ''));
    final saved = await showDialog<String>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(ctx.t('Server address')),
        content: Column(mainAxisSize: MainAxisSize.min, children: [
          TextField(controller: ctrl, autofocus: true, keyboardType: TextInputType.url, textDirection: TextDirection.ltr, decoration: const InputDecoration(hintText: '192.168.8.107:5001')),
          const SizedBox(height: 8),
          Text(ctx.t('Example: 192.168.8.107:5001 or https://api.yourdomain.com'), style: const TextStyle(fontSize: 12, color: Colors.black54)),
        ]),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: Text(ctx.t('Cancel'))),
          TextButton(onPressed: () => Navigator.pop(ctx, '__default__'), child: Text(ctx.t('Reset'))),
          FilledButton(onPressed: () => Navigator.pop(ctx, ctrl.text), child: Text(ctx.t('Save'))),
        ],
      ),
    );
    ctrl.dispose();
    if (saved == null || !mounted) return;
    final url = saved == '__default__' ? apiUrl : normalizeServer(saved);
    if (url == null) {
      toast(context, context.t('Enter a valid address'));
      return;
    }
    await session.setServer(url);
    if (mounted) toast(context, '${context.t('Server')}: $url');
  }

  Future<void> register() async {
    if (name.text.trim().isEmpty) throw Exception(context.t('Full name'));
    final r = await ref.read(apiProvider).post('/members/register', {
      'registrationToken': registration,
      'fullName': name.text.trim(),
      'email': email.text.trim().isEmpty ? null : email.text.trim(),
      'acceptTerms': terms,
      'acceptMarketing': marketing,
    });
    await ref.read(sessionProvider).save(Map<String, dynamic>.from((r as Map)['tokens'] as Map));
  }

  @override
  Widget build(BuildContext context) {
    final locale = ref.watch(localeProvider);
    return Scaffold(
      backgroundColor: deep,
      body: SafeArea(
        bottom: false,
        child: Column(children: [
          Row(children: [
            IconButton(tooltip: context.t('Server address'), onPressed: _editServer, icon: const Icon(Icons.settings_ethernet, color: gold)),
            const Spacer(),
            TextButton(
              onPressed: () => ref.read(localeProvider.notifier).state = Locale(locale.languageCode == 'en' ? 'ar' : 'en'),
              child: Text(locale.languageCode == 'en' ? 'العربية' : 'English', style: const TextStyle(color: gold)),
            ),
          ]),
          const CircleAvatar(radius: 38, backgroundColor: gold, child: Text('م', style: TextStyle(fontSize: 36, color: deep, fontWeight: FontWeight.bold))),
          const SizedBox(height: 14),
          const Text('Maskhur', style: TextStyle(color: Colors.white, fontSize: 32, fontWeight: FontWeight.bold)),
          Text(context.t('One wallet. Thirteen businesses.'), style: const TextStyle(color: Colors.white70)),
          const SizedBox(height: 28),
          Expanded(
            child: Container(
              width: double.infinity,
              decoration: const BoxDecoration(color: paper, borderRadius: BorderRadius.vertical(top: Radius.circular(28))),
              child: ListView(padding: const EdgeInsets.all(24), children: [
                if (step == 0) ...[
                  TextField(key: const ValueKey('phone'), controller: phone, keyboardType: TextInputType.phone, textDirection: TextDirection.ltr, decoration: InputDecoration(labelText: context.t('Mobile number'))),
                  const SizedBox(height: 16),
                  BusyButton(key: const ValueKey('send'), label: context.t('Send code'), onPressed: send),
                ] else if (step == 1) ...[
                  Text(phone.text, textDirection: TextDirection.ltr, textAlign: TextAlign.center),
                  const SizedBox(height: 12),
                  TextField(key: const ValueKey('code'), controller: code, keyboardType: TextInputType.number, maxLength: 6, textAlign: TextAlign.center, autofillHints: const [AutofillHints.oneTimeCode], style: const TextStyle(fontSize: 24, letterSpacing: 10), decoration: InputDecoration(labelText: context.t('Verification code'))),
                  BusyButton(key: const ValueKey('verify'), label: context.t('Verify'), onPressed: verify),
                  TextButton(onPressed: () => send('/auth/otp/resend').catchError((Object e) { if (context.mounted) toast(context, e); }), child: Text(context.t('Resend code'))),
                  TextButton(onPressed: () => setState(() => step = 0), child: Text(context.t('Change number'))),
                ] else ...[
                  Text(context.t('Create your profile'), style: Theme.of(context).textTheme.titleLarge),
                  const SizedBox(height: 16),
                  TextField(key: const ValueKey('name'), controller: name, autofocus: true, keyboardType: TextInputType.name, textCapitalization: TextCapitalization.words, textInputAction: TextInputAction.next, decoration: InputDecoration(labelText: context.t('Full name'))),
                  const SizedBox(height: 12),
                  TextField(key: const ValueKey('email'), controller: email, keyboardType: TextInputType.emailAddress, textInputAction: TextInputAction.done, decoration: InputDecoration(labelText: context.t('Email (optional)'))),
                  CheckboxListTile(contentPadding: EdgeInsets.zero, value: terms, onChanged: (v) => setState(() => terms = v ?? false), title: Text(context.t('I accept the terms and privacy policy'))),
                  CheckboxListTile(contentPadding: EdgeInsets.zero, value: marketing, onChanged: (v) => setState(() => marketing = v ?? false), title: Text(context.t('Send me offers and news'))),
                  BusyButton(key: const ValueKey('join'), label: context.t('Join Maskhur'), onPressed: terms ? register : null),
                ],
              ]),
            ),
          ),
        ]),
      ),
    );
  }
}