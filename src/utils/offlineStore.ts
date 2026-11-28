import defaultHeroImg from '../assets/images/restaurant_hero_1795566117895.jpg';
import defaultLogoImg from '../assets/images/restaurant_logo_1795566117799.jpg';
import { resolveMealIconKey, type MealIconKey } from './mealIcons';
import { toEnglishDigits } from './formatters';

export const DEFAULT_HERO_IMG = defaultHeroImg;
export const DEFAULT_LOGO_IMG = defaultLogoImg;

export interface SystemSettingsState {
  restaurantName: string;
  subtitle: string;
  address: string;
  phone: string;
  logoUrl: string;
  heroUrl: string;
  receiptFooter: string;
  currency: string;
  taxEnabled: boolean;
  taxRate: number;
  deliveryFeeEnabled: boolean;
  defaultDeliveryFee: number;
  printerName: string;
  paperWidth: '80mm' | '58mm';
  autoPrintOnSave: boolean;
  cashierPermissions?: string[];
}

export const CASHIER_PERMISSION_OPTIONS: Array<{ key: string; label: string }> = [
  { key: 'welcome', label: 'الرئيسية' },
  { key: 'invoices', label: 'الفواتير (شاشة الكاشير)' },
  { key: 'invoices-archive', label: 'سجل الفواتير' },
  { key: 'products', label: 'الأصناف' },
  { key: 'sales', label: 'المبيعات' },
  { key: 'reports', label: 'التقارير' },
  { key: 'categories', label: 'التصنيفات' },
  { key: 'expenses', label: 'المصروفات' },
  { key: 'purchases', label: 'المشتريات' },
  { key: 'inventory', label: 'المخزون' },
  { key: 'customers', label: 'العملاء' },
  { key: 'suppliers', label: 'الموردون' },
  { key: 'shifts', label: 'الورديات' },
  { key: 'users', label: 'المستخدمون (تعديل كلمة المرور)' },
  { key: 'settings', label: 'الإعدادات (تغيير كلمة المرور)' },
];

export const DEFAULT_CASHIER_PERMISSIONS: string[] = [
  'welcome',
  'invoices',
  'invoices-archive',
  'customers',
  'shifts',
  'users',
  'settings',
];

export interface DemoUser {
  id: number;
  username: string;
  display: string;
  role: 'مدير النظام' | 'كاشير';
  active: boolean;
  password: string;
}

export interface SavedInvoiceItem {
  code: string;
  name: string;
  category?: string;
  iconKey?: MealIconKey;
  qty: number;
  price: number;
  discount: number;
}

export interface SavedInvoice {
  no: string;
  date: string;
  time: string;
  customer: string;
  cashier: string;
  orderType?: 'سفري' | 'محلي';
  items: SavedInvoiceItem[];
  subTotal: number;
  discount: number;
  tax: number;
  deliveryFee: number;
  total: number;
  paid: number;
  change: number;
  remaining: number;
  method: 'نقدي' | 'تحويل' | 'بنك / شبكة' | 'آجل';
}

export interface SharedProduct {
  code: string;
  name: string;
  category: string;
  price: number;
  unit: string;
  stock: number;
  reorder: number;
  active: boolean;
  accent: string;
  iconKey?: MealIconKey;
}

export interface SharedCustomer {
  id: number;
  name: string;
  phone: string;
  address: string;
  invoices: number;
  total: number;
  debt: number;
}

export interface CategoryRecord {
  id: number;
  name: string;
  order: number;
  active: boolean;
}

export interface ExpenseRecord {
  id: number;
  txNo?: string;
  date: string;
  time?: string;
  cat: string;
  amount: number;
  desc: string;
  user: string;
  recipientName?: string;
  paymentMethod?: string;
  billingMonth?: string;
  referenceNo?: string;
  subType?: string;
  linkedEmpTxId?: number;
  status?: string;
}

export interface EmpTxRecord {
  id: number;
  txNo?: string;
  employeeName: string;
  agreedSalary: number;
  txType: 'سلفة على الراتب' | 'خصم على الموظف' | 'صرف مكافأة' | 'صرف راتب' | 'مصروف موظف';
  amount: number;
  date: string;
  time: string;
  billingMonth?: string;
  paymentMethod?: string;
  notes: string;
  totalAdvances: number;
  totalDeductions: number;
  totalBonuses: number;
  netBalance: number;
  balanceStatus: 'دائن' | 'مدين';
  createdBy: string;
  linkedExpenseId?: number;
}

