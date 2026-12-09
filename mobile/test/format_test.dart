import 'package:flutter_test/flutter_test.dart';
import 'package:maskhur/core/ui.dart';

void main() {
  test('points are grouped', () {
    expect(points(1250000), '1,250,000');
    expect(points(-1000), '-1,000');
    expect(points(null), '0');
  });
}
