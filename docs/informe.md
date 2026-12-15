---
title: "Gestión Académica"
subtitle: "Sistema de Gestión Académica — Seminario I"
author: |
  Integrantes: Franco Moro Oliacci y Tomás Castellano  
  Docente: Federico Severino Guimpel
lang: es
header-includes:
  - \usepackage[table]{xcolor}
  - \usepackage{float}
  - \usepackage[section]{placeins}
  - \renewcommand{\bottomfraction}{0.5}
  - \floatplacement{figure}{H}
  - \linespread{1.15}\selectfont
  - \renewcommand{\arraystretch}{1.08}
  - \rowcolors{2}{gray!10}{white}
  - \usepackage{etoolbox}
  - \AtBeginEnvironment{longtable}{\footnotesize}
  - \setlength{\intextsep}{6pt plus 2pt minus 2pt}
  - \setlength{\abovecaptionskip}{4pt}
  - \makeatletter
  - \newcommand{\subtitle}[1]{\gdef\@subtitle{#1}}
  - \def\@subtitle{}
  - \renewcommand{\maketitle}{\begin{titlepage}\centering\vspace*{1.6cm}{\Huge\bfseries\@title\par}\vspace{0.5cm}{\Large\@subtitle\par}\vspace{1.6cm}{\large\lineskip0.75em\begin{tabular}[t]{c}\@author\end{tabular}\par}\vfill\@thanks\end{titlepage}\setcounter{page}{2}}
  - \makeatother
---

```{=latex}
\clearpage
```

## 1. Introducción

### 1.1 Contexto y objetivo

La gestión académica involucra personas, roles, planes de estudio, inscripciones a
carreras, cursadas, exámenes finales, actas y certificados. Administrar esa información
de forma manual o con planillas separadas genera duplicaciones, errores en los controles
(cupos, correlatividades, ventanas de inscripción) y dificultad para consultar el estado
de cada expediente.

**Gestión Académica** centraliza esa operación en un único backend y ofrece dos canales:
una aplicación de escritorio para el personal administrativo y un portal web para alumnos
y profesores. Toda la lógica de negocio y el acceso a datos viven en el servidor; ambos
clientes consumen únicamente la API REST.

**Objetivo general:** implementar el ciclo académico completo, desde la configuración del
plan de estudios hasta la emisión y validación de certificados, con reglas centralizadas
y control de acceso por rol.

**Objetivos específicos:**

- Gestionar personas, roles, carreras, materias, correlatividades, períodos, comisiones y
  asignaciones docentes.
- Administrar inscripciones a carrera, reinscripciones, cursadas y exámenes finales
  respetando ventanas, cupos y correlatividades.
- Registrar condiciones de cursada, cerrar actas de examen y emitir certificados con
  validación pública por QR.
- Exponer toda la funcionalidad mediante una API REST segura basada en JWT.

## 2. Requerimientos y roles

### 2.1 Requerimientos funcionales

| Módulo | Funcionalidad principal |
|---|---|
| Sesión y cuenta | Login según cliente (`desktop`/`web`), renovación de sesión, edición de datos personales, cambio de contraseña y cambio de rol activo en la web si la persona tiene ambos roles. |
| Personas y roles | Alta, edición, baja lógica, reactivación y asignación de roles; consulta del expediente completo de una persona. |
| Catálogo académico | ABM de carreras, materias y períodos; correlatividades sin duplicados ni ciclos directos; apertura/cierre de ventanas de cursadas y finales. |
| Oferta académica | Comisiones con turno, modalidad, cupo y lista de espera opcionales; asignaciones docentes por materia o comisión con cargo y vigencia. |
| Inscripciones | Inscripción a carrera, cambio de estado del expediente, reinscripción anual, inscripción/baja a cursadas y a mesas de examen. |
| Exámenes y actas | Programación de mesas; cierre de acta con presentes, ausentes y notas; descarga del acta oficial en PDF. |
| Certificados | Generación, descarga y validación pública de analítico, constancia de inscripción y constancia de alumno regular. |

### 2.2 Requerimientos no funcionales

- **API-First:** ningún cliente accede a la base de datos; la lógica crítica vive en el backend.
- **Seguridad:** JWT + BCrypt, autorización por rol activo y cliente, y control de
  titularidad o asignación docente en cada consulta.
- **Integridad:** claves únicas y foráneas, baja lógica para preservar el historial y
  transacciones para operaciones de cupo.
- **Concurrencia:** inscripción y baja a comisiones con bloqueo pesimista
  (`SELECT ... FOR UPDATE`).
- **Errores uniformes:** `ProblemDetails` con códigos HTTP coherentes (400, 401, 403, 404,
  409).

### 2.3 Roles y canales de acceso

| Rol | Canal | Alcance principal |
|---|---|---|
| `administrativo` | Escritorio WPF (`client = desktop`) | Opera catálogo académico, personas, inscripciones, comisiones, mesas y consulta de actas. |
| `alumno` | Portal web Blazor WASM (`client = web`) | Gestiona su propia carrera, reinscripción, cursadas, finales y certificados. |
| `profesor` | Portal web Blazor WASM (`client = web`) | Consulta sus comisiones y mesas asignadas, carga condiciones y cierra actas. |
| Público | Navegador sin sesión | Valida certificados por código QR. |

El escritorio es exclusivo del rol `administrativo`; la web es el canal de `alumno` y
`profesor`. El login recibe el cliente y el token solo incluye los roles habilitados para
ese cliente.

### 2.4 Matriz de acciones por rol

| Acción | Administrativo | Alumno | Profesor |
|---|:---:|:---:|:---:|
| Iniciar sesión / renovar sesión / cambiar contraseña | ✔ | ✔ | ✔ |
| Editar datos personales propios | ✔ | ✔ | ✔ |
| Gestionar personas, roles y bajas lógicas | ✔ | — | — |
| Gestionar carreras, materias y correlatividades | ✔ | — | — |
| Gestionar períodos y ventanas de inscripción | ✔ | — | — |
| Gestionar comisiones y asignaciones docentes | ✔ | — | — |
| Inscribir a carrera y cambiar estado del expediente | ✔ | — | — |
| Reinscribirse en la carrera | — | ✔ (propia) | — |
| Consultar catálogo de carreras, materias, períodos, comisiones y mesas | ✔ | ✔ | ✔ |
| Ver / inscribirse / darse de baja en cursadas | ✔ (solo lectura) | ✔ (propias) | ✔ (asignadas) |
| Cargar condición de cursada (`regular`/`libre`) | — | — | ✔ (asignada) |
| Programar mesas de examen | ✔ | — | — |
| Inscribirse / darse de baja a finales | ✔ (solo lectura) | ✔ (propios) | — |
| Cerrar acta y descargar acta PDF | — | — | ✔ (asignada) |
| Generar, listar y descargar certificados propios | — | ✔ | — |
| Validar certificado por código QR | Público | Público | Público |

## 3. Arquitectura

### 3.1 Visión general

El sistema sigue una arquitectura **API-First** en capas, con dos clientes que consumen
únicamente la API REST y un backend que concentra la lógica de negocio y el acceso a datos.

`GestionAcademica.Shared.Contracts` contiene enums con `[EnumMember]` (serializados como
string en JSON), DTOs y constantes compartidas entre API y clientes.

### 3.2 Capas y tecnologías

| Proyecto / capa | Responsabilidad y tecnología |
|---|---|
| `Shared.Contracts` | Enums, DTOs, `AppRoles` y `Calificaciones`; sin dependencias externas. |
| `Domain` | Entidades POCO, excepciones y reglas de negocio: correlatividad, cupo, estado académico, avance y ventana de inscripción. |
| `Application` | Casos de uso CQRS con MediatR, validadores FluentValidation e interfaces de servicios. |
| `Infrastructure` | DbContext con mapeo manual Database First (EF Core 9 + SQL), JWT/BCrypt, QuestPDF/QRCoder, almacenamiento y seeding. |
| `Api` | ASP.NET Core Web API, policies por rol activo, middleware global de errores, Swagger. |
| `Desktop` | WPF + CommunityToolkit.Mvvm + WPF-UI 4, clientes HTTP tipados. |
| `Web` | Blazor WASM standalone + Fluent UI Blazor, clientes HTTP tipados. |

### 3.3 Decisiones de diseño

- **Database First:** el esquema se define en `database/schema.sql` y el modelo EF se mapea
  manualmente sin migraciones. Las columnas con `ñ` (`año`, `duracion_años`,
  `año_en_carrera`, `año_ultima_reinscripcion`) se mapean con `HasColumnName` a
  propiedades ASCII; cada entidad declara `HasKey` y sus FKs explícitamente porque los
  identificadores tienen prefijo `id_`.
- **CQRS con MediatR:** cada operación es un comando o consulta con su handler; los
  controllers delegan y traducen a HTTP.
- **Reglas de negocio en Domain:** cupos, correlatividades, ventanas y acreditación académica
  se implementan como servicios estáticos sin dependencia de EF.
- **Transacciones:** la inscripción y baja a comisiones usan transacción y bloqueo
  pesimista `SELECT ... FOR UPDATE` sobre la fila de la comisión.
- **Errores uniformes:** excepciones de dominio y validación traducidas por un middleware
  global a `ProblemDetails`.

```{=latex}
\begin{figure}[H]
\centering
\includegraphics[width=0.78\linewidth]{arquitectura.png}
\caption{Arquitectura de Gestión Académica}
\end{figure}
```

```{=latex}
\newgeometry{left=0.8cm,right=0.8cm,top=0.9cm,bottom=1.5cm}
\section{4. Modelo de datos}
\subsection{4.1 Diagrama Entidad-Relación}
\begingroup
\vfill
\centering
\includegraphics[angle=90,height=0.92\textheight,keepaspectratio]{der.png}
\par\vfill
\endgroup
\restoregeometry
```

### 4.2 Integridad y borrado lógico

- Las claves foráneas usan `RESTRICT` (base de datos y EF Core). Las únicas eliminaciones
  físicas son correlatividades y la compensación de un certificado fallido; el resto usa
  baja lógica o conserva el historial.
- Tienen baja lógica con `HasQueryFilter` (columnas `activo`/`activa`): `roles`,
  `personas`, `personas_roles`, `carreras`, `materias`, `asignaciones_docentes`,
  `periodos`, `comisiones` y `examenes`.
- Las consultas de regularidad, aprobación, avance y certificados usan
  `IgnoreQueryFilters()`: una materia, comisión o mesa desactivada sigue contando para
  quien ya la cursó o rindió. Una inscripción en estado `baja` no cuenta como regularizada.
- Los enums se serializan como string en JSON y como columna de tipo enumeración en la
  base de datos; los enums nullable usan `NullableEnumMemberValueConverter<T>`.

## 5. Seguridad y autorización

### 5.1 Autenticación

El login (`POST /api/auth/login`) recibe `username`, `password` y `client` (`desktop` o
`web`), valida la contraseña BCrypt de la persona activa y emite un JWT con `sub`, roles
habilitados para el cliente, `active_role`, `client` y claim `carreras` para alumnos. El
cliente define el alcance: `desktop` → solo `administrativo`; `web` → `alumno` y/o
`profesor`. `POST /api/auth/refresh` renueva incluso un token vencido, revalidando perfil
y rol activo contra la base. `POST /api/auth/switch-role` permite cambiar el rol activo en
la web si la persona tiene ambos roles.

### 5.2 Autorización y control de alcance

Cada endpoint declara una policy sobre el rol activo (`RequireActiveRole` exige que el
rol activo esté permitido y presente entre los roles del token): `[Authorize]`,
`Administrativo`, `Alumno`, `Profesor`, `AdministrativoOAlumno` y
`AdministrativoOProfesor`.

Además, los handlers aplican doble control usando la identidad del token:

- **Alumno:** solo opera sobre sus propias inscripciones, cursadas, exámenes y
  certificados; un acceso ajeno devuelve 403.
- **Profesor:** solo lee/escribe materias y comisiones con asignación docente vigente.
- **Administrativo:** no puede quitar el rol ni dar de baja al último administrativo
  activo; la edición propia de datos no cambia roles ni estado de cuenta.
- **Certificados:** se guardan fuera de `wwwroot`; la descarga exige titularidad y la
  validación por QR es anónima y devuelve solo datos no sensibles.

Los errores se traducen en `ExceptionHandlingMiddleware` a `ProblemDetails`
(`application/problem+json`): 401 credenciales, 403 acceso denegado, 404 inexistente, 409
conflictos de cupo/correlatividad/ventana o datos, 400 regla de negocio/validación y 500
error no controlado.

## 6. Flujo general del ciclo académico

El siguiente diagrama resume el recorrido completo de un alumno y las tablas que
intervienen en cada etapa, desde el alta del expediente hasta la validación del
certificado.

![Flujo general del ciclo académico](flujo-general.png){width=80%}

### 6.1 Inscripción a cursada (detalle)

Este es el proceso con más controles del sistema: involucra la inscripción a carrera del
alumno, las correlatividades, el período, la comisión y la lista de espera.

![Diagrama de flujo de la inscripción a una cursada](flujo-inscripcion-cursada.png){width=65%}

La baja a una comisión requiere las mismas condiciones de ventana y fecha. Si la
inscripción estaba `inscripto`, pasa a `baja` y promueve al primer alumno `en_espera`
(por fecha de inscripción y, a igual fecha, por id) dentro de la misma transacción.

### 6.2 Reglas de regularidad, exámenes, certificados e historial

- **Regularidad y aprobación:** una cursada regularizada es una inscripción en estado
  `inscripto` con condición `regular`; `libre`, `en_espera` y `baja` no regularizan. Una
  materia está aprobada con un final de nota ≥ 6. El avance se clasifica como `aprobada`,
  `regular`, `cursando`, `habilitada` o `no_habilitada`.
- **Finales y actas:** la inscripción a una mesa exige mesa activa, inscripción a carrera
  activa y estar reinscripto para el año, materia de la carrera, ventana de finales abierta,
  fecha futura y ausencia de duplicados. La baja solo se permite en estado `inscripto`, con
  ventana abierta y mesa futura. El profesor asignado cierra el acta con `presente` (nota
  1–10) o `ausente` (sin nota); la descarga del PDF también exige asignación vigente.
- **Reinscripción:** actualiza el año de última reinscripción y reactiva la inscripción a
  carrera. El servidor exige un único año académico con alguna ventana abierta y que el año
  solicitado coincida; es requisito previo para cursadas y finales.
- **Certificados:** el alumno genera sobre su propia inscripción a carrera analítico,
  constancia de inscripción o alumno regular. El PDF se genera con QuestPDF, lleva un
  código aleatorio de 32 caracteres y un QR con la URL pública de validación, y se guarda
  en carpeta protegida. El analítico incluye el historial y el avance sobre el plan
  vigente; alumno regular exige cursada activa en el último período y reinscripción del
  año. La validación es anónima y acotada a datos no sensibles.
- **Historial:** las bajas son lógicas y no borran cursadas, notas ni certificados; las
  mesas dadas de baja no admiten nuevas inscripciones pero conservan las existentes.

## 7. API REST

Base de desarrollo: `http://localhost:5125`; Swagger en `/swagger`. Autenticación con
`Authorization: Bearer <token>`. JSON en `camelCase`, enums como string según
`[EnumMember]` y errores `ProblemDetails`.

| Módulo / ruta base | Endpoints principales | Roles autorizados |
|:-----------------|:----------------------------------------|:------------------------------|
| `/api/auth` | `POST /login`, `POST /refresh`; `GET /me`, `POST /change-password`, `POST /switch-role`. | Público / autenticado (web para switch-role) |
| `/api/cuenta` | `GET/PUT /persona`, `GET /estado-academico`, `GET /avance`. | Autenticado; avance solo `alumno` |
| `/api/personas` y `/api/roles` | CRUD de personas, `GET /{id}/perfil`, `GET /roles`. | `administrativo` |
| `/api/carreras`, `/api/materias` y `/api/periodos` | CRUD y correlatividades; `PATCH /periodos/{id}/ventanas`. | Lectura autenticado; escritura `administrativo` |
| `/api/comisiones` y `/api/asignaciones-docentes` | CRUD de comisiones; asignaciones (consulta de las propias para profesor). | Lectura `administrativo`/`profesor`; escritura `administrativo` |
| `/api/inscripciones-carrera` | Listado, alta, cambio de estado y `POST /{id}/reinscribir`. | Lectura `administrativo`/`alumno`; escritura según operación |
| `/api/inscripciones-comision` | Listado con alcance, alta, baja y `PATCH /{id}/condicion`. | Lectura autenticado con alcance; alta/baja `alumno`; condición `profesor` |
| `/api/examenes` | Mesas, inscripciones a finales, `PATCH /{id}/acta` y `GET /{id}/acta/pdf`. | Lectura con alcance; mesas `administrativo`; inscripciones `alumno`; acta `profesor` |
| `/api/certificados` | Listado, generación, descarga y `GET /validar/{codigo}`. | `alumno` dueño; validación pública anónima |
