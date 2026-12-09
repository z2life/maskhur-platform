// ─────────────────────────────────────────────────────────────────────────────
// All programme data + copy that is shared across pages lives here.
// Replace the arrays with API calls when the backend is ready:
//   GET /api/v1/businesses   GET /api/v1/offers   (see SRS section 9)
//
// Values marked "example" or "proposed" come from the SRS (section 7) and are
// NOT approved programme policy. Change them in PROGRAMME below in one place.
// ─────────────────────────────────────────────────────────────────────────────

export const PROGRAMME = {
  pointsPerKwd: 1000,   // PROPOSED: 1,000 points = KWD 1 (SRS 7, OD-01)
  exampleRate: 10,      // EXAMPLE: 10 points per KWD spent = 1% reward (SRS 7, OD-02)
  minRedeem: 1000,      // PROPOSED: minimum redemption (SRS 7, OD-03)
  expiryMonths: 12,     // PROPOSED: expiry 12 months after earning (SRS 7, OD-05)
  otpDigits: 6,         // TO CONFIRM (OD-08)
}

export const CATS = {
  mobile:  { ic: 'phone',    c1: '#00B4F5', c2: '#0072B0', n: { en: 'Mobiles & electronics', ar: 'هواتف وإلكترونيات' } },
  tech:    { ic: 'bolt',     c1: '#7C6CF2', c2: '#4A37C9', n: { en: 'Tech & accessories',    ar: 'تقنية وإكسسوارات' } },
  home:    { ic: 'home',     c1: '#19C3AE', c2: '#0B7A6C', n: { en: 'Smart home',            ar: 'المنزل الذكي' } },
  b2b:     { ic: 'truck',    c1: '#F7A928', c2: '#B8620B', n: { en: 'Distribution',          ar: 'التوزيع' } },
  digital: { ic: 'code',     c1: '#F0509A', c2: '#A3185F', n: { en: 'Software & digital',    ar: 'برمجيات وحلول رقمية' } },
  stay:    { ic: 'resort',   c1: '#FB8A3C', c2: '#C2410C', n: { en: 'Resorts & stays',       ar: 'منتجعات وإقامة' } },
  finance: { ic: 'bank',     c1: '#22C98F', c2: '#087A55', n: { en: 'Financial services',    ar: 'خدمات مالية' } },
}

const retail = {
  pending: { en: 'Points are added after the return window.', ar: 'تُضاف النقاط بعد انتهاء فترة الاسترجاع.' },
}
const stays = {
  pending: { en: 'Points are added after your stay is completed.', ar: 'تُضاف النقاط بعد إتمام الإقامة.' },
}

