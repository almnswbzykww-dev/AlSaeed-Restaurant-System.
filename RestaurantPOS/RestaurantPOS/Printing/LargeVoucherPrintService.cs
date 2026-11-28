using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RestaurantPOS.Models;
using RestaurantPOS.Services;

namespace RestaurantPOS.Printing;

/// <summary>
/// Builds Large A4 (210mm x 297mm) printable FlowDocuments for ALL non-sales documents:
/// Expenses, Category All-Months Ledgers, and Employee Salary/Advance/Deduction/Bonus Vouchers.
/// Sales Invoices continue using ThermalReceiptService (58mm/80mm).
/// </summary>
public static class LargeVoucherPrintService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static FlowDocument CreateA4BaseDocument() => new()
    {
        FlowDirection = FlowDirection.RightToLeft,
        PageWidth = 793.7,
        PageHeight = 1122.5,
        ColumnWidth = 720,
        PagePadding = new Thickness(36),
        FontFamily = new FontFamily("Segoe UI, Tahoma"),
        FontSize = 12,
        Background = Brushes.White,
        Foreground = new SolidColorBrush(Color.FromRgb(36, 20, 56))
    };

    public static void AddRestaurantA4Header(FlowDocument doc, string documentTitle, string subLine, string? periodText = null)
    {
        var settings = AppSession.CurrentSettings;
        var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));
        var goldBrush = new SolidColorBrush(Color.FromRgb(242, 201, 76));

        var logoImg = MediaHelper.LoadSafeImage(settings.LogoPath, MediaHelper.DefaultLogoPath, settings.LogoBase64);
        if (logoImg != null)
        {
            var imgControl = new Image
            {
                Source = logoImg,
                Width = 68,
                Height = 68,
                Stretch = Stretch.UniformToFill
            };
            doc.Blocks.Add(new Paragraph(new InlineUIContainer(imgControl))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });
        }

        doc.Blocks.Add(new Paragraph(new Run(string.IsNullOrWhiteSpace(settings.RestaurantName) ? "مطعم السعيد" : settings.RestaurantName))
        {
            FontSize = 23,
            FontWeight = FontWeights.Black,
            Foreground = purpleDark,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 2)
        });

        doc.Blocks.Add(new Paragraph(new Run(documentTitle))
        {
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(59, 42, 82)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });

        var metaParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(settings.Address)) metaParts.Add($"العنوان: {settings.Address}");
        if (!string.IsNullOrWhiteSpace(settings.Phone)) metaParts.Add($"الهاتف: {settings.Phone}");
        if (!string.IsNullOrWhiteSpace(subLine)) metaParts.Add(subLine);
        metaParts.Add($"تاريخ الطباعة: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", Inv)}");

        doc.Blocks.Add(new Paragraph(new Run(string.Join("   |   ", metaParts)))
        {
            FontSize = 10.5,
            Foreground = new SolidColorBrush(Color.FromRgb(101, 87, 122)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, string.IsNullOrWhiteSpace(periodText) ? 8 : 6)
        });

        if (!string.IsNullOrWhiteSpace(periodText))
        {
            doc.Blocks.Add(new Paragraph(new Run(periodText))
            {
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = purpleDark,
                Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
                Padding = new Thickness(10, 5, 10, 5),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(80, 0, 80, 8)
            });
        }

        doc.Blocks.Add(new BlockUIContainer(new Border
        {
            Height = 3,
            Background = goldBrush,
            Margin = new Thickness(0, 0, 0, 12)
        }));
    }

    public static void AddRestaurantA4Signatures(
        FlowDocument doc,
        string rightLabel = "توقيع المستلم / المسؤول",
        string leftLabel = "توقيع الإدارة / المحاسب")
    {
        var sigPara = new Paragraph
        {
            Margin = new Thickness(0, 32, 0, 0),
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(59, 42, 82)),
            TextAlignment = TextAlignment.Center
        };
        sigPara.Inlines.Add(new Run($"{rightLabel}: _____________________          {leftLabel}: _____________________"));
        doc.Blocks.Add(sigPara);
    }

    public static void AddRestaurantA4Footer(FlowDocument doc)
    {
        var settings = AppSession.CurrentSettings;
        var footerText = string.IsNullOrWhiteSpace(settings.ReceiptFooter) ? "شكرًا لزيارتكم" : settings.ReceiptFooter;
        doc.Blocks.Add(new Paragraph(new Run($"{settings.RestaurantName} — {footerText}"))
        {
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(101, 87, 122)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 18, 0, 0)
        });
    }

    public static FlowDocument BuildAllExpensesA4Document(List<Expense> list, DateTime? from, DateTime? to)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();

        string range = (from.HasValue || to.HasValue)
            ? $"الفترة الزمنية: من {(from?.ToString("dd/MM/yyyy", Inv) ?? "-")} إلى {(to?.ToString("dd/MM/yyyy", Inv) ?? "-")}"
            : "الفترة الزمنية: كل الفترات";
        AddRestaurantA4Header(doc, "كشف المصروفات", $"عدد السجلات: {list.Count.ToString(Inv)}", range);

        var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
        var headerBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));

        var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
        table.Columns.Add(new TableColumn { Width = new GridLength(42) });   // م
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // التاريخ
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // البند
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // المبلغ
        table.Columns.Add(new TableColumn { Width = new GridLength(240) });  // البيان
        table.Columns.Add(new TableColumn { Width = new GridLength(108) });  // المستخدم

        var hRow = new TableRow { Background = headerBg };
        var headers = new[] { "م", "التاريخ", "البند", "المبلغ", "البيان", "المستخدم" };
        for (int i = 0; i < headers.Length; i++)
        {
            hRow.Cells.Add(new TableCell(new Paragraph(new Run(headers[i]))
            {
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = i == 4 ? TextAlignment.Right : TextAlignment.Center,
                Margin = new Thickness(6, 8, 6, 8)
            }));
        }
        var hg = new TableRowGroup();
        hg.Rows.Add(hRow);
        table.RowGroups.Add(hg);

        var bg = new TableRowGroup();
        for (int i = 0; i < list.Count; i++)
        {
            var ex = list[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : altRowBg };
            string[] vals =
            [
                (i + 1).ToString(Inv),
                ex.ExpenseDate.ToString("dd/MM/yyyy", Inv),
                ex.Category,
                MediaHelper.FormatAmount(ex.Amount, settings.CurrencySymbol),
                string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description,
                ex.UserName
            ];
            for (int c = 0; c < vals.Length; c++)
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c]))
                {
                    FontWeight = c == 3 ? FontWeights.Bold : FontWeights.Normal,
                    TextAlignment = c == 4 ? TextAlignment.Right : TextAlignment.Center,
                    Margin = new Thickness(5, 6, 5, 6)
                })
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }
            bg.Rows.Add(row);
        }
        table.RowGroups.Add(bg);
        doc.Blocks.Add(table);

        var total = list.Sum(e => e.Amount);
        doc.Blocks.Add(new Paragraph(new Run($"إجمالي المصروفات ({list.Count.ToString(Inv)} سند): {MediaHelper.FormatAmount(total, settings.CurrencySymbol)}"))
        {
            FontSize = 15,
            FontWeight = FontWeights.Black,
            Foreground = new SolidColorBrush(Color.FromRgb(180, 29, 45)),
            TextAlignment = TextAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(253, 236, 236)),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 14, 0, 0)
        });

        AddRestaurantA4Signatures(doc);
        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildExpenseCategoryA4Document(string category, List<Expense> list, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();
        string rangeLabel = (fromDate.HasValue || toDate.HasValue)
            ? $"الفترة الزمنية: من {(fromDate?.ToString("dd/MM/yyyy", Inv) ?? "-")} إلى {(toDate?.ToString("dd/MM/yyyy", Inv) ?? "-")}"
            : "الفترة الزمنية: كل السجلات المحددة";
        AddRestaurantA4Header(doc, $"كشف مصروفات بند: «{category}»", $"عدد السجلات: {list.Count.ToString(Inv)}", rangeLabel);

        var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
        var headerBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));

        // Monthly breakdown summary first
        var monthlyGroups = list
            .GroupBy(e => e.ExpenseDate.ToString("yyyy-MM", Inv))
            .OrderByDescending(g => g.Key)
            .ToList();

        if (monthlyGroups.Count > 0)
        {
            doc.Blocks.Add(new Paragraph(new Run("ملخص المصروفات حسب الأشهر:"))
            {
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(70, 29, 107)),
                Margin = new Thickness(0, 0, 0, 6)
            });

            var mTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 14) };
            mTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
            mTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
            mTable.Columns.Add(new TableColumn { Width = new GridLength(240) });

            var mhRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(227, 216, 243)) };
            foreach (var h in new[] { "الشهر", "عدد العمليات", "إجمالي الشهر" })
            {
                mhRow.Cells.Add(new TableCell(new Paragraph(new Run(h))
                {
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(6)
                }));
            }
            var mhg = new TableRowGroup();
            mhg.Rows.Add(mhRow);
            mTable.RowGroups.Add(mhg);

            var mbg = new TableRowGroup();
            foreach (var grp in monthlyGroups)
            {
                var r = new TableRow();
                r.Cells.Add(new TableCell(new Paragraph(new Run(grp.Key)) { TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold, Margin = new Thickness(5) }));
                r.Cells.Add(new TableCell(new Paragraph(new Run(grp.Count().ToString(Inv))) { TextAlignment = TextAlignment.Center, Margin = new Thickness(5) }));
                r.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(grp.Sum(x => x.Amount), settings.CurrencySymbol)))
                {
                    TextAlignment = TextAlignment.Center,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(5)
                }));
                mbg.Rows.Add(r);
            }
            mTable.RowGroups.Add(mbg);
            doc.Blocks.Add(mTable);
        }

        // Full Entries Table
        doc.Blocks.Add(new Paragraph(new Run($"التفاصيل الكاملة لبند «{category}»:"))
        {
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(70, 29, 107)),
            Margin = new Thickness(0, 0, 0, 6)
        });

        var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
        table.Columns.Add(new TableColumn { Width = new GridLength(45) });
        table.Columns.Add(new TableColumn { Width = new GridLength(120) });
        table.Columns.Add(new TableColumn { Width = new GridLength(125) });
        table.Columns.Add(new TableColumn { Width = new GridLength(305) });
        table.Columns.Add(new TableColumn { Width = new GridLength(125) });

        var hRow = new TableRow { Background = headerBg };
        var headers = new[] { "م", "التاريخ", "المبلغ", "البيان", "المسجل" };
        for (int i = 0; i < headers.Length; i++)
        {
            hRow.Cells.Add(new TableCell(new Paragraph(new Run(headers[i]))
            {
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = i == 3 ? TextAlignment.Right : TextAlignment.Center,
                Margin = new Thickness(6, 8, 6, 8)
            }));
        }
        var hg = new TableRowGroup();
        hg.Rows.Add(hRow);
        table.RowGroups.Add(hg);

        var bg = new TableRowGroup();
        for (int i = 0; i < list.Count; i++)
        {
            var ex = list[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : altRowBg };
            string[] vals =
            [
                (i + 1).ToString(Inv),
                ex.ExpenseDate.ToString("dd/MM/yyyy", Inv),
                MediaHelper.FormatAmount(ex.Amount, settings.CurrencySymbol),
                string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description,
                ex.UserName
            ];
            for (int c = 0; c < vals.Length; c++)
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c]))
                {
                    FontWeight = c == 2 ? FontWeights.Bold : FontWeights.Normal,
                    TextAlignment = c == 3 ? TextAlignment.Right : TextAlignment.Center,
                    Margin = new Thickness(5, 6, 5, 6)
                })
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }
            bg.Rows.Add(row);
        }
        table.RowGroups.Add(bg);
        doc.Blocks.Add(table);

        var total = list.Sum(e => e.Amount);
        string periodSuffix = (fromDate.HasValue || toDate.HasValue)
            ? $" ({(fromDate?.ToString("dd/MM/yyyy", Inv) ?? "-")} - {(toDate?.ToString("dd/MM/yyyy", Inv) ?? "-")})"
            : string.Empty;
        doc.Blocks.Add(new Paragraph(new Run($"إجمالي مصروفات «{category}»{periodSuffix}: {MediaHelper.FormatAmount(total, settings.CurrencySymbol)}"))
        {
            FontSize = 15,
            FontWeight = FontWeights.Black,
            Foreground = new SolidColorBrush(Color.FromRgb(70, 29, 107)),
            TextAlignment = TextAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 14, 0, 0)
        });

        AddRestaurantA4Signatures(doc);
        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildEmployeeVoucherA4Document(EmployeeTransaction tx)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();
        AddRestaurantA4Header(doc, "سند صرف / حركة مالية للموظف", $"رقم السند: EMP-{tx.EmployeeTransactionId.ToString("D6", Inv)}");

        var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
        var labelBg = new SolidColorBrush(Color.FromRgb(243, 236, 249));
        var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));

        // Details Box Table
        var infoTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1.2), Margin = new Thickness(0, 4, 0, 16) };
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(220) });
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(500) });

        void AddInfoRow(string label, string value, bool highlight = false)
        {
            var r = new TableRow();
            r.Cells.Add(new TableCell(new Paragraph(new Run(label))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = purpleDark,
                Margin = new Thickness(10, 8, 10, 8)
            })
            {
                Background = labelBg,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, 0.8)
            });

            r.Cells.Add(new TableCell(new Paragraph(new Run(value))
            {
                FontWeight = highlight ? FontWeights.Black : FontWeights.SemiBold,
                FontSize = highlight ? 15 : 13,
                Margin = new Thickness(10, 8, 10, 8)
            })
            {
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 0, 0.8)
            });
            var rg = new TableRowGroup();
            rg.Rows.Add(r);
            infoTable.RowGroups.Add(rg);
        }

        AddInfoRow("اسم الموظف:", tx.EmployeeName, true);
        AddInfoRow("نوع العملية:", tx.TransactionType, true);
        AddInfoRow("مبلغ العملية الحالية:", MediaHelper.FormatAmount(tx.Amount, settings.CurrencySymbol), true);
        AddInfoRow("الراتب / السعر المتفق عليه:", MediaHelper.FormatAmount(tx.AgreedSalary, settings.CurrencySymbol));
        AddInfoRow("طريقة الدفع:", string.IsNullOrWhiteSpace(tx.PaymentMethod) ? "نقدي" : tx.PaymentMethod);
        AddInfoRow("الشهر:", string.IsNullOrWhiteSpace(tx.BillingMonth) ? tx.TransactionDate.ToString("yyyy-MM", Inv) : tx.BillingMonth);
        AddInfoRow("التاريخ:", tx.TransactionDate.ToString("dd/MM/yyyy", Inv));
        AddInfoRow("الوقت:", tx.TransactionDate.ToString("HH:mm:ss", Inv));
        AddInfoRow("البيان / التفاصيل:", string.IsNullOrWhiteSpace(tx.Notes) ? "-" : tx.Notes);
        AddInfoRow("المسؤول / المحاسب:", tx.CreatedBy);

        doc.Blocks.Add(infoTable);

        // Cumulative Totals Summary Card
        doc.Blocks.Add(new Paragraph(new Run("ملخص رصيد وحساب الموظف بعد العملية:"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = purpleDark,
            Margin = new Thickness(0, 0, 0, 8)
        });

        var sumTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1.2) };
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(180) });
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(180) });
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(180) });
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(180) });

        var shRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(91, 44, 131)) };
        foreach (var h in new[] { "إجمالي السلف", "إجمالي الخصومات", "إجمالي المكافآت", "الرصيد المتبقي له" })
        {
            shRow.Cells.Add(new TableCell(new Paragraph(new Run(h))
            {
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(8)
            }));
        }
        var shg = new TableRowGroup();
        shg.Rows.Add(shRow);
        sumTable.RowGroups.Add(shg);

        bool isCredit = tx.NetBalance >= 0m;
        var netColor = isCredit
            ? new SolidColorBrush(Color.FromRgb(20, 90, 40))
            : new SolidColorBrush(Color.FromRgb(180, 29, 45));

        var svRow = new TableRow { Background = Brushes.White };
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(tx.TotalAdvances, settings.CurrencySymbol)))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.Black,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(10)
        }));
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(tx.TotalDeductions, settings.CurrencySymbol)))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.Black,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(10)
        }));
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(tx.TotalBonuses, settings.CurrencySymbol)))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.Black,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(10)
        }));
        svRow.Cells.Add(new TableCell(new Paragraph(new Run($"{MediaHelper.FormatAmount(Math.Abs(tx.NetBalance), settings.CurrencySymbol)} ({tx.BalanceStatus})"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Black,
            Foreground = netColor,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(10)
        }));

        var svg = new TableRowGroup();
        svg.Rows.Add(svRow);
        sumTable.RowGroups.Add(svg);
        doc.Blocks.Add(sumTable);

        // Signatures Area
        AddRestaurantA4Signatures(doc, "توقيع الموظف المستلم", "توقيع الإدارة / المحاسب");

        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildExpenseVoucherA4Document(Expense ex)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();
        string txNo = $"EXP-{ex.ExpenseId.ToString("D5", Inv)}";
        AddRestaurantA4Header(doc, "سند صرف", $"رقم المعاملة: {txNo}",
            $"التاريخ: {ex.ExpenseDate.ToString("dd/MM/yyyy", Inv)} — الوقت: {ex.ExpenseDate.ToString("HH:mm:ss", Inv)}");

        var borderBrush = new SolidColorBrush(Color.FromRgb(175, 160, 198));
        var labelBg = new SolidColorBrush(Color.FromRgb(243, 236, 249));
        var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));

        var infoTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1.2), Margin = new Thickness(0, 4, 0, 16) };
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(220) });
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(500) });

        void AddRow(string label, string value, bool highlight = false)
        {
            var r = new TableRow();
            r.Cells.Add(new TableCell(new Paragraph(new Run(label))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = purpleDark,
                Margin = new Thickness(10, 8, 10, 8)
            })
            {
                Background = labelBg,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, 0.8)
            });

            r.Cells.Add(new TableCell(new Paragraph(new Run(value))
            {
                FontWeight = highlight ? FontWeights.Black : FontWeights.SemiBold,
                FontSize = highlight ? 15 : 13,
                Foreground = Brushes.Black,
                Margin = new Thickness(10, 8, 10, 8)
            })
            {
                Background = Brushes.White,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 0, 0.8)
            });
            var rg = new TableRowGroup();
            rg.Rows.Add(r);
            infoTable.RowGroups.Add(rg);
        }

        AddRow("رقم المعاملة:", txNo, true);
        AddRow("نوع المصروف:", string.IsNullOrWhiteSpace(ex.SubType) || ex.SubType == ex.Category ? ex.Category : $"{ex.Category} — {ex.SubType}", true);
        AddRow("اسم المستلم / الجهة:", string.IsNullOrWhiteSpace(ex.RecipientName) ? "جهة الصرف المباشر" : ex.RecipientName, true);
        AddRow("المبلغ المصروف:", MediaHelper.FormatAmount(ex.Amount, settings.CurrencySymbol), true);
        AddRow("طريقة الدفع:", string.IsNullOrWhiteSpace(ex.PaymentMethod) ? "نقدي" : ex.PaymentMethod);
        if (!string.IsNullOrWhiteSpace(ex.BillingMonth))
            AddRow("الشهر:", ex.BillingMonth);
        if (!string.IsNullOrWhiteSpace(ex.ReferenceNo))
            AddRow("رقم العداد / الاشتراك / المرجع:", ex.ReferenceNo);
        AddRow("التاريخ والوقت:", $"{ex.ExpenseDate.ToString("dd/MM/yyyy", Inv)} — {ex.ExpenseDate.ToString("HH:mm:ss", Inv)}");
        AddRow("البيان / التفاصيل:", string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description);
        AddRow("المستخدم:", ex.UserName);

        doc.Blocks.Add(infoTable);

        AddRestaurantA4Signatures(doc, "توقيع المستلم", "توقيع الإدارة / المحاسب");
        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildUnifiedExpensesReportA4Document(List<UnifiedExpenseRow> rows, DateTime? from, DateTime? to)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();
        string range = (from.HasValue || to.HasValue)
            ? $"الفترة الزمنية: من {(from?.ToString("dd/MM/yyyy", Inv) ?? "-")} إلى {(to?.ToString("dd/MM/yyyy", Inv) ?? "-")}"
            : "الفترة الزمنية: جميع التواريخ المسجلة";
        AddRestaurantA4Header(doc, "تقرير المصروفات الشامل", $"عدد المعاملات: {rows.Count.ToString(Inv)}", range);

        var borderBrush = new SolidColorBrush(Color.FromRgb(185, 170, 210));
        var headerBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));

        var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
        table.Columns.Add(new TableColumn { Width = new GridLength(82) });   // رقم المعاملة
        table.Columns.Add(new TableColumn { Width = new GridLength(82) });   // التاريخ
        table.Columns.Add(new TableColumn { Width = new GridLength(96) });   // النوع
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // الموظف / المستلم
        table.Columns.Add(new TableColumn { Width = new GridLength(145) });  // البيان
        table.Columns.Add(new TableColumn { Width = new GridLength(75) });   // المبلغ
        table.Columns.Add(new TableColumn { Width = new GridLength(65) });   // طريقة الدفع
        table.Columns.Add(new TableColumn { Width = new GridLength(65) });   // المستخدم

        var hRow = new TableRow { Background = headerBg };
        var headers = new[] { "رقم المعاملة", "التاريخ", "النوع", "الموظف/المستلم", "البيان", "المبلغ", "الدفع", "المستخدم" };
        for (int i = 0; i < headers.Length; i++)
        {
            hRow.Cells.Add(new TableCell(new Paragraph(new Run(headers[i]))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                Foreground = Brushes.White,
                TextAlignment = i == 4 ? TextAlignment.Right : TextAlignment.Center,
                Margin = new Thickness(4, 7, 4, 7)
            }));
        }
        var hg = new TableRowGroup();
        hg.Rows.Add(hRow);
        table.RowGroups.Add(hg);

        var bg = new TableRowGroup();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : altRowBg };
            string[] vals =
            [
                r.TxNo,
                r.TransactionDate.ToString("dd/MM/yyyy", Inv),
                string.IsNullOrWhiteSpace(r.SubType) || r.SubType == r.Category ? r.Category : $"{r.Category} ({r.SubType})",
                r.RecipientOrEmployee,
                r.Description,
                MediaHelper.FormatAmount(r.Amount, settings.CurrencySymbol),
                r.PaymentMethod,
                r.UserName
            ];
            for (int c = 0; c < vals.Length; c++)
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c]))
                {
                    FontSize = 10.5,
                    FontWeight = c is 0 or 5 ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = Brushes.Black,
                    TextAlignment = c == 4 ? TextAlignment.Right : TextAlignment.Center,
                    Margin = new Thickness(4, 5, 4, 5)
                })
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }
            bg.Rows.Add(row);
        }
        table.RowGroups.Add(bg);
        doc.Blocks.Add(table);

        var totalPaidOut = rows.Where(r => !(r.Kind == "Employee" && r.SubType == "خصم على الموظف")).Sum(r => r.Amount);
        var salaries = rows.Where(r => r.SubType == "صرف راتب").Sum(r => r.Amount);
        var advances = rows.Where(r => r.SubType == "سلفة على الراتب").Sum(r => r.Amount);
        var deductions = rows.Where(r => r.SubType == "خصم على الموظف").Sum(r => r.Amount);
        var bonuses = rows.Where(r => r.SubType == "صرف مكافأة").Sum(r => r.Amount);

        doc.Blocks.Add(new Paragraph(new Run(
            $"إجمالي المصروفات: {MediaHelper.FormatAmount(totalPaidOut, settings.CurrencySymbol)}   |   " +
            $"الرواتب: {MediaHelper.FormatAmount(salaries, settings.CurrencySymbol)}   |   " +
            $"السلف: {MediaHelper.FormatAmount(advances, settings.CurrencySymbol)}   |   " +
            $"الخصومات: {MediaHelper.FormatAmount(deductions, settings.CurrencySymbol)}   |   " +
            $"المكافآت: {MediaHelper.FormatAmount(bonuses, settings.CurrencySymbol)}"))
        {
            FontSize = 12.5,
            FontWeight = FontWeights.Black,
            Foreground = Brushes.Black,
            TextAlignment = TextAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 14, 0, 0)
        });

        AddRestaurantA4Signatures(doc);
        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildEmployeeStatementA4Document(
        string employeeName,
        List<EmployeeTransaction> txs,
        DateTime? from,
        DateTime? to)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();
        string range = (from.HasValue || to.HasValue)
            ? $"الفترة الزمنية: من {(from?.ToString("dd/MM/yyyy", Inv) ?? "-")} إلى {(to?.ToString("dd/MM/yyyy", Inv) ?? "-")}"
            : "الفترة الزمنية: جميع الحركات المسجلة";
        AddRestaurantA4Header(doc, $"ملف وكشف حساب الموظف: «{employeeName}»", $"عدد الحركات: {txs.Count.ToString(Inv)}", range);

        var borderBrush = new SolidColorBrush(Color.FromRgb(185, 170, 210));
        var headerBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));

        var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
        for (int w = 0; w < 9; w++)
        {
            table.Columns.Add(new TableColumn { Width = new GridLength(w == 2 ? 105 : 76) });
        }

        var hRow = new TableRow { Background = headerBg };
        var headers = new[] { "التاريخ", "الشهر", "العملية", "الراتب", "السلفة", "خصم", "مكافأة", "المصروف", "المتبقي" };
        foreach (var h in headers)
        {
            hRow.Cells.Add(new TableCell(new Paragraph(new Run(h))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 10.5,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(3, 6, 3, 6)
            }));
        }
        var hg = new TableRowGroup();
        hg.Rows.Add(hRow);
        table.RowGroups.Add(hg);

        var bg = new TableRowGroup();
        for (int i = 0; i < txs.Count; i++)
        {
            var tx = txs[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : altRowBg };
            bool isPaid = tx.TransactionType is "صرف راتب" or "مصروف موظف";
            string[] vals =
            [
                tx.TransactionDate.ToString("dd/MM/yyyy", Inv),
                string.IsNullOrWhiteSpace(tx.BillingMonth) ? tx.TransactionDate.ToString("yyyy-MM", Inv) : tx.BillingMonth,
                tx.TransactionType,
                MediaHelper.FormatAmount(tx.AgreedSalary, settings.CurrencySymbol),
                tx.TransactionType == "سلفة على الراتب" ? MediaHelper.FormatAmount(tx.Amount, settings.CurrencySymbol) : "0",
                tx.TransactionType == "خصم على الموظف" ? MediaHelper.FormatAmount(tx.Amount, settings.CurrencySymbol) : "0",
                tx.TransactionType == "صرف مكافأة" ? MediaHelper.FormatAmount(tx.Amount, settings.CurrencySymbol) : "0",
                isPaid ? MediaHelper.FormatAmount(tx.Amount, settings.CurrencySymbol) : "0",
                $"{MediaHelper.FormatAmount(Math.Abs(tx.NetBalance), settings.CurrencySymbol)} ({tx.BalanceStatus})"
            ];
            for (int c = 0; c < vals.Length; c++)
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c]))
                {
                    FontSize = 10,
                    FontWeight = c is 2 or 8 ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = Brushes.Black,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(3, 5, 3, 5)
                })
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }
            bg.Rows.Add(row);
        }
        table.RowGroups.Add(bg);
        doc.Blocks.Add(table);

        decimal agreed = txs.FirstOrDefault()?.AgreedSalary ?? 0m;
        decimal adv = txs.Where(t => t.TransactionType == "سلفة على الراتب").Sum(t => t.Amount);
        decimal ded = txs.Where(t => t.TransactionType == "خصم على الموظف").Sum(t => t.Amount);
        decimal bon = txs.Where(t => t.TransactionType == "صرف مكافأة").Sum(t => t.Amount);
        decimal paid = txs.Where(t => t.TransactionType is "صرف راتب" or "مصروف موظف").Sum(t => t.Amount);
        decimal net = agreed + bon - adv - ded - paid;
        string st = net >= 0m ? "دائن" : "مدين";

        doc.Blocks.Add(new Paragraph(new Run(
            $"الراتب المتفق: {MediaHelper.FormatAmount(agreed, settings.CurrencySymbol)}   |   " +
            $"السلف: {MediaHelper.FormatAmount(adv, settings.CurrencySymbol)}   |   " +
            $"الخصم: {MediaHelper.FormatAmount(ded, settings.CurrencySymbol)}   |   " +
            $"المكافآت: {MediaHelper.FormatAmount(bon, settings.CurrencySymbol)}   |   " +
            $"المصروف: {MediaHelper.FormatAmount(paid, settings.CurrencySymbol)}   |   " +
            $"المتبقي: {MediaHelper.FormatAmount(Math.Abs(net), settings.CurrencySymbol)} ({st})"))
        {
            FontSize = 12,
            FontWeight = FontWeights.Black,
            Foreground = Brushes.Black,
            TextAlignment = TextAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 14, 0, 0)
        });

        AddRestaurantA4Signatures(doc, "توقيع الموظف", "توقيع الإدارة / المحاسب");
        AddRestaurantA4Footer(doc);
        return doc;
    }

    public static FlowDocument BuildCustomerStatementA4Document(
        CustomerSummaryDto customer,
        List<Invoice> invoices,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var settings = AppSession.CurrentSettings;
        var doc = CreateA4BaseDocument();

        string range = (fromDate.HasValue || toDate.HasValue)
            ? $"الفترة الزمنية: من {(fromDate?.ToString("dd/MM/yyyy", Inv) ?? "-")} إلى {(toDate?.ToString("dd/MM/yyyy", Inv) ?? "-")}"
            : "الفترة الزمنية: كل الحركات";
        AddRestaurantA4Header(doc, $"كشف حساب العميل: «{customer.Name}»", $"عدد الفواتير: {invoices.Count.ToString(Inv)}", range);

        var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
        var headerBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var labelBg = new SolidColorBrush(Color.FromRgb(243, 236, 249));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));
        var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));

        // Customer Metadata Box
        var infoTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 14) };
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(160) });
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(200) });
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(160) });
        infoTable.Columns.Add(new TableColumn { Width = new GridLength(200) });

        var infoRow = new TableRow();
        infoRow.Cells.Add(new TableCell(new Paragraph(new Run("اسم العميل:")) { FontWeight = FontWeights.Bold, Foreground = purpleDark, Margin = new Thickness(8, 6, 8, 6) }) { Background = labelBg, BorderBrush = borderBrush, BorderThickness = new Thickness(0, 0, 1, 0) });
        infoRow.Cells.Add(new TableCell(new Paragraph(new Run(customer.Name)) { FontWeight = FontWeights.Bold, Margin = new Thickness(8, 6, 8, 6) }) { BorderBrush = borderBrush, BorderThickness = new Thickness(0, 0, 1, 0) });
        infoRow.Cells.Add(new TableCell(new Paragraph(new Run("رقم الهاتف:")) { FontWeight = FontWeights.Bold, Foreground = purpleDark, Margin = new Thickness(8, 6, 8, 6) }) { Background = labelBg, BorderBrush = borderBrush, BorderThickness = new Thickness(0, 0, 1, 0) });
        infoRow.Cells.Add(new TableCell(new Paragraph(new Run(string.IsNullOrWhiteSpace(customer.Phone) ? "-" : customer.Phone)) { FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 6, 8, 6) }));
        var infoGroup = new TableRowGroup();
        infoGroup.Rows.Add(infoRow);
        infoTable.RowGroups.Add(infoGroup);
        doc.Blocks.Add(infoTable);

        // Invoices Table
        var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
        table.Columns.Add(new TableColumn { Width = new GridLength(40) });   // م
        table.Columns.Add(new TableColumn { Width = new GridLength(125) });  // التاريخ
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // رقم الفاتورة
        table.Columns.Add(new TableColumn { Width = new GridLength(105) });  // طريقة الدفع
        table.Columns.Add(new TableColumn { Width = new GridLength(115) });  // الإجمالي
        table.Columns.Add(new TableColumn { Width = new GridLength(115) });  // المدفوع
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // المتبقي (آجل)

        var hRow = new TableRow { Background = headerBg };
        var headers = new[] { "م", "التاريخ والوقت", "رقم الفاتورة", "طريقة الدفع", "الإجمالي", "المدفوع", "المتبقي" };
        for (int i = 0; i < headers.Length; i++)
        {
            hRow.Cells.Add(new TableCell(new Paragraph(new Run(headers[i]))
            {
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(5, 8, 5, 8)
            }));
        }
        var hg = new TableRowGroup();
        hg.Rows.Add(hRow);
        table.RowGroups.Add(hg);

        var bg = new TableRowGroup();
        for (int i = 0; i < invoices.Count; i++)
        {
            var inv = invoices[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : altRowBg };
            string[] vals =
            [
                (i + 1).ToString(Inv),
                inv.InvoiceDate.ToString("dd/MM/yyyy HH:mm", Inv),
                inv.InvoiceNumber,
                inv.PaymentMethod,
                MediaHelper.FormatAmount(inv.NetTotal, settings.CurrencySymbol),
                MediaHelper.FormatAmount(inv.PaidAmount, settings.CurrencySymbol),
                MediaHelper.FormatAmount(inv.RemainingAmount, settings.CurrencySymbol)
            ];
            for (int c = 0; c < vals.Length; c++)
            {
                var fg = c == 6 && inv.RemainingAmount > 0
                    ? new SolidColorBrush(Color.FromRgb(180, 29, 45))
                    : new SolidColorBrush(Color.FromRgb(36, 20, 56));
                row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c]))
                {
                    FontWeight = c is 2 or 4 or 6 ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = fg,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(4, 6, 4, 6)
                })
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }
            bg.Rows.Add(row);
        }
        table.RowGroups.Add(bg);
        doc.Blocks.Add(table);

        var totalSales = invoices.Sum(i => i.NetTotal);
        var totalPaid = invoices.Sum(i => i.PaidAmount);
        var totalDebt = invoices.Sum(i => i.RemainingAmount);

        var sumTable = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1.2), Margin = new Thickness(0, 14, 0, 0) };
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
        sumTable.Columns.Add(new TableColumn { Width = new GridLength(240) });

        var shRow = new TableRow { Background = labelBg };
        foreach (var h in new[] { "إجمالي الفواتير", "إجمالي المدفوع", "المديونية المتبقية (آجل)" })
        {
            shRow.Cells.Add(new TableCell(new Paragraph(new Run(h))
            {
                FontWeight = FontWeights.Bold,
                Foreground = purpleDark,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(6)
            }));
        }
        var shg = new TableRowGroup();
        shg.Rows.Add(shRow);
        sumTable.RowGroups.Add(shg);

        var svRow = new TableRow { Background = Brushes.White };
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(totalSales, settings.CurrencySymbol))) { FontSize = 14, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Margin = new Thickness(8) }));
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(totalPaid, settings.CurrencySymbol))) { FontSize = 14, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(20, 90, 40)), TextAlignment = TextAlignment.Center, Margin = new Thickness(8) }));
        svRow.Cells.Add(new TableCell(new Paragraph(new Run(MediaHelper.FormatAmount(totalDebt, settings.CurrencySymbol))) { FontSize = 15, FontWeight = FontWeights.Black, Foreground = totalDebt > 0 ? new SolidColorBrush(Color.FromRgb(180, 29, 45)) : new SolidColorBrush(Color.FromRgb(20, 90, 40)), TextAlignment = TextAlignment.Center, Margin = new Thickness(8) }));
        var svg = new TableRowGroup();
        svg.Rows.Add(svRow);
        sumTable.RowGroups.Add(svg);
        doc.Blocks.Add(sumTable);

        AddRestaurantA4Signatures(doc, "توقيع العميل", "توقيع الإدارة / المحاسب");
        AddRestaurantA4Footer(doc);
        return doc;
    }
}