export interface PurchaseLineItem {
  item: string;
  qty: number;
  cost: number;
  lineTotal: number;
}

export interface PurchaseRecord {
  no: string;
  date: string;
  supplier: string;
  items: PurchaseLineItem[];
  total: number;
  paid: number;
  rem: number;
}

export interface SupplierRecord {
  id: number;
  name: string;
  phone: string;
  address: string;
  balance: number;
}

export interface ShiftRecord {
  id: number;
  cashier: string;
  start: string;
  end: string;
  invoices: number;
  sales: number;
  cash: number;
  transfer: number;
  expenses: number;
  expected: number;
  status: 'مفتوحة' | 'مغلقة';
}

export interface PersistedAppState {
  version: number;
  clearedForFreshStart: boolean;
  settings: SystemSettingsState;
  usersList: DemoUser[];
  products: SharedProduct[];
  categories: CategoryRecord[];
  savedInvoices: SavedInvoice[];
  customers: SharedCustomer[];
  expenses: ExpenseRecord[];
  empTransactions: EmpTxRecord[];
  purchases: PurchaseRecord[];
  suppliers: SupplierRecord[];
  shiftsList: ShiftRecord[];
}

export const STORAGE_KEY = 'alsaeed_pos_offline_store_v1';

export const DEFAULT_SETTINGS: SystemSettingsState = {
  restaurantName: 'مطعم السعيد',
  subtitle: 'نظام الكاشير وإدارة المطعم',
  address: 'صنعاء - اليمن',
  phone: '777123456',
  logoUrl: DEFAULT_LOGO_IMG,
  heroUrl: DEFAULT_HERO_IMG,
  receiptFooter: 'شكرًا لزيارتكم',
  currency: '',
  taxEnabled: true,
  taxRate: 15,
  deliveryFeeEnabled: false,
  defaultDeliveryFee: 0,
  printerName: 'XP-80C Thermal Printer',
  paperWidth: '80mm',
  autoPrintOnSave: true,
  cashierPermissions: DEFAULT_CASHIER_PERMISSIONS,
};

export const DEFAULT_USERS: DemoUser[] = [
  { id: 1, username: 'admin', display: 'مدير النظام', role: 'مدير النظام', active: true, password: '1234' },
  { id: 2, username: 'cashier1', display: 'أحمد', role: 'كاشير', active: true, password: '1234' },
];

export const STARTER_PRODUCTS: SharedProduct[] = [
  { code: 'IT0001', name: 'وجبة لحم', category: 'وجبات', unit: 'وجبة', price: 200, stock: 50, reorder: 10, active: true, accent: '#991B1B', iconKey: 'meat' },
  { code: 'IT0002', name: 'برجر لحم', category: 'برجر', unit: 'حبة', price: 120, stock: 30, reorder: 10, active: true, accent: '#C2410C', iconKey: 'burger' },
  { code: 'IT0003', name: 'برجر دجاج', category: 'برجر', unit: 'حبة', price: 130, stock: 8, reorder: 10, active: true, accent: '#D97706', iconKey: 'chicken' },
  { code: 'IT0004', name: 'ساندوتشات', category: 'ساندوتشات', unit: 'طبق', price: 500, stock: 40, reorder: 10, active: true, accent: '#15803D', iconKey: 'sandwich' },
  { code: 'IT0005', name: 'بيتزا ميني', category: 'بيتزا', unit: 'طبق', price: 150, stock: 5, reorder: 10, active: true, accent: '#DC2626', iconKey: 'pizza' },
  { code: 'IT0006', name: 'مشروبات', category: 'مشروبات', unit: 'كوب', price: 100, stock: 100, reorder: 20, active: true, accent: '#0F766E', iconKey: 'drink' },
  { code: 'IT0007', name: 'كنافة بالقشطة', category: 'حلويات', unit: 'طبق', price: 150, stock: 25, reorder: 10, active: true, accent: '#9333EA', iconKey: 'dessert' },
  { code: 'IT0008', name: 'بطاطس مقرمشة', category: 'إضافات', unit: 'طبق', price: 80, stock: 35, reorder: 10, active: true, accent: '#CA8A04', iconKey: 'sides' },
];

