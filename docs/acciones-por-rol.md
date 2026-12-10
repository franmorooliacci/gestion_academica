# Acciones por rol — GestionAcademica

> Fuente de verdad: controllers de `src/GestionAcademica.Api`, `Authorization/Policies.cs` y los
> handlers de `GestionAcademica.Application` (verificado al 2026-12-09).
> Complementa `docs/der.md` (modelo de datos y flujos detallados).

Roles del sistema:

| Rol | Cliente | Descripción |
|---|---|---|
| `administrativo` | Escritorio WPF (`client = desktop`) | Operación académica y administrativa. |
| `alumno` | Web (`client = web`) | Gestiona su propia carrera, cursadas, finales y certificados. |
| `profesor` | Web (`client = web`) | Consulta su actividad docente y completa condiciones/actas. |

---

## 1. Cómo se autoriza

- El login recibe `client` (`desktop` o `web`) y emite un JWT **solo con los roles habilitados para
  ese cliente**: `desktop` → `administrativo`; `web` → `alumno` y/o `profesor`.
- El token incluye el claim `active_role`. Las policies exigen que el rol activo esté permitido **y**
  que esté entre los roles emitidos (`Policies.RequireActiveRole`).
- Cada endpoint declara su policy; además, el handler restringe los datos a los que el rol puede ver
  (**doble control**: policy del endpoint + alcance en la consulta).

| Policy | Qué exige |
|---|---|
| `[Authorize]` | Cualquier usuario autenticado (cualquiera de los 3 roles). |
| `Policies.Administrativo` | `active_role = administrativo`. |
| `Policies.Alumno` | `active_role = alumno`. |
| `Policies.Profesor` | `active_role = profesor`. |
| `Policies.AdministrativoOAlumno` | `active_role` sea `administrativo` o `alumno`. |
| `Policies.AdministrativoOProfesor` | `active_role` sea `administrativo` o `profesor`. |

Los errores de autorización/negocio se devuelven como `ProblemDetails` (401/403/404/409/400 según el
caso, ver middleware global).

---

## 2. Matriz de acciones por rol

Leyenda: ✔ puede hacerlo · — no puede. El detalle de endpoints está en la sección 3.

### 2.1 Sesión y cuenta propia

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Iniciar sesión (`POST /api/auth/login`) | ✔ (desktop) | ✔ (web) | ✔ (web) |
| Renovar sesión (`POST /api/auth/refresh`) | ✔ | ✔ | ✔ |
| Ver mi perfil (`GET /api/auth/me`, `GET /api/cuenta/persona`) | ✔ | ✔ | ✔ |
| Editar mis datos personales (`PUT /api/cuenta/persona`) | ✔ | ✔ | ✔ |
| Cambiar mi contraseña (`POST /api/auth/change-password`) | ✔ | ✔ | ✔ |
| Cambiar rol activo (`POST /api/auth/switch-role`) | — (token de un solo rol) | ✔ si también es profesor | ✔ si también es alumno |
| Ver mi estado académico (`GET /api/cuenta/estado-academico`) | ✔ (propio, sin uso) | ✔ | ✔ (propio, sin uso) |
| Ver mi avance por carrera (`GET /api/cuenta/avance`) | — | ✔ | — |

> `PUT /api/cuenta/persona` **no** permite cambiar roles ni el estado activo: solo datos personales.
> La gestión de roles de una persona es exclusiva del administrativo.

### 2.2 Personas y roles

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Listar/buscar personas (`GET /api/personas`) | ✔ | — | — |
| Ver una persona (`GET /api/personas/{id}`) | ✔ | — | — |
| Ver expediente completo (`GET /api/personas/{id}/perfil`) | ✔ | — | — |
| Crear persona (`POST /api/personas`) | ✔ | — | — |
| Editar persona, roles y estado (`PUT /api/personas/{id}`) | ✔ | — | — |
| Dar de baja lógica (`DELETE /api/personas/{id}`) | ✔ | — | — |
| Listar roles (`GET /api/roles`) | ✔ | — | — |

