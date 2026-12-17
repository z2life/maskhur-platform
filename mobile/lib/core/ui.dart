// import 'package:flutter/material.dart';
// import 'package:flutter_riverpod/flutter_riverpod.dart';
// import 'providers.dart';
// import 'strings.dart';

// const deep = Color(0xFF082E28);
// const brand = Color(0xFF0E4F45);
// const gold = Color(0xFFC8A04A);
// const paper = Color(0xFFF7F5F0);

// ThemeData appTheme() {
//   final scheme = ColorScheme.fromSeed(seedColor: brand).copyWith(primary: brand, secondary: gold);
//   return ThemeData(
//     useMaterial3: true,
//     colorScheme: scheme,
//     scaffoldBackgroundColor: paper,
//     appBarTheme: const AppBarTheme(backgroundColor: paper, surfaceTintColor: Colors.transparent),
//     inputDecorationTheme: InputDecorationTheme(filled: true, fillColor: Colors.white, border: OutlineInputBorder(borderRadius: BorderRadius.circular(14))),
//     filledButtonTheme: FilledButtonThemeData(style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52), shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)))),
//   );
// }

// String day(dynamic iso) {
//   final d = parseUtc('$iso')?.toLocal();
//   return d == null ? '' : '${d.day.toString().padLeft(2, '0')}/${d.month.toString().padLeft(2, '0')}/${d.year}';
// }

// String points(num? v) => (v ?? 0).toString().replaceAllMapped(RegExp(r'\B(?=(\d{3})+(?!\d))'), (_) => ',');

// void toast(BuildContext c, Object message) => ScaffoldMessenger.of(c).showSnackBar(SnackBar(content: Text('$message')));

// class Tile extends StatelessWidget {
//   const Tile({super.key, required this.title, this.subtitle, this.icon, this.trailing, this.onTap});
//   final String title;
//   final String? subtitle;
//   final IconData? icon;
//   final Widget? trailing;
//   final VoidCallback? onTap;
//   @override
//   Widget build(BuildContext context) => Padding(
//         padding: const EdgeInsets.only(bottom: 10),
//         child: Material(
//           color: Colors.white,
//           borderRadius: BorderRadius.circular(16),
//           clipBehavior: Clip.antiAlias,
//           child: ListTile(
//             onTap: onTap,
//             contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
//             leading: icon == null ? null : CircleAvatar(backgroundColor: const Color(0xFFE3EFEB), child: Icon(icon, color: brand)),
//             title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
//             subtitle: subtitle == null ? null : Text(subtitle!),
//             trailing: trailing,
//           ),
//         ),
//       );
// }

// /// Loading, error with retry, and data states for one endpoint.
// class Fetch extends ConsumerWidget {
//   const Fetch(this.path, {super.key, required this.builder});
//   final String path;
//   final Widget Function(dynamic data) builder;
//   @override
//   Widget build(BuildContext context, WidgetRef ref) => ref.watch(fetchProvider(path)).when(
//         data: builder,
//         loading: () => const Padding(padding: EdgeInsets.all(32), child: Center(child: CircularProgressIndicator())),
//         error: (e, _) => Padding(
//           padding: const EdgeInsets.all(24),
//           child: Column(mainAxisSize: MainAxisSize.min, children: [
//             const Icon(Icons.cloud_off, size: 36, color: Colors.grey),
//             const SizedBox(height: 8),
//             Text('$e', textAlign: TextAlign.center),
//             TextButton(onPressed: () => ref.invalidate(fetchProvider(path)), child: Text(context.t('Try again'))),
//           ]),
//         ),
//       );
// }

// class ListOf extends StatelessWidget {
//   const ListOf(this.path, {super.key, required this.item});
//   final String path;
//   final Widget Function(Map<String, dynamic> row) item;
//   @override
//   Widget build(BuildContext context) => Fetch(path, builder: (data) {
//         final list = rows(data);
//         if (list.isEmpty) return Padding(padding: const EdgeInsets.all(32), child: Center(child: Text(context.t('Nothing here yet'))));
//         return Column(children: [for (final r in list) item(r)]);
//       });
// }

// /// Pull-to-refresh page body.
// class Body extends ConsumerWidget {
//   const Body({super.key, required this.children, this.paths = const []});
//   final List<Widget> children;
//   final List<String> paths;
//   @override
//   Widget build(BuildContext context, WidgetRef ref) => RefreshIndicator(
//         onRefresh: () async {
//           for (final p in paths) {
//             ref.invalidate(fetchProvider(p));
//           }
//         },
//         child: ListView(physics: const AlwaysScrollableScrollPhysics(), padding: const EdgeInsets.all(18), children: children),
//       );
// }

// /// Button that shows progress, blocks double taps and reports errors.
// class BusyButton extends StatefulWidget {
//   const BusyButton({super.key, required this.label, required this.onPressed});
//   final String label;
//   final Future<void> Function()? onPressed;
//   @override
//   State<BusyButton> createState() => _BusyButtonState();
// }

// class _BusyButtonState extends State<BusyButton> {
//   bool busy = false;
//   Future<void> run() async {
//     setState(() => busy = true);
//     try {
//       await widget.onPressed!();
//     } catch (e) {
//       if (mounted) toast(context, e);
//     } finally {
//       if (mounted) setState(() => busy = false);
//     }
//   }

//   @override
//   Widget build(BuildContext context) => FilledButton(
//         onPressed: busy || widget.onPressed == null ? null : run,
//         child: busy ? const SizedBox.square(dimension: 20, child: CircularProgressIndicator(strokeWidth: 2)) : Text(widget.label),
//       );
// }

