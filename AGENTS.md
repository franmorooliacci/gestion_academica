# AGENTS.md — GestionAcademica

Guía para agentes de IA y desarrolladores que trabajen en este repositorio.

## Stack
- .NET 10 (LTS). Todo el ecosistema es .NET (la web Blazor es fase 3, aún no existe).
- Backend: ASP.NET Core Web API (ÚNICO punto de acceso a datos).
- Escritorio: WPF + MVVM (CommunityToolkit.Mvvm).
- ORM: EF Core 9 + Pomelo.EntityFrameworkCore.MySql 9.0.0. Pomelo todavía no publica soporte para EF Core 10; EF Core 9 corre sobre el runtime .NET 10. Modo **Database First**: la BD es la fuente de verdad, **sin migraciones Code First**.
- Base de datos: MySQL Server. Schema fuente de verdad: `database/schema.sql`.
- Auth: JWT custom + BCrypt. CQRS: MediatR. Validación: FluentValidation. PDFs: QuestPDF.
- Tests: xUnit. Unitarios de lógica pura + integración contra MySQL real en la base aislada `gestion_academica_test`.
- Autorización: JWT emitido por cliente (`desktop`/`web`) con roles acotados a ese cliente; las policies validan el rol activo (`active_role`) y el rol emitido.

## Regla de oro (API-First)
- Ningún cliente (Desktop ni futura Web) accede directamente a MySQL. Todo pasa por la API.
- La lógica crítica (cupos, correlatividades, actas) vive SOLO en el backend.

## Estructura
- `src/GestionAcademica.Shared.Contracts` → enums + DTOs + roles compartidos API ↔ clientes (proyecto hoja, sin dependencias).
- `src/GestionAcademica.Domain`           → entidades (POCOs), excepciones y reglas de dominio puras.
- `src/GestionAcademica.Application`      → casos de uso CQRS + validadores + interfaces.
- `src/GestionAcademica.Infrastructure`   → DbContext + configuraciones EF (Fluent API), servicios transaccionales (inscripción a comisiones), JWT, BCrypt, QuestPDF, seeding.
- `src/GestionAcademica.Api`              → backend único (controllers, middlewares, `Program.cs`).
- `src/GestionAcademica.Desktop`          → cliente WPF (fase 2).
- `tests/`                                → unit + integration.
  - `tests/GestionAcademica.UnitTests`          → correlatividades, cupos, JWT y reglas de autorización (sin BD).
  - `tests/GestionAcademica.IntegrationTests`   → MySQL real (base `gestion_academica_test`).

## Convenciones
- Proyectos con prefijo `GestionAcademica.*` (NO `Academic.` ni `SistemaAcademico`).
- Identificadores de BD: prefijo `id_` (`id_persona`, `id_comision`, ...). En C# las PK/FK se llaman
  `IdRol`, `IdPersona`, `IdComision`, etc.; la convención snake_case las mapea a `id_*`.
- EF **no autodetecta** esas PK: cada entidad requiere `HasKey(x => x.IdX)` explícito
  (la convención de EF solo reconoce `Id` o `<Tipo>Id`).
- ENUMs: viven en `Shared.Contracts` como `enum` con `[EnumMember(Value = "...")]`; se serializan
  como string en JSON y como columna ENUM en BD. El valor `mañana` se expone como `Turno.Maniana`.
- ENUMs **nullable** (ej. `InscripcionComision.Condicion`): `ApplyEnumConversions` (en
  `GestionAcademicaDbContext`) les aplica `NullableEnumMemberValueConverter<T>`. Nunca dejarlos sin
  converter: quedarían mapeados a int y la lectura/filtrado de esa columna fallaría.
- Columnas con `ñ` (`año`, `duracion_años`, `año_en_carrera`, `año_ultima_reinscripcion`):
  mapear con Fluent API (`HasColumnName("año")`) y propiedades `Anio`/`DuracionAnios`.
  Nunca usar identificadores con ñ en C#.
- Soft delete: columnas `activo`/`activa` con `HasQueryFilter`. El borrado lógico **no** borra
  historial académico: las consultas que calculan regularizadas/aprobadas, habilitación a finales y
  certificados usan `IgnoreQueryFilters()`, porque una materia o comisión desactivada sigue contando
  para quien ya la cursó. Una `InscripcionComision` en estado `baja` **no** cuenta como regularizada.
- Roles: `administrativo` (escritorio), `alumno` y `profesor` (web). Los nombres viven en
  `AppRoles`; las policies validan el rol activo del token, no cualquier rol de la persona.
