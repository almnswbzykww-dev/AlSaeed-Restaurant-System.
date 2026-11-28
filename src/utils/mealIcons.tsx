export type MealIconKey =
  | 'rice'
  | 'chicken'
  | 'meat'
  | 'saltah'
  | 'fish'
  | 'drink'
  | 'burger'
  | 'pizza'
  | 'sandwich'
  | 'dessert'
  | 'sides'
  | 'plate';

export interface MealIconMeta {
  key: MealIconKey;
  label: string;
  color: string;
  bg: string;
  border: string;
}

export const MEAL_ICON_OPTIONS: MealIconMeta[] = [
  { key: 'rice', label: 'أرز / مندي', color: '#D97706', bg: '#FFFBEB', border: '#FDE68A' },
  { key: 'chicken', label: 'دجاج', color: '#EA580C', bg: '#FFF7ED', border: '#FED7AA' },
  { key: 'meat', label: 'لحم', color: '#DC2626', bg: '#FEF2F2', border: '#FECACA' },
  { key: 'saltah', label: 'سلتة / فحسة', color: '#C2410C', bg: '#FFF7ED', border: '#FDBA74' },
  { key: 'fish', label: 'سمك', color: '#0284C7', bg: '#F0F9FF', border: '#BAE6FD' },
  { key: 'drink', label: 'مشروبات', color: '#0D9488', bg: '#F0FDFA', border: '#99F6E4' },
  { key: 'burger', label: 'برجر', color: '#D97706', bg: '#FFFBEB', border: '#FDE68A' },
  { key: 'pizza', label: 'بيتزا', color: '#EF4444', bg: '#FEF2F2', border: '#FECACA' },
  { key: 'sandwich', label: 'ساندوتشات', color: '#16A34A', bg: '#F0FDF4', border: '#BBF7D0' },
  { key: 'dessert', label: 'حلويات', color: '#9333EA', bg: '#FAF5FF', border: '#E9D5FF' },
  { key: 'sides', label: 'بطاطس / إضافات', color: '#CA8A04', bg: '#FEFCE8', border: '#FEF08A' },
  { key: 'plate', label: 'وجبة عامة', color: '#7C3AED', bg: '#F5F3FF', border: '#DDD6FE' },
];

const META_MAP: Record<MealIconKey, MealIconMeta> = MEAL_ICON_OPTIONS.reduce(
  (acc, item) => {
    acc[item.key] = item;
    return acc;
  },
  {} as Record<MealIconKey, MealIconMeta>
);

export function resolveMealIconKey(
  name?: string,
  category?: string,
  explicitKey?: MealIconKey | string
): MealIconKey {
  if (explicitKey && explicitKey in META_MAP) {
    return explicitKey as MealIconKey;
  }

  const text = `${name ?? ''} ${category ?? ''}`.trim().toLowerCase();

  // Specific dishes first
  if (/سلت[هة]|فحس[هة]|عصيد|مرق|شورب[هة]|طاجن|إيدام|ايدام|فاصولي|فول|ملوخي|بامي[هة]|كبده|كبدة|شكشوك/.test(text)) {
    return 'saltah';
  }
  if (/سمك|صيادي[هة]|بحري|جمبري|روبيان|تون[هة]|فيليه|كنعد|هامور/.test(text)) {
    return 'fish';
  }
  if (/برجر|برغر|همبرجر|تشيز/.test(text)) {
    return 'burger';
  }
  if (/بيتزا|بيزا/.test(text)) {
    return 'pizza';
  }
  if (/ساندوتش|شاورما|فطير[هة]|فطائر|رول|تورتيلا|مطبق/.test(text)) {
    return 'sandwich';
  }
  if (/دجاج|فروج|شواي[هة]|بروست|بروستد|زنجر|مسحب|كودو|مندي دجاج|مضبي دجاج/.test(text)) {
    return 'chicken';
  }
  if (/رز|أرز|ارز|مندي|مضبي|مظبي|كبس[هة]|برياني|زربيان|كابلي|بخاري|صيادية/.test(text)) {
    return 'rice';
  }
  if (/لحم|لحوم|حنيذ|مقلقل|ستيك|كباب|مشوي|مشاوي|غنم|تيس|عجل|كفته|كفتة|أوصال|اوصال/.test(text)) {
    return 'meat';
  }
  if (/مشروب|عصير|بيبسي|كولا|سفن|ماء|مياه|شاي|قهو[هة]|موهيتو|لبن|حليب|نسكاف|كابتشينو|صودا|بارد/.test(text)) {
    return 'drink';
  }
  if (/كناف[هة]|حلو|حلى|حلا|بسبوس|كيك|عريك[هة]|معصوب|بقلاو|آيس|ايسكريم|دونات|قطايف/.test(text)) {
    return 'dessert';
  }
  if (/بطاط|بطاطس|مقبلات|سلط[هة]|إضافات|اضافات|خبز|تميس|ملوح|رغيف|ثوم|صوص|حمص|متبل|سمبوس/.test(text)) {
    return 'sides';
  }

  return 'plate';
}

