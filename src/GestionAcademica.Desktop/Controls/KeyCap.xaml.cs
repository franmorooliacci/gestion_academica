using System.Windows;
using System.Windows.Controls;

namespace GestionAcademica.Desktop.Controls;

/// <summary>Tecla individual de una leyenda de atajos (Enter, Ctrl+N, F5, ...).</summary>
public partial class KeyCap : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(KeyCap),
        new PropertyMetadata(string.Empty));

    public KeyCap() => InitializeComponent();

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
