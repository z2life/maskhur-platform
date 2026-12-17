import 'dart:async';
import 'package:flutter/material.dart';
import '../core/ui.dart';

/// Change these two lines to change the name shown on the opening screen.
const splashTitle = 'Homoud Aboadel Group';
const splashSubtitle = 'Maskhur Loyalty';

/// Shows the opening screen for 2 seconds every time the app starts, then fades it away.
/// The app underneath keeps loading while the opening screen is showing.
class SplashGate extends StatefulWidget {
  const SplashGate({super.key, required this.child});
  final Widget child;
  @override
  State<SplashGate> createState() => _SplashGateState();
}

class _SplashGateState extends State<SplashGate> {
  bool _fading = false;
  bool _gone = false;
  Timer? _t1;
  Timer? _t2;

  @override
  void initState() {
    super.initState();
    _t1 = Timer(const Duration(seconds: 2), () {
      if (mounted) setState(() => _fading = true);
    });
    _t2 = Timer(const Duration(milliseconds: 2500), () {
      if (mounted) setState(() => _gone = true);
    });
  }

  @override
  void dispose() {
    _t1?.cancel();
    _t2?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Stack(children: [
        Positioned.fill(child: widget.child),
        if (!_gone)
          Positioned.fill(
            child: IgnorePointer(
              ignoring: _fading,
              child: AnimatedOpacity(
                opacity: _fading ? 0 : 1,
                duration: const Duration(milliseconds: 450),
                child: const _SplashView(),
              ),
            ),
          ),
      ]);
}

class _SplashView extends StatelessWidget {
  const _SplashView();
  @override
  Widget build(BuildContext context) => Material(
        color: deep,
        child: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(colors: [Color(0xFF0E4F45), deep, Color(0xFF04201B)], begin: Alignment.topCenter, end: Alignment.bottomCenter),
          ),
          child: SafeArea(
            child: Column(children: [
              const Spacer(flex: 3),
              TweenAnimationBuilder<double>(
                tween: Tween(begin: 0.7, end: 1),
                duration: const Duration(milliseconds: 900),
                curve: Curves.easeOutBack,
                builder: (_, v, child) => Transform.scale(scale: v, child: Opacity(opacity: v.clamp(0.0, 1.0).toDouble(), child: child)),
                child: Container(
                  width: 210,
                  height: 210,
                  padding: const EdgeInsets.all(5),
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    gradient: const LinearGradient(colors: [Color(0xFFE9CE8A), gold, Color(0xFF8C6B25)], begin: Alignment.topLeft, end: Alignment.bottomRight),
                    boxShadow: [BoxShadow(color: Colors.black.withOpacity(0.35), blurRadius: 30, offset: const Offset(0, 12))],
                  ),
                  child: ClipOval(
                    child: Image.asset(
                      'assets/images/owner.png',
                      fit: BoxFit.cover,
                      errorBuilder: (_, __, ___) => Container(color: Colors.white, alignment: Alignment.center, child: const Icon(Icons.person, size: 90, color: deep)),
                    ),
                  ),
                ),
              ),
              const SizedBox(height: 34),
              TweenAnimationBuilder<double>(
                tween: Tween(begin: 0, end: 1),
                duration: const Duration(milliseconds: 1000),
                curve: Curves.easeOut,
                builder: (_, v, child) => Opacity(opacity: v, child: Transform.translate(offset: Offset(0, 14 * (1 - v)), child: child)),
                child: Column(children: [
                  const Text(splashTitle, textAlign: TextAlign.center, style: TextStyle(color: Colors.white, fontSize: 28, fontWeight: FontWeight.w700, letterSpacing: 0.6)),
                  const SizedBox(height: 12),
                  Container(width: 54, height: 3, decoration: BoxDecoration(color: gold, borderRadius: BorderRadius.circular(2))),
                  const SizedBox(height: 12),
                  const Text(splashSubtitle, style: TextStyle(color: Color(0xFFE9CE8A), fontSize: 16, letterSpacing: 2.2)),
                ]),
              ),
              const Spacer(flex: 4),
              Padding(
                padding: const EdgeInsets.fromLTRB(70, 0, 70, 38),
                child: TweenAnimationBuilder<double>(
                  tween: Tween(begin: 0, end: 1),
                  duration: const Duration(seconds: 2),
                  builder: (_, v, __) => ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: LinearProgressIndicator(value: v, minHeight: 3, backgroundColor: Colors.white24, valueColor: const AlwaysStoppedAnimation(gold)),
                  ),
                ),
              ),
            ]),
          ),
        ),
      );
}