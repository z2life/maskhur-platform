// import 'package:flutter/widgets.dart';

// const _ar = <String, String>{
//   'Mark all as read': 'تحديد الكل كمقروء',
//   'Server address': 'عنوان الخادم', 'Server': 'الخادم', 'Example: 192.168.8.107:5001 or https://api.yourdomain.com': 'مثال: 192.168.8.107:5001 أو https://api.yourdomain.com', 'Reset': 'إعادة الضبط', 'Enter a valid address': 'أدخل عنواناً صحيحاً',
//   'My level': 'مستواي', 'Your card level': 'مستوى بطاقتك', 'points on every purchase': 'نقاط على كل عملية شراء', 'more of the bill payable with points': 'نسبة أكبر من الفاتورة بالنقاط', 'Next level': 'المستوى التالي', 'to go': 'متبقٍ', 'purchases to go': 'عمليات شراء متبقية',
//   'You move up automatically when you reach the conditions.': 'ترتقي تلقائياً عند تحقيق الشروط.', 'You have reached the highest level.': 'وصلت إلى أعلى مستوى.', 'All levels': 'كل المستويات', 'points': 'نقاط', 'redeem limit': 'حد الاستبدال', 'bonus points': 'نقاط مكافأة', 'Needs': 'يتطلب', 'purchases': 'عمليات شراء', 'Level history': 'سجل المستوى',
//   'Home': 'الرئيسية', 'Card': 'البطاقة', 'Explore': 'استكشف', 'History': 'السجل', 'Profile': 'حسابي',
//   'Mobile number': 'رقم الهاتف', 'Send code': 'إرسال الرمز', 'Verification code': 'رمز التحقق', 'Verify': 'تحقق', 'Resend code': 'إعادة إرسال الرمز', 'Change number': 'تغيير الرقم',
//   'One wallet. Thirteen businesses.': 'محفظة واحدة. ثلاث عشرة شركة.', 'Create your profile': 'أنشئ ملفك', 'Full name': 'الاسم الكامل', 'Email (optional)': 'البريد (اختياري)',
//   'I accept the terms and privacy policy': 'أوافق على الشروط وسياسة الخصوصية', 'Send me offers and news': 'أرسلوا لي العروض والأخبار', 'Join Maskhur': 'انضم إلى مسخور',
//   'Available points': 'النقاط المتاحة', 'Pending': 'معلقة', 'Expiring': 'تنتهي قريباً', 'Offers': 'العروض', 'Businesses': 'الشركات', 'Branches': 'الفروع',
//   'Show card': 'عرض البطاقة', 'Notifications': 'الإشعارات', 'Help and support': 'المساعدة والدعم', 'Confirm redemption': 'تأكيد الاستبدال', 'Confirm': 'تأكيد', 'Cancel': 'إلغاء', 'OK': 'حسناً',
//   'A shop is asking to use your points': 'يطلب المتجر استخدام نقاطك', 'Points': 'نقطة', 'Code refreshes in': 'يتجدد الرمز خلال', 'seconds': 'ثانية',
//   'Nothing here yet': 'لا توجد بيانات بعد', 'Try again': 'حاول مرة أخرى', 'Language': 'اللغة', 'Save': 'حفظ', 'Birthday': 'تاريخ الميلاد', 'Saved': 'تم الحفظ', 'Marketing messages': 'الرسائل التسويقية',
//   'Sign out': 'تسجيل الخروج', 'Delete my account': 'حذف حسابي', 'Deletion request sent': 'تم إرسال طلب الحذف', 'New ticket': 'تذكرة جديدة', 'Subject': 'الموضوع', 'Message': 'الرسالة', 'Send': 'إرسال',
//   'Call': 'اتصال', 'Map': 'الخريطة', 'Search': 'بحث', 'Valid until': 'ساري حتى', 'FAQ': 'الأسئلة الشائعة',
//   'When can I use my points?': 'متى أستخدم نقاطي؟', 'Pending points become available after the return window or your stay.': 'تصبح النقاط المعلقة متاحة بعد فترة الإرجاع أو بعد الإقامة.',
//   'What happens on a refund?': 'ماذا يحدث عند الاسترجاع؟', 'Earned points are reversed and used points are returned proportionally.': 'تُعكس النقاط المكتسبة وتُعاد المستخدمة بنسبة المبلغ.',
// };

// extension Tr on BuildContext {
//   bool get isArabic => Localizations.localeOf(this).languageCode == 'ar';
//   String t(String en) => isArabic ? _ar[en] ?? en : en;
// }