export const BUSINESSES = [
  { id: 'mobile2000', name: 'Mobile2000', cat: 'mobile', url: 'https://mobile2000.com', ...retail, featured: true,
    tag: { en: 'Mobiles & electronics retail', ar: 'تجزئة الهواتف والإلكترونيات' },
    desc: { en: 'The flagship of the group. Earn points on qualifying mobile and electronics purchases and spend them across the family.', ar: 'الواجهة الرئيسية للمجموعة. اكسب النقاط على مشترياتك المؤهلة من الهواتف والإلكترونيات وأنفقها لدى عائلة الشركاء.' } },
  { id: 'xmart', name: 'Xmartmobiles', cat: 'mobile', ...retail,
    tag: { en: 'Mobile retail', ar: 'تجزئة الهواتف' },
    desc: { en: 'Mobile retail partner. Show your Maskhur card at the counter to earn on qualifying purchases.', ar: 'شريك في تجزئة الهواتف. اعرض بطاقة مسخّر عند الدفع لتكسب على مشترياتك المؤهلة.' } },
  { id: 'ihm', name: 'IHM Electronics', cat: 'mobile', ...retail,
    tag: { en: 'Electronics', ar: 'إلكترونيات' },
    desc: { en: 'Electronics partner in the Maskhur family. Earn and redeem at the counter.', ar: 'شريك في الإلكترونيات ضمن عائلة مسخّر. اكسب وأنفق النقاط عند الدفع.' } },
  { id: 'lzel', name: 'Lzel Technologies', cat: 'tech', ...retail,
    tag: { en: 'Technology & accessories', ar: 'تقنية وإكسسوارات' },
    desc: { en: 'Technology and accessories. Qualifying purchases earn points to your shared wallet.', ar: 'تقنية وإكسسوارات. المشتريات المؤهلة تضيف نقاطاً إلى محفظتك المشتركة.' } },
  { id: 'aslitech', name: 'Aslitech', cat: 'tech', ...retail,
    tag: { en: 'Technology & accessories', ar: 'تقنية وإكسسوارات' },
    desc: { en: 'Technology and accessories partner. One card for every purchase.', ar: 'شريك في التقنية والإكسسوارات. بطاقة واحدة لكل عملية شراء.' } },
  { id: 'p90', name: '90 Percent', cat: 'tech', ...retail,
    tag: { en: 'Accessories & gadgets', ar: 'إكسسوارات وأجهزة' },
    desc: { en: 'Mobile accessories and gadgets. Collect points on every qualifying purchase.', ar: 'إكسسوارات الهواتف والأجهزة. اجمع النقاط على كل عملية شراء مؤهلة.' } },
  { id: 'smarthome', name: '2000 Smarthome', cat: 'home', ...retail, featured: true,
    tag: { en: 'Smart home products', ar: 'منتجات المنزل الذكي' },
    desc: { en: 'Smart home products for the connected home. Earn points on qualifying purchases and use them elsewhere in the group.', ar: 'منتجات المنزل الذكي. اكسب النقاط على مشترياتك المؤهلة واستخدمها لدى شركاء المجموعة.' } },
  { id: 'kingline', name: 'Kingline', cat: 'b2b', ...retail,
    tag: { en: 'B2B distribution', ar: 'توزيع للشركات' },
    desc: { en: 'B2B distribution and commercial expansion partner in the group.', ar: 'شريك التوزيع للشركات والتوسع التجاري ضمن المجموعة.' } },
  { id: 'uptick', name: 'UPtickmark', cat: 'digital', ...retail,
    tag: { en: 'Software & digital solutions', ar: 'برمجيات وحلول رقمية' },
    desc: { en: 'Software and digital solutions partner.', ar: 'شريك البرمجيات والحلول الرقمية.' } },
  { id: 'larosa', name: 'LAROSA', cat: 'stay', ...stays, featured: true,
    tag: { en: 'Resort & chalet', ar: 'منتجع وشاليهات' },
    desc: { en: 'Resort and chalet stays. Points from bookings are added once your stay is completed.', ar: 'إقامات المنتجع والشاليهات. تُضاف نقاط الحجز بعد إتمام إقامتك.' } },
  { id: 'towers', name: 'Homoud Towers', cat: 'stay', ...stays,
    tag: { en: 'Stays & property', ar: 'إقامة وعقارات' },
    desc: { en: 'Property and accommodation partner in the group.', ar: 'شريك العقارات والإقامة ضمن المجموعة.' } },
  { id: 'beach', name: 'GrandeBeach', cat: 'finance', ...retail,
    tag: { en: 'Financial services', ar: 'خدمات مالية' },
    desc: { en: 'Financial services partner in the Maskhur family.', ar: 'شريك الخدمات المالية ضمن عائلة مسخّر.' } },
  { id: 'superior', name: 'GrandeSuperior', cat: 'finance', ...retail,
    tag: { en: 'Financial services', ar: 'خدمات مالية' },
    desc: { en: 'Financial services partner in the Maskhur family.', ar: 'شريك الخدمات المالية ضمن عائلة مسخّر.' } },
]

export const bizById = (id) => BUSINESSES.find((b) => b.id === id)

