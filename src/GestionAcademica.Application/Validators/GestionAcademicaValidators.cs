using FluentValidation;
using GestionAcademica.Application.UseCases.Auth;
using GestionAcademica.Application.UseCases.GestionAcademica;
using GestionAcademica.Shared.Contracts.Validation;

namespace GestionAcademica.Application.Validators;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.Client).NotNull();
    }
}

public sealed class CambiarContrasenaCommandValidator : AbstractValidator<CambiarContrasenaCommand>
{
    public CambiarContrasenaCommandValidator()
    {
        RuleFor(x => x.IdPersona).GreaterThan(0);
        RuleFor(x => x.Request.ContrasenaActual).NotEmpty();
        RuleFor(x => x.Request.ContrasenaNueva).NotEmpty().MinimumLength(8);
    }
}

public sealed class CreateCarreraCommandValidator : AbstractValidator<CreateCarreraCommand>
{
    public CreateCarreraCommandValidator()
    {
        RuleFor(x => x.Request.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.TituloOtorgado).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.DuracionAnios).GreaterThan((short)0);
    }
}

public sealed class UpdateCarreraCommandValidator : AbstractValidator<UpdateCarreraCommand>
{
    public UpdateCarreraCommandValidator()
    {
        RuleFor(x => x.Request.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.TituloOtorgado).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.DuracionAnios).GreaterThan((short)0);
    }
}

public sealed class CreateMateriaCommandValidator : AbstractValidator<CreateMateriaCommand>
{
    public CreateMateriaCommandValidator()
    {
        RuleFor(x => x.Request.IdCarrera).GreaterThan(0);
        RuleFor(x => x.Request.Codigo).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Request.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.AnioEnCarrera).GreaterThan((short)0);
        RuleFor(x => x.Request.CargaHorariaTotal).GreaterThan(0);
    }
}

public sealed class UpdateMateriaCommandValidator : AbstractValidator<UpdateMateriaCommand>
{
    public UpdateMateriaCommandValidator()
    {
        RuleFor(x => x.Request.IdCarrera).GreaterThan(0);
        RuleFor(x => x.Request.Codigo).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Request.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.AnioEnCarrera).GreaterThan((short)0);
        RuleFor(x => x.Request.CargaHorariaTotal).GreaterThan(0);
    }
}

public sealed class CreatePeriodoCommandValidator : AbstractValidator<CreatePeriodoCommand>
{
    public CreatePeriodoCommandValidator()
    {
        RuleFor(x => x.Request.Anio).InclusiveBetween((short)2000, (short)2100);
        RuleFor(x => x.Request.FechaFin).GreaterThanOrEqualTo(x => x.Request.FechaInicio);
    }
}

public sealed class UpdatePeriodoCommandValidator : AbstractValidator<UpdatePeriodoCommand>
{
    public UpdatePeriodoCommandValidator()
    {
        RuleFor(x => x.Request.Anio).InclusiveBetween((short)2000, (short)2100);
        RuleFor(x => x.Request.FechaFin).GreaterThanOrEqualTo(x => x.Request.FechaInicio);
    }
}

public sealed class CreateComisionCommandValidator : AbstractValidator<CreateComisionCommand>
{
    public CreateComisionCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPeriodo).GreaterThan(0);
        RuleFor(x => x.Request.Codigo).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Request.CupoMaximo).GreaterThan(0).When(x => x.Request.CupoMaximo.HasValue);
        RuleFor(x => x.Request.ListaEsperaMaxima).GreaterThanOrEqualTo(0).When(x => x.Request.ListaEsperaMaxima.HasValue);
    }
}

public sealed class UpdateComisionCommandValidator : AbstractValidator<UpdateComisionCommand>
{
    public UpdateComisionCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPeriodo).GreaterThan(0);
        RuleFor(x => x.Request.Codigo).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Request.CupoMaximo).GreaterThan(0).When(x => x.Request.CupoMaximo.HasValue);
        RuleFor(x => x.Request.ListaEsperaMaxima).GreaterThanOrEqualTo(0).When(x => x.Request.ListaEsperaMaxima.HasValue);
    }
}

