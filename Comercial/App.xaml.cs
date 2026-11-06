using Comercial.DataBase;
using Comercial.Localization;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Telerik.Windows.Controls;
using Telerik.Windows.Controls.GridView;
using Telerik.Windows.Data;

namespace Comercial;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public App()
    {
        var settings = DataBaseSettings.Instance;
        settings.LoadFromConfiguration();
        EventManager.RegisterClassHandler(
            typeof(RadGridView),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnRadGridViewLoaded));

        StyleManager.ApplicationTheme = new Office2016Theme();


        LocalizationManager.Manager = new LocalizationManager()
        {
            ResourceManager = GridViewResources.ResourceManager
        };

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    private static void OnRadGridViewLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not RadGridView grid)
            return;

        grid.FilterOperatorsLoading -= OnRadGridViewFilterOperatorsLoading;
        grid.FilterOperatorsLoading += OnRadGridViewFilterOperatorsLoading;
    }

    private static void OnRadGridViewFilterOperatorsLoading(object sender, FilterOperatorsLoadingEventArgs e)
    {
        if (!e.AvailableOperators.Contains(FilterOperator.Contains))
            return;

        e.DefaultOperator1 = FilterOperator.Contains;
        e.DefaultOperator2 = FilterOperator.Contains;
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show("Ocorreu um erro inesperado: " + e.Exception.Message,
                        "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            MessageBox.Show("Erro fatal: " + ex.Message,
                            "Erro critico", MessageBoxButton.OK, MessageBoxImage.Stop);
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        CultureInfo culture = new("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }
}
