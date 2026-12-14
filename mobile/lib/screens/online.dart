import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../core/providers.dart';
import '../core/strings.dart';
import '../core/ui.dart';

/// Turn points into a one-time discount code for an online order.
class OnlineRedeemScreen extends ConsumerStatefulWidget {
  const OnlineRedeemScreen({super.key});
  @override
  ConsumerState<OnlineRedeemScreen> createState() => _OnlineRedeemState();
}

class _OnlineRedeemState extends ConsumerState<OnlineRedeemScreen> {
  final _points = TextEditingController();
  final _bill = TextEditingController();
  String? _shopId;
  bool _busy = false;
  Map<String, dynamic>? _result;

  @override
  void dispose() {
    _points.dispose();
    _bill.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final pts = int.tryParse(_points.text.trim());
    final bill = double.tryParse(_bill.text.trim().replaceAll(',', '.'));
    if (_shopId == null || pts == null || pts <= 0 || bill == null || bill <= 0) {
      toast(context, context.t('Enter the points and the order total.'));
      return;
    }
    setState(() => _busy = true);
    try {
      final key = 'app-${DateTime.now().microsecondsSinceEpoch}';
      final r = await ref.read(apiProvider).post('/me/redemptions/online', {'integrationId': _shopId, 'points': pts, 'billAmount': bill}, {'Idempotency-Key': key});
      if (!mounted) return;
      setState(() => _result = Map<String, dynamic>.from(r as Map));
      ref.invalidate(fetchProvider('/me/wallet'));
      ref.invalidate(fetchProvider('/me/redemptions'));
    } catch (e) {
      if (mounted) toast(context, e);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('Use points online'))),
        body: Body(paths: const ['/me/online-shops', '/me/wallet'], children: [
          if (_result != null) _codeCard(context, _result!) else _form(context),
        ]),
      );

  Widget _form(BuildContext context) => Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Fetch('/me/wallet', builder: (w) => Text('${context.t('Available points')}: ${points(w['availablePoints'] as num?)}', style: Theme.of(context).textTheme.titleMedium)),
        const SizedBox(height: 16),
        Fetch('/me/online-shops', builder: (d) {
          final shops = rows(d);
          if (shops.isEmpty) return Text(context.t('No online shops are available yet.'));
          _shopId ??= '${shops.first['integrationId']}';
          final ar = context.isArabic;
          return DropdownButtonFormField<String>(
            value: _shopId,
            decoration: InputDecoration(labelText: context.t('Online shop'), border: const OutlineInputBorder()),
            items: [
              for (final s in shops)
                DropdownMenuItem(value: '${s['integrationId']}', child: Text('${(ar ? s['businessNameAr'] : s['businessNameEn']) ?? s['businessNameEn']}')),
            ],
            onChanged: (v) => setState(() => _shopId = v),
          );
        }),
        const SizedBox(height: 12),
        TextField(controller: _points, keyboardType: TextInputType.number, decoration: InputDecoration(labelText: context.t('Points to use'), border: const OutlineInputBorder())),
        const SizedBox(height: 12),
        TextField(controller: _bill, keyboardType: const TextInputType.numberWithOptions(decimal: true), decoration: InputDecoration(labelText: context.t('Order total (KWD)'), border: const OutlineInputBorder())),
        const SizedBox(height: 18),
        SizedBox(
          width: double.infinity,
          child: FilledButton(onPressed: _busy ? null : _submit, child: Text(_busy ? '...' : context.t('Get my code'))),
        ),
      ]);

  Widget _codeCard(BuildContext context, Map<String, dynamic> r) {
    final code = '${r['discountCode']}';
    return Container(
      padding: const EdgeInsets.all(22),
      decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: const LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(context.t('Your discount code'), style: const TextStyle(color: Colors.white70)),
        const SizedBox(height: 6),
        SelectableText(code, style: const TextStyle(color: gold, fontSize: 34, fontWeight: FontWeight.bold, letterSpacing: 2)),
        const SizedBox(height: 6),
        Text('KWD ${(r['discountAmount'] as num).toStringAsFixed(3)} ${context.t('off your order')} · ${points(r['points'] as num?)} ${context.t('Points')}', style: const TextStyle(color: Colors.white)),
        const SizedBox(height: 14),
        Text(context.t('Enter this code at the online checkout. It works once and for 30 minutes.'), style: const TextStyle(color: Colors.white70)),
        const SizedBox(height: 6),
        Text(context.t('Your points are on hold until the order is paid. If you do not use the code, they come back to you.'), style: const TextStyle(color: Colors.white70)),
        const SizedBox(height: 16),
        FilledButton.icon(
          style: FilledButton.styleFrom(backgroundColor: gold, foregroundColor: deep),
          onPressed: () async {
            await Clipboard.setData(ClipboardData(text: code));
            if (context.mounted) toast(context, context.t('Code copied'));
          },
          icon: const Icon(Icons.copy),
          label: Text(context.t('Copy code')),
        ),
      ]),
    );
  }
}