export function getMealIconMeta(key: MealIconKey): MealIconMeta {
  return META_MAP[key] ?? META_MAP.plate;
}

function MealIconSvg({ iconKey, className = 'w-4 h-4' }: { iconKey: MealIconKey; className?: string }) {
  switch (iconKey) {
    case 'rice':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M5 13C5 10.2 8.1 8 12 8C15.9 8 19 10.2 19 13" fill="#FFFBEB" stroke="currentColor" strokeWidth="1.6" />
          <path d="M4 13H20C20 17.2 16.5 20 12 20C7.5 20 4 17.2 4 13Z" fill="currentColor" />
          <circle cx="9.5" cy="10.8" r="0.8" fill="currentColor" />
          <circle cx="12" cy="10" r="0.8" fill="currentColor" />
          <circle cx="14.5" cy="10.8" r="0.8" fill="currentColor" />
          <path d="M9 5.5C9 4.5 9.8 4 9.8 3M12 5C12 4 12.8 3.5 12.8 2.5M15 5.5C15 4.5 15.8 4 15.8 3" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
        </svg>
      );
    case 'chicken':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path
            d="M14.8 4.4C17.2 4.4 19.3 6.5 19.3 9C19.3 11.4 17.6 13.4 15.2 14.3L10.3 16.2L7.8 13.7L9.7 8.8C10.6 6.3 12.5 4.4 14.8 4.4Z"
            fill="currentColor"
          />
          <path d="M8.4 15.6L5.5 18.5" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" />
          <circle cx="4.7" cy="17.8" r="1.4" fill="currentColor" />
          <circle cx="6.2" cy="19.3" r="1.4" fill="currentColor" />
          <path d="M14 7.5C15.3 7.5 16.4 8.4 16.6 9.6" stroke="#FFF7ED" strokeWidth="1.3" strokeLinecap="round" />
        </svg>
      );
    case 'meat':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path
            d="M4.5 11.5C4.5 7.4 8.3 5 12.8 5C16.9 5 20 7.1 20 10.7C20 14.9 16.4 18.5 11.4 18.5C7.1 18.5 4.5 15.7 4.5 11.5Z"
            fill="currentColor"
          />
          <ellipse cx="14.8" cy="10.4" rx="2.6" ry="2" fill="#FEE2E2" />
          <circle cx="14.8" cy="10.4" r="1" fill="currentColor" />
          <path d="M7.5 11.2C8.4 12.8 9.8 13.8 11.6 14.2" stroke="#FECACA" strokeWidth="1.4" strokeLinecap="round" />
        </svg>
      );
    case 'saltah':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M4.5 11H19.5V12.6C19.5 16.9 16.2 20 12 20C7.8 20 4.5 16.9 4.5 12.6V11Z" fill="currentColor" />
          <path d="M3.5 11H20.5" stroke="currentColor" strokeWidth="2" strokeLinecap="round" />
          <path d="M6.8 11C7.6 9.3 9.7 8.4 12 8.4C14.3 8.4 16.4 9.3 17.2 11" fill="#F59E0B" />
          <path d="M8.5 6C8.5 4.8 9.3 4.2 9.3 3M12 5.6C12 4.4 12.8 3.8 12.8 2.6M15.5 6C15.5 4.8 16.3 4.2 16.3 3" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
        </svg>
      );
    case 'fish':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path
            d="M3.5 12C6.4 7.5 11.3 6.5 15.8 9.2L19.8 6.8V17.2L15.8 14.8C11.3 17.5 6.4 16.5 3.5 12Z"
            fill="currentColor"
          />
          <circle cx="8" cy="11.3" r="1.1" fill="#E0F2FE" />
          <path d="M11.8 9.5C12.8 11 12.8 13 11.8 14.5" stroke="#BAE6FD" strokeWidth="1.3" strokeLinecap="round" />
        </svg>
      );
    case 'drink':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M14.2 3L12.6 8" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" />
          <path d="M14.2 3H17.2" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" />
          <path d="M6.5 8H17.5L16.1 20H7.9L6.5 8Z" fill="currentColor" />
          <path d="M7.6 11.5H16.4" stroke="#CCFBF1" strokeWidth="1.5" />
          <path d="M5.5 8H18.5" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" />
        </svg>
      );
    case 'burger':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M4.5 10.5C4.5 6.9 7.8 4.8 12 4.8C16.2 4.8 19.5 6.9 19.5 10.5H4.5Z" fill="currentColor" />
          <rect x="4" y="12" width="16" height="2.4" rx="1.2" fill="#78350F" />
          <path d="M4.5 16H19.5V16.8C19.5 18.2 18.3 19.2 16.8 19.2H7.2C5.7 19.2 4.5 18.2 4.5 16.8V16Z" fill="currentColor" />
          <circle cx="9" cy="7.8" r="0.7" fill="#FEF3C7" />
          <circle cx="12" cy="7.2" r="0.7" fill="#FEF3C7" />
          <circle cx="15" cy="7.8" r="0.7" fill="#FEF3C7" />
        </svg>
      );
    case 'pizza':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M4 6.5C9.2 4.2 14.8 4.2 20 6.5L12 20.5L4 6.5Z" fill="currentColor" />
          <path d="M4 6.5C9.2 4.2 14.8 4.2 20 6.5" stroke="#991B1B" strokeWidth="2.4" strokeLinecap="round" />
          <circle cx="10.2" cy="10.2" r="1.2" fill="#FEE2E2" />
          <circle cx="14.2" cy="11.2" r="1.1" fill="#FEE2E2" />
          <circle cx="12" cy="15" r="1.1" fill="#FEE2E2" />
        </svg>
      );
    case 'sandwich':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M4 11L12 5L20 11H4Z" fill="currentColor" />
          <rect x="4.5" y="12.2" width="15" height="2.1" rx="1" fill="#F59E0B" />
          <rect x="4" y="15.3" width="16" height="3.2" rx="1.2" fill="currentColor" />
        </svg>
      );
    case 'dessert':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M5 11L13 6L19 11V19H5V11Z" fill="currentColor" />
          <path d="M5 14.5H19" stroke="#F3E8FF" strokeWidth="1.5" />
          <circle cx="12.2" cy="5.5" r="1.7" fill="#DC2626" />
        </svg>
      );
    case 'sides':
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M7.5 11V5.2M10.5 11V4M13.5 11V4.5M16.5 11V5.5" stroke="#CA8A04" strokeWidth="2.1" strokeLinecap="round" />
          <path d="M6 10.5H18L16.5 20H7.5L6 10.5Z" fill="currentColor" />
        </svg>
      );
    default:
      return (
        <svg viewBox="0 0 24 24" fill="none" className={className} aria-hidden="true">
          <path d="M12 5C7.6 5 4.2 8.2 4 12.5H20C19.8 8.2 16.4 5 12 5Z" fill="currentColor" />
          <circle cx="12" cy="4" r="1.2" fill="currentColor" />
          <path d="M3 14.5H21" stroke="currentColor" strokeWidth="2" strokeLinecap="round" />
          <path d="M5 17.2H19" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
        </svg>
      );
  }
}

export function MealIconBadge({
  name,
  category,
  iconKey,
  size = 'md',
}: {
  name?: string;
  category?: string;
  iconKey?: MealIconKey | string;
  size?: 'xs' | 'sm' | 'md';
}) {
  const resolved = resolveMealIconKey(name, category, iconKey);
  const meta = getMealIconMeta(resolved);

  const boxClass =
    size === 'xs'
      ? 'w-5 h-5'
      : size === 'sm'
      ? 'w-6 h-6'
      : 'w-7 h-7';
  const svgClass =
    size === 'xs'
      ? 'w-3 h-3'
      : size === 'sm'
      ? 'w-3.5 h-3.5'
      : 'w-4 h-4';

  return (
    <span
      style={{
        backgroundColor: meta.bg,
        borderColor: meta.border,
        color: meta.color,
      }}
      title={meta.label}
      className={`${boxClass} rounded-full border flex items-center justify-center shrink-0 opacity-90 shadow-[0_1px_2px_rgba(91,40,137,0.06)]`}
    >
      <MealIconSvg iconKey={resolved} className={`${svgClass} opacity-85`} />
    </span>
  );
}