public sealed class CreatePersonaCommandValidator : AbstractValidator<CreatePersonaCommand>
{
    public CreatePersonaCommandValidator()
    {
        RuleFor(x => x.Request.Nombre).NotEmpty().WithMessage(PersonaValidation.NombreRequerido)
            .MaximumLength(PersonaValidation.NombreMaxLength);
        RuleFor(x => x.Request.Apellido).NotEmpty().WithMessage(PersonaValidation.ApellidoRequerido)
            .MaximumLength(PersonaValidation.ApellidoMaxLength);
        RuleFor(x => x.Request.Dni).NotEmpty().WithMessage(PersonaValidation.DniRequerido)
            .Must(PersonaValidation.EsDniValido).WithMessage(PersonaValidation.DniFormato);
        RuleFor(x => x.Request.Telefono).NotEmpty().WithMessage(PersonaValidation.TelefonoRequerido)
            .Must(PersonaValidation.EsTelefonoValido).WithMessage(PersonaValidation.TelefonoFormato);
        RuleFor(x => x.Request.Domicilio).NotEmpty().WithMessage(PersonaValidation.DomicilioRequerido)
            .Must(PersonaValidation.EsDomicilioValido)
            .WithMessage($"El domicilio no puede superar los {PersonaValidation.DomicilioMaxLength} caracteres.");
        RuleFor(x => x.Request.Email).NotEmpty().WithMessage(PersonaValidation.EmailRequerido)
            .Must(PersonaValidation.EsEmailValido).WithMessage(PersonaValidation.EmailFormato);
        RuleFor(x => x.Request.Username).NotEmpty().MaximumLength(PersonaValidation.UsernameMaxLength);
        RuleFor(x => x.Request.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Request.FechaNacimiento).LessThan(DateOnly.FromDateTime(DateTime.Today));
    }
}

public sealed class UpdatePersonaCommandValidator : AbstractValidator<UpdatePersonaCommand>
{
    public UpdatePersonaCommandValidator()
    {
        RuleFor(x => x.Request.Nombre).NotEmpty().WithMessage(PersonaValidation.NombreRequerido)
            .MaximumLength(PersonaValidation.NombreMaxLength);
        RuleFor(x => x.Request.Apellido).NotEmpty().WithMessage(PersonaValidation.ApellidoRequerido)
            .MaximumLength(PersonaValidation.ApellidoMaxLength);
        RuleFor(x => x.Request.Dni).NotEmpty().WithMessage(PersonaValidation.DniRequerido)
            .Must(PersonaValidation.EsDniValido).WithMessage(PersonaValidation.DniFormato);
        RuleFor(x => x.Request.Telefono).NotEmpty().WithMessage(PersonaValidation.TelefonoRequerido)
            .Must(PersonaValidation.EsTelefonoValido).WithMessage(PersonaValidation.TelefonoFormato);
        RuleFor(x => x.Request.Domicilio).NotEmpty().WithMessage(PersonaValidation.DomicilioRequerido)
            .Must(PersonaValidation.EsDomicilioValido)
            .WithMessage($"El domicilio no puede superar los {PersonaValidation.DomicilioMaxLength} caracteres.");
        RuleFor(x => x.Request.Email).NotEmpty().WithMessage(PersonaValidation.EmailRequerido)
            .Must(PersonaValidation.EsEmailValido).WithMessage(PersonaValidation.EmailFormato);
        RuleFor(x => x.Request.Username).NotEmpty().MaximumLength(PersonaValidation.UsernameMaxLength);
        RuleFor(x => x.Request.FechaNacimiento).LessThan(DateOnly.FromDateTime(DateTime.Today));
    }
}

public sealed class UpdateMiPersonaCommandValidator : AbstractValidator<UpdateMiPersonaCommand>
{
    public UpdateMiPersonaCommandValidator()
    {
        RuleFor(x => x.Solicitante.IdPersona).GreaterThan(0);
        RuleFor(x => x.Request.Nombre).NotEmpty().WithMessage(PersonaValidation.NombreRequerido)
            .MaximumLength(PersonaValidation.NombreMaxLength);
        RuleFor(x => x.Request.Apellido).NotEmpty().WithMessage(PersonaValidation.ApellidoRequerido)
            .MaximumLength(PersonaValidation.ApellidoMaxLength);
        RuleFor(x => x.Request.Dni).NotEmpty().WithMessage(PersonaValidation.DniRequerido)
            .Must(PersonaValidation.EsDniValido).WithMessage(PersonaValidation.DniFormato);
        RuleFor(x => x.Request.Telefono).NotEmpty().WithMessage(PersonaValidation.TelefonoRequerido)
            .Must(PersonaValidation.EsTelefonoValido).WithMessage(PersonaValidation.TelefonoFormato);
        RuleFor(x => x.Request.Domicilio).NotEmpty().WithMessage(PersonaValidation.DomicilioRequerido)
            .Must(PersonaValidation.EsDomicilioValido)
            .WithMessage($"El domicilio no puede superar los {PersonaValidation.DomicilioMaxLength} caracteres.");
        RuleFor(x => x.Request.Email).NotEmpty().WithMessage(PersonaValidation.EmailRequerido)
            .Must(PersonaValidation.EsEmailValido).WithMessage(PersonaValidation.EmailFormato);
        RuleFor(x => x.Request.FechaNacimiento).LessThan(DateOnly.FromDateTime(DateTime.Today));
    }
}

public sealed class CreateAsignacionDocenteCommandValidator : AbstractValidator<CreateAsignacionDocenteCommand>
{
    public CreateAsignacionDocenteCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPersona).GreaterThan(0);
        RuleFor(x => x.Request.FechaHasta)
            .GreaterThanOrEqualTo(x => x.Request.FechaDesde)
            .When(x => x.Request.FechaHasta.HasValue);
    }
}

