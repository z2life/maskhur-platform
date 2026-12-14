// // Sample data used only with --dart-define=DEMO=true.
// String _ago(int days) => DateTime.now().subtract(Duration(days: days)).toUtc().toIso8601String();

// var _redemptionStatus = 'Hold';
// final List<Map<String, dynamic>> _tickets = [
//   {'id': 'k1', 'subject': 'Points missing', 'category': 'Points', 'status': 'Open', 'createdAt': _ago(2)}
// ];
// final List<Map<String, dynamic>> _messages = [
//   {'id': 'g1', 'senderType': 'member', 'body': 'My purchase points are not showing.', 'createdAt': _ago(2)}
// ];
// final _businesses = [
//   for (final (i, n) in ['Mobile2000', 'Xmartmobiles', 'IHM Electronics', 'Lzel Technologies', 'Kingline', '2000 Smarthome', 'Aslitech', '90 Percent', 'UPtickmark', 'LAROSA', 'Homoud Towers', 'GrandeBeach', 'GrandeSuperior'].indexed)
//     {'id': 'b$i', 'nameEn': n, 'nameAr': n, 'category': i == 9 ? 'Resort and chalet' : 'Participating business', 'description': 'Sample description.'}
// ];
// final _tiers = [
//   for (final (i, t) in [('BLUE', 'Blue', '#2563EB', 0, 0, 1.0, 0, 0, 'Welcome offers'), ('SILVER', 'Silver', '#94A3B8', 300, 3, 1.25, 0, 250, 'Early sale access'), ('GOLD', 'Gold', '#D4A017', 1000, 10, 1.5, 10, 500, 'Free delivery, birthday gift'), ('PLATINUM', 'Platinum', '#475569', 2500, 20, 2.0, 20, 1000, 'Priority support, VIP events')].indexed)
//     {'id': 't$i', 'code': t.$1, 'rank': i + 1, 'nameEn': t.$2, 'nameAr': t.$2, 'colorHex': t.$3, 'minQualifyingSpend': t.$4, 'minTransactions': t.$5, 'earnMultiplier': t.$6, 'redeemBonusPercent': t.$7, 'upgradeBonusPoints': t.$8, 'benefitsEn': t.$9, 'benefitsAr': '', 'isActive': true}
// ];
// final Map<String, dynamic> _tier = {
//   'current': _tiers[2], 'next': _tiers[3], 'qualifyingSpend': 1240, 'qualifyingTransactions': 12, 'spendRemaining': 1260, 'transactionsRemaining': 8, 'progressPercent': 49, 'tiers': _tiers,
//   'history': [{'id': 'h1', 'fromTier': 'Silver', 'toTier': 'Gold', 'createdAt': _ago(20)}]
// };
// Map<String, dynamic> _page(List<dynamic> items) => {'items': items, 'totalPages': 1};

