using System.Windows.Controls;

namespace GestionAcademica.Desktop.Controls;

/// <summary>
/// Pie de grilla con contador, selector de tamaño de página y navegación.
/// Hereda el DataContext de la pantalla (<c>PageViewModelBase</c>).
/// </summary>
public partial class Pager : UserControl
{
    public Pager() => InitializeComponent();
}