public sealed class UpdateAsignacionDocenteCommandValidator : AbstractValidator<UpdateAsignacionDocenteCommand>
{
    public UpdateAsignacionDocenteCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPersona).GreaterThan(0);
        RuleFor(x => x.Request.FechaHasta)
            .GreaterThanOrEqualTo(x => x.Request.FechaDesde)
            .When(x => x.Request.FechaHasta.HasValue);
    }
}

public sealed class CreateInscripcionCarreraCommandValidator : AbstractValidator<CreateInscripcionCarreraCommand>
{
    public CreateInscripcionCarreraCommandValidator()
    {
        RuleFor(x => x.Request.IdPersona).GreaterThan(0);
        RuleFor(x => x.Request.IdCarrera).GreaterThan(0);
    }
}

public sealed class ReinscribirCommandValidator : AbstractValidator<ReinscribirCommand>
{
    public ReinscribirCommandValidator()
    {
        RuleFor(x => x.Request.Anio).InclusiveBetween((short)2000, (short)2100);
    }
}

public sealed class UpdateEstadoInscripcionCarreraCommandValidator
    : AbstractValidator<UpdateEstadoInscripcionCarreraCommand>
{
    public UpdateEstadoInscripcionCarreraCommandValidator()
    {
        RuleFor(x => x.Request.Estado).IsInEnum();
    }
}

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.PersonaId).GreaterThan(0);
        RuleFor(x => x.Client).IsInEnum();
    }
}

public sealed class SwitchRoleCommandValidator : AbstractValidator<SwitchRoleCommand>
{
    public SwitchRoleCommandValidator()
    {
        RuleFor(x => x.PersonaId).GreaterThan(0);
        RuleFor(x => x.Role).NotEmpty();
        RuleFor(x => x.Client).IsInEnum();
    }
}

public sealed class CreateCorrelatividadCommandValidator : AbstractValidator<CreateCorrelatividadCommand>
{
    public CreateCorrelatividadCommandValidator()
    {
        RuleFor(x => x.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdMateriaRequisito).GreaterThan(0);
    }
}

public sealed class CreateInscripcionComisionCommandValidator : AbstractValidator<CreateInscripcionComisionCommand>
{
    public CreateInscripcionComisionCommandValidator()
    {
        RuleFor(x => x.Request.IdInscripcionCarrera).GreaterThan(0);
        RuleFor(x => x.Request.IdComision).GreaterThan(0);
    }
}

public sealed class UpdateCondicionInscripcionComisionCommandValidator
    : AbstractValidator<UpdateCondicionInscripcionComisionCommand>
{
    public UpdateCondicionInscripcionComisionCommandValidator()
    {
        RuleFor(x => x.Request.Condicion).IsInEnum();
    }
}

public sealed class ActualizarCondicionesInscripcionComisionCommandValidator
    : AbstractValidator<ActualizarCondicionesInscripcionComisionCommand>
{
    public ActualizarCondicionesInscripcionComisionCommandValidator()
    {
        RuleFor(x => x.Request.Items).NotNull().NotEmpty();
        RuleForEach(x => x.Request.Items).ChildRules(item =>
        {
            item.RuleFor(x => x.IdInscripcionComision).GreaterThan(0);
            item.RuleFor(x => x.Condicion).IsInEnum();
        });
    }
}

public sealed class CreateExamenCommandValidator : AbstractValidator<CreateExamenCommand>
{
    public CreateExamenCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPeriodo).GreaterThan(0).When(x => x.Request.IdPeriodo.HasValue);
    }
}

public sealed class UpdateExamenCommandValidator : AbstractValidator<UpdateExamenCommand>
{
    public UpdateExamenCommandValidator()
    {
        RuleFor(x => x.Request.IdMateria).GreaterThan(0);
        RuleFor(x => x.Request.IdPeriodo).GreaterThan(0).When(x => x.Request.IdPeriodo.HasValue);
    }
}

public sealed class CreateInscripcionExamenCommandValidator : AbstractValidator<CreateInscripcionExamenCommand>
{
    public CreateInscripcionExamenCommandValidator()
    {
        RuleFor(x => x.Request.IdInscripcionCarrera).GreaterThan(0);
        RuleFor(x => x.Request.IdExamen).GreaterThan(0);
    }
}

public sealed class CerrarActaExamenCommandValidator : AbstractValidator<CerrarActaExamenCommand>
{
    public CerrarActaExamenCommandValidator()
    {
        RuleFor(x => x.Request.Items).NotNull();
        RuleForEach(x => x.Request.Items).ChildRules(item =>
        {
            item.RuleFor(x => x.IdInscripcionExamen).GreaterThan(0);
            item.RuleFor(x => x.Nota).InclusiveBetween(1m, 10m).When(x => x.Nota.HasValue);
        });
    }
}
