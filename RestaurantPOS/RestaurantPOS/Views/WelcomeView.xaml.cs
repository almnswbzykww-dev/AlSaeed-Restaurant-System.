using System.Windows.Controls;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class WelcomeView : UserControl, IRefreshableView
{
    public WelcomeView()
    {
        InitializeComponent();
        RefreshData();

        Loaded += (_, _) =>
        {
            AppSession.SettingsChanged -= RefreshData;
            AppSession.SettingsChanged += RefreshData;
            RefreshData();
        };
        Unloaded += (_, _) => AppSession.SettingsChanged -= RefreshData;
    }

    public void RefreshData()
    {
        var settings = AppSession.CurrentSettings;
        RestaurantTitleText.Text = settings.RestaurantName;
        HeroBackgroundImage.Source = MediaHelper.LoadSafeImage(settings.HeroImagePath, MediaHelper.DefaultHeroPath, settings.HeroImageBase64);
    }
}
