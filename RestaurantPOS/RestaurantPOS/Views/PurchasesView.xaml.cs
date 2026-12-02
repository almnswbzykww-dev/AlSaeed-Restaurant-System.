using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class PurchasesView : UserControl, IRefreshableView
{
    private readonly InventoryAndPurchaseService _service = new();
    private readonly ObservableCollection<PurchaseItem> _draftItems = new();
    private bool _isInitializing = true;
    private bool _isUpdatingPaidAmount;
    private bool _paidEditedManually;

    public PurchasesView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        DraftLinesGrid.ItemsSource = _draftItems;
        RefreshData();
    }

    public void RefreshData() => LoadAll();

    private void LoadAll()
    {
        PurchaseProductCombo.ItemsSource = _service.GetProducts(includeInactive: false);
        PurchasesGrid.ItemsSource = _service.GetPurchases();
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => LoadAll();

    private static bool TryParseDecimalInvariant(string? raw, out decimal result)
    {
        var normalized = MediaHelper.NormalizeDigits(raw).Replace("٫", ".").Replace(",", ".").Trim();
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
    }

    private void DraftInputs_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing && IsLoaded && _draftItems.Count == 0)
        {
            UpdatePurchaseTotals();
        }
    }

    private void AddPurchaseLineBtn_Click(object sender, RoutedEventArgs e)
    {
        var selectedProd = PurchaseProductCombo.SelectedItem as Product;
        var itemName = selectedProd?.Name ?? PurchaseProductCombo.Text.Trim();
        if (string.IsNullOrWhiteSpace(itemName))
        {
            ToastService.ShowWarning("اختر أو اكتب اسم الصنف.");
            return;
        }

        if (!TryParseDecimalInvariant(ItemQtyBox.Text, out var qty) || qty <= 0)
        {
            ToastService.ShowWarning("أدخل كمية صحيحة.");
            return;
        }
        if (!TryParseDecimalInvariant(ItemCostBox.Text, out var cost) || cost < 0)
        {
            ToastService.ShowWarning("أدخل سعر شراء صحيحًا.");
            return;
        }

        _draftItems.Add(new PurchaseItem
        {
            ProductId = selectedProd?.ProductId,
            ProductName = itemName,
            Quantity = qty,
            UnitCost = cost,
            LineTotal = qty * cost
        });
        UpdatePurchaseTotals();
    }

    private void RemoveDraftLineBtn_Click(object sender, RoutedEventArgs e)
    {
        if (DraftLinesGrid.SelectedItem is PurchaseItem item)
        {
            _draftItems.Remove(item);
            UpdatePurchaseTotals();
        }
        else
        {
            ToastService.ShowInfo("اختر بندًا من الفاتورة الحالية لحذفه.");
        }
    }

    private void PurchasePaidBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing || _isUpdatingPaidAmount || PurchasePaidBox == null) return;
        if (PurchasePaidBox.IsKeyboardFocusWithin)
            _paidEditedManually = true;
        UpdatePurchaseTotals();
    }

    private decimal ComputeDraftTotal()
    {
        if (_draftItems.Count > 0)
            return _draftItems.Sum(i => i.Quantity * i.UnitCost);

        if (ItemQtyBox != null && ItemCostBox != null &&
            TryParseDecimalInvariant(ItemQtyBox.Text, out var qty) && qty > 0 &&
            TryParseDecimalInvariant(ItemCostBox.Text, out var cost) && cost > 0)
        {
            return qty * cost;
        }
        return 0m;
    }

    private void UpdatePurchaseTotals()
    {
        if (_isInitializing || PurchasePaidBox == null || PurchaseTotalText == null || PurchaseRemainingText == null)
            return;

        var total = ComputeDraftTotal();
        if (!_paidEditedManually)
        {
            _isUpdatingPaidAmount = true;
            PurchasePaidBox.Text = total.ToString("0.##", CultureInfo.InvariantCulture);
            _isUpdatingPaidAmount = false;
        }

        TryParseDecimalInvariant(PurchasePaidBox.Text, out var paid);
        var rem = Math.Max(0m, total - paid);
        PurchaseTotalText.Text = total.ToString("0.##", CultureInfo.InvariantCulture);
        PurchaseRemainingText.Text = rem.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private Purchase? SaveCurrentPurchase()
    {
        var companyName = CompanyNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(companyName))
        {
            ToastService.ShowWarning("يرجى كتابة اسم الشركة.");
            CompanyNameBox.Focus();
            return null;
        }

        var itemsToSave = _draftItems.ToList();
        if (itemsToSave.Count == 0)
        {
            var selectedProd = PurchaseProductCombo.SelectedItem as Product;
            var itemName = selectedProd?.Name ?? PurchaseProductCombo.Text.Trim();
            if (!string.IsNullOrWhiteSpace(itemName) &&
                TryParseDecimalInvariant(ItemQtyBox.Text, out var qty) && qty > 0 &&
                TryParseDecimalInvariant(ItemCostBox.Text, out var cost) && cost > 0)
            {
                itemsToSave.Add(new PurchaseItem
                {
                    ProductId = selectedProd?.ProductId,
                    ProductName = itemName,
                    Quantity = qty,
                    UnitCost = cost,
                    LineTotal = qty * cost
                });
            }
        }

        if (itemsToSave.Count == 0)
        {
            ToastService.ShowWarning("أضف صنفًا واحدًا وحدد السعر والكمية أولاً.");
            return null;
        }

        TryParseDecimalInvariant(PurchasePaidBox.Text, out var paid);
        var res = _service.SavePurchase(companyName, PurchaseInvoiceNoBox.Text, DateTime.Now, itemsToSave, paid, null);
        if (res.Success && res.SavedPurchase != null)
        {
            ToastService.ShowSuccess(res.Message);
            _draftItems.Clear();
            CompanyNameBox.Clear();
            PurchaseInvoiceNoBox.Clear();
            ItemQtyBox.Text = "1";
            ItemCostBox.Text = "0";
            _paidEditedManually = false;
            PurchasePaidBox.Text = "0";
            UpdatePurchaseTotals();
            LoadAll();
            PurchasesGrid.SelectedItem = (PurchasesGrid.ItemsSource as IEnumerable<Purchase>)
                ?.FirstOrDefault(x => x.PurchaseId == res.SavedPurchase.PurchaseId);
            return res.SavedPurchase;
        }

        ToastService.ShowWarning(res.Message);
        return null;
    }

    private void SavePurchaseBtn_Click(object sender, RoutedEventArgs e) => SaveCurrentPurchase();

    private void SaveAndPrintPurchaseBtn_Click(object sender, RoutedEventArgs e)
    {
        var saved = SaveCurrentPurchase();
        if (saved != null)
        {
            OpenPurchaseA4Preview(saved);
        }
    }

    private void PrintPurchaseBtn_Click(object sender, RoutedEventArgs e)
    {
        var target = PurchasesGrid.SelectedItem as Purchase
            ?? (PurchasesGrid.ItemsSource as IEnumerable<Purchase>)?.FirstOrDefault();

        if (target == null)
        {
            ToastService.ShowInfo("لا توجد فاتورة مشتريات محددة للطباعة.");
            return;
        }

        OpenPurchaseA4Preview(target);
    }

    private void PrintCompanyStatementBtn_Click(object sender, RoutedEventArgs e)
    {
        var companyName = CompanyNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(companyName))
            companyName = (PurchasesGrid.SelectedItem as Purchase)?.SupplierName?.Trim();

        if (string.IsNullOrWhiteSpace(companyName))
        {
            ToastService.ShowWarning("يرجى اختيار فاتورة من السجل أو كتابة اسم الشركة لمعاينة كشف حسابها.");
            return;
        }

        var purchases = _service.GetCompanyPurchases(companyName);
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"كشف حساب شركة — {companyName}",
            $"كشف حساب {companyName}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateCompanyStatementRequest(companyName, purchases))));
    }

    private void OpenPurchaseA4Preview(Purchase p)
    {
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"طباعة فاتورة مشتريات {p.InvoiceNumber}",
            $"مشتريات {p.InvoiceNumber}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreatePurchaseVoucherRequest(p))));
    }
}
