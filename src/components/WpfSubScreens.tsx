import React, { createContext, useContext, useRef, useState } from 'react';
import {
  BarChart3,
  Clock,
  Download,
  Edit3,
  FileText,
  FolderKanban,
  Image as ImageIcon,
  LayoutGrid,
  Lock,
  Package,
  Plus,
  Printer,
  RotateCcw,
  Save,
  Search,
  Settings,
  ShoppingBag,
  Trash2,
  TrendingUp,
  Truck,
  UserCheck,
  Users,
  Wallet,
  AlertTriangle,
  ArrowRight,
  Calendar,
  Home,
  Droplets,
  Zap,
  Wrench,
  ClipboardList,
  Eye,
} from 'lucide-react';
import {
  downloadLargeDocumentA4Pdf,
  downloadProductsLargeA4Pdf,
  downloadSystemBackupPdf,
} from '../utils/pdfBackup';
import { printDualThermalReceipt } from '../utils/thermalPrint';
import {
  formatDateDMY,
  formatDateISO,
  formatDateTimeDMY,
  formatNumEn,
  formatTime24,
  toEnglishDigits,
} from '../utils/formatters';

import {
  DEFAULT_HERO_IMG,
  DEFAULT_LOGO_IMG,
  CASHIER_PERMISSION_OPTIONS,
  DEFAULT_CASHIER_PERMISSIONS,
  compressImageFile,
  saveMediaToDb,
  removeMediaFromDb,
  type CategoryRecord,
  type DemoUser,
  type EmpTxRecord,
  type ExpenseRecord,
  type PurchaseLineItem,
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
  MEAL_ICON_OPTIONS,
  resolveMealIconKey,
  type MealIconKey,
} from '../utils/mealIcons';