// Offers are SAMPLE content (FR-07 will come from the business portal / admin approval).
export const OFFERS = [
  { id: 1, b: 'mobile2000', badge: '2×', tier: 'any', end: '2027-01-15',
    t: { en: 'Double points on new phones', ar: 'نقاط مضاعفة على الهواتف الجديدة' },
    d: { en: 'Earn twice the usual points on selected new handsets.', ar: 'اكسب ضعف النقاط المعتادة على هواتف مختارة.' } },
  { id: 2, b: 'larosa', badge: '+20%', tier: 'any', end: '2027-02-28',
    t: { en: 'Weekend chalet, earn more', ar: 'شاليه نهاية الأسبوع، نقاط أكثر' },
    d: { en: 'Bonus points on weekend chalet bookings, added after your stay.', ar: 'نقاط إضافية على حجوزات الشاليه لنهاية الأسبوع بعد إتمام الإقامة.' } },
  { id: 3, b: 'smarthome', badge: '+45', tier: 'any', end: '2026-12-31',
    t: { en: 'Smart home starter bundle', ar: 'باقة المنزل الذكي' },
    d: { en: 'Bonus points when you buy a starter bundle.', ar: 'نقاط إضافية عند شراء باقة البداية.' } },
  { id: 4, b: 'xmart', badge: '+50%', tier: 'gold', end: '2027-01-31',
    t: { en: 'Gold members: bonus on upgrades', ar: 'للأعضاء الذهبيين: مكافأة على الترقية' },
    d: { en: 'Extra points for Gold members upgrading their phone.', ar: 'نقاط إضافية للأعضاء الذهبيين عند ترقية الهاتف.' } },
  { id: 5, b: 'aslitech', badge: '+30%', tier: 'any', end: '2026-12-20',
    t: { en: 'Accessories bundle bonus', ar: 'مكافأة باقة الإكسسوارات' },
    d: { en: 'Boosted points on accessory bundles.', ar: 'نقاط معزّزة على باقات الإكسسوارات.' } },
  { id: 6, b: 'p90', badge: '+25', tier: 'any', end: '2027-01-10',
    t: { en: 'Gadget of the month', ar: 'جهاز الشهر' },
    d: { en: 'Bonus points on the featured gadget.', ar: 'نقاط إضافية على الجهاز المميز.' } },
  { id: 7, b: 'towers', badge: '3×', tier: 'platinum', end: '2027-03-31',
    t: { en: 'Platinum extended-stay bonus', ar: 'مكافأة الإقامة الطويلة للبلاتينيوم' },
    d: { en: 'Triple points on extended stays for Platinum members.', ar: 'ثلاثة أضعاف النقاط على الإقامات الطويلة لأعضاء البلاتينيوم.' } },
  { id: 8, b: 'uptick', badge: '+100', tier: 'any', end: '2027-01-31',
    t: { en: 'Digital services welcome bonus', ar: 'مكافأة الترحيب بالخدمات الرقمية' },
    d: { en: 'Bonus points on your first digital service order.', ar: 'نقاط إضافية على أول طلب لخدمة رقمية.' } },
  { id: 9, b: 'ihm', badge: '+15%', tier: 'any', end: '2026-12-25',
    t: { en: 'Electronics season boost', ar: 'تعزيز موسم الإلكترونيات' },
    d: { en: 'Boosted points on selected electronics.', ar: 'نقاط معزّزة على إلكترونيات مختارة.' } },
]

