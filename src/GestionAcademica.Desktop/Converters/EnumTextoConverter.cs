using System.Globalization;
using System.Windows.Data;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.Converters;

/// <summary>Etiqueta legible para los enums de operación administrativa.</summary>
public sealed class EnumTextoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            TipoCarrera tipo => EnumTextos.TipoCarrera(tipo),
            Sexo sexo => EnumTextos.Sexo(sexo),
            RegimenCursada regimen => EnumTextos.RegimenCursada(regimen),
            Cuatrimestre cuatrimestre => EnumTextos.Cuatrimestre(cuatrimestre),
            TipoPeriodo tipo => EnumTextos.TipoPeriodo(tipo),
            Turno turno => EnumTextos.Turno(turno),
            ModalidadDictado modalidad => EnumTextos.ModalidadDictado(modalidad),
            CargoDocente cargo => EnumTextos.CargoDocente(cargo),
            EstadoInscripcionCarrera estado => EnumTextos.EstadoInscripcionCarrera(estado),
            EstadoInscripcionComision estadoComision => EnumTextos.EstadoInscripcionComision(estadoComision),
            EstadoInscripcionExamen estadoExamen => EnumTextos.EstadoInscripcionExamen(estadoExamen),
            CondicionCursada condicion => EnumTextos.CondicionCursada(condicion),
            null => string.Empty,
            _ => value.ToString() ?? string.Empty,
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
