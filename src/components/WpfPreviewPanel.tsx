import React, { useEffect, useMemo, useRef, useState } from 'react';
import {
  Banknote,
  BarChart3,
  Calendar,
  ChevronDown,
  ChevronUp,
  Clock,
  CreditCard,
  Edit3,
  Eye,
  EyeOff,
  FileText,
  FolderKanban,
  Home,
  Landmark,
  LayoutGrid,
  Lock,
  LogIn,
  LogOut,
  Package,
  Plus,
  Printer,
  RefreshCw,
  Save,
  Search,
  Settings,
  ShoppingBag,
  ShoppingCart,
  Trash2,
  TrendingUp,
  Truck,
  User,
  UserCheck,
  Users,
  Utensils,
  Wallet,
  X,
  ArrowLeftRight,
} from 'lucide-react';
import WpfSubScreens from './WpfSubScreens';
import {
  getInitialOfflineState,
  saveOfflineState,
  loadActiveSession,
  loadSessionFromDb,
  saveActiveSession,
  isExplicitlyLoggedOut,
  loadMediaFromDb,
  DEFAULT_LOGO_IMG,
  DEFAULT_USERS,
  DEFAULT_CASHIER_PERMISSIONS,
  type CategoryRecord,
  type DemoUser,
  type EmpTxRecord,
  type ExpenseRecord,
  type PersistedAppState,
  type PurchaseRecord,
  type SavedInvoice,
  type SharedCustomer,
  type SharedProduct,
  type ShiftRecord,
  type SupplierRecord,
  type SystemSettingsState,
} from '../utils/offlineStore';

import {
  MealIconBadge,
  resolveMealIconKey,
  getMealIconMeta,
  type MealIconKey,
} from '../utils/mealIcons';
import { printDualThermalReceipt } from '../utils/thermalPrint';
import {
  formatDateDMY,
  formatDateISO,
  formatNumEn,
  formatTime24,
  toEnglishDigits,
} from '../utils/formatters';

type DemoProduct = SharedProduct;

interface DraftLine {
  code: string;
  name: string;
  category: string;
  iconKey?: MealIconKey;
  unit: string;
  qty: number;
  price: number;
  discount: number;
}

const PRIMARY_SIDEBAR_ITEMS: Array<{ key: string; label: string; icon: React.ComponentType<{ className?: string }> }> = [
  { key: 'welcome', label: 'الرئيسية', icon: Home },
  { key: 'invoices', label: 'الفواتير', icon: FileText },
  { key: 'products', label: 'الأصناف', icon: LayoutGrid },
  { key: 'sales', label: 'المبيعات', icon: TrendingUp },
  { key: 'reports', label: 'التقارير', icon: BarChart3 },
  { key: 'settings', label: 'الإعدادات', icon: Settings },
];

const EXTRA_SIDEBAR_ITEMS: Array<{ key: string; label: string; icon: React.ComponentType<{ className?: string }> }> = [
  { key: 'invoices-archive', label: 'سجل الفواتير', icon: Search },
  { key: 'categories', label: 'التصنيفات', icon: FolderKanban },
  { key: 'expenses', label: 'المصروفات', icon: Wallet },
  { key: 'purchases', label: 'المشتريات', icon: ShoppingBag },
  { key: 'inventory', label: 'المخزون', icon: Package },
  { key: 'customers', label: 'العملاء', icon: UserCheck },
  { key: 'suppliers', label: 'الموردون', icon: Truck },
  { key: 'shifts', label: 'الورديات', icon: Clock },
  { key: 'users', label: 'المستخدمون', icon: Users },
];

const ALL_NAV_ITEMS = [...PRIMARY_SIDEBAR_ITEMS, ...EXTRA_SIDEBAR_ITEMS];

function buildCashierAllowedSet(perms?: string[]): Set<string> {
  const base = Array.isArray(perms) ? perms : DEFAULT_CASHIER_PERMISSIONS;
  const set = new Set(base);
  if (set.has('invoices')) set.add('pos');
  return set;
}

function getDefaultCashierStartNav(allowed: Set<string>): string {
  if (allowed.has('invoices')) return 'invoices';
  const first = ALL_NAV_ITEMS.find((item) => allowed.has(item.key));
  return first ? first.key : 'welcome';
}

function LiveDateTimeCards() {
  const [now, setNow] = useState<Date>(() => new Date());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), 1000);
    return () => window.clearInterval(timer);
  }, []);
  return (
    <>
      <div className="bg-[#F7F3FC]/95 border border-[#C7B9DC] rounded-lg px-3 py-1 flex items-center gap-2 shadow-sm min-w-[106px]">
        <Calendar className="w-4 h-4 text-[#461D6B] shrink-0" />
        <div className="text-center leading-tight flex-1">
          <div className="text-[10px] font-bold text-[#461D6B]">التاريخ</div>
          <div className="font-mono-tabular ltr-digits text-[11px] font-extrabold text-[#241438]">{formatDateDMY(now)}</div>
        </div>
      </div>

      <div className="bg-[#F7F3FC]/95 border border-[#C7B9DC] rounded-lg px-3 py-1 flex items-center gap-2 shadow-sm min-w-[94px]">
        <Clock className="w-4 h-4 text-[#461D6B] shrink-0" />
        <div className="text-center leading-tight flex-1">
          <div className="text-[10px] font-bold text-[#461D6B]">الوقت</div>
          <div className="font-mono-tabular ltr-digits text-[11px] font-extrabold text-[#241438]">{formatTime24(now)}</div>
        </div>
      </div>
    </>
  );
}