export const TIERS = {
  classic: {
    n: { en: 'Member', ar: 'عضو' },
    bg: 'linear-gradient(135deg,#19BCF7 0%,#0278BA 52%,#0A3D62 100%)', fg: '#ffffff', accent: '#FFD27A',
    perks: { en: ['Digital card with QR and barcode', 'One shared points wallet', 'Offers from every partner'], ar: ['بطاقة رقمية برمز QR وباركود', 'محفظة نقاط واحدة مشتركة', 'عروض من كل الشركاء'] },
  },
  gold: {
    n: { en: 'Gold', ar: 'ذهبي' },
    bg: 'linear-gradient(135deg,#FBE9B0 0%,#E5B04B 38%,#B27A1E 74%,#7A5212 100%)', fg: '#2A1A03', accent: '#2A1A03',
    perks: { en: ['Everything in Member', 'Tier-targeted offers', 'Priority notifications for new deals'], ar: ['كل ما في فئة العضو', 'عروض مخصصة للفئة', 'إشعارات أولوية بالعروض الجديدة'] },
  },
  platinum: {
    n: { en: 'Platinum', ar: 'بلاتيني' },
    bg: 'linear-gradient(135deg,#4A5568 0%,#222A38 48%,#0A0E16 100%)', fg: '#F2F5F9', accent: '#C9D3E0',
    perks: { en: ['Everything in Gold', 'Birthday bonus', 'Referral rewards'], ar: ['كل ما في الفئة الذهبية', 'مكافأة عيد الميلاد', 'مكافآت الإحالة'] },
  },
}

export const FAQ = [
  { q: { en: 'Is Maskhur free to join?', ar: 'هل الانضمام إلى مسخّر مجاني؟' },
    a: { en: 'Yes. Joining is free for members. You only need a mobile number.', ar: 'نعم. الانضمام مجاني للأعضاء. كل ما تحتاجه رقم هاتف محمول.' } },
  { q: { en: 'Can I use my points at any partner?', ar: 'هل أستخدم نقاطي لدى أي شريك؟' },
    a: { en: 'Yes. Points earned at one partner can be redeemed at any other participating partner. You confirm every redemption in the app first.', ar: 'نعم. النقاط المكتسبة لدى شريك تُستبدل لدى أي شريك آخر مشارك. وتؤكد كل عملية استبدال في التطبيق أولاً.' } },
  { q: { en: 'How are points calculated?', ar: 'كيف تُحسب النقاط؟' },
    a: { en: 'Each business sets its own earn rate. As an example, 10 points per KWD 1 is a 1% reward. Points are earned on the money you actually pay, not on the part paid with points.', ar: 'تحدد كل شركة معدل الكسب الخاص بها. على سبيل المثال، 10 نقاط لكل 1 دينار تعادل مكافأة 1%. تُحسب النقاط على المبلغ المدفوع فعلياً وليس على الجزء المدفوع بالنقاط.' } },
  { q: { en: 'What is a point worth?', ar: 'ما قيمة النقطة؟' },
    a: { en: 'The proposed value is 1,000 points = KWD 1, with a minimum redemption of 1,000 points. These values are being confirmed and will be published in the programme terms.', ar: 'القيمة المقترحة هي 1,000 نقطة = 1 دينار كويتي، والحد الأدنى للاستبدال 1,000 نقطة. يجري اعتماد هذه القيم وستُنشر ضمن شروط البرنامج.' } },
  { q: { en: 'Why are my new points “pending”?', ar: 'لماذا تظهر نقاطي الجديدة "معلّقة"؟' },
    a: { en: 'Points stay pending until the return window has passed, or until your stay is completed for bookings. Then they move to available.', ar: 'تبقى النقاط معلّقة حتى انتهاء فترة الاسترجاع، أو حتى إتمام الإقامة في حالة الحجوزات. ثم تصبح متاحة.' } },
  { q: { en: 'Do points expire?', ar: 'هل تنتهي صلاحية النقاط؟' },
    a: { en: 'The proposed rule is 12 months after earning, oldest points used first. Final expiry rules will be published in the terms, and you will be notified before points expire.', ar: 'القاعدة المقترحة هي 12 شهراً من تاريخ الكسب، مع استخدام الأقدم أولاً. ستُنشر القواعد النهائية في الشروط، وسنُنبّهك قبل انتهاء الصلاحية.' } },
  { q: { en: 'What happens if I return an item?', ar: 'ماذا يحدث إذا أرجعت منتجاً؟' },
    a: { en: 'Points earned on that purchase are reversed in proportion, and any points you used are returned. Your history is never edited, a reversing entry is added.', ar: 'تُعكس النقاط المكتسبة من تلك العملية بالتناسب، وتُعاد النقاط التي استخدمتها. لا يُعدَّل سجلك أبداً، بل يُضاف قيد عكسي.' } },
  { q: { en: 'Is my data safe?', ar: 'هل بياناتي آمنة؟' },
    a: { en: 'We collect only what the programme needs and ask for your consent before marketing messages. You can request account deletion at any time.', ar: 'نجمع ما يحتاجه البرنامج فقط ونطلب موافقتك قبل الرسائل التسويقية. ويمكنك طلب حذف حسابك في أي وقت.' } },
]