export const STARTER_CATEGORIES: CategoryRecord[] = [
  { id: 1, name: 'وجبات', order: 1, active: true },
  { id: 2, name: 'برجر', order: 2, active: true },
  { id: 3, name: 'بيتزا', order: 3, active: true },
  { id: 4, name: 'مشروبات', order: 4, active: true },
  { id: 5, name: 'ساندوتشات', order: 5, active: true },
  { id: 6, name: 'حلويات', order: 6, active: true },
  { id: 7, name: 'إضافات', order: 7, active: true },
];

export const STARTER_CUSTOMERS: SharedCustomer[] = [
  { id: 1, name: 'محمد علي', phone: '777123456', address: 'صنعاء', invoices: 12, total: 5400, debt: 0 },
  { id: 2, name: 'أحمد عبدالله', phone: '776654321', address: 'إب', invoices: 8, total: 3200, debt: 250 },
  { id: 3, name: 'فاطمة محمد', phone: '771112233', address: 'صنعاء', invoices: 5, total: 1900, debt: 0 },
];

export const STARTER_INVOICES: SavedInvoice[] = [
  {
    no: '000001',
    date: '25/11/2026',
    time: '02:44:47',
    customer: 'محمد',
    cashier: 'أحمد',
    orderType: 'محلي',
    items: [
      { code: 'IT0002', name: 'برجر لحم', qty: 2, price: 120, discount: 0 },
      { code: 'IT0001', name: 'لحم', qty: 1, price: 200, discount: 0 },
    ],
    subTotal: 440,
    discount: 0,
    tax: 0,
    deliveryFee: 0,
    total: 440,
    paid: 500,
    change: 60,
    remaining: 0,
    method: 'نقدي',
  },
  {
    no: '000002',
    date: '24/11/2026',
    time: '19:45:30',
    customer: 'أحمد عبدالله',
    cashier: 'أحمد',
    orderType: 'محلي',
    items: [
      { code: 'IT0004', name: 'ساندوتشات', qty: 1, price: 500, discount: 0 },
      { code: 'IT0005', name: 'بيتزا ميني', qty: 1, price: 150, discount: 0 },
      { code: 'IT0006', name: 'مشروبات', qty: 1, price: 100, discount: 0 },
    ],
    subTotal: 750,
    discount: 0,
    tax: 0,
    deliveryFee: 0,
    total: 750,
    paid: 750,
    change: 0,
    remaining: 0,
    method: 'تحويل',
  },
  {
    no: '000003',
    date: '20/11/2026',
    time: '14:20:12',
    customer: 'فاطمة محمد',
    cashier: 'أحمد',
    orderType: 'سفري',
    items: [{ code: 'IT0005', name: 'بيتزا ميني', qty: 2, price: 150, discount: 0 }],
    subTotal: 300,
    discount: 0,
    tax: 0,
    deliveryFee: 0,
    total: 300,
    paid: 300,
    change: 0,
    remaining: 0,
    method: 'نقدي',
  },
];

export const STARTER_EXPENSES: ExpenseRecord[] = [
  { id: 1, date: '2026-11-25', cat: 'كهرباء', amount: 1200, desc: 'فاتورة كهرباء شهر نوفمبر', user: 'أحمد' },
  { id: 2, date: '2026-11-24', cat: 'ماء', amount: 500, desc: 'تعبئة خزان المياه', user: 'أحمد' },
  { id: 3, date: '2026-11-23', cat: 'إيجار', amount: 5000, desc: 'إيجار المحل - شهر نوفمبر 2026', user: 'مدير النظام' },
  { id: 4, date: '2026-11-18', cat: 'صيانة', amount: 800, desc: 'صيانة شواية البرجر', user: 'أحمد' },
  { id: 5, date: '2026-10-25', cat: 'إيجار', amount: 5000, desc: 'إيجار المحل - شهر أكتوبر 2026', user: 'مدير النظام' },
  { id: 6, date: '2026-10-22', cat: 'كهرباء', amount: 1150, desc: 'فاتورة كهرباء شهر أكتوبر', user: 'أحمد' },
  { id: 7, date: '2026-10-15', cat: 'ماء', amount: 450, desc: 'تعبئة خزان المياه - أكتوبر', user: 'أحمد' },
  { id: 8, date: '2026-09-25', cat: 'إيجار', amount: 5000, desc: 'إيجار المحل - شهر سبتمبر 2026', user: 'مدير النظام' },
  { id: 9, date: '2026-09-20', cat: 'كهرباء', amount: 1080, desc: 'فاتورة كهرباء شهر سبتمبر', user: 'مدير النظام' },
  { id: 10, date: '2026-09-12', cat: 'نقل', amount: 350, desc: 'توصيل مستلزمات المطبخ', user: 'أحمد' },
];

