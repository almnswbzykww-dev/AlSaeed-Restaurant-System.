using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RestaurantPOS.Services;

namespace RestaurantPOS.Controls;

public partial class PageHeaderBanner : UserControl
{
    public static readonly DependencyProperty PageTitleProperty =
        DependencyProperty.Register(nameof(PageTitle), typeof(string), typeof(PageHeaderBanner),
            new PropertyMetadata("إدارة النظام", (d, e) => ((PageHeaderBanner)d).PageTitleText.Text = e.NewValue?.ToString() ?? ""));

    public static readonly DependencyProperty IconGeometryProperty =
        DependencyProperty.Register(nameof(IconGeometry), typeof(Geometry), typeof(PageHeaderBanner),
            new PropertyMetadata(null, (d, e) => ((PageHeaderBanner)d).PageIconPath.Data = e.NewValue as Geometry));

    public static readonly DependencyProperty RightContentProperty =
        DependencyProperty.Register(nameof(RightContent), typeof(object), typeof(PageHeaderBanner),
            new PropertyMetadata(null, (d, e) => ((PageHeaderBanner)d).ExtraContentHost.Content = e.NewValue));

    public string PageTitle
    {
        get => (string)GetValue(PageTitleProperty);
        set => SetValue(PageTitleProperty, value);
    }

    public Geometry? IconGeometry
    {
        get => (Geometry?)GetValue(IconGeometryProperty);
        set => SetValue(IconGeometryProperty, value);
    }

    public object? RightContent
    {
        get => GetValue(RightContentProperty);
        set => SetValue(RightContentProperty, value);
    }

    public PageHeaderBanner()
    {
        InitializeComponent();
        RefreshBranding();
        Loaded += (_, _) =>
        {
            AppSession.SettingsChanged -= RefreshBranding;
            AppSession.SettingsChanged += RefreshBranding;
            RefreshBranding();
        };
        Unloaded += (_, _) => AppSession.SettingsChanged -= RefreshBranding;
    }

    private void RefreshBranding()
    {
        var s = AppSession.CurrentSettings;
        RestaurantNameText.Text = s.RestaurantName;
        BannerLogoImage.Source = MediaHelper.LoadSafeImage(s.LogoPath, MediaHelper.DefaultLogoPath, s.LogoBase64);
    }
}