export const TX = [
  { k: 'earn', b: 'mobile2000', pts: 120, d: '2026-11-28', st: 'available' },
  { k: 'redeem', b: 'smarthome', pts: -2000, d: '2026-11-21', st: 'done' },
  { k: 'earn', b: 'larosa', pts: 450, d: '2026-11-18', st: 'pending' },
  { k: 'earn', b: 'aslitech', pts: 60, d: '2026-11-09', st: 'available' },
  { k: 'expire', b: 'xmart', pts: -150, d: '2026-11-01', st: 'done' },
]

export const MEMBER_KEY = 'mk-member'
export const loadMember = () => {
  try { return JSON.parse(localStorage.getItem(MEMBER_KEY) || 'null') } catch { return null }
}
export const saveMember = (m) => { try { localStorage.setItem(MEMBER_KEY, JSON.stringify(m)) } catch { /* ignore */ } }

// ─────────────────────────────────────────────────────────────────────────────
// Live data from the Maskhur API (see api.js). The arrays and objects above are
// the offline/demo content. When the API answers, `applyLive` replaces their
// contents IN PLACE so every page that imports them shows the real data.
// ─────────────────────────────────────────────────────────────────────────────
export const LIVE = { businesses: false, offers: false, tiers: false, programme: false }
export const isLive = (k) => LIVE[k]

const catKey = (s = '') => {
  const v = s.toLowerCase()
  if (/resort|stay|hotel|chalet|propert|tower|hospital/.test(v)) return 'stay'
  if (/financ|bank|insur/.test(v)) return 'finance'
  if (/software|digital|it\b|solution/.test(v)) return 'digital'
  if (/distribut|b2b|wholesale|trading/.test(v)) return 'b2b'
  if (/home|smart/.test(v)) return 'home'
  if (/mobile|phone|electronic|device/.test(v)) return 'mobile'
  return 'tech'
}

const shade = (hex, f) => {
  const n = parseInt(hex.slice(1), 16)
  const c = [n >> 16, (n >> 8) & 255, n & 255].map((x) => Math.max(0, Math.min(255, Math.round(f >= 0 ? x + (255 - x) * f : x * (1 + f)))))
  return '#' + c.map((x) => x.toString(16).padStart(2, '0')).join('')
}
const isLight = (hex) => { const n = parseInt(hex.slice(1), 16); return (0.299 * (n >> 16) + 0.587 * ((n >> 8) & 255) + 0.114 * (n & 255)) > 170 }

export const adaptBusiness = (b) => {
  const cat = catKey(b.category)
  const text = b.description || null
  return {
    id: b.id, name: b.nameEn || b.nameAr, nameAr: b.nameAr, cat, logoUrl: b.logoUrl || null,
    ...(cat === 'stay' ? stays : retail),
    tag: { en: b.category || CATS[cat].n.en, ar: CATS[cat].n.ar },
    desc: { en: text || `Partner in the Maskhur family. Show your card at the counter to earn points.`, ar: text || 'شريك في عائلة مسخّر. اعرض بطاقتك عند الدفع لتكسب النقاط.' },
  }
}