// Future<dynamic> demoRequest(String method, String fullPath, Object? body) async {
//   await Future<void>.delayed(const Duration(milliseconds: 200));
//   final path = fullPath.split('?').first;
//   final b = body is Map ? body : const {};
//   if (path == '/auth/otp/request' || path == '/auth/otp/resend') return {'expiresInSeconds': 300, 'resendAfterSeconds': 60};
//   if (path == '/auth/otp/verify') return {'accessToken': 'demo', 'refreshToken': 'demo', 'isNewMember': false};
//   if (path == '/me') return {'fullName': b['fullName'] ?? 'Noura Al-Sabah', 'membershipNumber': 'MSK-10001', 'phoneNumber': '+96550000001', 'email': b['email'] ?? 'noura@example.com'};
//   if (path == '/me/wallet') return {'availablePoints': 4350, 'pendingPoints': 620, 'expiringPoints': 300, 'totalEarned': 9800, 'totalRedeemed': 5000};
//   if (path == '/me/wallet/expiring-points') return [{'points': 300, 'expiresAt': _ago(-25)}];
//   if (path == '/me/transactions') {
//     return _page([
//       {'id': '1', 'entryType': 'Earned', 'points': 450, 'balanceAfter': 4350, 'description': 'Mobile2000', 'createdAt': _ago(1)},
//       {'id': '2', 'entryType': 'Redeemed', 'points': -1000, 'balanceAfter': 3900, 'description': 'LAROSA', 'createdAt': _ago(9)},
//       {'id': '3', 'entryType': 'EarnedPending', 'points': 620, 'balanceAfter': 4900, 'description': 'IHM Electronics', 'createdAt': _ago(12)},
//     ]);
//   }
//   if (path == '/me/card') return {'membershipNumber': 'MSK-10001', 'fullName': 'Noura Al-Sabah', 'barcodeValue': 'MSK10001', 'tierCode': 'GOLD', 'tierName': 'Gold', 'tierNameAr': 'ذهبية', 'tierColor': '#D4A017', 'earnMultiplier': 1.5};
//   if (path == '/me/tier') return _tier;
//   if (path == '/me/card-token') return {'token': 'DEMO-${DateTime.now().millisecondsSinceEpoch}', 'expiresAt': DateTime.now().add(const Duration(seconds: 60)).toUtc().toIso8601String()};
//   if (path == '/businesses') return _page(_businesses);
//   if (path.startsWith('/businesses/') && path.endsWith('/branches')) return [{'id': 'br', 'name': 'Salmiya', 'address': 'Salem Al Mubarak St', 'city': 'Salmiya', 'phone': '+96522001111', 'latitude': 29.33, 'longitude': 48.07}];
//   if (path == '/banners') return [{'id': 'bn1', 'title': 'Welcome to Maskhur', 'imageUrl': 'https://example.com/banner.jpg', 'sortOrder': 1, 'isActive': true}];
//   if (path == '/offers') return _page([{'id': 'o1', 'businessId': 'b0', 'title': 'Double points weekend', 'description': 'Sample offer.', 'endsAt': _ago(-20)}, {'id': 'o2', 'businessId': 'b9', 'title': 'Midweek chalet stay', 'description': 'Sample offer.', 'endsAt': _ago(-40)}]);
//   if (path == '/me/notifications') return _page([{'id': 'n1', 'title': 'Points added', 'body': 'You earned 450 points.', 'isRead': false, 'createdAt': _ago(1)}]);
//   if (path == '/me/redemptions') return _page([{'id': 'r1', 'points': 1000, 'discountAmount': 1.0, 'status': _redemptionStatus, 'holdExpiresAt': DateTime.now().add(const Duration(minutes: 5)).toUtc().toIso8601String()}]);
//   if (path.startsWith('/me/redemptions/')) { _redemptionStatus = 'Confirmed'; return {'status': 'Confirmed'}; }
//   if (path == '/me/consents') return method == 'GET' ? [{'consentType': 'marketing', 'isGranted': true}] : b;
//   if (path == '/support/tickets') {
//     if (method == 'POST') _tickets.insert(0, {'id': 'k${_tickets.length + 1}', 'subject': b['subject'], 'category': b['category'], 'status': 'Open', 'createdAt': _ago(0)});
//     return method == 'GET' ? _page(_tickets) : _tickets.first;
//   }
//   if (path.startsWith('/support/tickets/')) {
//     if (method == 'POST') _messages.add({'id': 'g${_messages.length + 1}', 'senderType': 'member', 'body': b['body'], 'createdAt': _ago(0)});
//     return {..._tickets.first, 'messages': _messages};
//   }
//   return null;
// }

// Sample data used only with --dart-define=DEMO=true.
String _ago(int days) => DateTime.now().subtract(Duration(days: days)).toUtc().toIso8601String();

var _redemptionStatus = 'Hold';
final List<Map<String, dynamic>> _tickets = [
  {'id': 'k1', 'subject': 'Points missing', 'category': 'Points', 'status': 'Open', 'createdAt': _ago(2)}
];
final List<Map<String, dynamic>> _messages = [
  {'id': 'g1', 'senderType': 'member', 'body': 'My purchase points are not showing.', 'createdAt': _ago(2)}
];
final _businesses = [
  for (final (i, n) in ['Mobile2000', 'Xmartmobiles', 'IHM Electronics', 'Lzel Technologies', 'Kingline', '2000 Smarthome', 'Aslitech', '90 Percent', 'UPtickmark', 'LAROSA', 'Homoud Towers', 'GrandeBeach', 'GrandeSuperior'].indexed)
    {'id': 'b$i', 'nameEn': n, 'nameAr': n, 'category': i == 9 ? 'Resort and chalet' : 'Participating business', 'description': 'Sample description.'}
];
final _tiers = [
  for (final (i, t) in [('BLUE', 'Blue', '#2563EB', 0, 0, 1.0, 0, 0, 'Welcome offers'), ('SILVER', 'Silver', '#94A3B8', 300, 3, 1.25, 0, 250, 'Early sale access'), ('GOLD', 'Gold', '#D4A017', 1000, 10, 1.5, 10, 500, 'Free delivery, birthday gift'), ('PLATINUM', 'Platinum', '#475569', 2500, 20, 2.0, 20, 1000, 'Priority support, VIP events')].indexed)
    {'id': 't$i', 'code': t.$1, 'rank': i + 1, 'nameEn': t.$2, 'nameAr': t.$2, 'colorHex': t.$3, 'minQualifyingSpend': t.$4, 'minTransactions': t.$5, 'earnMultiplier': t.$6, 'redeemBonusPercent': t.$7, 'upgradeBonusPoints': t.$8, 'benefitsEn': t.$9, 'benefitsAr': '', 'isActive': true}
];
final Map<String, dynamic> _tier = {
  'current': _tiers[2], 'next': _tiers[3], 'qualifyingSpend': 1240, 'qualifyingTransactions': 12, 'spendRemaining': 1260, 'transactionsRemaining': 8, 'progressPercent': 49, 'tiers': _tiers,
  'history': [{'id': 'h1', 'fromTier': 'Silver', 'toTier': 'Gold', 'createdAt': _ago(20)}]
};
Map<String, dynamic> _page(List<dynamic> items) => {'items': items, 'totalPages': 1};

