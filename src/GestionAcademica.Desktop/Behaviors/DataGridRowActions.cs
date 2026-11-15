using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using UiMenuItem = Wpf.Ui.Controls.MenuItem;

namespace GestionAcademica.Desktop.Behaviors;

/// <summary>
/// Da a las grillas de operación las acciones equivalentes al teclado:
/// doble clic para editar y menú contextual para editar/eliminar.
/// </summary>
public static class DataGridRowActions
{
    public static readonly DependencyProperty EditCommandProperty = DependencyProperty.RegisterAttached(
        "EditCommand",
        typeof(ICommand),
        typeof(DataGridRowActions),
        new PropertyMetadata(null, OnActionsChanged));

    public static readonly DependencyProperty DeleteCommandProperty = DependencyProperty.RegisterAttached(
        "DeleteCommand",
        typeof(ICommand),
        typeof(DataGridRowActions),
        new PropertyMetadata(null, OnActionsChanged));

    public static readonly DependencyProperty EditLabelProperty = DependencyProperty.RegisterAttached(
        "EditLabel",
        typeof(string),
        typeof(DataGridRowActions),
        new PropertyMetadata(null));

    public static readonly DependencyProperty DeleteLabelProperty = DependencyProperty.RegisterAttached(
        "DeleteLabel",
        typeof(string),
        typeof(DataGridRowActions),
        new PropertyMetadata(null));

    public static ICommand? GetEditCommand(DependencyObject element)
        => (ICommand?)element.GetValue(EditCommandProperty);

    public static void SetEditCommand(DependencyObject element, ICommand? value)
        => element.SetValue(EditCommandProperty, value);

    public static ICommand? GetDeleteCommand(DependencyObject element)
        => (ICommand?)element.GetValue(DeleteCommandProperty);

    public static void SetDeleteCommand(DependencyObject element, ICommand? value)
        => element.SetValue(DeleteCommandProperty, value);

    public static string? GetEditLabel(DependencyObject element)
        => (string?)element.GetValue(EditLabelProperty);

    public static void SetEditLabel(DependencyObject element, string? value)
        => element.SetValue(EditLabelProperty, value);

    public static string? GetDeleteLabel(DependencyObject element)
        => (string?)element.GetValue(DeleteLabelProperty);

    public static void SetDeleteLabel(DependencyObject element, string? value)
        => element.SetValue(DeleteLabelProperty, value);

    private static void OnActionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid)
            return;

        grid.PreviewMouseDoubleClick -= OnPreviewMouseDoubleClick;
        grid.PreviewMouseRightButtonDown -= OnPreviewMouseRightButtonDown;

        if (HasActions(grid))
        {
            grid.PreviewMouseDoubleClick += OnPreviewMouseDoubleClick;
            grid.PreviewMouseRightButtonDown += OnPreviewMouseRightButtonDown;
        }
        else
        {
            grid.ContextMenu = null;
        }
    }

    private static bool HasActions(DataGrid grid)
        => GetEditCommand(grid) is not null || GetDeleteCommand(grid) is not null;

    private static void OnPreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid || e.ChangedButton != MouseButton.Left)
            return;

        var row = GetRow(grid, e.OriginalSource as DependencyObject);
        var command = GetEditCommand(grid);

        if (row is null || command is null)
            return;

        grid.SelectedItem = row.Item;

        if (!command.CanExecute(row.Item))
            return;

        command.Execute(row.Item);
        e.Handled = true;
    }

    private static void OnPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid)
            return;

        var row = GetRow(grid, e.OriginalSource as DependencyObject);
        if (row is null)
        {
            grid.ContextMenu = null;
            return;
        }

        grid.SelectedItem = row.Item;

        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };

        AddMenuItem(menu, GetEditCommand(grid), GetEditLabel(grid) ?? "Editar", row.Item);
        AddMenuItem(menu, GetDeleteCommand(grid), GetDeleteLabel(grid) ?? "Eliminar", row.Item);

        grid.ContextMenu = menu;
    }

    private static void AddMenuItem(ContextMenu menu, ICommand? command, string header, object? parameter)
    {
        if (command is null)
            return;

        menu.Items.Add(new UiMenuItem
        {
            Header = header,
            Command = command,
            CommandParameter = parameter,
        });
    }

    private static DataGridRow? GetRow(DataGrid grid, DependencyObject? source)
        => source is null ? null : ItemsControl.ContainerFromElement(grid, source) as DataGridRow;
}