export const STARTER_EMP_TXS: EmpTxRecord[] = [
  {
    id: 1,
    employeeName: 'أحمد علي',
    agreedSalary: 5000,
    txType: 'سلفة على الراتب',
    amount: 1000,
    date: '25/11/2026',
    time: '10:15:00',
    notes: 'سلفة شخصية منتصف الشهر',
    totalAdvances: 1000,
    totalDeductions: 0,
    totalBonuses: 0,
    netBalance: 4000,
    balanceStatus: 'دائن',
    createdBy: 'مدير النظام',
  },
  {
    id: 2,
    employeeName: 'محمد صالح',
    agreedSalary: 4500,
    txType: 'خصم على الموظف',
    amount: 300,
    date: '24/11/2026',
    time: '14:30:00',
    notes: 'تأخير عن الدوام',
    totalAdvances: 0,
    totalDeductions: 300,
    totalBonuses: 0,
    netBalance: 4200,
    balanceStatus: 'دائن',
    createdBy: 'مدير النظام',
  },
];

export const STARTER_PURCHASES: PurchaseRecord[] = [
  {
    no: 'PO001',
    date: '24/11/2026',
    supplier: 'شركة النخبة للأغذية',
    items: [{ item: 'وجبة لحم', qty: 15, cost: 200, lineTotal: 3000 }],
    total: 3000,
    paid: 3000,
    rem: 0,
  },
  {
    no: 'PO002',
    date: '23/11/2026',
    supplier: 'مؤسسة الجودة',
    items: [{ item: 'برجر لحم', qty: 30, cost: 180, lineTotal: 5400 }],
    total: 5400,
    paid: 4000,
    rem: 1400,
  },
];

export const STARTER_SUPPLIERS: SupplierRecord[] = [
  { id: 1, name: 'شركة النخبة للأغذية', phone: '777111111', address: 'صنعاء', balance: 0 },
  { id: 2, name: 'مؤسسة الجودة', phone: '776222222', address: 'إب', balance: 1400 },
];

export const STARTER_SHIFTS: ShiftRecord[] = [
  { id: 1, cashier: 'أحمد', start: '25/11/2026 08:00:00', end: 'مفتوحة حاليًا', invoices: 35, sales: 18500, cash: 13500, transfer: 5000, expenses: 1000, expected: 17500, status: 'مفتوحة' },
  { id: 2, cashier: 'محمد', start: '24/11/2026 16:00:00', end: '24/11/2026 23:55:00', invoices: 51, sales: 24800, cash: 19800, transfer: 5000, expenses: 0, expected: 24800, status: 'مغلقة' },
];

