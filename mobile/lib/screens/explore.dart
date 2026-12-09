import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:url_launcher/url_launcher.dart';
import '../core/providers.dart';
import '../core/strings.dart';
import '../core/ui.dart';

class ExploreScreen extends StatefulWidget {
  const ExploreScreen({super.key});
  @override
  State<ExploreScreen> createState() => _ExploreScreenState();
}

class _ExploreScreenState extends State<ExploreScreen> {
  String query = '';
  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('Businesses'))),
        body: Body(paths: const ['/businesses?pageSize=100'], children: [
          TextField(onChanged: (v) => setState(() => query = v.toLowerCase()), decoration: InputDecoration(prefixIcon: const Icon(Icons.search), hintText: context.t('Search'))),
          const SizedBox(height: 14),
          Fetch('/businesses?pageSize=100', builder: (d) => Column(children: [
                for (final b in rows(d).where((b) => '${b['nameEn']} ${b['nameAr']} ${b['category']}'.toLowerCase().contains(query)))
                  Tile(icon: Icons.storefront_outlined, title: '${context.isArabic ? b['nameAr'] : b['nameEn']}', subtitle: '${b['category']}', onTap: () => context.push('/business', extra: b)),
              ])),
        ]),
      );
}

class BusinessScreen extends StatelessWidget {
  const BusinessScreen(this.business, {super.key});
  final Map<String, dynamic> business;

  Future<void> open(BuildContext context, Uri uri) async {
    if (!await launchUrl(uri, mode: LaunchMode.externalApplication) && context.mounted) toast(context, uri);
  }

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text('${context.isArabic ? business['nameAr'] : business['nameEn']}')),
        body: Body(paths: ['/businesses/${business['id']}/branches'], children: [
          Text('${business['category']}', style: const TextStyle(color: brand, fontWeight: FontWeight.bold)),
          if (business['description'] != null) Padding(padding: const EdgeInsets.only(top: 8), child: Text('${business['description']}')),
          const SizedBox(height: 20),
          Text(context.t('Branches'), style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 10),
          ListOf('/businesses/${business['id']}/branches', item: (b) => Tile(
                title: '${b['name']}',
                subtitle: '${b['address']}, ${b['city']}',
                trailing: Row(mainAxisSize: MainAxisSize.min, children: [
                  if (b['phone'] != null) IconButton(tooltip: context.t('Call'), icon: const Icon(Icons.call), onPressed: () => open(context, Uri(scheme: 'tel', path: '${b['phone']}'))),
                  if (b['latitude'] != null && b['longitude'] != null) IconButton(tooltip: context.t('Map'), icon: const Icon(Icons.map_outlined), onPressed: () => open(context, Uri.https('www.google.com', '/maps', {'q': '${b['latitude']},${b['longitude']}'}))),
                ]),
              )),
        ]),
      );
}

class OfferScreen extends StatelessWidget {
  const OfferScreen(this.offer, {super.key});
  final Map<String, dynamic> offer;
  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(title: Text(context.t('Offers'))),
        body: Body(children: [
          if (offer['imageUrl'] != null) ClipRRect(borderRadius: BorderRadius.circular(18), child: Image.network('${offer['imageUrl']}', errorBuilder: (_, __, ___) => const SizedBox.shrink())),
          const SizedBox(height: 14),
          Text('${offer['title']}', style: Theme.of(context).textTheme.headlineSmall),
          Text('${context.t('Valid until')} ${day(offer['endsAt'])}', style: const TextStyle(color: brand)),
          const SizedBox(height: 14),
          Text('${offer['description'] ?? ''}'),
          const SizedBox(height: 14),
          Text('${offer['terms'] ?? ''}', style: const TextStyle(color: Colors.grey)),
        ]),
      );
}