import 'package:flutter/widgets.dart';

const _ar = <String, String>{
  'Mark all as read': 'تحديد الكل كمقروء',
  'Server address': 'عنوان الخادم', 'Server': 'الخادم', 'Example: 192.168.8.107:5001 or https://api.yourdomain.com': 'مثال: 192.168.8.107:5001 أو https://api.yourdomain.com', 'Reset': 'إعادة الضبط', 'Enter a valid address': 'أدخل عنواناً صحيحاً',
  'My level': 'مستواي', 'Your card level': 'مستوى بطاقتك', 'points on every purchase': 'نقاط على كل عملية شراء', 'more of the bill payable with points': 'نسبة أكبر من الفاتورة بالنقاط', 'Next level': 'المستوى التالي', 'to go': 'متبقٍ', 'purchases to go': 'عمليات شراء متبقية',
  'You move up automatically when you reach the conditions.': 'ترتقي تلقائياً عند تحقيق الشروط.', 'You have reached the highest level.': 'وصلت إلى أعلى مستوى.', 'All levels': 'كل المستويات', 'points': 'نقاط', 'redeem limit': 'حد الاستبدال', 'bonus points': 'نقاط مكافأة', 'Needs': 'يتطلب', 'purchases': 'عمليات شراء', 'Level history': 'سجل المستوى',
  'Home': 'الرئيسية', 'Card': 'البطاقة', 'Explore': 'استكشف', 'History': 'السجل', 'Profile': 'حسابي',
  'Mobile number': 'رقم الهاتف', 'Send code': 'إرسال الرمز', 'Verification code': 'رمز التحقق', 'Verify': 'تحقق', 'Resend code': 'إعادة إرسال الرمز', 'Change number': 'تغيير الرقم',
  'One wallet. Thirteen businesses.': 'محفظة واحدة. ثلاث عشرة شركة.', 'Create your profile': 'أنشئ ملفك', 'Full name': 'الاسم الكامل', 'Email (optional)': 'البريد (اختياري)',
  'I accept the terms and privacy policy': 'أوافق على الشروط وسياسة الخصوصية', 'Send me offers and news': 'أرسلوا لي العروض والأخبار', 'Join Maskhur': 'انضم إلى مسخور',
  'Available points': 'النقاط المتاحة', 'Pending': 'معلقة', 'Expiring': 'تنتهي قريباً', 'Offers': 'العروض', 'Businesses': 'الشركات', 'Branches': 'الفروع',
  'Show this barcode to the cashier': 'اعرض هذا الباركود للكاشير',
  'Show card': 'عرض البطاقة', 'Notifications': 'الإشعارات', 'Help and support': 'المساعدة والدعم', 'Confirm redemption': 'تأكيد الاستبدال', 'Confirm': 'تأكيد', 'Cancel': 'إلغاء', 'OK': 'حسناً',
  'A shop is asking to use your points': 'يطلب المتجر استخدام نقاطك', 'Points': 'نقطة', 'Code refreshes in': 'يتجدد الرمز خلال', 'seconds': 'ثانية',
  'Nothing here yet': 'لا توجد بيانات بعد', 'Try again': 'حاول مرة أخرى', 'Language': 'اللغة', 'Save': 'حفظ', 'Birthday': 'تاريخ الميلاد', 'Saved': 'تم الحفظ', 'Marketing messages': 'الرسائل التسويقية',
  'Sign out': 'تسجيل الخروج', 'Delete my account': 'حذف حسابي', 'Deletion request sent': 'تم إرسال طلب الحذف', 'New ticket': 'تذكرة جديدة', 'Subject': 'الموضوع', 'Message': 'الرسالة', 'Send': 'إرسال',
  'Call': 'اتصال', 'Map': 'الخريطة', 'Search': 'بحث', 'Valid until': 'ساري حتى', 'FAQ': 'الأسئلة الشائعة',
  'When can I use my points?': 'متى أستخدم نقاطي؟', 'Pending points become available after the return window or your stay.': 'تصبح النقاط المعلقة متاحة بعد فترة الإرجاع أو بعد الإقامة.',
  'What happens on a refund?': 'ماذا يحدث عند الاسترجاع؟', 'Earned points are reversed and used points are returned proportionally.': 'تُعكس النقاط المكتسبة وتُعاد المستخدمة بنسبة المبلغ.',
};

extension Tr on BuildContext {
  bool get isArabic => Localizations.localeOf(this).languageCode == 'ar';
  String t(String en) => isArabic ? _ar[en] ?? en : en;
}