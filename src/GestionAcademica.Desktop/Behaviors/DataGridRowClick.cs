using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GestionAcademica.Desktop.Behaviors;

/// <summary>
/// Ejecuta un comando al hacer un solo clic sobre una fila de la grilla. Es la
/// interacción principal del escritorio: sin doble clic ni menú contextual.
/// Se usa, por ejemplo, para abrir el perfil de una persona desde el listado.
/// </summary>
public static class DataGridRowClick
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command",
        typeof(ICommand),
        typeof(DataGridRowClick),
        new PropertyMetadata(null, OnCommandChanged));

    public static ICommand? GetCommand(DependencyObject element)
        => (ICommand?)element.GetValue(CommandProperty);

    public static void SetCommand(DependencyObject element, ICommand? value)
        => element.SetValue(CommandProperty, value);

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid)
            return;

        grid.PreviewMouseLeftButtonUp -= OnPreviewMouseLeftButtonUp;

        if (e.NewValue is ICommand)
            grid.PreviewMouseLeftButtonUp += OnPreviewMouseLeftButtonUp;
    }

    private static void OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid)
            return;

        var command = GetCommand(grid);
        if (command is null)
            return;

        // Un clic en el encabezado o en la barra de scroll no resuelve fila: no se navega.
        var row = GetRow(grid, e.OriginalSource as DependencyObject);
        if (row is null || !command.CanExecute(row.Item))
            return;

        command.Execute(row.Item);
        e.Handled = true;
    }

    private static DataGridRow? GetRow(DataGrid grid, DependencyObject? source)
        => source is null ? null : ItemsControl.ContainerFromElement(grid, source) as DataGridRow;
}
