import { notFound } from 'next/navigation'
export type Locale = 'en' | 'ar'
export function check(l: string): Locale { if (l !== 'en' && l !== 'ar') notFound(); return l }
const en = {
  nav: { how: 'How it works', businesses: 'Businesses', offers: 'Offers', faq: 'FAQ', contact: 'Contact', terms: 'Terms', privacy: 'Privacy' },
  hero: { eyebrow: 'Shared loyalty programme · Kuwait', title: 'One wallet. Thirteen businesses.', body: 'Join once, earn points when you shop or stay, and use them at participating businesses.', cta: 'See participating businesses', alt: 'How it works' },
  card: { label: 'Member card', name: 'Your name here' },
  steps: [['Join with your mobile', 'Verify your number with a one-time code. No password to remember.'], ['Show your card', 'The cashier scans your QR code or finds you by phone.'], ['Earn points', 'Points appear in your wallet. They become available after the business return window or your stay.'], ['Redeem with confirmation', 'Pay all or part of a bill with points. Nothing is spent until you confirm.']],
  stepsTitle: 'How Maskhur works', businessesTitle: 'Participating businesses', offersTitle: 'Current offers', all: 'View all', until: 'Valid until', terms: 'Terms', branches: 'Branches',
  noBranches: 'Branch details will appear here soon.', empty: 'Nothing to show yet.', failed: 'We could not load this information right now. Please try again shortly.', map: 'Open map', search: 'Search businesses', demo: 'Preview with sample data',
  faqTitle: 'Questions and answers',
  faq: [['What is Maskhur?', 'A shared loyalty programme: one member profile and one points wallet across participating businesses.'], ['How do I join?', 'Register in the Maskhur app with your mobile number and a one-time code.'], ['When can I use my points?', 'Pending points become available after the business return window, or after your stay for bookings.'], ['Can I pay part of a bill with points?', 'Yes. You can redeem for all or part of a bill, and you confirm each redemption.'], ['What happens if I return an item?', 'Points earned on it are reversed, and points you used are returned, in proportion to the refund.'], ['Can I delete my account?', 'Yes. Send a deletion request from your profile in the app.']],
  contactTitle: 'Contact us', contactBody: 'Members can open and track a support ticket in the app. Others can write to us by email.', emailUs: 'Email us', noEmail: 'The support email address has not been set yet.',
  draft: 'Draft text. It must be reviewed and approved by a qualified local legal adviser before launch.',
  termsTitle: 'Programme terms', termsBody: [['Membership', 'Membership is linked to one verified mobile number.'], ['Earning', 'Earning rates are set per business and category. Points are calculated on money paid, excluding amounts paid with points or vouchers.'], ['Redemption', 'Redemption requires a live connection and your confirmation. Minimum amounts apply as published by the programme.'], ['Expiry', 'Points expire according to the published programme rules. The oldest points are used first.'], ['Refunds and corrections', 'Refunds reverse the related points. A balance may become negative if reversed points were already spent.']],
  privacyTitle: 'Privacy', privacyBody: [['What we collect', 'Your mobile number, name, optional email and birthday, preferences, and points transactions.'], ['Consent', 'Marketing messages are sent only with your consent, which you can withdraw at any time.'], ['Sharing', 'Participating businesses see only what is needed to serve your transaction.'], ['Your choices', 'You can update your profile or request account deletion in the app.']],
  rights: 'Maskhur Loyalty Programme',
}
const ar: typeof en = {
  nav: { how: 'كيف يعمل', businesses: 'الشركات', offers: 'العروض', faq: 'الأسئلة الشائعة', contact: 'اتصل بنا', terms: 'الشروط', privacy: 'الخصوصية' },
  hero: { eyebrow: 'برنامج ولاء مشترك · الكويت', title: 'محفظة واحدة. ثلاث عشرة شركة.', body: 'انضم مرة واحدة، واكسب النقاط عند التسوق أو الإقامة، واستخدمها لدى الشركات المشاركة.', cta: 'الشركات المشاركة', alt: 'كيف يعمل' },
  card: { label: 'بطاقة العضوية', name: 'اسمك هنا' },
  steps: [['انضم برقم هاتفك', 'تحقق من رقمك برمز لمرة واحدة، دون كلمة مرور.'], ['أظهر بطاقتك', 'يمسح الكاشير رمز QR أو يبحث برقم هاتفك.'], ['اكسب النقاط', 'تظهر النقاط في محفظتك وتصبح متاحة بعد فترة الإرجاع أو بعد انتهاء الإقامة.'], ['استبدل بموافقتك', 'ادفع الفاتورة كلها أو جزءاً منها بالنقاط، ولا يُخصم شيء قبل تأكيدك.']],
  stepsTitle: 'كيف يعمل مسخور', businessesTitle: 'الشركات المشاركة', offersTitle: 'العروض الحالية', all: 'عرض الكل', until: 'ساري حتى', terms: 'الشروط', branches: 'الفروع',
  noBranches: 'ستظهر تفاصيل الفروع قريباً.', empty: 'لا يوجد ما يعرض بعد.', failed: 'تعذر تحميل المعلومات حالياً. يرجى المحاولة بعد قليل.', map: 'فتح الخريطة', search: 'ابحث عن شركة', demo: 'معاينة ببيانات تجريبية',
  faqTitle: 'الأسئلة الشائعة',
  faq: [['ما هو مسخور؟', 'برنامج ولاء مشترك: ملف عضوية واحد ومحفظة نقاط واحدة لدى الشركات المشاركة.'], ['كيف أنضم؟', 'سجّل في تطبيق مسخور برقم هاتفك ورمز لمرة واحدة.'], ['متى أستخدم نقاطي؟', 'تصبح النقاط المعلقة متاحة بعد فترة الإرجاع أو بعد انتهاء الإقامة للحجوزات.'], ['هل يمكنني دفع جزء من الفاتورة بالنقاط؟', 'نعم، كلها أو جزء منها، مع تأكيدك لكل عملية.'], ['ماذا يحدث عند إرجاع منتج؟', 'تُعكس النقاط المكتسبة وتُعاد النقاط المستخدمة بنسبة مبلغ الاسترجاع.'], ['هل يمكنني حذف حسابي؟', 'نعم، أرسل طلب الحذف من ملفك في التطبيق.']],
  contactTitle: 'اتصل بنا', contactBody: 'يمكن للأعضاء فتح تذكرة دعم ومتابعتها في التطبيق، ويمكن للآخرين مراسلتنا بالبريد.', emailUs: 'راسلنا', noEmail: 'لم يتم تحديد بريد الدعم بعد.',
  draft: 'نص أولي. يجب أن يراجعه ويعتمده مستشار قانوني محلي قبل الإطلاق.',
  termsTitle: 'شروط البرنامج', termsBody: [['العضوية', 'ترتبط العضوية برقم هاتف واحد موثق.'], ['كسب النقاط', 'تحدد معدلات الكسب لكل شركة وفئة، وتحسب على المبلغ المدفوع دون ما دُفع بالنقاط أو القسائم.'], ['الاستبدال', 'يتطلب اتصالاً مباشراً وتأكيدك، وتطبق الحدود الدنيا المعلنة.'], ['انتهاء الصلاحية', 'تنتهي النقاط وفق القواعد المعلنة، وتستخدم الأقدم أولاً.'], ['الاسترجاع والتصحيح', 'يعكس الاسترجاع النقاط المرتبطة، وقد يصبح الرصيد سالباً إذا كانت قد استخدمت.']],
  privacyTitle: 'الخصوصية', privacyBody: [['ما نجمعه', 'رقم الهاتف والاسم، والبريد وتاريخ الميلاد اختيارياً، والتفضيلات ومعاملات النقاط.'], ['الموافقة', 'لا ترسل الرسائل التسويقية إلا بموافقتك، ويمكنك سحبها في أي وقت.'], ['المشاركة', 'ترى الشركات المشاركة ما يلزم لخدمة معاملتك فقط.'], ['خياراتك', 'يمكنك تحديث ملفك أو طلب حذف الحساب من التطبيق.']],
  rights: 'برنامج مسخور للولاء',
}
export const dict = (l: Locale) => (l === 'ar' ? ar : en)
