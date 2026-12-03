using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class ExpensesView : UserControl, IRefreshableView
{
    private readonly InventoryAndPurchaseService _service = new();

    private string _selectedCategory = "إيجار";
    private bool _updatingEmployeeFields = false;
    private bool _isInitializing = true;

    // Edit state
    private UnifiedExpenseRow? _editingRow = null;
    private UnifiedExpenseRow? _detailRow = null;

    // Employee profile modal state
    private string _activeProfileEmployee = string.Empty;
    private List<EmployeeTransaction> _activeProfileTransactions = new();
    private List<UnifiedExpenseRow> _activeReportRows = new();

    private readonly string[] _categories = ["إيجار", "ماء", "كهرباء", "رواتب", "مشتريات", "نقل", "صيانة", "أخرى"];
    private readonly string[] _paymentMethods = ["نقدي", "تحويل", "بنك / شبكة", "أخرى"];
    private readonly string[] _voucherKinds = ["سند صرف", "سند قبض"];
    private readonly string[] _empTxTypes = ["صرف راتب", "سلفة على الراتب", "خصم على الموظف", "صرف مكافأة", "مصروف موظف"];

    public ExpensesView()
    {
        InitializeComponent();

        EmpTxTypeCombo.ItemsSource = _empTxTypes;
        EmpTxTypeCombo.SelectedIndex = 0;

        VoucherKindCombo.ItemsSource = _voucherKinds;
        VoucherKindCombo.SelectedIndex = 0;

        PaymentMethodCombo.ItemsSource = _paymentMethods;
        PaymentMethodCombo.SelectedIndex = 0;

        FilterCategoryCombo.ItemsSource = new[] { "كل التصنيفات" }.Concat(_categories).ToArray();
        FilterCategoryCombo.SelectedIndex = 0;

        FilterPaymentCombo.ItemsSource = new[] { "كل طرق الدفع", "نقدي", "تحويل", "بنك / شبكة", "أخرى", "خصم إداري" };
        FilterPaymentCombo.SelectedIndex = 0;

        RptCategoryCombo.ItemsSource = new[] { "كل التصنيفات" }.Concat(_categories).ToArray();
        RptCategoryCombo.SelectedIndex = 0;

        RptPaymentCombo.ItemsSource = new[] { "كل طرق الدفع", "نقدي", "تحويل", "بنك / شبكة", "أخرى", "خصم إداري" };
        RptPaymentCombo.SelectedIndex = 0;

        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-365);
        ToDatePicker.SelectedDate = DateTime.Today;
        EntryDatePicker.SelectedDate = DateTime.Today;
        EntryTimeBox.Text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        BillingMonthBox.Text = DateTime.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        RptFromDatePicker.SelectedDate = DateTime.Today.AddDays(-365);
        RptToDatePicker.SelectedDate = DateTime.Today;

        _isInitializing = false;
        SetCategoryMode("إيجار");
        RefreshData();
    }

    public void RefreshData()
    {
        var currentName = EmpNameCombo.Text;
        EmpNameCombo.ItemsSource = _service.GetKnownEmployeeNames();
        if (!string.IsNullOrWhiteSpace(currentName))
            EmpNameCombo.Text = currentName;

        LoadUnifiedLedger();
        RecalculateEmployeeLiveSummary();
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        RefreshData();
        ToastService.ShowSuccess("تم تحديث سجل المصروفات والموظفين.");
    }

    private void CategoryModeBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string cat && !string.IsNullOrWhiteSpace(cat))
        {
            if (_editingRow != null)
                CancelEditMode();
            SetCategoryMode(cat);
        }
    }

    private void SetCategoryMode(string category)
    {
        _selectedCategory = category;

        var primaryStyle = (Style)FindResource("PrimaryButtonStyle");
        var secondaryStyle = (Style)FindResource("SecondaryButtonStyle");

        CatBtn_Rent.Style = category == "إيجار" ? primaryStyle : secondaryStyle;
        CatBtn_Water.Style = category == "ماء" ? primaryStyle : secondaryStyle;
        CatBtn_Electricity.Style = category == "كهرباء" ? primaryStyle : secondaryStyle;
        CatBtn_Salaries.Style = category == "رواتب" ? primaryStyle : secondaryStyle;
        CatBtn_Purchases.Style = category == "مشتريات" ? primaryStyle : secondaryStyle;
        CatBtn_Transport.Style = category == "نقل" ? primaryStyle : secondaryStyle;
        CatBtn_Maintenance.Style = category == "صيانة" ? primaryStyle : secondaryStyle;
        CatBtn_Other.Style = category == "أخرى" ? primaryStyle : secondaryStyle;

        bool isSalary = category == "رواتب";
        bool isRent = category == "إيجار";
        bool isUtility = category is "ماء" or "كهرباء";
        bool isUtilityOrRent = isRent || isUtility;

        EmpFieldsPanel.Visibility = isSalary ? Visibility.Visible : Visibility.Collapsed;
        GeneralFieldsPanel.Visibility = isSalary ? Visibility.Collapsed : Visibility.Visible;

        RentExtraPanel.Visibility = isRent ? Visibility.Visible : Visibility.Collapsed;
        UtilityExtraPanel.Visibility = isUtility ? Visibility.Visible : Visibility.Collapsed;

        BillingMonthPanel.Visibility = (isSalary || isUtilityOrRent) ? Visibility.Visible : Visibility.Collapsed;
        ReferencePanel.Visibility = isUtilityOrRent ? Visibility.Visible : Visibility.Collapsed;
        SubTypePanel.Visibility = (!isSalary && !isUtilityOrRent) ? Visibility.Visible : Visibility.Collapsed;

        UpdateModeHeaderTitle();

        if (!isSalary)
        {
            var voucherKind = (VoucherKindCombo.SelectedItem as string) ?? "سند صرف";
            bool isReceipt = voucherKind == "سند قبض";

            if (isReceipt)
            {
                RecipientLabelText.Text = "اسم المستلم منه / الطرف:";
                ReferenceLabelText.Text = "رقم السند / المرجع:";
            }
            else if (isRent)
            {
                RecipientLabelText.Text = "اسم المؤجر / العقار:";
                ReferenceLabelText.Text = "رقم العقد / المرجع:";
            }
            else if (isUtility)
            {
                RecipientLabelText.Text = "الجهة / الموفر:";
                ReferenceLabelText.Text = "رقم العداد / الاشتراك:";
            }
            else
            {
                RecipientLabelText.Text = "اسم المستلم / المورد / الجهة:";
            }
            PaymentMethodCombo.IsEnabled = true;
            RecalculateRentAndUtilityPreview();
        }
        else
        {
            var txType = (EmpTxTypeCombo.SelectedItem as string) ?? "صرف راتب";
            PaymentMethodCombo.IsEnabled = txType != "خصم على الموظف";
            RecalculateEmployeeLiveSummary();
        }
    }

    private void UpdateModeHeaderTitle()
    {
        if (_selectedCategory == "رواتب")
        {
            ModeHeaderText.Text = "تسجيل حركة موظف / راتب";
            return;
        }

        var voucherKind = (VoucherKindCombo.SelectedItem as string) ?? "سند صرف";
        ModeHeaderText.Text = voucherKind == "سند قبض"
            ? $"تسجيل سند قبض: {_selectedCategory}"
            : $"تسجيل مصروف: {_selectedCategory}";
    }

    private void VoucherKindCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        SetCategoryMode(_selectedCategory);
    }

    private void RentUtilityNumeric_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        RecalculateRentAndUtilityPreview();
    }

    private void RecalculateRentAndUtilityPreview()
    {
        if (_isInitializing) return;
        TryParseOptionalDecimal(AmountBox.Text, out var paid);
        decimal paidVal = paid ?? 0m;

        if (_selectedCategory == "إيجار")
        {
            TryParseOptionalDecimal(RentTotalDueBox.Text, out var totalDue);
            decimal rem = (totalDue.HasValue && totalDue.Value > 0m) ? Math.Max(0m, totalDue.Value - paidVal) : 0m;
            RentRemainingText.Text = MediaHelper.FormatAmount(rem);
        }
        else if (_selectedCategory is "كهرباء" or "ماء")
        {
            TryParseOptionalDecimal(PrevReadingBox.Text, out var prev);
            TryParseOptionalDecimal(CurrReadingBox.Text, out var curr);
            decimal cons = (prev.HasValue && curr.HasValue && curr.Value >= prev.Value) ? curr.Value - prev.Value : 0m;
            ConsumptionText.Text = cons.ToString("0.##", CultureInfo.InvariantCulture);

            TryParseOptionalDecimal(UtilityTotalDueBox.Text, out var totalDue);
            decimal rem = (totalDue.HasValue && totalDue.Value > 0m) ? Math.Max(0m, totalDue.Value - paidVal) : 0m;
            UtilityRemainingText.Text = MediaHelper.FormatAmount(rem);
        }
    }

    private static bool TryParseOptionalDecimal(string? raw, out decimal? value)
    {
        var clean = MediaHelper.NormalizeDigits(raw).Replace("٫", ".").Replace(",", ".").Trim();
        if (string.IsNullOrWhiteSpace(clean))
        {
            value = null;
            return false;
        }
        if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0m)
        {
            value = parsed;
            return true;
        }
        value = null;
        return false;
    }

    private void LoadUnifiedLedger()
    {
        if (_isInitializing) return;
        var rows = _service.GetUnifiedExpenseLedger(
            FromDatePicker.SelectedDate,
            ToDatePicker.SelectedDate,
            FilterCategoryCombo.SelectedItem as string,
            FilterPaymentCombo.SelectedItem as string,
            SearchBox.Text);

        UnifiedLedgerGrid.ItemsSource = rows;
        var total = rows
            .Where(r => !(r.Kind == "Employee" && r.SubType == "خصم على الموظف"))
            .Sum(r => r.Amount);
        TotalShownText.Text = $"المعاملات: {rows.Count.ToString(CultureInfo.InvariantCulture)} | الإجمالي: {MediaHelper.FormatAmount(total)}";
    }

    private void FilterBtn_Click(object sender, RoutedEventArgs e) => LoadUnifiedLedger();
    private void FilterCombo_Changed(object sender, SelectionChangedEventArgs e) => LoadUnifiedLedger();
    private void FilterInput_Changed(object sender, TextChangedEventArgs e) => LoadUnifiedLedger();

    private void ClearFiltersBtn_Click(object sender, RoutedEventArgs e)
    {
        _isInitializing = true;
        SearchBox.Clear();
        FilterCategoryCombo.SelectedIndex = 0;
        FilterPaymentCombo.SelectedIndex = 0;
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-365);
        ToDatePicker.SelectedDate = DateTime.Today;
        _isInitializing = false;
        LoadUnifiedLedger();
    }

    private void EmpFieldChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingEmployeeFields) return;
        if (sender == EmpNameCombo && EmpNameCombo.SelectedItem is string selectedName)
        {
            var summary = _service.GetEmployeeSummary(selectedName, null, _editingRow?.EmployeeTransactionId);
            if (summary.AgreedSalary > 0)
            {
                _updatingEmployeeFields = true;
                EmpAgreedSalaryBox.Text = summary.AgreedSalary.ToString("0.##", CultureInfo.InvariantCulture);
                _updatingEmployeeFields = false;
            }
        }
        if (sender == EmpTxTypeCombo)
        {
            var txType = (EmpTxTypeCombo.SelectedItem as string) ?? "صرف راتب";
            PaymentMethodCombo.IsEnabled = txType != "خصم على الموظف";
        }
        RecalculateEmployeeLiveSummary();
    }

    private void EmpNameCombo_KeyUp(object sender, KeyEventArgs e) => RecalculateEmployeeLiveSummary();

    private void EmpNumericField_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (!_updatingEmployeeFields && _selectedCategory == "رواتب")
            RecalculateEmployeeLiveSummary();
        else if (_selectedCategory is "إيجار" or "كهرباء" or "ماء")
            RecalculateRentAndUtilityPreview();
    }

    private void RecalculateEmployeeLiveSummary()
    {
        if (_isInitializing) return;
        var name = EmpNameCombo.Text?.Trim() ?? string.Empty;
        decimal? typedSalary = null;
        if (decimal.TryParse(MediaHelper.NormalizeDigits(EmpAgreedSalaryBox.Text), NumberStyles.Any, CultureInfo.InvariantCulture, out var s) && s > 0)
            typedSalary = s;

        var summary = _service.GetEmployeeSummary(name, typedSalary, _editingRow?.EmployeeTransactionId);

        decimal.TryParse(MediaHelper.NormalizeDigits(AmountBox.Text), NumberStyles.Any, CultureInfo.InvariantCulture, out var pendingAmount);
        if (pendingAmount < 0) pendingAmount = 0;

        var txType = (EmpTxTypeCombo.SelectedItem as string) ?? "صرف راتب";
        decimal previewAdvances = summary.TotalAdvances + (txType == "سلفة على الراتب" ? pendingAmount : 0m);
        decimal previewDeductions = summary.TotalDeductions + (txType == "خصم على الموظف" ? pendingAmount : 0m);
        decimal previewBonuses = summary.TotalBonuses + (txType == "صرف مكافأة" ? pendingAmount : 0m);
        decimal previewPaid = summary.TotalPaid + (txType is "صرف راتب" or "مصروف موظف" ? pendingAmount : 0m);
        decimal previewNet = summary.AgreedSalary + previewBonuses - previewAdvances - previewDeductions - previewPaid;

        EmpLiveSalaryText.Text = MediaHelper.FormatAmount(summary.AgreedSalary);
        EmpLiveAdvancesText.Text = MediaHelper.FormatAmount(previewAdvances);
        EmpLiveDeductionsText.Text = MediaHelper.FormatAmount(previewDeductions);
        EmpLiveBonusesText.Text = MediaHelper.FormatAmount(previewBonuses);
        EmpLivePaidText.Text = MediaHelper.FormatAmount(previewPaid);

        bool isCredit = previewNet >= 0m;
        EmpNetLabelText.Text = isCredit ? "المتبقي (دائن): " : "عليه (مدين): ";
        EmpLiveNetText.Text = MediaHelper.FormatAmount(Math.Abs(previewNet));

        if (isCredit)
        {
            EmpNetBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D9F2DC"));
            EmpNetBadgeBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A5D9AC"));
            EmpLiveNetText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#145A28"));
            EmpNetLabelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#145A28"));
        }
        else
        {
            EmpNetBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDECEC"));
            EmpNetBadgeBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5B7BD"));
            EmpLiveNetText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B41D2D"));
            EmpNetLabelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B41D2D"));
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e) => SaveEntry(printAfter: false);
    private void SaveAndPrintBtn_Click(object sender, RoutedEventArgs e) => SaveEntry(printAfter: true);

    private void SaveEntry(bool printAfter)
    {
        if (!decimal.TryParse(MediaHelper.NormalizeDigits(AmountBox.Text), NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount <= 0 || amount > 100000000m)
        {
            ToastService.ShowWarning("يرجى إدخال مبلغ صحيح أكبر من صفر.");
            AmountBox.Focus();
            return;
        }

        var datePart = EntryDatePicker.SelectedDate ?? DateTime.Today;
        var entryDateTime = TimeSpan.TryParse(MediaHelper.NormalizeDigits(EntryTimeBox.Text), CultureInfo.InvariantCulture, out var parsedTime)
            ? datePart.Date.Add(parsedTime)
            : datePart.Date.Add(DateTime.Now.TimeOfDay);

        var payMethod = (PaymentMethodCombo.SelectedItem as string) ?? "نقدي";
        var billingMonth = MediaHelper.NormalizeDigits(BillingMonthBox.Text).Trim();

        if (_selectedCategory == "رواتب")
        {
            if (!decimal.TryParse(MediaHelper.NormalizeDigits(EmpAgreedSalaryBox.Text), NumberStyles.Any, CultureInfo.InvariantCulture, out var agreedSalary) || agreedSalary <= 0 || agreedSalary > 100000000m)
            {
                ToastService.ShowWarning("يرجى إدخال الراتب المتفق عليه بشكل صحيح وأكبر من صفر.");
                EmpAgreedSalaryBox.Focus();
                return;
            }

            var txType = (EmpTxTypeCombo.SelectedItem as string) ?? "صرف راتب";

            if (_editingRow != null && _editingRow.EmployeeTransactionId.HasValue)
            {
                var upRes = _service.UpdateEmployeeTransaction(
                    _editingRow.EmployeeTransactionId.Value,
                    EmpNameCombo.Text,
                    agreedSalary,
                    txType,
                    amount,
                    NotesBox.Text,
                    entryDateTime,
                    billingMonth,
                    payMethod);

                if (!upRes.Success || upRes.UpdatedTransaction == null)
                {
                    ToastService.ShowWarning(upRes.Message);
                    return;
                }

                ToastService.ShowSuccess(upRes.Message);
                var savedTx = upRes.UpdatedTransaction;
                CancelEditMode();
                RefreshData();
                if (printAfter) PrintEmployeeVoucher(savedTx);
            }
            else
            {
                var addRes = _service.AddEmployeeTransaction(
                    EmpNameCombo.Text,
                    agreedSalary,
                    txType,
                    amount,
                    NotesBox.Text,
                    entryDateTime,
                    billingMonth,
                    payMethod);

                if (!addRes.Success || addRes.SavedTransaction == null)
                {
                    ToastService.ShowWarning(addRes.Message);
                    return;
                }

                ToastService.ShowSuccess(addRes.Message);
                var savedTx = addRes.SavedTransaction;
                ResetEntryInputs(keepCategory: true);
                RefreshData();
                if (printAfter) PrintEmployeeVoucher(savedTx);
            }
        }
        else
        {
            var recipient = RecipientBox.Text?.Trim() ?? string.Empty;
            var reference = MediaHelper.NormalizeDigits(ReferenceBox.Text).Trim();
            var subType = string.IsNullOrWhiteSpace(SubTypeBox.Text) ? _selectedCategory : SubTypeBox.Text.Trim();
            var voucherKind = (VoucherKindCombo.SelectedItem as string) ?? "سند صرف";

            string propertyType = _selectedCategory == "إيجار" ? (PropertyTypeBox.Text?.Trim() ?? string.Empty) : string.Empty;
            string dueDateText = _selectedCategory == "إيجار" ? MediaHelper.NormalizeDigits(DueDateBox.Text).Trim() : string.Empty;

            decimal? prevReading = null;
            decimal? currReading = null;
            decimal? consumption = null;
            decimal? totalDue = null;
            decimal? remainingAmount = null;

            if (_selectedCategory == "إيجار")
            {
                TryParseOptionalDecimal(RentTotalDueBox.Text, out totalDue);
                if (totalDue.HasValue && totalDue.Value > 0m)
                    remainingAmount = Math.Max(0m, totalDue.Value - amount);
            }
            else if (_selectedCategory is "كهرباء" or "ماء")
            {
                TryParseOptionalDecimal(PrevReadingBox.Text, out prevReading);
                TryParseOptionalDecimal(CurrReadingBox.Text, out currReading);
                if (prevReading.HasValue && currReading.HasValue)
                {
                    if (currReading.Value < prevReading.Value)
                    {
                        ToastService.ShowWarning("القراءة الحالية للعداد يجب أن تكون أكبر من أو تساوي القراءة السابقة.");
                        CurrReadingBox.Focus();
                        return;
                    }
                    consumption = currReading.Value - prevReading.Value;
                }
                TryParseOptionalDecimal(UtilityTotalDueBox.Text, out totalDue);
                if (totalDue.HasValue && totalDue.Value > 0m)
                    remainingAmount = Math.Max(0m, totalDue.Value - amount);
            }

            if (_editingRow != null && _editingRow.ExpenseId.HasValue)
            {
                var upRes = _service.UpdateExpense(
                    _editingRow.ExpenseId.Value,
                    _selectedCategory,
                    amount,
                    NotesBox.Text,
                    entryDateTime,
                    recipient,
                    payMethod,
                    billingMonth,
                    reference,
                    subType,
                    voucherKind,
                    propertyType,
                    dueDateText,
                    prevReading,
                    currReading,
                    consumption,
                    totalDue,
                    remainingAmount);

                if (!upRes.Success || upRes.UpdatedExpense == null)
                {
                    ToastService.ShowWarning(upRes.Message);
                    return;
                }

                ToastService.ShowSuccess(upRes.Message);
                var savedExp = upRes.UpdatedExpense;
                CancelEditMode();
                RefreshData();
                if (printAfter) PrintExpenseVoucher(savedExp);
            }
            else
            {
                var addRes = _service.AddExpenseDetailed(
                    _selectedCategory,
                    amount,
                    NotesBox.Text,
                    entryDateTime,
                    recipient,
                    payMethod,
                    billingMonth,
                    reference,
                    subType,
                    voucherKind,
                    propertyType,
                    dueDateText,
                    prevReading,
                    currReading,
                    consumption,
                    totalDue,
                    remainingAmount);

                if (!addRes.Success || addRes.SavedExpense == null)
                {
                    ToastService.ShowWarning(addRes.Message);
                    return;
                }

                ToastService.ShowSuccess(addRes.Message);
                var savedExp = addRes.SavedExpense;
                ResetEntryInputs(keepCategory: true);
                RefreshData();
                if (printAfter) PrintExpenseVoucher(savedExp);
            }
        }
    }

    private void ResetEntryInputs(bool keepCategory)
    {
        _isInitializing = true;
        AmountBox.Clear();
        NotesBox.Clear();
        RecipientBox.Clear();
        ReferenceBox.Clear();
        SubTypeBox.Clear();
        PropertyTypeBox.Clear();
        DueDateBox.Clear();
        RentTotalDueBox.Clear();
        RentRemainingText.Text = "0";
        PrevReadingBox.Clear();
        CurrReadingBox.Clear();
        ConsumptionText.Text = "0";
        UtilityTotalDueBox.Clear();
        UtilityRemainingText.Text = "0";
        VoucherKindCombo.SelectedIndex = 0;
        EntryDatePicker.SelectedDate = DateTime.Today;
        EntryTimeBox.Text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        BillingMonthBox.Text = DateTime.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        PaymentMethodCombo.SelectedIndex = 0;
        if (!keepCategory)
        {
            EmpNameCombo.Text = string.Empty;
            EmpAgreedSalaryBox.Clear();
        }
        _isInitializing = false;
        UpdateModeHeaderTitle();
        RecalculateEmployeeLiveSummary();
    }

    private void ClearFormBtn_Click(object sender, RoutedEventArgs e)
    {
        CancelEditMode();
        ResetEntryInputs(keepCategory: false);
    }

    private void CancelEditBtn_Click(object sender, RoutedEventArgs e)
    {
        CancelEditMode();
        ResetEntryInputs(keepCategory: true);
    }

    private void CancelEditMode()
    {
        _editingRow = null;
        EditModeBadge.Visibility = Visibility.Collapsed;
        CancelEditBtn.Visibility = Visibility.Collapsed;
        SaveBtnText.Text = "حفظ";
        RecalculateEmployeeLiveSummary();
    }

    private void StartEditRow(UnifiedExpenseRow row)
    {
        _editingRow = row;
        EditModeBadge.Visibility = Visibility.Visible;
        EditModeBadgeText.Text = $"تعديل {row.TxNo}";
        CancelEditBtn.Visibility = Visibility.Visible;
        SaveBtnText.Text = "حفظ التعديل";

        if (row.IsEmployeeLinked && row.RawEmployeeTransaction != null)
        {
            var tx = row.RawEmployeeTransaction;
            SetCategoryMode("رواتب");
            _updatingEmployeeFields = true;
            EmpNameCombo.Text = tx.EmployeeName;
            EmpAgreedSalaryBox.Text = tx.AgreedSalary.ToString("0.##", CultureInfo.InvariantCulture);
            EmpTxTypeCombo.SelectedItem = tx.TransactionType;
            AmountBox.Text = tx.Amount.ToString("0.##", CultureInfo.InvariantCulture);
            BillingMonthBox.Text = string.IsNullOrWhiteSpace(tx.BillingMonth) ? tx.TransactionDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) : tx.BillingMonth;
            EntryDatePicker.SelectedDate = tx.TransactionDate.Date;
            EntryTimeBox.Text = tx.TransactionDate.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            NotesBox.Text = tx.Notes ?? string.Empty;
            PaymentMethodCombo.SelectedItem = _paymentMethods.Contains(tx.PaymentMethod) ? tx.PaymentMethod : "نقدي";
            PaymentMethodCombo.IsEnabled = tx.TransactionType != "خصم على الموظف";
            _updatingEmployeeFields = false;
            RecalculateEmployeeLiveSummary();
        }
        else if (row.RawExpense != null)
        {
            var ex = row.RawExpense;
            var targetCat = _categories.Contains(ex.Category) ? ex.Category : "أخرى";
            _isInitializing = true;
            VoucherKindCombo.SelectedItem = _voucherKinds.Contains(ex.VoucherKind) ? ex.VoucherKind : "سند صرف";
            RecipientBox.Text = ex.RecipientName ?? string.Empty;
            ReferenceBox.Text = ex.ReferenceNo ?? string.Empty;
            SubTypeBox.Text = ex.SubType ?? string.Empty;
            PropertyTypeBox.Text = ex.PropertyType ?? string.Empty;
            DueDateBox.Text = ex.DueDateText ?? string.Empty;
            RentTotalDueBox.Text = ex.TotalDue.HasValue ? ex.TotalDue.Value.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
            PrevReadingBox.Text = ex.PreviousReading.HasValue ? ex.PreviousReading.Value.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
            CurrReadingBox.Text = ex.CurrentReading.HasValue ? ex.CurrentReading.Value.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
            UtilityTotalDueBox.Text = ex.TotalDue.HasValue ? ex.TotalDue.Value.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
            AmountBox.Text = ex.Amount.ToString("0.##", CultureInfo.InvariantCulture);
            BillingMonthBox.Text = string.IsNullOrWhiteSpace(ex.BillingMonth) ? ex.ExpenseDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) : ex.BillingMonth;
            EntryDatePicker.SelectedDate = ex.ExpenseDate.Date;
            EntryTimeBox.Text = ex.ExpenseDate.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            NotesBox.Text = ex.Description ?? string.Empty;
            PaymentMethodCombo.SelectedItem = _paymentMethods.Contains(ex.PaymentMethod) ? ex.PaymentMethod : "نقدي";
            _isInitializing = false;
            SetCategoryMode(targetCat);
            RecalculateRentAndUtilityPreview();
        }
    }

    private void ViewRowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is UnifiedExpenseRow row)
        {
            _detailRow = row;
            DetailTxNoText.Text = $"تفاصيل السند: {row.TxNo} ({row.VoucherKind})";
            DetailCategoryText.Text = string.IsNullOrWhiteSpace(row.SubType) || row.SubType == row.Category ? row.Category : $"{row.Category} — {row.SubType}";
            DetailRecipientText.Text = row.RecipientOrEmployee;
            DetailAmountText.Text = MediaHelper.FormatAmount(row.Amount);
            DetailDateText.Text = AppSession.FormatArabicDateTime12H(row.TransactionDate);
            DetailPaymentText.Text = row.PaymentMethod;

            var extraParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(row.BillingMonth)) extraParts.Add($"الشهر: {row.BillingMonth}");
            if (!string.IsNullOrWhiteSpace(row.ReferenceNo)) extraParts.Add($"مرجع/عداد: {row.ReferenceNo}");
            if (!string.IsNullOrWhiteSpace(row.PropertyType)) extraParts.Add($"العقار: {row.PropertyType}");
            if (!string.IsNullOrWhiteSpace(row.DueDateText)) extraParts.Add($"الاستحقاق: {row.DueDateText}");
            if (row.PreviousReading.HasValue && row.CurrentReading.HasValue)
                extraParts.Add($"القراءة: {row.PreviousReading.Value:0.##} ← {row.CurrentReading.Value:0.##} (الاستهلاك: {row.Consumption ?? 0m:0.##})");
            if (row.TotalDue.HasValue && row.TotalDue.Value > 0m)
                extraParts.Add($"الكلي: {MediaHelper.FormatAmount(row.TotalDue.Value)} | المتبقي: {MediaHelper.FormatAmount(row.RemainingAmount ?? 0m)}");

            DetailMonthRefText.Text = extraParts.Count > 0 ? string.Join(" | ", extraParts) : "-";
            DetailUserStatusText.Text = $"{row.UserName} — ({row.Status})";
            DetailDescriptionText.Text = row.Description;
            DetailsOverlay.Visibility = Visibility.Visible;
        }
    }

    private void CloseDetailsBtn_Click(object sender, RoutedEventArgs e) => DetailsOverlay.Visibility = Visibility.Collapsed;

    private void DetailPrintBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_detailRow != null) PrintRow(_detailRow);
    }

    private void DetailEditBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_detailRow != null)
        {
            DetailsOverlay.Visibility = Visibility.Collapsed;
            StartEditRow(_detailRow);
        }
    }

    private void EditRowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is UnifiedExpenseRow row)
            StartEditRow(row);
    }

    private void PrintRowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is UnifiedExpenseRow row)
            PrintRow(row);
    }

    private void DeleteRowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not UnifiedExpenseRow row) return;

        if (!ConfirmDialogWindow.Ask(
                Window.GetWindow(this),
                "تأكيد الحذف",
                $"هل أنت متأكد من حذف المعاملة {row.TxNo} ({row.RecipientOrEmployee} — {MediaHelper.FormatAmount(row.Amount)})؟",
                isDanger: true))
            return;

        (bool Success, string Message) res;
        if (row.IsEmployeeLinked && row.EmployeeTransactionId.HasValue)
            res = _service.DeleteEmployeeTransaction(row.EmployeeTransactionId.Value);
        else if (row.ExpenseId.HasValue)
            res = _service.DeleteExpense(row.ExpenseId.Value);
        else
            return;

        if (res.Success)
        {
            if (_editingRow != null && _editingRow.TxNo == row.TxNo)
                CancelEditMode();
            ToastService.ShowSuccess(res.Message);
            RefreshData();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void PrintRow(UnifiedExpenseRow row)
    {
        if (row.IsEmployeeLinked && row.RawEmployeeTransaction != null)
            PrintEmployeeVoucher(row.RawEmployeeTransaction);
        else if (row.RawExpense != null)
            PrintExpenseVoucher(row.RawExpense);
    }

    private void PrintEmployeeVoucher(EmployeeTransaction tx)
    {
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"سند {tx.TransactionType} — {tx.EmployeeName}",
            $"سند موظف {tx.EmployeeName}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateEmployeeVoucherRequest(tx))));
    }

    private void PrintExpenseVoucher(Expense ex)
    {
        var voucherLabel = string.IsNullOrWhiteSpace(ex.VoucherKind) ? "سند صرف" : ex.VoucherKind;
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"{voucherLabel} — {ex.Category}",
            $"{voucherLabel} {ex.Category}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateExpenseOrUtilityVoucherRequest(ex))));
    }

    private void OpenCategoryHistoryBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new ExpenseCategoryWindow(_selectedCategory));
    }

    // Employee Profile & Account Statement Modal
    private void EmpNameLinkBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is UnifiedExpenseRow row && row.IsEmployeeLinked)
            OpenEmployeeProfile(row.RecipientOrEmployee);
    }

    private void OpenEmpProfileFromFormBtn_Click(object sender, RoutedEventArgs e)
    {
        var name = EmpNameCombo.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            ToastService.ShowInfo("اختر أو اكتب اسم الموظف أولاً لعرض ملفه.");
            EmpNameCombo.Focus();
            return;
        }
        OpenEmployeeProfile(name);
    }

    private void OpenEmployeeProfile(string employeeName)
    {
        _activeProfileEmployee = employeeName.Trim();
        EmpProfileTitleText.Text = $"ملف وكشف حساب الموظف: {_activeProfileEmployee}";
        EmpProfFromDatePicker.SelectedDate = null;
        EmpProfToDatePicker.SelectedDate = null;
        LoadEmployeeProfileData();
        EmployeeProfileOverlay.Visibility = Visibility.Visible;
    }

    private void LoadEmployeeProfileData()
    {
        var all = _service.GetEmployeeTransactions(_activeProfileEmployee)
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.EmployeeTransactionId)
            .AsEnumerable();

        if (EmpProfFromDatePicker.SelectedDate.HasValue)
            all = all.Where(t => t.TransactionDate.Date >= EmpProfFromDatePicker.SelectedDate.Value.Date);
        if (EmpProfToDatePicker.SelectedDate.HasValue)
            all = all.Where(t => t.TransactionDate.Date <= EmpProfToDatePicker.SelectedDate.Value.Date);

        _activeProfileTransactions = all.ToList();
        EmpProfileGrid.ItemsSource = _activeProfileTransactions;

        decimal agreed = _activeProfileTransactions.LastOrDefault()?.AgreedSalary
            ?? _service.GetEmployeeSummary(_activeProfileEmployee).AgreedSalary;
        decimal adv = _activeProfileTransactions.Where(t => t.TransactionType == "سلفة على الراتب").Sum(t => t.Amount);
        decimal ded = _activeProfileTransactions.Where(t => t.TransactionType == "خصم على الموظف").Sum(t => t.Amount);
        decimal bon = _activeProfileTransactions.Where(t => t.TransactionType == "صرف مكافأة").Sum(t => t.Amount);
        decimal paid = _activeProfileTransactions.Where(t => t.TransactionType is "صرف راتب" or "مصروف موظف").Sum(t => t.Amount);
        decimal net = agreed + bon - adv - ded - paid;

        EmpProfSalaryText.Text = MediaHelper.FormatAmount(agreed);
        EmpProfAdvText.Text = MediaHelper.FormatAmount(adv);
        EmpProfDedText.Text = MediaHelper.FormatAmount(ded);
        EmpProfBonText.Text = MediaHelper.FormatAmount(bon);
        EmpProfPaidText.Text = MediaHelper.FormatAmount(paid);

        bool isCredit = net >= 0m;
        EmpProfNetLabelText.Text = isCredit ? "الصافي المتبقي (دائن)" : "المتبقي عليه (مدين)";
        EmpProfNetText.Text = MediaHelper.FormatAmount(Math.Abs(net));
        if (isCredit)
        {
            EmpProfNetBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D9F2DC"));
            EmpProfNetBadge.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A5D9AC"));
            EmpProfNetText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#145A28"));
            EmpProfNetLabelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#145A28"));
        }
        else
        {
            EmpProfNetBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDECEC"));
            EmpProfNetBadge.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5B7BD"));
            EmpProfNetText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B41D2D"));
            EmpProfNetLabelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B41D2D"));
        }
    }

    private void EmpProfFilterBtn_Click(object sender, RoutedEventArgs e) => LoadEmployeeProfileData();
    private void CloseEmpProfBtn_Click(object sender, RoutedEventArgs e) => EmployeeProfileOverlay.Visibility = Visibility.Collapsed;

    private void EmpProfPrintA4Btn_Click(object sender, RoutedEventArgs e)
    {
        if (_activeProfileTransactions.Count == 0)
        {
            ToastService.ShowInfo("لا توجد حركات مسجلة لهذا الموظف في الفترة المحددة.");
            return;
        }
        var name = _activeProfileEmployee;
        var list = _activeProfileTransactions.ToList();
        var from = EmpProfFromDatePicker.SelectedDate;
        var to = EmpProfToDatePicker.SelectedDate;
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"كشف حساب الموظف — {name}",
            $"كشف حساب {name}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateEmployeeStatementRequest(name, list, from, to))));
    }

    // Comprehensive Expenses Report Modal & Direct A4 Preview
    private void OpenReportBtn_Click(object sender, RoutedEventArgs e)
    {
        LoadComprehensiveReport();
        ReportOverlay.Visibility = Visibility.Visible;
    }

    private void LoadComprehensiveReport()
    {
        var rows = _service.GetUnifiedExpenseLedger(
            RptFromDatePicker.SelectedDate,
            RptToDatePicker.SelectedDate,
            RptCategoryCombo.SelectedItem as string,
            RptPaymentCombo.SelectedItem as string,
            RptPersonBox.Text);

        _activeReportRows = rows;
        ReportGrid.ItemsSource = rows;

        decimal totalExpenses = rows.Where(r => !(r.Kind == "Employee" && r.SubType == "خصم على الموظف")).Sum(r => r.Amount);
        decimal totalSalaries = rows.Where(r => r.SubType == "صرف راتب").Sum(r => r.Amount);
        decimal totalAdvances = rows.Where(r => r.SubType == "سلفة على الراتب").Sum(r => r.Amount);
        decimal totalDeductions = rows.Where(r => r.SubType == "خصم على الموظف").Sum(r => r.Amount);
        decimal totalBonuses = rows.Where(r => r.SubType == "صرف مكافأة").Sum(r => r.Amount);
        decimal netPaid = Math.Max(0m, totalExpenses - totalDeductions);

        RptTotalExpensesText.Text = MediaHelper.FormatAmount(totalExpenses);
        RptTotalSalariesText.Text = MediaHelper.FormatAmount(totalSalaries);
        RptTotalAdvancesText.Text = MediaHelper.FormatAmount(totalAdvances);
        RptTotalDeductionsText.Text = MediaHelper.FormatAmount(totalDeductions);
        RptTotalBonusesText.Text = MediaHelper.FormatAmount(totalBonuses);
        RptNetPaidText.Text = MediaHelper.FormatAmount(netPaid);
    }

    private void RptApplyBtn_Click(object sender, RoutedEventArgs e) => LoadComprehensiveReport();
    private void CloseReportBtn_Click(object sender, RoutedEventArgs e) => ReportOverlay.Visibility = Visibility.Collapsed;

    private void RptPrintA4Btn_Click(object sender, RoutedEventArgs e)
    {
        if (_activeReportRows.Count == 0)
        {
            ToastService.ShowInfo("لا توجد بيانات مطابقة للطباعة.");
            return;
        }
        var rows = _activeReportRows.ToList();
        var from = RptFromDatePicker.SelectedDate;
        var to = RptToDatePicker.SelectedDate;
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            "معاينة وطباعة تقرير المصروفات الشامل",
            "تقرير المصروفات الشامل - مطعم السعيد",
            () => LargeVoucherPrintService.BuildUnifiedExpensesReportA4Document(rows, from, to)));
    }

    private void PrintReportA4Btn_Click(object sender, RoutedEventArgs e)
    {
        var rows = (UnifiedLedgerGrid.ItemsSource as IEnumerable<UnifiedExpenseRow>)?.ToList() ?? new List<UnifiedExpenseRow>();
        if (rows.Count == 0)
        {
            ToastService.ShowInfo("لا توجد معاملات ظاهرة في الجدول للطباعة.");
            return;
        }
        var from = FromDatePicker.SelectedDate;
        var to = ToDatePicker.SelectedDate;
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            "معاينة وطباعة كشف المصروفات والموظفين",
            "كشف المصروفات الشامل - مطعم السعيد",
            () => LargeVoucherPrintService.BuildUnifiedExpensesReportA4Document(rows, from, to)));
    }
}
