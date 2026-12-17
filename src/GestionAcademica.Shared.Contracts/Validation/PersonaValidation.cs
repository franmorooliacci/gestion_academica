using System.Text.RegularExpressions;

namespace GestionAcademica.Shared.Contracts.Validation;

/// <summary>
/// Reglas de validación de datos personales compartidas por API, escritorio y web.
/// El backend sigue siendo la autoridad final; estas funciones permiten mostrar el
/// mismo criterio en los formularios sin duplicar expresiones.
/// </summary>
public static class PersonaValidation
{
    public const int NombreMaxLength = 80;
    public const int ApellidoMaxLength = 80;
    public const int TelefonoMaxLength = 10;
    public const int DomicilioMaxLength = 200;
    public const int EmailMaxLength = 120;
    public const int UsernameMaxLength = 60;

    public const string NombreRequerido = "El nombre es obligatorio.";
    public const string ApellidoRequerido = "El apellido es obligatorio.";
    public const string DniRequerido = "El DNI es obligatorio.";
    public const string DniFormato =
        "El DNI debe tener 7 u 8 números y no puede estar compuesto solo por ceros.";
    public const string TelefonoRequerido = "El teléfono es obligatorio.";
    public const string TelefonoFormato =
        "El teléfono debe tener exactamente 10 números y no puede empezar por 0.";
    public const string DomicilioRequerido = "El domicilio es obligatorio.";
    public const string EmailRequerido = "El email es obligatorio.";
    public const string EmailFormato = "El email no tiene un formato válido.";

    public const string DniPattern = @"^[0-9]{7,8}$";
    public const string DniEntradaPattern = @"^[0-9.\s]+$";
    public const string TelefonoPattern = @"^[1-9][0-9]{9}$";
    public const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

    private static readonly Regex DniRegex = new(DniPattern, RegexOptions.CultureInvariant);
    private static readonly Regex TelefonoRegex = new(TelefonoPattern, RegexOptions.CultureInvariant);
    private static readonly Regex EmailRegex = new(EmailPattern, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public static bool TieneTexto(string? value, int maxLength)
        => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;

    /// <summary>
    /// Quita espacios y puntos antes de validar o persistir el DNI. El resultado
    /// debe guardarse como texto sin separadores.
    /// </summary>
    public static string NormalizarDni(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var caracteres = new char[value.Length];
        var cantidad = 0;
        foreach (var caracter in value)
        {
            if (caracter is '.' || char.IsWhiteSpace(caracter))
                continue;

            caracteres[cantidad++] = caracter;
        }

        return new string(caracteres, 0, cantidad);
    }

    public static bool EsDniValido(string? value)
    {
        var dni = NormalizarDni(value);
        return DniRegex.IsMatch(dni) && dni.Any(caracter => caracter != '0');
    }

    public static bool EsTelefonoValido(string? value)
        => value is not null && TelefonoRegex.IsMatch(value);

    public static bool EsDomicilioValido(string? value)
        => TieneTexto(value, DomicilioMaxLength);

    public static bool EsEmailValido(string? value)
        => value is not null
           && value.Trim().Length <= EmailMaxLength
           && EmailRegex.IsMatch(value.Trim());
}