**Protección del último administrativo**: no se puede quitar el rol `administrativo` ni dar de baja
(persona inactiva) al **último administrativo activo**. Es la única restricción sobre ese rol.

### 2.3 Catálogo académico

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Ver carreras (`GET /api/carreras`) | ✔ | ✔ (asignada) | — |
| Crear/editar/baja carrera | ✔ | — | — |
| Ver materias (`GET /api/materias`) | ✔ | ✔ (asignadas a su carrera) | ✔ (asignadas) |
| Crear/editar/baja materia | ✔ | — | — |
| Ver correlatividades (`GET /api/materias/{id}/correlatividades`) | ✔ | ✔ (asignadas a su carrera) | — |
| Agregar/quitar correlatividad | ✔ | — | — |
| Ver períodos y ventanas (`GET /api/periodos`) | ✔ | ✔ | ✔ |
| Crear/editar/baja período | ✔ | — | — |
| Abrir/cerrar ventanas de inscripción | ✔ | — | — |
| Ver comisiones (`GET /api/comisiones`) | ✔ | ✔ | ✔ |
| Crear/editar/baja comisión (cupo, turno, modalidad) | ✔ | — | — |

### 2.4 Asignaciones docentes

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Ver asignaciones (`GET /api/asignaciones-docentes`) | ✔ (todas) | — | ✔ (solo las propias y vigentes) |
| Crear/editar/baja asignación | ✔ | — | — |

### 2.5 Inscripciones a carrera

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Ver inscripciones (`GET /api/inscripciones-carrera`) | ✔ (todas) | ✔ (solo las propias) | — |
| Inscribir una persona a una carrera (`POST`) | ✔ | — | — |
| Reinscribirse (renovación anual, `POST /{id}/reinscribir`) | — | ✔ (propia) | — |
| Cambiar estado: activa/inactiva/graduado (`PATCH /{id}/estado`) | ✔ | — | — |

### 2.6 Cursadas (inscripción a comisión)

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Ver inscripciones a comisión (`GET /api/inscripciones-comision`) | ✔ (todas) | ✔ (solo las propias) | ✔ (solo sus materias/comisiones) |
| Inscribirse a una comisión (`POST`) | — | ✔ (propia) | — |
| Darse de baja de una comisión (`POST /{id}/baja`) | — | ✔ (propia) | — |
| Cargar condición de cursada regular/libre (`PATCH /{id}/condicion`) | — | — | ✔ (solo si está asignado) |

### 2.7 Exámenes y actas

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Ver mesas de examen (`GET /api/examenes`) | ✔ | ✔ | ✔ |
| Ver una mesa (`GET /api/examenes/{id}`) | ✔ | ✔ | ✔ |
| Crear/editar/baja mesa | ✔ | — | — |
| Ver mis inscripciones a finales (`GET /api/examenes/mis-inscripciones`) | — | ✔ | — |
| Ver inscriptos de una mesa (`GET /api/examenes/{id}/inscripciones`) | ✔ (todos) | ✔ (solo las propias) | ✔ (solo sus materias) |
| Inscribirse a un final (`POST /api/examenes/{id}/inscripciones`) | — | ✔ (propia) | — |
| Baja de inscripción a final (`DELETE /api/examenes/{id}/inscripciones/{idInscripcion}`) | — | ✔ (propia) | — |
| Cerrar acta: asistencia + notas (`PATCH /api/examenes/{id}/acta`) | — | — | ✔ (solo si está asignado) |
| Descargar acta oficial en PDF (`GET /api/examenes/{id}/acta/pdf`) | — | — | ✔ (solo si está asignado) |

### 2.8 Certificados

| Acción | Administrativo | Alumno | Profesor |
|---|---|---|---|
| Listar mis certificados (`GET /api/certificados`) | — | ✔ (propios) | — |
| Ver un certificado (`GET /api/certificados/{id}`) | — | ✔ (propio) | — |
| Generar certificado (`POST /api/certificados`) | — | ✔ (propio) | — |
| Descargar PDF (`GET /api/certificados/{id}/archivo`) | — | ✔ (propio) | — |
| Validar certificado por QR (`GET /api/certificados/validar/{codigo}`) | — | — | — |