// /// Server dates are UTC. If one arrives without a zone mark, treat it as UTC instead of the phone's own time.
// DateTime? parseUtc(String? v) {
//   if (v == null || v.isEmpty) return null;
//   final hasZone = v.endsWith('Z') || RegExp(r'[+-]\d\d:?\d\d$').hasMatch(v);
//   return DateTime.tryParse(hasZone ? v : '${v}Z');
// }

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'providers.dart';
import 'strings.dart';

const deep = Color(0xFF063A52);
const brand = Color(0xFF00AEEF); // Mobile 2000 cyan (CMYK 100/0/0/0)
const gold = Color(0xFF8FDFFF); // light cyan accent
const paper = Color(0xFFF2FAFD);

ThemeData appTheme() {
  final scheme = ColorScheme.fromSeed(seedColor: brand).copyWith(primary: brand, onPrimary: Colors.white, secondary: gold, onSecondary: deep);
  return ThemeData(
    useMaterial3: true,
    colorScheme: scheme,
    scaffoldBackgroundColor: paper,
    appBarTheme: const AppBarTheme(backgroundColor: paper, surfaceTintColor: Colors.transparent),
    inputDecorationTheme: InputDecorationTheme(filled: true, fillColor: Colors.white, border: OutlineInputBorder(borderRadius: BorderRadius.circular(14))),
    filledButtonTheme: FilledButtonThemeData(style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52), shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)))),
  );
}

String day(dynamic iso) {
  final d = parseUtc('$iso')?.toLocal();
  return d == null ? '' : '${d.day.toString().padLeft(2, '0')}/${d.month.toString().padLeft(2, '0')}/${d.year}';
}

String points(num? v) => (v ?? 0).toString().replaceAllMapped(RegExp(r'\B(?=(\d{3})+(?!\d))'), (_) => ',');

void toast(BuildContext c, Object message) => ScaffoldMessenger.of(c).showSnackBar(SnackBar(content: Text('$message')));

class Tile extends StatelessWidget {
  const Tile({super.key, required this.title, this.subtitle, this.icon, this.trailing, this.onTap});
  final String title;
  final String? subtitle;
  final IconData? icon;
  final Widget? trailing;
  final VoidCallback? onTap;
  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(bottom: 10),
        child: Material(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16),
          clipBehavior: Clip.antiAlias,
          child: ListTile(
            onTap: onTap,
            contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
            leading: icon == null ? null : CircleAvatar(backgroundColor: const Color(0xFFDDF3FC), child: Icon(icon, color: brand)),
            title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
            subtitle: subtitle == null ? null : Text(subtitle!),
            trailing: trailing,
          ),
        ),
      );
}

/// Loading, error with retry, and data states for one endpoint.
class Fetch extends ConsumerWidget {
  const Fetch(this.path, {super.key, required this.builder});
  final String path;
  final Widget Function(dynamic data) builder;
  @override
  Widget build(BuildContext context, WidgetRef ref) => ref.watch(fetchProvider(path)).when(
        data: builder,
        loading: () => const Padding(padding: EdgeInsets.all(32), child: Center(child: CircularProgressIndicator())),
        error: (e, _) => Padding(
          padding: const EdgeInsets.all(24),
          child: Column(mainAxisSize: MainAxisSize.min, children: [
            const Icon(Icons.cloud_off, size: 36, color: Colors.grey),
            const SizedBox(height: 8),
            Text('$e', textAlign: TextAlign.center),
            TextButton(onPressed: () => ref.invalidate(fetchProvider(path)), child: Text(context.t('Try again'))),
          ]),
        ),
      );
}

class ListOf extends StatelessWidget {
  const ListOf(this.path, {super.key, required this.item});
  final String path;
  final Widget Function(Map<String, dynamic> row) item;
  @override
  Widget build(BuildContext context) => Fetch(path, builder: (data) {
        final list = rows(data);
        if (list.isEmpty) return Padding(padding: const EdgeInsets.all(32), child: Center(child: Text(context.t('Nothing here yet'))));
        return Column(children: [for (final r in list) item(r)]);
      });
}

/// Pull-to-refresh page body.
class Body extends ConsumerWidget {
  const Body({super.key, required this.children, this.paths = const []});
  final List<Widget> children;
  final List<String> paths;
  @override
  Widget build(BuildContext context, WidgetRef ref) => RefreshIndicator(
        onRefresh: () async {
          for (final p in paths) {
            ref.invalidate(fetchProvider(p));
          }
        },
        child: ListView(physics: const AlwaysScrollableScrollPhysics(), padding: const EdgeInsets.all(18), children: children),
      );
}

/// Button that shows progress, blocks double taps and reports errors.
class BusyButton extends StatefulWidget {
  const BusyButton({super.key, required this.label, required this.onPressed});
  final String label;
  final Future<void> Function()? onPressed;
  @override
  State<BusyButton> createState() => _BusyButtonState();
}

class _BusyButtonState extends State<BusyButton> {
  bool busy = false;
  Future<void> run() async {
    setState(() => busy = true);
    try {
      await widget.onPressed!();
    } catch (e) {
      if (mounted) toast(context, e);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => FilledButton(
        onPressed: busy || widget.onPressed == null ? null : run,
        child: busy ? const SizedBox.square(dimension: 20, child: CircularProgressIndicator(strokeWidth: 2)) : Text(widget.label),
      );
}

/// Server dates are UTC. If one arrives without a zone mark, treat it as UTC instead of the phone's own time.
DateTime? parseUtc(String? v) {
  if (v == null || v.isEmpty) return null;
  final hasZone = v.endsWith('Z') || RegExp(r'[+-]\d\d:?\d\d$').hasMatch(v);
  return DateTime.tryParse(hasZone ? v : '${v}Z');
}