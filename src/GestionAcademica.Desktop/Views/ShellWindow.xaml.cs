using System.Windows;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace GestionAcademica.Desktop.Views;

public partial class ShellWindow : FluentWindow
{
    public ShellWindow(
        IServiceProvider services,
        ShellViewModel viewModel,
        INavigationService navigation)
    {
        InitializeComponent();

        DataContext = viewModel;

        // Las páginas se resuelven por DI al navegar.
        RootNavigation.SetServiceProvider(services);

        // Habilita la navegación programática (perfil de persona, mi perfil).
        navigation.Attach(RootNavigation);

        ContentRendered += OnContentRendered;
    }

    private void OnContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= OnContentRendered;
        RootNavigation.Navigate(typeof(PersonasPage));
    }
}