export default function WpfPreviewPanel() {
  const [initialState] = useState<PersistedAppState>(() => getInitialOfflineState());
  const [initialSession] = useState(() => loadActiveSession());
  const initialMatchedUser = initialSession
    ? initialState.usersList.find((u) => u.id === initialSession.userId && u.active) ?? null
    : null;

  const [clearedForFreshStart, setClearedForFreshStart] = useState<boolean>(initialState.clearedForFreshStart);
  const [settings, setSettings] = useState<SystemSettingsState>(initialState.settings);
  const cashierAllowedNavs = useMemo(
    () => buildCashierAllowedSet(settings.cashierPermissions),
    [settings.cashierPermissions]
  );

  const [screenMode, setScreenMode] = useState<'login' | 'main'>(initialMatchedUser ? 'main' : 'login');
  const [activeNav, setActiveNav] = useState<string>(() => {
    const initialAllowed = buildCashierAllowedSet(initialState.settings.cashierPermissions);
    if (initialMatchedUser && initialSession) {
      const canAccess =
        initialMatchedUser.role === 'مدير النظام' || initialAllowed.has(initialSession.activeNav);
      return canAccess ? initialSession.activeNav : getDefaultCashierStartNav(initialAllowed);
    }
    return 'invoices';
  });
  const [showMoreNav, setShowMoreNav] = useState(false);

  const [usersList, setUsersList] = useState<DemoUser[]>(
    initialState.usersList.length > 0 ? initialState.usersList : DEFAULT_USERS
  );
  const [currentUserId, setCurrentUserId] = useState<number>(
    initialMatchedUser?.id ?? (initialState.usersList[0]?.id ?? DEFAULT_USERS[0].id)
  );
  const currentUser = usersList.find((u) => u.id === currentUserId) ?? usersList[0] ?? DEFAULT_USERS[0];
  const isAdmin = currentUser.role === 'مدير النظام';

  const [loginUser, setLoginUser] = useState('');
  const [loginPass, setLoginPass] = useState('');
  const [showLoginPassword, setShowLoginPassword] = useState(false);
  const [loginError, setLoginError] = useState('');
  const [isLoginMaximized, setIsLoginMaximized] = useState(false);
  const [isMainMaximized, setIsMainMaximized] = useState(false);
  const [refreshTick, setRefreshTick] = useState(0);
  const loginInteractedRef = useRef(false);
  const loginUserInputRef = useRef<HTMLInputElement | null>(null);
  const loginPassInputRef = useRef<HTMLInputElement | null>(null);

  // Shared catalog, operational modules & Invoices / POS interactive state
  const [products, setProducts] = useState<SharedProduct[]>(initialState.products);
  const [categories, setCategories] = useState<CategoryRecord[]>(initialState.categories);
  const [expenses, setExpenses] = useState<ExpenseRecord[]>(initialState.expenses);
  const [empTransactions, setEmpTransactions] = useState<EmpTxRecord[]>(initialState.empTransactions);
  const [purchases, setPurchases] = useState<PurchaseRecord[]>(initialState.purchases);
  const [suppliers, setSuppliers] = useState<SupplierRecord[]>(initialState.suppliers);
  const [shiftsList, setShiftsList] = useState<ShiftRecord[]>(initialState.shiftsList);

  const [searchQuery, setSearchQuery] = useState('');
  const [selectedProd, setSelectedProd] = useState<DemoProduct | null>(initialState.products[0] ?? null);
  const [selectedRowCode, setSelectedRowCode] = useState<string>('');
  const [customerName, setCustomerName] = useState('');
  const [paymentMethod, setPaymentMethod] = useState<'نقدي' | 'تحويل' | 'بنك / شبكة' | 'آجل'>('نقدي');
  const [invoiceDiscount, setInvoiceDiscount] = useState('0');
  const [paidInput, setPaidInput] = useState('0');
  const [customers, setCustomers] = useState<SharedCustomer[]>(initialState.customers);
  const [showReceiptModal, setShowReceiptModal] = useState(false);
  const [showLogoutConfirm, setShowLogoutConfirm] = useState(false);
  const [showQtyPrompt, setShowQtyPrompt] = useState(false);
  const [qtyPromptValue, setQtyPromptValue] = useState('2');
  const [toastMsg, setToastMsg] = useState<string | null>(null);
  const toastTimerRef = useRef<number | null>(null);
  const [orderType, setOrderType] = useState<'سفري' | 'محلي'>('محلي');
  const [pendingMealPrompt, setPendingMealPrompt] = useState<DemoProduct | null>(null);

  useEffect(() => {
    let mounted = true;
    void loadMediaFromDb().then((media) => {
      if (!mounted) return;
      if (media.logoUrl || media.heroUrl) {
        setSettings((prev) => ({
          ...prev,
          logoUrl: media.logoUrl ?? prev.logoUrl,
          heroUrl: media.heroUrl ?? prev.heroUrl,
        }));
      }
    });
    if (!initialMatchedUser && !isExplicitlyLoggedOut()) {
      void loadSessionFromDb().then((dbSession) => {
        if (!mounted || !dbSession || isExplicitlyLoggedOut() || loginInteractedRef.current) return;
        const matched = initialState.usersList.find((u) => u.id === dbSession.userId && u.active);
        if (matched) {
          setCurrentUserId(matched.id);
          const dbAllowed = buildCashierAllowedSet(initialState.settings.cashierPermissions);
          const canAccess = matched.role === 'مدير النظام' || dbAllowed.has(dbSession.activeNav);
          const targetNav = canAccess ? dbSession.activeNav : getDefaultCashierStartNav(dbAllowed);
          setActiveNav(targetNav);
          setScreenMode('main');
          saveActiveSession({ loggedIn: true, userId: matched.id, activeNav: targetNav });
        }
      });
    }
    return () => {
      mounted = false;
    };
  }, []);

  useEffect(() => {
    if (screenMode === 'main') {
      saveActiveSession({ loggedIn: true, userId: currentUserId, activeNav });
    }
  }, [screenMode, currentUserId, activeNav]);

  const [savedInvoices, setSavedInvoices] = useState<SavedInvoice[]>(initialState.savedInvoices);
  const [lastSavedInvoice, setLastSavedInvoice] = useState<SavedInvoice | null>(null);
  const [activeReceiptInvoice, setActiveReceiptInvoice] = useState<SavedInvoice | null>(null);

  const [lines, setLines] = useState<DraftLine[]>([]);

  useEffect(() => {
    saveOfflineState({
      version: 1,
      clearedForFreshStart,
      settings,
      usersList,
      products,
      categories,
      savedInvoices,
      customers,
      expenses,
      empTransactions,
      purchases,
      suppliers,
      shiftsList,
    });
  }, [
    clearedForFreshStart,
    settings,
    usersList,
    products,
    categories,
    savedInvoices,
    customers,
    expenses,
    empTransactions,
    purchases,
    suppliers,
    shiftsList,
  ]);

  useEffect(() => {
    return () => {
      if (toastTimerRef.current !== null) {
        window.clearTimeout(toastTimerRef.current);
      }
    };
  }, []);

  const showToast = (msg: string) => {
    if (toastTimerRef.current !== null) {
      window.clearTimeout(toastTimerRef.current);
    }
    setToastMsg(msg);
    toastTimerRef.current = window.setTimeout(() => {
      setToastMsg(null);
      toastTimerRef.current = null;
    }, 2800);
  };

  const handleNavigate = (navKey: string) => {
    if (!isAdmin && !cashierAllowedNavs.has(navKey)) {
      showToast('هذه الشاشة متاحة لمدير النظام فقط');
      return;
    }
    setActiveNav(navKey);
  };

  const handleToggleMainMaximize = () => {
    setIsMainMaximized((prev) => !prev);
  };

  const handleRefreshPage = () => {
    const fresh = getInitialOfflineState();
    if (fresh.usersList.length > 0) setUsersList(fresh.usersList);
    setProducts(fresh.products);
    setCategories(fresh.categories);
    setSavedInvoices(fresh.savedInvoices);
    setCustomers(fresh.customers);
    setExpenses(fresh.expenses);
    setEmpTransactions(fresh.empTransactions);
    setPurchases(fresh.purchases);
    setSuppliers(fresh.suppliers);
    setShiftsList(fresh.shiftsList);
    void loadMediaFromDb().then((media) => {
      setSettings({
        ...fresh.settings,
        logoUrl: media.logoUrl ?? fresh.settings.logoUrl,
        heroUrl: media.heroUrl ?? fresh.settings.heroUrl,
      });
    });
    setRefreshTick((t) => t + 1);
    showToast('تم تحديث الصفحة والبيانات بنجاح');
  };

  const handleUpdateSettings = (patch: Partial<SystemSettingsState>) => {
    setSettings((prev) => ({ ...prev, ...patch }));
  };

  const handleSaveCashierPermissions = (permissions: string[]) => {
    if (!isAdmin) {
      showToast('تعديل صلاحيات الكاشير متاح لمدير النظام فقط');
      return false;
    }
    const cleanPerms = Array.from(new Set(permissions));
    const nextSettings: SystemSettingsState = { ...settings, cashierPermissions: cleanPerms };
    setSettings(nextSettings);
    saveOfflineState({
      version: 1,
      clearedForFreshStart,
      settings: nextSettings,
      usersList,
      products,
      categories,
      savedInvoices,
      customers,
      expenses,
      empTransactions,
      purchases,
      suppliers,
      shiftsList,
    });
    showToast('تم حفظ صلاحيات الكاشير وتطبيقها على النظام بنجاح');
    return true;
  };

  const handleClearAllAddedData = () => {
    if (!isAdmin) {
      showToast('هذه العملية متاحة لمدير النظام فقط');
      return;
    }
    setProducts([]);
    setCategories([]);
    setSavedInvoices([]);
    setCustomers([]);
    setExpenses([]);
    setEmpTransactions([]);
    setPurchases([]);
    setSuppliers([]);
    setShiftsList([]);
    setLines([]);
    setLastSavedInvoice(null);
    setActiveReceiptInvoice(null);
    setSelectedProd(null);
    setSelectedRowCode('');
    setCustomerName('');
    setPaidInput('0');
    setInvoiceDiscount('0');
    setPaymentMethod('نقدي');
    setOrderType('محلي');
    setClearedForFreshStart(true);
    showToast('تم مسح جميع البيانات المضافة مسبقاً بنجاح — تبدأ الفواتير من 000001');
  };

  const handleExportOfflineBackup = () => {
    const payload: PersistedAppState = {
      version: 1,
      clearedForFreshStart,
      settings,
      usersList,
      products,
      categories,
      savedInvoices,
      customers,
      expenses,
      empTransactions,
      purchases,
      suppliers,
      shiftsList,
    };
    const now = new Date();
    const fileName = `AlSaeedPOS_OfflineBackup_${formatDateISO(now)}.json`;
    const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
    showToast(`تم حفظ نسخة احتياطية محلية (بدون إنترنت): ${fileName}`);
  };

  const handleImportOfflineBackup = (file: File) => {
    if (!isAdmin) {
      showToast('استعادة النسخة الاحتياطية متاحة لمدير النظام فقط');
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const parsed = JSON.parse(String(reader.result ?? '')) as Partial<PersistedAppState>;
        if (!parsed || typeof parsed !== 'object' || !Array.isArray(parsed.usersList)) {
          showToast('ملف النسخة الاحتياطية غير صالح');
          return;
        }
        if (parsed.settings) setSettings({ ...settings, ...parsed.settings });
        if (parsed.usersList.length > 0) setUsersList(parsed.usersList);
        setProducts(Array.isArray(parsed.products) ? parsed.products : []);
        setCategories(Array.isArray(parsed.categories) ? parsed.categories : []);
        setSavedInvoices(Array.isArray(parsed.savedInvoices) ? parsed.savedInvoices : []);
        setCustomers(Array.isArray(parsed.customers) ? parsed.customers : []);
        setExpenses(Array.isArray(parsed.expenses) ? parsed.expenses : []);
        setEmpTransactions(Array.isArray(parsed.empTransactions) ? parsed.empTransactions : []);
        setPurchases(Array.isArray(parsed.purchases) ? parsed.purchases : []);
        setSuppliers(Array.isArray(parsed.suppliers) ? parsed.suppliers : []);
        setShiftsList(Array.isArray(parsed.shiftsList) ? parsed.shiftsList : []);
        setClearedForFreshStart(Boolean(parsed.clearedForFreshStart));
        setLines([]);
        setLastSavedInvoice(null);
        setActiveReceiptInvoice(null);
        showToast('تمت استعادة جميع البيانات من النسخة الاحتياطية بنجاح');
      } catch {
        showToast('تعذر قراءة ملف النسخة الاحتياطية');
      }
    };
    reader.readAsText(file);
  };

  const handleChangePassword = (currentPass: string, newPass: string, confirmPass: string) => {
    if (currentPass !== currentUser.password) {
      showToast('كلمة المرور الحالية غير صحيحة');
      return false;
    }
    if (newPass.trim().length < 4) {
      showToast('يجب أن تكون كلمة المرور الجديدة 4 أحرف أو أرقام على الأقل');
      return false;
    }
    if (newPass !== confirmPass) {
      showToast('كلمة المرور الجديدة وتأكيدها غير متطابقين');
      return false;
    }
    setUsersList((prev) => prev.map((u) => (u.id === currentUser.id ? { ...u, password: newPass } : u)));
    showToast(`تم تحديث كلمة مرور «${currentUser.display}» وحفظها بنجاح`);
    return true;
  };

  const findPrimaryAdmin = () =>
    usersList.find((u) => u.id === 1 && u.role === 'مدير النظام') ??
    usersList.find((u) => u.role === 'مدير النظام') ??
    usersList.find((u) => u.username.toLowerCase() === 'admin');

  const handleUpdateAdminAccount = (payload: {
    username: string;
    display: string;
    currentPass?: string;
    newPass?: string;
    confirmPass?: string;
  }) => {
    if (!isAdmin) {
      showToast('تعديل بيانات مدير النظام متاح للمدير فقط');
      return false;
    }
    const adminAcc = findPrimaryAdmin();
    if (!adminAcc) return false;

    const cleanUsername = payload.username.trim();
    const cleanDisplay = payload.display.trim();
    if (!cleanUsername || !cleanDisplay) {
      showToast('يرجى إدخال اسم الدخول والاسم الكامل لمدير النظام');
      return false;
    }
    const duplicate = usersList.some(
      (u) => u.id !== adminAcc.id && normalizeLoginKey(u.username) === normalizeLoginKey(cleanUsername)
    );
    if (duplicate) {
      showToast('اسم الدخول هذا مستخدم لحساب آخر بالفعل');
      return false;
    }

    const wantsPasswordChange = Boolean(payload.newPass?.trim() || payload.confirmPass?.trim());
    let nextPassword = adminAcc.password;
    if (wantsPasswordChange) {
      if ((payload.currentPass ?? '') !== adminAcc.password) {
        showToast('كلمة المرور الحالية لمدير النظام غير صحيحة');
        return false;
      }
      if ((payload.newPass ?? '').trim().length < 4) {
        showToast('يجب أن تكون كلمة المرور الجديدة 4 أحرف أو أرقام على الأقل');
        return false;
      }
      if (payload.newPass !== payload.confirmPass) {
        showToast('كلمة المرور الجديدة وتأكيدها غير متطابقين');
        return false;
      }
      nextPassword = payload.newPass ?? adminAcc.password;
    }

    const nextUsers = usersList.map((u) =>
      u.id === adminAcc.id
        ? { ...u, username: cleanUsername, display: cleanDisplay, password: nextPassword }
        : u
    );
    setUsersList(nextUsers);
    saveOfflineState({
      version: 1,
      clearedForFreshStart,
      settings,
      usersList: nextUsers,
      products,
      categories,
      savedInvoices,
      customers,
      expenses,
      empTransactions,
      purchases,
      suppliers,
      shiftsList,
    });
    showToast(
      wantsPasswordChange
        ? `تم حفظ اسم مدير النظام (${cleanDisplay}) وكلمة المرور بنجاح`
        : `تم تعديل اسم مدير النظام إلى «${cleanDisplay}» وحفظه بنجاح`
    );
    return true;
  };

  const normalizeLoginKey = (val: string) =>
    val
      .trim()
      .replace(/\u0640/g, '')
      .replace(/[أإآ]/g, 'ا')
      .replace(/ى/g, 'ي')
      .replace(/ة/g, 'ه')
      .toLowerCase();

  const handleAddUser = (payload: {
    username: string;
    display: string;
    role: 'مدير النظام' | 'كاشير';
    password: string;
    confirmPassword: string;
  }) => {
    if (!isAdmin) {
      showToast('إضافة المستخدمين متاحة لمدير النظام فقط');
      return false;
    }
    let cleanUser = payload.username.trim();
    let cleanDisplay = payload.display.trim();
    if (!cleanUser && cleanDisplay) cleanUser = cleanDisplay;
    if (!cleanDisplay && cleanUser) cleanDisplay = cleanUser;

    if (!cleanUser || !cleanDisplay) {
      showToast('أدخل رقم / اسم المستخدم والاسم الكامل');
      return false;
    }
    const cleanPass = payload.password.trim();
    const cleanConfirm = payload.confirmPassword.trim();
    if (cleanPass.length < 4) {
      showToast('كلمة المرور يجب أن تكون 4 أحرف أو أرقام على الأقل');
      return false;
    }
    if (cleanPass !== cleanConfirm) {
      showToast('كلمة المرور وتأكيدها غير متطابقين');
      return false;
    }
    if (usersList.some((u) => normalizeLoginKey(u.username) === normalizeLoginKey(cleanUser))) {
      showToast('رقم / اسم المستخدم مسجل مسبقاً');
      return false;
    }
    const nextId = usersList.length > 0 ? Math.max(...usersList.map((u) => u.id)) + 1 : 1;
    const newUser: DemoUser = {
      id: nextId,
      username: cleanUser,
      display: cleanDisplay,
      role: payload.role,
      active: true,
      password: cleanPass,
    };
    const nextUsers = [...usersList, newUser];
    setUsersList(nextUsers);
    saveOfflineState({
      version: 1,
      clearedForFreshStart,
      settings,
      usersList: nextUsers,
      products,
      categories,
      savedInvoices,
      customers,
      expenses,
      empTransactions,
      purchases,
      suppliers,
      shiftsList,
    });
    showToast(`تم إضافة ${payload.role} «${cleanDisplay}» بنجاح — يمكنك الدخول بـ (${cleanUser}) أو (${cleanDisplay})`);
    return true;
  };

  const handleToggleUserActive = (userId: number) => {
    if (!isAdmin) return;
    const target = usersList.find((u) => u.id === userId);
    if (!target) return;
    const primaryAdmin = findPrimaryAdmin();
    if (primaryAdmin && target.id === primaryAdmin.id) {
      showToast('لا يمكن تعطيل حساب المدير الرئيسي');
      return;
    }
    setUsersList((prev) => prev.map((u) => (u.id === userId ? { ...u, active: !u.active } : u)));
    showToast(`تم ${target.active ? 'تعطيل' : 'تفعيل'} حساب ${target.display}`);
  };

  const handleSaveProduct = (payload: {
    editingCode: string | null;
    name: string;
    category: string;
    price: number;
    unit: string;
    stock: number;
    iconKey?: MealIconKey;
  }): string => {
    const resolvedIcon = resolveMealIconKey(payload.name, payload.category, payload.iconKey);
    const meta = getMealIconMeta(resolvedIcon);
    if (payload.editingCode) {
      setProducts((prev) =>
        prev.map((p) =>
          p.code === payload.editingCode
            ? {
                ...p,
                name: payload.name,
                category: payload.category,
                price: payload.price,
                unit: payload.unit,
                stock: payload.stock,
                iconKey: resolvedIcon,
                accent: meta.color,
              }
            : p
        )
      );
      setLines((prev) =>
        prev.map((l) =>
          l.code === payload.editingCode
            ? { ...l, name: payload.name, category: payload.category, iconKey: resolvedIcon }
            : l
        )
      );
      return payload.editingCode;
    }
    const nextCode = `IT${String(products.length + 1).padStart(4, '0')}`;
    const newItem: SharedProduct = {
      code: nextCode,
      name: payload.name,
      category: payload.category,
      price: payload.price,
      unit: payload.unit,
      stock: payload.stock,
      reorder: 10,
      active: true,
      accent: meta.color,
      iconKey: resolvedIcon,
    };
    setProducts((prev) => [...prev, newItem]);
    return nextCode;
  };

  const handleToggleProductActive = (code: string) => {
    setProducts((prev) => prev.map((p) => (p.code === code ? { ...p, active: !p.active } : p)));
  };

  const handleAdjustProductStock = (code: string, delta: number) => {
    setProducts((prev) => prev.map((p) => (p.code === code ? { ...p, stock: Math.max(0, p.stock + delta) } : p)));
  };

  const handleDeleteProduct = (code: string) => {
    setProducts((prev) => prev.filter((p) => p.code !== code));
    setLines((prev) => prev.filter((l) => l.code !== code));
  };

  const handleAddCustomer = (payload: { name: string; phone: string; address: string }) => {
    const cleanName = payload.name.trim();
    if (!cleanName) return false;
    setCustomers((prev) => {
      if (prev.some((c) => c.name.trim() === cleanName)) {
        return prev;
      }
      const nextId = prev.length > 0 ? Math.max(...prev.map((c) => c.id)) + 1 : 1;
      return [
        ...prev,
        {
          id: nextId,
          name: cleanName,
          phone: payload.phone.trim() || '770000000',
          address: payload.address.trim() || 'صنعاء',
          invoices: 0,
          total: 0,
          debt: 0,
        },
      ];
    });
    return true;
  };

  const filteredProducts = useMemo(() => {
    const activeOnly = products.filter((p) => p.active);
    const q = searchQuery.trim();
    if (!q) return activeOnly;
    return activeOnly.filter((p) => p.name.includes(q) || p.code.toLowerCase().includes(q.toLowerCase()));
  }, [searchQuery, products]);

  const nextInvoiceNo = String(savedInvoices.length + 1).padStart(6, '0');
  const subTotal = lines.reduce((acc, l) => acc + Math.max(0, l.qty * l.price - l.discount), 0);
  const discVal = Math.max(0, Number(invoiceDiscount) || 0);
  const taxableBase = Math.max(0, subTotal - discVal);
  const taxVal = settings.taxEnabled ? Math.round(taxableBase * (settings.taxRate / 100) * 100) / 100 : 0;
  const deliveryVal = settings.deliveryFeeEnabled ? settings.defaultDeliveryFee : 0;
  const netTotal = Math.max(0, taxableBase + taxVal + deliveryVal);
  const paidVal = Math.max(0, Number(paidInput) || 0);
  const remainingDue = Math.max(0, netTotal - paidVal);
  const changeAmount = Math.max(0, paidVal - netTotal);

  const createIndependentInvoiceFromCart = (): SavedInvoice | null => {
    if (lines.length === 0) {
      showToast('أضف وجبة واحدة على الأقل إلى الفاتورة أولاً');
      return null;
    }
    const cleanCustomer = customerName.trim();
    if (paymentMethod === 'آجل' && (!cleanCustomer || cleanCustomer === 'زبون نقدي')) {
      showToast('يرجى كتابة اسم العميل في الأعلى لحفظ الفاتورة الآجلة على حسابه تلقائياً');
      return null;
    }
    const now = new Date();
    const dateStr = formatDateDMY(now);
    const timeStr = formatTime24(now);
    const finalCustomer = cleanCustomer || 'زبون نقدي';
    const newInvoice: SavedInvoice = {
      no: nextInvoiceNo,
      date: dateStr,
      time: timeStr,
      customer: finalCustomer,
      cashier: currentUser.display,
      orderType,
      items: lines.map((l) => ({
        code: l.code,
        name: l.name,
        category: l.category,
        iconKey: resolveMealIconKey(l.name, l.category, l.iconKey),
        qty: l.qty,
        price: l.price,
        discount: l.discount,
      })),
      subTotal,
      discount: discVal,
      tax: taxVal,
      deliveryFee: deliveryVal,
      total: netTotal,
      paid: paidVal,
      change: changeAmount,
      remaining: remainingDue,
      method: paymentMethod,
    };
    setSavedInvoices((prev) => [...prev, newInvoice]);

    if (finalCustomer !== 'زبون نقدي') {
      setCustomers((prev) => {
        const idx = prev.findIndex((c) => c.name.trim() === finalCustomer);
        if (idx >= 0) {
          return prev.map((c, i) =>
            i === idx
              ? {
                  ...c,
                  invoices: c.invoices + 1,
                  total: c.total + netTotal,
                  debt: c.debt + remainingDue,
                }
              : c
          );
        }
        const nextId = prev.length > 0 ? Math.max(...prev.map((c) => c.id)) + 1 : 1;
        return [
          ...prev,
          {
            id: nextId,
            name: finalCustomer,
            phone: '770000000',
            address: 'صنعاء',
            invoices: 1,
            total: netTotal,
            debt: remainingDue,
          },
        ];
      });
    }

    setLastSavedInvoice(newInvoice);
    setActiveReceiptInvoice(newInvoice);
    // Start a fresh empty order immediately so separate orders never merge
    setLines([]);
    setCustomerName('');
    setInvoiceDiscount('0');
    setPaidInput('0');
    setPaymentMethod('نقدي');
    setOrderType('محلي');
    return newInvoice;
  };

  const handleSaveAndPrint = () => {
    const saved = createIndependentInvoiceFromCart();
    if (!saved) return;
    if (settings.autoPrintOnSave) {
      setShowReceiptModal(true);
      showToast(`تم حفظ الفاتورة ${saved.no} وتجهيز نسختين للطباعة (نسخة العميل + نسخة المطعم)`);
    } else {
      showToast(`تم حفظ الفاتورة المستقلة رقم ${saved.no} بنجاح`);
    }
  };

  const handlePrintCurrentOrLast = () => {
    if (lines.length > 0) {
      const saved = createIndependentInvoiceFromCart();
      if (!saved) return;
      setShowReceiptModal(true);
      showToast(`تم حفظ الفاتورة ${saved.no} وتجهيز نسختين للطباعة`);
      return;
    }
    const target = lastSavedInvoice ?? savedInvoices[savedInvoices.length - 1];
    if (!target) {
      showToast('لا توجد أصناف أو فاتورة محفوظة للطباعة');
      return;
    }
    setActiveReceiptInvoice(target);
    setShowReceiptModal(true);
  };

  const handleAddLine = (prod?: DemoProduct) => {
    const target = prod || selectedProd;
    if (!target) return;
    const resolvedIcon = resolveMealIconKey(target.name, target.category, target.iconKey);
    setLines((prev) => {
      const idx = prev.findIndex((x) => x.code === target.code);
      if (idx >= 0) {
        return prev.map((item, i) => (i === idx ? { ...item, qty: item.qty + 1, iconKey: resolvedIcon } : item));
      }
      return [
        ...prev,
        {
          code: target.code,
          name: target.name,
          category: target.category,
          iconKey: resolvedIcon,
          unit: target.unit,
          qty: 1,
          price: target.price,
          discount: 0,
        },
      ];
    });
    setSelectedRowCode(target.code);
  };

  const openMealOrderTypePrompt = (prod?: DemoProduct) => {
    const target = prod || selectedProd || filteredProducts[0] || null;
    if (!target) {
      showToast('لا توجد وجبات مضافة حالياً — أضف أصنافاً من شاشة الأصناف');
      return;
    }
    setSelectedProd(target);
    setPendingMealPrompt(target);
  };

  const confirmMealWithOrderType = (chosenType: 'سفري' | 'محلي') => {
    if (!pendingMealPrompt) return;
    setOrderType(chosenType);
    handleAddLine(pendingMealPrompt);
    showToast(`تمت إضافة «${pendingMealPrompt.name}» (${chosenType})`);
    setPendingMealPrompt(null);
  };

  const handleDeleteSelectedRow = () => {
    if (lines.length === 0) return;
    const targetCode = lines.some((l) => l.code === selectedRowCode) ? selectedRowCode : lines[lines.length - 1].code;
    setLines((prev) => prev.filter((l) => l.code !== targetCode));
    showToast('تم حذف الصنف من الفاتورة');
  };

  const handleOpenQtyModal = () => {
    const row = lines.find((l) => l.code === selectedRowCode) ?? lines[0];
    if (!row) {
      showToast('اختر صنفاً من تفاصيل الفاتورة أولاً');
      return;
    }
    setSelectedRowCode(row.code);
    setQtyPromptValue(String(row.qty));
    setShowQtyPrompt(true);
  };

  const handleApplyQtyModal = (e: React.FormEvent) => {
    e.preventDefault();
    const newQty = Math.max(1, Number(qtyPromptValue) || 1);
    setLines((prev) => prev.map((l) => (l.code === selectedRowCode ? { ...l, qty: newQty } : l)));
    setShowQtyPrompt(false);
    showToast('تم تحديث الكمية بنجاح');
  };

  const handleLoginSubmit = (e?: React.SyntheticEvent) => {
    e?.preventDefault();
    const rawTrimmed = loginUser.trim();
    const normInput = normalizeLoginKey(rawTrimmed);
    const trimmedPass = loginPass.trim();
    if (!normInput || !loginPass) {
      setLoginError('يرجى إدخال اسم المستخدم وكلمة المرور بشكل صحيح');
      return;
    }

    const identityMatches = usersList.filter(
      (u) =>
        normalizeLoginKey(u.username) === normInput ||
        normalizeLoginKey(u.display) === normInput ||
        String(u.id) === rawTrimmed
    );

    const passwordMatches = identityMatches.filter(
      (u) => u.password === loginPass || (trimmedPass.length > 0 && u.password.trim() === trimmedPass)
    );

    const matched = passwordMatches.find((u) => u.active) ?? passwordMatches[0] ?? null;

    if (!matched) {
      setLoginError('اسم المستخدم أو كلمة المرور غير صحيحة — لا يمكن الدخول إلا بكلمة مرور صحيحة');
      return;
    }
    if (!matched.active) {
      setLoginError('هذا الحساب معطل حالياً، تواصل مع مدير النظام');
      return;
    }
    setCurrentUserId(matched.id);
    setLoginError('');
    setShowMoreNav(false);
    setCustomerName('');
    const targetNav =
      matched.role === 'مدير النظام' ? 'invoices' : getDefaultCashierStartNav(cashierAllowedNavs);
    setActiveNav(targetNav);
    setScreenMode('main');
    saveActiveSession({ loggedIn: true, userId: matched.id, activeNav: targetNav });
  };

  const handleLoginExitReset = () => {
    loginInteractedRef.current = true;
    setLoginUser('');
    setLoginPass('');
    setShowLoginPassword(false);
    setLoginError('تم إلغاء الإدخال — يجب إدخال اسم المستخدم وكلمة المرور الصحيحة للدخول');
  };

  const isInvoicesScreen = activeNav === 'invoices' || activeNav === 'pos';
  const activeNavLabel = ALL_NAV_ITEMS.find((i) => i.key === activeNav)?.label ?? 'الفواتير';
  const emptyFillerRows = Math.max(0, 7 - lines.length);

  return (
    <div className="space-y-3">
      {screenMode === 'login' ? (
        /* 100% Reference-Matched Login Window */
        <div
          dir="ltr"
          className={`${
            isLoginMaximized ? 'max-w-full' : 'max-w-[1040px] mx-auto'
          } rounded-2xl overflow-hidden border-[2.5px] border-[#6B2CA0] bg-[#F7F3FC] shadow-[0_22px_54px_rgba(69,28,104,0.26)]`}
        >
          {/* Top Purple Titlebar: Left Cutlery + Title | Right Window Chrome */}
          <div className="relative bg-gradient-to-r from-[#4A1C72] via-[#672D9C] to-[#8445BA] text-white px-4 py-2 flex items-center justify-between overflow-hidden">
            <div className="pointer-events-none absolute inset-0 bg-[linear-gradient(120deg,transparent_54%,rgba(255,255,255,0.12)_54%,rgba(255,255,255,0.03)_80%,transparent_80%)]" />
            <div className="relative z-10 flex items-center gap-2.5">
              <Utensils className="w-4 h-4 text-white drop-shadow" />
              <span className="text-sm font-extrabold tracking-wide">{settings.restaurantName}</span>
            </div>

            <div className="relative z-10 flex items-center gap-1.5">
              <button
                type="button"
                onClick={() => setIsLoginMaximized((prev) => !prev)}
                title={isLoginMaximized ? 'استعادة الحجم الطبيعي' : 'تكبير النافذة'}
                className="w-7 h-5 rounded bg-white/15 hover:bg-white/30 active:scale-95 border border-white/25 flex items-center justify-center text-[11px] font-bold cursor-pointer transition-all"
              >
                {isLoginMaximized ? '❐' : '□'}
              </button>
              <button
                type="button"
                onClick={handleLoginExitReset}
                title="إغلاق"
                className="w-8 h-5 rounded bg-gradient-to-b from-[#E54B6B] to-[#C22244] hover:brightness-110 border border-[#F59AB0]/40 flex items-center justify-center text-xs font-bold shadow-sm cursor-pointer"
              >
                ✕
              </button>
            </div>
          </div>

          {/* Main Split Body: Left 56% Showcase Photo with S-Curve + Wave Banner | Right 44% Login Form */}
          <div className={`grid grid-cols-1 md:grid-cols-[1.27fr_1fr] ${isLoginMaximized ? 'min-h-[620px]' : 'min-h-[505px]'}`}>
            {/* Left Showcase Panel */}
            <div className="relative bg-[#2D1047] overflow-hidden min-h-[300px]">
              <img
                src={settings.heroUrl}
                alt={settings.restaurantName}
                loading="eager"
                decoding="sync"
                className="absolute inset-0 w-full h-full object-cover"
                referrerPolicy="no-referrer"
              />
              <div className="absolute inset-0 bg-gradient-to-t from-[#210A38]/45 via-transparent to-[#210A38]/10 pointer-events-none" />

              {/* Sweeping Concave Lavender S-Curve Divider on Right Edge */}
              <svg
                viewBox="0 0 180 520"
                preserveAspectRatio="none"
                className="pointer-events-none hidden md:block absolute top-0 bottom-0 right-0 h-full w-28 z-10"
              >
                <defs>
                  <linearGradient id="loginCurveGlow" x1="0" y1="0" x2="1" y2="0">
                    <stop offset="0%" stopColor="#FFFFFF" stopOpacity="0.28" />
                    <stop offset="55%" stopColor="#D7BFEF" stopOpacity="0.55" />
                    <stop offset="100%" stopColor="#EFE7FA" stopOpacity="0.88" />
                  </linearGradient>
                  <linearGradient id="loginCurveSolid" x1="0" y1="0" x2="1" y2="1">
                    <stop offset="0%" stopColor="#EAE0F7" />
                    <stop offset="55%" stopColor="#F4EEFB" />
                    <stop offset="100%" stopColor="#EDE4F9" />
                  </linearGradient>
                </defs>
                <path
                  d="M28,0 C112,175 112,350 28,520 L180,520 L180,0 Z"
                  fill="url(#loginCurveGlow)"
                />
                <path
                  d="M74,0 C142,175 142,350 74,520 L180,520 L180,0 Z"
                  fill="url(#loginCurveSolid)"
                />
              </svg>

              {/* Bottom-Left Deep Purple + Gold-Trimmed Curved Banner: أهلاً وسهلاً بكم */}
              <div className="absolute bottom-0 left-0 right-0 h-32 z-20 pointer-events-none">
                <svg viewBox="0 0 600 130" preserveAspectRatio="none" className="w-full h-full">
                  <defs>
                    <linearGradient id="welcomeGoldTrim" x1="0" y1="0" x2="1" y2="0">
                      <stop offset="0%" stopColor="#F5D36C" />
                      <stop offset="50%" stopColor="#E5A93B" />
                      <stop offset="100%" stopColor="#F3C969" />
                    </linearGradient>
                    <linearGradient id="welcomePurpleWave" x1="0" y1="0" x2="1" y2="1">
                      <stop offset="0%" stopColor="#4A1775" />
                      <stop offset="55%" stopColor="#5D228E" />
                      <stop offset="100%" stopColor="#3B115F" />
                    </linearGradient>
                  </defs>
                  <path d="M0,18 Q220,38 510,130 L0,130 Z" fill="url(#welcomeGoldTrim)" />
                  <path d="M0,28 Q210,48 488,130 L0,130 Z" fill="url(#welcomePurpleWave)" />
                </svg>

                <div
                  dir="rtl"
                  className="absolute bottom-4 left-6 right-28 flex items-center justify-center gap-3 text-white"
                >
                  <span className="h-[1.5px] w-14 bg-gradient-to-l from-[#E5A93B] to-transparent rounded-full" />
                  <span className="text-xl md:text-2xl font-bold tracking-wide drop-shadow-[0_2px_4px_rgba(0,0,0,0.45)]">
                    أهلاً وسهلاً بكم
                  </span>
                  <span className="h-[1.5px] w-14 bg-gradient-to-r from-[#E5A93B] to-transparent rounded-full" />
                </div>
              </div>
            </div>

            {/* Right Login Surface (Soft Radial Lavender-White Backdrop, non-form to prevent browser leak popups) */}
            <div
              dir="rtl"
              onKeyDown={(e) => {
                if (e.key === 'Enter' && !(e.target instanceof HTMLButtonElement)) {
                  handleLoginSubmit();
                }
              }}
              className="relative px-8 py-6 flex flex-col justify-between gap-4 overflow-hidden bg-[radial-gradient(circle_at_50%_35%,#FFFFFF_0%,#F4EEFB_62%,#E7DBF5_100%)]"
            >
              {/* Subtle Curved Decorative Light Waves */}
              <div className="pointer-events-none absolute -top-24 -right-24 w-72 h-72 rounded-full bg-white/45 blur-md" />
              <div className="pointer-events-none absolute -bottom-24 -left-16 w-72 h-72 rounded-full bg-[#DFCEF2]/45 blur-md" />

              {/* Top Brand Emblem + Restaurant Name + Gold-Flanked Subtitle */}
              <div className="relative z-10 text-center space-y-2 pt-1">
                {settings.logoUrl && settings.logoUrl !== DEFAULT_LOGO_IMG ? (
                  <img
                    src={settings.logoUrl}
                    alt={settings.restaurantName}
                    loading="eager"
                    decoding="sync"
                    className="w-20 h-20 rounded-full mx-auto border-2 border-[#6B2CA0] object-cover bg-white shadow-md"
                    referrerPolicy="no-referrer"
                  />
                ) : (
                  /* Custom Vector Purple & Gold Chef-Hat + Cutlery Emblem matching Reference Screenshot */
                  <svg viewBox="0 0 120 96" className="w-28 h-20 mx-auto drop-shadow-sm">
                    <defs>
                      <linearGradient id="emblemPurple" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#6B2FA0" />
                        <stop offset="100%" stopColor="#43156B" />
                      </linearGradient>
                      <linearGradient id="emblemGold" x1="0" y1="0" x2="1" y2="0">
                        <stop offset="0%" stopColor="#D8962B" />
                        <stop offset="50%" stopColor="#F3C75F" />
                        <stop offset="100%" stopColor="#E19F32" />
                      </linearGradient>
                    </defs>
                    {/* Chef Hat Outline */}
                    <path
                      d="M32,44 C24,41 22,30 29,24 C34,19 41,20 44,22 C47,12 58,9 66,13 C72,16 74,21 75,23 C81,20 90,24 91,33 C92,40 86,45 81,46"
                      fill="none"
                      stroke="url(#emblemPurple)"
                      strokeWidth="3.2"
                      strokeLinecap="round"
                    />
                    <path
                      d="M39,28 C37,33 38,38 40,42 M80,29 C82,34 81,39 79,43"
                      fill="none"
                      stroke="url(#emblemPurple)"
                      strokeWidth="2.2"
                      strokeLinecap="round"
                      opacity="0.7"
                    />
                    {/* Fork */}
                    <path
                      d="M41,38 L41,51 M45,38 L45,51 M49,38 L49,51 M41,51 C41,56 49,56 49,51 M45,55 L45,75"
                      fill="none"
                      stroke="url(#emblemPurple)"
                      strokeWidth="3.2"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    />
                    {/* Knife */}
                    <path
                      d="M59,36 C63,36 64,46 61,55 L58,55 L58,74"
                      fill="url(#emblemPurple)"
                      stroke="url(#emblemPurple)"
                      strokeWidth="2.6"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    />
                    {/* Spoon */}
                    <ellipse cx="73" cy="45" rx="6" ry="9" fill="url(#emblemPurple)" />
                    <path d="M73,53 L73,72" stroke="url(#emblemPurple)" strokeWidth="3.5" strokeLinecap="round" />
                    {/* Purple & Gold Swooshes */}
                    <path
                      d="M24,74 C44,86 67,79 84,65 C93,58 101,57 109,59 C97,62 90,69 78,76 C59,86 38,87 24,74 Z"
                      fill="url(#emblemPurple)"
                    />
                    <path
                      d="M46,85 C63,87 79,80 91,68 C99,61 106,59 114,61 C103,65 95,73 83,81 C71,88 57,89 46,85 Z"
                      fill="url(#emblemGold)"
                    />
                  </svg>
                )}

                <h3 className="text-3xl font-black text-[#4B1D73] tracking-tight">{settings.restaurantName}</h3>

                <div className="flex items-center justify-center gap-3 px-2">
                  <span className="h-[1.5px] flex-1 max-w-[60px] bg-gradient-to-l from-[#DCA23B] to-transparent" />
                  <span className="text-xs font-extrabold text-[#4B1D73] whitespace-nowrap">{settings.subtitle}</span>
                  <span className="h-[1.5px] flex-1 max-w-[60px] bg-gradient-to-r from-[#DCA23B] to-transparent" />
                </div>
              </div>

              {/* Inputs (Full Dark-Purple Frame Borders) + Eye Toggle + Matching Purple Buttons */}
              <div className="relative z-10 space-y-3 my-auto">
                <div>
                  <div
                    onClick={() => loginUserInputRef.current?.focus()}
                    className="relative flex items-center bg-white rounded-xl border-2 border-[#43156B] focus-within:border-[#2F0D4E] shadow-[0_3px_10px_rgba(67,21,107,0.14)] cursor-text"
                  >
                    <span className="pr-3.5 pl-1 text-[#43156B] shrink-0">
                      <User className="w-5 h-5" />
                    </span>
                    <div className="relative flex-1 flex items-center">
                      {!loginUser && (
                        <span className="pointer-events-none absolute inset-0 flex items-center justify-center text-sm font-bold text-[#8E82A1] select-none">
                          اسم المستخدم
                        </span>
                      )}
                      <input
                        ref={loginUserInputRef}
                        type="text"
                        dir="auto"
                        name="pos_operator_id"
                        value={loginUser}
                        onChange={(e) => {
                          loginInteractedRef.current = true;
                          setLoginUser(e.target.value);
                          if (loginError) setLoginError('');
                        }}
                        aria-label="اسم المستخدم"
                        autoComplete="off"
                        autoCorrect="off"
                        autoCapitalize="off"
                        spellCheck={false}
                        data-lpignore="true"
                        data-1p-ignore="true"
                        data-form-type="other"
                        className="w-full py-2.5 px-2 text-sm font-bold text-[#241438] text-center bg-transparent focus:outline-none"
                      />
                    </div>
                    <span className="w-9 shrink-0" aria-hidden="true" />
                  </div>
                  {(() => {
                    const q = normalizeLoginKey(loginUser);
                    if (q.length < 2) return null;
                    const exact = usersList.some(
                      (u) => u.active && (normalizeLoginKey(u.username) === q || normalizeLoginKey(u.display) === q)
                    );
                    if (exact) return null;
                    const prefixMatches = usersList.filter(
                      (u) =>
                        u.active &&
                        (normalizeLoginKey(u.username).startsWith(q) || normalizeLoginKey(u.display).startsWith(q))
                    );
                    if (prefixMatches.length === 0) return null;
                    return (
                      <div className="mt-1.5 flex flex-wrap justify-center gap-1.5">
                        {prefixMatches.slice(0, 3).map((u) => (
                          <button
                            key={u.id}
                            type="button"
                            onMouseDown={(e) => e.preventDefault()}
                            onClick={() => {
                              loginInteractedRef.current = true;
                              setLoginUser(u.username);
                              if (loginError) setLoginError('');
                              loginPassInputRef.current?.focus();
                            }}
                            className="px-2.5 py-0.5 rounded-full bg-[#EFEAF8] hover:bg-[#E3D8F3] border border-[#C7B9DC] text-[11px] font-bold text-[#461D6B] cursor-pointer transition-colors"
                          >
                            إكمال: {u.username} ({u.display})
                          </button>
                        ))}
                      </div>
                    );
                  })()}
                </div>

                <div
                  onClick={(e) => {
                    if (!(e.target instanceof HTMLButtonElement)) {
                      loginPassInputRef.current?.focus();
                    }
                  }}
                  className="relative flex items-center bg-white rounded-xl border-2 border-[#43156B] focus-within:border-[#2F0D4E] shadow-[0_3px_10px_rgba(67,21,107,0.14)] cursor-text"
                >
                  <span className="pr-3.5 pl-1 text-[#43156B] shrink-0">
                    <Lock className="w-5 h-5" />
                  </span>
                  <div className="relative flex-1 flex items-center">
                    {!loginPass && (
                      <span className="pointer-events-none absolute inset-0 flex items-center justify-center text-sm font-bold text-[#8E82A1] select-none">
                        كلمة المرور
                      </span>
                    )}
                    <input
                      ref={loginPassInputRef}
                      type="text"
                      dir="ltr"
                      name="pos_access_pin"
                      value={loginPass}
                      onChange={(e) => {
                        loginInteractedRef.current = true;
                        setLoginPass(e.target.value);
                        if (loginError) setLoginError('');
                      }}
                      aria-label="كلمة المرور"
                      autoComplete="off"
                      autoCorrect="off"
                      autoCapitalize="off"
                      spellCheck={false}
                      data-lpignore="true"
                      data-1p-ignore="true"
                      data-form-type="other"
                      className={`w-full py-2.5 px-2 text-sm font-bold text-[#241438] text-center bg-transparent focus:outline-none ${
                        showLoginPassword ? 'font-mono-tabular' : 'masked-secret-input'
                      }`}
                    />
                  </div>
                  <button
                    type="button"
                    onClick={() => setShowLoginPassword((prev) => !prev)}
                    title={showLoginPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'}
                    className="pl-3.5 pr-1 text-[#43156B] hover:text-[#2F0D4E] shrink-0 cursor-pointer transition-colors"
                  >
                    {showLoginPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                </div>

                {loginError && (
                  <div className="rounded-lg bg-[#FDECEC] border border-[#F5B7BD] px-3 py-1.5 text-center text-xs font-bold text-[#B41D2D]">
                    {loginError}
                  </div>
                )}

                <div className="space-y-2.5 pt-2">
                  <button
                    type="button"
                    onClick={() => handleLoginSubmit()}
                    className="w-full py-2.5 rounded-xl bg-gradient-to-b from-[#8546BC] via-[#622695] to-[#43156B] hover:brightness-105 active:scale-[0.99] text-white font-extrabold text-base shadow-[0_6px_16px_rgba(75,29,115,0.3)] flex items-center justify-center gap-2 transition-all cursor-pointer"
                  >
                    <LogIn className="w-4 h-4" />
                    <span>تسجيل الدخول</span>
                  </button>

                  <button
                    type="button"
                    onClick={handleLoginExitReset}
                    className="w-full py-2.5 rounded-xl bg-gradient-to-b from-[#8546BC] via-[#622695] to-[#43156B] hover:brightness-105 active:scale-[0.99] text-white font-extrabold text-sm shadow-[0_6px_16px_rgba(75,29,115,0.28)] flex items-center justify-center gap-2 transition-all cursor-pointer"
                  >
                    <LogOut className="w-4 h-4" />
                    <span>خروج</span>
                  </button>
                </div>
              </div>

              {/* Bottom Tagline + Mini Chef Emblem */}
              <div className="relative z-10 flex items-center justify-between pt-2 text-[#4B1D73]">
                <span className="text-xs font-bold text-[#5A4773]">متعة الطعام ... في أجواء مميزة</span>
                <div className="flex items-center gap-2">
                  <svg viewBox="0 0 80 64" className="w-9 h-7">
                    <path
                      d="M22,30 C16,28 15,20 20,16 C23,13 28,14 30,15 C32,8 40,6 45,9 C49,11 50,14 51,15 C55,13 61,16 62,22 C63,27 59,30 55,31"
                      fill="none"
                      stroke="#5A228A"
                      strokeWidth="2.8"
                      strokeLinecap="round"
                    />
                    <path d="M30,26 L30,48 M39,25 L39,48 M48,26 L48,46" stroke="#5A228A" strokeWidth="2.8" strokeLinecap="round" />
                    <path d="M16,50 C31,58 49,53 64,43" fill="none" stroke="#E19F32" strokeWidth="3.5" strokeLinecap="round" />
                  </svg>
                  <span className="h-1 w-10 rounded-full bg-gradient-to-r from-[#E5A93B] to-[#F3C969]" />
                </div>
              </div>
            </div>
            </div>
        </div>
      ) : (
        /* Main Desktop Shell: Top Full-Width Arched Banner + Side Control Panel ALWAYS on Left + Main Workspace on Right */
        <div className={isMainMaximized ? 'fixed inset-2 z-40 overflow-auto' : 'overflow-x-auto'}>
          <div
            className={`${
              isMainMaximized ? 'w-full min-h-full' : 'min-w-[960px]'
            } relative border-2 border-[#632C91] rounded-xl overflow-hidden bg-gradient-to-b from-[#F8F5FC] to-[#E9DFF5] shadow-md flex flex-col`}
          >
            {/* Row 0: Purple Gradient Window Titlebar (Matches Reference Image: Title on Left, Chrome on Right) */}
            <div className="bg-gradient-to-r from-[#451C68] via-[#572680] to-[#7339A3] text-white px-4 py-1.5 flex items-center justify-between">
              <div className="flex items-center gap-1.5">
                <button
                  type="button"
                  onClick={() => setShowLogoutConfirm(true)}
                  className="w-7 h-5 rounded bg-[#D63344] hover:bg-[#B41D2D] flex items-center justify-center text-xs font-bold cursor-pointer"
                  title="إغلاق"
                >
                  ✕
                </button>
                <button
                  type="button"
                  onClick={handleToggleMainMaximize}
                  className="w-7 h-5 rounded bg-white/20 hover:bg-white/30 active:scale-95 border border-white/20 flex items-center justify-center text-xs font-bold cursor-pointer transition-all"
                  title={isMainMaximized ? 'استعادة الحجم الطبيعي' : 'تكبير النافذة'}
                >
                  {isMainMaximized ? '❐' : '□'}
                </button>
                <button
                  type="button"
                  onClick={() => setIsMainMaximized(false)}
                  className="w-7 h-5 rounded bg-white/20 hover:bg-white/30 active:scale-95 border border-white/20 flex items-center justify-center text-xs font-bold cursor-pointer transition-all"
                  title="استعادة العرض القياسي"
                >
                  ─
                </button>
              </div>

              <div className="flex items-center gap-2">
                <span className="text-sm font-bold">{activeNavLabel}</span>
                <Utensils className="w-4 h-4 text-white/90" />
              </div>
            </div>

            {/* Toast Overlay */}
            {toastMsg && (
              <div className="absolute top-11 left-1/2 -translate-x-1/2 z-40 bg-[#1E8449] text-white px-4 py-1.5 rounded-lg shadow-lg text-xs font-bold">
                ✓ {toastMsg}
              </div>
            )}

              <>
                {/* Row 1: Full-Width Arched Restaurant Banner (Matches Reference Image Header Exactly) */}
                <div className="relative bg-gradient-to-l from-[#EBE1F7] via-[#F9F6FD] to-[#ECE2F8] border-b border-[#D5C8E6] min-h-[126px] overflow-hidden">
                  {/* Arched Left Restaurant Photo */}
                  <div className="absolute left-0 top-0 bottom-0 w-[35%] overflow-hidden rounded-br-[135px] border-r-2 border-[#C7B9DC]">
                    <img
                      src={settings.heroUrl}
                      alt={settings.restaurantName}
                      loading="eager"
                      decoding="sync"
                      className="w-full h-full object-cover"
                      referrerPolicy="no-referrer"
                    />
                    <div className="absolute inset-0 bg-gradient-to-r from-[#220E38]/15 to-transparent" />
                  </div>

                  {/* Right Logo + Center Title + Bottom Docked 4 Info Cards */}
                  <div className="relative z-10 px-4 py-2 flex flex-col justify-between min-h-[126px]">
                    {/* Top Row: Right Logo & Center Title */}
                    <div className="flex items-center justify-between">
                      <div className="flex items-center gap-3">
                        <img
                          src={settings.logoUrl}
                          alt={settings.restaurantName}
                          loading="eager"
                          decoding="sync"
                          className="w-14 h-14 rounded-full border-2 border-[#632C91] object-cover bg-white shadow-sm"
                          referrerPolicy="no-referrer"
                        />
                      </div>

                      <div className="text-center mx-auto">
                        <h2 className="text-2xl font-extrabold text-[#461D6B] leading-tight">{settings.restaurantName}</h2>
                        <div className="inline-block mt-0.5 px-6 py-0.5 rounded-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-[11px] font-bold shadow-sm">
                          {settings.subtitle}
                        </div>
                      </div>

                      <div className="w-[31%]" />
                    </div>

                    {/* Bottom Docked Info Strip (التاريخ | الوقت | الكاشير | اسم الزبون + زر تحديث صغير) */}
                    <div className="flex items-center justify-start gap-2 mt-2 flex-wrap">
                      <LiveDateTimeCards />

                      <div className="bg-[#F7F3FC]/95 border border-[#C7B9DC] rounded-lg px-3 py-1 flex items-center gap-2 shadow-sm">
                        <User className="w-4 h-4 text-[#461D6B]" />
                        <div className="text-center leading-tight">
                          <div className="text-[10px] font-bold text-[#461D6B]">{currentUser.role}</div>
                          <div className="text-[11px] font-extrabold text-[#241438]">{currentUser.display}</div>
                        </div>
                      </div>

                      {isInvoicesScreen && (
                        <div className="bg-[#F7F3FC]/95 border border-[#C7B9DC] rounded-lg px-3 py-1 flex items-center gap-2 shadow-sm">
                          <User className="w-4 h-4 text-[#461D6B]" />
                          <span className="text-xs font-bold text-[#461D6B]">اسم الزبون :</span>
                          <div className="bg-white border border-[#C7B9DC] rounded px-2 py-0.5 flex items-center gap-1">
                            <input
                              name="manual_customer_name"
                              autoComplete="off"
                              value={customerName}
                              onChange={(e) => setCustomerName(e.target.value)}
                              placeholder="اكتب اسم الزبون..."
                              className="w-28 text-xs font-bold text-[#241438] bg-transparent placeholder:text-[#8E82A1] focus:outline-none"
                            />
                            {customerName && (
                              <button
                                type="button"
                                onClick={() => setCustomerName('')}
                                className="text-[#65577A] hover:text-[#D63344]"
                                title="مسح"
                              >
                                <X className="w-3.5 h-3.5" />
                              </button>
                            )}
                          </div>
                        </div>
                      )}

                      <button
                        type="button"
                        onClick={handleRefreshPage}
                        title="تحديث الصفحة والبيانات"
                        className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:brightness-110 active:scale-95 text-white border border-[#8B56BA] rounded-lg px-2.5 py-1.5 flex items-center gap-1 text-[11px] font-bold shadow-sm cursor-pointer transition-all"
                      >
                        <RefreshCw className="w-3.5 h-3.5" />
                        <span>تحديث</span>
                      </button>
                    </div>
                  </div>
                </div>

                {/* Row 2: Body — Right = Main Workspace (1fr) | Left = Control Panel Sidebar (195px, NEVER centered!) */}
                <div className="flex-1 grid grid-cols-[1fr_195px]">
              {/* Column 1 (RTL Right): Main Workspace */}
              <div className="flex flex-col min-w-0">
                {isInvoicesScreen ? (
                  /* EXACT INVOICES PAGE MATCHING REFERENCE IMAGE */
                  <div className="p-2.5 space-y-2.5 flex-1 flex flex-col">
                    {/* Upper Split: Right = تفاصيل الفاتورة | Left = بحث عن وجبة */}
                    <div className="grid grid-cols-[1.45fr_1fr] gap-2.5 flex-1">
                      {/* Right: تفاصيل الفاتورة (Dark Purple Frame & Dividers) */}
                      <div className="bg-white border-[2px] border-[#4A1C72] rounded-xl overflow-hidden flex flex-col shadow-sm">
                        <div className="bg-gradient-to-l from-[#451C68] via-[#572680] to-[#7339A3] text-white px-3.5 py-2 flex items-center justify-between gap-2 border-b-[1.5px] border-[#3C1361]">
                          <div className="flex items-center gap-2">
                            <ShoppingCart className="w-4 h-4" />
                            <span className="text-sm font-bold">تفاصيل الفاتورة</span>
                          </div>
                          <div className="flex items-center gap-2">
                            <button
                              type="button"
                              onClick={() => setOrderType((prev) => (prev === 'محلي' ? 'سفري' : 'محلي'))}
                              title="اضغط للتبديل بين محلي وسفري"
                              className={`px-2.5 py-0.5 rounded text-[11px] font-extrabold border transition-colors ${
                                orderType === 'سفري'
                                  ? 'bg-[#F2C94C] text-[#241438] border-white/60'
                                  : 'bg-white/15 text-white border-white/40 hover:bg-white/25'
                              }`}
                            >
                              نوع الطلب: {orderType}
                            </button>
                            <span className="font-mono-tabular text-xs font-bold text-[#F2C94C]">{nextInvoiceNo}</span>
                          </div>
                        </div>

                        <div className="flex-1 overflow-auto">
                          <table className="w-full text-xs border-collapse">
                            <thead className="bg-[#E3D8F3] text-[#241438] font-bold border-b-[1.5px] border-[#5B2889]">
                              <tr>
                                <th className="py-2 px-2 text-center border-l border-[#8D68BA] w-10">م</th>
                                <th className="py-2 px-2 text-center border-l border-[#8D68BA]">الوجبة</th>
                                <th className="py-2 px-2 text-center border-l border-[#8D68BA] w-16">الكمية</th>
                                <th className="py-2 px-2 text-center border-l border-[#8D68BA] w-20">السعر</th>
                                <th className="py-2 px-2 text-center border-l border-[#8D68BA] w-16">الخصم</th>
                                <th className="py-2 px-2 text-center w-24">الإجمالي</th>
                              </tr>
                            </thead>
                            <tbody>
                              {lines.map((l, idx) => {
                                const isSel = l.code === selectedRowCode;
                                return (
                                  <tr
                                    key={l.code}
                                    onClick={() => setSelectedRowCode(l.code)}
                                    className={`cursor-pointer border-b border-[#B79AD9] transition-colors ${
                                      isSel ? 'bg-[#EFEAF8]' : 'bg-white hover:bg-[#FAF7FE]'
                                    }`}
                                  >
                                    <td className="py-2 px-2 text-center font-mono-tabular font-bold border-l border-[#B79AD9]">
                                      {idx + 1}
                                    </td>
                                    <td className="py-2 px-2 font-bold text-[#241438] border-l border-[#B79AD9]">
                                      <div className="flex items-center justify-center gap-1.5">
                                        <MealIconBadge name={l.name} category={l.category} iconKey={l.iconKey} size="xs" />
                                        <span className="truncate">{l.name}</span>
                                      </div>
                                    </td>
                                    <td className="py-2 px-2 text-center font-mono-tabular font-bold border-l border-[#B79AD9]">
                                      {l.qty}
                                    </td>
                                    <td className="py-2 px-2 text-center font-mono-tabular font-bold border-l border-[#B79AD9]">
                                      {l.price}
                                    </td>
                                    <td className="py-2 px-2 text-center font-mono-tabular border-l border-[#B79AD9]">
                                      {l.discount}
                                    </td>
                                    <td className="py-2 px-2 text-center font-mono-tabular font-extrabold text-[#241438]">
                                      {l.qty * l.price - l.discount}
                                    </td>
                                  </tr>
                                );
                              })}
                              {Array.from({ length: emptyFillerRows }).map((_, idx) => (
                                <tr key={`empty-${idx}`} className="border-b border-[#CDB8E8] h-[33px] bg-white">
                                  <td className="border-l border-[#CDB8E8]" />
                                  <td className="border-l border-[#CDB8E8]" />
                                  <td className="border-l border-[#CDB8E8]" />
                                  <td className="border-l border-[#CDB8E8]" />
                                  <td className="border-l border-[#CDB8E8]" />
                                  <td />
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      </div>

                      {/* Left: بحث عن وجبة */}
                      <div className="bg-white border-[1.5px] border-[#5B2889] rounded-xl overflow-hidden flex flex-col shadow-sm">
                        <div className="bg-gradient-to-l from-[#451C68] via-[#572680] to-[#7339A3] text-white px-3.5 py-2 flex items-center justify-center gap-2 border-b-[1.5px] border-[#3C1361]">
                          <Search className="w-4 h-4" />
                          <span className="text-sm font-bold">بحث عن وجبة</span>
                        </div>

                        <div className="p-2 flex-1 flex flex-col gap-2">
                          <div className="flex items-center gap-1.5">
                            <input
                              value={searchQuery}
                              onChange={(e) => setSearchQuery(e.target.value)}
                              placeholder="اكتب اسم الوجبة ..."
                              className="flex-1 border border-[#9E7BC7] rounded-lg px-3 py-1.5 text-xs bg-white focus:outline-none focus:border-[#4A1C72]"
                            />
                            <button
                              type="button"
                              onClick={() => filteredProducts[0] && openMealOrderTypePrompt(filteredProducts[0])}
                              className="w-8 h-8 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white flex items-center justify-center shadow-sm"
                              title="بحث وإضافة"
                            >
                              <Search className="w-4 h-4" />
                            </button>
                          </div>

                          <div className="flex-1 border border-[#9E7BC7] rounded-lg overflow-y-auto max-h-[250px] divide-y divide-[#CDB8E8]">
                            {filteredProducts.length === 0 ? (
                              <div className="py-10 px-4 text-center text-xs font-bold text-[#65577A]">
                                {products.length === 0
                                  ? 'لا توجد وجبات مضافة حالياً — أضف أصنافاً جديدة من شاشة الأصناف'
                                  : 'لا توجد وجبات مطابقة لنتيجة البحث'}
                              </div>
                            ) : (
                              filteredProducts.map((p) => {
                                const isSel = selectedProd?.code === p.code;
                                return (
                                  <button
                                    key={p.code}
                                    type="button"
                                    onClick={() => openMealOrderTypePrompt(p)}
                                    className={`w-full px-2.5 py-1.5 flex items-center justify-between text-xs transition-colors ${
                                      isSel ? 'bg-[#DDD0F0]' : 'bg-white hover:bg-[#F5F0FB]'
                                    }`}
                                  >
                                    <div className="flex items-center gap-2.5">
                                      <MealIconBadge name={p.name} category={p.category} iconKey={p.iconKey} size="md" />
                                      <span className="font-bold text-[#241438] text-[13px]">{p.name}</span>
                                    </div>
                                    <span className="font-mono-tabular font-extrabold text-[#241438] text-[13px]">{p.price}</span>
                                  </button>
                                );
                              })
                            )}
                          </div>
                        </div>
                      </div>
                    </div>

                    {/* Lower 3-Panel Split: Right = طرق الدفع | Center = Totals Summary | Left = Action Buttons */}
                    <div className="grid grid-cols-[1.05fr_0.82fr_1.12fr] gap-2.5">
                      {/* Right: طرق الدفع */}
                      <div className="bg-white border-[1.5px] border-[#5B2889] rounded-xl overflow-hidden flex flex-col shadow-sm">
                        <div className="bg-gradient-to-l from-[#451C68] via-[#572680] to-[#7339A3] text-white px-3 py-1.5 flex items-center justify-center gap-2 border-b-[1.5px] border-[#3C1361]">
                          <CreditCard className="w-4 h-4" />
                          <span className="text-xs font-bold">طرق الدفع</span>
                        </div>
                        <div className="p-2.5 flex-1 flex flex-col justify-between gap-2">
                          <div className="grid grid-cols-4 gap-1.5">
                            {(
                              [
                                { label: 'نقدي' as const, icon: Banknote },
                                { label: 'تحويل' as const, icon: ArrowLeftRight },
                                { label: 'بنك / شبكة' as const, icon: Landmark },
                                { label: 'آجل' as const, icon: Clock },
                              ]
                            ).map((pm) => {
                              const PmIcon = pm.icon;
                              const active = paymentMethod === pm.label;
                              return (
                                <button
                                  key={pm.label}
                                  type="button"
                                  onClick={() => {
                                    setPaymentMethod(pm.label);
                                    if (pm.label === 'آجل') {
                                      setPaidInput('0');
                                      if (!customerName.trim() || customerName.trim() === 'زبون نقدي') {
                                        showToast('اكتب اسم العميل في الأعلى لتفعيل حسابه الآجل تلقائياً');
                                      } else {
                                        showToast(`تم تفعيل الدفع آجل لحساب العميل: ${customerName.trim()}`);
                                      }
                                    } else if (paidInput === '0' || Number(paidInput) === 0) {
                                      setPaidInput(String(netTotal));
                                    }
                                  }}
                                  className={`py-2 px-1 rounded-lg border text-center flex flex-col items-center justify-center gap-1 transition-all ${
                                    active
                                      ? pm.label === 'آجل'
                                        ? 'bg-gradient-to-b from-[#D97706] to-[#B45309] text-white border-[#B45309] shadow'
                                        : 'bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white border-[#471C6E] shadow'
                                      : 'bg-[#F8F5FC] text-[#241438] border-[#9E7BC7] hover:bg-[#EFEAF8]'
                                  }`}
                                >
                                  <PmIcon className={`w-4 h-4 ${active ? 'text-white' : 'text-[#461D6B]'}`} />
                                  <span className="text-[11px] font-bold whitespace-nowrap">{pm.label}</span>
                                </button>
                              );
                            })}
                          </div>

                          {paymentMethod === 'آجل' && (
                            <div className="text-[10.5px] font-bold px-2 py-1 rounded bg-amber-50 border border-amber-300 text-amber-900 text-center">
                              {customerName.trim() && customerName.trim() !== 'زبون نقدي'
                                ? `✓ مفعّل آجل على حساب العميل: ${customerName.trim()}`
                                : '⚠ اكتب اسم العميل في الأعلى لربط الآجل بحسابه'}
                            </div>
                          )}

                          <div className="space-y-1.5 text-xs">
                            <div className="flex items-center gap-2">
                              <span className="w-16 font-bold text-[#241438]">المدفوع :</span>
                              <input
                                value={paidInput}
                                onChange={(e) => setPaidInput(toEnglishDigits(e.target.value))}
                                className="flex-1 border border-[#9E7BC7] rounded-md px-2 py-1 text-center font-mono-tabular font-extrabold text-sm bg-white focus:outline-none focus:border-[#4A1C72]"
                              />
                            </div>
                            <div className="flex items-center gap-2">
                              <span className="w-16 font-bold text-[#241438]">
                                {remainingDue > 0 ? 'المستحق :' : 'المتبقي :'}
                              </span>
                              <div
                                className={`flex-1 border rounded-md px-2 py-1 text-center font-mono-tabular font-extrabold text-sm ${
                                  remainingDue > 0
                                    ? 'bg-[#FDECEC] border-[#F5B7BD] text-[#B41D2D]'
                                    : 'bg-[#D9F2DC] border-[#A5D9AC] text-[#145A28]'
                                }`}
                              >
                                {remainingDue > 0 ? remainingDue : changeAmount}
                              </div>
                            </div>
                          </div>
                        </div>
                      </div>

                      {/* Center: Totals Summary Card (Dark Purple Outer Frame & Row Dividers) */}
                      <div className="bg-white border-[2px] border-[#4A1C72] rounded-xl p-2.5 flex flex-col justify-between shadow-sm text-xs">
                        <div className="flex items-center justify-between border-b border-[#8D68BA] pb-1.5 px-1">
                          <span className="font-bold text-[#241438]">الإجمالي :</span>
                          <span className="font-mono-tabular font-extrabold text-sm text-[#241438]">
                            {settings.currency ? `${subTotal} ${settings.currency}` : subTotal}
                          </span>
                        </div>
                        <div className="flex items-center justify-between border-b border-[#8D68BA] py-1.5 px-1">
                          <span className="font-bold text-[#241438]">الخصم :</span>
                          <input
                            value={invoiceDiscount}
                            onChange={(e) => setInvoiceDiscount(toEnglishDigits(e.target.value))}
                            className="w-16 border border-[#7D50B0] rounded px-1.5 py-0.5 text-left font-mono-tabular font-extrabold text-sm bg-white focus:outline-none focus:border-[#4A1C72]"
                          />
                        </div>
                        <div className="flex items-center justify-between py-1.5 px-1">
                          <span className="font-bold text-[#241438]">
                            الضريبة ({settings.taxEnabled ? settings.taxRate : 0}%) :
                          </span>
                          <span className="font-mono-tabular font-extrabold text-sm text-[#241438]">{taxVal}</span>
                        </div>
                        {settings.deliveryFeeEnabled && (
                          <div className="flex items-center justify-between border-t border-[#8D68BA] py-1 px-1">
                            <span className="font-bold text-[#241438]">التوصيل :</span>
                            <span className="font-mono-tabular font-extrabold text-sm text-[#241438]">{deliveryVal}</span>
                          </div>
                        )}
                        <div className="bg-gradient-to-l from-[#451C68] via-[#572680] to-[#7339A3] text-white rounded-lg px-3 py-2 flex items-center justify-between shadow border border-[#3C1361]">
                          <span className="font-bold text-sm">الصافي :</span>
                          <span className="font-mono-tabular font-extrabold text-base">
                            {settings.currency ? `${netTotal} ${settings.currency}` : netTotal}
                          </span>
                        </div>
                      </div>

                      {/* Left: 2x3 + 1 Action Pad */}
                      <div className="bg-white border-[1.5px] border-[#5B2889] rounded-xl p-2 flex flex-col justify-between gap-1.5 shadow-sm">
                        <div className="grid grid-cols-3 gap-1.5 flex-1">
                          <button
                            type="button"
                            onClick={() => openMealOrderTypePrompt()}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <Plus className="w-4 h-4" />
                            <span className="text-[11px] font-bold">إضافة صنف</span>
                          </button>
                          <button
                            type="button"
                            onClick={handlePrintCurrentOrLast}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <Printer className="w-4 h-4" />
                            <span className="text-[11px] font-bold">طباعة الفاتورة</span>
                          </button>
                          <button
                            type="button"
                            onClick={handleSaveAndPrint}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <Save className="w-4 h-4" />
                            <span className="text-[11px] font-bold">حفظ وطباعة</span>
                          </button>

                          <button
                            type="button"
                            onClick={() => {
                              setLines([]);
                              setCustomerName('');
                              setInvoiceDiscount('0');
                              setPaidInput('0');
                              showToast('تم فتح فاتورة جديدة');
                            }}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <FileText className="w-4 h-4" />
                            <span className="text-[11px] font-bold">فاتورة جديدة</span>
                          </button>
                          <button
                            type="button"
                            onClick={handleDeleteSelectedRow}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <Trash2 className="w-4 h-4" />
                            <span className="text-[11px] font-bold">حذف الصنف</span>
                          </button>
                          <button
                            type="button"
                            onClick={handleOpenQtyModal}
                            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white rounded-lg p-1.5 flex flex-col items-center justify-center gap-0.5 shadow-sm"
                          >
                            <Edit3 className="w-4 h-4" />
                            <span className="text-[11px] font-bold">تعديل الكمية</span>
                          </button>
                        </div>

                        <button
                          type="button"
                          onClick={() => handleNavigate('invoices-archive')}
                          className="w-full py-2 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] hover:opacity-95 text-white text-xs font-bold flex items-center justify-center gap-2 shadow-sm"
                        >
                          <Search className="w-4 h-4" />
                          <span>البحث عن فاتورة</span>
                        </button>
                      </div>
                    </div>
                  </div>
                ) : activeNav === 'welcome' ? (
                  /* Clean Restaurant Showcase Card */
                  <div className="p-3 flex-1 flex flex-col">
                    <div className="relative flex-1 min-h-[340px] rounded-xl overflow-hidden border border-[#D5C8E6] shadow-sm">
                      <img
                        src={settings.heroUrl}
                        alt={settings.restaurantName}
                        loading="eager"
                        decoding="sync"
                        className="absolute inset-0 w-full h-full object-cover"
                        referrerPolicy="no-referrer"
                      />
                      <div className="absolute inset-0 bg-gradient-to-t from-[#220E38]/85 via-[#220E38]/25 to-transparent" />
                      <div className="relative z-10 h-full flex items-end p-5 text-white">
                        <div>
                          <h4 className="text-2xl font-extrabold">{settings.restaurantName}</h4>
                          <p className="text-sm font-bold text-[#F2C94C]">{settings.subtitle} | نظام كاشير سريع وذكي لإدارة مبيعات المطعم</p>
                        </div>
                      </div>
                    </div>
                  </div>
                ) : (
                  <WpfSubScreens
                    key={`subscreen-${refreshTick}`}
                    activeNav={activeNav}
                    showToast={showToast}
                    onOpenReceipt={() => {
                      const target = lastSavedInvoice ?? savedInvoices[savedInvoices.length - 1] ?? null;
                      setActiveReceiptInvoice(target);
                      setShowReceiptModal(true);
                    }}
                    savedInvoices={savedInvoices}
                    onReprintInvoice={(inv) => {
                      setActiveReceiptInvoice(inv);
                      setShowReceiptModal(true);
                    }}
                    products={products}
                    onSaveProduct={handleSaveProduct}
                    onToggleProductActive={handleToggleProductActive}
                    onAdjustProductStock={handleAdjustProductStock}
                    onDeleteProduct={handleDeleteProduct}
                    categories={categories}
                    setCategories={setCategories}
                    expenses={expenses}
                    setExpenses={setExpenses}
                    empTransactions={empTransactions}
                    setEmpTransactions={setEmpTransactions}
                    purchases={purchases}
                    setPurchases={setPurchases}
                    suppliers={suppliers}
                    setSuppliers={setSuppliers}
                    shiftsList={shiftsList}
                    setShiftsList={setShiftsList}
                    customers={customers}
                    onAddCustomer={handleAddCustomer}
                    settings={settings}
                    onUpdateSettings={handleUpdateSettings}
                    onChangePassword={handleChangePassword}
                    onUpdateAdminAccount={handleUpdateAdminAccount}
                    onSaveCashierPermissions={handleSaveCashierPermissions}
                    currentUser={currentUser}
                    usersList={usersList}
                    onAddUser={handleAddUser}
                    onToggleUserActive={handleToggleUserActive}
                    onClearAllAddedData={handleClearAllAddedData}
                    onExportOfflineBackup={handleExportOfflineBackup}
                    onImportOfflineBackup={handleImportOfflineBackup}
                  />
                )}
              </div>

              {/* Column 2 (Visual Left Side): Control Panel Sidebar (لوحة التحكم - ALWAYS on the Left Side) */}
              <aside className="bg-gradient-to-b from-[#FAF7FE] to-[#EAE0F6] border-r border-[#D5C8E6] p-2.5 flex flex-col justify-between gap-2">
                <div className="space-y-1.5">
                  {PRIMARY_SIDEBAR_ITEMS.filter((item) => isAdmin || cashierAllowedNavs.has(item.key)).map((item) => {
                    const Icon = item.icon;
                    const active = activeNav === item.key || (item.key === 'invoices' && activeNav === 'pos');
                    return (
                      <button
                        key={item.key}
                        type="button"
                        onClick={() => handleNavigate(item.key)}
                        className={`w-full py-2 px-3 rounded-lg text-xs font-bold transition-all flex items-center justify-between border shadow-sm ${
                          active
                            ? 'bg-[#361554] text-white border-[#F2C94C]'
                            : 'bg-gradient-to-b from-[#7B42AD] via-[#5E2A8C] to-[#461C6D] hover:opacity-95 text-white border-[#8B56BA]'
                        }`}
                      >
                        <span>{item.label}</span>
                        <Icon className="w-4 h-4 shrink-0" />
                      </button>
                    );
                  })}

                  <button
                    type="button"
                    onClick={() => setShowMoreNav((v) => !v)}
                    className="w-full py-1.5 px-2.5 rounded-lg text-[11px] font-bold bg-white border border-[#C7B9DC] text-[#461D6B] hover:bg-[#EFEAF8] flex items-center justify-between"
                  >
                    <span>باقي الأقسام</span>
                    {showMoreNav ? <ChevronUp className="w-3.5 h-3.5" /> : <ChevronDown className="w-3.5 h-3.5" />}
                  </button>

                  {showMoreNav && (
                    <div className="space-y-1 max-h-[155px] overflow-y-auto pl-0.5">
                      {EXTRA_SIDEBAR_ITEMS.filter((item) => isAdmin || cashierAllowedNavs.has(item.key)).map((item) => {
                        const Icon = item.icon;
                        const active = activeNav === item.key;
                        return (
                          <button
                            key={item.key}
                            type="button"
                            onClick={() => handleNavigate(item.key)}
                            className={`w-full py-1.5 px-2.5 rounded-md text-[11px] font-bold flex items-center justify-between border ${
                              active
                                ? 'bg-[#361554] text-white border-[#F2C94C]'
                                : 'bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white border-[#8B56BA]'
                            }`}
                          >
                            <span>{item.label}</span>
                            <Icon className="w-3.5 h-3.5 shrink-0" />
                          </button>
                        );
                      })}
                    </div>
                  )}

                  <button
                    type="button"
                    onClick={() => setShowLogoutConfirm(true)}
                    className="w-full py-2 px-3 rounded-lg text-xs font-bold bg-gradient-to-b from-[#7B42AD] via-[#5E2A8C] to-[#461C6D] hover:opacity-95 text-white border border-[#8B56BA] flex items-center justify-between shadow-sm"
                  >
                    <span>تسجيل الخروج</span>
                    <LogOut className="w-4 h-4 shrink-0" />
                  </button>
                </div>

                {/* Bottom Promo Card: تذييل / شكراً لزيارتكم */}
                <div className="rounded-xl overflow-hidden border border-[#B49AD8] shadow-sm bg-white">
                  <div className="bg-gradient-to-l from-[#451C68] via-[#572680] to-[#7339A3] py-3 px-2 text-center">
                    <div className="text-white font-extrabold text-sm">{settings.receiptFooter || 'شكراً لزيارتكم'}</div>
                    <div className="w-20 h-0.5 bg-[#F2C94C] mx-auto mt-1 rounded-full" />
                  </div>
                  <img
                    src={settings.heroUrl}
                    alt={settings.restaurantName}
                    loading="eager"
                    decoding="sync"
                    className="w-full h-24 object-cover"
                    referrerPolicy="no-referrer"
                  />
                </div>
              </aside>
            </div>

            {/* Row 3: Bottom Purple Status Bar */}
            <div className="bg-gradient-to-r from-[#451C68] via-[#572680] to-[#7339A3] text-white px-4 py-1.5 text-[11px] flex items-center justify-between">
              <span className="font-semibold">نظام كاشير سريع وذكي لإدارة مبيعات المطعم</span>
              <div className="inline-flex items-center gap-1.5 px-3 py-0.5 rounded-full bg-white/15 border border-[#F2C94C]/80 text-[#FFF8DB] font-bold shadow-sm">
                <span className="w-1.5 h-1.5 rounded-full bg-[#F2C94C]" />
                <span>برمجة وتصميم المهندس / زكريا</span>
              </div>
            </div>
            </>
          </div>
        </div>
      )}

      {/* Quantity Edit Modal */}
      {showQtyPrompt && (
        <div className="fixed inset-0 z-50 bg-black/50 flex items-center justify-center p-4">
          <form onSubmit={handleApplyQtyModal} className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-xs w-full overflow-hidden shadow-xl">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2 flex items-center justify-between">
              <span className="font-bold text-xs">تعديل الكمية</span>
              <button type="button" onClick={() => setShowQtyPrompt(false)} className="w-6 h-5 rounded bg-[#D63344] text-xs font-bold">✕</button>
            </div>
            <div className="p-4 space-y-3">
              <label className="block text-xs font-bold text-[#241438]">الكمية الجديدة:</label>
              <input
                autoFocus
                value={qtyPromptValue}
                onChange={(e) => setQtyPromptValue(toEnglishDigits(e.target.value))}
                className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-sm font-mono-tabular font-bold text-center bg-white"
              />
              <div className="flex gap-2">
                <button type="submit" className="flex-1 py-2 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold">حفظ</button>
                <button type="button" onClick={() => setShowQtyPrompt(false)} className="flex-1 py-2 rounded-lg bg-white border border-[#632C91] text-[#632C91] text-xs font-bold">إلغاء</button>
              </div>
            </div>
          </form>
        </div>
      )}

      {/* Thermal Receipt Preview Modal — Prints 2 Consecutive Copies (نسخة العميل + نسخة المطعم) */}
      {showReceiptModal && (() => {
        const receiptInv: SavedInvoice = activeReceiptInvoice ??
          lastSavedInvoice ??
          savedInvoices[savedInvoices.length - 1] ?? {
            no: toEnglishDigits(nextInvoiceNo),
            date: formatDateDMY(new Date()),
            time: formatTime24(new Date()),
            customer: customerName.trim() || 'زبون نقدي',
            cashier: currentUser.display,
            orderType,
            items: lines.map((l) => ({ code: l.code, name: l.name, qty: l.qty, price: l.price, discount: l.discount })),
            subTotal,
            discount: discVal,
            tax: taxVal,
            deliveryFee: deliveryVal,
            total: netTotal,
            paid: paidVal,
            change: changeAmount,
            remaining: remainingDue,
            method: paymentMethod,
          };

        const is58 = settings.paperWidth === '58mm';

        const renderCopySlip = (copyTitle: string) => (
          <div
            className={`mx-auto bg-white border border-dashed border-[#8B7FA0] rounded-lg text-[#1A1325] space-y-2 ${
              is58 ? 'max-w-[238px] p-3 text-[10.5px]' : 'max-w-[310px] p-4 text-xs'
            }`}
          >
            <div className="text-center space-y-1">
              <div className="inline-block border border-[#241438] text-[#241438] font-extrabold text-[10px] px-2.5 py-0.5 rounded">
                {copyTitle}
              </div>
              {settings.logoUrl && (
                <img
                  src={settings.logoUrl}
                  alt="شعار"
                  className="w-11 h-11 rounded-full mx-auto object-cover border border-[#D5C8E6]"
                  referrerPolicy="no-referrer"
                />
              )}
              <div className={`font-black leading-tight text-[#11091C] ${is58 ? 'text-sm' : 'text-base'}`}>
                {settings.restaurantName}
              </div>
              <div className="font-bold text-[#3B2A52] text-[11px]">فاتورة مبيعات</div>
            </div>

            <div className="border-t border-dashed border-[#8B7FA0]" />

            <div className={`space-y-0.5 font-mono-tabular ${is58 ? 'text-[10px]' : 'text-[11px]'}`}>
              <div>
                <span className="font-bold">رقم الفاتورة:</span> <span dir="ltr">{toEnglishDigits(receiptInv.no)}</span>
              </div>
              <div>
                <span className="font-bold">التاريخ:</span> <span dir="ltr">{toEnglishDigits(receiptInv.date)}</span>
              </div>
              <div>
                <span className="font-bold">الوقت:</span> <span dir="ltr">{toEnglishDigits(receiptInv.time)}</span>
              </div>
              <div>
                <span className="font-bold">الكاشير:</span> {receiptInv.cashier}
              </div>
              <div>
                <span className="font-bold">الزبون:</span> {receiptInv.customer}
              </div>
              <div>
                <span className="font-bold">نوع الطلب:</span> {receiptInv.orderType ?? 'محلي'}
              </div>
            </div>

            <div className="border-t border-dashed border-[#8B7FA0]" />

            <div className="space-y-1">
              <div
                className={`grid grid-cols-[1.65fr_0.55fr_0.75fr_0.85fr] font-extrabold border-b border-[#C7B9DC] pb-1 ${
                  is58 ? 'text-[10px]' : 'text-[11px]'
                }`}
              >
                <span className="text-right">الوجبة</span>
                <span className="text-center">الكمية</span>
                <span className="text-center">السعر</span>
                <span className="text-left">الإجمالي</span>
              </div>
              {receiptInv.items.map((it) => (
                <div
                  key={`${copyTitle}-${it.code}-${it.name}`}
                  className={`grid grid-cols-[1.65fr_0.55fr_0.75fr_0.85fr] font-mono-tabular items-center ${
                    is58 ? 'text-[10px]' : 'text-[11px]'
                  }`}
                >
                  <span className="text-right font-semibold truncate pl-1">{it.name}</span>
                  <span className="text-center" dir="ltr">{toEnglishDigits(it.qty)}</span>
                  <span className="text-center" dir="ltr">{toEnglishDigits(it.price)}</span>
                  <span className="text-left font-bold" dir="ltr">{toEnglishDigits(it.qty * it.price - it.discount)}</span>
                </div>
              ))}
            </div>

            <div className="border-t border-dashed border-[#8B7FA0]" />

            <div className={`space-y-0.5 font-mono-tabular ${is58 ? 'text-[10.5px]' : 'text-[11.5px]'}`}>
              {receiptInv.discount > 0 && (
                <div className="flex justify-between">
                  <span className="font-bold">الخصم:</span>
                  <span dir="ltr">{formatNumEn(receiptInv.discount)}</span>
                </div>
              )}
              {receiptInv.tax > 0 && (
                <div className="flex justify-between">
                  <span className="font-bold">الضريبة:</span>
                  <span dir="ltr">{formatNumEn(receiptInv.tax)}</span>
                </div>
              )}
              {receiptInv.deliveryFee > 0 && (
                <div className="flex justify-between">
                  <span className="font-bold">التوصيل:</span>
                  <span dir="ltr">{formatNumEn(receiptInv.deliveryFee)}</span>
                </div>
              )}
              <div className="flex justify-between font-black text-xs text-[#11091C]">
                <span>الإجمالي:</span>
                <span dir="ltr">{formatNumEn(receiptInv.total)}</span>
              </div>
              <div className="flex justify-between">
                <span className="font-bold">المدفوع:</span>
                <span dir="ltr">{formatNumEn(receiptInv.paid)}</span>
              </div>
              {receiptInv.remaining > 0 && (
                <div className="flex justify-between text-[#B41D2D] font-bold">
                  <span>المتبقي:</span>
                  <span dir="ltr">{formatNumEn(receiptInv.remaining)}</span>
                </div>
              )}
              <div className="flex justify-between">
                <span className="font-bold">الباقي:</span>
                <span dir="ltr">{formatNumEn(receiptInv.change)}</span>
              </div>
            </div>

            <div className="border-t border-dashed border-[#8B7FA0]" />

            <div className="text-center font-bold text-[11px]">
              طريقة الدفع: {receiptInv.method}
            </div>

            <div className="border-t border-dashed border-[#8B7FA0]" />

            <div className="text-center font-bold text-[11px] text-[#3B2A52]">
              {settings.receiptFooter || 'شكرًا لزيارتكم'}
            </div>
          </div>
        );

        return (
          <div className="fixed inset-0 z-50 bg-black/50 flex items-center justify-center p-4">
            <div className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-md w-full overflow-hidden shadow-xl flex flex-col max-h-[90vh]">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2 flex items-center justify-between shrink-0">
                <h4 className="font-bold text-xs">
                  معاينة الفاتورة الحرارية ({settings.paperWidth}) — نسختان متتاليتان ({receiptInv.no})
                </h4>
                <button
                  type="button"
                  onClick={() => setShowReceiptModal(false)}
                  className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
                >
                  ✕
                </button>
              </div>

              <div className="p-4 space-y-3 overflow-y-auto flex-1">
                <div className="flex items-center justify-between gap-2">
                  <span className="text-[11px] font-bold text-[#461D6B]">
                    يتم طباعة نسختين بنفس الرقم ({receiptInv.no})
                  </span>
                  <div className="flex gap-1.5">
                    <button
                      type="button"
                      onClick={() => handleUpdateSettings({ paperWidth: '80mm' })}
                      className={`px-3 py-1 text-xs rounded-md font-bold ${
                        settings.paperWidth === '80mm' ? 'bg-[#632C91] text-white' : 'bg-white text-[#632C91] border border-[#D5C8E6]'
                      }`}
                    >
                      80mm
                    </button>
                    <button
                      type="button"
                      onClick={() => handleUpdateSettings({ paperWidth: '58mm' })}
                      className={`px-3 py-1 text-xs rounded-md font-bold ${
                        settings.paperWidth === '58mm' ? 'bg-[#632C91] text-white' : 'bg-white text-[#632C91] border border-[#D5C8E6]'
                      }`}
                    >
                      58mm
                    </button>
                  </div>
                </div>

                {renderCopySlip('نسخة العميل')}

                <div className="flex items-center gap-2 text-[10px] font-bold text-[#65577A] px-4">
                  <div className="flex-1 border-t border-dashed border-[#8B7FA0]" />
                  <span>✂ قص الورق الحراري بين النسختين ✂</span>
                  <div className="flex-1 border-t border-dashed border-[#8B7FA0]" />
                </div>

                {renderCopySlip('نسخة المطعم')}
              </div>

              <div className="px-4 py-3 bg-[#F3ECF9] border-t border-[#D5C8E6] flex justify-end gap-2 shrink-0">
                <button
                  type="button"
                  onClick={() => {
                    const res = printDualThermalReceipt(receiptInv, settings);
                    setShowReceiptModal(false);
                    showToast(res.message);
                  }}
                  className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white font-bold text-xs px-4 py-2 rounded-lg"
                >
                  طباعة النسختين الآن
                </button>
                <button
                  type="button"
                  onClick={() => setShowReceiptModal(false)}
                  className="bg-white border border-[#632C91] text-[#632C91] font-bold text-xs px-4 py-2 rounded-lg"
                >
                  إغلاق
                </button>
              </div>
            </div>
          </div>
        );
      })()}

      {/* Meal Order Type Choice Modal (سفري / محلي) */}
      {pendingMealPrompt && (
        <div className="fixed inset-0 z-50 bg-black/50 flex items-center justify-center p-4">
          <div className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-sm w-full overflow-hidden shadow-2xl">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between">
              <span className="font-bold text-xs">تحديد نوع الطلب للوجبة</span>
              <button
                type="button"
                onClick={() => setPendingMealPrompt(null)}
                className="w-6 h-5 rounded bg-[#D63344] text-xs font-bold"
              >
                ✕
              </button>
            </div>
            <div className="p-5 space-y-4 text-center">
              <div className="bg-white border border-[#9E7BC7] rounded-lg px-3 py-2.5 flex items-center justify-center gap-2.5">
                <MealIconBadge
                  name={pendingMealPrompt.name}
                  category={pendingMealPrompt.category}
                  iconKey={pendingMealPrompt.iconKey}
                  size="md"
                />
                <div className="text-right">
                  <div className="text-sm font-extrabold text-[#461D6B]">{pendingMealPrompt.name}</div>
                  <div className="font-mono-tabular text-xs font-bold text-[#65577A] mt-0.5">
                    السعر: {pendingMealPrompt.price}
                  </div>
                </div>
              </div>
              <div className="text-xs font-bold text-[#241438]">اختر نوع الطلب:</div>
              <div className="grid grid-cols-2 gap-3">
                <button
                  type="button"
                  onClick={() => confirmMealWithOrderType('سفري')}
                  className="py-3 px-4 rounded-xl bg-gradient-to-b from-[#D97706] to-[#B45309] hover:opacity-95 text-white font-extrabold text-sm flex flex-col items-center justify-center gap-1.5 shadow-md border border-[#F59E0B]"
                >
                  <ShoppingBag className="w-5 h-5" />
                  <span>سفري</span>
                </button>
                <button
                  type="button"
                  onClick={() => confirmMealWithOrderType('محلي')}
                  className="py-3 px-4 rounded-xl bg-gradient-to-b from-[#27A05B] to-[#1B7A43] hover:opacity-95 text-white font-extrabold text-sm flex flex-col items-center justify-center gap-1.5 shadow-md border border-[#34D399]"
                >
                  <Utensils className="w-5 h-5" />
                  <span>محلي</span>
                </button>
              </div>
              <button
                type="button"
                onClick={() => setPendingMealPrompt(null)}
                className="w-full py-1.5 rounded-lg bg-white border border-[#C7B9DC] text-[#461D6B] text-xs font-bold hover:bg-[#F5F0FB]"
              >
                إلغاء
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Confirm Logout Modal */}
      {showLogoutConfirm && (
        <div className="fixed inset-0 z-50 bg-black/50 flex items-center justify-center p-4">
          <div className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-sm w-full overflow-hidden shadow-xl">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2 flex items-center justify-between">
              <span className="font-bold text-xs">تأكيد تسجيل الخروج</span>
              <button type="button" onClick={() => setShowLogoutConfirm(false)} className="w-6 h-5 rounded bg-[#D63344] text-xs font-bold">✕</button>
            </div>
            <div className="p-5 text-center space-y-4">
              <p className="text-sm font-bold text-[#241438]">هل تريد تسجيل الخروج من النظام؟</p>
              <div className="flex justify-center gap-3">
                <button
                  type="button"
                  onClick={() => {
                    setShowLogoutConfirm(false);
                    setShowMoreNav(false);
                    setIsMainMaximized(false);
                    setShowLoginPassword(false);
                    setCustomerName('');
                    setLoginPass('');
                    setLoginError('');
                    try {
                      if (document.fullscreenElement && document.exitFullscreen) {
                        void document.exitFullscreen().catch(() => {});
                      }
                    } catch {
                      // Safe ignore
                    }
                    saveActiveSession(null);
                    setScreenMode('login');
                  }}
                  className="px-6 py-2 rounded-lg bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold"
                >
                  نعم
                </button>
                <button
                  type="button"
                  onClick={() => setShowLogoutConfirm(false)}
                  className="px-6 py-2 rounded-lg bg-gradient-to-b from-[#E14656] to-[#B82534] text-white text-xs font-bold"
                >
                  لا
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