function escHtml(val: unknown): string {
  return String(val ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export {
  DEFAULT_HERO_IMG,
  DEFAULT_LOGO_IMG,
  type DemoUser,
  type SavedInvoice,
  type SharedCustomer,
  type SharedProduct,
  type SystemSettingsState,
};

export interface SubScreenProps {
  activeNav: string;
  showToast: (msg: string) => void;
  onOpenReceipt: () => void;
  savedInvoices: SavedInvoice[];
  onReprintInvoice: (invoice: SavedInvoice) => void;
  products: SharedProduct[];
  onSaveProduct: (payload: {
    editingCode: string | null;
    name: string;
    category: string;
    price: number;
    unit: string;
    stock: number;
    iconKey?: MealIconKey;
  }) => string;
  onToggleProductActive: (code: string) => void;
  onAdjustProductStock: (code: string, delta: number) => void;
  onDeleteProduct: (code: string) => void;
  categories: CategoryRecord[];
  setCategories: React.Dispatch<React.SetStateAction<CategoryRecord[]>>;
  expenses: ExpenseRecord[];
  setExpenses: React.Dispatch<React.SetStateAction<ExpenseRecord[]>>;
  empTransactions: EmpTxRecord[];
  setEmpTransactions: React.Dispatch<React.SetStateAction<EmpTxRecord[]>>;
  purchases: PurchaseRecord[];
  setPurchases: React.Dispatch<React.SetStateAction<PurchaseRecord[]>>;
  suppliers: SupplierRecord[];
  setSuppliers: React.Dispatch<React.SetStateAction<SupplierRecord[]>>;
  shiftsList: ShiftRecord[];
  setShiftsList: React.Dispatch<React.SetStateAction<ShiftRecord[]>>;
  customers: SharedCustomer[];
  onAddCustomer: (payload: { name: string; phone: string; address: string }) => boolean;
  settings: SystemSettingsState;
  onUpdateSettings: (patch: Partial<SystemSettingsState>) => void;
  onChangePassword: (currentPass: string, newPass: string, confirmPass: string) => boolean;
  onUpdateAdminAccount: (payload: {
    username: string;
    display: string;
    currentPass?: string;
    newPass?: string;
    confirmPass?: string;
  }) => boolean;
  onSaveCashierPermissions: (permissions: string[]) => boolean;
  currentUser: DemoUser;
  usersList: DemoUser[];
  onAddUser: (payload: {
    username: string;
    display: string;
    role: 'مدير النظام' | 'كاشير';
    password: string;
    confirmPassword: string;
  }) => boolean;
  onToggleUserActive: (userId: number) => void;
  onClearAllAddedData: () => void;
  onExportOfflineBackup: () => void;
  onImportOfflineBackup: (file: File) => void;
}

const BrandingContext = createContext<{ restaurantName: string; logoUrl: string }>({
  restaurantName: 'مطعم السعيد',
  logoUrl: DEFAULT_LOGO_IMG,
});

function ScreenBanner({
  title,
  icon: Icon,
  rightContent,
}: {
  title: string;
  icon: React.ComponentType<{ className?: string }>;
  rightContent?: React.ReactNode;
}) {
  const branding = useContext(BrandingContext);
  return (
    <div className="rounded-xl border border-[#D5C8E6] bg-gradient-to-l from-[#EBE0F7] via-[#F6F0FC] to-white px-4 py-2.5 flex flex-wrap items-center justify-between gap-3 shadow-sm">
      <div className="flex items-center gap-3">
        <img
          src={branding.logoUrl}
          alt={branding.restaurantName}
          className="w-10 h-10 rounded-full border-2 border-[#632C91] object-cover bg-white"
          referrerPolicy="no-referrer"
        />
        <div>
          <div className="text-sm font-extrabold text-[#461D6B]">{branding.restaurantName}</div>
          <div className="inline-flex items-center gap-1.5 px-3 py-0.5 rounded-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-[11px] font-bold mt-0.5">
            <Icon className="w-3 h-3" />
            <span>{title}</span>
          </div>
        </div>
      </div>
      {rightContent && <div className="flex flex-wrap items-center gap-2">{rightContent}</div>}
    </div>
  );
}

export default function WpfSubScreens({
  activeNav,
  showToast,
  onOpenReceipt,
  savedInvoices,
  onReprintInvoice,
  products,
  onSaveProduct,
  onToggleProductActive,
  onAdjustProductStock,
  onDeleteProduct,
  categories,
  setCategories,
  expenses,
  setExpenses,
  empTransactions,
  setEmpTransactions,
  purchases,
  setPurchases,
  suppliers,
  setSuppliers,
  shiftsList,
  setShiftsList,
  customers,
  onAddCustomer,
  settings,
  onUpdateSettings,
  onChangePassword,
  onUpdateAdminAccount,
  onSaveCashierPermissions,
  currentUser,
  usersList,
  onAddUser,
  onToggleUserActive,
  onClearAllAddedData,
  onExportOfflineBackup,
  onImportOfflineBackup,
}: SubScreenProps) {
  const fmtCur = (val: number | string) => {
    const c = settings.currency.trim();
    const formatted = typeof val === 'number' ? formatNumEn(val) : toEnglishDigits(val);
    return c ? `${formatted} ${c}` : formatted;
  };

  // Products form & full-page print modal state
  const [prodSearch, setProdSearch] = useState('');
  const [editingProdCode, setEditingProdCode] = useState<string | null>(null);
  const [prodFormName, setProdFormName] = useState('');
  const [prodFormCat, setProdFormCat] = useState('وجبات');
  const [prodFormPrice, setProdFormPrice] = useState('');
  const [prodFormUnit, setProdFormUnit] = useState('وجبة');
  const [prodFormStock, setProdFormStock] = useState('50');
  const [prodFormIconKey, setProdFormIconKey] = useState<MealIconKey | null>(null);
  const [showLargeProductsPrint, setShowLargeProductsPrint] = useState(false);
  const prodNameInputRef = useRef<HTMLInputElement | null>(null);
  const prodPriceInputRef = useRef<HTMLInputElement | null>(null);

  // Categories UI state
  const [newCatName, setNewCatName] = useState('');

  // Invoices state (with controlled From/To date range search)
  const [invSearch, setInvSearch] = useState('');
  const [invFromDate, setInvFromDate] = useState('');
  const [invToDate, setInvToDate] = useState('');
  const [selectedInvNo, setSelectedInvNo] = useState(savedInvoices[0]?.no ?? '000001');

  const toIsoDate = (raw: string): string => {
    const trimmed = raw.trim();
    const ddmmyyyy = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(trimmed);
    if (ddmmyyyy) return `${ddmmyyyy[3]}-${ddmmyyyy[2]}-${ddmmyyyy[1]}`;
    const yyyymmdd = /^(\d{4})-(\d{2})-(\d{2})$/.exec(trimmed);
    if (yyyymmdd) return trimmed;
    return '';
  };

  const invoicesList = savedInvoices.filter((i) => {
    const term = invSearch.trim().toLowerCase();
    const matchText =
      !term ||
      i.no.toLowerCase().includes(term) ||
      i.customer.toLowerCase().includes(term) ||
      i.cashier.toLowerCase().includes(term);
    if (!matchText) return false;
    const iso = toIsoDate(i.date);
    if (invFromDate && iso && iso < invFromDate) return false;
    if (invToDate && iso && iso > invToDate) return false;
    return true;
  });
  const selectedInv = invoicesList.find((i) => i.no === selectedInvNo) ?? invoicesList[0];

  // Reusable Large A4 Document Preview Modal State (for ALL non-sales docs)
  interface LargeDocPreviewState {
    filePrefix: string;
    title: string;
    meta: string;
    periodLabel?: string;
    infoRows?: Array<{ label: string; value: string; highlight?: boolean }>;
    columns: string[];
    rows: string[][];
    summaryBoxes: Array<{ label: string; value: string; tone?: 'purple' | 'green' | 'red' }>;
    footerNote: string;
    showSignatures?: boolean;
  }
  const [largeDocPreview, setLargeDocPreview] = useState<LargeDocPreviewState | null>(null);

  // Expenses & Categories & Employees unified state
  const EXPENSE_CATEGORIES = ['إيجار', 'ماء', 'كهرباء', 'رواتب', 'مشتريات', 'نقل', 'صيانة', 'أخرى'] as const;
  const PAYMENT_METHODS = ['نقدي', 'تحويل', 'بنك / شبكة', 'أخرى'] as const;
  const [expFromDate, setExpFromDate] = useState('');
  const [expToDate, setExpToDate] = useState('');
  const [expSearch, setExpSearch] = useState('');
  const [expFilterCat, setExpFilterCat] = useState('الكل');
  const [expFilterPayment, setExpFilterPayment] = useState('الكل');
  const [expCat, setExpCat] = useState<string>('إيجار');
  const [expAmount, setExpAmount] = useState('');
  const [expDate, setExpDate] = useState(() => formatDateISO(new Date()));
  const [expTime, setExpTime] = useState(() => formatTime24(new Date()));
  const [expDesc, setExpDesc] = useState('');
  const [expRecipientName, setExpRecipientName] = useState('');
  const [expPaymentMethod, setExpPaymentMethod] = useState<string>('نقدي');
  const [expMonth, setExpMonth] = useState(() => formatDateISO(new Date()).slice(0, 7));
  const [expReferenceNo, setExpReferenceNo] = useState('');
  const [expSubType, setExpSubType] = useState('');
  const [editingTx, setEditingTx] = useState<{ kind: 'expense' | 'emp'; id: number } | null>(null);
  const [viewingLedgerRow, setViewingLedgerRow] = useState<{
    kind: 'expense' | 'emp';
    id: number;
    txNo: string;
    date: string;
    isoDate: string;
    time: string;
    category: string;
    subType: string;
    recipientOrEmp: string;
    description: string;
    amount: number;
    paymentMethod: string;
    billingMonth: string;
    referenceNo: string;
    user: string;
    status: string;
    rawExpense?: ExpenseRecord;
    rawEmpTx?: EmpTxRecord;
  } | null>(null);
  const [pendingDeleteTx, setPendingDeleteTx] = useState<{ kind: 'expense' | 'emp'; id: number; label: string } | null>(null);
  const [activeExpenseCategory, setActiveExpenseCategory] = useState<string | null>(null);
  const [catFromDate, setCatFromDate] = useState<string>('');
  const [catToDate, setCatToDate] = useState<string>('');

  const [empName, setEmpName] = useState('');
  const [empAgreedSalary, setEmpAgreedSalary] = useState('');
  const [empTxType, setEmpTxType] = useState<EmpTxRecord['txType']>('صرف راتب');
  const [empNotes, setEmpNotes] = useState('');

  // Comprehensive Expenses Report & Employee Profile Modals
  const [showExpensesReportModal, setShowExpensesReportModal] = useState(false);
  const [repFromDate, setRepFromDate] = useState('');
  const [repToDate, setRepToDate] = useState('');
  const [repCat, setRepCat] = useState('الكل');
  const [repPerson, setRepPerson] = useState('الكل');
  const [repPayment, setRepPayment] = useState('الكل');

  const [profileEmpName, setProfileEmpName] = useState<string | null>(null);
  const [profileFromDate, setProfileFromDate] = useState('');
  const [profileToDate, setProfileToDate] = useState('');

  // Purchases UI state
  const [selectedPurchaseNo, setSelectedPurchaseNo] = useState(purchases[0]?.no ?? '');
  const [purSupplier, setPurSupplier] = useState('');
  const [purInvoiceNo, setPurInvoiceNo] = useState('');
  const [purItem, setPurItem] = useState('');
  const [purQty, setPurQty] = useState('1');
  const [purCost, setPurCost] = useState('');
  const [purDraftLines, setPurDraftLines] = useState<PurchaseLineItem[]>([]);
  const [purPaid, setPurPaid] = useState('');
  const [purPaidManual, setPurPaidManual] = useState(false);

  // Shifts UI state
  const [shiftOpen, setShiftOpen] = useState(() => shiftsList[0]?.status === 'مفتوحة');

  // Customers & Suppliers UI state
  const [selectedCustomerId, setSelectedCustomerId] = useState<number | null>(customers[0]?.id ?? null);
  const [custFromDate, setCustFromDate] = useState('');
  const [custToDate, setCustToDate] = useState('');
  const [custName, setCustName] = useState('');
  const [custPhone, setCustPhone] = useState('');
  const [custAddress, setCustAddress] = useState('');

  // Inventory add/delete state
  const [selectedStockCode, setSelectedStockCode] = useState<string>(products[0]?.code ?? '');
  const [showAddStockModal, setShowAddStockModal] = useState(false);
  const [newStockName, setNewStockName] = useState('');
  const [newStockCat, setNewStockCat] = useState(categories[0]?.name ?? 'وجبات');
  const [newStockQty, setNewStockQty] = useState('25');
  const [newStockUnit, setNewStockUnit] = useState('حبة');
  const [newStockPrice, setNewStockPrice] = useState('100');

  const [supName, setSupName] = useState('');
  const [supPhone, setSupPhone] = useState('');
  const [supAddress, setSupAddress] = useState('');

  // Reports, Inventory, Sales, Users, Settings
  const [activeReportKey, setActiveReportKey] = useState('daily');
  const [onlyLowStock, setOnlyLowStock] = useState(false);
  const [salesPreset, setSalesPreset] = useState('الكل');
  const nextUserId = usersList.length > 0 ? Math.max(...usersList.map((u) => u.id)) + 1 : 1;
  const [newUsername, setNewUsername] = useState(String(nextUserId));
  const [newDisplay, setNewDisplay] = useState('');
  const [newUserRole, setNewUserRole] = useState<'مدير النظام' | 'كاشير'>('كاشير');
  const [newUserPass, setNewUserPass] = useState('');
  const [newUserConfirm, setNewUserConfirm] = useState('');
  const newUserInputRef = useRef<HTMLInputElement | null>(null);
  const [settingsTab, setSettingsTab] = useState<'info' | 'print' | 'backup' | 'password'>('info');
  const [currentPassInput, setCurrentPassInput] = useState('');
  const [newPassInput, setNewPassInput] = useState('');
  const [confirmPassInput, setConfirmPassInput] = useState('');
  const primaryAdmin =
    usersList.find((u) => u.id === 1 && u.role === 'مدير النظام') ??
    usersList.find((u) => u.role === 'مدير النظام') ??
    currentUser;
  const [adminUsernameInput, setAdminUsernameInput] = useState(() => primaryAdmin.username);
  const [adminDisplayInput, setAdminDisplayInput] = useState(() => primaryAdmin.display);
  const [draftCashierPerms, setDraftCashierPerms] = useState<string[]>(() =>
    Array.isArray(settings.cashierPermissions) ? settings.cashierPermissions : DEFAULT_CASHIER_PERMISSIONS
  );
  const [showClearConfirm, setShowClearConfirm] = useState(false);
  const [printerScanStatus, setPrinterScanStatus] = useState('');
  const logoInputRef = useRef<HTMLInputElement | null>(null);
  const heroInputRef = useRef<HTMLInputElement | null>(null);
  const backupFileInputRef = useRef<HTMLInputElement | null>(null);

  const isAdmin = currentUser.role === 'مدير النظام';

  const handleImagePick = async (file: File | undefined, target: 'logoUrl' | 'heroUrl') => {
    if (!file) return;
    try {
      const maxDim = target === 'logoUrl' ? 360 : 1024;
      const compressed = await compressImageFile(file, maxDim, 0.85);
      await saveMediaToDb(target, compressed);
      onUpdateSettings({ [target]: compressed });
      showToast(
        target === 'logoUrl'
          ? 'تم تغيير الشعار وحفظه في قاعدة البيانات تلقائياً'
          : 'تم تغيير صورة الخلفية وحفظها في قاعدة البيانات تلقائياً'
      );
    } catch {
      showToast('تعذر قراءة ملف الصورة المحدد');
    }
  };

  const renderScreen = () => {

  if (activeNav === 'products') {
    const filtered = products.filter(
      (p) => !prodSearch.trim() || p.name.includes(prodSearch.trim()) || p.code.toLowerCase().includes(prodSearch.trim().toLowerCase())
    );
    const startNewProductEntry = () => {
      setEditingProdCode(null);
      setProdFormName('');
      setProdFormPrice('');
      setProdFormUnit('وجبة');
      setProdFormStock('50');
      setProdFormIconKey(null);
      setTimeout(() => prodNameInputRef.current?.focus(), 20);
      showToast('أدخل اسم الصنف الجديد وحدد السعر ثم اضغط حفظ');
    };

    const handleSaveCurrentProduct = () => {
      if (!prodFormName.trim()) {
        prodNameInputRef.current?.focus();
        return showToast('أدخل اسم الوجبة أو الصنف أولاً');
      }
      const parsedPrice = Number(prodFormPrice);
      if (!prodFormPrice.trim() || Number.isNaN(parsedPrice) || parsedPrice <= 0) {
        prodPriceInputRef.current?.focus();
        return showToast('يرجى تحديد سعر صحيح أكبر من صفر للصنف');
      }
      const resolvedIcon = resolveMealIconKey(prodFormName.trim(), prodFormCat, prodFormIconKey ?? undefined);
      const savedCode = onSaveProduct({
        editingCode: editingProdCode,
        name: prodFormName.trim(),
        category: prodFormCat,
        price: parsedPrice,
        unit: prodFormUnit.trim() || 'وجبة',
        stock: Math.max(0, Number(prodFormStock) || 50),
        iconKey: resolvedIcon,
      });
      showToast(
        editingProdCode
          ? `تم حفظ تعديلات الصنف (${savedCode}) بالسعر ${parsedPrice} بنجاح`
          : `تم حفظ الصنف الجديد (${savedCode}) بالسعر ${parsedPrice} وإضافته لشاشة الفواتير بأيقونته`
      );
      setEditingProdCode(null);
      setProdFormName('');
      setProdFormPrice('');
      setProdFormUnit('وجبة');
      setProdFormStock('50');
      setProdFormIconKey(null);
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة الأصناف والوجبات"
          icon={LayoutGrid}
          rightContent={
            <>
              <div className="relative">
                <Search className="w-3.5 h-3.5 text-[#632C91] absolute right-2.5 top-2" />
                <input
                  value={prodSearch}
                  onChange={(e) => setProdSearch(e.target.value)}
                  placeholder="بحث عن صنف..."
                  className="border border-[#C7B9DC] rounded-lg pr-8 pl-2 py-1 text-xs bg-white w-44"
                />
              </div>
              {isAdmin && (
                <button
                  type="button"
                  onClick={startNewProductEntry}
                  className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
                >
                  <Plus className="w-3.5 h-3.5" />
                  <span>إضافة صنف جديد</span>
                </button>
              )}
              <button
                type="button"
                onClick={() => setShowLargeProductsPrint(true)}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة الأصناف</span>
              </button>
            </>
          }
        />

        <div className="grid grid-cols-1 xl:grid-cols-[1.5fr_1fr] gap-3 flex-1">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 overflow-auto">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-right">الكود</th>
                  <th className="py-2 px-2 text-right">اسم الوجبة</th>
                  <th className="py-2 px-2 text-center">التصنيف</th>
                  <th className="py-2 px-2 text-center">السعر</th>
                  <th className="py-2 px-2 text-center">الوحدة</th>
                  <th className="py-2 px-2 text-center">المخزون</th>
                  <th className="py-2 px-2 text-center">الحالة</th>
                </tr>
              </thead>
              <tbody>
                {filtered.map((p) => {
                  const isSel = editingProdCode === p.code;
                  return (
                    <tr
                      key={p.code}
                      onClick={() => {
                        setEditingProdCode(p.code);
                        setProdFormName(p.name);
                        setProdFormCat(p.category);
                        setProdFormPrice(String(p.price));
                        setProdFormUnit(p.unit);
                        setProdFormStock(String(p.stock));
                        setProdFormIconKey(p.iconKey ?? null);
                      }}
                      className={`cursor-pointer border-b border-[#EFEAF8] ${
                        isSel ? 'bg-[#EDE5F7] font-bold' : 'odd:bg-white even:bg-[#FAF7FE] hover:bg-[#F5F0FB]'
                      }`}
                    >
                      <td className="py-2 px-2 font-mono-tabular font-bold text-[#632C91]">{p.code}</td>
                      <td className="py-2 px-2 font-bold">
                        <div className="flex items-center gap-2">
                          <MealIconBadge name={p.name} category={p.category} iconKey={p.iconKey} size="sm" />
                          <span>{p.name}</span>
                        </div>
                      </td>
                      <td className="py-2 px-2 text-center">{p.category}</td>
                      <td className="py-2 px-2 text-center font-mono-tabular font-bold">{p.price}</td>
                      <td className="py-2 px-2 text-center">{p.unit}</td>
                      <td className="py-2 px-2 text-center font-mono-tabular">{p.stock}</td>
                      <td className={`py-2 px-2 text-center font-bold ${p.active ? 'text-[#1E8449]' : 'text-[#D63344]'}`}>
                        {p.active ? 'فعال' : 'موقوف'}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex items-center justify-between">
              <span>{editingProdCode ? `تعديل الصنف: ${editingProdCode}` : 'إضافة صنف جديد وتحديد السعر'}</span>
              <span className="font-mono-tabular text-[11px] text-[#F2C94C]">
                {editingProdCode ?? `IT${String(products.length + 1).padStart(4, '0')}`}
              </span>
            </div>
            <img src={settings.heroUrl} alt="الوجبات" className="w-full h-20 object-cover rounded-lg border border-[#D5C8E6]" referrerPolicy="no-referrer" />
            <div>
              <label className="block text-[11px] font-bold mb-1">اسم الوجبة / الصنف:</label>
              <input
                ref={prodNameInputRef}
                value={prodFormName}
                onChange={(e) => setProdFormName(e.target.value)}
                disabled={!isAdmin}
                placeholder="مثال: شاورما عربي"
                className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs bg-white disabled:bg-[#F4F1F8]"
              />
            </div>
            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="block text-[11px] font-bold mb-1">التصنيف:</label>
                <select
                  value={prodFormCat}
                  onChange={(e) => setProdFormCat(e.target.value)}
                  disabled={!isAdmin}
                  className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 text-xs bg-white disabled:bg-[#F4F1F8]"
                >
                  {(categories.length > 0 ? categories : [{ id: 0, name: 'وجبات', order: 1, active: true }]).map((c) => (
                    <option key={c.id} value={c.name}>{c.name}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1 text-[#461D6B]">السعر (تحديد السعر):</label>
                <input
                  ref={prodPriceInputRef}
                  type="number"
                  min={0}
                  value={prodFormPrice}
                  onChange={(e) => setProdFormPrice(e.target.value)}
                  disabled={!isAdmin}
                  placeholder="أدخل السعر..."
                  className="w-full border border-[#632C91] rounded px-2.5 py-1.5 text-xs font-mono-tabular font-bold bg-[#FAF7FE] disabled:bg-[#F4F1F8]"
                />
              </div>
            </div>
            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="block text-[11px] font-bold mb-1">الوحدة:</label>
                <input
                  value={prodFormUnit}
                  onChange={(e) => setProdFormUnit(e.target.value)}
                  disabled={!isAdmin}
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs bg-white disabled:bg-[#F4F1F8]"
                />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">الرصيد الافتتاحي:</label>
                <input
                  type="number"
                  min={0}
                  value={prodFormStock}
                  onChange={(e) => setProdFormStock(e.target.value)}
                  disabled={!isAdmin}
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular bg-white disabled:bg-[#F4F1F8]"
                />
              </div>
            </div>

            <div className="bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg p-2 space-y-1.5">
              <div className="flex items-center justify-between">
                <span className="text-[11px] font-bold text-[#461D6B]">أيقونة الوجبة (تلقائي / اختياري):</span>
                <div className="flex items-center gap-1.5">
                  <MealIconBadge
                    name={prodFormName}
                    category={prodFormCat}
                    iconKey={prodFormIconKey ?? undefined}
                    size="sm"
                  />
                  {prodFormIconKey && (
                    <button
                      type="button"
                      onClick={() => setProdFormIconKey(null)}
                      className="text-[10px] font-bold text-[#632C91] hover:underline"
                    >
                      تلقائي
                    </button>
                  )}
                </div>
              </div>
              <div className="flex flex-wrap gap-1">
                {MEAL_ICON_OPTIONS.map((opt) => {
                  const activeKey = resolveMealIconKey(prodFormName, prodFormCat, prodFormIconKey ?? undefined);
                  const selected = activeKey === opt.key;
                  return (
                    <button
                      key={opt.key}
                      type="button"
                      disabled={!isAdmin}
                      onClick={() => setProdFormIconKey(opt.key)}
                      title={opt.label}
                      className={`px-1.5 py-0.5 rounded-md border text-[10px] font-bold flex items-center gap-1 transition-colors disabled:opacity-50 ${
                        selected
                          ? 'bg-[#632C91] text-white border-[#4A1C72]'
                          : 'bg-white text-[#241438] border-[#D5C8E6] hover:bg-[#EFEAF8]'
                      }`}
                    >
                      <MealIconBadge iconKey={opt.key} size="xs" />
                      <span>{opt.label}</span>
                    </button>
                  );
                })}
              </div>
            </div>

            {!isAdmin && (
              <div className="text-[11px] font-bold text-[#D63344]">
                إضافة وتعديل الأصناف متاح لمدير النظام فقط (يمكنك طباعة قائمة الأصناف من الأعلى).
              </div>
            )}

            <div className="grid grid-cols-2 gap-2 pt-1">
              <button
                type="button"
                disabled={!isAdmin}
                onClick={handleSaveCurrentProduct}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] disabled:opacity-50 text-white text-xs font-bold py-2 rounded-lg flex items-center justify-center gap-1"
              >
                <Save className="w-3.5 h-3.5" />
                <span>حفظ</span>
              </button>
              <button
                type="button"
                disabled={!isAdmin}
                onClick={startNewProductEntry}
                className="bg-white border border-[#632C91] text-[#632C91] disabled:opacity-50 text-xs font-bold py-2 rounded-lg flex items-center justify-center gap-1"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>إضافة صنف جديد</span>
              </button>
              <button
                type="button"
                disabled={!isAdmin}
                onClick={() => {
                  if (!editingProdCode) {
                    prodPriceInputRef.current?.focus();
                    return showToast('اختر صنفاً من الجدول أو حدد السعر ثم اضغط حفظ');
                  }
                  handleSaveCurrentProduct();
                }}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] disabled:opacity-50 text-white text-xs font-bold py-2 rounded-lg flex items-center justify-center gap-1"
              >
                <Edit3 className="w-3.5 h-3.5" />
                <span>تغيير السعر</span>
              </button>
              <button
                type="button"
                disabled={!isAdmin || !editingProdCode}
                onClick={() => {
                  if (!editingProdCode) return;
                  onToggleProductActive(editingProdCode);
                  showToast(`تم تغيير حالة الصنف ${editingProdCode}`);
                }}
                className="bg-gradient-to-b from-[#E14656] to-[#B82534] disabled:opacity-50 text-white text-xs font-bold py-2 rounded-lg"
              >
                إيقاف / تفعيل
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'categories') {
    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner title="إدارة التصنيفات" icon={FolderKanban} />
        <div className="grid grid-cols-1 md:grid-cols-[1.4fr_1fr] gap-3 flex-1">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-center">م</th>
                  <th className="py-2 px-2 text-right">اسم التصنيف</th>
                  <th className="py-2 px-2 text-center">الترتيب</th>
                  <th className="py-2 px-2 text-center">الحالة</th>
                  <th className="py-2 px-2 text-center">إجراء</th>
                </tr>
              </thead>
              <tbody>
                {categories.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="py-8 text-center text-[#65577A] font-bold">لا توجد تصنيفات مضافة حالياً</td>
                  </tr>
                ) : (
                  categories.map((c) => (
                    <tr key={c.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                      <td className="py-2 px-2 text-center font-mono-tabular">{c.id}</td>
                      <td className="py-2 px-2 font-bold">{c.name}</td>
                      <td className="py-2 px-2 text-center font-mono-tabular">{c.order}</td>
                      <td className={`py-2 px-2 text-center font-bold ${c.active ? 'text-[#1E8449]' : 'text-[#D63344]'}`}>
                        {c.active ? 'نشط' : 'موقوف'}
                      </td>
                      <td className="py-2 px-2 text-center">
                        <button
                          type="button"
                          onClick={() => {
                            setCategories((prev) => prev.map((x) => (x.id === c.id ? { ...x, active: !x.active } : x)));
                            showToast(`تم تغيير حالة تصنيف «${c.name}»`);
                          }}
                          className="px-2 py-0.5 rounded border border-[#632C91] text-[#632C91] text-[10px] font-bold"
                        >
                          {c.active ? 'إيقاف' : 'تفعيل'}
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-3">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">إضافة تصنيف جديد</div>
            <div>
              <label className="block text-xs font-bold mb-1">اسم التصنيف:</label>
              <input value={newCatName} onChange={(e) => setNewCatName(e.target.value)} placeholder="مثال: مقبلات" className="w-full border border-[#C7B9DC] rounded px-3 py-1.5 text-xs" />
            </div>
            <button
              type="button"
              onClick={() => {
                if (!newCatName.trim()) return showToast('أدخل اسم التصنيف أولاً');
                const nextId = categories.length > 0 ? Math.max(...categories.map((c) => c.id)) + 1 : 1;
                setCategories((prev) => [...prev, { id: nextId, name: newCatName.trim(), order: nextId, active: true }]);
                setNewCatName('');
                showToast('تم إضافة التصنيف بنجاح');
              }}
              className="w-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2.5 rounded-lg shadow"
            >
              إضافة / حفظ التصنيف
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'invoices-archive') {
    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="سجل الفواتير"
          icon={FileText}
          rightContent={
            <div className="flex items-center gap-3 text-xs font-bold">
              <span className="text-[#632C91]">إجمالي الفواتير: <span className="font-mono-tabular ltr-digits">{formatNumEn(invoicesList.length)}</span></span>
              <span className="text-[#1E8449]">إجمالي المبيعات: <span className="font-mono-tabular ltr-digits">{formatNumEn(invoicesList.reduce((a, b) => a + b.total, 0))}</span></span>
            </div>
          }
        />
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex flex-wrap items-center gap-2 text-xs">
          <input
            value={invSearch}
            onChange={(e) => setInvSearch(e.target.value)}
            placeholder="ابحث برقم الفاتورة أو اسم الزبون أو الكاشير..."
            className="flex-1 min-w-[200px] border border-[#C7B9DC] rounded px-3 py-1.5"
          />
          <span className="font-bold">من:</span>
          <input
            type="date"
            value={invFromDate}
            onChange={(e) => setInvFromDate(e.target.value)}
            className="border border-[#C7B9DC] rounded px-2 py-1 font-mono-tabular"
          />
          <span className="font-bold">إلى:</span>
          <input
            type="date"
            value={invToDate}
            onChange={(e) => setInvToDate(e.target.value)}
            className="border border-[#C7B9DC] rounded px-2 py-1 font-mono-tabular"
          />
          <button
            type="button"
            onClick={() => showToast(`تم البحث وعرض ${invoicesList.length} فاتورة مطابقة`)}
            className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white font-bold px-4 py-1.5 rounded-lg"
          >
            بحث
          </button>
          {(invSearch || invFromDate || invToDate) && (
            <button
              type="button"
              onClick={() => {
                setInvSearch('');
                setInvFromDate('');
                setInvToDate('');
                showToast('تم عرض جميع الفواتير');
              }}
              className="bg-white border border-[#632C91] text-[#632C91] font-bold px-3 py-1.5 rounded-lg"
            >
              عرض الكل
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 xl:grid-cols-[1.4fr_1fr] gap-3 flex-1">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-center">رقم الفاتورة</th>
                  <th className="py-2 px-2 text-center">التاريخ</th>
                  <th className="py-2 px-2 text-right">اسم الزبون</th>
                  <th className="py-2 px-2 text-center">نوع الطلب</th>
                  <th className="py-2 px-2 text-center">الكاشير</th>
                  <th className="py-2 px-2 text-center">المبلغ</th>
                </tr>
              </thead>
              <tbody>
                {invoicesList.map((inv) => (
                  <tr
                    key={inv.no}
                    onClick={() => setSelectedInvNo(inv.no)}
                    className={`cursor-pointer border-b border-[#EFEAF8] ${selectedInv?.no === inv.no ? 'bg-[#EDE5F7] font-bold' : 'odd:bg-white even:bg-[#FAF7FE]'}`}
                  >
                    <td className="py-2 px-2 text-center font-mono-tabular ltr-digits text-[#632C91] font-bold">{toEnglishDigits(inv.no)}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular ltr-digits">{toEnglishDigits(inv.date)}</td>
                    <td className="py-2 px-2 font-bold">{inv.customer}</td>
                    <td className="py-2 px-2 text-center">
                      <span
                        className={`inline-block px-2 py-0.5 rounded text-[10px] font-bold ${
                          inv.orderType === 'سفري'
                            ? 'bg-amber-100 text-amber-800 border border-amber-300'
                            : 'bg-emerald-100 text-emerald-800 border border-emerald-300'
                        }`}
                      >
                        {inv.orderType ?? 'محلي'}
                      </span>
                    </td>
                    <td className="py-2 px-2 text-center">{inv.cashier}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular font-bold">{inv.total}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 flex flex-col justify-between gap-2">
            <div>
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg mb-2 flex items-center justify-between">
                <span>تفاصيل الفاتورة: {selectedInv?.no}</span>
                {selectedInv && (
                  <span className="bg-white/20 px-2 py-0.5 rounded text-[10px]">
                    {selectedInv.orderType ?? 'محلي'}
                  </span>
                )}
              </div>
              <table className="w-full text-xs">
                <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                  <tr>
                    <th className="py-1.5 px-2 text-right">الوجبة</th>
                    <th className="py-1.5 px-2 text-center">الكمية</th>
                    <th className="py-1.5 px-2 text-center">السعر</th>
                    <th className="py-1.5 px-2 text-center">الإجمالي</th>
                  </tr>
                </thead>
                <tbody>
                  {selectedInv?.items.map((it) => (
                    <tr key={`${it.code}-${it.name}`} className="border-b border-[#EFEAF8]">
                      <td className="py-1.5 px-2 font-bold">{it.name}</td>
                      <td className="py-1.5 px-2 text-center font-mono-tabular">{it.qty}</td>
                      <td className="py-1.5 px-2 text-center font-mono-tabular">{it.price}</td>
                      <td className="py-1.5 px-2 text-center font-mono-tabular font-bold">{it.qty * it.price - it.discount}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={() => selectedInv && onReprintInvoice(selectedInv)}
                className="flex-1 bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2 rounded-lg flex items-center justify-center gap-1"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>معاينة النسختين</span>
              </button>
              <button
                type="button"
                onClick={() => {
                  if (!selectedInv) return;
                  onReprintInvoice(selectedInv);
                  showToast(`إعادة طباعة الفاتورة ${selectedInv.no} (نسخة العميل + نسخة المطعم)`);
                }}
                className="flex-1 bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold py-2 rounded-lg"
              >
                إعادة طباعة الفاتورة
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'sales') {
    const totalSalesVal = savedInvoices.reduce((acc, inv) => acc + inv.total, 0);
    const cashVal = savedInvoices.filter((i) => i.method === 'نقدي').reduce((acc, inv) => acc + inv.total, 0);
    const bankVal = savedInvoices.filter((i) => i.method === 'تحويل' || i.method === 'بنك / شبكة').reduce((acc, inv) => acc + inv.total, 0);
    const totalExpVal = expenses.reduce((acc, e) => acc + e.amount, 0);
    const netIncomeVal = totalSalesVal - totalExpVal;
    const maxBar = Math.max(1, totalSalesVal, cashVal, bankVal, totalExpVal, Math.abs(netIncomeVal));

    const openSalesA4 = () => {
      if (savedInvoices.length === 0) return showToast('لا توجد مبيعات مسجلة للطباعة');
      setLargeDocPreview({
        filePrefix: 'AlSaeedPOS_Sales',
        title: `تقرير المبيعات والأرباح (${salesPreset})`,
        periodLabel: `الفترة الزمنية: ${salesPreset}`,
        meta: `عدد الفواتير: ${formatNumEn(savedInvoices.length)} | إجمالي المبيعات: ${fmtCur(totalSalesVal)}`,
        columns: ['رقم الفاتورة', 'التاريخ', 'الزبون', 'طريقة الدفع', 'الإجمالي'],
        rows: savedInvoices.map((inv) => [toEnglishDigits(inv.no), toEnglishDigits(inv.date), inv.customer, inv.method, fmtCur(inv.total)]),
        summaryBoxes: [
          { label: 'إجمالي المبيعات', value: fmtCur(totalSalesVal), tone: 'purple' },
          { label: 'إجمالي المصروفات', value: fmtCur(totalExpVal), tone: 'red' },
          { label: 'صافي الدخل', value: fmtCur(netIncomeVal), tone: netIncomeVal >= 0 ? 'green' : 'red' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة المبيعات والأرباح"
          icon={TrendingUp}
          rightContent={
            <div className="flex flex-wrap gap-1.5 items-center">
              {['الكل', 'اليوم', 'هذا الأسبوع', 'هذا الشهر'].map((p) => (
                <button
                  key={p}
                  type="button"
                  onClick={() => setSalesPreset(p)}
                  className={`px-3 py-1 rounded-lg text-xs font-bold border ${salesPreset === p ? 'bg-[#632C91] text-white border-[#632C91]' : 'bg-white text-[#632C91] border-[#D5C8E6]'}`}
                >
                  {p}
                </button>
              ))}
              <button
                type="button"
                onClick={openSalesA4}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3 py-1 rounded-lg flex items-center gap-1 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة كشف المبيعات</span>
              </button>
            </div>
          }
        />
        <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-6 gap-2">
          {[
            { label: 'مبيعات الفترة', val: totalSalesVal.toLocaleString('en-US'), cls: 'text-[#632C91]' },
            { label: 'عدد الفواتير', val: String(savedInvoices.length), cls: 'text-[#241438]' },
            { label: 'النقدي', val: cashVal.toLocaleString('en-US'), cls: 'text-[#1E8449]' },
            { label: 'التحويل والشبكة', val: bankVal.toLocaleString('en-US'), cls: 'text-[#461D6B]' },
            { label: 'المصروفات', val: totalExpVal.toLocaleString('en-US'), cls: 'text-[#D63344]' },
          ].map((k) => (
            <div key={k.label} className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 text-center shadow-sm">
              <div className="text-[11px] font-semibold text-[#65577A]">{k.label}</div>
              <div className={`font-mono-tabular text-base font-extrabold mt-0.5 ${k.cls}`}>{k.val}</div>
            </div>
          ))}
          <div className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] border border-[#D9A426] rounded-xl p-2.5 text-center text-white shadow-sm">
            <div className="text-[11px] font-bold">صافي الدخل</div>
            <div className="font-mono-tabular text-base font-extrabold mt-0.5">{netIncomeVal.toLocaleString('en-US')}</div>
          </div>
        </div>
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-4 flex-1 flex flex-col justify-end">
          <div className="text-xs font-bold text-[#461D6B] mb-3">تحليل المبيعات المباشر ({salesPreset})</div>
          <div className="h-44 flex items-end justify-around gap-6 border-b border-[#D5C8E6] pb-2 px-8">
            {[
              { l: 'النقدي', v: cashVal },
              { l: 'التحويل / الشبكة', v: bankVal },
              { l: 'المصروفات', v: totalExpVal },
              { l: 'صافي الدخل', v: Math.max(0, netIncomeVal) },
            ].map((b) => {
              const pct = Math.max(4, Math.round((b.v / maxBar) * 95));
              return (
                <div key={b.l} className="flex flex-col items-center gap-1.5 flex-1 max-w-[110px] h-full justify-end">
                  <span className="font-mono-tabular text-xs font-bold text-[#461D6B]">{b.v.toLocaleString('en-US')}</span>
                  <div style={{ height: `${pct}%` }} className="w-full rounded-t-lg bg-gradient-to-b from-[#8A4EC2] to-[#5B2C83]" />
                  <span className="text-[11px] font-bold text-[#241438]">{b.l}</span>
                </div>
              );
            })}
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'inventory') {
    const stockList = onlyLowStock ? products.filter((p) => p.stock <= p.reorder) : products;
    const lowCount = products.filter((p) => p.stock <= p.reorder).length;
    const selectedStockItem = products.find((p) => p.code === selectedStockCode) ?? stockList[0] ?? null;

    const handleAddNewStockSubmit = (e: React.FormEvent) => {
      e.preventDefault();
      if (!newStockName.trim()) {
        return showToast('أدخل اسم الصنف / المخزون أولاً');
      }
      const qtyNum = Math.max(0, Number(newStockQty) || 0);
      const priceNum = Math.max(1, Number(newStockPrice) || 100);
      const code = onSaveProduct({
        editingCode: null,
        name: newStockName.trim(),
        category: newStockCat,
        price: priceNum,
        unit: newStockUnit.trim() || 'حبة',
        stock: qtyNum,
      });
      setSelectedStockCode(code);
      setShowAddStockModal(false);
      setNewStockName('');
      setNewStockQty('25');
      setNewStockPrice('100');
      showToast(`تمت إضافة المخزون الجديد (${code}) بالكمية ${qtyNum} بنجاح`);
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة المخزون والتنبيهات"
          icon={Package}
          rightContent={
            <>
              <div className="inline-flex items-center gap-1.5 bg-[#FDECEC] text-[#D63344] px-3 py-1 rounded-lg text-xs font-bold border border-[#F5B7BD]">
                <AlertTriangle className="w-3.5 h-3.5" />
                <span>تنبيه: كمية {lowCount} أصناف منخفضة!</span>
              </div>
              <label className="inline-flex items-center gap-1.5 text-xs font-bold cursor-pointer">
                <input type="checkbox" checked={onlyLowStock} onChange={(e) => setOnlyLowStock(e.target.checked)} />
                <span>المنخفض فقط</span>
              </label>
              <button
                type="button"
                onClick={() => setShowAddStockModal(true)}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3 py-1.5 rounded-lg flex items-center gap-1 shadow"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>إضافة مخزون جديد</span>
              </button>
              <button
                type="button"
                onClick={() => {
                  if (!selectedStockItem) return showToast('اختر صنفًا من جدول المخزون لحذفه');
                  onDeleteProduct(selectedStockItem.code);
                  showToast(`تم حذف «${selectedStockItem.name}» من المخزون`);
                }}
                className="bg-gradient-to-b from-[#E14656] to-[#B82534] text-white text-xs font-bold px-3 py-1.5 rounded-lg flex items-center gap-1 shadow"
              >
                <Trash2 className="w-3.5 h-3.5" />
                <span>حذف المخزون</span>
              </button>
            </>
          }
        />

        {showAddStockModal && (
          <form onSubmit={handleAddNewStockSubmit} className="bg-[#FAF7FE] border-2 border-[#632C91] rounded-xl p-3 space-y-2.5 shadow">
            <div className="flex items-center justify-between">
              <span className="text-xs font-extrabold text-[#461D6B]">إضافة مخزون جديد إلى القائمة</span>
              <button type="button" onClick={() => setShowAddStockModal(false)} className="text-xs font-bold text-[#D63344]">✕ إغلاق</button>
            </div>
            <div className="grid grid-cols-2 sm:grid-cols-5 gap-2 text-xs">
              <div>
                <label className="block text-[11px] font-bold mb-1">اسم الصنف:</label>
                <input value={newStockName} onChange={(e) => setNewStockName(e.target.value)} placeholder="مثال: لحم غنم" className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 bg-white" />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">التصنيف:</label>
                <select value={newStockCat} onChange={(e) => setNewStockCat(e.target.value)} className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 bg-white">
                  {categories.map((c) => <option key={c.id} value={c.name}>{c.name}</option>)}
                </select>
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">الكمية الأولية:</label>
                <input type="number" min={0} value={newStockQty} onChange={(e) => setNewStockQty(e.target.value)} className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 font-mono-tabular bg-white" />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">الوحدة:</label>
                <input value={newStockUnit} onChange={(e) => setNewStockUnit(e.target.value)} className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 bg-white" />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">السعر:</label>
                <input type="number" min={1} value={newStockPrice} onChange={(e) => setNewStockPrice(e.target.value)} className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 font-mono-tabular bg-white" />
              </div>
            </div>
            <div className="flex justify-end gap-2">
              <button type="submit" className="px-4 py-1.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold">حفظ المخزون الجديد</button>
              <button type="button" onClick={() => setShowAddStockModal(false)} className="px-4 py-1.5 rounded-lg bg-white border border-[#C7B9DC] text-xs font-bold">إلغاء</button>
            </div>
          </form>
        )}

        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex-1">
          <table className="w-full text-xs">
            <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
              <tr>
                <th className="py-2 px-2 text-right">الكود</th>
                <th className="py-2 px-2 text-right">الصنف</th>
                <th className="py-2 px-2 text-center">الكمية الحالية</th>
                <th className="py-2 px-2 text-center">الوحدة</th>
                <th className="py-2 px-2 text-center">حد التنبيه</th>
                <th className="py-2 px-2 text-center">إجراءات</th>
              </tr>
            </thead>
            <tbody>
              {stockList.map((p) => {
                const isLow = p.stock <= p.reorder;
                const isSel = selectedStockItem?.code === p.code;
                return (
                  <tr
                    key={p.code}
                    onClick={() => setSelectedStockCode(p.code)}
                    className={`cursor-pointer border-b border-[#EFEAF8] ${
                      isSel
                        ? 'bg-[#EDE5F7] font-bold'
                        : isLow
                        ? 'bg-[#FDECEC] text-[#8F1D28]'
                        : 'odd:bg-white even:bg-[#FAF7FE]'
                    }`}
                  >
                    <td className="py-2 px-2 font-mono-tabular font-bold">{p.code}</td>
                    <td className="py-2 px-2 font-bold">{p.name}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular font-extrabold">{p.stock}</td>
                    <td className="py-2 px-2 text-center">{p.unit}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular">{p.reorder}</td>
                    <td className="py-2 px-2 text-center">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            onAdjustProductStock(p.code, 10);
                            showToast(`تم زيادة رصيد ${p.name} (+10)`);
                          }}
                          className="px-2.5 py-1 rounded bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-[11px] font-bold"
                        >
                          +10 جرد
                        </button>
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            onDeleteProduct(p.code);
                            showToast(`تم حذف «${p.name}» من المخزون`);
                          }}
                          className="px-2 py-1 rounded bg-[#D63344] text-white text-[11px] font-bold"
                          title="حذف المخزون"
                        >
                          حذف
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>
    );
  }

  if (activeNav === 'purchases') {
    const parseCleanNum = (raw: string): number => {
      const normalized = raw
        .replace(/[٠-٩]/g, (d) => String(d.charCodeAt(0) - 0x0660))
        .replace(/[۰-۹]/g, (d) => String(d.charCodeAt(0) - 0x06f0))
        .replace(/[٫,]/g, '.')
        .trim();
      const val = Number(normalized);
      return Number.isFinite(val) ? val : 0;
    };

    const currentQty = Math.max(0, parseCleanNum(purQty));
    const currentCost = Math.max(0, parseCleanNum(purCost));
    const currentLineTotal = Math.round(currentQty * currentCost * 100) / 100;
    const draftTotal =
      purDraftLines.length > 0
        ? Math.round(purDraftLines.reduce((acc, l) => acc + l.lineTotal, 0) * 100) / 100
        : currentLineTotal;
    const effectivePaid = purPaidManual ? Math.max(0, parseCleanNum(purPaid)) : draftTotal;
    const draftRem = Math.max(0, Math.round((draftTotal - effectivePaid) * 100) / 100);

    const activePur = purchases.find((p) => p.no === selectedPurchaseNo) ?? purchases[0];

    const openPurchaseA4 = (p: PurchaseRecord) => {
      setLargeDocPreview({
        filePrefix: `AlSaeedPOS_Purchase_${toEnglishDigits(p.no)}`,
        title: `فاتورة مشتريات رقم ${toEnglishDigits(p.no)}`,
        periodLabel: `تاريخ الفاتورة: ${toEnglishDigits(p.date)}`,
        meta: `اسم الشركة: ${p.supplier} | العنوان: ${settings.address}`,
        infoRows: [
          { label: 'رقم فاتورة المشتريات:', value: toEnglishDigits(p.no), highlight: true },
          { label: 'اسم الشركة / المورد:', value: p.supplier, highlight: true },
          { label: 'التاريخ:', value: toEnglishDigits(p.date) },
        ],
        columns: ['الصنف', 'الكمية', 'السعر', 'الإجمالي'],
        rows: p.items.map((it) => [
          it.item,
          formatNumEn(it.qty),
          fmtCur(it.cost),
          fmtCur(it.lineTotal),
        ]),
        summaryBoxes: [
          { label: 'الإجمالي', value: fmtCur(p.total), tone: 'purple' },
          { label: 'المدفوع', value: fmtCur(p.paid), tone: 'green' },
          { label: 'المتبقي', value: fmtCur(p.rem), tone: p.rem > 0 ? 'red' : 'green' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    const handleAddDraftLine = () => {
      if (!purItem.trim()) return showToast('أدخل اسم الصنف أولاً');
      if (currentQty <= 0) return showToast('أدخل كمية صحيحة أكبر من صفر');
      if (currentCost <= 0) return showToast('حدد السعر الصحيح أكبر من صفر');
      setPurDraftLines((prev) => [
        ...prev,
        { item: purItem.trim(), qty: currentQty, cost: currentCost, lineTotal: currentLineTotal },
      ]);
      setPurItem('');
      setPurQty('1');
      setPurCost('');
      showToast('تمت إضافة الصنف إلى الفاتورة');
    };

    const handleSavePurchase = (andPrint: boolean) => {
      const cleanCompany = purSupplier.trim();
      if (!cleanCompany) return showToast('يرجى كتابة اسم الشركة أولاً');

      const itemsToSave: PurchaseLineItem[] =
        purDraftLines.length > 0
          ? purDraftLines
          : purItem.trim() && currentQty > 0 && currentCost > 0
          ? [{ item: purItem.trim(), qty: currentQty, cost: currentCost, lineTotal: currentLineTotal }]
          : [];

      if (itemsToSave.length === 0) {
        return showToast('أدخل الصنف والكمية والسعر بشكل صحيح');
      }

      const totalVal = Math.round(itemsToSave.reduce((acc, l) => acc + l.qty * l.cost, 0) * 100) / 100;
      const paidVal = purPaidManual ? Math.max(0, parseCleanNum(purPaid)) : totalVal;
      const remVal = Math.max(0, Math.round((totalVal - paidVal) * 100) / 100);
      const no = purInvoiceNo.trim() || `PO${String(purchases.length + 1).padStart(3, '0')}`;

      const newRecord: PurchaseRecord = {
        no,
        date: formatDateDMY(new Date()),
        supplier: cleanCompany,
        items: itemsToSave.map((it) => ({
          item: it.item,
          qty: it.qty,
          cost: it.cost,
          lineTotal: Math.round(it.qty * it.cost * 100) / 100,
        })),
        total: totalVal,
        paid: paidVal,
        rem: remVal,
      };

      setPurchases((prev) => [newRecord, ...prev]);
      setSelectedPurchaseNo(no);
      setPurSupplier('');
      setPurInvoiceNo('');
      setPurItem('');
      setPurQty('1');
      setPurCost('');
      setPurDraftLines([]);
      setPurPaid('');
      setPurPaidManual(false);
      showToast(`تم حفظ فاتورة المشتريات (${no}) لشركة «${cleanCompany}» بمبلغ ${totalVal}`);

      if (andPrint) {
        openPurchaseA4(newRecord);
      }
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة فواتير المشتريات"
          icon={ShoppingBag}
          rightContent={
            <button
              type="button"
              onClick={() => {
                if (purSupplier.trim() && (purDraftLines.length > 0 || (purItem.trim() && currentCost > 0))) {
                  handleSavePurchase(true);
                } else if (activePur) {
                  openPurchaseA4(activePur);
                } else {
                  showToast('اختر فاتورة أو أدخل بيانات فاتورة جديدة للطباعة');
                }
              }}
              className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
            >
              <Printer className="w-3.5 h-3.5" />
              <span>طباعة الفاتورة</span>
            </button>
          }
        />
        <div className="grid grid-cols-1 xl:grid-cols-[1.25fr_1fr] gap-3 flex-1">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 overflow-auto">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-center">رقم الفاتورة</th>
                  <th className="py-2 px-2 text-center">التاريخ</th>
                  <th className="py-2 px-2 text-right">اسم الشركة</th>
                  <th className="py-2 px-2 text-center">الإجمالي</th>
                  <th className="py-2 px-2 text-center">المدفوع</th>
                  <th className="py-2 px-2 text-center">المتبقي</th>
                  <th className="py-2 px-2 text-center">طباعة</th>
                </tr>
              </thead>
              <tbody>
                {purchases.map((p) => (
                  <tr
                    key={p.no}
                    onClick={() => setSelectedPurchaseNo(p.no)}
                    className={`cursor-pointer border-b border-[#EFEAF8] ${
                      selectedPurchaseNo === p.no ? 'bg-[#EDE5F7] font-bold' : 'odd:bg-white even:bg-[#FAF7FE]'
                    }`}
                  >
                    <td className="py-2 px-2 text-center font-mono-tabular ltr-digits font-bold text-[#632C91]">{toEnglishDigits(p.no)}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular ltr-digits">{toEnglishDigits(p.date)}</td>
                    <td className="py-2 px-2 font-bold">{p.supplier}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular font-bold">{p.total}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular">{p.paid}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular text-[#D63344]">{p.rem}</td>
                    <td className="py-2 px-2 text-center">
                      <button
                        type="button"
                        onClick={(e) => {
                          e.stopPropagation();
                          setSelectedPurchaseNo(p.no);
                          openPurchaseA4(p);
                        }}
                        className="px-2 py-1 rounded bg-[#632C91] text-white text-[10px] font-bold"
                      >
                        طباعة
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
              تسجيل فاتورة مشتريات جديدة
            </div>

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="block text-[11px] font-bold mb-1">اسم الشركة (كتابة):</label>
                <input
                  type="text"
                  value={purSupplier}
                  onChange={(e) => setPurSupplier(e.target.value)}
                  placeholder="اكتب اسم الشركة..."
                  className="w-full border border-[#632C91] rounded px-2.5 py-1.5 text-xs bg-white"
                />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">رقم فاتورة الشركة:</label>
                <input
                  type="text"
                  value={purInvoiceNo}
                  onChange={(e) => setPurInvoiceNo(e.target.value)}
                  placeholder="تلقائي أو يدوي"
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular"
                />
              </div>
            </div>

            <div className="grid grid-cols-3 gap-2">
              <div>
                <label className="block text-[11px] font-bold mb-1">الصنف:</label>
                <input
                  value={purItem}
                  onChange={(e) => setPurItem(e.target.value)}
                  placeholder="اسم الصنف..."
                  className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 text-xs"
                />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1">الكمية:</label>
                <input
                  value={purQty}
                  onChange={(e) => setPurQty(e.target.value)}
                  placeholder="1"
                  className="w-full border border-[#C7B9DC] rounded px-2 py-1.5 text-xs font-mono-tabular"
                />
              </div>
              <div>
                <label className="block text-[11px] font-bold mb-1 text-[#461D6B]">السعر:</label>
                <input
                  value={purCost}
                  onChange={(e) => setPurCost(e.target.value)}
                  placeholder="أدخل السعر..."
                  className="w-full border border-[#632C91] rounded px-2 py-1.5 text-xs font-mono-tabular font-bold bg-[#FAF7FE]"
                />
              </div>
            </div>

            <button
              type="button"
              onClick={handleAddDraftLine}
              className="w-full bg-white border border-[#632C91] text-[#632C91] text-xs font-bold py-1.5 rounded-lg flex items-center justify-center gap-1"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>إضافة بند لقائمة الفاتورة</span>
            </button>

            {purDraftLines.length > 0 && (
              <div className="border border-[#E5DCF2] rounded-lg overflow-hidden">
                <table className="w-full text-[11px]">
                  <thead className="bg-[#EFEAF8] text-[#461D6B] font-bold">
                    <tr>
                      <th className="py-1 px-2 text-right">الصنف</th>
                      <th className="py-1 px-1 text-center">الكمية</th>
                      <th className="py-1 px-1 text-center">السعر</th>
                      <th className="py-1 px-1 text-center">الإجمالي</th>
                      <th className="py-1 px-1 text-center">حذف</th>
                    </tr>
                  </thead>
                  <tbody>
                    {purDraftLines.map((line, idx) => (
                      <tr key={idx} className="border-t border-[#EFEAF8]">
                        <td className="py-1 px-2 font-bold">{line.item}</td>
                        <td className="py-1 px-1 text-center font-mono-tabular">{line.qty}</td>
                        <td className="py-1 px-1 text-center font-mono-tabular">{line.cost}</td>
                        <td className="py-1 px-1 text-center font-mono-tabular font-bold text-[#632C91]">{line.lineTotal}</td>
                        <td className="py-1 px-1 text-center">
                          <button
                            type="button"
                            onClick={() => setPurDraftLines((prev) => prev.filter((_, i) => i !== idx))}
                            className="text-[#D63344] font-bold"
                          >
                            ✕
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            <div className="grid grid-cols-3 gap-2 bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg p-2 text-xs">
              <div>
                <div className="text-[10px] font-bold text-[#65577A]">الإجمالي:</div>
                <div className="font-mono-tabular font-extrabold text-[#632C91] text-sm">{draftTotal}</div>
              </div>
              <div>
                <div className="text-[10px] font-bold text-[#65577A]">المدفوع:</div>
                <input
                  value={purPaidManual ? purPaid : String(draftTotal)}
                  onChange={(e) => {
                    setPurPaidManual(true);
                    setPurPaid(e.target.value);
                  }}
                  className="w-full border border-[#C7B9DC] rounded px-1.5 py-0.5 text-xs font-mono-tabular bg-white"
                />
              </div>
              <div>
                <div className="text-[10px] font-bold text-[#65577A]">المتبقي:</div>
                <div className="font-mono-tabular font-extrabold text-[#D63344] text-sm">{draftRem}</div>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => handleSavePurchase(false)}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2.5 rounded-lg flex items-center justify-center gap-1 shadow"
              >
                <Save className="w-3.5 h-3.5" />
                <span>حفظ الفاتورة</span>
              </button>
              <button
                type="button"
                onClick={() => handleSavePurchase(true)}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold py-2.5 rounded-lg flex items-center justify-center gap-1 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>حفظ وطباعة الفاتورة</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'expenses') {
    const cleanNumericInput = (v: string) => toEnglishDigits(v).replace(/[^\d.]/g, '');

    // Recompute cumulative employee advances, deductions, bonuses, and net balances chronologically
    const recalculateAllEmpTxs = (list: EmpTxRecord[]): EmpTxRecord[] => {
      const grouped = new Map<string, EmpTxRecord[]>();
      list.forEach((tx) => {
        const key = tx.employeeName.trim();
        const arr = grouped.get(key) ?? [];
        arr.push(tx);
        grouped.set(key, arr);
      });

      const updatedById = new Map<number, EmpTxRecord>();
      grouped.forEach((empList) => {
        const chrono = [...empList].sort((a, b) => {
          const dA = `${toIsoDate(a.date)} ${toEnglishDigits(a.time || '00:00:00')}`;
          const dB = `${toIsoDate(b.date)} ${toEnglishDigits(b.time || '00:00:00')}`;
          if (dA !== dB) return dA.localeCompare(dB);
          return a.id - b.id;
        });

        let adv = 0;
        let ded = 0;
        let bon = 0;
        let paid = 0;
        chrono.forEach((tx) => {
          if (tx.txType === 'سلفة على الراتب') adv += tx.amount;
          else if (tx.txType === 'خصم على الموظف') ded += tx.amount;
          else if (tx.txType === 'صرف مكافأة') bon += tx.amount;
          else if (tx.txType === 'صرف راتب' || tx.txType === 'مصروف موظف') paid += tx.amount;

          const net = tx.agreedSalary + bon - adv - ded - paid;
          updatedById.set(tx.id, {
            ...tx,
            totalAdvances: adv,
            totalDeductions: ded,
            totalBonuses: bon,
            netBalance: net,
            balanceStatus: net >= 0 ? 'دائن' : 'مدين',
          });
        });
      });

      return list.map((tx) => updatedById.get(tx.id) ?? tx);
    };

    // Unified Ledger combining Expenses + Employee Transactions cleanly without duplicating linked payouts
    interface UnifiedLedgerRow {
      kind: 'expense' | 'emp';
      id: number;
      txNo: string;
      date: string;
      isoDate: string;
      time: string;
      category: string;
      subType: string;
      recipientOrEmp: string;
      description: string;
      amount: number;
      paymentMethod: string;
      billingMonth: string;
      referenceNo: string;
      user: string;
      status: string;
      rawExpense?: ExpenseRecord;
      rawEmpTx?: EmpTxRecord;
    }

    const empTxById = new Map<number, EmpTxRecord>(empTransactions.map((t) => [t.id, t]));
    const unifiedRows: UnifiedLedgerRow[] = [];

    expenses.forEach((ex) => {
      const linkedEmp =
        (ex.linkedEmpTxId ? empTxById.get(ex.linkedEmpTxId) : undefined) ??
        empTransactions.find((t) => t.linkedExpenseId === ex.id);
      const iso = toIsoDate(ex.date) || formatDateISO(new Date());
      unifiedRows.push({
        kind: linkedEmp ? 'emp' : 'expense',
        id: linkedEmp ? linkedEmp.id : ex.id,
        txNo: toEnglishDigits(ex.txNo || `EXP-${String(ex.id).padStart(5, '0')}`),
        date: formatDateDMY(iso) || toEnglishDigits(ex.date),
        isoDate: iso,
        time: toEnglishDigits(ex.time || linkedEmp?.time || '00:00:00'),
        category: ex.cat,
        subType: linkedEmp ? linkedEmp.txType : (ex.subType || ex.cat),
        recipientOrEmp: linkedEmp ? linkedEmp.employeeName : (ex.recipientName || '-'),
        description: ex.desc || '-',
        amount: ex.amount,
        paymentMethod: ex.paymentMethod || linkedEmp?.paymentMethod || 'نقدي',
        billingMonth: toEnglishDigits(ex.billingMonth || linkedEmp?.billingMonth || iso.slice(0, 7)),
        referenceNo: toEnglishDigits(ex.referenceNo || ''),
        user: ex.user,
        status: ex.status || 'مكتمل',
        rawExpense: ex,
        rawEmpTx: linkedEmp,
      });
    });

    // Include employee records that have no linked Expense (e.g. 'خصم على الموظف' or legacy starter records)
    const linkedEmpIdsInExpenses = new Set<number>();
    expenses.forEach((ex) => {
      if (ex.linkedEmpTxId) linkedEmpIdsInExpenses.add(ex.linkedEmpTxId);
    });
    empTransactions.forEach((tx) => {
      if (linkedEmpIdsInExpenses.has(tx.id)) return;
      if (tx.linkedExpenseId && expenses.some((ex) => ex.id === tx.linkedExpenseId)) return;
      const iso = toIsoDate(tx.date) || formatDateISO(new Date());
      unifiedRows.push({
        kind: 'emp',
        id: tx.id,
        txNo: toEnglishDigits(tx.txNo || `EMP-${String(tx.id).padStart(5, '0')}`),
        date: toEnglishDigits(tx.date),
        isoDate: iso,
        time: toEnglishDigits(tx.time || '00:00:00'),
        category: 'رواتب',
        subType: tx.txType,
        recipientOrEmp: tx.employeeName,
        description: tx.notes || tx.txType,
        amount: tx.amount,
        paymentMethod: tx.paymentMethod || (tx.txType === 'خصم على الموظف' ? 'خصم إداري' : 'نقدي'),
        billingMonth: toEnglishDigits(tx.billingMonth || iso.slice(0, 7)),
        referenceNo: '',
        user: tx.createdBy,
        status: tx.txType === 'خصم على الموظف' ? 'مخصوم' : 'مكتمل',
        rawEmpTx: tx,
      });
    });

    unifiedRows.sort((a, b) => {
      if (a.isoDate !== b.isoDate) return b.isoDate.localeCompare(a.isoDate);
      if (a.time !== b.time) return b.time.localeCompare(a.time);
      return b.id - a.id;
    });

    const searchTerm = expSearch.trim().toLowerCase();
    const filteredLedger = unifiedRows.filter((row) => {
      if (expFromDate && row.isoDate < expFromDate) return false;
      if (expToDate && row.isoDate > expToDate) return false;
      if (expFilterCat !== 'الكل' && row.category !== expFilterCat) return false;
      if (expFilterPayment !== 'الكل' && row.paymentMethod !== expFilterPayment) return false;
      if (searchTerm) {
        const hay = `${row.txNo} ${row.category} ${row.subType} ${row.recipientOrEmp} ${row.description} ${row.user} ${row.referenceNo} ${row.paymentMethod}`.toLowerCase();
        if (!hay.includes(searchTerm)) return false;
      }
      return true;
    });

    const filteredExpensesTotal = filteredLedger
      .filter((r) => !(r.kind === 'emp' && r.subType === 'خصم على الموظف'))
      .reduce((sum, r) => sum + r.amount, 0);

    // Employee live auto-calculation for the form when expCat === 'رواتب'
    const cleanEmpName = empName.trim();
    const sameEmpTxsExcludingEditing = empTransactions.filter(
      (t) =>
        t.employeeName.trim() === cleanEmpName &&
        !(editingTx?.kind === 'emp' && editingTx.id === t.id)
    );
    const prevAgreedSalary = sameEmpTxsExcludingEditing[0]?.agreedSalary || 0;
    const baseSalary = Math.max(0, Number(cleanNumericInput(empAgreedSalary)) || prevAgreedSalary);
    const prevAdvances = sameEmpTxsExcludingEditing
      .filter((t) => t.txType === 'سلفة على الراتب')
      .reduce((a, b) => a + b.amount, 0);
    const prevDeductions = sameEmpTxsExcludingEditing
      .filter((t) => t.txType === 'خصم على الموظف')
      .reduce((a, b) => a + b.amount, 0);
    const prevBonuses = sameEmpTxsExcludingEditing
      .filter((t) => t.txType === 'صرف مكافأة')
      .reduce((a, b) => a + b.amount, 0);
    const prevPaidAll = sameEmpTxsExcludingEditing
      .filter((t) => t.txType === 'صرف راتب' || t.txType === 'مصروف موظف')
      .reduce((a, b) => a + b.amount, 0);

    const pendingAmt = Math.max(0, Number(cleanNumericInput(expAmount)) || 0);
    const liveAdvances = prevAdvances + (expCat === 'رواتب' && empTxType === 'سلفة على الراتب' ? pendingAmt : 0);
    const liveDeductions = prevDeductions + (expCat === 'رواتب' && empTxType === 'خصم على الموظف' ? pendingAmt : 0);
    const liveBonuses = prevBonuses + (expCat === 'رواتب' && empTxType === 'صرف مكافأة' ? pendingAmt : 0);
    const livePaidAll =
      prevPaidAll + (expCat === 'رواتب' && (empTxType === 'صرف راتب' || empTxType === 'مصروف موظف') ? pendingAmt : 0);
    const liveNet = baseSalary + liveBonuses - liveAdvances - liveDeductions - livePaidAll;
    const liveStatus: 'دائن' | 'مدين' = liveNet >= 0 ? 'دائن' : 'مدين';

    const knownNames = Array.from(
      new Set([
        'أحمد علي',
        'محمد صالح',
        'خالد حسن',
        ...usersList.map((u) => u.display),
        ...empTransactions.map((t) => t.employeeName),
      ])
    ).filter(Boolean);

    const resetExpenseForm = (keepCategory = true) => {
      if (!keepCategory) setExpCat('إيجار');
      setEditingTx(null);
      setExpAmount('');
      setExpDate(formatDateISO(new Date()));
      setExpTime(formatTime24(new Date()));
      setExpDesc('');
      setExpRecipientName('');
      setExpPaymentMethod('نقدي');
      setExpMonth(formatDateISO(new Date()).slice(0, 7));
      setExpReferenceNo('');
      setExpSubType('');
      setEmpName('');
      setEmpAgreedSalary('');
      setEmpTxType('صرف راتب');
      setEmpNotes('');
    };

    const openVoucherA4ForRow = (row: UnifiedLedgerRow) => {
      if (row.kind === 'emp' && row.rawEmpTx) {
        const tx = row.rawEmpTx;
        const allForEmp = empTransactions.filter((t) => t.employeeName.trim() === tx.employeeName.trim());
        const empPaid = allForEmp
          .filter((t) => t.txType === 'صرف راتب' || t.txType === 'مصروف موظف')
          .reduce((a, b) => a + b.amount, 0);
        setLargeDocPreview({
          filePrefix: `AlSaeedPOS_Voucher_${tx.employeeName}_${row.txNo}`,
          title: 'سند صرف / حركة مالية للموظف',
          periodLabel: `التاريخ: ${toEnglishDigits(tx.date)} — الوقت: ${toEnglishDigits(tx.time)}`,
          meta: `رقم المعاملة: ${row.txNo} | الشهر: ${toEnglishDigits(tx.billingMonth || row.billingMonth)}`,
          infoRows: [
            { label: 'رقم المعاملة:', value: row.txNo, highlight: true },
            { label: 'اسم الموظف:', value: tx.employeeName, highlight: true },
            { label: 'نوع العملية:', value: tx.txType, highlight: true },
            { label: 'مبلغ العملية الحالية:', value: fmtCur(tx.amount), highlight: true },
            { label: 'الراتب المتفق عليه:', value: fmtCur(tx.agreedSalary) },
            { label: 'طريقة الدفع:', value: tx.paymentMethod || row.paymentMethod },
            { label: 'الشهر:', value: toEnglishDigits(tx.billingMonth || row.billingMonth) },
            { label: 'التاريخ والوقت:', value: `${toEnglishDigits(tx.date)} — ${toEnglishDigits(tx.time)}` },
            { label: 'البيان / الملاحظات:', value: tx.notes || '-' },
            { label: 'المستخدم / المحاسب:', value: tx.createdBy },
          ],
          columns: ['الراتب المتفق', 'إجمالي السلف', 'إجمالي الخصومات', 'إجمالي المكافآت', 'المسدد سابقاً', 'الصافي المتبقي'],
          rows: [
            [
              fmtCur(tx.agreedSalary),
              fmtCur(tx.totalAdvances),
              fmtCur(tx.totalDeductions),
              fmtCur(tx.totalBonuses),
              fmtCur(empPaid),
              `${fmtCur(Math.abs(tx.netBalance))} (${tx.balanceStatus})`,
            ],
          ],
          summaryBoxes: [
            { label: 'المبلغ المصروف في السند', value: fmtCur(tx.amount), tone: 'purple' },
            { label: 'إجمالي السلف والخصومات', value: fmtCur(tx.totalAdvances + tx.totalDeductions), tone: 'red' },
            {
              label: tx.balanceStatus === 'دائن' ? 'الباقي للموظف (دائن)' : 'المتبقي على الموظف (مدين)',
              value: `${fmtCur(Math.abs(tx.netBalance))} — ${tx.balanceStatus}`,
              tone: tx.balanceStatus === 'دائن' ? 'green' : 'red',
            },
          ],
          footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
          showSignatures: true,
        });
        return;
      }

      const infoRows: Array<{ label: string; value: string; highlight?: boolean }> = [
        { label: 'رقم المعاملة:', value: row.txNo, highlight: true },
        { label: 'نوع المصروف:', value: row.category + (row.subType && row.subType !== row.category ? ` — ${row.subType}` : ''), highlight: true },
        { label: 'المستلم / الجهة:', value: row.recipientOrEmp && row.recipientOrEmp !== '-' ? row.recipientOrEmp : 'جهة الصرف المباشر', highlight: true },
        { label: 'المبلغ المصروف:', value: fmtCur(row.amount), highlight: true },
        { label: 'طريقة الدفع:', value: row.paymentMethod },
        { label: 'التاريخ والوقت:', value: `${row.date} — ${row.time}` },
      ];
      if (row.billingMonth) infoRows.push({ label: 'الشهر:', value: row.billingMonth });
      if (row.referenceNo) infoRows.push({ label: 'رقم العداد / الاشتراك / المرجع:', value: row.referenceNo });
      infoRows.push({ label: 'البيان / التفاصيل:', value: row.description || '-' });
      infoRows.push({ label: 'المستخدم:', value: row.user });

      setLargeDocPreview({
        filePrefix: `AlSaeedPOS_Voucher_${row.txNo}`,
        title: 'سند صرف',
        periodLabel: `تاريخ السند: ${row.date} — الوقت: ${row.time}`,
        meta: `رقم المعاملة: ${row.txNo} | التصنيف: ${row.category}`,
        infoRows,
        columns: ['رقم المعاملة', 'النوع', 'المستلم / الجهة', 'طريقة الدفع', 'المبلغ'],
        rows: [[row.txNo, row.category, row.recipientOrEmp, row.paymentMethod, fmtCur(row.amount)]],
        summaryBoxes: [
          { label: 'تصنيف المصروف', value: row.category, tone: 'purple' },
          { label: 'طريقة الدفع', value: row.paymentMethod, tone: 'green' },
          { label: 'إجمالي مبلغ السند', value: fmtCur(row.amount), tone: 'red' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    const handleSaveUnifiedExpense = (andPrint: boolean) => {
      const cleanAmtStr = cleanNumericInput(expAmount);
      const amt = Number(cleanAmtStr);
      if (!cleanAmtStr || Number.isNaN(amt) || amt <= 0) {
        return showToast('يرجى إدخال مبلغ صحيح أكبر من صفر');
      }
      if (amt > 100000000) {
        return showToast('المبلغ المدخل غير منطقي، يرجى المراجعة');
      }

      const isoDate = toEnglishDigits(expDate).trim() || formatDateISO(new Date());
      const ddmmyyyy = formatDateDMY(isoDate) || formatDateDMY(new Date());
      const cleanTime = toEnglishDigits(expTime).trim() || formatTime24(new Date());
      const cleanMonth = toEnglishDigits(expMonth).trim() || isoDate.slice(0, 7);
      const cleanRef = toEnglishDigits(expReferenceNo).trim();

      if (expCat === 'رواتب') {
        if (!cleanEmpName) return showToast('يرجى إدخال أو اختيار اسم الموظف');
        const salNum = Number(cleanNumericInput(empAgreedSalary)) || prevAgreedSalary;
        if (salNum <= 0 || salNum > 100000000) {
          return showToast('يرجى إدخال الراتب المتفق عليه بشكل صحيح وأكبر من صفر');
        }

        const noteVal = empNotes.trim() || `${empTxType} - ${cleanEmpName} (${cleanMonth})`;
        const isEditingEmp = editingTx?.kind === 'emp';
        const targetEmpId = isEditingEmp
          ? editingTx.id
          : (empTransactions.length > 0 ? Math.max(...empTransactions.map((t) => t.id)) : 0) + 1;
        const txNo =
          (isEditingEmp ? empTransactions.find((t) => t.id === targetEmpId)?.txNo : undefined) ??
          `EMP-${String(targetEmpId).padStart(5, '0')}`;

        // Manage linked Expense record for cash payouts (all except pure payroll deduction)
        const needsExpenseRow = empTxType !== 'خصم على الموظف';
        let nextExpenses = [...expenses];
        const existingEmpRow = isEditingEmp ? empTransactions.find((t) => t.id === targetEmpId) : undefined;
        let linkedExpId = existingEmpRow?.linkedExpenseId;

        if (needsExpenseRow) {
          if (linkedExpId && nextExpenses.some((e) => e.id === linkedExpId)) {
            nextExpenses = nextExpenses.map((e) =>
              e.id === linkedExpId
                ? {
                    ...e,
                    date: isoDate,
                    time: cleanTime,
                    cat: 'رواتب',
                    amount: amt,
                    desc: `${empTxType} - ${cleanEmpName}${empNotes.trim() ? ` (${empNotes.trim()})` : ''}`,
                    recipientName: cleanEmpName,
                    paymentMethod: expPaymentMethod,
                    billingMonth: cleanMonth,
                    subType: empTxType,
                    status: 'معدل',
                  }
                : e
            );
          } else {
            linkedExpId = (nextExpenses.length > 0 ? Math.max(...nextExpenses.map((e) => e.id)) : 0) + 1;
            nextExpenses = [
              {
                id: linkedExpId,
                txNo,
                date: isoDate,
                time: cleanTime,
                cat: 'رواتب',
                amount: amt,
                desc: `${empTxType} - ${cleanEmpName}${empNotes.trim() ? ` (${empNotes.trim()})` : ''}`,
                user: currentUser.display,
                recipientName: cleanEmpName,
                paymentMethod: expPaymentMethod,
                billingMonth: cleanMonth,
                subType: empTxType,
                linkedEmpTxId: targetEmpId,
                status: isEditingEmp ? 'معدل' : 'مكتمل',
              },
              ...nextExpenses,
            ];
          }
        } else if (linkedExpId) {
          nextExpenses = nextExpenses.filter((e) => e.id !== linkedExpId);
          linkedExpId = undefined;
        }

        const newOrUpdatedEmpTx: EmpTxRecord = {
          id: targetEmpId,
          txNo,
          employeeName: cleanEmpName,
          agreedSalary: salNum,
          txType: empTxType,
          amount: amt,
          date: ddmmyyyy,
          time: cleanTime,
          billingMonth: cleanMonth,
          paymentMethod: empTxType === 'خصم على الموظف' ? 'خصم إداري' : expPaymentMethod,
          notes: noteVal,
          totalAdvances: liveAdvances,
          totalDeductions: liveDeductions,
          totalBonuses: liveBonuses,
          netBalance: liveNet,
          balanceStatus: liveStatus,
          createdBy: existingEmpRow?.createdBy || currentUser.display,
          linkedExpenseId: linkedExpId,
        };

        const rawUpdatedList = isEditingEmp
          ? empTransactions.map((t) => (t.id === targetEmpId ? newOrUpdatedEmpTx : t))
          : [newOrUpdatedEmpTx, ...empTransactions];

        const recalculated = recalculateAllEmpTxs(rawUpdatedList);
        const finalSavedEmp = recalculated.find((t) => t.id === targetEmpId) ?? newOrUpdatedEmpTx;

        setEmpTransactions(recalculated);
        setExpenses(nextExpenses);
        resetExpenseForm(true);
        showToast(
          isEditingEmp
            ? `تم تعديل حركة «${cleanEmpName}» وتحديث الرصيد (${finalSavedEmp.balanceStatus}: ${formatNumEn(Math.abs(finalSavedEmp.netBalance))})`
            : `تم حفظ سند «${cleanEmpName}» (${finalSavedEmp.balanceStatus}: ${formatNumEn(Math.abs(finalSavedEmp.netBalance))})`
        );

        if (andPrint) {
          openVoucherA4ForRow({
            kind: 'emp',
            id: finalSavedEmp.id,
            txNo,
            date: finalSavedEmp.date,
            isoDate,
            time: finalSavedEmp.time,
            category: 'رواتب',
            subType: finalSavedEmp.txType,
            recipientOrEmp: finalSavedEmp.employeeName,
            description: finalSavedEmp.notes,
            amount: finalSavedEmp.amount,
            paymentMethod: finalSavedEmp.paymentMethod || expPaymentMethod,
            billingMonth: finalSavedEmp.billingMonth || cleanMonth,
            referenceNo: '',
            user: finalSavedEmp.createdBy,
            status: isEditingEmp ? 'معدل' : 'مكتمل',
            rawEmpTx: finalSavedEmp,
          });
        }
        return;
      }

      // Non-employee Expense Categories (إيجار / ماء / كهرباء / مشتريات / نقل / صيانة / أخرى)
      const recipientLabel = expRecipientName.trim();
      if (expCat === 'إيجار' && !recipientLabel) {
        return showToast('يرجى إدخال اسم المؤجر / العقار');
      }
      if ((expCat === 'كهرباء' || expCat === 'ماء') && !recipientLabel && !cleanRef) {
        return showToast('يرجى إدخال الجهة / الموفر أو رقم العداد');
      }

      const autoDescParts: string[] = [];
      if (expDesc.trim()) autoDescParts.push(expDesc.trim());
      else {
        autoDescParts.push(expSubType.trim() || expCat);
        if (recipientLabel) autoDescParts.push(`(${recipientLabel})`);
        if (cleanMonth && (expCat === 'إيجار' || expCat === 'كهرباء' || expCat === 'ماء')) {
          autoDescParts.push(`شهر ${cleanMonth}`);
        }
        if (cleanRef) autoDescParts.push(`رقم ${cleanRef}`);
      }
      const finalDesc = autoDescParts.join(' - ');

      const isEditingExpense = editingTx?.kind === 'expense';
      const targetId = isEditingExpense
        ? editingTx.id
        : (expenses.length > 0 ? Math.max(...expenses.map((e) => e.id)) : 0) + 1;
      const existingExp = isEditingExpense ? expenses.find((e) => e.id === targetId) : undefined;
      const txNo = existingExp?.txNo || `EXP-${String(targetId).padStart(5, '0')}`;

      const savedExp: ExpenseRecord = {
        id: targetId,
        txNo,
        date: isoDate,
        time: cleanTime,
        cat: expCat,
        amount: amt,
        desc: finalDesc,
        user: existingExp?.user || currentUser.display,
        recipientName: recipientLabel || (existingExp?.recipientName ?? ''),
        paymentMethod: expPaymentMethod,
        billingMonth: cleanMonth,
        referenceNo: cleanRef,
        subType: expSubType.trim() || expCat,
        status: isEditingExpense ? 'معدل' : 'مكتمل',
      };

      setExpenses((prev) =>
        isEditingExpense ? prev.map((e) => (e.id === targetId ? savedExp : e)) : [savedExp, ...prev]
      );
      resetExpenseForm(true);
      showToast(isEditingExpense ? `تم تعديل سند المصروف (${txNo}) بنجاح` : `تم تسجيل المصروف (${txNo}) بنجاح`);

      if (andPrint) {
        openVoucherA4ForRow({
          kind: 'expense',
          id: savedExp.id,
          txNo,
          date: ddmmyyyy,
          isoDate,
          time: cleanTime,
          category: savedExp.cat,
          subType: savedExp.subType || savedExp.cat,
          recipientOrEmp: savedExp.recipientName || '-',
          description: savedExp.desc,
          amount: savedExp.amount,
          paymentMethod: savedExp.paymentMethod || 'نقدي',
          billingMonth: savedExp.billingMonth || '',
          referenceNo: savedExp.referenceNo || '',
          user: savedExp.user,
          status: savedExp.status || 'مكتمل',
          rawExpense: savedExp,
        });
      }
    };

    const startEditRow = (row: UnifiedLedgerRow) => {
      if (row.kind === 'emp' && row.rawEmpTx) {
        const tx = row.rawEmpTx;
        setEditingTx({ kind: 'emp', id: tx.id });
        setExpCat('رواتب');
        setEmpName(tx.employeeName);
        setEmpAgreedSalary(String(tx.agreedSalary));
        setEmpTxType(tx.txType);
        setExpAmount(String(tx.amount));
        setExpDate(toIsoDate(tx.date) || formatDateISO(new Date()));
        setExpTime(toEnglishDigits(tx.time || formatTime24(new Date())));
        setExpMonth(toEnglishDigits(tx.billingMonth || (toIsoDate(tx.date) || '').slice(0, 7)));
        setExpPaymentMethod(tx.paymentMethod && tx.paymentMethod !== 'خصم إداري' ? tx.paymentMethod : 'نقدي');
        setEmpNotes(tx.notes);
        showToast(`وضع التعديل مفعل للمعاملة ${row.txNo}`);
        return;
      }

      if (row.rawExpense) {
        const ex = row.rawExpense;
        setEditingTx({ kind: 'expense', id: ex.id });
        setExpCat(EXPENSE_CATEGORIES.includes(ex.cat as (typeof EXPENSE_CATEGORIES)[number]) ? ex.cat : 'أخرى');
        setExpAmount(String(ex.amount));
        setExpDate(toIsoDate(ex.date) || formatDateISO(new Date()));
        setExpTime(toEnglishDigits(ex.time || formatTime24(new Date())));
        setExpDesc(ex.desc);
        setExpRecipientName(ex.recipientName || '');
        setExpPaymentMethod(ex.paymentMethod || 'نقدي');
        setExpMonth(toEnglishDigits(ex.billingMonth || ex.date.slice(0, 7)));
        setExpReferenceNo(toEnglishDigits(ex.referenceNo || ''));
        setExpSubType(ex.subType || '');
        showToast(`وضع التعديل مفعل للمعاملة ${row.txNo}`);
      }
    };

    const confirmDeleteRow = () => {
      if (!pendingDeleteTx) return;
      if (pendingDeleteTx.kind === 'emp') {
        const target = empTransactions.find((t) => t.id === pendingDeleteTx.id);
        const remainingEmp = recalculateAllEmpTxs(empTransactions.filter((t) => t.id !== pendingDeleteTx.id));
        setEmpTransactions(remainingEmp);
        setExpenses((prev) =>
          prev.filter((e) => e.linkedEmpTxId !== pendingDeleteTx.id && e.id !== target?.linkedExpenseId)
        );
      } else {
        const targetExp = expenses.find((e) => e.id === pendingDeleteTx.id);
        setExpenses((prev) => prev.filter((e) => e.id !== pendingDeleteTx.id));
        if (targetExp?.linkedEmpTxId) {
          setEmpTransactions((prev) =>
            recalculateAllEmpTxs(prev.filter((t) => t.id !== targetExp.linkedEmpTxId))
          );
        }
      }
      if (editingTx && editingTx.kind === pendingDeleteTx.kind && editingTx.id === pendingDeleteTx.id) {
        resetExpenseForm(true);
      }
      showToast(`تم حذف السجل (${pendingDeleteTx.label}) وإعادة احتساب الأرصدة`);
      setPendingDeleteTx(null);
    };

    const openFilteredLedgerA4 = (rows: UnifiedLedgerRow[], titleText = 'تقرير المصروفات الشامل', period = '') => {
      if (rows.length === 0) return showToast('لا توجد سجلات للطباعة ضمن التصفية المحددة');
      const totalOut = rows
        .filter((r) => !(r.kind === 'emp' && r.subType === 'خصم على الموظف'))
        .reduce((a, b) => a + b.amount, 0);
      const salariesSum = rows.filter((r) => r.subType === 'صرف راتب').reduce((a, b) => a + b.amount, 0);
      const advancesSum = rows.filter((r) => r.subType === 'سلفة على الراتب').reduce((a, b) => a + b.amount, 0);
      const deductionsSum = rows.filter((r) => r.subType === 'خصم على الموظف').reduce((a, b) => a + b.amount, 0);
      const bonusesSum = rows.filter((r) => r.subType === 'صرف مكافأة').reduce((a, b) => a + b.amount, 0);

      setLargeDocPreview({
        filePrefix: 'AlSaeedPOS_ExpensesReport',
        title: titleText,
        periodLabel:
          period ||
          (expFromDate || expToDate
            ? `الفترة الزمنية: من ${toEnglishDigits(expFromDate || 'البداية')} إلى ${toEnglishDigits(expToDate || 'الآن')}`
            : 'الفترة الزمنية: جميع التواريخ المسجلة'),
        meta: `عدد المعاملات: ${formatNumEn(rows.length)}`,
        columns: ['رقم المعاملة', 'التاريخ', 'النوع', 'الموظف / المستلم', 'البيان', 'المبلغ', 'طريقة الدفع', 'المستخدم'],
        rows: rows.map((r) => [
          r.txNo,
          r.date,
          r.subType && r.subType !== r.category ? `${r.category} (${r.subType})` : r.category,
          r.recipientOrEmp,
          r.description,
          fmtCur(r.amount),
          r.paymentMethod,
          r.user,
        ]),
        summaryBoxes: [
          { label: 'صافي المنصرف الفعلي', value: fmtCur(totalOut), tone: 'red' },
          { label: 'الرواتب والمكافآت', value: fmtCur(salariesSum + bonusesSum), tone: 'purple' },
          { label: 'السلف / الخصومات', value: `${fmtCur(advancesSum)} / ${fmtCur(deductionsSum)}`, tone: 'green' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    const openCategoryA4 = (cat: string, list: typeof expenses) => {
      if (list.length === 0) return showToast(`لا توجد سجلات لبند «${cat}» للطباعة`);
      const catSum = list.reduce((a, b) => a + b.amount, 0);
      const periodText =
        catFromDate || catToDate
          ? `الفترة الزمنية: من ${toEnglishDigits(catFromDate || 'البداية')} إلى ${toEnglishDigits(catToDate || 'الآن')}`
          : 'الفترة الزمنية: جميع التواريخ المسجلة';
      setLargeDocPreview({
        filePrefix: `AlSaeedPOS_ExpenseCategory_${cat}`,
        title: `كشف مصروفات بند: «${cat}»`,
        periodLabel: periodText,
        meta: `البند: ${cat} | عدد السجلات: ${formatNumEn(list.length)}`,
        columns: ['م', 'التاريخ', 'المستلم / الجهة', 'المبلغ', 'طريقة الدفع', 'البيان', 'المسجل'],
        rows: list.map((ex, idx) => [
          formatNumEn(idx + 1),
          formatDateDMY(toIsoDate(ex.date) || ex.date) || toEnglishDigits(ex.date),
          ex.recipientName || '-',
          fmtCur(ex.amount),
          ex.paymentMethod || 'نقدي',
          ex.desc,
          ex.user,
        ]),
        summaryBoxes: [
          { label: 'عدد السجلات', value: formatNumEn(list.length), tone: 'purple' },
          { label: `إجمالي «${cat}»`, value: fmtCur(catSum), tone: 'red' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    const CATEGORY_META: Record<
      string,
      { label: string; icon: React.ComponentType<{ className?: string }>; subtitle: string }
    > = {
      إيجار: { label: 'إيجار', icon: Home, subtitle: 'إيجار المحل والعقار' },
      ماء: { label: 'ماء', icon: Droplets, subtitle: 'فواتير وخزانات المياه' },
      كهرباء: { label: 'كهرباء', icon: Zap, subtitle: 'فواتير والعداد الكهربائي' },
      رواتب: { label: 'رواتب', icon: Users, subtitle: 'رواتب وسلف ومكافآت الموظفين' },
      مشتريات: { label: 'مشتريات', icon: Package, subtitle: 'مستلزمات ومشتريات سريعة' },
      نقل: { label: 'نقل', icon: Truck, subtitle: 'مواصلات وتوصيل طلبات' },
      صيانة: { label: 'صيانة', icon: Wrench, subtitle: 'صيانة أجهزة ومعدات المطعم' },
      أخرى: { label: 'أخرى', icon: ClipboardList, subtitle: 'مصروفات نثرية ومتنوعة' },
    };

    // Optional Monthly Drilldown View if user clicks "سجل الأشهر للبند"
    if (activeExpenseCategory) {
      const catRecordsAll = expenses.filter((e) => e.cat === activeExpenseCategory);
      const monthsMap = new Map<string, { count: number; total: number }>();
      catRecordsAll.forEach((e) => {
        const m = (toIsoDate(e.date) || e.date).slice(0, 7);
        const cur = monthsMap.get(m) ?? { count: 0, total: 0 };
        monthsMap.set(m, { count: cur.count + 1, total: cur.total + e.amount });
      });
      const monthEntries = Array.from(monthsMap.entries()).sort((a, b) => b[0].localeCompare(a[0]));
      const visibleCatRecords = catRecordsAll.filter((e) => {
        const iso = toIsoDate(e.date) || e.date;
        if (catFromDate && iso < catFromDate) return false;
        if (catToDate && iso > catToDate) return false;
        return true;
      });

      return (
        <div className="p-3.5 space-y-3 flex-1 flex flex-col">
          <ScreenBanner
            title={`سجل مصروفات بند «${activeExpenseCategory}»`}
            icon={Calendar}
            rightContent={
              <>
                <button
                  type="button"
                  onClick={() => openCategoryA4(activeExpenseCategory, visibleCatRecords)}
                  className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>طباعة سند</span>
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setActiveExpenseCategory(null);
                    setCatFromDate('');
                    setCatToDate('');
                  }}
                  className="bg-white border border-[#632C91] text-[#632C91] text-xs font-bold px-3 py-1.5 rounded-lg flex items-center gap-1"
                >
                  <ArrowRight className="w-3.5 h-3.5" />
                  <span>العودة للمصروفات</span>
                </button>
              </>
            }
          />

          <div className="grid grid-cols-1 xl:grid-cols-[0.95fr_1.65fr] gap-3 flex-1">
            <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex items-center justify-between">
                <span>ملخص الأشهر — {activeExpenseCategory}</span>
                {(catFromDate || catToDate) && (
                  <button
                    type="button"
                    onClick={() => {
                      setCatFromDate('');
                      setCatToDate('');
                    }}
                    className="text-[11px] bg-white/20 px-2 py-0.5 rounded"
                  >
                    مسح التاريخ
                  </button>
                )}
              </div>
              <div className="space-y-1.5">
                {monthEntries.length === 0 ? (
                  <div className="text-xs text-[#65577A] text-center py-4">لا توجد سجلات مسجلة لهذا البند بعد</div>
                ) : (
                  monthEntries.map(([monthKey, stats]) => {
                    const [yy, mm] = monthKey.split('-').map(Number);
                    const lastDay = yy && mm ? new Date(yy, mm, 0).getDate() : 30;
                    const mStart = `${monthKey}-01`;
                    const mEnd = `${monthKey}-${String(lastDay).padStart(2, '0')}`;
                    const active = catFromDate === mStart && catToDate === mEnd;
                    return (
                      <button
                        key={monthKey}
                        type="button"
                        onClick={() => {
                          setCatFromDate(mStart);
                          setCatToDate(mEnd);
                        }}
                        className={`w-full flex items-center justify-between px-3 py-2 rounded-lg border text-xs transition ${
                          active
                            ? 'bg-[#632C91] text-white border-[#F2C94C] font-bold shadow-sm'
                            : 'bg-[#FAF7FE] text-[#241438] border-[#D5C8E6] hover:bg-[#EDE5F7]'
                        }`}
                      >
                        <span className="font-mono-tabular font-bold">{toEnglishDigits(monthKey)}</span>
                        <span className="font-mono-tabular">{formatNumEn(stats.count)} سند</span>
                        <span className="font-mono-tabular font-extrabold">{fmtCur(stats.total)}</span>
                      </button>
                    );
                  })
                )}
              </div>
              <div className="bg-[#EFEAF8] rounded-lg px-3 py-2 text-xs font-extrabold text-[#461D6B] flex justify-between">
                <span>الإجمالي الكلي:</span>
                <span className="font-mono-tabular">
                  {fmtCur(catRecordsAll.reduce((a, b) => a + b.amount, 0))}
                </span>
              </div>
            </div>

            <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex flex-col justify-between">
              <div>
                <div className="flex flex-wrap items-center justify-between gap-2 pb-2 mb-2 border-b border-[#EFEAF8] text-xs">
                  <span className="font-bold text-[#461D6B]">تحديد التاريخ يدوياً — «{activeExpenseCategory}»:</span>
                  <div className="flex flex-wrap items-center gap-1.5">
                    <span className="font-bold">من:</span>
                    <input
                      type="date"
                      value={catFromDate}
                      onChange={(e) => setCatFromDate(e.target.value)}
                      className="border border-[#C7B9DC] rounded px-2 py-1 text-xs font-mono-tabular bg-white"
                    />
                    <span className="font-bold">إلى:</span>
                    <input
                      type="date"
                      value={catToDate}
                      onChange={(e) => setCatToDate(e.target.value)}
                      className="border border-[#C7B9DC] rounded px-2 py-1 text-xs font-mono-tabular bg-white"
                    />
                    {(catFromDate || catToDate) && (
                      <button
                        type="button"
                        onClick={() => {
                          setCatFromDate('');
                          setCatToDate('');
                        }}
                        className="px-2 py-1 rounded border border-[#632C91] text-[#632C91] font-bold"
                      >
                        عرض الكل
                      </button>
                    )}
                  </div>
                </div>
                <table className="w-full text-xs">
                  <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                    <tr>
                      <th className="py-2 px-2 text-center">التاريخ</th>
                      <th className="py-2 px-2 text-center">المستلم / الجهة</th>
                      <th className="py-2 px-2 text-center">المبلغ</th>
                      <th className="py-2 px-2 text-right">البيان</th>
                      <th className="py-2 px-2 text-center">المسجل</th>
                    </tr>
                  </thead>
                  <tbody>
                    {visibleCatRecords.map((ex) => (
                      <tr key={ex.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                        <td className="py-2 px-2 text-center font-mono-tabular">{formatDateDMY(toIsoDate(ex.date) || ex.date)}</td>
                        <td className="py-2 px-2 text-center font-semibold">{ex.recipientName || '-'}</td>
                        <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#D63344]">{formatNumEn(ex.amount)}</td>
                        <td className="py-2 px-2">{ex.desc}</td>
                        <td className="py-2 px-2 text-center">{ex.user}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <div className="bg-[#F3ECF9] rounded-lg px-3 py-2 text-xs font-extrabold text-[#461D6B] mt-2 flex justify-between">
                <span>إجمالي العرض ({formatNumEn(visibleCatRecords.length)} سجل):</span>
                <span className="font-mono-tabular text-[#D63344]">
                  {fmtCur(visibleCatRecords.reduce((a, b) => a + b.amount, 0))}
                </span>
              </div>
            </div>
          </div>
        </div>
      );
    }

    // Comprehensive Report Computation
    const allPersonsInLedger = Array.from(
      new Set(unifiedRows.map((r) => r.recipientOrEmp).filter((n) => n && n !== '-'))
    );
    const reportRows = unifiedRows.filter((row) => {
      if (repFromDate && row.isoDate < repFromDate) return false;
      if (repToDate && row.isoDate > repToDate) return false;
      if (repCat !== 'الكل' && row.category !== repCat) return false;
      if (repPerson !== 'الكل' && row.recipientOrEmp !== repPerson) return false;
      if (repPayment !== 'الكل' && row.paymentMethod !== repPayment) return false;
      return true;
    });
    const repTotalExpenses = reportRows
      .filter((r) => !(r.kind === 'emp' && r.subType === 'خصم على الموظف'))
      .reduce((a, b) => a + b.amount, 0);
    const repSalaries = reportRows.filter((r) => r.subType === 'صرف راتب').reduce((a, b) => a + b.amount, 0);
    const repAdvances = reportRows.filter((r) => r.subType === 'سلفة على الراتب').reduce((a, b) => a + b.amount, 0);
    const repDeductions = reportRows.filter((r) => r.subType === 'خصم على الموظف').reduce((a, b) => a + b.amount, 0);
    const repBonuses = reportRows.filter((r) => r.subType === 'صرف مكافأة').reduce((a, b) => a + b.amount, 0);

    // Employee Profile Computation (sorted chronologically so statement matches running balances)
    const profileEmpTxs = profileEmpName
      ? empTransactions
          .filter((t) => t.employeeName.trim() === profileEmpName.trim())
          .filter((t) => {
            const iso = toIsoDate(t.date);
            if (profileFromDate && iso && iso < profileFromDate) return false;
            if (profileToDate && iso && iso > profileToDate) return false;
            return true;
          })
          .slice()
          .sort((a, b) => {
            const dCmp = toIsoDate(a.date).localeCompare(toIsoDate(b.date));
            if (dCmp !== 0) return dCmp;
            const tCmp = (a.time || '').localeCompare(b.time || '');
            if (tCmp !== 0) return tCmp;
            return a.id - b.id;
          })
      : [];
    const profileBaseSalary =
      profileEmpTxs[profileEmpTxs.length - 1]?.agreedSalary ??
      empTransactions.find((t) => t.employeeName.trim() === (profileEmpName ?? '').trim())?.agreedSalary ??
      0;
    const profileAdv = profileEmpTxs.filter((t) => t.txType === 'سلفة على الراتب').reduce((a, b) => a + b.amount, 0);
    const profileDed = profileEmpTxs.filter((t) => t.txType === 'خصم على الموظف').reduce((a, b) => a + b.amount, 0);
    const profileBon = profileEmpTxs.filter((t) => t.txType === 'صرف مكافأة').reduce((a, b) => a + b.amount, 0);
    const profilePaid = profileEmpTxs.filter((t) => t.txType === 'صرف راتب' || t.txType === 'مصروف موظف').reduce((a, b) => a + b.amount, 0);
    const profileNet = profileBaseSalary + profileBon - profileAdv - profileDed - profilePaid;
    const profileStatus: 'دائن' | 'مدين' = profileNet >= 0 ? 'دائن' : 'مدين';

    return (
      <div className="p-3.5 space-y-2.5 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة المصروفات والموظفين الموحدة"
          icon={Wallet}
          rightContent={
            <>
              <button
                type="button"
                onClick={() => setShowExpensesReportModal(true)}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow border border-[#F2C94C]/60"
              >
                <FileText className="w-3.5 h-3.5 text-[#F2C94C]" />
                <span>تقرير المصروفات الشامل</span>
              </button>
              <button
                type="button"
                onClick={() => openFilteredLedgerA4(filteredLedger)}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>معاينة / طباعة A4</span>
              </button>
              <button
                type="button"
                onClick={() => {
                  setExpSearch('');
                  setExpFilterCat('الكل');
                  setExpFilterPayment('الكل');
                  setExpFromDate('');
                  setExpToDate('');
                  showToast('تم تحديث سجل المصروفات والبيانات');
                }}
                className="bg-white border border-[#632C91] text-[#632C91] text-xs font-bold px-3 py-1.5 rounded-lg flex items-center gap-1"
              >
                <RotateCcw className="w-3.5 h-3.5" />
                <span>تحديث</span>
              </button>
            </>
          }
        />

        {/* Top 8 Beautiful Category Action Buttons */}
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2 shadow-sm">
          <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-8 gap-1.5">
            {EXPENSE_CATEGORIES.map((cat) => {
              const meta = CATEGORY_META[cat];
              const IconComp = meta.icon;
              const isActive = expCat === cat;
              const catCount = unifiedRows.filter((r) => r.category === cat).length;
              return (
                <button
                  key={cat}
                  type="button"
                  onClick={() => {
                    if (!editingTx) setExpCat(cat);
                    else {
                      setEditingTx(null);
                      setExpCat(cat);
                    }
                  }}
                  className={`rounded-xl px-2.5 py-2 border text-right transition-all flex items-center justify-between gap-1.5 ${
                    isActive
                      ? 'bg-gradient-to-b from-[#7940AA] via-[#5E2A8C] to-[#461C6D] text-white border-[#F2C94C] shadow-md ring-1 ring-[#F2C94C]/50'
                      : 'bg-[#FAF7FE] text-[#461D6B] border-[#D5C8E6] hover:bg-[#EFEAF8]'
                  }`}
                >
                  <div className="flex items-center gap-1.5 min-w-0">
                    <div
                      className={`w-7 h-7 rounded-lg flex items-center justify-center shrink-0 ${
                        isActive ? 'bg-white/15 text-[#F2C94C]' : 'bg-[#EDE5F7] text-[#632C91]'
                      }`}
                    >
                      <IconComp className="w-4 h-4" />
                    </div>
                    <div className="truncate">
                      <div className="text-xs font-extrabold leading-tight">{meta.label}</div>
                      <div className={`text-[10px] font-mono-tabular ${isActive ? 'text-[#F2C94C]' : 'text-[#65577A]'}`}>
                        {formatNumEn(catCount)} سجل
                      </div>
                    </div>
                  </div>
                </button>
              );
            })}
          </div>
        </div>

        {/* Dynamic Entry Form Card (Adapts to Selected Expense Type) */}
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5 shadow-sm">
          <div className="bg-gradient-to-l from-[#451C68] via-[#5B2C83] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex flex-wrap items-center justify-between gap-2">
            <div className="flex items-center gap-2">
              <span className="w-2 h-2 rounded-full bg-[#F2C94C]" />
              <span>
                {editingTx
                  ? `تعديل السند المحدد — قسم «${expCat}»`
                  : expCat === 'رواتب'
                  ? 'قسم الموظفين والرواتب (صرف راتب / سلفة / خصم / مكافأة / مصروف موظف)'
                  : `تسجيل سند مصروف جديد — بند «${expCat}»`}
              </span>
            </div>
            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={() => {
                  setActiveExpenseCategory(expCat);
                  setCatFromDate(expFromDate);
                  setCatToDate(expToDate);
                }}
                className="bg-white/15 hover:bg-white/25 border border-[#F2C94C]/70 text-[#FFF8DB] px-2.5 py-0.5 rounded text-[11px] font-bold"
              >
                ملخص الأشهر لبند «{expCat}»
              </button>
            </div>
          </div>

          {expCat === 'رواتب' ? (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2 text-xs">
                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">اسم الموظف:</label>
                  <div className="flex gap-1">
                    <input
                      list="unified-emp-names-list"
                      value={empName}
                      onChange={(e) => {
                        const val = e.target.value;
                        setEmpName(val);
                        const found = empTransactions.find((t) => t.employeeName.trim() === val.trim());
                        if (found) setEmpAgreedSalary(String(found.agreedSalary));
                      }}
                      placeholder="اختر أو اكتب اسم الموظف..."
                      className="flex-1 border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs bg-white"
                    />
                    {cleanEmpName && empTransactions.some((t) => t.employeeName.trim() === cleanEmpName) && (
                      <button
                        type="button"
                        onClick={() => {
                          setProfileEmpName(cleanEmpName);
                          setProfileFromDate('');
                          setProfileToDate('');
                        }}
                        className="px-2 py-1 rounded-lg bg-[#EFEAF8] border border-[#632C91] text-[#461D6B] font-bold text-[11px] shrink-0"
                        title="فتح ملف وكشف حساب الموظف"
                      >
                        الملف
                      </button>
                    )}
                  </div>
                  <datalist id="unified-emp-names-list">
                    {knownNames.map((n) => (
                      <option key={n} value={n} />
                    ))}
                  </datalist>
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">نوع العملية:</label>
                  <select
                    value={empTxType}
                    onChange={(e) => setEmpTxType(e.target.value as EmpTxRecord['txType'])}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs bg-white font-bold"
                  >
                    <option value="صرف راتب">صرف راتب</option>
                    <option value="سلفة على الراتب">سلفة على الراتب</option>
                    <option value="خصم على الموظف">خصم على الموظف</option>
                    <option value="صرف مكافأة">صرف مكافأة</option>
                    <option value="مصروف موظف">مصروف موظف</option>
                  </select>
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الراتب المتفق عليه:</label>
                  <input
                    value={empAgreedSalary}
                    onChange={(e) => setEmpAgreedSalary(cleanNumericInput(e.target.value))}
                    placeholder="5000"
                    className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular font-bold bg-white"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">المبلغ:</label>
                  <input
                    value={expAmount}
                    onChange={(e) => setExpAmount(cleanNumericInput(e.target.value))}
                    placeholder="أدخل المبلغ..."
                    className="w-full border-2 border-[#632C91] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular font-extrabold bg-[#FAF7FE]"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الشهر:</label>
                  <input
                    type="month"
                    value={expMonth}
                    onChange={(e) => setExpMonth(toEnglishDigits(e.target.value))}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">التاريخ:</label>
                  <input
                    type="date"
                    value={expDate}
                    onChange={(e) => setExpDate(toEnglishDigits(e.target.value))}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الوقت:</label>
                  <input
                    value={expTime}
                    onChange={(e) => setExpTime(toEnglishDigits(e.target.value))}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">طريقة الدفع:</label>
                  <select
                    value={expPaymentMethod}
                    onChange={(e) => setExpPaymentMethod(e.target.value)}
                    disabled={empTxType === 'خصم على الموظف'}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs bg-white font-bold disabled:bg-[#F4F1F8]"
                  >
                    {PAYMENT_METHODS.map((m) => (
                      <option key={m} value={m}>
                        {m}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">البيان / الملاحظات:</label>
                <input
                  value={empNotes}
                  onChange={(e) => setEmpNotes(e.target.value)}
                  placeholder="تفاصيل الراتب أو سبب السلفة / الخصم / المكافأة..."
                  className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs bg-white"
                />
              </div>

              {/* Live Employee Financial Summary Strip */}
              <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2 text-center text-xs bg-[#FAF7FE] border border-[#C7B9DC] rounded-xl p-2">
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-1.5">
                  <div className="text-[10px] text-[#65577A] font-bold">الراتب المتفق عليه</div>
                  <div className="font-mono-tabular font-extrabold text-[#461D6B]">{fmtCur(baseSalary)}</div>
                </div>
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-1.5">
                  <div className="text-[10px] text-[#65577A] font-bold">إجمالي السلف</div>
                  <div className="font-mono-tabular font-extrabold text-[#632C91]">{fmtCur(liveAdvances)}</div>
                </div>
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-1.5">
                  <div className="text-[10px] text-[#65577A] font-bold">إجمالي الخصومات</div>
                  <div className="font-mono-tabular font-extrabold text-[#D63344]">{fmtCur(liveDeductions)}</div>
                </div>
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-1.5">
                  <div className="text-[10px] text-[#65577A] font-bold">إجمالي المكافآت</div>
                  <div className="font-mono-tabular font-extrabold text-[#1E8449]">{fmtCur(liveBonuses)}</div>
                </div>
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-1.5">
                  <div className="text-[10px] text-[#65577A] font-bold">المصروف / المسدد</div>
                  <div className="font-mono-tabular font-extrabold text-[#241438]">{fmtCur(livePaidAll)}</div>
                </div>
                <div
                  className={`rounded-lg p-1.5 border font-extrabold ${
                    liveStatus === 'دائن'
                      ? 'bg-[#D9F2DC] border-[#A5D9AC] text-[#145A28]'
                      : 'bg-[#FDECEC] border-[#F5B7BD] text-[#B41D2D]'
                  }`}
                >
                  <div className="text-[10px]">{liveStatus === 'دائن' ? 'الصافي المتبقي له (دائن)' : 'المتبقي عليه (مدين)'}</div>
                  <div className="font-mono-tabular font-black">
                    {fmtCur(Math.abs(liveNet))} ({liveStatus})
                  </div>
                </div>
              </div>
            </>
          ) : (
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2 text-xs">
              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">
                  {expCat === 'إيجار'
                    ? 'اسم المؤجر / العقار:'
                    : expCat === 'كهرباء' || expCat === 'ماء'
                    ? 'الجهة / الموفر:'
                    : 'اسم المستلم / الجهة:'}
                </label>
                <input
                  value={expRecipientName}
                  onChange={(e) => setExpRecipientName(e.target.value)}
                  placeholder={
                    expCat === 'إيجار'
                      ? 'مثال: مالك العقار / البرج...'
                      : expCat === 'كهرباء'
                      ? 'مثال: مؤسسة الكهرباء...'
                      : expCat === 'ماء'
                      ? 'مثال: مشروع المياه / صهريج...'
                      : 'اسم المستلم أو الجهة...'
                  }
                  className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs bg-white"
                />
              </div>

              {(expCat === 'كهرباء' || expCat === 'ماء' || expCat === 'إيجار') ? (
                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">
                    {expCat === 'إيجار' ? 'رقم العقد / السند (اختياري):' : 'رقم العداد / الاشتراك:'}
                  </label>
                  <input
                    value={expReferenceNo}
                    onChange={(e) => setExpReferenceNo(toEnglishDigits(e.target.value))}
                    placeholder={expCat === 'إيجار' ? 'رقم العقد أو المرجع...' : 'رقم العداد / المشترك...'}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>
              ) : (
                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">نوع المصروف / البند الفرعي:</label>
                  <input
                    value={expSubType}
                    onChange={(e) => setExpSubType(e.target.value)}
                    placeholder={`تفصيل فرعي لبند ${expCat}...`}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs bg-white"
                  />
                </div>
              )}

              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">المبلغ:</label>
                <input
                  value={expAmount}
                  onChange={(e) => setExpAmount(cleanNumericInput(e.target.value))}
                  placeholder="0.00"
                  className="w-full border-2 border-[#632C91] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular font-extrabold bg-[#FAF7FE]"
                />
              </div>

              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">طريقة الدفع:</label>
                <select
                  value={expPaymentMethod}
                  onChange={(e) => setExpPaymentMethod(e.target.value)}
                  className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs bg-white font-bold"
                >
                  {PAYMENT_METHODS.map((m) => (
                    <option key={m} value={m}>
                      {m}
                    </option>
                  ))}
                </select>
              </div>

              {(expCat === 'إيجار' || expCat === 'كهرباء' || expCat === 'ماء') && (
                <div>
                  <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الشهر:</label>
                  <input
                    type="month"
                    value={expMonth}
                    onChange={(e) => setExpMonth(toEnglishDigits(e.target.value))}
                    className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>
              )}

              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">التاريخ:</label>
                <input
                  type="date"
                  value={expDate}
                  onChange={(e) => setExpDate(toEnglishDigits(e.target.value))}
                  className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs font-mono-tabular bg-white"
                />
              </div>

              <div>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الوقت:</label>
                <input
                  value={expTime}
                  onChange={(e) => setExpTime(toEnglishDigits(e.target.value))}
                  className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs font-mono-tabular bg-white"
                />
              </div>

              <div className={expCat === 'إيجار' || expCat === 'كهرباء' || expCat === 'ماء' ? '' : 'sm:col-span-2'}>
                <label className="block text-[11px] font-bold text-[#461D6B] mb-1">البيان / الملاحظات:</label>
                <input
                  value={expDesc}
                  onChange={(e) => setExpDesc(e.target.value)}
                  placeholder={`تفاصيل سند ${expCat}...`}
                  className="w-full border border-[#C7B9DC] rounded-lg px-2.5 py-1.5 text-xs bg-white"
                />
              </div>
            </div>
          )}

          {/* Action Buttons Row */}
          <div className="flex flex-wrap items-center gap-2 pt-1 border-t border-[#EFEAF8]">
            <button
              type="button"
              onClick={() => handleSaveUnifiedExpense(false)}
              className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
            >
              <Save className="w-3.5 h-3.5" />
              <span>{editingTx ? 'حفظ التعديل' : 'حفظ'}</span>
            </button>
            <button
              type="button"
              onClick={() => handleSaveUnifiedExpense(true)}
              className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
            >
              <Printer className="w-3.5 h-3.5" />
              <span>{editingTx ? 'تعديل وطباعة السند' : 'حفظ وطباعة'}</span>
            </button>
            <button
              type="button"
              onClick={() => {
                resetExpenseForm(true);
                showToast('تم تصفير الحقول لإدخال عملية جديدة');
              }}
              className="bg-white border border-[#632C91] text-[#632C91] text-xs font-bold px-3.5 py-2 rounded-lg flex items-center gap-1.5"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>جديد / مسح</span>
            </button>
            {editingTx && (
              <button
                type="button"
                onClick={() => resetExpenseForm(true)}
                className="bg-[#FDECEC] border border-[#F5B7BD] text-[#B41D2D] text-xs font-bold px-3 py-2 rounded-lg"
              >
                إلغاء التعديل
              </button>
            )}
            <div className="mr-auto text-xs font-extrabold text-[#461D6B] bg-[#F3ECF9] border border-[#D5C8E6] rounded-lg px-3 py-1.5">
              إجمالي المنصرف الظاهر ({formatNumEn(filteredLedger.length)}):{' '}
              <span className="font-mono-tabular text-[#D63344]">{fmtCur(filteredExpensesTotal)}</span>
            </div>
          </div>
        </div>

        {/* Unified Bottom Operations Ledger Table */}
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex-1 flex flex-col gap-2 shadow-sm">
          {/* Search & Filters Toolbar */}
          <div className="flex flex-wrap items-center gap-2 text-xs pb-2 border-b border-[#EFEAF8]">
            <div className="relative flex-1 min-w-[180px]">
              <Search className="w-3.5 h-3.5 text-[#632C91] absolute right-2.5 top-2" />
              <input
                value={expSearch}
                onChange={(e) => setExpSearch(e.target.value)}
                placeholder="بحث برقم المعاملة، الموظف، المستلم، البيان..."
                className="w-full border border-[#C7B9DC] rounded-lg pr-8 pl-2.5 py-1.5 text-xs bg-white"
              />
            </div>

            <select
              value={expFilterCat}
              onChange={(e) => setExpFilterCat(e.target.value)}
              className="border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs bg-white font-bold"
            >
              <option value="الكل">كل التصنيفات</option>
              {EXPENSE_CATEGORIES.map((c) => (
                <option key={c} value={c}>
                  {c}
                </option>
              ))}
            </select>

            <select
              value={expFilterPayment}
              onChange={(e) => setExpFilterPayment(e.target.value)}
              className="border border-[#C7B9DC] rounded-lg px-2 py-1.5 text-xs bg-white font-bold"
            >
              <option value="الكل">كل طرق الدفع</option>
              {PAYMENT_METHODS.map((m) => (
                <option key={m} value={m}>
                  {m}
                </option>
              ))}
              <option value="خصم إداري">خصم إداري</option>
            </select>

            <div className="flex items-center gap-1">
              <span className="font-bold text-[#461D6B]">من:</span>
              <input
                type="date"
                value={expFromDate}
                onChange={(e) => setExpFromDate(toEnglishDigits(e.target.value))}
                className="border border-[#C7B9DC] rounded-lg px-2 py-1 font-mono-tabular bg-white"
              />
              <span className="font-bold text-[#461D6B]">إلى:</span>
              <input
                type="date"
                value={expToDate}
                onChange={(e) => setExpToDate(toEnglishDigits(e.target.value))}
                className="border border-[#C7B9DC] rounded-lg px-2 py-1 font-mono-tabular bg-white"
              />
            </div>

            {(expSearch || expFilterCat !== 'الكل' || expFilterPayment !== 'الكل' || expFromDate || expToDate) && (
              <button
                type="button"
                onClick={() => {
                  setExpSearch('');
                  setExpFilterCat('الكل');
                  setExpFilterPayment('الكل');
                  setExpFromDate('');
                  setExpToDate('');
                }}
                className="px-2.5 py-1.5 rounded-lg border border-[#632C91] text-[#632C91] font-bold"
              >
                عرض الكل
              </button>
            )}
          </div>

          <div className="overflow-x-auto flex-1">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-center">رقم المعاملة</th>
                  <th className="py-2 px-2 text-center">التاريخ</th>
                  <th className="py-2 px-2 text-center">النوع</th>
                  <th className="py-2 px-2 text-right">اسم الموظف / المستلم</th>
                  <th className="py-2 px-2 text-right">البيان</th>
                  <th className="py-2 px-2 text-center">المبلغ</th>
                  <th className="py-2 px-2 text-center">طريقة الدفع</th>
                  <th className="py-2 px-2 text-center">المستخدم</th>
                  <th className="py-2 px-2 text-center">الحالة</th>
                  <th className="py-2 px-2 text-center">الإجراءات</th>
                </tr>
              </thead>
              <tbody>
                {filteredLedger.length === 0 ? (
                  <tr>
                    <td colSpan={10} className="py-8 text-center text-[#65577A] font-bold">
                      لا توجد معاملات مطابقة لبحثك حالياً
                    </td>
                  </tr>
                ) : (
                  filteredLedger.map((row) => {
                    const isEmpRow = row.kind === 'emp' && row.recipientOrEmp && row.recipientOrEmp !== '-';
                    const isEditingThis =
                      editingTx && editingTx.kind === row.kind && editingTx.id === row.id;
                    return (
                      <tr
                        key={`${row.kind}-${row.id}-${row.txNo}`}
                        className={`border-b border-[#EFEAF8] ${
                          isEditingThis ? 'bg-[#EDE5F7] font-bold' : 'odd:bg-white even:bg-[#FAF7FE] hover:bg-[#F4EEFA]'
                        }`}
                      >
                        <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#632C91]">
                          {row.txNo}
                        </td>
                        <td className="py-2 px-2 text-center font-mono-tabular whitespace-nowrap">{row.date}</td>
                        <td className="py-2 px-2 text-center">
                          <span className="inline-block px-2 py-0.5 rounded-md bg-[#EFEAF8] text-[#461D6B] font-bold text-[11px]">
                            {row.subType && row.subType !== row.category ? `${row.category}: ${row.subType}` : row.category}
                          </span>
                        </td>
                        <td className="py-2 px-2 font-bold">
                          {isEmpRow ? (
                            <button
                              type="button"
                              onClick={() => {
                                setProfileEmpName(row.recipientOrEmp);
                                setProfileFromDate('');
                                setProfileToDate('');
                              }}
                              className="text-[#461D6B] underline decoration-[#F2C94C] decoration-2 hover:text-[#7339A3] font-extrabold text-right"
                              title="اضغط لفتح ملف وكشف حساب الموظف"
                            >
                              {row.recipientOrEmp}
                            </button>
                          ) : (
                            <span>{row.recipientOrEmp}</span>
                          )}
                        </td>
                        <td className="py-2 px-2 max-w-[230px] truncate" title={row.description}>
                          {row.description}
                        </td>
                        <td
                          className={`py-2 px-2 text-center font-mono-tabular font-extrabold ${
                            row.subType === 'خصم على الموظف' ? 'text-[#B45309]' : 'text-[#D63344]'
                          }`}
                        >
                          {formatNumEn(row.amount)}
                        </td>
                        <td className="py-2 px-2 text-center font-semibold">{row.paymentMethod}</td>
                        <td className="py-2 px-2 text-center">{row.user}</td>
                        <td className="py-2 px-2 text-center">
                          <span
                            className={`px-2 py-0.5 rounded text-[10.5px] font-bold ${
                              row.status === 'مخصوم'
                                ? 'bg-amber-100 text-amber-900'
                                : row.status === 'معدل'
                                ? 'bg-[#EDE5F7] text-[#461D6B]'
                                : 'bg-[#D9F2DC] text-[#145A28]'
                            }`}
                          >
                            {row.status}
                          </span>
                        </td>
                        <td className="py-2 px-2">
                          <div className="flex items-center justify-center gap-1">
                            <button
                              type="button"
                              onClick={() => setViewingLedgerRow(row)}
                              className="p-1 rounded bg-[#EFEAF8] text-[#461D6B] hover:bg-[#DDD0F0]"
                              title="عرض التفاصيل"
                            >
                              <Eye className="w-3.5 h-3.5" />
                            </button>
                            <button
                              type="button"
                              onClick={() => startEditRow(row)}
                              className="p-1 rounded bg-[#FEF3C7] text-[#92400E] hover:bg-[#FDE68A]"
                              title="تعديل"
                            >
                              <Edit3 className="w-3.5 h-3.5" />
                            </button>
                            <button
                              type="button"
                              onClick={() => openVoucherA4ForRow(row)}
                              className="p-1 rounded bg-[#D9F2DC] text-[#145A28] hover:bg-[#BCE7C2]"
                              title="طباعة سند صرف A4"
                            >
                              <Printer className="w-3.5 h-3.5" />
                            </button>
                            <button
                              type="button"
                              onClick={() =>
                                setPendingDeleteTx({
                                  kind: row.kind,
                                  id: row.id,
                                  label: `${row.txNo} — ${row.category} (${formatNumEn(row.amount)})`,
                                })
                              }
                              className="p-1 rounded bg-[#FDECEC] text-[#D63344] hover:bg-[#FBD5D5]"
                              title="حذف"
                            >
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        {/* View Transaction Details Modal */}
        {viewingLedgerRow && (
          <div className="fixed inset-0 z-50 bg-black/50 flex items-center justify-center p-4">
            <div className="bg-white rounded-xl border-2 border-[#632C91] max-w-lg w-full overflow-hidden shadow-2xl">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between">
                <span className="font-bold text-xs">تفاصيل المعاملة: {viewingLedgerRow.txNo}</span>
                <button
                  type="button"
                  onClick={() => setViewingLedgerRow(null)}
                  className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
                >
                  ✕
                </button>
              </div>
              <div className="p-4 space-y-2 text-xs">
                <div className="grid grid-cols-2 gap-2 bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg p-3">
                  <div>
                    <span className="text-[#65577A] font-bold">رقم المعاملة: </span>
                    <span className="font-mono-tabular font-extrabold text-[#461D6B]">{viewingLedgerRow.txNo}</span>
                  </div>
                  <div>
                    <span className="text-[#65577A] font-bold">التاريخ والوقت: </span>
                    <span className="font-mono-tabular font-bold">{viewingLedgerRow.date} {viewingLedgerRow.time}</span>
                  </div>
                  <div>
                    <span className="text-[#65577A] font-bold">النوع: </span>
                    <span className="font-bold">{viewingLedgerRow.category} ({viewingLedgerRow.subType})</span>
                  </div>
                  <div>
                    <span className="text-[#65577A] font-bold">الموظف / المستلم: </span>
                    <span className="font-extrabold text-[#461D6B]">{viewingLedgerRow.recipientOrEmp}</span>
                  </div>
                  <div>
                    <span className="text-[#65577A] font-bold">المبلغ: </span>
                    <span className="font-mono-tabular font-black text-[#D63344]">{fmtCur(viewingLedgerRow.amount)}</span>
                  </div>
                  <div>
                    <span className="text-[#65577A] font-bold">طريقة الدفع: </span>
                    <span className="font-bold">{viewingLedgerRow.paymentMethod}</span>
                  </div>
                  {viewingLedgerRow.billingMonth && (
                    <div>
                      <span className="text-[#65577A] font-bold">الشهر: </span>
                      <span className="font-mono-tabular font-bold">{viewingLedgerRow.billingMonth}</span>
                    </div>
                  )}
                  {viewingLedgerRow.referenceNo && (
                    <div>
                      <span className="text-[#65577A] font-bold">رقم العداد / المرجع: </span>
                      <span className="font-mono-tabular font-bold">{viewingLedgerRow.referenceNo}</span>
                    </div>
                  )}
                </div>
                <div className="bg-white border border-[#E5DCF2] rounded-lg p-2.5">
                  <div className="text-[11px] font-bold text-[#65577A] mb-0.5">البيان / الملاحظات:</div>
                  <div className="font-semibold text-[#241438]">{viewingLedgerRow.description}</div>
                </div>
                <div className="flex justify-end gap-2 pt-2">
                  <button
                    type="button"
                    onClick={() => {
                      const row = viewingLedgerRow;
                      setViewingLedgerRow(null);
                      openVoucherA4ForRow(row);
                    }}
                    className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white font-bold px-3.5 py-2 rounded-lg flex items-center gap-1"
                  >
                    <Printer className="w-3.5 h-3.5" />
                    <span>طباعة سند صرف</span>
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      const row = viewingLedgerRow;
                      setViewingLedgerRow(null);
                      startEditRow(row);
                    }}
                    className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white font-bold px-3.5 py-2 rounded-lg flex items-center gap-1"
                  >
                    <Edit3 className="w-3.5 h-3.5" />
                    <span>تعديل</span>
                  </button>
                  <button
                    type="button"
                    onClick={() => setViewingLedgerRow(null)}
                    className="bg-white border border-[#632C91] text-[#632C91] font-bold px-3.5 py-2 rounded-lg"
                  >
                    إغلاق
                  </button>
                </div>
              </div>
            </div>
          </div>
        )}

        {/* Delete Confirmation Modal */}
        {pendingDeleteTx && (
          <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
            <div className="bg-white rounded-xl border-2 border-[#D63344] max-w-sm w-full overflow-hidden shadow-2xl">
              <div className="bg-gradient-to-l from-[#B41D2D] to-[#E14656] text-white px-4 py-2.5 flex items-center justify-between">
                <span className="font-bold text-xs">تأكيد حذف المعاملة</span>
                <button
                  type="button"
                  onClick={() => setPendingDeleteTx(null)}
                  className="w-6 h-5 rounded bg-white/20 text-xs font-bold"
                >
                  ✕
                </button>
              </div>
              <div className="p-4 space-y-3 text-xs">
                <p className="font-bold text-[#241438]">
                  هل أنت متأكد من حذف المعاملة ({pendingDeleteTx.label})؟
                </p>
                <p className="text-[11px] text-[#65577A]">
                  سيتم تحديث إجماليات المصروفات وأرصدة الموظفين التراكمية تلقائياً بعد الحذف.
                </p>
                <div className="flex gap-2">
                  <button
                    type="button"
                    onClick={confirmDeleteRow}
                    className="flex-1 py-2 rounded-lg bg-[#D63344] text-white font-bold"
                  >
                    نعم، حذف
                  </button>
                  <button
                    type="button"
                    onClick={() => setPendingDeleteTx(null)}
                    className="flex-1 py-2 rounded-lg bg-white border border-[#C7B9DC] text-[#461D6B] font-bold"
                  >
                    إلغاء
                  </button>
                </div>
              </div>
            </div>
          </div>
        )}

        {/* Comprehensive Expenses Report Modal */}
        {showExpensesReportModal && (
          <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
            <div className="bg-[#FAF7FE] rounded-xl border-2 border-[#632C91] max-w-5xl w-full overflow-hidden shadow-2xl flex flex-col max-h-[90vh]">
              <div className="bg-gradient-to-l from-[#451C68] via-[#5B2C83] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between shrink-0">
                <div className="flex items-center gap-2">
                  <FileText className="w-4 h-4 text-[#F2C94C]" />
                  <h4 className="font-bold text-sm">تقرير المصروفات الشامل</h4>
                </div>
                <button
                  type="button"
                  onClick={() => setShowExpensesReportModal(false)}
                  className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
                >
                  ✕
                </button>
              </div>

              <div className="p-4 space-y-3 overflow-y-auto flex-1 text-xs">
                {/* Report Filters */}
                <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-2">
                  <div>
                    <label className="block text-[11px] font-bold text-[#461D6B] mb-1">من تاريخ:</label>
                    <input
                      type="date"
                      value={repFromDate}
                      onChange={(e) => setRepFromDate(toEnglishDigits(e.target.value))}
                      className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 font-mono-tabular"
                    />
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-[#461D6B] mb-1">إلى تاريخ:</label>
                    <input
                      type="date"
                      value={repToDate}
                      onChange={(e) => setRepToDate(toEnglishDigits(e.target.value))}
                      className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 font-mono-tabular"
                    />
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-[#461D6B] mb-1">نوع المصروف:</label>
                    <select
                      value={repCat}
                      onChange={(e) => setRepCat(e.target.value)}
                      className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 bg-white font-bold"
                    >
                      <option value="الكل">الكل</option>
                      {EXPENSE_CATEGORIES.map((c) => (
                        <option key={c} value={c}>
                          {c}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-[#461D6B] mb-1">الموظف / المستلم:</label>
                    <select
                      value={repPerson}
                      onChange={(e) => setRepPerson(e.target.value)}
                      className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 bg-white font-bold"
                    >
                      <option value="الكل">الكل</option>
                      {allPersonsInLedger.map((p) => (
                        <option key={p} value={p}>
                          {p}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-[#461D6B] mb-1">طريقة الدفع:</label>
                    <select
                      value={repPayment}
                      onChange={(e) => setRepPayment(e.target.value)}
                      className="w-full border border-[#C7B9DC] rounded-lg px-2 py-1.5 bg-white font-bold"
                    >
                      <option value="الكل">الكل</option>
                      {PAYMENT_METHODS.map((m) => (
                        <option key={m} value={m}>
                          {m}
                        </option>
                      ))}
                      <option value="خصم إداري">خصم إداري</option>
                    </select>
                  </div>
                </div>

                {/* Totals Cards */}
                <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2 text-center">
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#65577A] font-bold">إجمالي المصروفات</div>
                    <div className="text-sm font-black font-mono-tabular text-[#D63344] mt-0.5">{fmtCur(repTotalExpenses)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#65577A] font-bold">الرواتب</div>
                    <div className="text-sm font-black font-mono-tabular text-[#461D6B] mt-0.5">{fmtCur(repSalaries)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#65577A] font-bold">السلف</div>
                    <div className="text-sm font-black font-mono-tabular text-[#632C91] mt-0.5">{fmtCur(repAdvances)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#65577A] font-bold">الخصومات</div>
                    <div className="text-sm font-black font-mono-tabular text-[#B45309] mt-0.5">{fmtCur(repDeductions)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#65577A] font-bold">المكافآت</div>
                    <div className="text-sm font-black font-mono-tabular text-[#1E8449] mt-0.5">{fmtCur(repBonuses)}</div>
                  </div>
                  <div className="bg-[#F3ECF9] border border-[#632C91] rounded-xl p-2.5">
                    <div className="text-[11px] text-[#461D6B] font-bold">صافي المنصرف</div>
                    <div className="text-sm font-black font-mono-tabular text-[#461D6B] mt-0.5">{fmtCur(repTotalExpenses)}</div>
                  </div>
                </div>

                {/* Report Table */}
                <div className="bg-white border border-[#D5C8E6] rounded-xl overflow-auto max-h-[320px]">
                  <table className="w-full text-xs">
                    <thead className="bg-[#5B2C83] text-white font-bold">
                      <tr>
                        <th className="py-2 px-2 text-center">رقم المعاملة</th>
                        <th className="py-2 px-2 text-center">التاريخ</th>
                        <th className="py-2 px-2 text-center">النوع</th>
                        <th className="py-2 px-2 text-right">الموظف / المستلم</th>
                        <th className="py-2 px-2 text-right">البيان</th>
                        <th className="py-2 px-2 text-center">المبلغ</th>
                        <th className="py-2 px-2 text-center">طريقة الدفع</th>
                        <th className="py-2 px-2 text-center">المستخدم</th>
                      </tr>
                    </thead>
                    <tbody>
                      {reportRows.map((r) => (
                        <tr key={`${r.kind}-${r.id}`} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                          <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#632C91]">{r.txNo}</td>
                          <td className="py-2 px-2 text-center font-mono-tabular">{r.date}</td>
                          <td className="py-2 px-2 text-center font-bold">{r.subType || r.category}</td>
                          <td className="py-2 px-2 font-bold">{r.recipientOrEmp}</td>
                          <td className="py-2 px-2">{r.description}</td>
                          <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#D63344]">{formatNumEn(r.amount)}</td>
                          <td className="py-2 px-2 text-center">{r.paymentMethod}</td>
                          <td className="py-2 px-2 text-center">{r.user}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              <div className="px-4 py-3 bg-[#EFEAF8] border-t border-[#D5C8E6] flex justify-end gap-2 shrink-0">
                <button
                  type="button"
                  onClick={() => {
                    const pLabel =
                      repFromDate || repToDate
                        ? `الفترة الزمنية: من ${toEnglishDigits(repFromDate || 'البداية')} إلى ${toEnglishDigits(repToDate || 'الآن')}`
                        : 'الفترة الزمنية: جميع التواريخ المسجلة';
                    setShowExpensesReportModal(false);
                    openFilteredLedgerA4(reportRows, 'تقرير المصروفات الشامل', pLabel);
                  }}
                  className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>طباعة / تصدير PDF (A4)</span>
                </button>
                <button
                  type="button"
                  onClick={() => setShowExpensesReportModal(false)}
                  className="bg-white border border-[#632C91] text-[#632C91] font-bold text-xs px-4 py-2 rounded-lg"
                >
                  إغلاق
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Employee Profile & Account Statement Modal */}
        {profileEmpName && (
          <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
            <div className="bg-[#FAF7FE] rounded-xl border-2 border-[#632C91] max-w-4xl w-full overflow-hidden shadow-2xl flex flex-col max-h-[90vh]">
              <div className="bg-gradient-to-l from-[#451C68] via-[#5B2C83] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between shrink-0">
                <div className="flex items-center gap-2">
                  <Users className="w-4 h-4 text-[#F2C94C]" />
                  <h4 className="font-bold text-sm">ملف وكشف حساب الموظف: {profileEmpName}</h4>
                </div>
                <button
                  type="button"
                  onClick={() => setProfileEmpName(null)}
                  className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
                >
                  ✕
                </button>
              </div>

              <div className="p-4 space-y-3 overflow-y-auto flex-1 text-xs">
                <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex flex-wrap items-center justify-between gap-2">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-bold text-[#461D6B]">من تاريخ:</span>
                    <input
                      type="date"
                      value={profileFromDate}
                      onChange={(e) => setProfileFromDate(toEnglishDigits(e.target.value))}
                      className="border border-[#C7B9DC] rounded-lg px-2 py-1 font-mono-tabular"
                    />
                    <span className="font-bold text-[#461D6B]">إلى تاريخ:</span>
                    <input
                      type="date"
                      value={profileToDate}
                      onChange={(e) => setProfileToDate(toEnglishDigits(e.target.value))}
                      className="border border-[#C7B9DC] rounded-lg px-2 py-1 font-mono-tabular"
                    />
                    {(profileFromDate || profileToDate) && (
                      <button
                        type="button"
                        onClick={() => {
                          setProfileFromDate('');
                          setProfileToDate('');
                        }}
                        className="px-2.5 py-1 rounded-lg border border-[#632C91] text-[#632C91] font-bold"
                      >
                        عرض الكل
                      </button>
                    )}
                  </div>
                  <div className="font-bold text-[#461D6B]">عدد الحركات: {formatNumEn(profileEmpTxs.length)}</div>
                </div>

                {/* Employee Summary Cards */}
                <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-2 text-center">
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2">
                    <div className="text-[10.5px] text-[#65577A] font-bold">الراتب المتفق عليه</div>
                    <div className="text-sm font-black font-mono-tabular text-[#461D6B]">{fmtCur(profileBaseSalary)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2">
                    <div className="text-[10.5px] text-[#65577A] font-bold">إجمالي السلف</div>
                    <div className="text-sm font-black font-mono-tabular text-[#632C91]">{fmtCur(profileAdv)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2">
                    <div className="text-[10.5px] text-[#65577A] font-bold">إجمالي الخصومات</div>
                    <div className="text-sm font-black font-mono-tabular text-[#D63344]">{fmtCur(profileDed)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2">
                    <div className="text-[10.5px] text-[#65577A] font-bold">إجمالي المكافآت</div>
                    <div className="text-sm font-black font-mono-tabular text-[#1E8449]">{fmtCur(profileBon)}</div>
                  </div>
                  <div className="bg-white border border-[#D5C8E6] rounded-xl p-2">
                    <div className="text-[10.5px] text-[#65577A] font-bold">إجمالي المصروف</div>
                    <div className="text-sm font-black font-mono-tabular text-[#241438]">{fmtCur(profilePaid)}</div>
                  </div>
                  <div
                    className={`rounded-xl p-2 border ${
                      profileStatus === 'دائن'
                        ? 'bg-[#D9F2DC] border-[#A5D9AC] text-[#145A28]'
                        : 'bg-[#FDECEC] border-[#F5B7BD] text-[#B41D2D]'
                    }`}
                  >
                    <div className="text-[10.5px] font-bold">الصافي المتبقي ({profileStatus})</div>
                    <div className="text-sm font-black font-mono-tabular">{fmtCur(Math.abs(profileNet))}</div>
                  </div>
                </div>

                {/* Chronological Statement Table */}
                <div className="bg-white border border-[#D5C8E6] rounded-xl overflow-auto max-h-[300px]">
                  <table className="w-full text-xs">
                    <thead className="bg-[#5B2C83] text-white font-bold">
                      <tr>
                        <th className="py-2 px-1.5 text-center">التاريخ</th>
                        <th className="py-2 px-1.5 text-center">الشهر</th>
                        <th className="py-2 px-1.5 text-center">العملية</th>
                        <th className="py-2 px-1.5 text-center">الراتب</th>
                        <th className="py-2 px-1.5 text-center">السلفة</th>
                        <th className="py-2 px-1.5 text-center">خصم</th>
                        <th className="py-2 px-1.5 text-center">مكافأة</th>
                        <th className="py-2 px-1.5 text-center">المصروف</th>
                        <th className="py-2 px-1.5 text-center">المتبقي</th>
                        <th className="py-2 px-1.5 text-center">الحالة</th>
                      </tr>
                    </thead>
                    <tbody>
                      {profileEmpTxs.map((tx) => {
                        const isPaid = tx.txType === 'صرف راتب' || tx.txType === 'مصروف موظف';
                        return (
                          <tr key={tx.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                            <td className="py-2 px-1.5 text-center font-mono-tabular">{toEnglishDigits(tx.date)}</td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular">
                              {toEnglishDigits(tx.billingMonth || (toIsoDate(tx.date) || '').slice(0, 7))}
                            </td>
                            <td className="py-2 px-1.5 text-center font-bold">{tx.txType}</td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular">{formatNumEn(tx.agreedSalary)}</td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular text-[#632C91]">
                              {tx.txType === 'سلفة على الراتب' ? formatNumEn(tx.amount) : '0'}
                            </td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular text-[#D63344]">
                              {tx.txType === 'خصم على الموظف' ? formatNumEn(tx.amount) : '0'}
                            </td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular text-[#1E8449]">
                              {tx.txType === 'صرف مكافأة' ? formatNumEn(tx.amount) : '0'}
                            </td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular font-bold">
                              {isPaid ? formatNumEn(tx.amount) : '0'}
                            </td>
                            <td className="py-2 px-1.5 text-center font-mono-tabular font-bold">
                              {formatNumEn(Math.abs(tx.netBalance))}
                            </td>
                            <td
                              className={`py-2 px-1.5 text-center font-bold ${
                                tx.balanceStatus === 'دائن' ? 'text-[#1E8449]' : 'text-[#D63344]'
                              }`}
                            >
                              {tx.balanceStatus}
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              </div>

              <div className="px-4 py-3 bg-[#EFEAF8] border-t border-[#D5C8E6] flex justify-end gap-2 shrink-0">
                <button
                  type="button"
                  onClick={() => {
                    const empTargetName = profileEmpName;
                    const pLabel =
                      profileFromDate || profileToDate
                        ? `الفترة الزمنية: من ${toEnglishDigits(profileFromDate || 'البداية')} إلى ${toEnglishDigits(profileToDate || 'الآن')}`
                        : 'الفترة الزمنية: كل الحركات المسجلة';
                    setProfileEmpName(null);
                    setLargeDocPreview({
                      filePrefix: `AlSaeedPOS_EmployeeStatement_${empTargetName}`,
                      title: `كشف حساب الموظف: ${empTargetName}`,
                      periodLabel: pLabel,
                      meta: `عدد الحركات: ${formatNumEn(profileEmpTxs.length)}`,
                      infoRows: [
                        { label: 'اسم الموظف:', value: empTargetName, highlight: true },
                        { label: 'الراتب المتفق عليه:', value: fmtCur(profileBaseSalary), highlight: true },
                        { label: 'الصافي المتبقي:', value: `${fmtCur(Math.abs(profileNet))} (${profileStatus})`, highlight: true },
                      ],
                      columns: ['التاريخ', 'الشهر', 'العملية', 'الراتب', 'السلفة', 'خصم', 'مكافأة', 'المصروف', 'المتبقي', 'الحالة'],
                      rows: profileEmpTxs.map((tx) => [
                        toEnglishDigits(tx.date),
                        toEnglishDigits(tx.billingMonth || (toIsoDate(tx.date) || '').slice(0, 7)),
                        tx.txType,
                        fmtCur(tx.agreedSalary),
                        tx.txType === 'سلفة على الراتب' ? fmtCur(tx.amount) : '0',
                        tx.txType === 'خصم على الموظف' ? fmtCur(tx.amount) : '0',
                        tx.txType === 'صرف مكافأة' ? fmtCur(tx.amount) : '0',
                        tx.txType === 'صرف راتب' || tx.txType === 'مصروف موظف' ? fmtCur(tx.amount) : '0',
                        fmtCur(Math.abs(tx.netBalance)),
                        tx.balanceStatus,
                      ]),
                      summaryBoxes: [
                        { label: 'إجمالي السلف / الخصومات', value: `${fmtCur(profileAdv)} / ${fmtCur(profileDed)}`, tone: 'red' },
                        { label: 'المكافآت / المصروف', value: `${fmtCur(profileBon)} / ${fmtCur(profilePaid)}`, tone: 'purple' },
                        {
                          label: `الصافي المتبقي (${profileStatus})`,
                          value: fmtCur(Math.abs(profileNet)),
                          tone: profileStatus === 'دائن' ? 'green' : 'red',
                        },
                      ],
                      footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
                      showSignatures: true,
                    });
                  }}
                  className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>طباعة كشف حساب الموظف A4</span>
                </button>
                <button
                  type="button"
                  onClick={() => setProfileEmpName(null)}
                  className="bg-white border border-[#632C91] text-[#632C91] font-bold text-xs px-4 py-2 rounded-lg"
                >
                  إغلاق
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    );
  }

  if (activeNav === 'customers') {
    const selectedCust = customers.find((c) => c.id === selectedCustomerId) ?? customers[0] ?? null;
    const custInvoices = selectedCust
      ? savedInvoices.filter((inv) => {
          if (inv.customer.trim() !== selectedCust.name.trim()) return false;
          const iso = toIsoDate(inv.date);
          if (custFromDate && iso && iso < custFromDate) return false;
          if (custToDate && iso && iso > custToDate) return false;
          return true;
        })
      : [];

    const stmtTotal = custInvoices.reduce((a, b) => a + b.total, 0);
    const stmtPaid = custInvoices.reduce((a, b) => a + b.paid, 0);
    const stmtRemaining = custInvoices.reduce((a, b) => a + b.remaining, 0);

    const openCustomerStatementA4 = () => {
      if (!selectedCust) return showToast('اختر عميلاً لعرض كشف حسابه');
      const periodLabel =
        custFromDate || custToDate
          ? `الفترة الزمنية: من ${toEnglishDigits(custFromDate || 'البداية')} إلى ${toEnglishDigits(custToDate || 'الآن')}`
          : 'الفترة الزمنية: جميع التواريخ المسجلة';

      const rowsForPrint =
        custInvoices.length > 0
          ? custInvoices.map((inv, idx) => [
              formatNumEn(idx + 1),
              toEnglishDigits(inv.date),
              toEnglishDigits(inv.no),
              inv.method,
              fmtCur(inv.total),
              fmtCur(inv.paid),
              fmtCur(inv.remaining),
            ])
          : [['1', '-', 'الرصيد المسجل', 'آجل', fmtCur(selectedCust.total), fmtCur(Math.max(0, selectedCust.total - selectedCust.debt)), fmtCur(selectedCust.debt)]];

      setLargeDocPreview({
        filePrefix: `AlSaeedPOS_CustomerStatement_${selectedCust.name}`,
        title: `كشف حساب العميل: ${selectedCust.name}`,
        periodLabel,
        meta: `الجوال: ${toEnglishDigits(selectedCust.phone)} | العنوان: ${selectedCust.address}`,
        infoRows: [
          { label: 'اسم العميل:', value: selectedCust.name, highlight: true },
          { label: 'رقم الهاتف:', value: toEnglishDigits(selectedCust.phone) },
          { label: 'العنوان:', value: selectedCust.address },
          { label: 'فترة الكشف:', value: periodLabel },
        ],
        columns: ['م', 'التاريخ', 'رقم الفاتورة', 'طريقة الدفع', 'الإجمالي', 'المدفوع', 'المتبقي (آجل)'],
        rows: rowsForPrint,
        summaryBoxes: [
          { label: 'إجمالي الفواتير', value: fmtCur(custInvoices.length > 0 ? stmtTotal : selectedCust.total), tone: 'purple' },
          { label: 'إجمالي المدفوع', value: fmtCur(custInvoices.length > 0 ? stmtPaid : Math.max(0, selectedCust.total - selectedCust.debt)), tone: 'green' },
          { label: 'المديونية المتبقية (آجل)', value: fmtCur(custInvoices.length > 0 ? stmtRemaining : selectedCust.debt), tone: 'red' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة العملاء وكشوفات الحساب الآجل"
          icon={UserCheck}
          rightContent={
            selectedCust ? (
              <button
                type="button"
                onClick={openCustomerStatementA4}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة كشف حساب ({selectedCust.name})</span>
              </button>
            ) : undefined
          }
        />

        <div className="grid grid-cols-1 xl:grid-cols-[1.2fr_1.35fr] gap-3 flex-1">
          {/* Right: Customers List + Add Form */}
          <div className="space-y-2.5 flex flex-col">
            <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex-1">
              <div className="text-[11px] font-bold text-[#632C91] mb-1.5">اضغط على اسم أي عميل لعرض وطباعة كشف حسابه بالتاريخ:</div>
              <table className="w-full text-xs">
                <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                  <tr>
                    <th className="py-2 px-2 text-center">م</th>
                    <th className="py-2 px-2 text-right">اسم العميل</th>
                    <th className="py-2 px-2 text-center">الجوال</th>
                    <th className="py-2 px-2 text-center">الفواتير</th>
                    <th className="py-2 px-2 text-center">المديونية (آجل)</th>
                  </tr>
                </thead>
                <tbody>
                  {customers.map((c) => {
                    const isSel = selectedCust?.id === c.id;
                    return (
                      <tr
                        key={c.id}
                        onClick={() => setSelectedCustomerId(c.id)}
                        className={`cursor-pointer border-b border-[#EFEAF8] ${
                          isSel ? 'bg-[#EDE5F7] font-bold' : 'odd:bg-white even:bg-[#FAF7FE] hover:bg-[#F5F0FB]'
                        }`}
                      >
                        <td className="py-2 px-2 text-center font-mono-tabular">{c.id}</td>
                        <td className="py-2 px-2 font-bold text-[#461D6B] underline decoration-[#C7B9DC]">{c.name}</td>
                        <td className="py-2 px-2 text-center font-mono-tabular">{c.phone}</td>
                        <td className="py-2 px-2 text-center font-mono-tabular">{c.invoices}</td>
                        <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#D63344]">{c.debt}</td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-1.5 rounded-lg">إضافة عميل جديد</div>
              <div className="grid grid-cols-3 gap-2">
                <input value={custName} onChange={(e) => setCustName(e.target.value)} placeholder="اسم العميل" className="border border-[#C7B9DC] rounded px-2 py-1.5 text-xs" />
                <input value={custPhone} onChange={(e) => setCustPhone(e.target.value)} placeholder="رقم الجوال" className="border border-[#C7B9DC] rounded px-2 py-1.5 text-xs font-mono-tabular" />
                <input value={custAddress} onChange={(e) => setCustAddress(e.target.value)} placeholder="العنوان" className="border border-[#C7B9DC] rounded px-2 py-1.5 text-xs" />
              </div>
              <button
                type="button"
                onClick={() => {
                  if (!custName.trim()) return showToast('أدخل اسم العميل أولاً');
                  onAddCustomer({ name: custName, phone: custPhone, address: custAddress });
                  setCustName('');
                  setCustPhone('');
                  setCustAddress('');
                  showToast('تم حفظ بيانات العميل بنجاح');
                }}
                className="w-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2 rounded-lg shadow"
              >
                حفظ العميل
              </button>
            </div>
          </div>

          {/* Left: Selected Customer Account Statement with Date Filter & Print */}
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 flex flex-col justify-between gap-2.5">
            <div className="space-y-2.5">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex items-center justify-between">
                <span>كشف حساب العميل: {selectedCust ? selectedCust.name : '-'}</span>
                {selectedCust && (
                  <button
                    type="button"
                    onClick={openCustomerStatementA4}
                    className="bg-[#27A05B] text-white px-2.5 py-1 rounded text-[11px] font-bold flex items-center gap-1"
                  >
                    <Printer className="w-3 h-3" />
                    <span>طباعة الكشف</span>
                  </button>
                )}
              </div>

              <div className="flex flex-wrap items-center gap-2 text-xs bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg p-2">
                <span className="font-bold text-[#461D6B]">من تاريخ:</span>
                <input type="date" value={custFromDate} onChange={(e) => setCustFromDate(e.target.value)} className="border border-[#C7B9DC] rounded px-2 py-1 font-mono-tabular bg-white" />
                <span className="font-bold text-[#461D6B]">إلى تاريخ:</span>
                <input type="date" value={custToDate} onChange={(e) => setCustToDate(e.target.value)} className="border border-[#C7B9DC] rounded px-2 py-1 font-mono-tabular bg-white" />
                {(custFromDate || custToDate) && (
                  <button
                    type="button"
                    onClick={() => {
                      setCustFromDate('');
                      setCustToDate('');
                    }}
                    className="px-2 py-1 rounded border border-[#632C91] text-[#632C91] font-bold"
                  >
                    عرض الكل
                  </button>
                )}
              </div>

              <table className="w-full text-xs">
                <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                  <tr>
                    <th className="py-2 px-1.5 text-center">التاريخ</th>
                    <th className="py-2 px-1.5 text-center">رقم الفاتورة</th>
                    <th className="py-2 px-1.5 text-center">الدفع</th>
                    <th className="py-2 px-1.5 text-center">الإجمالي</th>
                    <th className="py-2 px-1.5 text-center">المدفوع</th>
                    <th className="py-2 px-1.5 text-center">المتبقي</th>
                  </tr>
                </thead>
                <tbody>
                  {custInvoices.length === 0 ? (
                    <tr>
                      <td colSpan={6} className="py-6 text-center text-[#65577A]">
                        لا توجد فواتير مسجلة لهذا العميل في الفترة المحددة — المديونية المسجلة: {selectedCust?.debt ?? 0}
                      </td>
                    </tr>
                  ) : (
                    custInvoices.map((inv) => (
                      <tr key={inv.no} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                        <td className="py-1.5 px-1.5 text-center font-mono-tabular">{inv.date}</td>
                        <td className="py-1.5 px-1.5 text-center font-mono-tabular font-bold text-[#632C91]">{inv.no}</td>
                        <td className={`py-1.5 px-1.5 text-center font-bold ${inv.method === 'آجل' ? 'text-[#B45309]' : ''}`}>{inv.method}</td>
                        <td className="py-1.5 px-1.5 text-center font-mono-tabular font-bold">{inv.total}</td>
                        <td className="py-1.5 px-1.5 text-center font-mono-tabular text-[#1E8449]">{inv.paid}</td>
                        <td className="py-1.5 px-1.5 text-center font-mono-tabular font-bold text-[#D63344]">{inv.remaining}</td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {selectedCust && (
              <div className="grid grid-cols-3 gap-2 text-xs pt-2 border-t border-[#EFEAF8]">
                <div className="bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg p-2 text-center">
                  <div className="text-[10px] text-[#65577A] font-bold">إجمالي الفواتير</div>
                  <div className="font-mono-tabular font-extrabold text-[#461D6B]">{custInvoices.length > 0 ? stmtTotal : selectedCust.total}</div>
                </div>
                <div className="bg-[#EBF9F1] border border-[#B9E6C9] rounded-lg p-2 text-center">
                  <div className="text-[10px] text-[#145A28] font-bold">المدفوع</div>
                  <div className="font-mono-tabular font-extrabold text-[#145A28]">{custInvoices.length > 0 ? stmtPaid : Math.max(0, selectedCust.total - selectedCust.debt)}</div>
                </div>
                <div className="bg-[#FDECEC] border border-[#F5B7BD] rounded-lg p-2 text-center">
                  <div className="text-[10px] text-[#B41D2D] font-bold">المتبقي (آجل)</div>
                  <div className="font-mono-tabular font-extrabold text-[#B41D2D]">{custInvoices.length > 0 ? stmtRemaining : selectedCust.debt}</div>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'suppliers') {
    const openSuppliersA4 = () => {
      if (suppliers.length === 0) return showToast('لا يوجد موردون للطباعة');
      setLargeDocPreview({
        filePrefix: 'AlSaeedPOS_Suppliers',
        title: 'كشف الموردين والأرصدة',
        periodLabel: `تاريخ الكشف: ${formatDateDMY(new Date())}`,
        meta: `عدد الموردين: ${formatNumEn(suppliers.length)}`,
        columns: ['م', 'اسم المورد', 'الهاتف', 'العنوان', 'الرصيد'],
        rows: suppliers.map((s) => [formatNumEn(s.id), s.name, toEnglishDigits(s.phone), s.address, fmtCur(s.balance)]),
        summaryBoxes: [
          { label: 'عدد الموردين', value: formatNumEn(suppliers.length), tone: 'purple' },
          { label: 'إجمالي الأرصدة', value: fmtCur(suppliers.reduce((a, b) => a + b.balance, 0)), tone: 'red' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة الموردين"
          icon={Truck}
          rightContent={
            <button
              type="button"
              onClick={openSuppliersA4}
              className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
            >
              <Printer className="w-3.5 h-3.5" />
              <span>طباعة كشف الموردين</span>
            </button>
          }
        />
        <div className="grid grid-cols-1 xl:grid-cols-[1.5fr_1fr] gap-3 flex-1">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5">
            <table className="w-full text-xs">
              <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                <tr>
                  <th className="py-2 px-2 text-center">م</th>
                  <th className="py-2 px-2 text-right">اسم المورد</th>
                  <th className="py-2 px-2 text-center">الهاتف</th>
                  <th className="py-2 px-2 text-center">العنوان</th>
                  <th className="py-2 px-2 text-center">الرصيد</th>
                </tr>
              </thead>
              <tbody>
                {suppliers.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="py-8 text-center text-[#65577A] font-bold">لا يوجد موردون مضافون حالياً</td>
                  </tr>
                ) : (
                  suppliers.map((s) => (
                    <tr key={s.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                      <td className="py-2 px-2 text-center font-mono-tabular">{s.id}</td>
                      <td className="py-2 px-2 font-bold">{s.name}</td>
                      <td className="py-2 px-2 text-center font-mono-tabular">{s.phone}</td>
                      <td className="py-2 px-2 text-center">{s.address}</td>
                      <td className="py-2 px-2 text-center font-mono-tabular font-bold">{s.balance}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">إضافة مورد جديد</div>
            <input value={supName} onChange={(e) => setSupName(e.target.value)} placeholder="اسم المورد" className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs" />
            <input value={supPhone} onChange={(e) => setSupPhone(e.target.value)} placeholder="رقم الهاتف" className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular" />
            <input value={supAddress} onChange={(e) => setSupAddress(e.target.value)} placeholder="العنوان" className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs" />
            <button
              type="button"
              onClick={() => {
                if (!supName.trim()) return showToast('أدخل اسم المورد أولاً');
                const nextId = suppliers.length > 0 ? Math.max(...suppliers.map((s) => s.id)) + 1 : 1;
                setSuppliers((prev) => [
                  ...prev,
                  { id: nextId, name: supName.trim(), phone: supPhone.trim() || '770000000', address: supAddress.trim() || 'صنعاء', balance: 0 },
                ]);
                setSupName('');
                setSupPhone('');
                setSupAddress('');
                showToast('تم حفظ بيانات المورد بنجاح');
              }}
              className="w-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2.5 rounded-lg shadow"
            >
              حفظ المورد
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (activeNav === 'shifts') {
    const activeShift = shiftsList[0] ?? {
      id: 0,
      cashier: currentUser.display,
      start: '-',
      end: 'لا توجد وردية مفتوحة',
      invoices: 0,
      sales: 0,
      cash: 0,
      transfer: 0,
      expenses: 0,
      expected: 0,
      status: 'مغلقة' as const,
    };
    const openShiftA4 = () => {
      if (shiftsList.length === 0) return showToast('لا توجد ورديات مسجلة للطباعة');
      setLargeDocPreview({
        filePrefix: `AlSaeedPOS_Shift_${activeShift.cashier}`,
        title: 'تقرير وردية الكاشير',
        periodLabel: `الفترة: من ${toEnglishDigits(activeShift.start)} إلى ${toEnglishDigits(activeShift.end)}`,
        meta: `الكاشير: ${activeShift.cashier} | الحالة: ${activeShift.status}`,
        infoRows: [
          { label: 'اسم الكاشير:', value: activeShift.cashier, highlight: true },
          { label: 'وقت البداية:', value: toEnglishDigits(activeShift.start) },
          { label: 'وقت الإغلاق:', value: toEnglishDigits(activeShift.end) },
          { label: 'عدد الفواتير:', value: formatNumEn(activeShift.invoices) },
          { label: 'إجمالي المبيعات:', value: fmtCur(activeShift.sales), highlight: true },
          { label: 'النقدي / التحويل:', value: fmtCur(`${formatNumEn(activeShift.cash)} / ${formatNumEn(activeShift.transfer)}`) },
          { label: 'المصروفات:', value: fmtCur(activeShift.expenses) },
          { label: 'الرصيد المتوقع:', value: fmtCur(activeShift.expected), highlight: true },
        ],
        columns: ['الكاشير', 'البداية', 'الفواتير', 'المبيعات', 'المتوقع', 'الحالة'],
        rows: shiftsList.map((s) => [
          s.cashier,
          toEnglishDigits(s.start),
          formatNumEn(s.invoices),
          formatNumEn(s.sales),
          formatNumEn(s.expected),
          s.status,
        ]),
        summaryBoxes: [
          { label: 'عدد الفواتير', value: formatNumEn(activeShift.invoices), tone: 'purple' },
          { label: 'إجمالي المبيعات', value: fmtCur(activeShift.sales), tone: 'purple' },
          { label: 'الرصيد المتوقع', value: fmtCur(activeShift.expected), tone: 'green' },
        ],
        footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
        showSignatures: true,
      });
    };

    const nowStamp = () => formatDateTimeDMY(new Date());

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title="إدارة الورديات"
          icon={Clock}
          rightContent={
            <>
              <button
                type="button"
                onClick={() => {
                  const nextOpen = !shiftOpen;
                  setShiftOpen(nextOpen);
                  if (shiftsList.length === 0) {
                    const invSum = savedInvoices.reduce((a, b) => a + b.total, 0);
                    const cashSum = savedInvoices.filter((i) => i.method === 'نقدي').reduce((a, b) => a + b.total, 0);
                    const bankSum = savedInvoices.filter((i) => i.method !== 'نقدي' && i.method !== 'آجل').reduce((a, b) => a + b.total, 0);
                    const expSum = expenses.reduce((a, b) => a + b.amount, 0);
                    setShiftsList([
                      {
                        id: 1,
                        cashier: currentUser.display,
                        start: nowStamp(),
                        end: 'مفتوحة حاليًا',
                        invoices: savedInvoices.length,
                        sales: invSum,
                        cash: cashSum,
                        transfer: bankSum,
                        expenses: expSum,
                        expected: Math.max(0, cashSum - expSum),
                        status: 'مفتوحة',
                      },
                    ]);
                    setShiftOpen(true);
                    showToast('تم فتح وردية جديدة بنجاح');
                    return;
                  }
                  setShiftsList((prev) =>
                    prev.map((s, idx) =>
                      idx === 0
                        ? { ...s, status: nextOpen ? 'مفتوحة' : 'مغلقة', end: nextOpen ? 'مفتوحة حاليًا' : nowStamp() }
                        : s
                    )
                  );
                  showToast(nextOpen ? 'تم فتح الوردية بنجاح' : 'تم إغلاق الوردية وتسجيل الجرد النهائي');
                }}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg"
              >
                {shiftsList.length > 0 && shiftOpen ? 'إغلاق الوردية' : 'فتح وردية جديدة'}
              </button>
              <button
                type="button"
                onClick={openShiftA4}
                className="bg-white border border-[#632C91] text-[#632C91] text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة التقرير</span>
              </button>
            </>
          }
        />
        <div className="grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-6 gap-2">
          {[
            { l: 'اسم الكاشير', v: activeShift.cashier },
            { l: 'وقت البداية', v: activeShift.start },
            { l: 'عدد الفواتير', v: String(activeShift.invoices) },
            { l: 'إجمالي المبيعات', v: activeShift.sales.toLocaleString('en-US') },
            { l: 'النقدي / التحويل', v: `${activeShift.cash.toLocaleString('en-US')} / ${activeShift.transfer.toLocaleString('en-US')}` },
            { l: 'الرصيد المتوقع', v: activeShift.expected.toLocaleString('en-US') },
          ].map((k) => (
            <div key={k.l} className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 text-center shadow-sm">
              <div className="text-[11px] font-semibold text-[#65577A]">{k.l}</div>
              <div className="font-mono-tabular text-sm font-extrabold text-[#461D6B] mt-0.5">{k.v}</div>
            </div>
          ))}
        </div>
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 flex-1">
          <table className="w-full text-xs">
            <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
              <tr>
                <th className="py-2 px-2 text-right">الكاشير</th>
                <th className="py-2 px-2 text-center">وقت البداية</th>
                <th className="py-2 px-2 text-center">الفواتير</th>
                <th className="py-2 px-2 text-center">المبيعات</th>
                <th className="py-2 px-2 text-center">المتوقع</th>
                <th className="py-2 px-2 text-center">الحالة</th>
              </tr>
            </thead>
            <tbody>
              {shiftsList.length === 0 ? (
                <tr>
                  <td colSpan={6} className="py-8 text-center text-[#65577A] font-bold">لا توجد ورديات مسجلة حالياً — اضغط «فتح وردية جديدة» للبدء</td>
                </tr>
              ) : (
                shiftsList.map((s) => (
                  <tr key={s.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                    <td className="py-2 px-2 font-bold">{s.cashier}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular">{s.start}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular">{s.invoices}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular font-bold">{s.sales.toLocaleString('en-US')}</td>
                    <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#1E8449]">{s.expected.toLocaleString('en-US')}</td>
                    <td className={`py-2 px-2 text-center font-bold ${s.status === 'مفتوحة' ? 'text-[#1E8449]' : 'text-[#65577A]'}`}>{s.status}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    );
  }

  if (activeNav === 'users') {
    const handleAddUserSubmit = () => {
      if (
        onAddUser({
          username: newUsername,
          display: newDisplay,
          role: newUserRole,
          password: newUserPass,
          confirmPassword: newUserConfirm,
        })
      ) {
        setNewUsername(String(nextUserId + 1));
        setNewDisplay('');
        setNewUserRole('كاشير');
        setNewUserPass('');
        setNewUserConfirm('');
      }
    };

    const handleOwnPassSubmit = () => {
      if (onChangePassword(currentPassInput, newPassInput, confirmPassInput)) {
        setCurrentPassInput('');
        setNewPassInput('');
        setConfirmPassInput('');
      }
    };

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title={isAdmin ? 'إدارة المستخدمين والصلاحيات' : 'تعديل كلمة المرور الخاصة بحسابك'}
          icon={Users}
          rightContent={
            isAdmin ? (
              <button
                type="button"
                onClick={() => {
                  setNewUsername(String(nextUserId));
                  setNewDisplay('');
                  setNewUserPass('');
                  setNewUserConfirm('');
                  newUserInputRef.current?.focus();
                  showToast(`جاهز لإضافة المستخدم رقم ${nextUserId}`);
                }}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-3.5 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>إضافة مستخدم جديد</span>
              </button>
            ) : undefined
          }
        />

        {isAdmin ? (
          <div className="grid grid-cols-1 xl:grid-cols-[1.45fr_1fr] gap-3 flex-1">
            <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 overflow-auto">
              <table className="w-full text-xs">
                <thead className="bg-[#E3D8F3] text-[#461D6B] font-bold">
                  <tr>
                    <th className="py-2 px-2 text-center">رقم المستخدم</th>
                    <th className="py-2 px-2 text-right">اسم الدخول</th>
                    <th className="py-2 px-2 text-right">الاسم الكامل</th>
                    <th className="py-2 px-2 text-center">الدور</th>
                    <th className="py-2 px-2 text-center">الحالة</th>
                    <th className="py-2 px-2 text-center">إجراء</th>
                  </tr>
                </thead>
                <tbody>
                  {usersList.map((u) => (
                    <tr key={u.id} className="border-b border-[#EFEAF8] odd:bg-white even:bg-[#FAF7FE]">
                      <td className="py-2 px-2 text-center font-mono-tabular font-extrabold text-[#461D6B]">{u.id}</td>
                      <td className="py-2 px-2 font-mono-tabular font-bold text-[#632C91]">{u.username}</td>
                      <td className="py-2 px-2 font-bold">{u.display}</td>
                      <td className="py-2 px-2 text-center">{u.role}</td>
                      <td className={`py-2 px-2 text-center font-bold ${u.active ? 'text-[#1E8449]' : 'text-[#D63344]'}`}>
                        {u.active ? 'فعال' : 'معطل'}
                      </td>
                      <td className="py-2 px-2 text-center">
                        <button
                          type="button"
                          onClick={() => onToggleUserActive(u.id)}
                          className="px-2.5 py-1 rounded bg-white border border-[#632C91] text-[#632C91] text-[11px] font-bold"
                        >
                          تفعيل / تعطيل
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div
              onKeyDown={(e) => {
                if (e.key === 'Enter') handleAddUserSubmit();
              }}
              className="bg-white border border-[#D5C8E6] rounded-xl p-3 space-y-2.5"
            >
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex items-center justify-between">
                <span>إضافة مستخدم جديد</span>
                <span className="font-mono-tabular text-[#F2C94C]">رقم المستخدم: {nextUserId}</span>
              </div>

              <div>
                <label className="block text-[11px] font-bold mb-1">رقم / اسم المستخدم للدخول (مثال: {nextUserId} أو cashier{nextUserId}):</label>
                <input
                  ref={newUserInputRef}
                  type="text"
                  name="pos_new_operator_id"
                  autoComplete="off"
                  data-lpignore="true"
                  value={newUsername}
                  onChange={(e) => setNewUsername(e.target.value)}
                  placeholder={`مثال: ${nextUserId}`}
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular"
                />
              </div>

              <div>
                <label className="block text-[11px] font-bold mb-1">الاسم الكامل (يمكن الدخول به أيضاً):</label>
                <input
                  type="text"
                  name="pos_new_operator_name"
                  autoComplete="off"
                  data-lpignore="true"
                  value={newDisplay}
                  onChange={(e) => setNewDisplay(e.target.value)}
                  placeholder="أدخل الاسم الكامل للمستخدم"
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs"
                />
              </div>

              <div>
                <label className="block text-[11px] font-bold mb-1">الصلاحية:</label>
                <select
                  value={newUserRole}
                  onChange={(e) => setNewUserRole(e.target.value === 'مدير النظام' ? 'مدير النظام' : 'كاشير')}
                  className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs bg-white"
                >
                  <option value="كاشير">كاشير (تغيير كلمة مروره فقط)</option>
                  <option value="مدير النظام">مدير النظام (صلاحيات كاملة)</option>
                </select>
              </div>

              <div className="grid grid-cols-2 gap-2">
                <div>
                  <label className="block text-[11px] font-bold mb-1">كلمة المرور:</label>
                  <input
                    type="text"
                    name="pos_new_pin_1"
                    autoComplete="off"
                    data-lpignore="true"
                    value={newUserPass}
                    onChange={(e) => setNewUserPass(e.target.value)}
                    placeholder="****"
                    className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular masked-secret-input"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-bold mb-1">تأكيد كلمة المرور:</label>
                  <input
                    type="text"
                    name="pos_new_pin_2"
                    autoComplete="off"
                    data-lpignore="true"
                    value={newUserConfirm}
                    onChange={(e) => setNewUserConfirm(e.target.value)}
                    placeholder="****"
                    className="w-full border border-[#C7B9DC] rounded px-2.5 py-1.5 text-xs font-mono-tabular masked-secret-input"
                  />
                </div>
              </div>

              <button
                type="button"
                onClick={handleAddUserSubmit}
                className="w-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-2.5 rounded-lg flex items-center justify-center gap-1.5 shadow cursor-pointer"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>إضافة وحفظ المستخدم</span>
              </button>
            </div>
          </div>
        ) : (
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-4 flex-1">
            <div
              onKeyDown={(e) => {
                if (e.key === 'Enter') handleOwnPassSubmit();
              }}
              className="max-w-md space-y-3"
            >
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
                تعديل كلمة المرور الخاصة بحسابك ({currentUser.display})
              </div>
              <div className="text-[11px] font-bold text-[#632C91] bg-[#FAF7FE] border border-[#D5C8E6] rounded-lg px-3 py-2">
                رقم المستخدم: <span className="font-mono-tabular">{currentUser.id}</span> · اسم الدخول:{' '}
                <span className="font-mono-tabular">{currentUser.username}</span> · الصلاحية: {currentUser.role}
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">كلمة المرور الحالية:</label>
                <input
                  type="text"
                  name="pos_own_pin_cur"
                  autoComplete="off"
                  data-lpignore="true"
                  value={currentPassInput}
                  onChange={(e) => setCurrentPassInput(e.target.value)}
                  placeholder="أدخل كلمة المرور الحالية"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">كلمة المرور الجديدة:</label>
                <input
                  type="text"
                  name="pos_own_pin_new"
                  autoComplete="off"
                  data-lpignore="true"
                  value={newPassInput}
                  onChange={(e) => setNewPassInput(e.target.value)}
                  placeholder="4 أحرف أو أرقام على الأقل"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">تأكيد كلمة المرور الجديدة:</label>
                <input
                  type="text"
                  name="pos_own_pin_conf"
                  autoComplete="off"
                  data-lpignore="true"
                  value={confirmPassInput}
                  onChange={(e) => setConfirmPassInput(e.target.value)}
                  placeholder="أعد كتابة كلمة المرور الجديدة"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <button
                type="button"
                onClick={handleOwnPassSubmit}
                className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center justify-center gap-1.5 shadow cursor-pointer"
              >
                <Lock className="w-3.5 h-3.5" />
                <span>تحديث كلمة المرور</span>
              </button>
            </div>
          </div>
        )}
      </div>
    );
  }

  if (activeNav === 'settings') {
    const handlePdfBackupExport = () => {
      try {
        const fileName = downloadSystemBackupPdf({
          restaurantName: settings.restaurantName,
          subtitle: settings.subtitle,
          address: settings.address,
          phone: settings.phone,
          currency: settings.currency,
          products: products.map((p) => ({
            code: p.code,
            name: p.name,
            category: p.category,
            price: p.price,
            stock: p.stock,
          })),
          invoices: savedInvoices.map((inv) => ({
            no: inv.no,
            date: inv.date,
            customer: inv.customer,
            cashier: inv.cashier,
            total: inv.total,
            method: inv.method,
          })),
          expenses: expenses.map((ex) => ({
            date: ex.date,
            cat: ex.cat,
            amount: ex.amount,
            desc: ex.desc,
          })),
        });
        showToast(`تم حفظ النسخة الاحتياطية في ملف PDF: ${fileName}`);
      } catch {
        showToast('تعذر إنشاء ملف PDF للنسخة الاحتياطية');
      }
    };

    const handleSubmitPassword = () => {
      if (isAdmin) {
        const ok = onUpdateAdminAccount({
          username: adminUsernameInput,
          display: adminDisplayInput,
          currentPass: currentPassInput,
          newPass: newPassInput,
          confirmPass: confirmPassInput,
        });
        if (ok) {
          setCurrentPassInput('');
          setNewPassInput('');
          setConfirmPassInput('');
        }
        return;
      }
      const ok = onChangePassword(currentPassInput, newPassInput, confirmPassInput);
      if (ok) {
        setCurrentPassInput('');
        setNewPassInput('');
        setConfirmPassInput('');
      }
    };

    const toggleCashierPerm = (permKey: string) => {
      setDraftCashierPerms((prev) =>
        prev.includes(permKey) ? prev.filter((k) => k !== permKey) : [...prev, permKey]
      );
    };

    const effectiveSettingsTab = isAdmin ? settingsTab : 'password';

    return (
      <div className="p-3.5 space-y-3 flex-1 flex flex-col">
        <ScreenBanner
          title={isAdmin ? 'إعدادات النظام والنسخ الاحتياطي' : 'تغيير كلمة المرور'}
          icon={Settings}
          rightContent={
            isAdmin ? (
              <button
                type="button"
                onClick={() => showToast('جميع التعديلات تُحفظ وتُطبق تلقائيًا على كامل النظام')}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-4 py-1.5 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Save className="w-3.5 h-3.5" />
                <span>حفظ وتطبيق تلقائي</span>
              </button>
            ) : undefined
          }
        />

        <div className="flex flex-wrap gap-2">
          {(isAdmin
            ? [
                { k: 'info' as const, l: 'معلومات المطعم' },
                { k: 'print' as const, l: 'إعدادات الفواتير والطباعة' },
                { k: 'backup' as const, l: 'النسخ الاحتياطي (PDF)' },
                { k: 'password' as const, l: 'مدير النظام وصلاحيات الكاشير' },
              ]
            : [{ k: 'password' as const, l: 'تغيير كلمة المرور الخاصة بي' }]
          ).map((t) => (
            <button
              key={t.k}
              type="button"
              onClick={() => setSettingsTab(t.k)}
              className={`px-4 py-2 rounded-lg text-xs font-bold border ${
                effectiveSettingsTab === t.k ? 'bg-[#632C91] text-white border-[#632C91]' : 'bg-white text-[#632C91] border-[#D5C8E6]'
              }`}
            >
              {t.l}
            </button>
          ))}
        </div>

        <div className="bg-white border border-[#D5C8E6] rounded-xl p-4 flex-1">
          {effectiveSettingsTab === 'info' ? (
            <div className="grid grid-cols-1 md:grid-cols-[1.3fr_1fr] gap-4">
              <div className="space-y-3">
                <div>
                  <label className="block text-xs font-bold mb-1">اسم المطعم:</label>
                  <input
                    value={settings.restaurantName}
                    onChange={(e) => onUpdateSettings({ restaurantName: e.target.value })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold mb-1">العنوان الفرعي (يظهر في الهيدر والدخول):</label>
                  <input
                    value={settings.subtitle}
                    onChange={(e) => onUpdateSettings({ subtitle: e.target.value })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                  />
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  <div>
                    <label className="block text-xs font-bold mb-1">العنوان:</label>
                    <input
                      value={settings.address}
                      onChange={(e) => onUpdateSettings({ address: e.target.value })}
                      className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-bold mb-1">رقم الهاتف:</label>
                    <input
                      value={settings.phone}
                      onChange={(e) => onUpdateSettings({ phone: e.target.value })}
                      className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular"
                    />
                  </div>
                </div>
                <div className="text-[11px] font-semibold text-[#1E8449] bg-[#EBF9F1] border border-[#B9E6C9] rounded-lg px-3 py-2">
                  ✓ أي تغيير في البيانات أو الصور ينعكس تلقائيًا على الشاشات والفواتير
                </div>
              </div>

              <div className="flex flex-col justify-between gap-3 border border-[#D5C8E6] rounded-xl p-3 bg-[#FAF7FE]">
                <input
                  ref={logoInputRef}
                  type="file"
                  accept="image/*"
                  className="hidden"
                  onChange={(e) => {
                    handleImagePick(e.target.files?.[0], 'logoUrl');
                    e.target.value = '';
                  }}
                />
                <input
                  ref={heroInputRef}
                  type="file"
                  accept="image/*"
                  className="hidden"
                  onChange={(e) => {
                    handleImagePick(e.target.files?.[0], 'heroUrl');
                    e.target.value = '';
                  }}
                />

                <div className="flex items-center gap-3">
                  <img
                    src={settings.logoUrl}
                    alt="الشعار"
                    className="w-16 h-16 rounded-full border-2 border-[#632C91] object-cover bg-white shrink-0"
                    referrerPolicy="no-referrer"
                  />
                  <div className="flex-1 space-y-1.5">
                    <div className="text-xs font-bold text-[#461D6B]">شعار المطعم:</div>
                    <div className="flex gap-1.5">
                      <button
                        type="button"
                        onClick={() => logoInputRef.current?.click()}
                        className="flex-1 bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-1.5 px-3 rounded-lg flex items-center justify-center gap-1.5 shadow-sm"
                      >
                        <ImageIcon className="w-3.5 h-3.5" />
                        <span>تغيير الشعار</span>
                      </button>
                      {settings.logoUrl !== DEFAULT_LOGO_IMG && (
                        <button
                          type="button"
                          onClick={() => {
                            void removeMediaFromDb('logoUrl');
                            onUpdateSettings({ logoUrl: DEFAULT_LOGO_IMG });
                            showToast('تمت استعادة الشعار الافتراضي');
                          }}
                          className="px-2 py-1.5 rounded-lg bg-white border border-[#C7B9DC] text-[#632C91]"
                          title="استعادة الافتراضي"
                        >
                          <RotateCcw className="w-3.5 h-3.5" />
                        </button>
                      )}
                    </div>
                  </div>
                </div>

                <div className="space-y-1.5">
                  <img
                    src={settings.heroUrl}
                    alt="صورة الخلفية"
                    className="w-full h-24 rounded-lg object-cover border border-[#D5C8E6]"
                    referrerPolicy="no-referrer"
                  />
                  <div className="flex gap-1.5">
                    <button
                      type="button"
                      onClick={() => heroInputRef.current?.click()}
                      className="flex-1 bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold py-1.5 px-3 rounded-lg flex items-center justify-center gap-1.5 shadow-sm"
                    >
                      <ImageIcon className="w-3.5 h-3.5" />
                      <span>تغيير صورة الخلفية</span>
                    </button>
                    {settings.heroUrl !== DEFAULT_HERO_IMG && (
                      <button
                        type="button"
                        onClick={() => {
                          void removeMediaFromDb('heroUrl');
                          onUpdateSettings({ heroUrl: DEFAULT_HERO_IMG });
                          showToast('تمت استعادة صورة الخلفية الافتراضية');
                        }}
                        className="px-2 py-1.5 rounded-lg bg-white border border-[#C7B9DC] text-[#632C91]"
                        title="استعادة الافتراضي"
                      >
                        <RotateCcw className="w-3.5 h-3.5" />
                      </button>
                    )}
                  </div>
                </div>
              </div>
            </div>
          ) : effectiveSettingsTab === 'print' ? (
            <div className="max-w-2xl space-y-3.5">
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
                بيانات الفاتورة والضريبة والطابعة الحرارية (تطبيق فوري وتلقائي)
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-[1.6fr_1fr] gap-3">
                <div>
                  <label className="block text-xs font-bold mb-1">رسالة أسفل الفاتورة (تذييل الفاتورة):</label>
                  <input
                    value={settings.receiptFooter}
                    onChange={(e) => onUpdateSettings({ receiptFooter: e.target.value })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold mb-1">رمز العملة:</label>
                  <input
                    value={settings.currency}
                    onChange={(e) => onUpdateSettings({ currency: e.target.value })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div className="border border-[#E5DCF2] rounded-lg p-2.5 bg-[#FAF7FE] space-y-1.5">
                  <label className="inline-flex items-center gap-2 text-xs font-bold cursor-pointer">
                    <input
                      type="checkbox"
                      checked={settings.taxEnabled}
                      onChange={(e) => onUpdateSettings({ taxEnabled: e.target.checked })}
                    />
                    <span>تفعيل الضريبة % في الفواتير</span>
                  </label>
                  <input
                    type="number"
                    min={0}
                    max={100}
                    value={settings.taxRate}
                    onChange={(e) => onUpdateSettings({ taxRate: Math.max(0, Number(e.target.value) || 0) })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>

                <div className="border border-[#E5DCF2] rounded-lg p-2.5 bg-[#FAF7FE] space-y-1.5">
                  <label className="inline-flex items-center gap-2 text-xs font-bold cursor-pointer">
                    <input
                      type="checkbox"
                      checked={settings.deliveryFeeEnabled}
                      onChange={(e) => onUpdateSettings({ deliveryFeeEnabled: e.target.checked })}
                    />
                    <span>تفعيل رسوم التوصيل الافتراضية</span>
                  </label>
                  <input
                    type="number"
                    min={0}
                    value={settings.defaultDeliveryFee}
                    onChange={(e) => onUpdateSettings({ defaultDeliveryFee: Math.max(0, Number(e.target.value) || 0) })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-1.5 text-xs font-mono-tabular bg-white"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-[1.5fr_1fr] gap-3">
                <div>
                  <label className="block text-xs font-bold mb-1">اسم الطابعة الحرارية الافتراضية:</label>
                  <input
                    value={settings.printerName}
                    onChange={(e) => onUpdateSettings({ printerName: e.target.value })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold mb-1">حجم ورق الفاتورة:</label>
                  <select
                    value={settings.paperWidth}
                    onChange={(e) => onUpdateSettings({ paperWidth: e.target.value === '58mm' ? '58mm' : '80mm' })}
                    className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs bg-white font-mono-tabular"
                  >
                    <option value="80mm">80mm</option>
                    <option value="58mm">58mm</option>
                  </select>
                </div>
              </div>

              <div className="border border-[#D5C8E6] rounded-xl p-3 bg-[#FAF7FE] space-y-2">
                <div className="text-xs font-extrabold text-[#461D6B]">
                  إدارة الطابعة واكتشاف الطابعات (USB / شبكة / طابعة النظام الافتراضية):
                </div>
                {printerScanStatus && (
                  <div className="text-[11px] font-bold text-[#1E8449] bg-white border border-[#C7B9DC] rounded-lg px-2.5 py-1.5">
                    {printerScanStatus}
                  </div>
                )}
                <div className="flex flex-wrap gap-2">
                  <button
                    type="button"
                    onClick={() => {
                      const canPrint = typeof window !== 'undefined' && typeof window.print === 'function';
                      if (!canPrint) {
                        setPrinterScanStatus('لم يتم العثور على طابعة. يرجى توصيل الطابعة أو اختيار طابعة من الإعدادات.');
                        showToast('لم يتم العثور على طابعة. يرجى توصيل الطابعة أو اختيار طابعة من الإعدادات.');
                        return;
                      }
                      const activeName = settings.printerName.trim() || 'الطابعة الافتراضية للنظام';
                      setPrinterScanStatus(`النظام جاهز للطباعة — الطابعة المحددة: ${activeName} (في نسخة سطح المكتب WPF يتم اكتشاف كافة طابعات Windows تلقائياً)`);
                      showToast(`تم فحص الطابعة: ${activeName}`);
                    }}
                    className="px-3 py-1.5 rounded-lg bg-white border border-[#632C91] text-[#632C91] text-xs font-bold hover:bg-[#F3ECF9]"
                  >
                    البحث عن الطابعات
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      const chosen = settings.printerName.trim() || 'POS-80 Thermal Printer';
                      onUpdateSettings({ printerName: chosen });
                      setPrinterScanStatus(`تم تعيين «${chosen}» كطابعة افتراضية وحفظها بنجاح.`);
                      showToast(`تم تعيين «${chosen}» كطابعة افتراضية`);
                    }}
                    className="px-3 py-1.5 rounded-lg bg-white border border-[#632C91] text-[#632C91] text-xs font-bold hover:bg-[#F3ECF9]"
                  >
                    تحديد كطابعة افتراضية
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      const now = new Date();
                      const res = printDualThermalReceipt(
                        {
                          no: '000000-TEST',
                          date: formatDateDMY(now),
                          time: formatTime24(now),
                          customer: 'عميل اختبار الطباعة',
                          cashier: currentUser.display,
                          orderType: 'محلي',
                          items: [
                            { code: '101', name: 'وجبة اختبار رقم 1', qty: 1, price: 1500, discount: 0 },
                            { code: '102', name: 'مشروب اختبار رقم 2', qty: 2, price: 500, discount: 0 },
                          ],
                          subTotal: 2500,
                          discount: 0,
                          tax: 0,
                          deliveryFee: 0,
                          total: 2500,
                          paid: 3000,
                          change: 500,
                          remaining: 0,
                          method: 'نقدي',
                        },
                        settings
                      );
                      setPrinterScanStatus(res.message);
                      showToast(res.message);
                    }}
                    className="px-3 py-1.5 rounded-lg bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold shadow"
                  >
                    طباعة فاتورة تجريبية
                  </button>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
                <label className="inline-flex items-center gap-2 text-xs font-bold cursor-pointer">
                  <input
                    type="checkbox"
                    checked={settings.autoPrintOnSave}
                    onChange={(e) => onUpdateSettings({ autoPrintOnSave: e.target.checked })}
                  />
                  <span>طباعة تلقائية عند الضغط على حفظ الفاتورة</span>
                </label>

                <button
                  type="button"
                  onClick={onOpenReceipt}
                  className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>معاينة الفاتورة الحالية</span>
                </button>
              </div>
            </div>
          ) : effectiveSettingsTab === 'backup' ? (
            <div className="max-w-xl space-y-3">
              <input
                ref={backupFileInputRef}
                type="file"
                accept=".json"
                className="hidden"
                onChange={(e) => {
                  const f = e.target.files?.[0];
                  if (f) onImportOfflineBackup(f);
                  e.target.value = '';
                }}
              />
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
                النسخ الاحتياطي للنظام والبدء ببيانات جديدة (يعمل بدون إنترنت 100%)
              </div>
              <p className="text-xs text-[#65577A]">
                احفظ نسخة احتياطية كاملة تشمل بيانات المطعم وقائمة الأصناف والمخزون وسجل الفواتير والمصروفات في ملف PDF أو ملف نسخ محلي، أو قم بمسح كل البيانات المضافة مسبقاً للبدء بإدخال بيانات جديدة.
              </p>
              <button
                type="button"
                onClick={handlePdfBackupExport}
                className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center justify-center gap-2 shadow"
              >
                <Download className="w-4 h-4" />
                <span>حفظ نسخة احتياطية في ملف PDF</span>
              </button>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                <button
                  type="button"
                  onClick={onExportOfflineBackup}
                  className="py-2.5 rounded-lg bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white text-xs font-bold shadow"
                >
                  نسخ احتياطي للبيانات المحلية
                </button>
                <button
                  type="button"
                  onClick={() => backupFileInputRef.current?.click()}
                  className="py-2.5 rounded-lg bg-white border border-[#632C91] text-[#632C91] text-xs font-bold shadow-sm hover:bg-[#FAF7FE]"
                >
                  استعادة نسخة احتياطية سابقة
                </button>
              </div>

              <div className="border border-[#F5B7BD] bg-[#FDECEC] rounded-xl p-3 space-y-2">
                <div className="flex items-center justify-between gap-2">
                  <div>
                    <div className="text-xs font-extrabold text-[#B41D2D]">بدء العمل ببيانات جديدة</div>
                    <p className="text-[11px] text-[#7A1822]">
                      يمسح كل الأصناف، التصنيفات، الفواتير، المشتريات، المصروفات، العملاء، الموردين والمخزون المضافة مسبقاً مع بقاء حسابات الدخول وإعدادات المطعم.
                    </p>
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => setShowClearConfirm(true)}
                  className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#E14656] to-[#B82534] text-white text-xs font-bold flex items-center justify-center gap-2 shadow"
                >
                  <Trash2 className="w-4 h-4" />
                  <span>مسح كل البيانات المضافة مسبقاً</span>
                </button>
              </div>
            </div>
          ) : isAdmin ? (
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
              {/* Admin Name, Username & Password Card */}
              <div
                onKeyDown={(e) => {
                  if (e.key === 'Enter') handleSubmitPassword();
                }}
                className="border border-[#D5C8E6] rounded-xl p-3.5 bg-[#FAF7FE] space-y-3"
              >
                <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
                  تعديل اسم وكلمة سر مدير النظام
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  <div>
                    <label className="block text-xs font-bold mb-1">اسم الدخول لمدير النظام:</label>
                    <input
                      type="text"
                      name="pos_adm_username"
                      autoComplete="off"
                      value={adminUsernameInput}
                      onChange={(e) => setAdminUsernameInput(e.target.value)}
                      placeholder="admin"
                      className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular bg-white"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-bold mb-1">اسم مدير النظام الكامل:</label>
                    <input
                      type="text"
                      name="pos_adm_display"
                      autoComplete="off"
                      value={adminDisplayInput}
                      onChange={(e) => setAdminDisplayInput(e.target.value)}
                      placeholder="مدير النظام"
                      className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs bg-white"
                    />
                  </div>
                </div>
                <div className="border-t border-[#E5DCF2] pt-2.5 space-y-2.5">
                  <div className="text-[11px] font-bold text-[#65577A]">
                    لتعديل كلمة المرور فقط أضفها أدناه (أو اتركها فارغة لتعديل الاسم فقط):
                  </div>
                  <div>
                    <label className="block text-xs font-bold mb-1">كلمة المرور الحالية لمدير النظام:</label>
                    <input
                      type="text"
                      name="pos_adm_pin_cur"
                      autoComplete="off"
                      data-lpignore="true"
                      value={currentPassInput}
                      onChange={(e) => setCurrentPassInput(e.target.value)}
                      placeholder="أدخل كلمة المرور الحالية"
                      className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input bg-white"
                    />
                  </div>
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                    <div>
                      <label className="block text-xs font-bold mb-1">كلمة المرور الجديدة:</label>
                      <input
                        type="text"
                        name="pos_adm_pin_new"
                        autoComplete="off"
                        data-lpignore="true"
                        value={newPassInput}
                        onChange={(e) => setNewPassInput(e.target.value)}
                        placeholder="4 أحرف أو أرقام على الأقل"
                        className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-bold mb-1">تأكيد كلمة المرور الجديدة:</label>
                      <input
                        type="text"
                        name="pos_adm_pin_conf"
                        autoComplete="off"
                        data-lpignore="true"
                        value={confirmPassInput}
                        onChange={(e) => setConfirmPassInput(e.target.value)}
                        placeholder="أعد كتابة كلمة المرور"
                        className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input bg-white"
                      />
                    </div>
                  </div>
                </div>
                <button
                  type="button"
                  onClick={handleSubmitPassword}
                  className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center justify-center gap-1.5 shadow cursor-pointer"
                >
                  <Save className="w-3.5 h-3.5" />
                  <span>حفظ بيانات مدير النظام</span>
                </button>
              </div>

              {/* Cashier Permissions Card */}
              <div className="border border-[#D5C8E6] rounded-xl p-3.5 bg-[#FAF7FE] flex flex-col justify-between gap-3">
                <div className="space-y-2.5">
                  <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg flex items-center justify-between">
                    <span>صلاحيات الكاشير (الشاشات المسموح بها)</span>
                    <span className="font-mono-tabular text-[#F2C94C]">{draftCashierPerms.length} / {CASHIER_PERMISSION_OPTIONS.length}</span>
                  </div>
                  <div className="flex flex-wrap items-center justify-between gap-2 text-[11px]">
                    <span className="font-bold text-[#65577A]">حدد الشاشات التي تظهر للكاشير في القائمة الجانبية:</span>
                    <div className="flex gap-1.5">
                      <button
                        type="button"
                        onClick={() => setDraftCashierPerms(CASHIER_PERMISSION_OPTIONS.map((o) => o.key))}
                        className="px-2.5 py-1 rounded bg-white border border-[#C7B9DC] text-[#461D6B] font-bold hover:bg-[#EFEAF8]"
                      >
                        تحديد الكل
                      </button>
                      <button
                        type="button"
                        onClick={() => setDraftCashierPerms(DEFAULT_CASHIER_PERMISSIONS)}
                        className="px-2.5 py-1 rounded bg-white border border-[#C7B9DC] text-[#461D6B] font-bold hover:bg-[#EFEAF8]"
                      >
                        الافتراضي
                      </button>
                    </div>
                  </div>
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 max-h-[245px] overflow-y-auto pl-0.5">
                    {CASHIER_PERMISSION_OPTIONS.map((opt) => {
                      const checked = draftCashierPerms.includes(opt.key);
                      return (
                        <label
                          key={opt.key}
                          className={`flex items-center gap-2 px-2.5 py-1.5 rounded-lg border text-xs font-bold cursor-pointer transition-colors ${
                            checked
                              ? 'bg-[#EFEAF8] border-[#632C91] text-[#361554]'
                              : 'bg-white border-[#D5C8E6] text-[#65577A] hover:bg-[#F8F5FC]'
                          }`}
                        >
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={() => toggleCashierPerm(opt.key)}
                            className="accent-[#632C91]"
                          />
                          <span className="truncate">{opt.label}</span>
                        </label>
                      );
                    })}
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => onSaveCashierPermissions(draftCashierPerms)}
                  className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center justify-center gap-1.5 shadow cursor-pointer"
                >
                  <Save className="w-3.5 h-3.5" />
                  <span>حفظ الصلاحيات</span>
                </button>
              </div>
            </div>
          ) : (
            <div
              onKeyDown={(e) => {
                if (e.key === 'Enter') handleSubmitPassword();
              }}
              className="max-w-md space-y-3"
            >
              <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white font-bold text-xs px-3 py-2 rounded-lg">
                تغيير كلمة المرور للحساب الحالي
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">كلمة المرور الحالية:</label>
                <input
                  type="text"
                  name="pos_adm_pin_cur"
                  autoComplete="off"
                  data-lpignore="true"
                  value={currentPassInput}
                  onChange={(e) => setCurrentPassInput(e.target.value)}
                  placeholder="أدخل كلمة المرور الحالية"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">كلمة المرور الجديدة:</label>
                <input
                  type="text"
                  name="pos_adm_pin_new"
                  autoComplete="off"
                  data-lpignore="true"
                  value={newPassInput}
                  onChange={(e) => setNewPassInput(e.target.value)}
                  placeholder="4 أحرف أو أرقام على الأقل"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <div>
                <label className="block text-xs font-bold mb-1">تأكيد كلمة المرور الجديدة:</label>
                <input
                  type="text"
                  name="pos_adm_pin_conf"
                  autoComplete="off"
                  data-lpignore="true"
                  value={confirmPassInput}
                  onChange={(e) => setConfirmPassInput(e.target.value)}
                  placeholder="أعد كتابة كلمة المرور الجديدة"
                  className="w-full border border-[#C7B9DC] rounded-lg px-3 py-2 text-xs font-mono-tabular masked-secret-input"
                />
              </div>
              <button
                type="button"
                onClick={handleSubmitPassword}
                className="w-full py-2.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center justify-center gap-1.5 shadow cursor-pointer"
              >
                <Lock className="w-3.5 h-3.5" />
                <span>تحديث كلمة المرور</span>
              </button>
            </div>
          )}
        </div>
      </div>
    );
  }

  // Reports screen (computed live from persisted records)
  const totalSalesAll = savedInvoices.reduce((a, b) => a + b.total, 0);
  const totalExpAll = expenses.reduce((a, b) => a + b.amount, 0);
  const totalPurAll = purchases.reduce((a, b) => a + b.total, 0);
  const cashSumAll = savedInvoices.filter((i) => i.method === 'نقدي').reduce((a, b) => a + b.total, 0);
  const transferSumAll = savedInvoices.filter((i) => i.method === 'تحويل').reduce((a, b) => a + b.total, 0);
  const bankSumAll = savedInvoices.filter((i) => i.method === 'بنك / شبكة').reduce((a, b) => a + b.total, 0);
  const creditSumAll = savedInvoices.filter((i) => i.method === 'آجل').reduce((a, b) => a + b.total, 0);

  const itemTotalsMap = new Map<string, number>();
  savedInvoices.forEach((inv) => {
    inv.items.forEach((it) => {
      itemTotalsMap.set(it.name, (itemTotalsMap.get(it.name) ?? 0) + it.qty);
    });
  });
  const topItemsList = Array.from(itemTotalsMap.entries())
    .sort((a, b) => b[1] - a[1])
    .slice(0, 5);
  const maxTopItem = Math.max(1, ...topItemsList.map((x) => x[1]));

  const expByCatMap = new Map<string, number>();
  expenses.forEach((ex) => expByCatMap.set(ex.cat, (expByCatMap.get(ex.cat) ?? 0) + ex.amount));
  const expBarsRaw = Array.from(expByCatMap.entries()).slice(0, 5);
  const maxExpBar = Math.max(1, ...expBarsRaw.map((x) => x[1]));

  const maxPayBar = Math.max(1, cashSumAll, transferSumAll, bankSumAll, creditSumAll);
  const maxProfitBar = Math.max(1, totalSalesAll, totalPurAll, totalExpAll, Math.max(0, totalSalesAll - totalExpAll));
  const maxStockBar = Math.max(1, ...products.slice(0, 5).map((p) => p.stock));

  const dynamicReportsMenu = [
    {
      key: 'daily',
      label: 'تقرير المبيعات اليومية',
      bars: [
        { l: 'نقدي', v: cashSumAll, p: Math.max(4, Math.round((cashSumAll / Math.max(1, totalSalesAll)) * 90)) },
        { l: 'تحويل / شبكة', v: transferSumAll + bankSumAll, p: Math.max(4, Math.round(((transferSumAll + bankSumAll) / Math.max(1, totalSalesAll)) * 90)) },
        { l: 'آجل', v: creditSumAll, p: Math.max(4, Math.round((creditSumAll / Math.max(1, totalSalesAll)) * 90)) },
      ],
      summary: `إجمالي المبيعات: ${totalSalesAll.toLocaleString('en-US')} | عدد الفواتير: ${savedInvoices.length} | صافي الدخل: ${(totalSalesAll - totalExpAll).toLocaleString('en-US')}`,
    },
    {
      key: 'monthly',
      label: 'تقرير المبيعات الشهرية',
      bars: savedInvoices.slice(0, 5).map((inv) => ({
        l: inv.no,
        v: inv.total,
        p: Math.max(6, Math.round((inv.total / Math.max(1, ...savedInvoices.map((x) => x.total))) * 92)),
      })),
      summary: `إجمالي المبيعات المسجلة: ${totalSalesAll.toLocaleString('en-US')} | عدد الفواتير: ${savedInvoices.length}`,
    },
    {
      key: 'top',
      label: 'تقرير الأصناف الأكثر مبيعاً',
      bars: topItemsList.map(([l, v]) => ({ l, v, p: Math.max(6, Math.round((v / maxTopItem) * 92)) })),
      summary: topItemsList.length > 0 ? `الأكثر طلباً: ${topItemsList[0][0]} (${topItemsList[0][1]})` : 'لا توجد مبيعات أصناف مسجلة بعد',
    },
    {
      key: 'expenses',
      label: 'تقرير المصروفات',
      bars: expBarsRaw.map(([l, v]) => ({ l, v, p: Math.max(6, Math.round((v / maxExpBar) * 92)) })),
      summary: `إجمالي المصروفات: ${totalExpAll.toLocaleString('en-US')}`,
    },
    {
      key: 'profits',
      label: 'تقرير الأرباح',
      bars: [
        { l: 'المبيعات', v: totalSalesAll, p: Math.max(4, Math.round((totalSalesAll / maxProfitBar) * 92)) },
        { l: 'المشتريات', v: totalPurAll, p: Math.max(4, Math.round((totalPurAll / maxProfitBar) * 92)) },
        { l: 'المصروفات', v: totalExpAll, p: Math.max(4, Math.round((totalExpAll / maxProfitBar) * 92)) },
        { l: 'الصافي', v: Math.max(0, totalSalesAll - totalExpAll - totalPurAll), p: Math.max(4, Math.round((Math.max(0, totalSalesAll - totalExpAll - totalPurAll) / maxProfitBar) * 92)) },
      ],
      summary: `صافي الربح التشغيلي: ${(totalSalesAll - totalExpAll - totalPurAll).toLocaleString('en-US')}`,
    },
    {
      key: 'payment',
      label: 'تقرير طرق الدفع',
      bars: [
        { l: 'نقدي', v: cashSumAll, p: Math.max(4, Math.round((cashSumAll / maxPayBar) * 92)) },
        { l: 'تحويل', v: transferSumAll, p: Math.max(4, Math.round((transferSumAll / maxPayBar) * 92)) },
        { l: 'بنك / شبكة', v: bankSumAll, p: Math.max(4, Math.round((bankSumAll / maxPayBar) * 92)) },
        { l: 'آجل', v: creditSumAll, p: Math.max(4, Math.round((creditSumAll / maxPayBar) * 92)) },
      ],
      summary: `النقدي: ${cashSumAll.toLocaleString('en-US')} | التحويل: ${transferSumAll.toLocaleString('en-US')} | الشبكة: ${bankSumAll.toLocaleString('en-US')} | الآجل: ${creditSumAll.toLocaleString('en-US')}`,
    },
    {
      key: 'stock',
      label: 'تقرير المخزون',
      bars: products.slice(0, 5).map((pr) => ({ l: pr.name, v: pr.stock, p: Math.max(6, Math.round((pr.stock / maxStockBar) * 92)) })),
      summary: `إجمالي الأصناف: ${products.length} | منخفضة المخزون: ${products.filter((p) => p.stock <= p.reorder).length}`,
    },
    {
      key: 'invoices',
      label: 'تقرير الفواتير',
      bars: [
        { l: 'مدفوعة', v: savedInvoices.filter((i) => i.remaining <= 0).length, p: 85 },
        { l: 'آجل / متبقي', v: savedInvoices.filter((i) => i.remaining > 0).length, p: 35 },
      ],
      summary: `إجمالي الفواتير: ${savedInvoices.length} | المسددة بالكامل: ${savedInvoices.filter((i) => i.remaining <= 0).length}`,
    },
  ];

  const currentRep = dynamicReportsMenu.find((r) => r.key === activeReportKey) ?? dynamicReportsMenu[0];
  const openActiveReportA4 = () => {
    const todayStr = formatDateDMY(new Date());
    setLargeDocPreview({
      filePrefix: `AlSaeedPOS_Report_${currentRep.key}`,
      title: currentRep.label,
      periodLabel: `الفترة: حتى تاريخ ${todayStr}`,
      meta: toEnglishDigits(currentRep.summary),
      columns: ['م', 'البند / الفترة', 'القيمة', 'النسبة %'],
      rows: currentRep.bars.map((b, i) => [formatNumEn(i + 1), b.l, fmtCur(b.v), `${formatNumEn(b.p)}%`]),
      summaryBoxes: [{ label: 'ملخص التقرير', value: toEnglishDigits(currentRep.summary), tone: 'purple' }],
      footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
      showSignatures: true,
    });
  };

  return (
    <div className="p-3.5 space-y-3 flex-1 flex flex-col">
      <ScreenBanner title="التقارير والإحصائيات" icon={BarChart3} />
      <div className="grid grid-cols-1 md:grid-cols-[205px_1fr] gap-3 flex-1">
        <div className="bg-white border border-[#D5C8E6] rounded-xl p-2.5 space-y-1.5">
          <div className="text-center py-1 rounded-full bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold mb-1.5">
            قائمة التقارير
          </div>
          {dynamicReportsMenu.map((r) => (
            <button
              key={r.key}
              type="button"
              onClick={() => setActiveReportKey(r.key)}
              className={`w-full px-3 py-2 rounded-lg text-[11px] font-bold text-center transition-all ${
                activeReportKey === r.key
                  ? 'bg-[#361554] text-white border border-[#D9A426] shadow'
                  : 'bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white hover:opacity-95'
              }`}
            >
              {r.label}
            </button>
          ))}
        </div>

        <div className="space-y-3 flex flex-col">
          <div className="bg-white border border-[#D5C8E6] rounded-xl p-3 flex flex-wrap items-center justify-between gap-2">
            <span className="font-bold text-sm text-[#461D6B]">{currentRep.label}</span>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={() => {
                  const csv = ['البند,القيمة,النسبة', ...currentRep.bars.map((b) => `${b.l},${b.v},${b.p}%`)].join('\n');
                  const blob = new Blob(['\uFEFF' + csv], { type: 'text/csv;charset=utf-8;' });
                  const url = URL.createObjectURL(blob);
                  const a = document.createElement('a');
                  a.href = url;
                  a.download = `${currentRep.key}_report.csv`;
                  a.click();
                  setTimeout(() => URL.revokeObjectURL(url), 3000);
                  showToast('تم تصدير جدول التقرير (CSV/Excel) بنجاح');
                }}
                className="px-3 py-1.5 rounded-lg bg-[#1E8449] text-white text-xs font-bold"
              >
                تصدير Excel
              </button>
              <button
                type="button"
                onClick={() => {
                  const fileName = downloadLargeDocumentA4Pdf({
                    filePrefix: `AlSaeedPOS_Report_${currentRep.key}`,
                    restaurantName: settings.restaurantName,
                    address: settings.address,
                    phone: settings.phone,
                    title: currentRep.label,
                    periodLabel: `الفترة: حتى تاريخ ${formatDateDMY(new Date())}`,
                    meta: `الهاتف: ${toEnglishDigits(settings.phone)}`,
                    columns: ['م', 'البند / الفترة', 'القيمة', 'النسبة %'],
                    rows: currentRep.bars.map((b, i) => [formatNumEn(i + 1), b.l, fmtCur(b.v), `${formatNumEn(b.p)}%`]),
                    summaryLine: toEnglishDigits(currentRep.summary),
                    footerNote: settings.receiptFooter || 'شكرًا لزيارتكم',
                    showSignatures: true,
                  });
                  showToast(`تم تصدير التقرير PDF: ${fileName}`);
                }}
                className="px-3 py-1.5 rounded-lg bg-[#D63344] text-white text-xs font-bold"
              >
                تصدير PDF
              </button>
              <button
                type="button"
                onClick={openActiveReportA4}
                className="px-3 py-1.5 rounded-lg bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold flex items-center gap-1"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة التقرير</span>
              </button>
            </div>
          </div>

          <div className="bg-white border border-[#D5C8E6] rounded-xl p-4 flex-1 flex flex-col justify-end">
            <div className="text-xs font-bold text-[#65577A] mb-3">{currentRep.summary}</div>
            <div className="h-44 flex items-end justify-around gap-5 border-b border-[#D5C8E6] pb-2 px-6">
              {currentRep.bars.length === 0 ? (
                <div className="text-xs text-[#65577A] font-bold self-center">لا توجد بيانات مسجلة لعرض الرسم البياني</div>
              ) : (
                currentRep.bars.map((b) => (
                  <div key={b.l} className="flex flex-col items-center gap-1.5 flex-1 max-w-[95px] h-full justify-end">
                    <span className="font-mono-tabular text-xs font-bold text-[#461D6B]">{b.v.toLocaleString('en-US')}</span>
                    <div style={{ height: `${b.p}%` }} className="w-full rounded-t-lg bg-gradient-to-b from-[#8A4EC2] to-[#5B2C83]" />
                    <span className="text-xs font-bold text-[#241438]">{b.l}</span>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
  };

  const handleBrowserLargeA4Print = () => {
    const now = new Date();
    const dateStr = formatDateDMY(now);
    const timeStr = formatTime24(now);
    const activeCount = products.filter((p) => p.active).length;
    const totalPrices = products.reduce((a, b) => a + b.price, 0);

    const rowsHtml = products
      .map(
        (p, idx) => `
      <tr>
        <td style="text-align:center" dir="ltr">${formatNumEn(idx + 1)}</td>
        <td style="text-align:center;font-weight:700;color:#461D6B" dir="ltr">${escHtml(toEnglishDigits(p.code))}</td>
        <td style="text-align:right;font-weight:700">${escHtml(p.name)}</td>
        <td style="text-align:center">${escHtml(p.category)}</td>
        <td style="text-align:center">${escHtml(p.unit)}</td>
        <td style="text-align:center;font-weight:800" dir="ltr">${escHtml(fmtCur(p.price))}</td>
        <td style="text-align:center">${p.active ? 'فعال' : 'موقوف'}</td>
      </tr>`
      )
      .join('');

    const logoHtml = settings.logoUrl
      ? `<img src="${escHtml(settings.logoUrl)}" alt="Logo" style="width:64px;height:64px;border-radius:50%;object-fit:cover;border:2px solid #F2C94C;margin-bottom:6px" />`
      : '';

    const html = `<!doctype html>
<html lang="ar" dir="rtl">
<head>
<meta charset="utf-8" />
<style>
  @page { size: A4 portrait; margin: 14mm; }
  body { font-family: Tahoma, Arial, sans-serif; color: #1A1325; margin: 0; padding: 0; }
  .header { text-align: center; background: linear-gradient(90deg, #451C68, #5B2C83, #7339A3); color: #fff; padding: 14px 16px; border-radius: 8px 8px 0 0; }
  .gold-bar { height: 4px; background: #F2C94C; margin-bottom: 14px; border-radius: 0 0 4px 4px; }
  .title { font-size: 24px; font-weight: 900; margin: 2px 0; }
  .subtitle { font-size: 15px; font-weight: 800; color: #F2C94C; margin-bottom: 4px; }
  .meta { font-size: 11.5px; color: #F3EAFA; }
  table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
  th { background: #5B2C83; color: #fff; padding: 9px 8px; border: 1px solid #C7B9DC; }
  td { padding: 8px; border: 1px solid #D5C8E6; }
  tr:nth-child(even) td { background: #FAF7FE; }
  .summary { margin-top: 16px; padding: 12px; background: #F3ECF9; border: 1.5px solid #632C91; border-radius: 6px; display: flex; justify-content: space-around; font-weight: 800; font-size: 13px; color: #461D6B; }
  .footer { text-align: center; margin-top: 20px; font-size: 12px; color: #65577A; font-weight: 700; }
</style>
</head>
<body>
  <div class="header">
    ${logoHtml}
    <div class="title">${escHtml(settings.restaurantName)}</div>
    <div class="subtitle">قائمة الأصناف والأسعار</div>
    <div class="meta">العنوان: ${escHtml(settings.address)} | الهاتف: <span dir="ltr">${escHtml(toEnglishDigits(settings.phone))}</span> | التاريخ: <span dir="ltr">${escHtml(dateStr)}</span> | الوقت: <span dir="ltr">${escHtml(timeStr)}</span></div>
  </div>
  <div class="gold-bar"></div>
  <table>
    <thead>
      <tr>
        <th>م</th>
        <th>الكود</th>
        <th style="text-align:right">اسم الوجبة</th>
        <th>التصنيف</th>
        <th>الوحدة</th>
        <th>السعر</th>
        <th>الحالة</th>
      </tr>
    </thead>
    <tbody>${rowsHtml}</tbody>
  </table>
  <div class="summary">
    <span>إجمالي عدد الأصناف: <span dir="ltr">${formatNumEn(products.length)}</span></span>
    <span>الأصناف الفعالة: <span dir="ltr">${formatNumEn(activeCount)}</span></span>
    <span>مجموع الأسعار: <span dir="ltr">${escHtml(fmtCur(totalPrices))}</span></span>
  </div>
  <div class="footer">${escHtml(settings.restaurantName)} — ${escHtml(settings.receiptFooter || 'شكرًا لزيارتكم')}</div>
</body>
</html>`;

    const iframe = document.createElement('iframe');
    iframe.style.position = 'fixed';
    iframe.style.right = '0';
    iframe.style.bottom = '0';
    iframe.style.width = '0';
    iframe.style.height = '0';
    iframe.style.border = '0';
    document.body.appendChild(iframe);
    iframe.onload = () => {
      try {
        iframe.contentWindow?.focus();
        iframe.contentWindow?.print();
      } finally {
        setTimeout(() => {
          if (iframe.parentNode) {
            iframe.parentNode.removeChild(iframe);
          }
        }, 1500);
      }
    };
    iframe.srcdoc = html;
    showToast('تم تجهيز قائمة الأصناف للطباعة');
  };

  const nowLarge = new Date();
  const largeDateStr = formatDateDMY(nowLarge);
  const largeTimeStr = formatTime24(nowLarge);

  return (
    <BrandingContext.Provider value={{ restaurantName: settings.restaurantName, logoUrl: settings.logoUrl }}>
      {renderScreen()}

      {/* Full-page Print Modal ONLY for طباعة الأصناف */}
      {showLargeProductsPrint && (
        <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
          <div className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-3xl w-full overflow-hidden shadow-2xl flex flex-col max-h-[92vh]">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between shrink-0">
              <div className="flex items-center gap-2">
                <Printer className="w-4 h-4" />
                <h4 className="font-bold text-xs">معاينة وطباعة الأصناف</h4>
              </div>
              <button
                type="button"
                onClick={() => setShowLargeProductsPrint(false)}
                className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
              >
                ✕
              </button>
            </div>

            <div className="p-4 overflow-y-auto flex-1 bg-[#EAE3F4]">
              <div className="mx-auto bg-white border border-[#C7B9DC] rounded-lg shadow-md p-6 max-w-[680px] space-y-4 text-[#1A1325]">
                <div className="rounded-lg overflow-hidden border border-[#C7B9DC]">
                  <div className="bg-gradient-to-l from-[#451C68] via-[#5B2C83] to-[#7339A3] text-white text-center px-4 py-3 space-y-1">
                    {settings.logoUrl && (
                      <img
                        src={settings.logoUrl}
                        alt={settings.restaurantName}
                        className="w-16 h-16 rounded-full mx-auto object-cover border-2 border-[#F2C94C]"
                        referrerPolicy="no-referrer"
                      />
                    )}
                    <h3 className="text-2xl font-black">{settings.restaurantName}</h3>
                    <div className="text-sm font-extrabold text-[#F2C94C]">قائمة الأصناف والأسعار</div>
                    <div className="text-xs text-[#F3EAFA] font-mono-tabular">
                      العنوان: {settings.address} &nbsp;|&nbsp; الهاتف: <span dir="ltr">{toEnglishDigits(settings.phone)}</span> &nbsp;|&nbsp; التاريخ: <span dir="ltr">{largeDateStr}</span> &nbsp;|&nbsp; الوقت: <span dir="ltr">{largeTimeStr}</span>
                    </div>
                  </div>
                  <div className="h-1 bg-[#F2C94C]" />
                </div>

                <table className="w-full text-xs border-collapse border border-[#C7B9DC]">
                  <thead className="bg-[#5B2C83] text-white font-bold">
                    <tr>
                      <th className="py-2 px-2 text-center border border-[#7D4CA8]">م</th>
                      <th className="py-2 px-2 text-center border border-[#7D4CA8]">الكود</th>
                      <th className="py-2 px-3 text-right border border-[#7D4CA8]">اسم الوجبة</th>
                      <th className="py-2 px-2 text-center border border-[#7D4CA8]">التصنيف</th>
                      <th className="py-2 px-2 text-center border border-[#7D4CA8]">الوحدة</th>
                      <th className="py-2 px-3 text-center border border-[#7D4CA8]">السعر</th>
                      <th className="py-2 px-2 text-center border border-[#7D4CA8]">الحالة</th>
                    </tr>
                  </thead>
                  <tbody>
                    {products.map((p, idx) => (
                      <tr key={p.code} className={idx % 2 === 0 ? 'bg-white' : 'bg-[#FAF7FE]'}>
                        <td className="py-2 px-2 text-center font-mono-tabular border border-[#E5DCF2]">{idx + 1}</td>
                        <td className="py-2 px-2 text-center font-mono-tabular font-bold text-[#461D6B] border border-[#E5DCF2]">{p.code}</td>
                        <td className="py-2 px-3 text-right font-bold border border-[#E5DCF2]">{p.name}</td>
                        <td className="py-2 px-2 text-center border border-[#E5DCF2]">{p.category}</td>
                        <td className="py-2 px-2 text-center border border-[#E5DCF2]">{p.unit}</td>
                        <td className="py-2 px-3 text-center font-mono-tabular font-extrabold border border-[#E5DCF2]">
                          {fmtCur(p.price)}
                        </td>
                        <td className={`py-2 px-2 text-center font-bold border border-[#E5DCF2] ${p.active ? 'text-[#1E8449]' : 'text-[#D63344]'}`}>
                          {p.active ? 'فعال' : 'موقوف'}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                <div className="bg-[#F3ECF9] border border-[#632C91] rounded-lg px-4 py-2.5 flex flex-wrap items-center justify-around gap-2 text-xs font-extrabold text-[#461D6B] font-mono-tabular">
                  <span>إجمالي عدد الأصناف: {products.length}</span>
                  <span>الأصناف الفعالة: {products.filter((p) => p.active).length}</span>
                  <span>
                    مجموع الأسعار: {fmtCur(products.reduce((a, b) => a + b.price, 0).toLocaleString('en-US'))}
                  </span>
                </div>

                <div className="text-center text-xs font-bold text-[#65577A] pt-1">
                  {settings.restaurantName} — {settings.receiptFooter || 'شكرًا لزيارتكم'}
                </div>
              </div>
            </div>

            <div className="px-4 py-3 bg-[#F3ECF9] border-t border-[#D5C8E6] flex flex-wrap justify-end gap-2 shrink-0">
              <button
                type="button"
                onClick={handleBrowserLargeA4Print}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة الأصناف</span>
              </button>
              <button
                type="button"
                onClick={() => {
                  const fileName = downloadProductsLargeA4Pdf({
                    restaurantName: settings.restaurantName,
                    address: settings.address,
                    phone: settings.phone,
                    currency: settings.currency,
                    receiptFooter: settings.receiptFooter,
                    products: products.map((p) => ({
                      code: p.code,
                      name: p.name,
                      category: p.category,
                      unit: p.unit,
                      price: p.price,
                      active: p.active,
                    })),
                  });
                  showToast(`تم حفظ قائمة الأصناف PDF: ${fileName}`);
                }}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Download className="w-3.5 h-3.5" />
                <span>حفظ كملف PDF</span>
              </button>
              <button
                type="button"
                onClick={() => setShowLargeProductsPrint(false)}
                className="bg-white border border-[#632C91] text-[#632C91] font-bold text-xs px-4 py-2 rounded-lg"
              >
                إغلاق
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Reusable Large A4 Voucher / Report Print Modal for ALL Non-Sales Documents */}
      {largeDocPreview && (
        <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
          <div className="bg-gradient-to-b from-[#F9F7FD] to-[#EDE5F7] rounded-xl border-2 border-[#632C91] max-w-3xl w-full overflow-hidden shadow-2xl flex flex-col max-h-[92vh]">
            <div className="bg-gradient-to-l from-[#451C68] to-[#7339A3] text-white px-4 py-2.5 flex items-center justify-between shrink-0">
              <div className="flex items-center gap-2">
                <Printer className="w-4 h-4" />
                <h4 className="font-bold text-xs">{largeDocPreview.title}</h4>
              </div>
              <button
                type="button"
                onClick={() => setLargeDocPreview(null)}
                className="w-6 h-5 rounded bg-[#D63344] text-white text-xs font-bold"
              >
                ✕
              </button>
            </div>

            <div className="p-4 overflow-y-auto flex-1 bg-[#EAE3F4]">
              <div className="mx-auto bg-white border border-[#C7B9DC] rounded-lg shadow-md p-6 max-w-[700px] space-y-4 text-[#1A1325]">
                <div className="rounded-lg overflow-hidden border border-[#C7B9DC]">
                  <div className="bg-gradient-to-l from-[#451C68] via-[#5B2C83] to-[#7339A3] text-white text-center px-4 py-3 space-y-1">
                    {settings.logoUrl && (
                      <img
                        src={settings.logoUrl}
                        alt={settings.restaurantName}
                        className="w-16 h-16 rounded-full mx-auto object-cover border-2 border-[#F2C94C]"
                        referrerPolicy="no-referrer"
                      />
                    )}
                    <h3 className="text-2xl font-black">{settings.restaurantName}</h3>
                    <div className="text-sm font-extrabold text-[#F2C94C]">{toEnglishDigits(largeDocPreview.title)}</div>
                    {largeDocPreview.periodLabel && (
                      <div className="inline-block bg-white/15 border border-[#F2C94C]/60 text-[#FFF8DB] text-[11px] font-bold px-3 py-0.5 rounded-full font-mono-tabular">
                        {toEnglishDigits(largeDocPreview.periodLabel)}
                      </div>
                    )}
                    <div className="text-[11px] text-[#F3EAFA] font-mono-tabular pt-0.5">
                      {toEnglishDigits(largeDocPreview.meta)} &nbsp;|&nbsp; الهاتف: <span dir="ltr">{toEnglishDigits(settings.phone)}</span> &nbsp;|&nbsp; تاريخ الطباعة: <span dir="ltr">{largeDateStr} {largeTimeStr}</span>
                    </div>
                  </div>
                  <div className="h-1 bg-[#F2C94C]" />
                </div>

                {largeDocPreview.infoRows && largeDocPreview.infoRows.length > 0 && (
                  <table className="w-full text-xs border-collapse border border-[#C7B9DC]">
                    <tbody>
                      {largeDocPreview.infoRows.map((row) => (
                        <tr key={row.label} className="border-b border-[#E5DCF2]">
                          <td className="py-2 px-3 bg-[#F3ECF9] font-bold text-[#461D6B] w-44 border-l border-[#C7B9DC]">
                            {toEnglishDigits(row.label)}
                          </td>
                          <td className={`py-2 px-3 font-mono-tabular ${row.highlight ? 'font-black text-sm text-[#241438]' : 'font-semibold'}`}>
                            {toEnglishDigits(row.value)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}

                {largeDocPreview.columns.length > 0 && (
                  <table className="w-full text-xs border-collapse border border-[#C7B9DC]">
                    <thead className="bg-[#5B2C83] text-white font-bold">
                      <tr>
                        {largeDocPreview.columns.map((col) => (
                          <th key={col} className="py-2 px-2 text-center border border-[#7D4CA8]">
                            {toEnglishDigits(col)}
                          </th>
                        ))}
                      </tr>
                    </thead>
                    <tbody>
                      {largeDocPreview.rows.map((r, rIdx) => (
                        <tr key={rIdx} className={rIdx % 2 === 0 ? 'bg-white' : 'bg-[#FAF7FE]'}>
                          {r.map((cell, cIdx) => (
                            <td key={cIdx} className="py-2 px-2 text-center font-mono-tabular border border-[#E5DCF2]">
                              {toEnglishDigits(cell)}
                            </td>
                          ))}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}

                <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
                  {largeDocPreview.summaryBoxes.map((box) => (
                    <div
                      key={box.label}
                      className={`rounded-lg px-3 py-2 text-center border ${
                        box.tone === 'green'
                          ? 'bg-[#D9F2DC] border-[#A5D9AC] text-[#145A28]'
                          : box.tone === 'red'
                          ? 'bg-[#FDECEC] border-[#F5B7BD] text-[#B41D2D]'
                          : 'bg-[#F3ECF9] border-[#C7B9DC] text-[#461D6B]'
                      }`}
                    >
                      <div className="text-[11px] font-bold">{toEnglishDigits(box.label)}</div>
                      <div className="text-sm font-black font-mono-tabular mt-0.5">{toEnglishDigits(box.value)}</div>
                    </div>
                  ))}
                </div>

                {largeDocPreview.showSignatures !== false && (
                  <div className="pt-4 border-t border-dashed border-[#C7B9DC] flex items-center justify-around text-xs font-bold text-[#3B2A52]">
                    <span>توقيع المستلم / المسؤول: _____________________</span>
                    <span>توقيع الإدارة / المحاسب: _____________________</span>
                  </div>
                )}

                <div className="text-center text-xs font-bold text-[#65577A] pt-1">
                  {settings.restaurantName} — {toEnglishDigits(largeDocPreview.footerNote)}
                </div>
              </div>
            </div>

            <div className="px-4 py-3 bg-[#F3ECF9] border-t border-[#D5C8E6] flex flex-wrap justify-end gap-2 shrink-0">
              <button
                type="button"
                onClick={() => {
                  const nowPrint = new Date();
                  const printStamp = `${formatDateDMY(nowPrint)} ${formatTime24(nowPrint)}`;
                  const infoHtml = largeDocPreview.infoRows
                    ? `<table style="margin-bottom:14px">${largeDocPreview.infoRows
                        .map(
                          (r) =>
                            `<tr><td style="width:190px;background:#F3ECF9;font-weight:700;color:#461D6B">${escHtml(toEnglishDigits(r.label))}</td><td style="text-align:right;font-weight:700">${escHtml(toEnglishDigits(r.value))}</td></tr>`
                        )
                        .join('')}</table>`
                    : '';
                  const tableHtml = `<table><thead><tr>${largeDocPreview.columns
                    .map((c) => `<th>${escHtml(toEnglishDigits(c))}</th>`)
                    .join('')}</tr></thead><tbody>${largeDocPreview.rows
                    .map((r) => `<tr>${r.map((cell) => `<td>${escHtml(toEnglishDigits(cell))}</td>`).join('')}</tr>`)
                    .join('')}</tbody></table>`;
                  const summaryHtml = `<div class="summary">${largeDocPreview.summaryBoxes
                    .map((b) => `<span>${escHtml(toEnglishDigits(b.label))}: <span dir="ltr">${escHtml(toEnglishDigits(b.value))}</span></span>`)
                    .join('')}</div>`;
                  const sigHtml =
                    largeDocPreview.showSignatures !== false
                      ? `<div class="sigs"><span>توقيع المستلم / المسؤول: ___________________</span><span>توقيع الإدارة / المحاسب: ___________________</span></div>`
                      : '';
                  const logoHtml = settings.logoUrl
                    ? `<img src="${escHtml(settings.logoUrl)}" alt="Logo" style="width:60px;height:60px;border-radius:50%;object-fit:cover;border:2px solid #F2C94C;margin-bottom:6px" />`
                    : '';
                  const periodHtml = largeDocPreview.periodLabel
                    ? `<div class="period">${escHtml(toEnglishDigits(largeDocPreview.periodLabel))}</div>`
                    : '';
                  const html = `<!doctype html><html lang="ar" dir="rtl"><head><meta charset="utf-8" /><style>@page{size:A4 portrait;margin:14mm;}body{font-family:Tahoma,Arial,sans-serif;color:#1A1325;margin:0}.header{text-align:center;background:linear-gradient(90deg,#451C68,#5B2C83,#7339A3);color:#fff;padding:14px 16px;border-radius:8px 8px 0 0}.gold-bar{height:4px;background:#F2C94C;margin-bottom:14px;border-radius:0 0 4px 4px}.title{font-size:23px;font-weight:900}.sub{font-size:15px;font-weight:800;color:#F2C94C;margin:4px 0}.period{display:inline-block;background:rgba(255,255,255,0.16);border:1px solid #F2C94C;color:#FFF8DB;font-size:11.5px;font-weight:700;padding:2px 10px;border-radius:999px;margin:2px 0}.meta{font-size:11.5px;color:#F3EAFA;margin-top:4px}table{width:100%;border-collapse:collapse;font-size:12.5px}th{background:#5B2C83;color:#fff;padding:8px;border:1px solid #C7B9DC}td{padding:8px;border:1px solid #D5C8E6;text-align:center}tr:nth-child(even) td{background:#FAF7FE}.summary{margin-top:14px;padding:12px;background:#F3ECF9;border:1.5px solid #632C91;border-radius:6px;display:flex;justify-content:space-around;font-weight:800;font-size:13px;color:#461D6B}.sigs{margin-top:28px;padding-top:12px;border-top:1px dashed #C7B9DC;display:flex;justify-content:space-around;font-weight:700;font-size:12.5px;color:#3B2A52}.footer{text-align:center;margin-top:20px;font-size:12px;color:#65577A;font-weight:700}</style></head><body><div class="header">${logoHtml}<div class="title">${escHtml(settings.restaurantName)}</div><div class="sub">${escHtml(toEnglishDigits(largeDocPreview.title))}</div>${periodHtml}<div class="meta">${escHtml(toEnglishDigits(largeDocPreview.meta))} | الهاتف: <span dir="ltr">${escHtml(toEnglishDigits(settings.phone))}</span> | تاريخ الطباعة: <span dir="ltr">${escHtml(printStamp)}</span></div></div><div class="gold-bar"></div>${infoHtml}${tableHtml}${summaryHtml}${sigHtml}<div class="footer">${escHtml(settings.restaurantName)} — ${escHtml(toEnglishDigits(largeDocPreview.footerNote))}</div></body></html>`;
                  const iframe = document.createElement('iframe');
                  iframe.style.position = 'fixed';
                  iframe.style.width = '0';
                  iframe.style.height = '0';
                  iframe.style.border = '0';
                  document.body.appendChild(iframe);
                  iframe.onload = () => {
                    try {
                      iframe.contentWindow?.focus();
                      iframe.contentWindow?.print();
                    } finally {
                      setTimeout(() => {
                        if (iframe.parentNode) {
                          iframe.parentNode.removeChild(iframe);
                        }
                      }, 1500);
                    }
                  };
                  iframe.srcdoc = html;
                  showToast('تم إرسال السند للطباعة');
                }}
                className="bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Printer className="w-3.5 h-3.5" />
                <span>طباعة السند</span>
              </button>
              <button
                type="button"
                onClick={() => {
                  const fileName = downloadLargeDocumentA4Pdf({
                    filePrefix: largeDocPreview.filePrefix,
                    restaurantName: settings.restaurantName,
                    address: settings.address,
                    phone: settings.phone,
                    title: largeDocPreview.title,
                    periodLabel: largeDocPreview.periodLabel,
                    meta: largeDocPreview.meta,
                    infoRows: largeDocPreview.infoRows?.map((r) => ({ label: r.label, value: r.value })),
                    columns: largeDocPreview.columns,
                    rows: largeDocPreview.rows,
                    summaryLine: largeDocPreview.summaryBoxes.map((b) => `${b.label}: ${b.value}`).join('  |  '),
                    footerNote: largeDocPreview.footerNote,
                    showSignatures: largeDocPreview.showSignatures,
                  });
                  showToast(`تم حفظ السند PDF: ${fileName}`);
                }}
                className="bg-gradient-to-b from-[#27A05B] to-[#1B7A43] text-white font-bold text-xs px-4 py-2 rounded-lg flex items-center gap-1.5 shadow"
              >
                <Download className="w-3.5 h-3.5" />
                <span>حفظ كملف PDF</span>
              </button>
              <button
                type="button"
                onClick={() => setLargeDocPreview(null)}
                className="bg-white border border-[#632C91] text-[#632C91] font-bold text-xs px-4 py-2 rounded-lg"
              >
                إغلاق
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Confirm Clear All Pre-Added Data Modal */}
      {showClearConfirm && (
        <div className="fixed inset-0 z-50 bg-black/55 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl border-2 border-[#D63344] max-w-md w-full overflow-hidden shadow-2xl">
            <div className="bg-gradient-to-l from-[#B41D2D] to-[#E14656] text-white px-4 py-2.5 flex items-center justify-between">
              <span className="font-bold text-sm">تأكيد مسح كل البيانات المضافة مسبقاً</span>
              <button
                type="button"
                onClick={() => setShowClearConfirm(false)}
                className="w-6 h-5 rounded bg-white/20 text-xs font-bold"
              >
                ✕
              </button>
            </div>
            <div className="p-4 space-y-3 text-xs text-[#241438]">
              <p className="font-bold text-[#B41D2D]">
                تحذير: سيتم مسح جميع البيانات المضافة مسبقاً بشكل نهائي:
              </p>
              <ul className="list-disc pr-5 space-y-1 text-[#461D6B] font-semibold">
                <li>جميع الأصناف والوجبات والتصنيفات والمخزون</li>
                <li>جميع الفواتير السابقة والمبيعات والورديات</li>
                <li>جميع المصروفات وحركات الموظفين والمشتريات</li>
                <li>جميع العملاء والموردين</li>
              </ul>
              <p className="text-[11px] text-[#1E8449] font-bold bg-[#EBF9F1] border border-[#B9E6C9] rounded-lg px-3 py-2">
                ✓ سيتم الاحتفاظ بحسابات المستخدمين وكلمات المرور وإعدادات المطعم للبدء بإدخال بياناتك الجديدة مباشرة.
              </p>
              <div className="flex gap-2 pt-1">
                <button
                  type="button"
                  onClick={() => {
                    onClearAllAddedData();
                    setShowClearConfirm(false);
                  }}
                  className="flex-1 py-2.5 rounded-lg bg-gradient-to-b from-[#E14656] to-[#B82534] text-white font-bold shadow"
                >
                  نعم، مسح كل البيانات والبدء من جديد
                </button>
                <button
                  type="button"
                  onClick={() => setShowClearConfirm(false)}
                  className="px-4 py-2.5 rounded-lg bg-white border border-[#C7B9DC] text-[#461D6B] font-bold"
                >
                  إلغاء
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </BrandingContext.Provider>
  );
}
