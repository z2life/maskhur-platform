import 'dart:async';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'strings.dart';
import 'ui.dart';

/// Offer pictures that slide by themselves from right to left, again and again.
/// Touching the pictures pauses the sliding; tapping a picture opens the offer.
class OfferSlider extends StatefulWidget {
  const OfferSlider({super.key, required this.offers});
  final List<Map<String, dynamic>> offers;
  @override
  State<OfferSlider> createState() => _OfferSliderState();
}

class _OfferSliderState extends State<OfferSlider> {
  late final PageController _controller;
  Timer? _timer;
  bool _touching = false;
  int _page = 0;

  int get _n => widget.offers.length;

  @override
  void initState() {
    super.initState();
    _page = _n * 1000; // start in the middle so it can go both ways without ending
    _controller = PageController(viewportFraction: 0.9, initialPage: _page);
    _timer = Timer.periodic(const Duration(seconds: 3), (_) {
      if (!mounted || _touching || _n < 2 || !_controller.hasClients) return;
      _controller.nextPage(duration: const Duration(milliseconds: 650), curve: Curves.easeInOutCubic);
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final textDir = Directionality.of(context);
    final n = _n;
    if (n == 0) return const SizedBox.shrink();
    // Always slide from right to left, in English and in Arabic.
    return Directionality(
      textDirection: TextDirection.ltr,
      child: Column(children: [
        SizedBox(
          height: 190,
          child: Listener(
            onPointerDown: (_) => _touching = true,
            onPointerUp: (_) => _touching = false,
            onPointerCancel: (_) => _touching = false,
            child: PageView.builder(
              controller: _controller,
              onPageChanged: (p) => setState(() => _page = p),
              itemBuilder: (_, i) {
                final o = widget.offers[i % n];
                return Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 5),
                  child: Directionality(textDirection: textDir, child: _OfferCard(o)),
                );
              },
            ),
          ),
        ),
        if (n > 1) ...[
          const SizedBox(height: 10),
          Row(mainAxisAlignment: MainAxisAlignment.center, children: [
            for (var i = 0; i < n; i++)
              AnimatedContainer(
                duration: const Duration(milliseconds: 250),
                margin: const EdgeInsets.symmetric(horizontal: 3),
                width: i == _page % n ? 20 : 7,
                height: 7,
                decoration: BoxDecoration(color: i == _page % n ? gold : Colors.black26, borderRadius: BorderRadius.circular(4)),
              ),
          ]),
        ],
      ]),
    );
  }
}

class _OfferCard extends StatelessWidget {
  const _OfferCard(this.offer);
  final Map<String, dynamic> offer;

  @override
  Widget build(BuildContext context) {
    final url = offer['imageUrl'];
    final hasImage = url != null && '$url'.trim().isNotEmpty;
    final ends = day(offer['endsAt']);
    final fallback = Container(
      decoration: const BoxDecoration(gradient: LinearGradient(colors: [Color(0xFF1A7564), deep], begin: Alignment.topLeft, end: Alignment.bottomRight)),
      alignment: Alignment.center,
      child: const Icon(Icons.local_offer_outlined, size: 56, color: gold),
    );
    return GestureDetector(
      onTap: () => context.push('/offer', extra: offer),
      child: Container(
        clipBehavior: Clip.antiAlias,
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(20),
          color: deep,
          boxShadow: [BoxShadow(color: Colors.black.withOpacity(0.18), blurRadius: 12, offset: const Offset(0, 6))],
        ),
        child: Stack(fit: StackFit.expand, children: [
          if (hasImage)
            Image.network(
              '$url',
              fit: BoxFit.cover,
              loadingBuilder: (_, child, progress) => progress == null ? child : fallback,
              errorBuilder: (_, __, ___) => fallback,
            )
          else
            fallback,
          Container(
            decoration: const BoxDecoration(gradient: LinearGradient(colors: [Colors.transparent, Colors.black87], begin: Alignment.center, end: Alignment.bottomCenter)),
          ),
          Padding(
            padding: const EdgeInsets.all(14),
            child: Column(mainAxisAlignment: MainAxisAlignment.end, crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text('${offer['title']}', maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(color: Colors.white, fontSize: 18, fontWeight: FontWeight.bold)),
              if (ends.isNotEmpty) ...[
                const SizedBox(height: 4),
                Text('${context.t('Valid until')} $ends', style: const TextStyle(color: Color(0xFFE9CE8A), fontSize: 12)),
              ],
            ]),
          ),
        ]),
      ),
    );
  }
}