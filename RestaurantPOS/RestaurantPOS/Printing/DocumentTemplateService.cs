using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using RestaurantPOS.Models;
using RestaurantPOS.Services;

namespace RestaurantPOS.Printing;

/// <summary>
/// Unified Vector A4 Document & Statement Engine (210mm x 297mm, RTL Arabic).
/// Renders ALL statements, vouchers, and A4 reports with a unified Navy / Sky Blue / Metallic Gold visual template
/// driven by live SQLite Settings — completely independent from ThermalReceiptService (Cashier 58mm/80mm receipts).
/// </summary>
public static class DocumentTemplateService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // Color Palette inspired by the unified Navy + Sky Blue + Gold visual design
    private static readonly Color NavyDeepColor = Color.FromRgb(13, 45, 98);       // #0D2D62
    private static readonly Color NavyAccentColor = Color.FromRgb(21, 66, 134);    // #154286
    private static readonly Color SkyPillColor = Color.FromRgb(230, 240, 250);     // #E6F0FA
    private static readonly Color SkyAltRowColor = Color.FromRgb(237, 244, 252);   // #EDF4FC
    private static readonly Color SkyBorderColor = Color.FromRgb(191, 212, 238);   // #BFD4EE
    private static readonly Color GoldPrimaryColor = Color.FromRgb(217, 164, 52);  // #D9A434
    private static readonly Color GoldLightColor = Color.FromRgb(247, 217, 126);   // #F7D97E
    private static readonly Color GoldSoftFill = Color.FromRgb(250, 216, 118);     // #FAD876
    private static readonly Color TextDarkColor = Color.FromRgb(17, 36, 68);       // #112444
    private static readonly Color DangerColor = Color.FromRgb(180, 29, 45);        // #B41D2D

    private static SolidColorBrush BrushOf(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static LinearGradientBrush NavyGradientBrush()
    {
        var g = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        g.GradientStops.Add(new GradientStop(NavyAccentColor, 0));
        g.GradientStops.Add(new GradientStop(NavyDeepColor, 0.55));
        g.GradientStops.Add(new GradientStop(Color.FromRgb(9, 32, 74), 1));
        g.Freeze();
        return g;
    }

    private static LinearGradientBrush GoldGradientBrush()
    {
        var g = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        g.GradientStops.Add(new GradientStop(Color.FromRgb(194, 138, 30), 0));
        g.GradientStops.Add(new GradientStop(GoldLightColor, 0.5));
        g.GradientStops.Add(new GradientStop(GoldPrimaryColor, 1));
        g.Freeze();
        return g;
    }

    public static FlowDocument BuildA4Document(DocumentRenderRequest request, Setting? settingsOverride = null)
    {
        var settings = settingsOverride ?? AppSession.CurrentSettings ?? new Setting();
        var navyBrush = BrushOf(NavyDeepColor);
        var navyGrad = NavyGradientBrush();
        var goldBrush = BrushOf(GoldPrimaryColor);
        var goldGrad = GoldGradientBrush();
        var skyPillBrush = BrushOf(SkyPillColor);
        var skyAltBrush = BrushOf(SkyAltRowColor);
        var textDarkBrush = BrushOf(TextDarkColor);
        var dangerBrush = BrushOf(DangerColor);

        var doc = new FlowDocument
        {
            FlowDirection = FlowDirection.RightToLeft,
            PageWidth = 793.7,
            PageHeight = 1122.5,
            ColumnWidth = 721.7,
            PagePadding = new Thickness(36, 26, 36, 26),
            FontFamily = new FontFamily("Segoe UI, Tahoma"),
            FontSize = 11.5,
            Background = Brushes.White,
            Foreground = textDarkBrush
        };

        // 1. Top Curved Navy & Gold Vector Ribbon + Header Zone
        doc.Blocks.Add(new BlockUIContainer(BuildTopAccentSwoosh(navyGrad, goldGrad)));
        doc.Blocks.Add(new BlockUIContainer(BuildHeaderCard(request, settings, navyBrush, navyGrad, goldBrush, goldGrad, skyPillBrush)));

        // 2. Optional Key-Value Detail Section (used cleanly for Vouchers or Summary Strips)
        var visibleDetails = request.DetailFields
            .Where(f => !string.IsNullOrWhiteSpace(f.Value) && IsFieldVisible(request.Type, f.Key, settings))
            .ToList();

        if (visibleDetails.Count > 0)
        {
            doc.Blocks.Add(BuildDetailsTable(visibleDetails, navyBrush, goldBrush, skyPillBrush, textDarkBrush));
        }

        // 3. Main Ledger / Statement Table (Columns + Rows)
        if (request.Columns.Count > 0)
        {
            doc.Blocks.Add(BuildMainDataTable(request, navyGrad, navyBrush, goldBrush, skyAltBrush, textDarkBrush, dangerBrush));
        }

        // 4. Totals Summary Card (Navy Labels + Gold Grand Total Row)
        if (request.Totals.Count > 0)
        {
            doc.Blocks.Add(BuildTotalsCard(request.Totals, navyBrush, goldBrush, goldGrad, skyPillBrush, textDarkBrush));
        }

        // 5. Optional Notes Box
        if (settings.DocShowNotes && !string.IsNullOrWhiteSpace(request.Notes))
        {
            doc.Blocks.Add(new BlockUIContainer(BuildNotesCard(request.Notes, navyBrush, goldBrush, skyPillBrush, textDarkBrush)));
        }

        // 6. Optional Signatures + Deterministic Vector QR Code + Optional Prepared-By Line
        bool showSigOrQr = settings.DocShowSignature || settings.DocShowQrCode || (settings.DocShowUsername && !string.IsNullOrWhiteSpace(request.CreatedBy));
        if (showSigOrQr)
        {
            doc.Blocks.Add(new BlockUIContainer(BuildSignaturesAndQrBlock(request, settings, navyBrush, goldBrush, textDarkBrush)));
        }

        // 7. Closing Phrase Flanked by Golden Lines & Dots + Custom Footer Note
        doc.Blocks.Add(new BlockUIContainer(BuildClosingPhraseBlock(settings, navyBrush, goldBrush)));

        // 8. Bottom Navy + Gold Curved Footer Bar (Phone & Address)
        doc.Blocks.Add(new BlockUIContainer(BuildBottomFooterBar(settings, navyGrad, goldGrad, goldBrush)));

        return doc;
    }

    private static bool IsFieldVisible(DocumentType docType, string fieldKey, Setting settings)
    {
        if (fieldKey.Equals("DocNo", StringComparison.OrdinalIgnoreCase) && !settings.DocShowDocumentNumber)
            return false;
        if (fieldKey.Equals("Date", StringComparison.OrdinalIgnoreCase) && !settings.DocShowDate)
            return false;
        if (fieldKey.Equals("Username", StringComparison.OrdinalIgnoreCase) && !settings.DocShowUsername)
            return false;
        return AppSession.IsDocFieldEnabled(docType, fieldKey, settings);
    }

    private static UIElement BuildTopAccentSwoosh(Brush navyGrad, Brush goldGrad)
    {
        var canvas = new Canvas
        {
            Width = 721,
            Height = 26,
            Margin = new Thickness(0, 0, 0, 4),
            ClipToBounds = true
        };

        var navyWave = new Path
        {
            Fill = navyGrad,
            Data = Geometry.Parse("M 0,0 L 721,0 L 721,8 C 520,24 220,4 0,20 Z")
        };
        var goldLine = new Path
        {
            Stroke = goldGrad,
            StrokeThickness = 3.2,
            Data = Geometry.Parse("M 0,20 C 220,4 520,24 721,8")
        };

        canvas.Children.Add(navyWave);
        canvas.Children.Add(goldLine);
        return canvas;
    }

    private static UIElement BuildHeaderCard(
        DocumentRenderRequest req,
        Setting settings,
        Brush navyBrush,
        Brush navyGrad,
        Brush goldBrush,
        Brush goldGrad,
        Brush skyPillBrush)
    {
        var headerGrid = new Grid { Margin = new Thickness(0, 2, 0, 14) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });

        // Right Column (RTL Start — Brand Logo + Restaurant Name + Gold-Flanked Subtitle)
        var brandStack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (settings.DocShowLogo)
        {
            var logoImg = MediaHelper.LoadSafeImage(settings.LogoPath, MediaHelper.DefaultLogoPath, settings.LogoBase64);
            if (logoImg != null)
            {
                var outerRing = new Border
                {
                    Width = 78,
                    Height = 78,
                    CornerRadius = new CornerRadius(39),
                    BorderBrush = goldGrad,
                    BorderThickness = new Thickness(3),
                    Background = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 6),
                    Padding = new Thickness(2)
                };
                var innerRing = new Border
                {
                    CornerRadius = new CornerRadius(35),
                    BorderBrush = navyBrush,
                    BorderThickness = new Thickness(2),
                    ClipToBounds = true,
                    Child = new Image
                    {
                        Source = logoImg,
                        Stretch = Stretch.UniformToFill
                    }
                };
                outerRing.Child = innerRing;
                brandStack.Children.Add(outerRing);
            }
        }

        var restName = string.IsNullOrWhiteSpace(settings.RestaurantName) ? "مطعم السعيد" : settings.RestaurantName.Trim();
        brandStack.Children.Add(new TextBlock
        {
            Text = restName,
            FontSize = 23,
            FontWeight = FontWeights.Black,
            Foreground = navyBrush,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        var subText = !string.IsNullOrWhiteSpace(req.SubtitleOverride)
            ? req.SubtitleOverride.Trim()
            : (string.IsNullOrWhiteSpace(settings.Subtitle) ? "للمأكولات الشهية" : settings.Subtitle.Trim());

        if (!string.IsNullOrWhiteSpace(subText))
        {
            var subRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            subRow.Children.Add(new Border { Width = 34, Height = 2, Background = goldBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            subRow.Children.Add(new TextBlock
            {
                Text = subText,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = goldBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            subRow.Children.Add(new Border { Width = 34, Height = 2, Background = goldBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
            brandStack.Children.Add(subRow);
        }

        Grid.SetColumn(brandStack, 0);
        headerGrid.Children.Add(brandStack);

        // Left Column (RTL End — Navy+Gold Title Pill + Metadata Sky-Blue Pills)
        var leftStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };

        var resolvedTitle = !string.IsNullOrWhiteSpace(req.DocumentTitle)
            ? req.DocumentTitle.Trim()
            : (!string.IsNullOrWhiteSpace(settings.DocumentTitle) ? settings.DocumentTitle.Trim() : DocumentFieldCatalog.GetArabicName(req.Type));

        var pillBorder = new Border
        {
            Background = navyGrad,
            BorderBrush = goldGrad,
            BorderThickness = new Thickness(2.2),
            CornerRadius = new CornerRadius(24),
            Padding = new Thickness(18, 9, 18, 9),
            Margin = new Thickness(0, 0, 0, 10)
        };
        var pillInner = new Grid();
        pillInner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pillInner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleText = new TextBlock
        {
            Text = resolvedTitle,
            FontSize = 20,
            FontWeight = FontWeights.Black,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetColumn(titleText, 0);
        pillInner.Children.Add(titleText);

        var pillIcon = CreateVectorIcon("doc", Brushes.White, 22);
        pillIcon.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(pillIcon, 1);
        pillInner.Children.Add(pillIcon);

        pillBorder.Child = pillInner;
        leftStack.Children.Add(pillBorder);

        // Build filtered metadata pills (zero gaps if hidden/empty)
        var pillsToRender = new List<DocumentFieldItem>();

        foreach (var item in req.PartyFields)
        {
            if (!string.IsNullOrWhiteSpace(item.Value) && IsFieldVisible(req.Type, item.Key, settings))
                pillsToRender.Add(item);
        }

        if (settings.DocShowDocumentNumber && !string.IsNullOrWhiteSpace(req.DocumentNumber)
            && !pillsToRender.Any(p => p.Key.Equals("AccountNo", StringComparison.OrdinalIgnoreCase) || p.Key.Equals("DocNo", StringComparison.OrdinalIgnoreCase)))
        {
            pillsToRender.Add(new DocumentFieldItem("DocNo", "رقم المستند:", req.DocumentNumber, IconKind: "card"));
        }

        if (IsFieldVisible(req.Type, "Period", settings) && !string.IsNullOrWhiteSpace(req.PeriodText)
            && !pillsToRender.Any(p => p.Key.Equals("Period", StringComparison.OrdinalIgnoreCase)))
        {
            pillsToRender.Add(new DocumentFieldItem("Period", "الفترة:", req.PeriodText, IconKind: "calendar"));
        }

        if (settings.DocShowDate && !pillsToRender.Any(p => p.Key.Equals("Date", StringComparison.OrdinalIgnoreCase)))
        {
            pillsToRender.Add(new DocumentFieldItem("Date", "التاريخ:", AppSession.FormatArabicDateTime12H(req.DocumentDate), IconKind: "calendar"));
        }

        foreach (var f in pillsToRender)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var labelPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            labelPanel.Children.Add(CreateVectorIcon(f.IconKind ?? "badge", navyBrush, 14));
            labelPanel.Children.Add(new TextBlock
            {
                Text = f.Label.EndsWith(':') ? f.Label : f.Label + ":",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = navyBrush,
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(labelPanel, 0);
            row.Children.Add(labelPanel);

            var valuePill = new Border
            {
                Background = skyPillBrush,
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(12, 4, 12, 4),
                Child = new TextBlock
                {
                    Text = f.Value,
                    FontSize = 11.5,
                    FontWeight = f.Highlight ? FontWeights.Black : FontWeights.Bold,
                    Foreground = BrushOf(TextDarkColor),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            };
            Grid.SetColumn(valuePill, 2);
            row.Children.Add(valuePill);

            leftStack.Children.Add(row);
        }

        Grid.SetColumn(leftStack, 2);
        headerGrid.Children.Add(leftStack);

        return headerGrid;
    }

    private static Table BuildDetailsTable(
        List<DocumentFieldItem> fields,
        Brush navyBrush,
        Brush goldBrush,
        Brush skyPillBrush,
        Brush textDarkBrush)
    {
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = goldBrush,
            BorderThickness = new Thickness(1.5),
            Margin = new Thickness(0, 0, 0, 12)
        };
        table.Columns.Add(new TableColumn { Width = new GridLength(210) });
        table.Columns.Add(new TableColumn { Width = new GridLength(510) });

        var group = new TableRowGroup();
        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            var row = new TableRow { Background = i % 2 == 0 ? Brushes.White : BrushOf(SkyAltRowColor) };

            row.Cells.Add(new TableCell(new Paragraph(new Run(f.Label.EndsWith(':') ? f.Label : f.Label + ":"))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Foreground = navyBrush,
                Margin = new Thickness(10, 6, 10, 6)
            })
            {
                Background = skyPillBrush,
                BorderBrush = BrushOf(SkyBorderColor),
                BorderThickness = new Thickness(0, 0, 1, 0.8)
            });

            row.Cells.Add(new TableCell(new Paragraph(new Run(f.Value))
            {
                FontWeight = f.Highlight ? FontWeights.Black : FontWeights.SemiBold,
                FontSize = f.Highlight ? 13 : 11.5,
                Foreground = textDarkBrush,
                Margin = new Thickness(10, 6, 10, 6)
            })
            {
                BorderBrush = BrushOf(SkyBorderColor),
                BorderThickness = new Thickness(0, 0, 0, 0.8)
            });

            group.Rows.Add(row);
        }
        table.RowGroups.Add(group);
        return table;
    }

    private static Table BuildMainDataTable(
        DocumentRenderRequest req,
        Brush navyGrad,
        Brush navyBrush,
        Brush goldBrush,
        Brush skyAltBrush,
        Brush textDarkBrush,
        Brush dangerBrush)
    {
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = goldBrush,
            BorderThickness = new Thickness(1.6),
            Margin = new Thickness(0, 0, 0, 12)
        };

        double totalReqWidth = req.Columns.Sum(c => c.Width);
        double scale = totalReqWidth > 0 ? 720.0 / totalReqWidth : 1.0;

        foreach (var col in req.Columns)
            table.Columns.Add(new TableColumn { Width = new GridLength(Math.Max(34, col.Width * scale)) });

        // Navy Header Row
        var hGroup = new TableRowGroup();
        var hRow = new TableRow { Background = navyGrad };
        foreach (var col in req.Columns)
        {
            Block cellBlock;
            if (!string.IsNullOrWhiteSpace(col.IconKind))
            {
                var sp = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = col.Alignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                sp.Children.Add(new TextBlock
                {
                    Text = col.Header,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    VerticalAlignment = VerticalAlignment.Center
                });
                var icon = CreateVectorIcon(col.IconKind, BrushOf(GoldLightColor), 13);
                icon.Margin = new Thickness(5, 0, 0, 0);
                sp.Children.Add(icon);

                cellBlock = new BlockUIContainer(new Border
                {
                    Padding = new Thickness(5, 7, 5, 7),
                    Child = sp
                });
            }
            else
            {
                cellBlock = new Paragraph(new Run(col.Header))
                {
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    Foreground = Brushes.White,
                    TextAlignment = col.Alignment,
                    Margin = new Thickness(5, 7, 5, 7)
                };
            }

            hRow.Cells.Add(new TableCell(cellBlock)
            {
                BorderBrush = goldBrush,
                BorderThickness = new Thickness(0, 0, 0.5, 1.5)
            });
        }
        hGroup.Rows.Add(hRow);
        table.RowGroups.Add(hGroup);

        // Body Rows with Sky-Blue Alternation
        var bGroup = new TableRowGroup();
        for (int rIdx = 0; rIdx < req.Rows.Count; rIdx++)
        {
            var r = req.Rows[rIdx];
            var row = new TableRow
            {
                Background = r.IsHighlighted
                    ? BrushOf(GoldSoftFill)
                    : (rIdx % 2 == 0 ? Brushes.White : skyAltBrush)
            };

            for (int cIdx = 0; cIdx < req.Columns.Count; cIdx++)
            {
                var colDef = req.Columns[cIdx];
                var cellText = cIdx < r.Cells.Count ? r.Cells[cIdx] : string.Empty;
                var isAlert = r.AlertColumnIndex == cIdx;

                row.Cells.Add(new TableCell(new Paragraph(new Run(cellText))
                {
                    FontSize = 10.8,
                    FontWeight = (r.IsHighlighted || isAlert || cIdx == 0) ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isAlert ? dangerBrush : (r.IsHighlighted ? navyBrush : textDarkBrush),
                    TextAlignment = colDef.Alignment,
                    Margin = new Thickness(5, 5, 5, 5)
                })
                {
                    BorderBrush = navyBrush,
                    BorderThickness = new Thickness(0, 0, 0.6, 0.4)
                });
            }
            bGroup.Rows.Add(row);
        }

        if (req.Rows.Count == 0)
        {
            var emptyRow = new TableRow { Background = Brushes.White };
            emptyRow.Cells.Add(new TableCell(new Paragraph(new Run("لا توجد حركات تفصيلية ضمن النطاق المحدد."))
            {
                FontStyle = FontStyles.Italic,
                Foreground = BrushOf(Color.FromRgb(100, 116, 139)),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(8, 12, 8, 12)
            })
            {
                ColumnSpan = req.Columns.Count
            });
            bGroup.Rows.Add(emptyRow);
        }

        table.RowGroups.Add(bGroup);
        return table;
    }

    private static Table BuildTotalsCard(
        List<DocumentTotalItem> totals,
        Brush navyBrush,
        Brush goldBrush,
        Brush goldGrad,
        Brush skyPillBrush,
        Brush textDarkBrush)
    {
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = navyBrush,
            BorderThickness = new Thickness(1.2),
            Margin = new Thickness(95, 2, 95, 12)
        };
        table.Columns.Add(new TableColumn { Width = new GridLength(250) });
        table.Columns.Add(new TableColumn { Width = new GridLength(280) });

        var group = new TableRowGroup();
        foreach (var item in totals)
        {
            if (item.IsGrandTotal)
            {
                var row = new TableRow { Background = goldGrad };
                var lblStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                lblStack.Children.Add(CreateVectorIcon("scale", navyBrush, 16));
                lblStack.Children.Add(new TextBlock
                {
                    Text = item.Label,
                    FontSize = 13,
                    FontWeight = FontWeights.Black,
                    Foreground = navyBrush,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });

                row.Cells.Add(new TableCell(new BlockUIContainer(new Border
                {
                    Padding = new Thickness(8, 7, 8, 7),
                    Child = lblStack
                }))
                {
                    BorderBrush = navyBrush,
                    BorderThickness = new Thickness(0, 1, 1, 0)
                });

                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Value))
                {
                    FontSize = 14,
                    FontWeight = FontWeights.Black,
                    Foreground = navyBrush,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(8, 7, 8, 7)
                })
                {
                    BorderBrush = navyBrush,
                    BorderThickness = new Thickness(0, 1, 0, 0)
                });
                group.Rows.Add(row);
            }
            else
            {
                var row = new TableRow { Background = BrushOf(Color.FromRgb(245, 249, 255)) };
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Label))
                {
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(8, 6, 8, 6)
                })
                {
                    Background = navyBrush,
                    BorderBrush = BrushOf(Color.FromRgb(38, 82, 154)),
                    BorderThickness = new Thickness(0, 0, 1, 0.8)
                });

                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Value))
                {
                    FontSize = 12.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = textDarkBrush,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(8, 6, 8, 6)
                })
                {
                    Background = skyPillBrush,
                    BorderBrush = BrushOf(SkyBorderColor),
                    BorderThickness = new Thickness(0, 0, 0, 0.8)
                });
                group.Rows.Add(row);
            }
        }
        table.RowGroups.Add(group);
        return table;
    }

    private static UIElement BuildNotesCard(string notes, Brush navyBrush, Brush goldBrush, Brush skyPillBrush, Brush textDarkBrush)
    {
        return new Border
        {
            Background = skyPillBrush,
            BorderBrush = goldBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(0, 0, 0, 10),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "ملاحظات والبيان:",
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = navyBrush,
                        Margin = new Thickness(0, 0, 0, 2)
                    },
                    new TextBlock
                    {
                        Text = notes,
                        FontSize = 11,
                        Foreground = textDarkBrush,
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            }
        };
    }

    private static UIElement BuildSignaturesAndQrBlock(
        DocumentRenderRequest req,
        Setting settings,
        Brush navyBrush,
        Brush goldBrush,
        Brush textDarkBrush)
    {
        var grid = new Grid { Margin = new Thickness(0, 8, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

        if (settings.DocShowUsername && !string.IsNullOrWhiteSpace(req.CreatedBy))
        {
            leftInfo.Children.Add(new TextBlock
            {
                Text = $"أُعدّ بواسطة: {req.CreatedBy}",
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushOf(Color.FromRgb(71, 85, 105)),
                Margin = new Thickness(0, 0, 0, 8)
            });
        }

        if (settings.DocShowSignature)
        {
            var sigGrid = new Grid();
            sigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            sigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var sigRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sigRight.Children.Add(new TextBlock { Text = req.RightSignatureLabel, FontWeight = FontWeights.Bold, FontSize = 11, Foreground = navyBrush, HorizontalAlignment = HorizontalAlignment.Center });
            sigRight.Children.Add(new Border { Width = 170, Height = 1.2, Background = goldBrush, Margin = new Thickness(0, 20, 0, 0) });
            Grid.SetColumn(sigRight, 0);
            sigGrid.Children.Add(sigRight);

            var sigLeft = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sigLeft.Children.Add(new TextBlock { Text = req.LeftSignatureLabel, FontWeight = FontWeights.Bold, FontSize = 11, Foreground = navyBrush, HorizontalAlignment = HorizontalAlignment.Center });
            sigLeft.Children.Add(new Border { Width = 170, Height = 1.2, Background = goldBrush, Margin = new Thickness(0, 20, 0, 0) });
            Grid.SetColumn(sigLeft, 2);
            sigGrid.Children.Add(sigLeft);

            leftInfo.Children.Add(sigGrid);
        }

        Grid.SetColumn(leftInfo, 0);
        grid.Children.Add(leftInfo);

        if (settings.DocShowQrCode)
        {
            var payload = string.IsNullOrWhiteSpace(req.QrPayload)
                ? $"{settings.RestaurantName}|{req.DocumentTitle}|{req.DocumentNumber}|{req.DocumentDate:yyyy-MM-dd HH:mm}"
                : req.QrPayload;
            var qrBox = BuildVectorQrBadge(payload, navyBrush, goldBrush, textDarkBrush);
            qrBox.Margin = new Thickness(14, 0, 0, 0);
            Grid.SetColumn(qrBox, 1);
            grid.Children.Add(qrBox);
        }

        return grid;
    }

    private static FrameworkElement BuildVectorQrBadge(string payload, Brush navyBrush, Brush goldBrush, Brush textDarkBrush)
    {
        const int size = 15;
        const double cellPx = 3.2;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));

        var canvas = new Canvas
        {
            Width = size * cellPx,
            Height = size * cellPx
        };

        bool IsFinder(int r, int c)
        {
            bool TopLeft = r < 4 && c < 4;
            bool TopRight = r < 4 && c >= size - 4;
            bool BotLeft = r >= size - 4 && c < 4;
            return TopLeft || TopRight || BotLeft;
        }

        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                bool filled;
                if (IsFinder(r, c))
                {
                    int lr = r >= size - 4 ? r - (size - 4) : r;
                    int lc = c >= size - 4 ? c - (size - 4) : c;
                    filled = lr == 0 || lr == 3 || lc == 0 || lc == 3 || (lr is 1 or 2 && lc is 1 or 2);
                }
                else
                {
                    int bitIndex = (r * size + c) % (hash.Length * 8);
                    filled = ((hash[bitIndex / 8] >> (bitIndex % 8)) & 1) == 1;
                }

                if (filled)
                {
                    var rect = new Rectangle
                    {
                        Width = cellPx,
                        Height = cellPx,
                        Fill = navyBrush
                    };
                    Canvas.SetLeft(rect, c * cellPx);
                    Canvas.SetTop(rect, r * cellPx);
                    canvas.Children.Add(rect);
                }
            }
        }

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = goldBrush,
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(5),
            Child = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    canvas,
                    new TextBlock
                    {
                        Text = "رمز التحقق",
                        FontSize = 8.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = textDarkBrush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 2, 0, 0)
                    }
                }
            }
        };
    }

    private static UIElement BuildClosingPhraseBlock(Setting settings, Brush navyBrush, Brush goldBrush)
    {
        var phrase = string.IsNullOrWhiteSpace(settings.DocumentClosingPhrase)
            ? "شكراً لاختياركم — مع أطيب التحيات"
            : settings.DocumentClosingPhrase.Trim();

        var stack = new StackPanel
        {
            Margin = new Thickness(0, 8, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        row.Children.Add(new Border { Width = 70, Height = 1.6, Background = goldBrush, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new Ellipse { Width = 5, Height = 5, Fill = goldBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 10, 0) });
        row.Children.Add(new TextBlock
        {
            Text = phrase,
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = navyBrush,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        row.Children.Add(new Ellipse { Width = 5, Height = 5, Fill = goldBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 4, 0) });
        row.Children.Add(new Border { Width = 70, Height = 1.6, Background = goldBrush, VerticalAlignment = VerticalAlignment.Center });
        stack.Children.Add(row);

        if (!string.IsNullOrWhiteSpace(settings.DocumentFooterText))
        {
            stack.Children.Add(new TextBlock
            {
                Text = settings.DocumentFooterText.Trim(),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushOf(Color.FromRgb(71, 85, 105)),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 3, 0, 0)
            });
        }

        return stack;
    }

    private static UIElement BuildBottomFooterBar(Setting settings, Brush navyGrad, Brush goldGrad, Brush goldBrush)
    {
        var items = new List<(string Icon, string Text)>();
        if (settings.DocShowPhone && !string.IsNullOrWhiteSpace(settings.Phone))
            items.Add(("phone", settings.Phone.Trim()));
        if (settings.DocShowAddress && !string.IsNullOrWhiteSpace(settings.Address))
            items.Add(("pin", settings.Address.Trim()));

        var barContainer = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        barContainer.Children.Add(new Border
        {
            Height = 3,
            Background = goldGrad,
            CornerRadius = new CornerRadius(2, 2, 0, 0)
        });

        var navyFooter = new Border
        {
            Background = navyGrad,
            CornerRadius = new CornerRadius(0, 0, 10, 10),
            Padding = new Thickness(14, 9, 14, 9)
        };

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        if (items.Count == 0)
        {
            row.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(settings.RestaurantName) ? "مطعم السعيد" : settings.RestaurantName,
                Foreground = Brushes.White,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold
            });
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    row.Children.Add(new TextBlock
                    {
                        Text = "   |   ",
                        Foreground = BrushOf(GoldLightColor),
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }

                row.Children.Add(CreateVectorIcon(items[i].Icon, goldBrush, 14));
                row.Children.Add(new TextBlock
                {
                    Text = items[i].Text,
                    Foreground = Brushes.White,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
        }

        navyFooter.Child = row;
        barContainer.Children.Add(navyFooter);
        return barContainer;
    }

    private static FrameworkElement CreateVectorIcon(string kind, Brush fill, double size)
    {
        var data = kind switch
        {
            "doc" => "M14,2H6A2,2 0 0,0 4,4V20A2,2 0 0,0 6,22H18A2,2 0 0,0 20,20V8L14,2M13,9V3.5L18.5,9H13M8,13H16V15H8V13M8,17H13V19H8V17Z",
            "calendar" => "M19,19H5V8H19M16,1V3H8V1H6V3H5C3.89,3 3,3.89 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5C21,3.89 20.1,3 19,3H18V1M17,12H12V17H17V12Z",
            "phone" => "M6.62,10.79C8.06,13.62 10.38,15.94 13.21,17.38L15.41,15.18C15.69,14.9 16.08,14.82 16.43,14.93C17.55,15.3 18.75,15.5 20,15.5A1,1 0 0,1 21,16.5V20A1,1 0 0,1 20,21A17,17 0 0,1 3,4A1,1 0 0,1 4,3H7.5A1,1 0 0,1 8.5,4C8.5,5.25 8.7,6.45 9.07,7.57C9.18,7.92 9.1,8.31 8.82,8.59L6.62,10.79Z",
            "pin" => "M12,11.5A2.5,2.5 0 0,1 9.5,9A2.5,2.5 0 0,1 12,6.5A2.5,2.5 0 0,1 14.5,9A2.5,2.5 0 0,1 12,11.5M12,2A7,7 0 0,0 5,9C5,14.25 12,22 12,22C12,22 19,14.25 19,9A7,7 0 0,0 12,2Z",
            "coin" => "M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M12,20A8,8 0 0,1 4,12A8,8 0 0,1 12,4A8,8 0 0,1 20,12A8,8 0 0,1 12,20M11,17H13V15H14A1,1 0 0,0 15,14V11A1,1 0 0,0 14,10H11V9H15V7H13V5H11V7H10A1,1 0 0,0 9,8V11A1,1 0 0,0 10,12H13V13H9V15H11V17Z",
            "up" => "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M12,7L7,12H10V16H14V12H17L12,7Z",
            "down" => "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M12,17L17,12H14V8H10V12H7L12,17Z",
            "scale" => "M12,3L1,9L5,11.18V17.18L12,21L19,17.18V11.18L21,10.09V17H23V9L12,3M18.82,9L12,12.72L5.18,9L12,5.28L18.82,9M17,15.99L12,18.72L7,15.99V12.27L12,15L17,12.27V15.99Z",
            "card" => "M20,4H4A2,2 0 0,0 2,6V18A2,2 0 0,0 4,20H20A2,2 0 0,0 22,18V6A2,2 0 0,0 20,4M20,18H4V12H20V18M20,8H4V6H20V8Z",
            _ => "M12,4A4,4 0 0,1 16,8A4,4 0 0,1 12,12A4,4 0 0,1 8,8A4,4 0 0,1 12,4M12,14C16.42,14 20,15.79 20,18V20H4V18C4,15.79 7.58,14 12,14Z"
        };

        return new Path
        {
            Data = Geometry.Parse(data),
            Fill = fill,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // =========================================================================
    // Unified Document Factory Methods (Statements, Vouchers & Reports)
    // =========================================================================

    public static DocumentRenderRequest CreateCustomerStatementRequest(
        CustomerSummaryDto customer,
        List<Invoice> invoices,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string period = (fromDate.HasValue || toDate.HasValue)
            ? $"من {(fromDate?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(toDate?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "جميع الفترات المسجلة";

        var chrono = invoices.OrderBy(i => i.InvoiceDate).ThenBy(i => i.InvoiceId).ToList();
        var rows = new List<DocumentRowDef>();
        decimal runningBalance = 0m;
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;

        for (int idx = 0; idx < chrono.Count; idx++)
        {
            var inv = chrono[idx];
            decimal debit = inv.NetTotal;
            decimal credit = inv.PaidAmount;
            totalDebit += debit;
            totalCredit += credit;
            runningBalance += (debit - credit);

            rows.Add(new DocumentRowDef(
            [
                (idx + 1).ToString(Inv),
                inv.InvoiceDate.ToString("yyyy/MM/dd", Inv),
                $"فاتورة مبيعات #{inv.InvoiceNumber} ({inv.PaymentMethod})",
                MediaHelper.FormatAmount(debit, cur),
                MediaHelper.FormatAmount(credit, cur),
                MediaHelper.FormatAmount(runningBalance, cur)
            ], AlertColumnIndex: runningBalance > 0m ? 5 : null));
        }

        return new DocumentRenderRequest
        {
            Type = DocumentType.CustomerStatement,
            DocumentTitle = "كشف حساب عميل",
            DocumentNumber = $"CUST-{customer.CustomerId.ToString("D6", Inv)}",
            DocumentDate = DateTime.Now,
            PeriodText = period,
            CreatedBy = AppSession.CurrentCashierName,
            RightSignatureLabel = "توقيع العميل",
            LeftSignatureLabel = "توقيع المحاسب / الإدارة",
            PartyFields =
            [
                new("PartyName", "العميل:", customer.Name, true, "badge"),
                new("Phone", "رقم الهاتف:", string.IsNullOrWhiteSpace(customer.Phone) ? "-" : customer.Phone, false, "phone"),
                new("AccountNo", "رقم الحساب:", $"#{customer.CustomerId.ToString("D6", Inv)}", false, "card"),
                new("Period", "الفترة:", period, false, "calendar")
            ],
            Columns =
            [
                new("م", 36, TextAlignment.Center),
                new("التاريخ", 92, TextAlignment.Center, "calendar"),
                new("البيان", 268, TextAlignment.Right, "doc"),
                new("مدين", 104, TextAlignment.Center, "down"),
                new("دائن", 104, TextAlignment.Center, "up"),
                new("الرصيد", 116, TextAlignment.Center, "coin")
            ],
            Rows = rows,
            Totals =
            [
                new("إجمالي المدين (المبيعات):", MediaHelper.FormatAmount(totalDebit, cur)),
                new("إجمالي الدائن (المدفوعات):", MediaHelper.FormatAmount(totalCredit, cur)),
                new("الرصيد النهائي المتبقي:", MediaHelper.FormatAmount(runningBalance, cur), IsGrandTotal: true)
            ],
            QrPayload = $"CustomerStatement|{customer.CustomerId}|{customer.Name}|{runningBalance:0.##}"
        };
    }

    public static DocumentRenderRequest CreateEmployeeStatementRequest(
        string employeeName,
        List<EmployeeTransaction> txs,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string period = (fromDate.HasValue || toDate.HasValue)
            ? $"من {(fromDate?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(toDate?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "جميع الحركات المسجلة";

        var chrono = txs.OrderBy(t => t.TransactionDate).ThenBy(t => t.EmployeeTransactionId).ToList();
        var rows = new List<DocumentRowDef>();
        for (int i = 0; i < chrono.Count; i++)
        {
            var tx = chrono[i];
            decimal debit = (tx.TransactionType is "سلفة على الراتب" or "خصم على الموظف" or "صرف راتب" or "مصروف موظف") ? tx.Amount : 0m;
            decimal credit = tx.TransactionType == "صرف مكافأة" ? tx.Amount : 0m;
            string desc = string.IsNullOrWhiteSpace(tx.Notes) ? tx.TransactionType : $"{tx.TransactionType} — {tx.Notes}";
            rows.Add(new DocumentRowDef(
            [
                (i + 1).ToString(Inv),
                tx.TransactionDate.ToString("yyyy/MM/dd", Inv),
                desc,
                MediaHelper.FormatAmount(debit, cur),
                MediaHelper.FormatAmount(credit, cur),
                $"{MediaHelper.FormatAmount(tx.NetBalance, cur)} ({tx.BalanceStatus})"
            ], AlertColumnIndex: tx.NetBalance < 0 ? 5 : null));
        }

        decimal agreed = chrono.LastOrDefault()?.AgreedSalary ?? 0m;
        decimal adv = chrono.Where(t => t.TransactionType == "سلفة على الراتب").Sum(t => t.Amount);
        decimal ded = chrono.Where(t => t.TransactionType == "خصم على الموظف").Sum(t => t.Amount);
        decimal bon = chrono.Where(t => t.TransactionType == "صرف مكافأة").Sum(t => t.Amount);
        decimal paid = chrono.Where(t => t.TransactionType is "صرف راتب" or "مصروف موظف").Sum(t => t.Amount);
        decimal net = agreed + bon - adv - ded - paid;

        return new DocumentRenderRequest
        {
            Type = DocumentType.EmployeeStatement,
            DocumentTitle = "كشف حساب موظف",
            DocumentNumber = $"EMP-STMT-{DateTime.Now:yyyyMMdd}",
            DocumentDate = DateTime.Now,
            PeriodText = period,
            CreatedBy = AppSession.CurrentCashierName,
            RightSignatureLabel = "توقيع الموظف",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields =
            [
                new("PartyName", "الموظف:", employeeName, true, "badge"),
                new("AgreedSalary", "الراتب المتفق:", MediaHelper.FormatAmount(agreed, cur), false, "coin"),
                new("Period", "الفترة:", period, false, "calendar")
            ],
            Columns =
            [
                new("م", 36, TextAlignment.Center),
                new("التاريخ", 92, TextAlignment.Center, "calendar"),
                new("البيان / نوع الحركة", 268, TextAlignment.Right, "doc"),
                new("مدين (منصرف/سلف/خصم)", 104, TextAlignment.Center, "down"),
                new("دائن (مكافآت)", 96, TextAlignment.Center, "up"),
                new("الرصيد", 124, TextAlignment.Center, "coin")
            ],
            Rows = rows,
            Totals =
            [
                new("الراتب المتفق + المكافآت:", MediaHelper.FormatAmount(agreed + bon, cur)),
                new("إجمالي السلف + الخصومات + المسدد:", MediaHelper.FormatAmount(adv + ded + paid, cur)),
                new($"الرصيد النهائي ({(net >= 0m ? "دائن له" : "مدين عليه")}):", MediaHelper.FormatAmount(Math.Abs(net), cur), IsGrandTotal: true)
            ],
            QrPayload = $"EmployeeStatement|{employeeName}|{agreed:0.##}|{net:0.##}"
        };
    }

    public static DocumentRenderRequest CreateEmployeeVoucherRequest(EmployeeTransaction tx)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string docNo = $"EMP-{tx.EmployeeTransactionId.ToString("D6", Inv)}";
        string period = string.IsNullOrWhiteSpace(tx.BillingMonth) ? tx.TransactionDate.ToString("yyyy-MM", Inv) : tx.BillingMonth;

        return new DocumentRenderRequest
        {
            Type = DocumentType.PaymentVoucher,
            DocumentTitle = $"سند {tx.TransactionType}",
            DocumentNumber = docNo,
            DocumentDate = tx.TransactionDate,
            PeriodText = period,
            CreatedBy = tx.CreatedBy,
            Notes = tx.Notes,
            RightSignatureLabel = "توقيع الموظف المستلم",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields =
            [
                new("PartyName", "اسم الموظف:", tx.EmployeeName, true, "badge"),
                new("AccountNo", "رقم السند:", docNo, false, "card"),
                new("Period", "الشهر:", period, false, "calendar")
            ],
            DetailFields =
            [
                new("Reason", "نوع العملية", tx.TransactionType, true),
                new("PaidAmount", "مبلغ السند الحالي", MediaHelper.FormatAmount(tx.Amount, cur), true),
                new("PaymentMethod", "طريقة الدفع", string.IsNullOrWhiteSpace(tx.PaymentMethod) ? "نقدي" : tx.PaymentMethod)
            ],
            Columns =
            [
                new("م", 40, TextAlignment.Center),
                new("البيان", 340, TextAlignment.Right, "doc"),
                new("القيمة", 180, TextAlignment.Center, "coin"),
                new("الحالة", 160, TextAlignment.Center)
            ],
            Rows =
            [
                new(["1", "الراتب المتفق عليه", MediaHelper.FormatAmount(tx.AgreedSalary, cur), "أساسي"]),
                new(["2", "إجمالي السلف التراكمي", MediaHelper.FormatAmount(tx.TotalAdvances, cur), "سلف"]),
                new(["3", "إجمالي الخصومات التراكمي", MediaHelper.FormatAmount(tx.TotalDeductions, cur), "خصم"]),
                new(["4", "إجمالي المكافآت التراكمي", MediaHelper.FormatAmount(tx.TotalBonuses, cur), "مكافأة"])
            ],
            Totals =
            [
                new("مبلغ الحركة الحالية:", MediaHelper.FormatAmount(tx.Amount, cur)),
                new($"الرصيد المتبقي ({tx.BalanceStatus}):", MediaHelper.FormatAmount(Math.Abs(tx.NetBalance), cur), IsGrandTotal: true)
            ],
            QrPayload = $"EmployeeVoucher|{docNo}|{tx.EmployeeName}|{tx.Amount:0.##}"
        };
    }

    public static DocumentRenderRequest CreateSupplierStatementRequest(
        Supplier supplier,
        List<Purchase> purchases,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string period = (fromDate.HasValue || toDate.HasValue)
            ? $"من {(fromDate?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(toDate?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "كل الحركات المسجلة";

        var chrono = purchases.OrderBy(p => p.PurchaseDate).ThenBy(p => p.PurchaseId).ToList();
        var rows = new List<DocumentRowDef>();
        decimal totalInv = 0m;
        decimal totalPaid = 0m;
        decimal running = 0m;

        for (int i = 0; i < chrono.Count; i++)
        {
            var p = chrono[i];
            totalInv += p.TotalAmount;
            totalPaid += p.PaidAmount;
            running += (p.TotalAmount - p.PaidAmount);

            rows.Add(new DocumentRowDef(
            [
                (i + 1).ToString(Inv),
                p.PurchaseDate.ToString("yyyy/MM/dd", Inv),
                $"فاتورة مشتريات #{p.InvoiceNumber}",
                MediaHelper.FormatAmount(p.TotalAmount, cur),
                MediaHelper.FormatAmount(p.PaidAmount, cur),
                MediaHelper.FormatAmount(running, cur)
            ], AlertColumnIndex: running > 0m ? 5 : null));
        }

        return new DocumentRenderRequest
        {
            Type = DocumentType.SupplierStatement,
            DocumentTitle = "كشف حساب مورد",
            DocumentNumber = $"SUP-{supplier.SupplierId.ToString("D5", Inv)}",
            DocumentDate = DateTime.Now,
            PeriodText = period,
            CreatedBy = AppSession.CurrentCashierName,
            RightSignatureLabel = "توقيع المورد / المندوب",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields =
            [
                new("PartyName", "المورد:", supplier.Name, true, "badge"),
                new("Phone", "رقم الهاتف:", string.IsNullOrWhiteSpace(supplier.Phone) ? "-" : supplier.Phone, false, "phone"),
                new("AccountNo", "رقم حساب المورد:", $"#{supplier.SupplierId.ToString("D5", Inv)}", false, "card"),
                new("Period", "الفترة:", period, false, "calendar")
            ],
            Columns =
            [
                new("م", 36, TextAlignment.Center),
                new("التاريخ", 92, TextAlignment.Center, "calendar"),
                new("البيان / رقم الفاتورة", 268, TextAlignment.Right, "doc"),
                new("مدين (قيمة الفواتير)", 104, TextAlignment.Center, "down"),
                new("دائن (المدفوع)", 104, TextAlignment.Center, "up"),
                new("الرصيد المستحق", 116, TextAlignment.Center, "coin")
            ],
            Rows = rows,
            Totals =
            [
                new("إجمالي فواتير المورد:", MediaHelper.FormatAmount(totalInv, cur)),
                new("إجمالي المدفوعات:", MediaHelper.FormatAmount(totalPaid, cur)),
                new("الرصيد المتبقي المستحق للمورد:", MediaHelper.FormatAmount(running, cur), IsGrandTotal: true)
            ],
            QrPayload = $"SupplierStatement|{supplier.SupplierId}|{supplier.Name}|{running:0.##}"
        };
    }

    public static DocumentRenderRequest CreateCompanyStatementRequest(
        string companyName,
        List<Purchase> purchases,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string period = (fromDate.HasValue || toDate.HasValue)
            ? $"من {(fromDate?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(toDate?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "كل الحركات المسجلة";

        var chrono = purchases.OrderBy(p => p.PurchaseDate).ThenBy(p => p.PurchaseId).ToList();
        var rows = new List<DocumentRowDef>();
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;
        decimal running = 0m;

        for (int i = 0; i < chrono.Count; i++)
        {
            var p = chrono[i];
            totalDebit += p.TotalAmount;
            totalCredit += p.PaidAmount;
            running += (p.TotalAmount - p.PaidAmount);

            var itemsSummary = p.Items.Count > 0
                ? string.Join("، ", p.Items.Take(3).Select(x => x.ProductName))
                : "توريد بضائع ومشتريات";
            rows.Add(new DocumentRowDef(
            [
                (i + 1).ToString(Inv),
                p.PurchaseDate.ToString("yyyy/MM/dd", Inv),
                $"فاتورة #{p.InvoiceNumber} — {itemsSummary}",
                MediaHelper.FormatAmount(p.TotalAmount, cur),
                MediaHelper.FormatAmount(p.PaidAmount, cur),
                MediaHelper.FormatAmount(running, cur)
            ], AlertColumnIndex: running > 0m ? 5 : null));
        }

        return new DocumentRenderRequest
        {
            Type = DocumentType.CompanyStatement,
            DocumentTitle = "كشف حساب شركة / مورد",
            DocumentNumber = $"COMP-{DateTime.Now:yyyyMMdd}",
            DocumentDate = DateTime.Now,
            PeriodText = period,
            CreatedBy = AppSession.CurrentCashierName,
            RightSignatureLabel = "توقيع مندوب الشركة",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields =
            [
                new("PartyName", "الشركة / المورد:", companyName, true, "badge"),
                new("Period", "الفترة:", period, false, "calendar")
            ],
            Columns =
            [
                new("م", 36, TextAlignment.Center),
                new("التاريخ", 92, TextAlignment.Center, "calendar"),
                new("البيان", 268, TextAlignment.Right, "doc"),
                new("مدين (المشتريات)", 104, TextAlignment.Center, "down"),
                new("دائن (السداد)", 104, TextAlignment.Center, "up"),
                new("الرصيد", 116, TextAlignment.Center, "coin")
            ],
            Rows = rows,
            Totals =
            [
                new("إجمالي المشتريات:", MediaHelper.FormatAmount(totalDebit, cur)),
                new("إجمالي السداد:", MediaHelper.FormatAmount(totalCredit, cur)),
                new("الرصيد النهائي المتبقي:", MediaHelper.FormatAmount(running, cur), IsGrandTotal: true)
            ],
            QrPayload = $"CompanyStatement|{companyName}|{totalDebit:0.##}|{running:0.##}"
        };
    }

    public static DocumentRenderRequest CreatePurchaseVoucherRequest(Purchase p)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        var rows = new List<DocumentRowDef>();
        var items = p.Items.ToList();
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            rows.Add(new DocumentRowDef(
            [
                (i + 1).ToString(Inv),
                it.ProductName,
                it.Quantity.ToString("0.##", Inv),
                MediaHelper.FormatAmount(it.UnitCost, cur),
                MediaHelper.FormatAmount(it.LineTotal, cur)
            ]));
        }

        return new DocumentRenderRequest
        {
            Type = DocumentType.CompanyStatement,
            DocumentTitle = "سند / فاتورة مشتريات",
            DocumentNumber = p.InvoiceNumber,
            DocumentDate = p.PurchaseDate,
            PeriodText = p.PurchaseDate.ToString("yyyy/MM/dd", Inv),
            CreatedBy = p.UserName,
            Notes = p.Notes ?? string.Empty,
            RightSignatureLabel = "توقيع المستلم / أمين المخزن",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields =
            [
                new("PartyName", "الشركة / المورد:", p.SupplierName, true, "badge"),
                new("AccountNo", "رقم الفاتورة:", p.InvoiceNumber, false, "card"),
                new("Date", "تاريخ الفاتورة:", AppSession.FormatArabicDateTime12H(p.PurchaseDate), false, "calendar")
            ],
            Columns =
            [
                new("م", 40, TextAlignment.Center),
                new("اسم الصنف / المادة", 290, TextAlignment.Right, "doc"),
                new("الكمية", 110, TextAlignment.Center),
                new("سعر الوحدة", 130, TextAlignment.Center, "coin"),
                new("الإجمالي", 150, TextAlignment.Center, "coin")
            ],
            Rows = rows,
            Totals =
            [
                new("إجمالي الفاتورة:", MediaHelper.FormatAmount(p.TotalAmount, cur)),
                new("المبلغ المدفوع:", MediaHelper.FormatAmount(p.PaidAmount, cur)),
                new("المتبقي:", MediaHelper.FormatAmount(p.RemainingAmount, cur), IsGrandTotal: true)
            ],
            QrPayload = $"Purchase|{p.InvoiceNumber}|{p.SupplierName}|{p.TotalAmount:0.##}"
        };
    }

    public static DocumentRenderRequest CreateExpenseOrUtilityVoucherRequest(Expense ex)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string txNo = $"EXP-{ex.ExpenseId.ToString("D5", Inv)}";
        string billingMonth = string.IsNullOrWhiteSpace(ex.BillingMonth) ? ex.ExpenseDate.ToString("yyyy-MM", Inv) : ex.BillingMonth;
        bool isReceipt = string.Equals(ex.VoucherKind, "سند قبض", StringComparison.Ordinal);

        DocumentType docType = isReceipt
            ? DocumentType.ReceiptVoucher
            : ex.Category switch
            {
                "إيجار" => DocumentType.RentVoucher,
                "كهرباء" => DocumentType.ElectricityVoucher,
                "ماء" => DocumentType.WaterVoucher,
                "رواتب" => DocumentType.PaymentVoucher,
                _ => DocumentType.ExpenseVoucher
            };

        string title = docType switch
        {
            DocumentType.RentVoucher => "سند إيجار",
            DocumentType.ElectricityVoucher => "سند كهرباء",
            DocumentType.WaterVoucher => "سند ماء",
            DocumentType.ReceiptVoucher => "سند قبض",
            DocumentType.PaymentVoucher => "سند صرف",
            _ => string.IsNullOrWhiteSpace(ex.VoucherKind) ? $"سند صرف — {ex.Category}" : $"{ex.VoucherKind} — {ex.Category}"
        };

        var partyFields = new List<DocumentFieldItem>
        {
            new("PartyName",
                isReceipt ? "المستلم منه:" : (docType == DocumentType.RentVoucher ? "المؤجر / العقار:" : (docType is DocumentType.ElectricityVoucher or DocumentType.WaterVoucher ? "الجهة / الموفر:" : "المستلم / المستفيد:")),
                string.IsNullOrWhiteSpace(ex.RecipientName) ? "جهة مباشرة" : ex.RecipientName,
                true,
                "badge"),
            new("DocNo", "رقم السند:", txNo, false, "card"),
            new("Period", "الشهر / الفترة:", billingMonth, false, "calendar")
        };

        var detailFields = new List<DocumentFieldItem>
        {
            new("Category", "نوع السند / البند", string.IsNullOrWhiteSpace(ex.SubType) || ex.SubType == ex.Category ? ex.Category : $"{ex.Category} — {ex.SubType}", true)
        };

        if (docType == DocumentType.RentVoucher)
        {
            if (!string.IsNullOrWhiteSpace(ex.PropertyType))
                detailFields.Add(new("PropertyType", "نوع العقار / المحل", ex.PropertyType));
            if (!string.IsNullOrWhiteSpace(ex.ReferenceNo))
                detailFields.Add(new("ContractNo", "رقم العقد / المرجع", ex.ReferenceNo));
            if (!string.IsNullOrWhiteSpace(ex.DueDateText))
                detailFields.Add(new("DueDate", "تاريخ الاستحقاق", ex.DueDateText));
            if (ex.TotalDue.HasValue && ex.TotalDue.Value > 0m)
                detailFields.Add(new("TotalDue", "مبلغ الإيجار الكلي", MediaHelper.FormatAmount(ex.TotalDue.Value, cur)));
        }
        else if (docType is DocumentType.ElectricityVoucher or DocumentType.WaterVoucher)
        {
            if (!string.IsNullOrWhiteSpace(ex.ReferenceNo))
                detailFields.Add(new("MeterNo", docType == DocumentType.ElectricityVoucher ? "رقم عداد الكهرباء" : "رقم عداد / اشتراك المياه", ex.ReferenceNo));
            if (ex.PreviousReading.HasValue)
                detailFields.Add(new("PreviousReading", "القراءة السابقة", ex.PreviousReading.Value.ToString("0.##", Inv)));
            if (ex.CurrentReading.HasValue)
                detailFields.Add(new("CurrentReading", "القراءة الحالية", ex.CurrentReading.Value.ToString("0.##", Inv)));
            if (ex.Consumption.HasValue)
                detailFields.Add(new("Consumption", "كمية الاستهلاك", ex.Consumption.Value.ToString("0.##", Inv), true));
            if (ex.TotalDue.HasValue && ex.TotalDue.Value > 0m)
                detailFields.Add(new("TotalDue", "قيمة الفاتورة الإجمالية", MediaHelper.FormatAmount(ex.TotalDue.Value, cur)));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(ex.ReferenceNo))
                detailFields.Add(new("ContractNo", "رقم المرجع", ex.ReferenceNo));
        }

        detailFields.Add(new("PaymentMethod", isReceipt ? "طريقة الاستلام" : "طريقة الدفع", string.IsNullOrWhiteSpace(ex.PaymentMethod) ? "نقدي" : ex.PaymentMethod));
        if (!string.IsNullOrWhiteSpace(ex.Description))
            detailFields.Add(new("Reason", isReceipt ? "سبب القبض / البيان" : "البيان / السبب", ex.Description));

        decimal remaining = ex.RemainingAmount ?? (ex.TotalDue.HasValue && ex.TotalDue.Value > 0m ? Math.Max(0m, ex.TotalDue.Value - ex.Amount) : 0m);
        var totals = new List<DocumentTotalItem>();
        if (ex.TotalDue.HasValue && ex.TotalDue.Value > 0m)
        {
            totals.Add(new("القيمة الإجمالية:", MediaHelper.FormatAmount(ex.TotalDue.Value, cur)));
            totals.Add(new("المبلغ المدفوع:", MediaHelper.FormatAmount(ex.Amount, cur)));
            totals.Add(new("المتبقي:", MediaHelper.FormatAmount(remaining, cur), IsGrandTotal: true));
        }
        else
        {
            totals.Add(new(isReceipt ? "إجمالي المبلغ المقبوض:" : "إجمالي المبلغ المصروف:", MediaHelper.FormatAmount(ex.Amount, cur), IsGrandTotal: true));
        }

        return new DocumentRenderRequest
        {
            Type = docType,
            DocumentTitle = title,
            DocumentNumber = txNo,
            DocumentDate = ex.ExpenseDate,
            PeriodText = billingMonth,
            CreatedBy = ex.UserName,
            Notes = ex.Description,
            RightSignatureLabel = isReceipt ? "توقيع المسلم" : "توقيع المستلم",
            LeftSignatureLabel = "توقيع الإدارة / المحاسب",
            PartyFields = partyFields,
            DetailFields = detailFields,
            Totals = totals,
            QrPayload = $"Voucher|{txNo}|{docType}|{ex.Amount:0.##}|{ex.ExpenseDate:yyyyMMddHHmm}"
        };
    }

    public static DocumentRenderRequest CreateShiftReportRequest(CashierShift s)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        var openStr = AppSession.FormatArabicDateTime12H(s.OpenedAt);
        var closeStr = s.ClosedAt.HasValue ? AppSession.FormatArabicDateTime12H(s.ClosedAt.Value) : "مفتوحة حاليًا";

        return new DocumentRenderRequest
        {
            Type = DocumentType.GeneralStatement,
            DocumentTitle = "تقرير تسليم وردية الكاشير",
            DocumentNumber = $"SHIFT-{s.ShiftId.ToString("D5", Inv)}",
            DocumentDate = DateTime.Now,
            PeriodText = $"{openStr}  ←  {closeStr}",
            CreatedBy = s.CashierName,
            Notes = s.Notes ?? string.Empty,
            RightSignatureLabel = "توقيع الكاشير",
            LeftSignatureLabel = "توقيع الإدارة / المراجع",
            PartyFields =
            [
                new("PartyName", "اسم الكاشير:", s.CashierName, true, "badge"),
                new("DocNo", "رقم الوردية:", $"#{s.ShiftId.ToString(Inv)}", false, "card"),
                new("Date", "وقت فتح الوردية:", openStr, false, "calendar"),
                new("Period", "وقت إغلاق الوردية:", closeStr, false, "calendar")
            ],
            Columns =
            [
                new("م", 40, TextAlignment.Center),
                new("البند", 360, TextAlignment.Right, "doc"),
                new("القيمة", 320, TextAlignment.Center, "coin")
            ],
            Rows =
            [
                new(["1", "الرصيد الافتتاحي بالصندوق", MediaHelper.FormatAmount(s.OpeningBalance, cur)]),
                new(["2", "عدد الفواتير المكتملة", s.TotalInvoices.ToString(Inv)]),
                new(["3", "إجمالي المبيعات", MediaHelper.FormatAmount(s.TotalSales, cur)]),
                new(["4", "مبيعات نقدي / تحويل / شبكة", $"{s.CashSales.ToString("0.##", Inv)}  /  {s.TransferSales.ToString("0.##", Inv)}  /  {s.BankSales.ToString("0.##", Inv)}"]),
                new(["5", "مصروفات الوردية", MediaHelper.FormatAmount(s.TotalExpenses, cur)]),
                new(["6", "حالة الوردية", s.StatusArabic])
            ],
            Totals =
            [
                new("الرصيد المتوقع بالصندوق:", MediaHelper.FormatAmount(s.ExpectedBalance, cur)),
                new("الرصيد الفعلي المعدود:", MediaHelper.FormatAmount(s.ActualBalance, cur)),
                new("العجز / الزيادة (الفرق):", MediaHelper.FormatAmount(s.Difference, cur), IsGrandTotal: true)
            ],
            QrPayload = $"Shift|{s.ShiftId}|{s.CashierName}|{s.TotalSales:0.##}"
        };
    }

    public static DocumentRenderRequest CreateGeneralReportRequest(
        string title,
        List<string> headers,
        List<List<string>> rowCells,
        string summaryLine,
        string periodText = "",
        string docNo = "")
    {
        var cols = new List<DocumentColumnDef>();
        int count = Math.Max(1, headers.Count);
        double colW = 720.0 / count;
        for (int i = 0; i < headers.Count; i++)
        {
            cols.Add(new DocumentColumnDef(headers[i], colW, TextAlignment.Center));
        }

        var rows = rowCells.Select(cells => new DocumentRowDef(cells)).ToList();

        return new DocumentRenderRequest
        {
            Type = DocumentType.GeneralStatement,
            DocumentTitle = title,
            DocumentNumber = string.IsNullOrWhiteSpace(docNo) ? $"RPT-{DateTime.Now:yyyyMMddHHmm}" : docNo,
            DocumentDate = DateTime.Now,
            PeriodText = periodText,
            CreatedBy = AppSession.CurrentCashierName,
            RightSignatureLabel = "توقيع المعد / المسؤول",
            LeftSignatureLabel = "توقيع الإدارة / المدير",
            PartyFields =
            [
                new("RecordCount", "عدد السجلات:", rows.Count.ToString(Inv), true, "doc"),
                new("Period", "النطاق:", string.IsNullOrWhiteSpace(periodText) ? "كافة البيانات" : periodText, false, "calendar")
            ],
            Columns = cols,
            Rows = rows,
            Totals = string.IsNullOrWhiteSpace(summaryLine)
                ? new()
                : [new("ملخص التقرير:", summaryLine, IsGrandTotal: true)],
            QrPayload = $"Report|{title}|{rows.Count}|{DateTime.Now:yyyyMMddHHmm}"
        };
    }

    public static DocumentRenderRequest CreateSamplePreviewRequest(DocumentType type)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        return type switch
        {
            DocumentType.CustomerStatement => CreateCustomerStatementRequest(
                new CustomerSummaryDto { CustomerId = 123, Name = "عميل تجريبي - شركة النور", Phone = "770000001" },
                [
                    new Invoice { InvoiceId = 1, InvoiceNumber = "INV-1001", InvoiceDate = DateTime.Today.AddDays(-5), PaymentMethod = "نقدي", NetTotal = 5250m, PaidAmount = 5250m, RemainingAmount = 0m },
                    new Invoice { InvoiceId = 2, InvoiceNumber = "INV-1014", InvoiceDate = DateTime.Today.AddDays(-2), PaymentMethod = "آجل", NetTotal = 3250m, PaidAmount = 2000m, RemainingAmount = 1250m }
                ],
                DateTime.Today.AddDays(-30), DateTime.Today),

            DocumentType.EmployeeStatement => CreateEmployeeStatementRequest(
                "أحمد محمد علي",
                [
                    new EmployeeTransaction { EmployeeTransactionId = 1, EmployeeName = "أحمد محمد علي", AgreedSalary = 120000m, TransactionType = "سلفة على الراتب", Amount = 20000m, NetBalance = 100000m, BalanceStatus = "دائن", TransactionDate = DateTime.Today.AddDays(-10), Notes = "سلفة منتصف الشهر" },
                    new EmployeeTransaction { EmployeeTransactionId = 2, EmployeeName = "أحمد محمد علي", AgreedSalary = 120000m, TransactionType = "صرف راتب", Amount = 80000m, NetBalance = 20000m, BalanceStatus = "دائن", TransactionDate = DateTime.Today, Notes = "دفعة راتب" }
                ],
                DateTime.Today.AddDays(-30), DateTime.Today),

            DocumentType.SupplierStatement => CreateSupplierStatementRequest(
                new Supplier { SupplierId = 15, Name = "مؤسسة الخيرات الغذائية", Phone = "771234567" },
                [
                    new Purchase { PurchaseId = 1, InvoiceNumber = "PUR-2041", PurchaseDate = DateTime.Today.AddDays(-7), TotalAmount = 45000m, PaidAmount = 30000m, RemainingAmount = 15000m },
                    new Purchase { PurchaseId = 2, InvoiceNumber = "PUR-2055", PurchaseDate = DateTime.Today.AddDays(-1), TotalAmount = 20000m, PaidAmount = 20000m, RemainingAmount = 0m }
                ],
                DateTime.Today.AddDays(-30), DateTime.Today),

            DocumentType.CompanyStatement => CreateCompanyStatementRequest(
                "شركة الأغذية المتحدة",
                [
                    new Purchase { PurchaseId = 1, InvoiceNumber = "CMP-901", PurchaseDate = DateTime.Today.AddDays(-4), SupplierName = "شركة الأغذية المتحدة", TotalAmount = 80000m, PaidAmount = 50000m, RemainingAmount = 30000m }
                ],
                DateTime.Today.AddDays(-30), DateTime.Today),

            DocumentType.RentVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 88, Category = "إيجار", SubType = "إيجار المحل الرئيسي", RecipientName = "مكتب الأمل العقاري",
                PropertyType = "محل تجاري وصالة مطعم", ReferenceNo = "CTR-2026-09", DueDateText = "2026/12/01",
                BillingMonth = "2026-12", TotalDue = 150000m, Amount = 150000m, RemainingAmount = 0m,
                PaymentMethod = "تحويل", Description = "سداد إيجار شهر ديسمبر بالكامل", UserName = AppSession.CurrentCashierName
            }),

            DocumentType.ElectricityVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 89, Category = "كهرباء", SubType = "فاتورة كهرباء تجارية", RecipientName = "المؤسسة العامة للكهرباء",
                ReferenceNo = "ELC-44891", BillingMonth = "2026-12", PreviousReading = 12450m, CurrentReading = 13120m,
                Consumption = 670m, TotalDue = 35000m, Amount = 35000m, RemainingAmount = 0m,
                PaymentMethod = "نقدي", Description = "سداد فاتورة استهلاك الكهرباء للشهر الحالي", UserName = AppSession.CurrentCashierName
            }),

            DocumentType.WaterVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 90, Category = "ماء", SubType = "فاتورة مياه", RecipientName = "مؤسسة المياه والصرف الصحي",
                ReferenceNo = "WTR-88210", BillingMonth = "2026-12", PreviousReading = 5400m, CurrentReading = 5620m,
                Consumption = 220m, TotalDue = 12000m, Amount = 12000m, RemainingAmount = 0m,
                PaymentMethod = "نقدي", Description = "سداد استهلاك المياه", UserName = AppSession.CurrentCashierName
            }),

            DocumentType.ReceiptVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 91, Category = "أخرى", SubType = "تحصيل دفعة", VoucherKind = "سند قبض",
                RecipientName = "مؤسسة التموين", ReferenceNo = "RCV-102", BillingMonth = "2026-12",
                Amount = 25000m, PaymentMethod = "نقدي", Description = "قبض دفعة نقدية مسجلة في الصندوق", UserName = AppSession.CurrentCashierName
            }),

            DocumentType.PaymentVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 92, Category = "صيانة", SubType = "صيانة معدات المطبخ", VoucherKind = "سند صرف",
                RecipientName = "مركز الصيانة الحديثة", ReferenceNo = "PAY-410", BillingMonth = "2026-12",
                Amount = 18500m, PaymentMethod = "نقدي", Description = "صيانة أفران ومكيفات الصالة", UserName = AppSession.CurrentCashierName
            }),

            DocumentType.ExpenseVoucher => CreateExpenseOrUtilityVoucherRequest(new Expense
            {
                ExpenseId = 93, Category = "نقل", SubType = "نقل وتوصيل بضائع", VoucherKind = "سند صرف",
                RecipientName = "شركة النقل السريع", BillingMonth = "2026-12",
                Amount = 7500m, PaymentMethod = "نقدي", Description = "رسوم شحن ونقل مواد غذائية", UserName = AppSession.CurrentCashierName
            }),

            _ => CreateGeneralReportRequest(
                "كشف وتقرير عام",
                ["م", "التاريخ", "البيان", "الكمية / القيمة", "الملاحظات"],
                [
                    ["1", DateTime.Today.ToString("yyyy/MM/dd", Inv), "بند تجريبي أول", MediaHelper.FormatAmount(5000m, cur), "مكتمل"],
                    ["2", DateTime.Today.ToString("yyyy/MM/dd", Inv), "بند تجريبي ثاني", MediaHelper.FormatAmount(3200m, cur), "مكتمل"]
                ],
                $"الإجمالي التجريبي: {MediaHelper.FormatAmount(8200m, cur)}",
                "معاينة تجريبية للنظام")
        };
    }
}
