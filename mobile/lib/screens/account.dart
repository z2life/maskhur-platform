import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../core/providers.dart';
import '../core/strings.dart';
import '../core/ui.dart';

class HistoryScreen extends StatefulWidget {
  const HistoryScreen({super.key});
  @override
  State<HistoryScreen> createState() => _HistoryScreenState();
}

class _HistoryScreenState extends State<HistoryScreen> {
  int page = 1;
  @override
  Widget build(BuildContext context) {
    final path = '/me/transactions?page=$page&pageSize=20';
    return Scaffold(
      appBar: AppBar(title: Text(context.t('History'))),
      body: Body(paths: [path], children: [
        Fetch(path, builder: (d) => Column(children: [
              if (rows(d).isEmpty) Text(context.t('Nothing here yet')),
              for (final e in rows(d))
                Tile(
                  icon: (e['points'] as num) < 0 ? Icons.north_east : Icons.south_west,
                  title: '${e['description'] ?? e['entryType']}',
                  subtitle: '${e['entryType']} · ${day(e['createdAt'])}',
                  trailing: Text('${(e['points'] as num) > 0 ? '+' : ''}${points(e['points'] as num)}', textDirection: TextDirection.ltr, style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: (e['points'] as num) < 0 ? Colors.red.shade700 : brand)),
                ),
              if (((d as Map)['totalPages'] as num? ?? 1) > 1)
                Row(mainAxisAlignment: MainAxisAlignment.center, children: [
                  IconButton(onPressed: page > 1 ? () => setState(() => page--) : null, icon: const Icon(Icons.chevron_left)),
                  Text('$page / ${d['totalPages']}'),
                  IconButton(onPressed: page < (d['totalPages'] as num) ? () => setState(() => page++) : null, icon: const Icon(Icons.chevron_right)),
                ]),
            ])),
      ]),
    );
  }
}

class NotificationsScreen extends ConsumerWidget {
  const NotificationsScreen({super.key});
  @override
  Widget build(BuildContext context, WidgetRef ref) => Scaffold(
        appBar: AppBar(title: Text(context.t('Notifications')), actions: [
          IconButton(
            tooltip: context.t('Mark all as read'),
            icon: const Icon(Icons.done_all),
            onPressed: () async {
              try {
                await ref.read(apiProvider).post('/me/notifications/read-all');
                if (context.mounted) ref.invalidate(fetchProvider('/me/notifications'));
              } catch (e) {
                if (context.mounted) toast(context, e);
              }
            },
          ),
        ]),
        body: Body(paths: const ['/me/notifications'], children: [
          ListOf('/me/notifications', item: (n) => Tile(
                icon: n['isRead'] == true ? Icons.notifications_none : Icons.notifications_active,
                title: '${n['title']}',
                subtitle: '${n['body']}\n${day(n['createdAt'])}',
                onTap: n['isRead'] == true ? null : () async {
                  try {
                    await ref.read(apiProvider).patch('/me/notifications/${n['id']}/read');
                    if (context.mounted) ref.invalidate(fetchProvider('/me/notifications'));
                  } catch (e) {
                    if (context.mounted) toast(context, e);
                  }
                },
              )),
        ]),
      );
}