> La validación por código es **pública** (`[AllowAnonymous]`): la puede usar cualquier persona,
> incluso sin sesión.

---

## 3. Detalle por rol

### 3.1 Administrativo (escritorio WPF)

Rol operativo: administra el catálogo y las personas. No tiene acceso a la web.

**Personas y roles**
- Listar/buscar (`GET /api/personas`), ver (`GET /api/personas/{id}`) y ver el expediente completo
  (`GET /api/personas/{id}/perfil`, con resumen académico y laboral calculado en el backend).
- Crear (`POST /api/personas`), editar (`PUT /api/personas/{id}`) y dar de baja lógica
  (`DELETE /api/personas/{id}`).
- Asignar/quitar roles desde la edición de la persona (`IdsRoles`). Incluye el rol `administrativo`.
  Regla: **no puede quedar el sistema sin un administrativo activo** (no se quita el rol ni se da de
  baja al último).
- Consultar el catálogo de roles (`GET /api/roles`).

**Catálogo académico**
- Carreras: alta/edición/baja (`POST/PUT/DELETE /api/carreras`).
- Materias: alta/edición/baja (`POST/PUT/DELETE /api/materias`).
- Correlatividades: agregar/quitar (`POST /api/materias/{id}/correlatividades`,
  `DELETE /api/materias/{id}/correlatividades/{idCorrelatividad}`).
- Períodos: alta/edición/baja y apertura/cierre de ventanas
  (`POST/PUT /api/periodos`, `PATCH /api/periodos/{id}/ventanas`, `DELETE`).
- Comisiones: alta/edición/baja (`POST/PUT/DELETE /api/comisiones`).

**Docentes**
- Asignaciones docentes: alta/edición/baja (`POST/PUT/DELETE /api/asignaciones-docentes`) y consulta
  de todas (`GET`).

**Inscripciones**
- Inscribir una persona a una carrera (`POST /api/inscripciones-carrera`).
- Cambiar el estado de la inscripción (`PATCH /api/inscripciones-carrera/{id}/estado`).
- Consultar todas las inscripciones a carrera (`GET /api/inscripciones-carrera`).
- Consultar todas las inscripciones a comisión (`GET /api/inscripciones-comision`).
- Consultar los inscriptos de cualquier mesa (`GET /api/examenes/{id}/inscripciones`).

**Exámenes**
- Alta/edición/baja de mesas (`POST/PUT/DELETE /api/examenes`).

**Cuenta propia**
- Perfil, edición de datos, cambio de contraseña y renovación de sesión (`/api/cuenta/*`, `/api/auth/*`).

### 3.2 Alumno (web)

Todas sus operaciones están acotadas a **su propia** inscripción a carrera. La identidad se resuelve
desde el token, nunca desde un parámetro.

**Mi carrera y mis datos**
- Ver su estado académico (`GET /api/cuenta/estado-academico`) y su avance por carrera
  (`GET /api/cuenta/avance`).
- Ver sus inscripciones a carrera (`GET /api/inscripciones-carrera`).
- Reinscribirse en su carrera (`POST /api/inscripciones-carrera/{id}/reinscribir`).
- Ver/editar sus datos personales y cambiar su contraseña (`/api/cuenta/persona`, `/api/auth/change-password`).

**Cursadas**
- Ver carreras, materias, correlatividades, períodos y comisiones asignadas (`GET`, cualquier
  sesión).
- Ver sus inscripciones a comisión (`GET /api/inscripciones-comision`).
- Inscribirse a una comisión (`POST /api/inscripciones-comision`), con validación de ventana del
  período, cupo/lista de espera y correlatividades.
- Darse de baja (`POST /api/inscripciones-comision/{id}/baja`), lo que libera cupo y promueve al
  siguiente en lista de espera.

