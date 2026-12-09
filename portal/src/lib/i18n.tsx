import { createContext, useContext, useEffect, useState, ReactNode } from 'react'
// English text is the key; Arabic lives here. Missing keys fall back to English.
const ar: Record<string, string> = {
 'Card':'البطاقة','Categories':'الفئات','Earn rules':'قواعد الكسب','Card levels':'مستويات البطاقة','Products':'المنتجات','Points and redeeming':'النقاط والاسترداد','Odoo and Shopify':'أودو وشوبيفاي','Receipt number':'رقم الإيصال','Hold points':'حجز النقاط',
 'Overview':'نظرة عامة','Counter':'الكاشير','Members':'الأعضاء','Businesses':'الشركات','Branches':'الفروع','Offers':'العروض','Banners':'اللافتات',
 'Staff':'الموظفون','Users':'المستخدمون','Roles':'الأدوار','Loyalty rules':'قواعد الولاء','Adjustments':'تعديلات النقاط','Settlements':'التسويات',
 'Transactions':'المعاملات','Reports':'التقارير','Support':'الدعم','Audit log':'سجل التدقيق','Sign out':'تسجيل الخروج','Sign in':'تسجيل الدخول',
 'Email':'البريد الإلكتروني','Password':'كلمة المرور','Verification code':'رمز التحقق','Verify':'تحقق','Search':'بحث','Create':'إضافة','Edit':'تعديل','Save':'حفظ',
 'Cancel':'إلغاء','Close':'إغلاق','Previous':'السابق','Next':'التالي','Name':'الاسم','Status':'الحالة','Category':'الفئة','Phone':'الهاتف','Points':'النقاط',
 'Approve':'موافقة','Reject':'رفض','Activate':'تفعيل','Deactivate':'إيقاف','Suspend':'تعليق','View':'عرض','Export':'تصدير','Amount':'المبلغ','Reason':'السبب','Date':'التاريخ',
 'Earn points':'كسب النقاط','Redeem':'استبدال','Refund':'استرجاع','Find member':'البحث عن عضو','Nothing here yet':'لا توجد بيانات بعد',
 'Loading…':'جارٍ التحميل…','Available points':'النقاط المتاحة','Pending points':'النقاط المعلقة','Total sales':'إجمالي المبيعات','Total members':'إجمالي الأعضاء',
 'New members':'أعضاء جدد','Active members':'أعضاء نشطون','Points earned':'نقاط مكتسبة','Points redeemed':'نقاط مستبدلة','Points expired':'نقاط منتهية',
 'Welcome back':'مرحباً بعودتك','Operations':'العمليات','Programme':'البرنامج','Finance':'المالية','Security':'الأمان','Action':'الإجراء','Record':'السجل','New values':'القيم الجديدة','Title':'العنوان','Subject':'الموضوع','Type':'النوع','Member':'العضو','Joined':'تاريخ الانضمام','Member no.':'رقم العضوية','Receipt':'الإيصال','Ends':'ينتهي','Starts':'يبدأ','Period':'الفترة','Net payable':'صافي المستحق','Paid':'المدفوع','Description':'الوصف','City':'المدينة','Address':'العنوان البريدي','Order':'الترتيب','Business':'الشركة','Branch':'الفرع'
}
type Lang = 'en' | 'ar'
const Ctx = createContext<{ lang: Lang; t: (s: string) => string; toggle: () => void }>(null!)
export function I18n({ children }: { children: ReactNode }) {
  const [lang, setLang] = useState<Lang>(() => { try { return (localStorage.getItem('lang') as Lang) || 'en' } catch { return 'en' } })
  useEffect(() => {
    document.documentElement.lang = lang; document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr'
    try { localStorage.setItem('lang', lang) } catch { /* ignore */ }
  }, [lang])
  return <Ctx.Provider value={{ lang, t: s => (lang === 'ar' ? ar[s] ?? s : s), toggle: () => setLang(lang === 'en' ? 'ar' : 'en') }}>{children}</Ctx.Provider>
}
export const useI18n = () => useContext(Ctx)