class ProfileScreen extends ConsumerStatefulWidget {
  const ProfileScreen({super.key});
  @override
  ConsumerState<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends ConsumerState<ProfileScreen> {
  final name = TextEditingController();
  final email = TextEditingController();
  bool filled = false;
  DateTime? birthday;

  @override
  void dispose() {
    name.dispose();
    email.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final api = ref.read(apiProvider);
    final locale = ref.watch(localeProvider);
    return Scaffold(
      appBar: AppBar(title: Text(context.t('Profile'))),
      body: Body(paths: const ['/me', '/me/consents'], children: [
        Fetch('/me', builder: (m) {
          if (!filled) {
            name.text = '${m['fullName'] ?? ''}';
            email.text = '${m['email'] ?? ''}';
            birthday = DateTime.tryParse('${m['dateOfBirth'] ?? ''}');
            filled = true;
          }
          return Column(children: [
            Text('${m['phoneNumber']}', textDirection: TextDirection.ltr),
            const SizedBox(height: 12),
            TextField(controller: name, decoration: InputDecoration(labelText: context.t('Full name'))),
            const SizedBox(height: 12),
            TextField(controller: email, decoration: InputDecoration(labelText: context.t('Email (optional)'))),
            const SizedBox(height: 12),
            Tile(
              icon: Icons.cake_outlined,
              title: context.t('Birthday'),
              subtitle: birthday == null ? null : day(birthday!.toIso8601String()),
              onTap: () async {
                final picked = await showDatePicker(context: context, initialDate: birthday ?? DateTime(2000), firstDate: DateTime(1900), lastDate: DateTime.now());
                if (picked != null && mounted) setState(() => birthday = picked);
              },
            ),
            BusyButton(label: context.t('Save'), onPressed: () async {
              await api.patch('/me', {
                'fullName': name.text.trim(),
                'email': email.text.trim(),
                if (birthday != null) 'dateOfBirth': birthday!.toIso8601String().substring(0, 10),
              });
              if (context.mounted) toast(context, context.t('Saved'));
            }),
          ]);
        }),
        const SizedBox(height: 18),
        Fetch('/me/consents', builder: (d) {
          // The API returns newest first.
          final latest = rows(d).where((c) => c['consentType'] == 'marketing');
          return SwitchListTile(
            title: Text(context.t('Marketing messages')),
            value: latest.isNotEmpty && latest.first['isGranted'] == true,
            onChanged: (v) async {
              try {
                await api.post('/me/consents', {'consentType': 'marketing', 'isGranted': v, 'version': '1.0'});
                if (context.mounted) ref.invalidate(fetchProvider('/me/consents'));
              } catch (e) {
                if (context.mounted) toast(context, e);
              }
            },
          );
        }),
        SwitchListTile(title: Text(context.t('Language')), subtitle: Text(locale.languageCode == 'ar' ? 'العربية' : 'English'), value: locale.languageCode == 'ar', onChanged: (v) => ref.read(localeProvider.notifier).state = Locale(v ? 'ar' : 'en')),
        const SizedBox(height: 10),
        Tile(icon: Icons.help_outline, title: context.t('Help and support'), onTap: () => context.push('/support')),
        Tile(icon: Icons.logout, title: context.t('Sign out'), onTap: () async {
          final session = ref.read(sessionProvider);
          try {
            await api.post('/auth/logout', {'refreshToken': session.refresh});
          } catch (_) {
            // Sign out locally even if the server cannot be reached.
          }
          await session.clear();
        }),
        TextButton(
          onPressed: () async {
            final yes = await showDialog<bool>(context: context, builder: (c) => AlertDialog(title: Text('${c.t('Delete my account')}?'), actions: [
              TextButton(onPressed: () => Navigator.pop(c, false), child: Text(c.t('Cancel'))),
              TextButton(onPressed: () => Navigator.pop(c, true), child: Text(c.t('Confirm'))),
            ]));
            if (yes != true) return;
            try {
              await api.post('/me/account-deletion-requests', {'reason': null});
              if (context.mounted) toast(context, context.t('Deletion request sent'));
            } catch (e) {
              if (context.mounted) toast(context, e);
            }
          },
          child: Text(context.t('Delete my account'), style: const TextStyle(color: Colors.red)),
        ),
      ]),
    );
  }
}

class SupportScreen extends ConsumerStatefulWidget {
  const SupportScreen({super.key});
  @override
  ConsumerState<SupportScreen> createState() => _SupportScreenState();
}

class _SupportScreenState extends ConsumerState<SupportScreen> {
  final subject = TextEditingController();
  final body = TextEditingController();
  @override
  void dispose() {
    subject.dispose();
    body.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('Help and support'))),
        body: Body(paths: const ['/support/tickets'], children: [
          Text(context.t('FAQ'), style: Theme.of(context).textTheme.titleLarge),
          for (final (q, a) in const [
            ('When can I use my points?', 'Pending points become available after the return window or your stay.'),
            ('What happens on a refund?', 'Earned points are reversed and used points are returned proportionally.'),
          ])
            ExpansionTile(title: Text(context.t(q)), children: [Padding(padding: const EdgeInsets.all(14), child: Text(context.t(a)))]),
          const SizedBox(height: 18),
          Text(context.t('New ticket'), style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 10),
          TextField(controller: subject, decoration: InputDecoration(labelText: context.t('Subject'))),
          const SizedBox(height: 10),
          TextField(controller: body, maxLines: 3, decoration: InputDecoration(labelText: context.t('Message'))),
          const SizedBox(height: 10),
          BusyButton(label: context.t('Send'), onPressed: () async {
            if (subject.text.trim().isEmpty || body.text.trim().isEmpty) return;
            await ref.read(apiProvider).post('/support/tickets', {'subject': subject.text.trim(), 'category': 'General', 'body': body.text.trim()});
            if (!mounted) return;
            subject.clear();
            body.clear();
            ref.invalidate(fetchProvider('/support/tickets'));
          }),
          const SizedBox(height: 18),
          ListOf('/support/tickets', item: (k) => Tile(icon: Icons.confirmation_number_outlined, title: '${k['subject']}', subtitle: '${k['status']} · ${day(k['createdAt'])}', onTap: () => context.push('/ticket', extra: k))),
        ]),
      );
}

class TicketScreen extends ConsumerStatefulWidget {
  const TicketScreen(this.ticket, {super.key});
  final Map<String, dynamic> ticket;
  @override
  ConsumerState<TicketScreen> createState() => _TicketScreenState();
}

class _TicketScreenState extends ConsumerState<TicketScreen> {
  final reply = TextEditingController();
  @override
  void dispose() {
    reply.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final path = '/support/tickets/${widget.ticket['id']}';
    return Scaffold(
      appBar: AppBar(title: Text('${widget.ticket['subject']}')),
      body: Body(paths: [path], children: [
        Fetch(path, builder: (d) => Column(children: [
              for (final m in rows((d as Map)['messages'])) Tile(title: '${m['body']}', subtitle: '${m['senderType']} · ${day(m['createdAt'])}'),
            ])),
        TextField(controller: reply, maxLines: 3, decoration: InputDecoration(labelText: context.t('Message'))),
        const SizedBox(height: 10),
        BusyButton(label: context.t('Send'), onPressed: () async {
          if (reply.text.trim().isEmpty) return;
          await ref.read(apiProvider).post('$path/messages', {'body': reply.text.trim()});
          if (!mounted) return;
          reply.clear();
          ref.invalidate(fetchProvider(path));
        }),
      ]),
    );
  }
}