**Finales**
- Ver las mesas (`GET /api/examenes`).
- Ver todas sus inscripciones a finales (`GET /api/examenes/mis-inscripciones`).
- Inscribirse a una mesa (`POST /api/examenes/{id}/inscripciones`): exige ventana de finales y materia
  regularizada o aprobada.
- Dar de baja una inscripción a final (`DELETE /api/examenes/{id}/inscripciones/{idInscripcion}`).
- Ver los inscriptos de una mesa (solo los propios).

**Certificados**
- Listar, ver, generar y descargar sus certificados en PDF (`/api/certificados`). El PDF se genera con
  QuestPDF y se guarda en una carpeta protegida; la descarga valida titularidad.

**Sesión**
- Login con `client = web`; si también es profesor, puede cambiar de rol activo (`switch-role`).

### 3.3 Profesor (web)

Todas sus operaciones de escritura están acotadas a sus **asignaciones docentes vigentes** (a nivel
materia o a una comisión puntual).

**Mi actividad**
- Ver sus asignaciones vigentes (`GET /api/asignaciones-docentes`).
- Ver el catálogo comisiones y mesas asignadas.
- Ver las inscripciones a comisión de sus materias/comisiones (`GET /api/inscripciones-comision`).
- Ver los inscriptos a las mesas de sus materias (`GET /api/examenes/{id}/inscripciones`).

**Cursadas**
- Cargar la condición de cursada `regular` o `libre` de un alumno inscripto
  (`PATCH /api/inscripciones-comision/{id}/condicion`). Solo si está asignado a la materia/comisión y
  la inscripción está en estado `inscripto`.

**Finales y actas**
- Cerrar el acta de una mesa (`PATCH /api/examenes/{id}/acta`): marca `presente` (nota 1–10) o
  `ausente` (sin nota). Solo si está asignado a la materia del examen.
- Descargar el acta oficial en PDF (`GET /api/examenes/{id}/acta/pdf`), también restringido a su
  asignación.

**Cuenta propia**
- Perfil, edición de datos, cambio de contraseña y renovación de sesión (`/api/cuenta/*`, `/api/auth/*`).
- Si también es alumno, puede cambiar de rol activo (`switch-role`).

### 3.4 Público (sin sesión)

- `POST /api/auth/login`: autenticación con usuario/contraseña y `client`.
- `POST /api/auth/refresh`: renovación de un token válido (aunque esté vencido).
- `GET /api/certificados/validar/{codigo}`: validación de autenticidad de un certificado por el código
  público del QR. Devuelve si es válido y datos no sensibles (persona, carrera, tipo, fecha).

---

## 4. Reglas de alcance y protecciones

1. **Titularidad del alumno**: solo opera sobre sus propias `inscripciones_carrera`; los endpoints
   comparan contra `SolicitanteActual.IdPersona` y devuelven 403 si no coincide.
2. **Asignación vigente del profesor**: solo lee/escribe sobre materias y comisiones donde tiene una
   asignación docente vigente (`VigentesDe`), a nivel materia o comisión.
3. **Último administrativo activo**: no se puede quitar el rol `administrativo` ni dar de baja a la
   última cuenta administrativa activa (`RoleAssignmentPolicy`).
4. **Edición propia limitada**: `PUT /api/cuenta/persona` no cambia roles ni el estado activo.
5. **Ventanas de inscripción**: comisiones solo con `periodos.inscripcion_comisiones_abierta`;
   finales solo con `inscripcion_finales_abierta` (cuando la mesa tiene período).
6. **Cupos**: inscripción/baja a comisión con bloqueo pesimista (`SELECT ... FOR UPDATE`), cupo máximo
   y lista de espera; la baja promueve al siguiente en espera.
7. **Correlatividades**: para cursar se exige el requisito según `tipo_requisito`; para rendir final,
   la materia debe estar regularizada o aprobada (nota ≥ 4).
8. **Historial protegido por soft delete**: desactivar carreras, materias o comisiones no borra
   cursadas, notas ni certificados ya generados.
9. **Errores**: excepciones de dominio → middleware global → `ProblemDetails` con el código HTTP
   correspondiente (400/401/403/404/409).
