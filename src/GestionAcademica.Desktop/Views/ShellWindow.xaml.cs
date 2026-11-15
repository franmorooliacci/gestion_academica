using System.Windows;
using GestionAcademica.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace GestionAcademica.Desktop.Views;

public partial class ShellWindow : FluentWindow
{
    private readonly ShellViewModel _viewModel;

    public ShellWindow(IServiceProvider services, ShellViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;

        // Las páginas se resuelven por DI al navegar.
        RootNavigation.SetServiceProvider(services);

        // Los headers de categoría no tienen modo compacto: se ocultan al plegar el panel.
        RootNavigation.PaneOpened += OnPaneOpened;
        RootNavigation.PaneClosed += OnPaneClosed;
        SetHeadersVisibility(RootNavigation.IsPaneOpen ? Visibility.Visible : Visibility.Collapsed);

        ContentRendered += OnContentRendered;
    }

    private void OnPaneOpened(object? sender, RoutedEventArgs e)
        => SetHeadersVisibility(Visibility.Visible);

    private void OnPaneClosed(object? sender, RoutedEventArgs e)
        => SetHeadersVisibility(Visibility.Collapsed);

    private void SetHeadersVisibility(Visibility visibility)
    {
        OperacionHeader.Visibility = visibility;
        ConsultaHeader.Visibility = visibility;
    }

    private async void OnContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= OnContentRendered;

        RootNavigation.Navigate(typeof(PersonasPage));
        await _viewModel.InitializeAsync(CancellationToken.None);
    }
}