export function getInitialOfflineState(): PersistedAppState {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as Partial<PersistedAppState>;
      if (parsed && typeof parsed === 'object') {
        const cleared = Boolean(parsed.clearedForFreshStart);
        return {
          version: 1,
          clearedForFreshStart: cleared,
          settings: {
            ...DEFAULT_SETTINGS,
            ...(parsed.settings ?? {}),
            cashierPermissions: Array.isArray(parsed.settings?.cashierPermissions)
              ? parsed.settings.cashierPermissions
              : DEFAULT_CASHIER_PERMISSIONS,
          },
          usersList: Array.isArray(parsed.usersList) && parsed.usersList.length > 0 ? parsed.usersList : DEFAULT_USERS,
          products: Array.isArray(parsed.products)
            ? parsed.products.map((p) => ({
                ...p,
                iconKey: resolveMealIconKey(p.name, p.category, p.iconKey),
              }))
            : cleared
            ? []
            : STARTER_PRODUCTS,
          categories: Array.isArray(parsed.categories) ? parsed.categories : cleared ? [] : STARTER_CATEGORIES,
          savedInvoices: Array.isArray(parsed.savedInvoices)
            ? parsed.savedInvoices.map((inv) => ({
                ...inv,
                no: toEnglishDigits(inv.no),
                date: toEnglishDigits(inv.date),
                time: toEnglishDigits(inv.time),
              }))
            : cleared
            ? []
            : STARTER_INVOICES,
          customers: Array.isArray(parsed.customers) ? parsed.customers : cleared ? [] : STARTER_CUSTOMERS,
          expenses: Array.isArray(parsed.expenses)
            ? parsed.expenses.map((ex) => ({
                ...ex,
                txNo: ex.txNo ? toEnglishDigits(ex.txNo) : undefined,
                date: toEnglishDigits(ex.date),
                time: ex.time ? toEnglishDigits(ex.time) : undefined,
                billingMonth: ex.billingMonth ? toEnglishDigits(ex.billingMonth) : undefined,
                referenceNo: ex.referenceNo ? toEnglishDigits(ex.referenceNo) : undefined,
              }))
            : cleared
            ? []
            : STARTER_EXPENSES,
          empTransactions: Array.isArray(parsed.empTransactions)
            ? parsed.empTransactions.map((tx) => ({
                ...tx,
                txNo: tx.txNo ? toEnglishDigits(tx.txNo) : undefined,
                date: toEnglishDigits(tx.date),
                time: toEnglishDigits(tx.time),
                billingMonth: tx.billingMonth ? toEnglishDigits(tx.billingMonth) : undefined,
              }))
            : cleared
            ? []
            : STARTER_EMP_TXS,
          purchases: Array.isArray(parsed.purchases)
            ? parsed.purchases.map((p) => ({
                ...p,
                date: toEnglishDigits(p.date),
              }))
            : cleared
            ? []
            : STARTER_PURCHASES,
          suppliers: Array.isArray(parsed.suppliers) ? parsed.suppliers : cleared ? [] : STARTER_SUPPLIERS,
          shiftsList: Array.isArray(parsed.shiftsList)
            ? parsed.shiftsList.map((s) => ({
                ...s,
                start: toEnglishDigits(s.start),
                end: toEnglishDigits(s.end),
              }))
            : cleared
            ? []
            : STARTER_SHIFTS,
        };
      }
    }
  } catch {
    // Fallback cleanly to starter defaults
  }
  return {
    version: 1,
    clearedForFreshStart: false,
    settings: DEFAULT_SETTINGS,
    usersList: DEFAULT_USERS,
    products: STARTER_PRODUCTS,
    categories: STARTER_CATEGORIES,
    savedInvoices: STARTER_INVOICES,
    customers: STARTER_CUSTOMERS,
    expenses: STARTER_EXPENSES,
    empTransactions: STARTER_EMP_TXS,
    purchases: STARTER_PURCHASES,
    suppliers: STARTER_SUPPLIERS,
    shiftsList: STARTER_SHIFTS,
  };
}

export function saveOfflineState(state: PersistedAppState): void {
  try {
    // Keep large base64 data: URLs exclusively in IndexedDB so localStorage never hits quota limits
    const compactSettings: SystemSettingsState = {
      ...state.settings,
      logoUrl: state.settings.logoUrl?.startsWith('data:') ? DEFAULT_LOGO_IMG : state.settings.logoUrl,
      heroUrl: state.settings.heroUrl?.startsWith('data:') ? DEFAULT_HERO_IMG : state.settings.heroUrl,
    };
    window.localStorage.setItem(
      STORAGE_KEY,
      JSON.stringify({
        ...state,
        settings: compactSettings,
      })
    );
  } catch {
    // Ignore storage quota issues safely; media is persisted in IndexedDB
  }
}

export interface ActiveSessionState {
  loggedIn: boolean;
  userId: number;
  activeNav: string;
}

const SESSION_KEY = 'alsaeed_pos_session_v1';
const LOGOUT_FLAG_KEY = 'alsaeed_pos_logged_out_v1';
const WINDOW_NAME_PREFIX = '__ALSAEED_SESSION__:';

