import 'package:flutter/material.dart';
import '../core/strings.dart';
import '../core/ui.dart';

Color tierColor(dynamic hex, [Color fallback = deep]) {
  final h = '$hex'.replaceAll('#', '');
  final v = int.tryParse(h.length == 6 ? 'FF$h' : h, radix: 16);
  return v == null ? fallback : Color(v);
}

/// Card level, what it gives, and how far the member is from the next one. Levels move up automatically.
class TierScreen extends StatelessWidget {
  const TierScreen({super.key});
  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('My level'))),
        body: Body(paths: const ['/me/tier'], children: [
          Fetch('/me/tier', builder: (d) {
            final cur = Map<String, dynamic>.from(d['current'] as Map);
            final next = d['next'] == null ? null : Map<String, dynamic>.from(d['next'] as Map);
            final tiers = ((d['tiers'] as List?) ?? const []).map((e) => Map<String, dynamic>.from(e as Map)).toList();
            final history = ((d['history'] as List?) ?? const []).map((e) => Map<String, dynamic>.from(e as Map)).toList();
            final ar = context.isArabic;
            String name(Map<String, dynamic> t) => '${(ar ? t['nameAr'] : t['nameEn']) ?? t['nameEn']}';
            String? benefits(Map<String, dynamic> t) {
              final v = (ar ? t['benefitsAr'] : t['benefitsEn']) ?? t['benefitsEn'];
              return v == null || '$v'.trim().isEmpty ? null : '$v';
            }

            final pct = ((d['progressPercent'] as num?) ?? 0).toInt().clamp(0, 100);
            return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Container(
                padding: const EdgeInsets.all(22),
                decoration: BoxDecoration(borderRadius: BorderRadius.circular(24), gradient: LinearGradient(colors: [tierColor(cur['colorHex']), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  Text(context.t('Your card level'), style: const TextStyle(color: Colors.white70)),
                  Text(name(cur), style: const TextStyle(color: Colors.white, fontSize: 36, fontWeight: FontWeight.bold)),
                  const SizedBox(height: 6),
                  Text('×${cur['earnMultiplier']} ${context.t('points on every purchase')}', style: const TextStyle(color: gold)),
                  if (((cur['redeemBonusPercent'] as num?) ?? 0) > 0) Text('+${cur['redeemBonusPercent']}% ${context.t('more of the bill payable with points')}', style: const TextStyle(color: Colors.white)),
                  if (benefits(cur) != null) ...[const SizedBox(height: 10), Text(benefits(cur)!, style: const TextStyle(color: Colors.white))],
                ]),
              ),
              const SizedBox(height: 16),
              if (next != null) ...[
                Text('${context.t('Next level')}: ${name(next)}', style: Theme.of(context).textTheme.titleMedium),
                const SizedBox(height: 8),
                ClipRRect(borderRadius: BorderRadius.circular(8), child: LinearProgressIndicator(value: pct / 100, minHeight: 12, color: tierColor(next['colorHex']), backgroundColor: Colors.black12)),
                const SizedBox(height: 8),
                Text('$pct%  ·  KWD ${((d['spendRemaining'] as num?) ?? 0).toStringAsFixed(3)} ${context.t('to go')}  ·  ${d['transactionsRemaining'] ?? 0} ${context.t('purchases to go')}'),
                const SizedBox(height: 4),
                Text(context.t('You move up automatically when you reach the conditions.'), style: const TextStyle(color: Colors.black54)),
              ] else
                Text(context.t('You have reached the highest level.'), style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 22),
              Text(context.t('All levels'), style: Theme.of(context).textTheme.titleLarge),
              const SizedBox(height: 10),
              for (final t in tiers)
                Container(
                  margin: const EdgeInsets.only(bottom: 10),
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(16), border: Border(left: BorderSide(color: tierColor(t['colorHex']), width: 6))),
                  child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Text('${name(t)}${t['code'] == cur['code'] ? '  ✓' : ''}', style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16)),
                    Text('×${t['earnMultiplier']} ${context.t('points')}'
                        '${((t['redeemBonusPercent'] as num?) ?? 0) > 0 ? '  ·  +${t['redeemBonusPercent']}% ${context.t('redeem limit')}' : ''}'
                        '${((t['upgradeBonusPoints'] as num?) ?? 0) > 0 ? '  ·  ${points(t['upgradeBonusPoints'] as num?)} ${context.t('bonus points')}' : ''}'),
                    if (((t['rank'] as num?) ?? 1) > 1)
                      Text('${context.t('Needs')} KWD ${points(t['minQualifyingSpend'] as num?)} · ${t['minTransactions']} ${context.t('purchases')}', style: const TextStyle(color: Colors.black54)),
                    if (benefits(t) != null) Padding(padding: const EdgeInsets.only(top: 4), child: Text(benefits(t)!)),
                  ]),
                ),
              if (history.isNotEmpty) ...[
                const SizedBox(height: 12),
                Text(context.t('Level history'), style: Theme.of(context).textTheme.titleLarge),
                const SizedBox(height: 8),
                for (final h in history) Tile(icon: Icons.trending_up, title: '${h['fromTier'] ?? ''} → ${h['toTier']}', subtitle: day(h['createdAt'])),
              ],
            ]);
          }),
        ]),
      );
}