export const adaptOffer = (o) => ({
  id: o.id, b: o.businessId, badge: '', tier: 'any', end: String(o.endsAt).slice(0, 10), start: String(o.startsAt).slice(0, 10),
  t: { en: o.title, ar: o.title }, d: { en: o.description || '', ar: o.description || '' }, terms: o.terms || '', image: o.imageUrl || null,
})

const lines = (s) => (s || '').split(/\r?\n|•|;/).map((x) => x.trim()).filter(Boolean)
export const adaptTier = (t) => {
  const c = /^#[0-9A-Fa-f]{6}$/.test(t.colorHex) ? t.colorHex : '#1D4ED8'
  const light = isLight(c)
  const mult = Number(t.earnMultiplier)
  const autoEn = [mult > 1 ? `${mult}× points on every qualifying purchase` : 'Standard points on every purchase', t.redeemBonusPercent > 0 ? `${t.redeemBonusPercent}% extra value when you redeem` : null, t.upgradeBonusPoints > 0 ? `${t.upgradeBonusPoints.toLocaleString('en')} bonus points when you reach this level` : null].filter(Boolean)
  const autoAr = [mult > 1 ? `${mult}× نقاط على كل عملية شراء مؤهلة` : 'نقاط قياسية على كل عملية شراء', t.redeemBonusPercent > 0 ? `قيمة إضافية ${t.redeemBonusPercent}% عند الاستبدال` : null, t.upgradeBonusPoints > 0 ? `${t.upgradeBonusPoints.toLocaleString('en')} نقطة مكافأة عند بلوغ هذه الفئة` : null].filter(Boolean)
  const en = lines(t.benefitsEn), ar = lines(t.benefitsAr)
  return {
    code: t.code, rank: t.rank, n: { en: t.nameEn, ar: t.nameAr || t.nameEn },
    bg: `linear-gradient(135deg,${shade(c, 0.35)} 0%,${c} 52%,${shade(c, -0.55)} 100%)`,
    fg: light ? '#1b1b1b' : '#ffffff', accent: light ? '#1b1b1b' : shade(c, 0.7),
    perks: { en: en.length ? en : autoEn, ar: ar.length ? ar : autoAr },
    minSpend: Number(t.minQualifyingSpend), minTx: t.minTransactions, months: t.qualificationMonths, multiplier: mult,
  }
}

export function applyLive({ businesses, offers, tiers, programme }) {
  if (businesses) { BUSINESSES.splice(0, BUSINESSES.length, ...businesses.map(adaptBusiness)); LIVE.businesses = true }
  if (offers) {
    const ids = new Set(BUSINESSES.map((b) => b.id))
    OFFERS.splice(0, OFFERS.length, ...offers.map(adaptOffer).filter((o) => ids.has(o.b))); LIVE.offers = true
  }
  if (tiers && tiers.length) {
    for (const k of Object.keys(TIERS)) delete TIERS[k]
    ;[...tiers].sort((a, b) => a.rank - b.rank).forEach((t) => { TIERS[t.code.toLowerCase()] = adaptTier(t) })
    LIVE.tiers = true
  }
  if (programme) {
    if (programme.pointValue > 0) PROGRAMME.pointsPerKwd = Math.round(1 / programme.pointValue)
    if (programme.expiryMonths > 0) PROGRAMME.expiryMonths = programme.expiryMonths
    if (programme.minRedeemPoints > 0) PROGRAMME.minRedeem = programme.minRedeemPoints
    LIVE.programme = true
  }
}

export const countWord = (n) => ['', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten', 'Eleven', 'Twelve', 'Thirteen'][n] || String(n)
export const tierKeys = () => Object.keys(TIERS)
export const firstTier = () => tierKeys()[0]