function parseSessionRaw(raw: string | null): ActiveSessionState | null {
  if (!raw) return null;
  try {
    const parsed = JSON.parse(raw) as Partial<ActiveSessionState>;
    if (parsed && parsed.loggedIn === true && typeof parsed.userId === 'number') {
      return {
        loggedIn: true,
        userId: parsed.userId,
        activeNav: typeof parsed.activeNav === 'string' && parsed.activeNav ? parsed.activeNav : 'invoices',
      };
    }
  } catch {
    // Ignore malformed session safely
  }
  return null;
}

export function isExplicitlyLoggedOut(): boolean {
  try {
    if (window.localStorage.getItem(LOGOUT_FLAG_KEY) === '1') return true;
  } catch {
    // Ignore storage access errors
  }
  try {
    if (window.sessionStorage.getItem(LOGOUT_FLAG_KEY) === '1') return true;
  } catch {
    // Ignore storage access errors
  }
  return false;
}

export function loadActiveSession(): ActiveSessionState | null {
  if (isExplicitlyLoggedOut()) return null;
  try {
    const fromLocal = parseSessionRaw(window.localStorage.getItem(SESSION_KEY));
    if (fromLocal) return fromLocal;
  } catch {
    // Ignore localStorage access error
  }
  try {
    const fromSession = parseSessionRaw(window.sessionStorage.getItem(SESSION_KEY));
    if (fromSession) return fromSession;
  } catch {
    // Ignore sessionStorage access error
  }
  try {
    if (typeof window.name === 'string' && window.name.startsWith(WINDOW_NAME_PREFIX)) {
      const fromWindowName = parseSessionRaw(window.name.slice(WINDOW_NAME_PREFIX.length));
      if (fromWindowName) return fromWindowName;
    }
  } catch {
    // Ignore window.name access error
  }
  return null;
}

export function saveActiveSession(session: ActiveSessionState | null): void {
  const json = session ? JSON.stringify(session) : null;
  try {
    if (!json) {
      window.localStorage.removeItem(SESSION_KEY);
      window.localStorage.setItem(LOGOUT_FLAG_KEY, '1');
    } else {
      window.localStorage.removeItem(LOGOUT_FLAG_KEY);
      window.localStorage.setItem(SESSION_KEY, json);
    }
  } catch {
    // Ignore storage errors safely
  }
  try {
    if (!json) {
      window.sessionStorage.removeItem(SESSION_KEY);
      window.sessionStorage.setItem(LOGOUT_FLAG_KEY, '1');
    } else {
      window.sessionStorage.removeItem(LOGOUT_FLAG_KEY);
      window.sessionStorage.setItem(SESSION_KEY, json);
    }
  } catch {
    // Ignore storage errors safely
  }
  try {
    if (!json) {
      if (typeof window.name === 'string' && window.name.startsWith(WINDOW_NAME_PREFIX)) {
        window.name = '';
      }
    } else {
      window.name = WINDOW_NAME_PREFIX + json;
    }
  } catch {
    // Ignore window.name errors safely
  }
  void saveSessionToDb(session);
}

async function saveSessionToDb(session: ActiveSessionState | null): Promise<void> {
  try {
    const db = await openMediaDb();
    await new Promise<void>((resolve, reject) => {
      const tx = db.transaction(MEDIA_STORE_NAME, 'readwrite');
      if (!session) {
        tx.objectStore(MEDIA_STORE_NAME).put({ loggedIn: false }, 'activeSession');
      } else {
        tx.objectStore(MEDIA_STORE_NAME).put(session, 'activeSession');
      }
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
    db.close();
  } catch {
    // Safe no-op
  }
}

export async function loadSessionFromDb(): Promise<ActiveSessionState | null> {
  if (isExplicitlyLoggedOut()) return null;
  try {
    const db = await openMediaDb();
    const res = await new Promise<ActiveSessionState | null>((resolve) => {
      const tx = db.transaction(MEDIA_STORE_NAME, 'readonly');
      const req = tx.objectStore(MEDIA_STORE_NAME).get('activeSession');
      tx.oncomplete = () => {
        const val = req.result as Partial<ActiveSessionState> | undefined;
        if (val && val.loggedIn === true && typeof val.userId === 'number') {
          resolve({
            loggedIn: true,
            userId: val.userId,
            activeNav: typeof val.activeNav === 'string' && val.activeNav ? val.activeNav : 'invoices',
          });
        } else {
          resolve(null);
        }
      };
      tx.onerror = () => resolve(null);
    });
    db.close();
    return res;
  } catch {
    return null;
  }
}

// IndexedDB persistent media database so uploaded logo & restaurant photos stay saved permanently offline
const MEDIA_DB_NAME = 'AlSaeedPOS_MediaDB';
const MEDIA_STORE_NAME = 'media';

function openMediaDb(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    if (typeof window === 'undefined' || !('indexedDB' in window)) {
      reject(new Error('IndexedDB unavailable'));
      return;
    }
    const req = window.indexedDB.open(MEDIA_DB_NAME, 1);
    req.onupgradeneeded = () => {
      const db = req.result;
      if (!db.objectStoreNames.contains(MEDIA_STORE_NAME)) {
        db.createObjectStore(MEDIA_STORE_NAME);
      }
    };
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error ?? new Error('Failed to open media DB'));
  });
}