- En `UpdatePersona`, `IdsRoles = null` significa "no modificar los roles"; una lista los sincroniza.
  El rol `administrativo` se gestiona desde el escritorio (alta, promoción y baja), con una única
  protección: no se puede quitar el rol ni dar de baja al último administrativo activo.
- Cambios de schema = editar `database/schema.sql` → re-aplicar → ajustar el mapeo EF
  (entidades + configuraciones). NO usar migraciones Code First.
- Errores: excepciones de dominio → middleware global → ProblemDetails.
- Tests: los unitarios no tocan la BD; los de integración usan la base aislada `gestion_academica_test`
  (el fixture la recrea y aplica `database/schema.sql`). Nunca apuntar tests a `gestion_academica`.

## UI de escritorio (fase 2)
- `docs/ui-conventions.md` es **normativa** para `src/GestionAcademica.Desktop`. Leerla antes de crear
  o modificar una vista.
- Stack visual fijo: **WPF-UI 4.x (Fluent / Windows 11)** + `CommunityToolkit.Mvvm`. No agregar otro toolkit.
- La pantalla `Views/PersonasPage.xaml` + `ViewModels/PersonasViewModel.cs` es el **molde de referencia**:
  toda pantalla nueva se copia estructuralmente de ahí. Las pantallas heredan de `PageViewModelBase`
  y los formularios de `EditorViewModelBase` (`ViewModels/Infrastructure/`).
- Reglas cortas: colores/tamaños solo desde `Themes/` con `DynamicResource`; ViewModels sin `System.Windows`
  y sin `HttpClient` (dependen de `IPersonasApi`-style interfaces); errores de API vía `ProblemDetails` →
  `InfoBar`; grillas densas y operables 100 % por teclado.

## Prohibido
- NO agregar tablas nuevas al schema (solo se permiten campos a tablas existentes).
- NO hardcodear credenciales reales (usar user-secrets / `appsettings.Development.json`).
- NO duplicar lógica de negocio en el cliente de escritorio.
- NO escribir archivos (en `/plan` ni en ningún lado) sin pedido explícito del usuario.

## Comandos
- `dotnet build GestionAcademica.slnx`
- `dotnet test GestionAcademica.slnx` (80 unitarios + 50 de integración; los de integración requieren MySQL local y usan la base `gestion_academica_test`)
- `dotnet test tests/GestionAcademica.UnitTests`
- `dotnet test tests/GestionAcademica.IntegrationTests` (conexión: `GESTIONACADEMICA_TEST_CONNECTION` o `appsettings.Development.json`)
- Levantar primero la API: `dotnet run --project src/GestionAcademica.Api --launch-profile http`
- Luego el escritorio (con la API corriendo): `dotnet run --project src/GestionAcademica.Desktop`
  (login: `administrativo` / `Administrativo1234!`)
- Si el escritorio queda colgado y bloquea el build (p. ej. `Ctrl+C` no le llegó):
  `Get-Process GestionAcademica.Desktop | Stop-Process -Force`
  (cerrar la ventana del shell ya apaga el proceso: `ShellWindow.Closed` llama a `Shutdown()`)
- Re-aplicar schema (desde `cmd`):
  `"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" --user=root --password=1234 --default-character-set=utf8mb4 gestion_academica < database\schema.sql`
- Cargar datos de demo (sobre una base recién creada, desde `cmd`):
  `"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" --user=root --password=1234 --default-character-set=utf8mb4 gestion_academica < database\seed_demo.sql`
- Scaffold de referencia (opcional, para inspeccionar el schema):
  `dotnet ef dbcontext scaffold "Server=localhost;Port=3306;Database=gestion_academica;Uid=root;Pwd=1234" Pomelo.EntityFrameworkCore.MySql -o Persistence -f`

## Datos de desarrollo (seed)
- Usuario administrativo: `administrativo` / `Administrativo1234!` (se crea al arrancar en Development).
- Roles: `administrativo`, `alumno`, `profesor`.
- `database/seed_demo.sql` agrega 3 carreras de IT, 30 materias con correlatividades, comisiones, docentes, alumnos, inscripciones, exámenes y actas. Los usuarios de demo usan la contraseña `Demo1234!`.
- El escritorio es exclusivo del rol `administrativo`; la web es el canal de `alumno` y `profesor`. El login recibe `client` (`desktop` o `web`) y el token solo incluye los roles habilitados para ese cliente.
- Las credenciales locales (`root`/`1234`, secreto JWT de desarrollo y usuarios seed) están versionadas a propósito para la demo académica. No reutilizarlas en un entorno real.