Future<dynamic> demoRequest(String method, String fullPath, Object? body) async {
  await Future<void>.delayed(const Duration(milliseconds: 200));
  final path = fullPath.split('?').first;
  final b = body is Map ? body : const {};
  if (path == '/auth/otp/request' || path == '/auth/otp/resend') return {'expiresInSeconds': 300, 'resendAfterSeconds': 60};
  if (path == '/auth/otp/verify') return {'accessToken': 'demo', 'refreshToken': 'demo', 'isNewMember': false};
  if (path == '/me') return {'fullName': b['fullName'] ?? 'Noura Al-Sabah', 'membershipNumber': 'MSK-10001', 'phoneNumber': '+96550000001', 'email': b['email'] ?? 'noura@example.com'};
  if (path == '/me/wallet') return {'availablePoints': 4350, 'pendingPoints': 620, 'expiringPoints': 300, 'totalEarned': 9800, 'totalRedeemed': 5000};
  if (path == '/me/wallet/expiring-points') return [{'points': 300, 'expiresAt': _ago(-25)}];
  if (path == '/me/transactions') {
    return _page([
      {'id': '1', 'entryType': 'Earned', 'points': 450, 'balanceAfter': 4350, 'description': 'Mobile2000', 'createdAt': _ago(1)},
      {'id': '2', 'entryType': 'Redeemed', 'points': -1000, 'balanceAfter': 3900, 'description': 'LAROSA', 'createdAt': _ago(9)},
      {'id': '3', 'entryType': 'EarnedPending', 'points': 620, 'balanceAfter': 4900, 'description': 'IHM Electronics', 'createdAt': _ago(12)},
    ]);
  }
  if (path == '/me/card') return {'membershipNumber': 'MSK-10001', 'fullName': 'Noura Al-Sabah', 'barcodeValue': 'MSK10001', 'tierCode': 'GOLD', 'tierName': 'Gold', 'tierNameAr': 'ذهبية', 'tierColor': '#D4A017', 'earnMultiplier': 1.5};
  if (path == '/me/tier') return _tier;
  if (path == '/me/card-token') return {'token': 'DEMO-${DateTime.now().millisecondsSinceEpoch}', 'expiresAt': DateTime.now().add(const Duration(seconds: 60)).toUtc().toIso8601String()};
  if (path == '/businesses') return _page(_businesses);
  if (path.startsWith('/businesses/') && path.endsWith('/branches')) return [{'id': 'br', 'name': 'Salmiya', 'address': 'Salem Al Mubarak St', 'city': 'Salmiya', 'phone': '+96522001111', 'latitude': 29.33, 'longitude': 48.07}];
  if (path == '/banners') return [{'id': 'bn1', 'title': 'Welcome to Maskhur', 'imageUrl': 'https://example.com/banner.jpg', 'sortOrder': 1, 'isActive': true}];
  if (path == '/offers') return _page([{'id': 'o1', 'businessId': 'b0', 'title': 'Double points weekend', 'description': 'Sample offer.', 'endsAt': _ago(-20)}, {'id': 'o2', 'businessId': 'b9', 'title': 'Midweek chalet stay', 'description': 'Sample offer.', 'endsAt': _ago(-40)}]);
  if (path == '/me/notifications') return _page([{'id': 'n1', 'title': 'Points added', 'body': 'You earned 450 points.', 'isRead': false, 'createdAt': _ago(1)}]);
  if (path == '/me/online-shops') return [{'integrationId': 'i1', 'businessId': 'b0', 'businessNameEn': 'Demo Online Shop', 'businessNameAr': 'المتجر التجريبي', 'shopUrl': 'https://demo-shop.myshopify.com'}];
  if (path == '/me/redemptions/online') return {'id': 'ro1', 'points': b['points'], 'discountAmount': ((b['points'] as num?) ?? 0) * 0.01, 'status': 'Hold', 'memberConfirmed': true, 'discountCode': 'MSKDEMO1234', 'holdExpiresAt': DateTime.now().add(const Duration(minutes: 60)).toUtc().toIso8601String()};
  if (path == '/me/redemptions') return _page([{'id': 'r1', 'points': 1000, 'discountAmount': 1.0, 'status': _redemptionStatus, 'holdExpiresAt': DateTime.now().add(const Duration(minutes: 5)).toUtc().toIso8601String()}]);
  if (path.startsWith('/me/redemptions/')) { _redemptionStatus = 'Confirmed'; return {'status': 'Confirmed'}; }
  if (path == '/me/consents') return method == 'GET' ? [{'consentType': 'marketing', 'isGranted': true}] : b;
  if (path == '/support/tickets') {
    if (method == 'POST') _tickets.insert(0, {'id': 'k${_tickets.length + 1}', 'subject': b['subject'], 'category': b['category'], 'status': 'Open', 'createdAt': _ago(0)});
    return method == 'GET' ? _page(_tickets) : _tickets.first;
  }
  if (path.startsWith('/support/tickets/')) {
    if (method == 'POST') _messages.add({'id': 'g${_messages.length + 1}', 'senderType': 'member', 'body': b['body'], 'createdAt': _ago(0)});
    return {..._tickets.first, 'messages': _messages};
  }
  return null;
}