export async function saveMediaToDb(key: 'logoUrl' | 'heroUrl', dataUrl: string): Promise<void> {
  try {
    const db = await openMediaDb();
    await new Promise<void>((resolve, reject) => {
      const tx = db.transaction(MEDIA_STORE_NAME, 'readwrite');
      tx.objectStore(MEDIA_STORE_NAME).put(dataUrl, key);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
    db.close();
  } catch {
    // Safe no-op if IndexedDB is restricted
  }
}

export async function removeMediaFromDb(key: 'logoUrl' | 'heroUrl'): Promise<void> {
  try {
    const db = await openMediaDb();
    await new Promise<void>((resolve, reject) => {
      const tx = db.transaction(MEDIA_STORE_NAME, 'readwrite');
      tx.objectStore(MEDIA_STORE_NAME).delete(key);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
    db.close();
  } catch {
    // Safe no-op
  }
}

export async function loadMediaFromDb(): Promise<Partial<{ logoUrl: string; heroUrl: string }>> {
  try {
    const db = await openMediaDb();
    const result = await new Promise<Partial<{ logoUrl: string; heroUrl: string }>>((resolve) => {
      const tx = db.transaction(MEDIA_STORE_NAME, 'readonly');
      const store = tx.objectStore(MEDIA_STORE_NAME);
      const logoReq = store.get('logoUrl');
      const heroReq = store.get('heroUrl');
      const out: Partial<{ logoUrl: string; heroUrl: string }> = {};
      tx.oncomplete = () => {
        if (typeof logoReq.result === 'string' && logoReq.result) out.logoUrl = logoReq.result;
        if (typeof heroReq.result === 'string' && heroReq.result) out.heroUrl = heroReq.result;
        resolve(out);
      };
      tx.onerror = () => resolve({});
    });
    db.close();
    return result;
  } catch {
    return {};
  }
}

export function compressImageFile(file: File, maxDimension = 1000, quality = 0.84): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(new Error('Read error'));
    reader.onload = () => {
      const rawUrl = typeof reader.result === 'string' ? reader.result : '';
      if (!rawUrl) {
        reject(new Error('Empty file'));
        return;
      }
      const img = new Image();
      img.onerror = () => resolve(rawUrl);
      img.onload = () => {
        try {
          let w = img.naturalWidth || img.width;
          let h = img.naturalHeight || img.height;
          if (w > maxDimension || h > maxDimension) {
            if (w >= h) {
              h = Math.round((h * maxDimension) / w);
              w = maxDimension;
            } else {
              w = Math.round((w * maxDimension) / h);
              h = maxDimension;
            }
          }
          const canvas = document.createElement('canvas');
          canvas.width = Math.max(1, w);
          canvas.height = Math.max(1, h);
          const ctx = canvas.getContext('2d');
          if (!ctx) {
            resolve(rawUrl);
            return;
          }
          ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
          const isPng = file.type === 'image/png';
          const out = canvas.toDataURL(isPng ? 'image/png' : 'image/jpeg', quality);
          resolve(out.length < rawUrl.length ? out : rawUrl);
        } catch {
          resolve(rawUrl);
        }
      };
      img.src = rawUrl;
    };
    reader.readAsDataURL(file);
  });
}
